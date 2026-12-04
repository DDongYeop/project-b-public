using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum EntityState
{
    None,
    Idle,       // 자기 차례를 기다리는 중
    Action,     // 스킬(카드) 실행 중
    Dead,
}

/// <summary>
/// 전장의 캐릭터 하나. 턴제라 스스로 움직이지 않고, BattleController가 차례를 줄 때 행동한다.
/// 플레이어는 카드(CardSkills)를 받아 실행하고, 몬스터는 DecideNextAction으로 다음 행동을 미리 정해 둔다.
/// </summary>
public class EntityBaseFSM : MonoBehaviour
{
    private const float MoveDuration = 0.2f;
    private const float DeathHideDelay = 1f;

    private EntityData entityData = null;
    private EntityStats stats = null;
    private StatusEffectController statusEffect = null;
    private BattleContext context = null;
    private EntityAnimator animator = null;
    private CancellationTokenSource moveCancellation = null;

    private readonly List<Skill> cardSkillList = new();     // 패시브를 뺀 전부 (EntitySkill.csv 순서)
    private readonly List<Skill> passiveSkillList = new();

    private EntityState state = EntityState.None;

    public EntityData EntityData => entityData;
    public EntityStats Stats => stats;
    public StatusEffectController StatusEffect => statusEffect;
    public BattleContext Context => context;
    public Team Team { get; private set; }
    public int BlockIndex { get; private set; }

    /// <summary>줄 (0 = 맨 아래). BattleContext.LaneCount 참고</summary>
    public int Lane { get; private set; }

    /// <summary>회피 자세. 자기 다음 차례가 시작되면 풀린다 (ClearEvade)</summary>
    public EvadeType Evade { get; private set; } = EvadeType.None;
    public EntityState State => state;
    public bool IsDead => state == EntityState.Dead;
    public string DisplayName => entityData != null ? $"{entityData.Name}[{BlockIndex},{Lane}]" : name;

    /// <summary>플레이어 덱에 들어가는 카드 (패시브 제외)</summary>
    public IReadOnlyList<Skill> CardSkills => cardSkillList;

    /// <summary>몬스터가 다음 차례에 할 행동 (화면에 미리 보여주는 용도)</summary>
    public Skill NextAction { get; private set; }

    public event Action<EntityBaseFSM> OnDead;

    /// <summary>스탯과 스킬을 만든다. 전투는 StartBattle을 호출해야 시작된다.</summary>
    public void Initialize(EntityData data, Team team)
    {
        entityData = data;
        Team = team;

        stats = new EntityStats(EntityStatData.FromTable(data.Id));
        statusEffect = new StatusEffectController(stats);
        CreateSkills(GlobalInfoStorage.GetInfoStorage<EntitySkillInfoStorage>().GetListByEntityId(data.Id));

        animator = new EntityAnimator(gameObject);
        animator.SetFacing(BattleContext.GetForward(team));
        animator.Play(PlayerState.IDLE);

        state = EntityState.Idle;
    }

    /// <summary>처음 배치 (판정 위치만. 보이는 위치는 Stage가 맞춘다)</summary>
    public void SetCell(int blockIndex, int lane)
    {
        BlockIndex = blockIndex;
        Lane = lane;
        ApplySorting();
    }

    /// <summary>
    /// 전투에 들어간다. 패시브를 발동하고, 패시브로 늘어난 MaxHP까지 HP를 채운다.
    /// </summary>
    public void StartBattle(BattleContext battleContext)
    {
        if (IsDead)
            return;

        context = battleContext;

        // 패시브는 연출 지연이 없다는 전제로 이 호출 안에서 끝난다.
        foreach (var passive in passiveSkillList)
            passive.Execute(destroyCancellationToken).Forget();

        stats.FillHP();
    }

