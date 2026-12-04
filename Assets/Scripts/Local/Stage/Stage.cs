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
    private BattleController battleController = null;
    private BattleCamera battleCamera = null;
    private BattleFeedback battleFeedback = null;
    public BattleController BattleController => battleController;

    private byte waveIndex = 0;
    public byte WaveIndex => waveIndex;

    [SerializeField] private Transform entitySpawnBaseTransform = null;

    [SerializeField] private Transform platformBaseTransform = null;
    private List<Platform> platformList = new();

    public async UniTask InitializeStage(StageData stageData)
    {
        this.currentStageData = stageData;
        SetWaveIndex(0);

        if (GameManager.Instance.ProjectSetting.TryGetData(out var laneSetting))
            battleContext.SetLanes(laneSetting.LaneCount, laneSetting.LaneSpacing);

        await SpawnPlatform();
        await SpawnPlayer(stageData.PlayerPositionX);
        await SpawnEnemy();

        StartBattle();
    }

    /// <summary>모든 엔티티가 배치된 뒤 전투(턴 진행)를 시작한다.</summary>
    private void StartBattle()
    {
        if (playerFSM == null)
        {
            Log.Error(LogCategory.Stage, "Player is null. Battle cannot start.");
            return;
        }

        if (GameManager.Instance.ProjectSetting.TryGetData(out var setting) is false)
        {
            Log.Error(LogCategory.Stage, "Project Setting Data is null.");
            return;
        }

        battleController = new BattleController(battleContext, setting, destroyCancellationToken);
        battleController.OnWaveCleared += () => NextWave().Forget();
        battleController.StartBattle(playerFSM);
        battleController.StartWave(enemyFSMList);

        GameManager.Instance.Stage.NotifyBattleStarted(battleController);
        battleCamera = new BattleCamera(Camera.main);
        battleFeedback?.Dispose();
        battleFeedback = new BattleFeedback(battleCamera, transform, destroyCancellationToken);
    }

    private void LateUpdate()
    {
        if (battleController != null)
            battleCamera?.Update(battleContext);
    }

    private async UniTaskVoid NextWave()
    {
        Log.Info(LogCategory.Battle, $"Wave {waveIndex} clear");
        ReleaseMonster();

        var nextWaveIndex = (byte)(waveIndex + 1);
        if (GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().HasWave(currentStageData.Id, nextWaveIndex) is false)
        {
            Log.Info(LogCategory.Battle, "Stage clear");
            battleController.CompleteStage();
            return;
        }

        SetWaveIndex(nextWaveIndex);

        // 웨이브마다 플레이어를 시작 칸(가운데 줄)으로 되돌리고 조금 회복한다.
        // 앞으로 나간 상태로 두면 몬스터가 플레이어 뒤쪽에 생겨서 반대 방향으로 걸어가 버린다.
        if (playerFSM != null && playerFSM.IsDead is false)
        {
            playerFSM.MoveTo(currentStageData.PlayerPositionX, battleContext.MiddleLane);
            if (GameManager.Instance.ProjectSetting.TryGetData(out var setting) && setting.WaveClearHealRate > 0f)
                playerFSM.Stats.Heal(playerFSM.Stats.MaxHP * setting.WaveClearHealRate);
        }

        await SpawnEnemy();
        battleController.StartWave(enemyFSMList);
    }

    private void SetWaveIndex(byte newWaveIndex)
    {
        waveIndex = newWaveIndex;
        GameManager.Instance.Stage.NotifyWaveChanged(waveIndex);
    }

    public void ReleaseStage()
    {
        battleFeedback?.Dispose();
        battleFeedback = null;

        // @Todo: 차후 Pooling으로 변경
        battleController?.EndBattle();
        battleController = null;
        GameManager.Instance.Stage.NotifyBattleStarted(null);

        ReleasePlayer();
        ReleaseMonster();
        ReleasePlatform();

        GameManager.Instance.Resource.ReleaseInstance(gameObject);
    }

    private async UniTask SpawnPlatform()
    {
        if (currentStageData == null || string.IsNullOrEmpty(currentStageData.PlatformPrefabAddress))
        {
            Log.Error(LogCategory.Stage, "Stage Platform Data is null.");
            return;
        }

        ReleasePlatform();
        foreach (var platformSpawnData in GlobalInfoStorage.GetInfoStorage<StagePlatformInfoStorage>().GetListByStageId(currentStageData.Id))
        {
            // 줄마다 발판 하나씩. CSV 위치 = 가운데 줄
            for (int lane = 0; lane < battleContext.LaneCount; lane++)
            {
                var platform = await GameManager.Instance.Resource.InstantiateAsync<Platform>(currentStageData.PlatformPrefabAddress, platformBaseTransform);
                if (platform == null)
                    return;

                platform.transform.localPosition = (Vector3)platformSpawnData.Position + Vector3.up * battleContext.GetLaneOffset(lane);
                platform.InitializePlatform(platformSpawnData.PlatformIndex);
                platform.SetSortingOrder(BattleSorting.GetPlatformOrder(lane));
                platformList.Add(platform);

                if (lane == battleContext.MiddleLane)
                    battleContext.SetBlock(platformSpawnData.PlatformIndex, platform.transform.position);
            }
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
            Log.Error(LogCategory.Stage, "Project Setting Data is null.");
            return;
        }

        var playerEntityId = projectSettingData.DefaultPlayerEntityId;
        var playerData = GlobalInfoStorage.GetEntityData(playerEntityId);
        if (playerData == null)
        {
            Log.Error(LogCategory.Stage, $"Player EntityData is null. EntityId={playerEntityId}");
            return;
        }

        playerFSM = await SpawnEntity(playerData, playerSpawnPositionX, battleContext.MiddleLane, Team.Player);
        if (playerFSM != null)
            playerFSM.SetCards(GetDeckCards());
    }

    /// <summary>저장된 배틀 덱 → (스킬, 레벨, 배율). 덱 순서 그대로.</summary>
    private static IEnumerable<(SkillData, int, float)> GetDeckCards()
    {
        var playerData = GameManager.Instance.PlayerData;
        foreach (var cardId in playerData.Deck)
        {
            var skill = GlobalInfoStorage.GetSkillData(cardId);
            if (skill == null)
            {
                Log.Error(LogCategory.Stage, $"Deck card skill is null. CardId={cardId}");
                continue;
            }

            int level = playerData.GetCardLevel(cardId);
            yield return (skill, level, PlayerDataManager.GetPowerRate(level));
        }
    }

    private async UniTask SpawnEnemy()
    {
        if (currentStageData == null || GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().HasWave(currentStageData.Id, waveIndex) is false)
        {
            Log.Error(LogCategory.Stage, $"Stage Wave Data is null. waveIndex={waveIndex}");
            return;
        }

        ReleaseMonster();
        foreach (var monsterSpawnData in GlobalInfoStorage.GetInfoStorage<StageWaveMonsterInfoStorage>().GetListByWave(currentStageData.Id, waveIndex))
        {
            var entityData = GlobalInfoStorage.GetEntityData(monsterSpawnData.EntityId);
            if (entityData == null)
            {
                Log.Error(LogCategory.Stage, $"Monster EntityData is null. EntityId={monsterSpawnData.EntityId}");
                continue;
            }

            int lane = battleContext.IsValidLane(monsterSpawnData.Lane) ? monsterSpawnData.Lane : battleContext.MiddleLane;
            var blockIndex = FindSpawnBlock(monsterSpawnData.PositionX, lane);
            var enemyFSM = await SpawnEntity(entityData, blockIndex, lane, Team.Enemy, GetStagePowerModifiers());
            if (enemyFSM != null)
                enemyFSMList.Add(enemyFSM);
        }
    }

    /// <summary>
    /// 스탯 적용 순서: 엔티티 기본 스탯 → 추가 스탯(StagePower 등) → HP를 가득 채움.
    /// 패시브 스킬은 StartBattle에서 걸린다.
    /// </summary>
    private async UniTask<EntityBaseFSM> SpawnEntity(EntityData entityData, int positionX, int lane, Team team, IEnumerable<StatModifier> extraModifiers = null)
    {
        var entityFSM = await GameManager.Instance.Resource.InstantiateAsync<EntityBaseFSM>(entityData.PrefabAddress, entitySpawnBaseTransform);
        if (entityFSM == null)
        {
            Log.Error(LogCategory.Stage, $"Entity prefab is null. EntityId={entityData.Id}, address={entityData.PrefabAddress}");
            return null;
        }

        entityFSM.Initialize(entityData, team);
        if (extraModifiers != null)
        {
            entityFSM.Stats.AddModifiers(extraModifiers);
            entityFSM.Stats.FillHP();
        }

        entityFSM.SetCell(positionX, lane);
        SetEntityPosition(entityFSM, positionX, lane);

        battleContext.Add(entityFSM);
        return entityFSM;
    }

    /// <summary>원하는 블럭이 차 있으면(플레이어가 와 있는 등) 같은 줄에서 가장 가까운 빈 블럭. 뒤쪽(+X)을 먼저 본다.</summary>
    private int FindSpawnBlock(int desiredBlock, int lane)
    {
        if (battleContext.IsWalkable(desiredBlock, lane))
            return desiredBlock;

        for (int offset = 1; offset <= platformList.Count; offset++)
        {
            if (battleContext.IsWalkable(desiredBlock + offset, lane))
                return desiredBlock + offset;
            if (battleContext.IsWalkable(desiredBlock - offset, lane))
                return desiredBlock - offset;
        }

        Log.Error(LogCategory.Stage, $"No empty block to spawn near {desiredBlock}.");
        return desiredBlock;
    }

    private IEnumerable<StatModifier> GetStagePowerModifiers()
    {
        if (currentStageData == null)
            yield break;

        yield return new StatModifier(StatType.MaxHP, StatStage.Final, StatSource.StagePower, currentStageData.MonsterHPRate - 1f);
        yield return new StatModifier(StatType.Attack, StatStage.Final, StatSource.StagePower, currentStageData.MonsterAttackRate - 1f);
        yield return new StatModifier(StatType.Defense, StatStage.Final, StatSource.StagePower, currentStageData.MonsterDefenseRate - 1f);
    }

    private void SetEntityPosition(EntityBaseFSM entityBase, int positionX, int lane)
    {
        if (entityBase == null)
        {
            Log.Error(LogCategory.Stage, "Entity is null");
            return;
        }

        if (battleContext.TryGetCellPosition(positionX, lane, out var position) is false)
        {
            Log.Error(LogCategory.Stage, $"Platform index {positionX} is not found.");
            return;
        }

        entityBase.transform.position = position;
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

    private void OnDestroy()
    {
        battleFeedback?.Dispose();
        battleFeedback = null;
    }
}
