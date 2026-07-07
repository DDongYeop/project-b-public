using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StageManager : IManager
{
    private Stage stage = null;

    public event Action<StageData> OnStageChanged = null;
    public event Action<byte> OnWaveChanged = null;

    public void Awake()
    {
    }

    public void OnDestory()
    {
    }

    public void Start()
    {
        StartDefaultStage().Forget();
    }

    private async UniTaskVoid StartDefaultStage()
    {
        if (GameManager.Instance.ProjectSetting.TryGetData(out var projectSettingData) is false)
        {
            Debug.LogError("Project Setting Data is null.");
            return;
        }

        var guid = projectSettingData.DefaultStageDataGuid;
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogError("Default Stage Data Guid is empty. Check ProjectSetting.");
            return;
        }

        var (stageData, _) = await GameManager.Instance.Resource.LoadByGuidAsync<StageData>(guid);
        if (stageData == null)
        {
            Debug.LogError($"Default Stage Data not found. Guid: {guid}");
            return;
        }

        StartStage(stageData);
    }

    public void StartStage(StageData stageData)
    {
        ReleaseStage();
        InstantiateStage(stageData);
    }
    
    private void ReleaseStage()
    {
        if (stage == null)
            return;

        stage.ReleaseStage();
        stage = null;
    }
    
    private void InstantiateStage(StageData stageData)
    {
        stage = GameObject.Instantiate(stageData.StagePrefab);
        
        if (stage == null)
        {
            Debug.LogError($"StageData \"{stageData.name}\" is StagePrefab is null");
            return;
        }

        OnStageChanged?.Invoke(stageData);
        stage.InitializeStage(stageData).Forget();
    }

    public void NotifyWaveChanged(byte waveIndex)
    {
        OnWaveChanged?.Invoke(waveIndex);
    }
}