    /// <summary>스킬(카드) 하나를 끝까지 실행한다. 턴 진행은 BattleController가 한다.</summary>
    public async UniTask ExecuteSkill(Skill skill)
    {
        if (skill == null || IsDead)
            return;

        state = EntityState.Action;
        if (skill.Data.SkillType != SkillType.Move)
            animator.Play(PlayerState.ATTACK);

        await skill.Execute(destroyCancellationToken);

        if (IsDead is false)
        {
            state = EntityState.Idle;
            if (skill.Data.SkillType != SkillType.Move)
                animator.Play(PlayerState.IDLE);
        }
    }

    /// <summary>자기 턴이 끝날 때 BattleController가 호출한다. 쿨타임과 지속 효과가 1턴씩 줄어든다.</summary>
    public void OnTurnEnd()
    {
        if (IsDead)
            return;

        foreach (var skill in cardSkillList)
            skill.OnTurnEnd();

        statusEffect.OnTurnEnd();
    }

    /// <summary>
    /// 몬스터 AI: 다음 행동을 정해 NextAction에 둔다.
    /// 우선순위: 쓸 수 있는 Active(EntitySkill.csv 순서) → Normal → Move. 할 게 없으면 null(대기).
    /// </summary>
    public Skill DecideNextAction()
    {
        NextAction = FindUsable(SkillType.Active) ?? FindUsable(SkillType.Normal) ?? FindUsable(SkillType.Move);
        return NextAction;
    }

    private Skill FindUsable(SkillType skillType)
    {
        foreach (var skill in cardSkillList)
        {
            if (skill.Data.SkillType == skillType && skill.IsReady && skill.CanUse())
                return skill;
        }

        return null;
    }

    /// <summary>같은 줄에서 블럭을 옮긴다.</summary>
    public void MoveTo(int blockIndex) => MoveTo(blockIndex, Lane);

    /// <summary>칸(블럭·줄)을 옮기고 그 위치로 이동한다.</summary>
    public void MoveTo(int blockIndex, int lane)
    {
        if (blockIndex == BlockIndex && lane == Lane)
            return;

        Log.Info(LogCategory.Battle, $"{DisplayName} → [{blockIndex},{lane}]");
        BlockIndex = blockIndex;
        Lane = lane;
        ApplySorting();

        if (context != null && context.TryGetCellPosition(blockIndex, lane, out var position))
            MoveVisual(position).Forget();
    }

    // ---------- 회피 (점프 / 숙이기) ----------

    public void SetEvade(EvadeType evade)
    {
        Evade = evade;
        animator.SetPose(evade, destroyCancellationToken);
        Log.Info(LogCategory.Battle, $"{DisplayName} evade: {evade}");
    }

    public void ClearEvade()
    {
        if (Evade == EvadeType.None)
            return;

        Evade = EvadeType.None;
        animator.SetPose(EvadeType.None, destroyCancellationToken);
    }

    /// <summary>이 거리에서 날아온 공격을 피하는가. 점프 = 붙어서(1칸 이내) 하는 공격, 숙이기 = 떨어져서(2칸 이상) 하는 공격</summary>
    public bool IsEvading(int attackDistance) => Evade switch
    {
        EvadeType.Jump => attackDistance <= 1,
        EvadeType.Duck => attackDistance >= 2,
        _ => false,
    };

