#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 자동 전투 테스트 (에디터 전용). 메뉴 Tools > Project B > Run Auto Battle Test 로 실행한다.
/// Battle 씬을 플레이하면서 카드를 자동으로 써서 끝까지 진행하고, 매 턴 규칙을 검사한다.
/// 결과: Temp/AutoTest/result.txt + 스크린샷(wave 시작·종료)
///
/// 검사 항목
///  - 행동력: 카드 비용만큼 줄고, 처치마다 KillEnergy, 턴마다 TurnEnergy, 웨이브 시작마다 WaveEnergy(그 턴은 TurnEnergy 없음), 0~MaxEnergy 유지
///  - 덱 순환: 쓴 카드 자리에 '다음 카드'가 들어오고 손패 장수 유지 / 대기하면 맨 왼쪽 카드가 순환
///  - 턴제: 내 행동 1번마다 Turn +1, 몬스터는 내 턴 사이에만 움직임
///  - 이동 카드: 앞이 비어 있으면 정확히 1칸 이동
///  - 블럭: 살아 있는 캐릭터끼리 겹치지 않고, 모두 존재하는 블럭 위
///  - 외형: 플레이어는 오른쪽, 몬스터는 왼쪽을 봄 / HUD 존재
/// </summary>
public class BattleAutoTester : MonoBehaviour
{
    public const string SessionKey = "ProjectB.AutoBattleTest";

    private const int MaxActions = 300;
    private const float PhaseTimeout = 20f;
    private const float TimeScale = 3f;

    private readonly List<string> logs = new();
    private readonly List<string> failures = new();
    private int checkCount = 0;
    private string outputDirectory;
    private byte waveIndex = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (UnityEditor.SessionState.GetBool(SessionKey, false) is false)
            return;

