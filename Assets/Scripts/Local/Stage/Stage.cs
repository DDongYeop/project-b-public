using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

public partial class Stage : MonoBehaviour
{
    private StageData currentStageData = null;
    public StageData CurrentStageData => currentStageData;

    private EntityBaseFSM playerFSM = null;
    private List<EntityBaseFSM> enemyFSMList = new();

    private byte waveIndex = 0;
    public byte WaveIndex => waveIndex;

    [SerializeField] private Transform entitySpawnBaseTransform = null;

    [SerializeField] private Transform platformBaseTransform = null;
    private List<Platform> platformList = new();

    public async UniTask InitializeStage(StageData stageData)
    {
        this.currentStageData = stageData;
        SetWaveIndex(0);

        SpawnPlatform();
        await SpawnPlayer(stageData.PlayerPositionX);
        await SpawnEnemy();
    }

    private void SetWaveIndex(byte newWaveIndex)
    {
        waveIndex = newWaveIndex;
        GameManager.Instance.Stage.NotifyWaveChanged(waveIndex);
    }

    public void ReleaseStage()
    {
        // @Todo: 차후 Pooling으로 변경
        ReleasePlayer();
        ReleaseMonster();
        ReleasePlatform();

        Destroy(gameObject);
    }

    private void SpawnPlatform()
    {
        if (currentStageData == null || currentStageData.PlatformPrefab == null)
        {
            Debug.LogError("Stage Platform Data is null.");
            return;
        }

        ReleasePlatform();
        foreach (var platformSpawnData in currentStageData.PlatformSpawnDataList)
        {
            var platform = Instantiate(currentStageData.PlatformPrefab, platformBaseTransform);
            platform.transform.localPosition = platformSpawnData.Position;
            platform.InitializePlatform(platformSpawnData.PlatformIndex);
            platformList.Add(platform);
        }
    }

    private void ReleasePlatform()
    {
        if (platformList.IsUnityNull())
            return;

        foreach (var platform in platformList)
        {
            Destroy(platform.gameObject);
        }

        platformList.Clear();
    }

    private async UniTask SpawnPlayer(int playerSpawnPositionX)
    {
        var isGetData = GameManager.Instance.ProjectSetting.TryGetData(out var projectSettingData);
        if (isGetData is false)
        {
            Debug.LogError("Project Setting Data is null.");
            return;
        }

        var playerKey = projectSettingData.DefaultPlayerDataGuid;
        var (playerData, handle) = await GameManager.Instance.Resource.LoadByGuidAsync<EntityData>(playerKey);
        if (playerData == null || playerData.EntityBaseFSM == null)
        {
            Debug.LogError($"Player EntityData is null. guid={playerKey}");
            GameManager.Instance.Resource.Release(handle);
            return;
        }

        playerFSM = Instantiate(playerData.EntityBaseFSM, entitySpawnBaseTransform);
        playerFSM.InitializeStat(playerData.BaseStat);
        GameManager.Instance.Resource.Release(handle);
        SetEntityPosition(playerFSM, playerSpawnPositionX);
    }

    private async UniTask SpawnEnemy()
    {
        if (TryGetStageWaveData(out var stageWaveData) is false)
        {
            Debug.LogError("Project Setting Data is null.");
            return;
        }
        
        ReleaseMonster();
        foreach (var monsterSpawnData in stageWaveData.MonsterSpawnDataList)
        {
            if (monsterSpawnData.EntityData == null || monsterSpawnData.EntityData.EntityBaseFSM == null)
                continue;

            var enemyFSM = Instantiate(monsterSpawnData.EntityData.EntityBaseFSM, entitySpawnBaseTransform);
            enemyFSM.InitializeStat(monsterSpawnData.EntityData.BaseStat);
            SetEntityPosition(enemyFSM, monsterSpawnData.PositionX);
            enemyFSMList.Add(enemyFSM);
        }
    } 

    private bool TryGetStageWaveData(out StageWaveData stageWaveData)
    {
        stageWaveData = null;
        if (currentStageData == null)
            return false;

        stageWaveData = currentStageData.StageWaveDataList.Find(x => x.WaveIndex == waveIndex);
        return stageWaveData != null;
    }

    private void SetEntityPosition(EntityBaseFSM entityBase, int positionX)
    {
        if (entityBase == null)
        {
            Debug.LogError("Entity is null");
            return;
        }

        var platform = platformList.Find(x => x.PlatformIndex == positionX);
        if (platform == null)
        {
            Debug.LogError($"Platform index {positionX} is not found.");
            return;
        }

        entityBase.transform.position = platform.transform.position;
    }

    private void ReleasePlayer()
    {
        if (playerFSM == null)
            return;

        GameManager.Instance.Resource.ReleaseInstance(playerFSM.gameObject);
        playerFSM = null;
    }

    private void ReleaseMonster()
    {
        if (enemyFSMList.IsUnityNull())
            return;

        foreach (var enemyFSM in enemyFSMList)
        {
            Destroy(enemyFSM.gameObject);
        }
        
        enemyFSMList.Clear();
    }
}
