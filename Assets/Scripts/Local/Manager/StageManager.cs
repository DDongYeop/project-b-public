using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StageManager : IManager
{
    private Stage stage = null;

    public event Action<StageData> OnStageChanged = null;
    public event Action<byte> OnWaveChanged = null;

    /// <summary>전투가 시작되면 그 BattleController, 스테이지가 내려가면 null</summary>
    public event Action<BattleController> OnBattleStarted = null;
    public BattleController CurrentBattle { get; private set; }

    public void Awake()
    {
    }

    public void OnDestory()
    {
    }

    /// <summary>지금 진행 중인 스테이지 (없으면 null)</summary>
    public StageData CurrentStageData { get; private set; }

    public void Start()
    {
        // 스테이지는 로비에서 고르면 FlowManager가 StartStage로 시작한다.
    }

    /// <summary>ProjectSetting.csv의 DefaultStageId 스테이지 (없으면 null)</summary>
    public StageData GetDefaultStageData()
    {
        if (GameManager.Instance.ProjectSetting.TryGetData(out var projectSettingData) is false)
            return null;

        return GlobalInfoStorage.GetStageData(projectSettingData.DefaultStageId);
    }

    /// <summary>스테이지를 띄우고 전투를 시작한다. 이미 있던 스테이지는 내린다 (다시하기).</summary>
    public async UniTask StartStage(StageData stageData)
    {
        ExitStage();
        CurrentStageData = stageData;
        await InstantiateStage(stageData);
    }

    /// <summary>스테이지를 내린다 (로비로 나갈 때).</summary>
    public void ExitStage()
    {
        CurrentStageData = null;
        ReleaseStage();
    }

    private void ReleaseStage()
    {
        if (stage == null)
            return;

        stage.ReleaseStage();
        stage = null;
    }
    
    private async UniTask InstantiateStage(StageData stageData)
    {
        stage = await GameManager.Instance.Resource.InstantiateAsync<Stage>(stageData.StagePrefabAddress);
        
        if (stage == null)
        {
            Log.Error(LogCategory.Stage, $"StageData \"{stageData.Name}\" StagePrefab is null. address={stageData.StagePrefabAddress}");
            return;
        }

        OnStageChanged?.Invoke(stageData);
        await stage.InitializeStage(stageData);
    }

    public void NotifyWaveChanged(byte waveIndex)
    {
        OnWaveChanged?.Invoke(waveIndex);
    }

    public void NotifyBattleStarted(BattleController battleController)
    {
        CurrentBattle = battleController;
        OnBattleStarted?.Invoke(battleController);
    }
}