        UnityEditor.SessionState.SetBool(SessionKey, false);
        new GameObject(nameof(BattleAutoTester)).AddComponent<BattleAutoTester>();
    }

    private void Start()
    {
        RunAsync().Forget();
    }

    private async UniTaskVoid RunAsync()
    {
        outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/AutoTest"));
        if (Directory.Exists(outputDirectory))
            Directory.Delete(outputDirectory, true);
        Directory.CreateDirectory(outputDirectory);

        try
        {
            await RunTest();
        }
        catch (Exception e)
        {
            Fail($"예외 발생: {e}");
        }

        Time.timeScale = 1f;
        WriteResult();
        UnityEditor.EditorApplication.isPlaying = false;
    }

    private async UniTask RunTest()
    {
        var stageManager = GameManager.Instance.Stage;
        var flow = GameManager.Instance.Flow;
        stageManager.OnWaveChanged += w => waveIndex = w;

        // ① 로딩 → 타이틀
        await WaitUntil(() => flow.Screen != GameScreen.None);
        Check(flow.Screen == GameScreen.Loading, $"시작 화면은 로딩 ({flow.Screen})");
        if (await WaitUntil(() => FindAnyObjectByType<UILoadingPanel>() != null || flow.Screen != GameScreen.Loading) && FindAnyObjectByType<UILoadingPanel>() != null)
            await Screenshot("loading");
        if (await WaitUntil(() => flow.Screen == GameScreen.Title && FindAnyObjectByType<UITitlePanel>() != null) is false)
        {
            Fail($"타이틀 화면으로 넘어가지 않음 (Screen={flow.Screen})");
            return;
        }
        Check(FindAnyObjectByType<UILoadingPanel>() == null, "로딩 화면이 닫힘");
        await Screenshot("title");

        // ② 로비
        await flow.GoLobby();
        await UniTask.Yield();
        var lobby = FindAnyObjectByType<UILobbyPanel>();
        Check(flow.Screen == GameScreen.Lobby && lobby != null && FindAnyObjectByType<UITitlePanel>() == null, "로비 화면 (타이틀 닫힘)");
        Check(FindObjectsByType<UIStageSlot>(FindObjectsSortMode.None).Length == GlobalInfoStorage.GetAllStageData().Count, "로비에 스테이지 슬롯이 스테이지 수만큼");
        await Screenshot("lobby");

        // ③ 전투
        flow.EnterBattle(stageManager.GetDefaultStageData()).Forget();
        Time.timeScale = TimeScale;

        if (await WaitUntil(() => stageManager.CurrentBattle != null && stageManager.CurrentBattle.Phase == BattlePhase.PlayerTurn) is false)
        {
            Fail("전투가 시작되지 않음 (BattleController가 PlayerTurn에 도달하지 못함)");
            return;
        }

        var battle = stageManager.CurrentBattle;
        GameManager.Instance.ProjectSetting.TryGetData(out var setting);

        await UniTask.Delay(TimeSpan.FromSeconds(0.5f), ignoreTimeScale: true);
        await Screenshot($"wave{waveIndex}_start");

        Check(FindAnyObjectByType<UIHUDBattle>() != null && FindAnyObjectByType<UILobbyPanel>() == null, "HUD_Battle이 열리고 로비는 닫힘");
        Check(battle.Deck.Hand.Count == Mathf.Min(setting.HandSize, battle.Player.CardSkills.Count), $"시작 손패 {battle.Deck.Hand.Count}장 = HandSize {setting.HandSize}");
        Check(battle.Energy == Mathf.Min(setting.MaxEnergy, setting.WaveEnergy), $"시작 행동력 {battle.Energy} = WaveEnergy {setting.WaveEnergy}");
        CheckFacing(battle);
        CheckBoard(battle, "시작");

        for (int action = 0; action < MaxActions; action++)
        {
            if (battle.Phase == BattlePhase.End)
                break;

            var beforeEnergy = battle.Energy;
            var beforeTurn = battle.Turn;
            var beforeWave = waveIndex;
            var beforeAlive = AliveEnemies(battle).Count;
            var beforeBlock = battle.Player.BlockIndex;
            var nextCard = battle.Deck.NextCard;

            var (handIndex, card) = ChooseCard(battle);
            bool frontWalkable = battle.Context.IsWalkable(beforeBlock + 1, battle.Player.Lane);

            if (card != null)
            {
                Log($"T{beforeTurn} W{beforeWave} 행동력 {beforeEnergy}: \"{card.Name}\"(비용 {card.Cost}) 사용 / 가장 가까운 적 거리 {NearestDistance(battle)}");
                await battle.PlayCard(handIndex);

                if (nextCard != null && battle.Deck.Hand.Count > handIndex)
                    Check(battle.Deck.Hand[handIndex] == nextCard, $"덱 순환: {handIndex}번 자리에 다음 카드 \"{nextCard.Name}\"가 들어옴");
            }
            else
            {
                Log($"T{beforeTurn} W{beforeWave} 행동력 {beforeEnergy}: 대기 (\"{battle.Deck.Hand[0].Name}\" 순환)");
                await battle.Wait();

                if (nextCard != null && waveIndex == beforeWave)
                    Check(battle.Deck.Hand[0] == nextCard, $"대기 순환: 0번 자리에 다음 카드 \"{nextCard.Name}\"가 들어옴");
            }

            if (await WaitUntil(() => battle.Phase == BattlePhase.PlayerTurn || battle.Phase == BattlePhase.End) is false)
            {
                Fail($"T{beforeTurn}: 턴이 돌아오지 않음 (Phase={battle.Phase})");
                return;
            }

            if (battle.Phase == BattlePhase.End)
                break;

            // 행동력: 비용 - , 처치 + , 웨이브가 바뀌었으면 웨이브 충전 + / 아니면 턴 충전 +
            int kills = waveIndex != beforeWave ? beforeAlive : Math.Max(0, beforeAlive - AliveEnemies(battle).Count);
            int expected = Mathf.Min(setting.MaxEnergy, beforeEnergy - (card?.Cost ?? 0) + kills * setting.KillEnergy);
            expected = Mathf.Min(setting.MaxEnergy, expected + (waveIndex != beforeWave ? setting.WaveEnergy : setting.TurnEnergy));
            Check(battle.Energy == expected, $"T{beforeTurn}: 행동력 {beforeEnergy} → {battle.Energy} (예상 {expected}, 처치 {kills})");
            Check(battle.Energy >= 0 && battle.Energy <= setting.MaxEnergy, $"T{beforeTurn}: 행동력 범위 0~{setting.MaxEnergy}");

            Check(battle.Turn == beforeTurn + 1, $"T{beforeTurn}: 턴 증가 {beforeTurn} → {battle.Turn}");
            Check(battle.Deck.Hand.Count == Mathf.Min(setting.HandSize, battle.Player.CardSkills.Count), $"T{beforeTurn}: 손패 장수 유지");

            if (card != null && card.Data.SkillType == SkillType.Move && card.Name == "전진")
                Check(battle.Player.BlockIndex == (frontWalkable ? beforeBlock + 1 : beforeBlock), $"T{beforeTurn}: 전진 {beforeBlock} → {battle.Player.BlockIndex} (앞 빈칸 {frontWalkable})");

            CheckBoard(battle, $"T{beforeTurn}");

            if (waveIndex != beforeWave)
            {
                Log($"--- Wave {beforeWave} 클리어 → Wave {waveIndex} 시작");
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f), ignoreTimeScale: true);
                await Screenshot($"wave{waveIndex}_start");
                CheckFacing(battle);
            }
        }

        Check(battle.Phase == BattlePhase.End, $"전투가 끝남 (Phase={battle.Phase})");

        // ④ 결과 팝업
        Check(await WaitUntil(() => FindAnyObjectByType<UIResultPopup>() != null), "결과 팝업이 뜸");
        await UniTask.Delay(TimeSpan.FromSeconds(0.3f), ignoreTimeScale: true);
        await Screenshot("result");
        Log($"결과: {(battle.Player.IsDead ? "패배" : "스테이지 클리어")} / Turn {battle.Turn} / 플레이어 HP {battle.Player.Stats.CurrentHP}/{battle.Player.Stats.MaxHP}");
    }

    /// <summary>
    /// 단순 자동 플레이: 사거리 안에 적이 있으면 쓸 수 있는 공격 카드 중 비용이 큰 것,
    /// 없으면 전진, 그것도 안 되면 대기.
    /// </summary>
    private static (int index, Skill card) ChooseCard(BattleController battle)
    {
        int distance = NearestDistance(battle);
        var hand = battle.Deck.Hand;

        var attack = Enumerable.Range(0, hand.Count)
            .Where(i => battle.CanPlayCard(i))
            .Where(i => hand[i].Data.SkillType is SkillType.Normal or SkillType.Active)
            .Where(i => hand[i].Data.Range <= 0 || distance <= hand[i].Data.Range)
            .OrderByDescending(i => hand[i].Cost)
            .Select(i => (i, hand[i]))
            .FirstOrDefault();
        if (attack.Item2 != null)
            return attack;

        if (distance > 1)
        {
            for (int i = 0; i < hand.Count; i++)
            {
                if (battle.CanPlayCard(i) && hand[i].Data.SkillType == SkillType.Move && hand[i].Name == "전진")
                    return (i, hand[i]);
            }
        }

        return (-1, null);
    }

    private void CheckFacing(BattleController battle)
    {
        CheckFacing(battle.Player, expectRight: true);
        foreach (var enemy in AliveEnemies(battle))
            CheckFacing(enemy, expectRight: false);
    }

    private void CheckFacing(EntityBaseFSM entity, bool expectRight)
    {
        var spum = entity.GetComponentInChildren<SPUM_Prefabs>(true);
        if (spum == null)
        {
            Fail($"{entity.DisplayName}: SPUM 외형 없음");
            return;
        }

        // SPUM 기본은 왼쪽을 봄 → 오른쪽을 보려면 scale.x < 0
        bool facesRight = spum.transform.lossyScale.x < 0f;
        Check(facesRight == expectRight, $"{entity.DisplayName}: {(expectRight ? "오른쪽" : "왼쪽")}을 봄");
    }

    private void CheckBoard(BattleController battle, string label)
    {
        var alive = battle.Context.GetMembers(Team.Player).Concat(battle.Context.GetMembers(Team.Enemy))
            .Where(e => e != null && e.IsDead is false).ToList();

        var duplicated = alive.GroupBy(e => (e.BlockIndex, e.Lane)).Where(g => g.Count() > 1).Select(g => g.Key.ToString()).ToList();
        Check(duplicated.Count == 0, $"{label}: 캐릭터 블럭 겹침 없음 {(duplicated.Count > 0 ? string.Join(",", duplicated) : string.Empty)}");

        var invalid = alive.Where(e => battle.Context.IsValidBlock(e.BlockIndex) is false).Select(e => e.DisplayName).ToList();
        Check(invalid.Count == 0, $"{label}: 모두 존재하는 블럭 위 {string.Join(",", invalid)}");

        // 몬스터는 항상 플레이어 앞(오른쪽)에 있어야 플레이어 쪽으로 걸어온다. (다른 줄이면 같은 블럭까지는 허용)
        var behind = AliveEnemies(battle).Where(e => e.BlockIndex < battle.Player.BlockIndex || (e.BlockIndex == battle.Player.BlockIndex && e.Lane == battle.Player.Lane)).Select(e => e.DisplayName).ToList();
        Check(behind.Count == 0, $"{label}: 몬스터가 플레이어 앞쪽에 있음 {string.Join(",", behind)}");
    }

    private static List<EntityBaseFSM> AliveEnemies(BattleController battle)
    {
        return battle.Context.GetMembers(Team.Enemy).Where(e => e != null && e.IsDead is false).ToList();
    }

    private static int NearestDistance(BattleController battle)
    {
        return TargetResolver.TryGetNearestEnemy(battle.Player, out _, out var distance) ? distance : int.MaxValue;
    }

    private static async UniTask<bool> WaitUntil(Func<bool> condition)
    {
        float start = Time.realtimeSinceStartup;
        while (condition() is false)
        {
            if (Time.realtimeSinceStartup - start > PhaseTimeout)
                return false;
            await UniTask.Yield();
        }

        return true;
    }

    private async UniTask Screenshot(string name)
    {
        var path = Path.Combine(outputDirectory, $"{name}.png");
        ScreenCapture.CaptureScreenshot(path);
        await UniTask.WaitForEndOfFrame(this);
        await UniTask.Yield();
        Log($"스크린샷: {path}");
    }

    private void Check(bool condition, string description)
    {
        checkCount++;
        if (condition is false)
            Fail(description);
    }

    private void Fail(string message)
    {
        failures.Add(message);
        Log($"[FAIL] {message}");
    }

    private void Log(string message)
    {
        logs.Add(message);
        Debug.Log($"[AutoTest] {message}");
    }

    private void WriteResult()
    {
        var builder = new StringBuilder();
        builder.AppendLine(failures.Count == 0 ? $"PASS ({checkCount} checks)" : $"FAIL ({failures.Count} / {checkCount} checks)");
        foreach (var failure in failures.Distinct())
            builder.AppendLine($"  - {failure}");
        builder.AppendLine();
        foreach (var line in logs)
            builder.AppendLine(line);

        File.WriteAllText(Path.Combine(outputDirectory, "result.txt"), builder.ToString());
        Debug.Log($"[AutoTest] {(failures.Count == 0 ? "PASS" : "FAIL")} → {Path.Combine(outputDirectory, "result.txt")}");
    }
}
#endif
