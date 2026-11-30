using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum BattlePhase
{
    None,
    PlayerTurn,     // 카드 입력을 기다리는 중
    Busy,           // 행동·몬스터 턴·웨이브 전환 진행 중 (입력 불가)
    End,            // 승리 또는 패배
}

/// <summary>
/// 쇼군 쇼다운식 턴 진행.
/// 플레이어가 카드 1장(또는 대기)을 쓰면 → 플레이어 턴 종료 → 몬스터가 가까운 순서로 한 번씩 행동 → 다시 플레이어 턴.
/// 행동력은 웨이브 시작마다(WaveEnergy), 내 턴이 돌아올 때마다(TurnEnergy), 몬스터를 처치할 때마다(KillEnergy) 충전된다.
/// </summary>
public class BattleController
{
    /// <summary>몬스터끼리 행동 사이 간격(초). 연출용.</summary>
    private const float EnemyActionInterval = 0.25f;

    private readonly BattleContext context;
    private readonly ProjectSettingData setting;
    private readonly CancellationToken cancellationToken;
    private readonly CardDeck deck = new();
    private readonly List<EntityBaseFSM> enemyOrder = new();

    private EntityBaseFSM player = null;

    public BattleContext Context => context;
    public CardDeck Deck => deck;
    public EntityBaseFSM Player => player;
    public BattlePhase Phase { get; private set; } = BattlePhase.None;
    public int Energy { get; private set; }
    public int MaxEnergy => setting.MaxEnergy;
    public int Turn { get; private set; }

    /// <summary>화면 갱신용. 행동력·손패·턴이 바뀔 때마다 호출된다.</summary>
    public event Action OnChanged;

    /// <summary>현재 웨이브의 몬스터가 전멸했다. Stage가 다음 웨이브를 띄우고 StartWave를 호출하거나 EndBattle을 호출해야 한다.</summary>
    public event Action OnWaveCleared;

    /// <summary>전투가 결판났다. true = 스테이지 클리어, false = 패배</summary>
    public event Action<bool> OnBattleEnded;

    public BattleController(BattleContext context, ProjectSettingData setting, CancellationToken cancellationToken)
    {
        this.context = context;
        this.setting = setting;
        this.cancellationToken = cancellationToken;
    }

    public void StartBattle(EntityBaseFSM playerEntity)
    {
        player = playerEntity;
        player.StartBattle(context);
        deck.Initialize(player.CardSkills, setting.HandSize);
        Turn = 1;
        Energy = 0;
    }

    public void StartWave(IReadOnlyList<EntityBaseFSM> enemies)
    {
        foreach (var enemy in enemies)
        {
            if (enemy == null)
                continue;

            enemy.OnDead += OnEnemyDead;
            enemy.StartBattle(context);
            enemy.DecideNextAction();
        }

        player?.ClearEvade();
        AddEnergy(setting.WaveEnergy);
        SetPhase(BattlePhase.PlayerTurn);
    }

    /// <summary>마지막 웨이브까지 클리어 (Stage가 호출)</summary>
    public void CompleteStage()
    {
        if (Phase == BattlePhase.End)
            return;

        SetPhase(BattlePhase.End);
        OnBattleEnded?.Invoke(true);
    }

    /// <summary>결판 없이 중단 (스테이지를 내릴 때). OnBattleEnded는 부르지 않는다.</summary>
    public void EndBattle()
    {
        SetPhase(BattlePhase.End);
    }

    public bool CanPlayCard(int handIndex)
    {
        return Phase == BattlePhase.PlayerTurn
            && deck.TryGetCard(handIndex, out var card)
            && card.Cost <= Energy
            && (card.Data.SkillType != SkillType.Move || card.CanUse());   // 막힌 방향 이동 카드는 헛돌지 않게
    }

    /// <summary>손패의 카드를 쓰고 한 턴을 진행한다.</summary>
    public async UniTask<bool> PlayCard(int handIndex)
    {
        if (CanPlayCard(handIndex) is false)
            return false;

        deck.TryGetCard(handIndex, out var card);
        Energy -= card.Cost;
        deck.Use(handIndex);

        Log.Info(LogCategory.Battle, $"Turn {Turn}: {player.DisplayName} uses \"{card.Name}\" (Energy {Energy}/{MaxEnergy})");
        await RunTurn(() => player.ExecuteSkill(card));
        return true;
    }

