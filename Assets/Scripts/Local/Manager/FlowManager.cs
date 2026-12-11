using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum GameScreen
{
    None,
    Loading,
    Title,
    Lobby,
    Battle,
}

/// <summary>
/// 화면 흐름: 로딩(앱 시작 1회) → 타이틀 → 로비(스테이지 선택) → 전투 → 결과 팝업(다시하기/로비) + 일시정지 팝업.
/// 씬은 하나이고, 화면은 UIManager의 Panel/Popup으로 바꾼다.
/// </summary>
public class FlowManager : IManager
{
    /// <summary>로딩이 너무 빨리 끝나 깜빡이지 않도록 최소로 보여주는 시간(초)</summary>
    private const float MinLoadingSeconds = 0.8f;

    /// <summary>결판 후 결과 팝업까지 기다리는 시간(초). 사망 연출을 보여주기 위함.</summary>
    private const float ResultDelay = 1f;

    private UIBase currentPanel = null;
    private UIPopup currentPopup = null;
    private UIHUDBattle battleHUD = null;
    private BattleController currentBattle = null;
    private StageData battleStage = null;
    private byte currentWave = 0;

    public GameScreen Screen { get; private set; } = GameScreen.None;
    public bool IsPaused { get; private set; }

    public event Action<GameScreen> OnScreenChanged;

    private static UIManager UI => GameManager.Instance.UI;

    public void Awake()
    {
    }

    public void Start()
    {
        GameManager.Instance.Stage.OnBattleStarted += OnBattleStarted;
        GameManager.Instance.Stage.OnWaveChanged += wave => currentWave = wave;
        BootAsync().Forget();
    }

    public void OnDestory()
    {
        Time.timeScale = 1f;
    }

    // ---------- 로딩 ----------

    private async UniTaskVoid BootAsync()
    {
        SetScreen(GameScreen.Loading);
        float startTime = Time.realtimeSinceStartup;

        var loading = await UI.OpenUIAsync<UILoadingPanel>(UIKey.PanelLoading);
        currentPanel = loading;

        void Report(float progress, string status)
        {
            if (loading != null)
                loading.SetProgress(progress, status);
        }

        Report(0f, "데이터 불러오는 중");
        await GameManager.Instance.Table.LoadAsync(p => Report(p * 0.4f, "데이터 불러오는 중"));
        await GameManager.Instance.PlayerData.LoadAsync();

        Report(0.4f, "리소스 준비 중");
        await GameManager.Instance.Resource.PreloadAsync(CollectPreloadKeys(), p => Report(0.4f + p * 0.6f, "리소스 준비 중"));

        Report(1f, "완료");
        float remain = MinLoadingSeconds - (Time.realtimeSinceStartup - startTime);
        if (remain > 0f)
            await UniTask.Delay(TimeSpan.FromSeconds(remain), ignoreTimeScale: true);

        if (Cheat.IsAvailable)
            await UI.OpenUIAsync<UICheatPanel>(UIKey.PopupCheat);

        await GoTitle();
    }

    /// <summary>미리 불러올 프리팹: 전투에 나오는 모든 캐릭터·스테이지 + 이후 화면 UI</summary>
    private static List<string> CollectPreloadKeys()
    {
        var keys = new HashSet<string>
        {
            UIKey.PanelTitle, UIKey.PanelLobby, UIKey.HUDBattle, UIKey.PopupResult, UIKey.PopupPause,
        };

        if (Cheat.IsAvailable)
            keys.Add(UIKey.PopupCheat);

        foreach (var entity in GlobalInfoStorage.GetAllEntityData())
            keys.Add(entity.PrefabAddress);

        foreach (var stage in GlobalInfoStorage.GetAllStageData())
        {
            keys.Add(stage.StagePrefabAddress);
            keys.Add(stage.PlatformPrefabAddress);
        }

        keys.Remove(string.Empty);
        return new List<string>(keys);
    }

    // ---------- 화면 전환 ----------

    public async UniTask GoTitle()
    {
        ExitBattle();
        var title = await OpenPanel<UITitlePanel>(UIKey.PanelTitle);
        title?.Bind(() => GoLobby().Forget());
        SetScreen(GameScreen.Title);
    }

    public async UniTask GoLobby()
    {
        ExitBattle();
        var lobby = await OpenPanel<UILobbyPanel>(UIKey.PanelLobby);
        lobby?.Bind(stage => EnterBattle(stage).Forget(), () => GoTitle().Forget());
        SetScreen(GameScreen.Lobby);
    }

    /// <summary>스테이지를 시작한다. 이미 전투 중이면 처음부터 다시 (다시하기).</summary>
    public async UniTask EnterBattle(StageData stage)
    {
        if (stage == null)
            return;

        if (GameManager.Instance.PlayerData.IsStageUnlocked(stage) is false)
        {
            Log.Warning(LogCategory.Stage, $"잠긴 스테이지입니다: {stage.Name}");
            return;
        }

        ClosePopup();
        ClosePanel();
        SetPaused(false);

        battleStage = stage;
        currentWave = 0;

        if (battleHUD == null)
            battleHUD = await UI.OpenUIAsync<UIHUDBattle>(UIKey.HUDBattle);

        SetScreen(GameScreen.Battle);
        await GameManager.Instance.Stage.StartStage(stage);
    }

