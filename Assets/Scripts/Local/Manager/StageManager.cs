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
