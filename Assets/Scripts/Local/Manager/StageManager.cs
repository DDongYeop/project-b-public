using Cysharp.Threading.Tasks;
using UnityEngine;

public class StageManager : IManager
{
    private Stage stage = null;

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

        stage.InitializeStage(stageData).Forget();
    }
}