    public void RestartBattle()
    {
        EnterBattle(battleStage).Forget();
    }

    private void ExitBattle()
    {
        ClosePopup();
        SetPaused(false);

        if (GameManager.Instance.Stage.CurrentStageData != null)
            GameManager.Instance.Stage.ExitStage();

        if (battleHUD != null)
        {
            UI.CloseUI(battleHUD);
            battleHUD = null;
        }
    }

    // ---------- 일시정지 ----------

    public void Pause()
    {
        if (Screen != GameScreen.Battle || IsPaused || currentPopup != null)
            return;

        SetPaused(true);
        PauseAsync().Forget();
    }

    private async UniTaskVoid PauseAsync()
    {
        var pause = await OpenPopup<UIPausePopup>(UIKey.PopupPause);
        pause?.Bind(Resume, RestartBattle, () => GoLobby().Forget());
    }

    public void Resume()
    {
        ClosePopup();
        SetPaused(false);
    }

    private void SetPaused(bool isPaused)
    {
        IsPaused = isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
    }

    // ---------- 결과 ----------

    private void OnBattleStarted(BattleController battle)
    {
        if (currentBattle != null)
            currentBattle.OnBattleEnded -= OnBattleEnded;

        currentBattle = battle;
        if (currentBattle != null)
            currentBattle.OnBattleEnded += OnBattleEnded;
    }

    private void OnBattleEnded(bool isVictory)
    {
        var battle = currentBattle;

        // 클리어 기록·보상은 API에 요청한다 (나중엔 서버). 결과 창을 띄우기 전까지 기다린다.
        var clearRequest = isVictory
            ? GameManager.Instance.PlayerData.ClearStageAsync(battleStage, battle?.Turn ?? 0)
            : UniTask.FromResult<ApiResponse<StageReward>>(null);

        int totalWaves = battleStage != null ? GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().GetListByStageId(battleStage.Id).Count : 0;
        var player = battle?.Player;

        var result = new BattleResult(
            isVictory,
            battleStage?.Name ?? string.Empty,
            battle?.Turn ?? 0,
            isVictory ? totalWaves : currentWave,
            totalWaves,
            player != null ? player.Stats.CurrentHP : 0f,
            player != null ? player.Stats.MaxHP : 0f);

        ShowResultAsync(result, clearRequest).Forget();
    }

    private async UniTaskVoid ShowResultAsync(BattleResult result, UniTask<ApiResponse<StageReward>> clearRequest)
    {
        var delay = UniTask.Delay(TimeSpan.FromSeconds(ResultDelay), ignoreTimeScale: true);
        var clear = await clearRequest;
        await delay;

        StageReward reward = null;
        if (clear != null)
        {
            if (clear.IsSuccess)
                reward = clear.Value;
            else
                Log.Error(LogCategory.System, $"스테이지 클리어 저장 실패: {clear.Error}");
        }

        if (Screen != GameScreen.Battle)
            return;

        // 일시정지 팝업이 떠 있었다면 결과로 바꾼다
        SetPaused(false);
        var popup = await OpenPopup<UIResultPopup>(UIKey.PopupResult);
        var nextStage = result.IsVictory ? GetNextStage(battleStage) : null;
        Action onNext = nextStage != null ? () => EnterBattle(nextStage).Forget() : null;
        popup?.Show(result, reward, RestartBattle, () => GoLobby().Forget(), onNext);
    }

    /// <summary>Stage.csv 순서상 다음 스테이지 (없거나 잠겨 있으면 null)</summary>
    private static StageData GetNextStage(StageData stage)
    {
        var stages = GlobalInfoStorage.GetAllStageData();
        for (int i = 0; i < stages.Count - 1; i++)
        {
            if (stages[i] == stage)
                return GameManager.Instance.PlayerData.IsStageUnlocked(stages[i + 1]) ? stages[i + 1] : null;
        }

        return null;
    }

    // ---------- 공통 ----------

    private async UniTask<T> OpenPanel<T>(string key) where T : UIBase
    {
        ClosePanel();
        var panel = await UI.OpenUIAsync<T>(key);
        currentPanel = panel;
        return panel;
    }

    private void ClosePanel()
    {
        if (currentPanel != null)
            UI.CloseUI(currentPanel);
        currentPanel = null;
    }

    private async UniTask<T> OpenPopup<T>(string key) where T : UIPopup
    {
        ClosePopup();
        var popup = await UI.OpenUIAsync<T>(key);
        currentPopup = popup;
        return popup;
    }

    private void ClosePopup()
    {
        if (currentPopup != null)
            UI.CloseUI(currentPopup);
        currentPopup = null;
    }

    private void SetScreen(GameScreen screen)
    {
        Screen = screen;
        OnScreenChanged?.Invoke(screen);
    }
}
