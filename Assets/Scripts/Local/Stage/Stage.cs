using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class Stage : MonoBehaviour
{
    private StageData currentStageData = null;
    public StageData CurrentStageData => currentStageData;

    private EntityBaseFSM playerFSM = null;
    private List<EntityBaseFSM> enemyFSMList = new();
    private readonly BattleContext battleContext = new();

    private byte waveIndex = 0;
    public byte WaveIndex => waveIndex;

    [SerializeField] private Transform entitySpawnBaseTransform = null;

    [SerializeField] private Transform platformBaseTransform = null;
    private List<Platform> platformList = new();

    public async UniTask InitializeStage(StageData stageData)
    {
        this.currentStageData = stageData;
        SetWaveIndex(0);

        await SpawnPlatform();
        await SpawnPlayer(stageData.PlayerPositionX);
        await SpawnEnemy();

        StartBattle();
    }

    /// <summary>모든 엔티티가 배치된 뒤 한 번에 전투를 시작한다.</summary>
    private void StartBattle()
    {
        if (playerFSM != null)
            playerFSM.StartBattle(battleContext);

        foreach (var enemyFSM in enemyFSMList)
        {
            if (enemyFSM != null)
                enemyFSM.StartBattle(battleContext);
        }
    }

    private void OnEntityDead(EntityBaseFSM entity)
    {
        if (battleContext.IsAllDead(entity.Team) is false)
            return;

        // @Todo: 다음 웨이브 / 보스 / 승리·패배 처리
        if (entity.Team == Team.Enemy)
            Debug.Log($"[Battle] Wave {waveIndex} clear");
        else
            Debug.Log("[Battle] Player defeated");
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

        GameManager.Instance.Resource.ReleaseInstance(gameObject);
    }

    private async UniTask SpawnPlatform()
    {
        if (currentStageData == null || string.IsNullOrEmpty(currentStageData.PlatformPrefabAddress))
        {
            Debug.LogError("Stage Platform Data is null.");
            return;
        }

        ReleasePlatform();
        foreach (var platformSpawnData in currentStageData.PlatformSpawnDataList)
        {
            var platform = await GameManager.Instance.Resource.InstantiateAsync<Platform>(currentStageData.PlatformPrefabAddress, platformBaseTransform);
            if (platform == null)
                return;

            platform.transform.localPosition = platformSpawnData.Position;
            platform.InitializePlatform(platformSpawnData.PlatformIndex);
            platformList.Add(platform);
        }
    }

    private void ReleasePlatform()
    {
        foreach (var platform in platformList)
        {
            if (platform != null)
                GameManager.Instance.Resource.ReleaseInstance(platform.gameObject);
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

        var playerEntityId = projectSettingData.DefaultPlayerEntityId;
        if (GameManager.Instance.Table.TryGetEntity(playerEntityId, out var playerData) is false)
        {
            Debug.LogError($"Player EntityData is null. EntityId={playerEntityId}");
            return;
        }

        playerFSM = await SpawnEntity(playerData, playerSpawnPositionX, Team.Player);
    }

    private async UniTask SpawnEnemy()
    {
        if (TryGetStageWaveData(out var stageWaveData) is false)
        {
            Debug.LogError($"Stage Wave Data is null. waveIndex={waveIndex}");
            return;
        }
        
        ReleaseMonster();
        foreach (var monsterSpawnData in stageWaveData.MonsterSpawnDataList)
        {
            if (GameManager.Instance.Table.TryGetEntity(monsterSpawnData.EntityId, out var entityData) is false)
            {
                Debug.LogError($"Monster EntityData is null. EntityId={monsterSpawnData.EntityId}");
                continue;
            }

            var enemyFSM = await SpawnEntity(entityData, monsterSpawnData.PositionX, Team.Enemy, GetStagePowerModifiers());
            if (enemyFSM != null)
                enemyFSMList.Add(enemyFSM);
        }
    }

    /// <summary>
    /// 스탯 적용 순서: 엔티티 기본 스탯 → 추가 스탯(StagePower 등) → HP를 가득 채움.
    /// 패시브 스킬은 StartBattle에서 걸린다.
    /// </summary>
    private async UniTask<EntityBaseFSM> SpawnEntity(EntityData entityData, int positionX, Team team, IEnumerable<StatModifier> extraModifiers = null)
    {
        var entityFSM = await GameManager.Instance.Resource.InstantiateAsync<EntityBaseFSM>(entityData.PrefabAddress, entitySpawnBaseTransform);
        if (entityFSM == null)
        {
            Debug.LogError($"Entity prefab is null. EntityId={entityData.Id}, address={entityData.PrefabAddress}");
            return null;
        }

        entityFSM.Initialize(entityData, team);
        if (extraModifiers != null)
        {
            entityFSM.Stats.AddModifiers(extraModifiers);
            entityFSM.Stats.FillHP();
        }

        SetEntityPosition(entityFSM, positionX);
        entityFSM.SetBlockIndex(positionX);

        battleContext.Add(entityFSM);
        entityFSM.OnDead += OnEntityDead;
        return entityFSM;
    }

    private IEnumerable<StatModifier> GetStagePowerModifiers()
    {
        if (currentStageData == null)
            yield break;

        yield return new StatModifier(StatType.MaxHP, StatStage.Final, StatSource.StagePower, currentStageData.MonsterHPRate - 1f);
        yield return new StatModifier(StatType.Attack, StatStage.Final, StatSource.StagePower, currentStageData.MonsterAttackRate - 1f);
        yield return new StatModifier(StatType.Defense, StatStage.Final, StatSource.StagePower, currentStageData.MonsterDefenseRate - 1f);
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

        battleContext.Remove(playerFSM);
        GameManager.Instance.Resource.ReleaseInstance(playerFSM.gameObject);
        playerFSM = null;
    }

    private void ReleaseMonster()
    {
        foreach (var enemyFSM in enemyFSMList)
        {
            if (enemyFSM == null)
                continue;

            battleContext.Remove(enemyFSM);
            GameManager.Instance.Resource.ReleaseInstance(enemyFSM.gameObject);
        }
        
        enemyFSMList.Clear();
    }
}
