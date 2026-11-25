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

    public void Start()
    {
        GameManager.Instance.UI.OpenUI(UIKey.HUDBattle);
        StartDefaultStage();
    }

    private void StartDefaultStage()
    {
        if (GameManager.Instance.ProjectSetting.TryGetData(out var projectSettingData) is false)
        {
            Debug.LogError("Project Setting Data is null.");
            return;
        }

        var stageId = projectSettingData.DefaultStageId;
        var stageData = GlobalInfoStorage.GetStageData(stageId);
        if (stageData == null)
        {
            Debug.LogError($"Default Stage Data not found. StageId: {stageId}. Check ProjectSetting.csv / Stage.csv.");
            return;
        }

        StartStage(stageData).Forget();
    }

    public async UniTask StartStage(StageData stageData)
    {
        ReleaseStage();
        await InstantiateStage(stageData);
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
            Debug.LogError($"StageData \"{stageData.Name}\" StagePrefab is null. address={stageData.StagePrefabAddress}");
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
