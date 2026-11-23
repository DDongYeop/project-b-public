using System.Collections.Generic;
using UnityEngine;

public class TableManager : IManager
{
    private readonly Dictionary<StatType, StatDefinition> statDefinitionDict = new();
    private readonly Dictionary<int, EntityData> entityDict = new();
    private readonly Dictionary<int, StageData> stageDict = new();

    public void Awake()
    {
        LoadStatusTable();
        LoadEntityTable();
        LoadStageTable();
    }

    public void OnDestory()
    {
        statDefinitionDict.Clear();
        entityDict.Clear();
        stageDict.Clear();
    }

    public void Start()
    {
    }

    public bool TryGetStatDefinition(StatType type, out StatDefinition definition) => statDefinitionDict.TryGetValue(type, out definition);

    public bool TryGetEntity(int id, out EntityData entityData) => entityDict.TryGetValue(id, out entityData);

    public bool TryGetStage(int id, out StageData stageData) => stageDict.TryGetValue(id, out stageData);

    // Status.csv: StatType,DefaultValue,Min,Max,Description  (Min/Max가 비어 있으면 제한 없음)
    private void LoadStatusTable()
    {
        statDefinitionDict.Clear();

        var table = Load(TableKey.Status);
        if (table == null)
            return;

        foreach (var row in table.Rows)
        {
            var statType = row.GetEnum("StatType", StatType.None);
            if (statType == StatType.None)
            {
                Debug.LogError($"[CSV] {table.Name} line {row.Line}: invalid StatType.");
                continue;
            }

            var definition = new StatDefinition
            {
                StatType = statType,
                DefaultValue = row.GetFloat("DefaultValue"),
                Min = row.GetFloat("Min", float.NegativeInfinity),
                Max = row.GetFloat("Max", float.PositiveInfinity),
            };

            if (statDefinitionDict.TryAdd(statType, definition) is false)
                Debug.LogError($"[CSV] {table.Name} line {row.Line}: duplicate StatType {statType}.");
        }
    }

    private void LoadEntityTable()
    {
        entityDict.Clear();

        // Entity.csv: Id,Name,PrefabAddress
        var table = Load(TableKey.Entity);
        if (table == null)
            return;

        foreach (var row in table.Rows)
        {
            var entityData = new EntityData
            {
                Id = row.GetInt("Id"),
                Name = row.GetString("Name"),
                PrefabAddress = row.GetString("PrefabAddress"),
            };

            if (entityDict.TryAdd(entityData.Id, entityData) is false)
                Debug.LogError($"[CSV] {table.Name} line {row.Line}: duplicate Id {entityData.Id}.");
        }

        // EntityStat.csv: EntityId,StatType,Value  (없는 스탯은 Status.csv의 DefaultValue)
        var statTable = Load(TableKey.EntityStat);
        if (statTable == null)
            return;

        foreach (var row in statTable.Rows)
        {
            var entityId = row.GetInt("EntityId");
            if (entityDict.TryGetValue(entityId, out var entityData) is false)
            {
                Debug.LogError($"[CSV] {statTable.Name} line {row.Line}: EntityId {entityId} is not in Entity.");
                continue;
            }

            var statType = row.GetEnum("StatType", StatType.None);
            if (statType == StatType.None)
            {
                Debug.LogError($"[CSV] {statTable.Name} line {row.Line}: invalid StatType.");
                continue;
            }

            if (entityData.BaseStat.Values.TryAdd(statType, row.GetFloat("Value")) is false)
                Debug.LogError($"[CSV] {statTable.Name} line {row.Line}: duplicate {statType} for EntityId {entityId}.");
        }
    }