    /// <summary>
    /// 아무것도 하지 않고 턴을 넘긴다. 손패 맨 왼쪽 카드는 덱 뒤로 가고 다음 카드가 들어온다(순환).
    /// </summary>
    public async UniTask Wait()
    {
        if (Phase != BattlePhase.PlayerTurn)
            return;

        deck.CycleFirst();
        Log.Info(LogCategory.Battle, $"Turn {Turn}: {player.DisplayName} waits (cycle card)");
        await RunTurn(() => UniTask.CompletedTask);
    }

    private async UniTask RunTurn(Func<UniTask> playerAction)
    {
        SetPhase(BattlePhase.Busy);

        await playerAction();
        if (Phase == BattlePhase.End || CheckDefeat())
            return;

        player.OnTurnEnd();
        if (CheckWaveClear())
            return;

        await RunEnemyTurn();
        if (Phase == BattlePhase.End || CheckDefeat() || CheckWaveClear())
            return;

        Turn++;
        player.ClearEvade();    // 회피 자세는 몬스터 차례 동안만
        AddEnergy(setting.TurnEnergy);
        SetPhase(BattlePhase.PlayerTurn);
    }

    /// <summary>살아 있는 몬스터가 플레이어와 가까운 순서로 한 번씩 행동한다.</summary>
    private async UniTask RunEnemyTurn()
    {
        enemyOrder.Clear();
        foreach (var enemy in context.GetMembers(Team.Enemy))
        {
            if (enemy != null && enemy.IsDead is false)
                enemyOrder.Add(enemy);
        }

        enemyOrder.Sort((a, b) => GetOrderDistance(a).CompareTo(GetOrderDistance(b)));

        foreach (var enemy in enemyOrder)
        {
            if (cancellationToken.IsCancellationRequested || player.IsDead || Phase == BattlePhase.End)
                return;

            if (enemy == null || enemy.IsDead)
                continue;

            // 미리 정해 둔 행동이 지금 쓸 수 없게 됐으면(사거리 밖 등) 다시 고른다.
            var action = enemy.NextAction;
            if (action == null || action.IsReady is false || action.CanUse() is false)
                action = enemy.DecideNextAction();

            if (action != null)
            {
                await enemy.ExecuteSkill(action);
                await UniTask.Delay(TimeSpan.FromSeconds(EnemyActionInterval), cancellationToken: cancellationToken).SuppressCancellationThrow();
            }

            enemy.OnTurnEnd();
            enemy.DecideNextAction();
        }
    }

    /// <summary>몬스터 행동 순서: 플레이어와 가로 + 줄 거리가 가까운 순</summary>
    private int GetOrderDistance(EntityBaseFSM enemy) => TargetResolver.GetDistance(enemy, player) + TargetResolver.GetLaneDistance(enemy, player);

    private bool CheckDefeat()
    {
        if (player != null && player.IsDead is false)
            return false;

        Log.Info(LogCategory.Battle, "Player defeated");
        SetPhase(BattlePhase.End);
        OnBattleEnded?.Invoke(false);
        return true;
    }

    private bool CheckWaveClear()
    {
        if (context.IsAllDead(Team.Enemy) is false)
            return false;

        Turn++;
        OnWaveCleared?.Invoke();
        return true;
    }

    private void OnEnemyDead(EntityBaseFSM enemy)
    {
        enemy.OnDead -= OnEnemyDead;
        AddEnergy(setting.KillEnergy);
    }

    // ---------- 치트 (DEV·QA) ----------

    /// <summary>즉시 승리: 남은 웨이브를 건너뛰고 스테이지 클리어</summary>
    public void CheatWin()
    {
        if (Phase == BattlePhase.End)
            return;

        Log.Warning(LogCategory.Battle, "Cheat: instant win");
        CompleteStage();
    }

    public void CheatFillEnergy() => AddEnergy(setting.MaxEnergy);

    private void AddEnergy(int amount)
    {
        Energy = Mathf.Clamp(Energy + amount, 0, setting.MaxEnergy);
        OnChanged?.Invoke();
    }

    private void SetPhase(BattlePhase phase)
    {
        Phase = phase;
        OnChanged?.Invoke();
    }
}