    /// <summary>아래 줄일수록 앞(카메라 쪽)에 그린다</summary>
    private void ApplySorting()
    {
        int order = (BattleSorting.MaxLanes - Lane) * BattleSorting.LaneOrderStep;
        foreach (var group in GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
            group.sortingOrder = order;
    }

    /// <summary>블럭 판정은 이미 끝났고, 보이는 위치만 MoveDuration 동안 따라간다.</summary>
    private async UniTaskVoid MoveVisual(Vector3 destination)
    {
        moveCancellation?.Cancel();
        moveCancellation?.Dispose();
        moveCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        var token = moveCancellation.Token;

        animator.Play(PlayerState.MOVE);

        var start = transform.position;
        float elapsed = 0f;
        while (elapsed < MoveDuration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(start, destination, Mathf.Clamp01(elapsed / MoveDuration));
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                return;
        }

        transform.position = destination;
        if (IsDead is false)
            animator.Play(PlayerState.IDLE);
    }

    /// <summary>DamageFormula로 계산이 끝난 피해를 받는다.</summary>
    public void ApplyDamage(DamageResult result, EntityBaseFSM attacker)
    {
        if (IsDead)
            return;

        var attackerName = attacker != null ? attacker.DisplayName : "?";
        if (result.IsMiss)
        {
            Log.Info(LogCategory.Battle, $"{attackerName} → {DisplayName}: Miss");
            BattleEvents.RaiseDamaged(this, attacker, result);
            return;
        }

        if (Team == Team.Player && Cheat.IsGodMode)
        {
            Log.Info(LogCategory.Battle, $"{attackerName} → {DisplayName}: {result.Damage} (무적 치트로 무시)");
            BattleEvents.RaiseBlocked(this);
            return;
        }

        stats.TakeDamage(result.Damage);
        Log.Info(LogCategory.Battle, $"{attackerName} → {DisplayName}: {result.Damage}{(result.IsCritical ? " (Crit)" : string.Empty)}  HP {stats.CurrentHP}/{stats.MaxHP}");

        // 맞은 쪽은 공격자 반대 방향으로 살짝 밀린다
        int away = attacker != null && attacker.transform.position.x > transform.position.x ? -1 : 1;
        animator.PlayHit(away, destroyCancellationToken);
        BattleEvents.RaiseDamaged(this, attacker, result);

        if (stats.IsDead)
            Die();
        else
            animator.Play(PlayerState.DAMAGED);
    }

    private void Die()
    {
        if (IsDead)
            return;

        state = EntityState.Dead;
        NextAction = null;
        ClearEvade();
        statusEffect.Clear();

        Log.Info(LogCategory.Battle, $"{DisplayName} dead");
        OnDead?.Invoke(this);
        BattleEvents.RaiseDied(this);

        animator.Play(PlayerState.DEATH);
        HideAfterDeath().Forget();
    }

    /// <summary>사망 애니메이션을 보여주고 서서히 사라진 뒤 숨긴다. (해제는 Stage가 한다)</summary>
    private async UniTaskVoid HideAfterDeath()
    {
        const float FadeDuration = 0.4f;
        if (await UniTask.Delay(TimeSpan.FromSeconds(DeathHideDelay - FadeDuration), cancellationToken: destroyCancellationToken).SuppressCancellationThrow())
            return;

        await animator.FadeOut(FadeDuration, destroyCancellationToken);
        if (this == null)
            return;

        gameObject.SetActive(false);
    }

    /// <summary>
    /// 플레이어 전용: 카드(덱)를 바꿔 끼운다. 패시브는 EntitySkill.csv 것을 그대로 둔다.
    /// cards 순서 = 전투에서 나오는 순서.
    /// </summary>
    public void SetCards(IEnumerable<(SkillData Data, int Level, float PowerRate)> cards)
    {
        cardSkillList.Clear();
        foreach (var (data, level, powerRate) in cards)
        {
            if (data == null || data.SkillType == SkillType.Passive)
                continue;

            cardSkillList.Add(new Skill(data, this, level, powerRate));
        }
    }

    /// <param name="entitySkills">EntitySkill.csv 줄 순서 = 액티브 스킬 우선순위</param>
    private void CreateSkills(IReadOnlyList<EntitySkillData> entitySkills)
    {
        cardSkillList.Clear();
        passiveSkillList.Clear();
        NextAction = null;

        foreach (var entitySkill in entitySkills)
        {
            var skillId = entitySkill.SkillId;
            var skillData = GlobalInfoStorage.GetSkillData(skillId);
            if (skillData == null)
            {
                Log.Error(LogCategory.Battle, $"SkillData is null. EntityId={entityData.Id}, SkillId={skillId}");
                continue;
            }

            var skill = new Skill(skillData, this);
            if (skillData.SkillType == SkillType.Passive)
                passiveSkillList.Add(skill);
            else
                cardSkillList.Add(skill);
        }
    }

    private void OnDestroy()
    {
        OnDead = null;
        moveCancellation?.Cancel();
        moveCancellation?.Dispose();
        moveCancellation = null;
    }
}