    private void LoadStageTable()
    {
        stageDict.Clear();

        // Stage.csv: Id,Name,StageType,StagePrefabAddress,PlatformPrefabAddress,PlayerPositionX,MonsterHPRate,MonsterAttackRate,MonsterDefenseRate
        var stageTable = Load(TableKey.Stage);
        if (stageTable == null)
            return;

        foreach (var row in stageTable.Rows)
        {
            var stageData = new StageData
            {
                Id = row.GetInt("Id"),
                Name = row.GetString("Name"),
                StageType = row.GetEnum("StageType", StageType.None),
                StagePrefabAddress = row.GetString("StagePrefabAddress"),
                PlatformPrefabAddress = row.GetString("PlatformPrefabAddress"),
                PlayerPositionX = row.GetInt("PlayerPositionX"),
                MonsterHPRate = row.GetFloat("MonsterHPRate", 1f),
                MonsterAttackRate = row.GetFloat("MonsterAttackRate", 1f),
                MonsterDefenseRate = row.GetFloat("MonsterDefenseRate", 1f),
            };

            if (stageDict.TryAdd(stageData.Id, stageData) is false)
                Debug.LogError($"[CSV] {stageTable.Name} line {row.Line}: duplicate Id {stageData.Id}.");
        }

        // StagePlatform.csv: StageId,PlatformIndex,PositionX,PositionY
        var platformTable = Load(TableKey.StagePlatform);
        if (platformTable != null)
        {
            foreach (var row in platformTable.Rows)
            {
                if (TryGetStageForRow(platformTable, row, out var stageData) is false)
                    continue;

                stageData.PlatformSpawnDataList.Add(new PlatformSpawnData
                {
                    PlatformIndex = row.GetInt("PlatformIndex"),
                    Position = new Vector2(row.GetFloat("PositionX"), row.GetFloat("PositionY")),
                });
            }
        }

        // StageWave.csv: StageId,WaveIndex
        var waveTable = Load(TableKey.StageWave);
        if (waveTable != null)
        {
            foreach (var row in waveTable.Rows)
            {
                if (TryGetStageForRow(waveTable, row, out var stageData) is false)
                    continue;

                stageData.StageWaveDataList.Add(new StageWaveData
                {
                    WaveIndex = (byte)row.GetInt("WaveIndex"),
                });
            }

            foreach (var stageData in stageDict.Values)
                stageData.StageWaveDataList.Sort((a, b) => a.WaveIndex.CompareTo(b.WaveIndex));
        }

        // StageWaveMonster.csv: StageId,WaveIndex,EntityId,PositionX
        var monsterTable = Load(TableKey.StageWaveMonster);
        if (monsterTable != null)
        {
            foreach (var row in monsterTable.Rows)
            {
                if (TryGetStageForRow(monsterTable, row, out var stageData) is false)
                    continue;

                var waveIndex = (byte)row.GetInt("WaveIndex");
                var waveData = stageData.StageWaveDataList.Find(x => x.WaveIndex == waveIndex);
                if (waveData == null)
                {
                    Debug.LogError($"[CSV] {monsterTable.Name} line {row.Line}: wave {waveIndex} of stage {stageData.Id} is not in StageWave.");
                    continue;
                }

                var entityId = row.GetInt("EntityId");
                if (entityDict.ContainsKey(entityId) is false)
                    Debug.LogError($"[CSV] {monsterTable.Name} line {row.Line}: EntityId {entityId} is not in Entity.");

                waveData.MonsterSpawnDataList.Add(new MonsterSpawnData
                {
                    EntityId = entityId,
                    PositionX = row.GetInt("PositionX"),
                });
            }
        }
    }

    private bool TryGetStageForRow(CsvTable table, CsvRow row, out StageData stageData)
    {
        var stageId = row.GetInt("StageId");
        if (stageDict.TryGetValue(stageId, out stageData))
            return true;

        Debug.LogError($"[CSV] {table.Name} line {row.Line}: StageId {stageId} is not in Stage.");
        return false;
    }

    private static CsvTable Load(string key)
    {
        var table = GameManager.Instance.Resource.LoadCsv(key);
        if (table == null)
            Debug.LogError($"Table not found. key={key}");

        return table;
    }
}
