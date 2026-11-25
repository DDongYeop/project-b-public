using System.Collections.Generic;
using UnityEngine;

public class TableManager : IManager
{
    private readonly Dictionary<StatType, StatDefinition> statDefinitionDict = new();
    private readonly Dictionary<int, SkillInstantEffectData> instantEffectDict = new();
    private readonly Dictionary<int, SkillStatChangeEffectData> statChangeEffectDict = new();
    private readonly Dictionary<int, SkillData> skillDict = new();
    private readonly Dictionary<int, EntityData> entityDict = new();
    private readonly Dictionary<int, StageData> stageDict = new();

    public void Awake()
    {
        // 순서 중요: 뒤 테이블이 앞 테이블의 Id를 검사한다.
        LoadStatusTable();
        LoadSkillEffectTable();
        LoadSkillTable();
        LoadEntityTable();
        LoadEntitySkillTable();
        LoadStageTable();
    }

    public void OnDestory()
    {
        statDefinitionDict.Clear();
        instantEffectDict.Clear();
        statChangeEffectDict.Clear();
        skillDict.Clear();
        entityDict.Clear();
        stageDict.Clear();
    }

    public void Start()
    {
    }

    public bool TryGetStatDefinition(StatType type, out StatDefinition definition) => statDefinitionDict.TryGetValue(type, out definition);

    public bool TryGetSkill(int id, out SkillData skillData) => skillDict.TryGetValue(id, out skillData);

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

    // EntitySkill.csv: EntityId,SkillId  (액티브 스킬은 줄 순서대로 우선순위)
    private void LoadEntitySkillTable()
    {
        var table = Load(TableKey.EntitySkill);
        if (table == null)
            return;

        foreach (var row in table.Rows)
        {
            var entityId = row.GetInt("EntityId");
            if (entityDict.TryGetValue(entityId, out var entityData) is false)
            {
                Debug.LogError($"[CSV] {table.Name} line {row.Line}: EntityId {entityId} is not in Entity.");
                continue;
            }

            var skillId = row.GetInt("SkillId");
            if (skillDict.ContainsKey(skillId) is false)
            {
                Debug.LogError($"[CSV] {table.Name} line {row.Line}: SkillId {skillId} is not in Skill.");
                continue;
            }

            entityData.SkillIdList.Add(skillId);
        }
    }

    private void LoadSkillEffectTable()
    {
        instantEffectDict.Clear();
        statChangeEffectDict.Clear();

        // SkillInstantEffect.csv: Id,EffectType,DamageType,Target,Area,Value
        var instantTable = Load(TableKey.SkillInstantEffect);
        if (instantTable != null)
        {
            foreach (var row in instantTable.Rows)
            {
                var data = new SkillInstantEffectData
                {
                    Id = row.GetInt("Id"),
                    EffectType = row.GetEnum("EffectType", InstantEffectType.None),
                    DamageType = row.GetEnum("DamageType", DamageType.Normal),
                    Target = row.GetEnum("Target", SkillTargetType.None),
                    Area = row.GetInt("Area"),
                    Value = row.GetFloat("Value"),
                };

                if (data.EffectType == InstantEffectType.None || data.Target == SkillTargetType.None)
                {
                    Debug.LogError($"[CSV] {instantTable.Name} line {row.Line}: invalid EffectType or Target.");
                    continue;
                }

                if (instantEffectDict.TryAdd(data.Id, data) is false)
                    Debug.LogError($"[CSV] {instantTable.Name} line {row.Line}: duplicate Id {data.Id}.");
            }
        }

        // SkillStatChangeEffect.csv: Id,Target,Area,StatType,StatStage,Value,Duration  (Duration은 턴 수, 0 = 해제될 때까지)
        var statChangeTable = Load(TableKey.SkillStatChangeEffect);
        if (statChangeTable != null)
        {
            foreach (var row in statChangeTable.Rows)
            {
                var data = new SkillStatChangeEffectData
                {
                    Id = row.GetInt("Id"),
                    Target = row.GetEnum("Target", SkillTargetType.None),
                    Area = row.GetInt("Area"),
                    StatType = row.GetEnum("StatType", StatType.None),
                    StatStage = row.GetEnum("StatStage", StatStage.Base),
                    Value = row.GetFloat("Value"),
                    Duration = row.GetInt("Duration"),
                };

                if (data.Target == SkillTargetType.None || data.StatType == StatType.None)
                {
                    Debug.LogError($"[CSV] {statChangeTable.Name} line {row.Line}: invalid Target or StatType.");
                    continue;
                }

                if (statChangeEffectDict.TryAdd(data.Id, data) is false)
                    Debug.LogError($"[CSV] {statChangeTable.Name} line {row.Line}: duplicate Id {data.Id}.");
            }
        }
    }

    private void LoadSkillTable()
    {
        skillDict.Clear();

        // Skill.csv: Id,Name,SkillType,Cost,CoolTurn,Range,EnterDelay
        var skillTable = Load(TableKey.Skill);
        if (skillTable == null)
            return;

        foreach (var row in skillTable.Rows)
        {
            var skillData = new SkillData
            {
                Id = row.GetInt("Id"),
                Name = row.GetString("Name"),
                SkillType = row.GetEnum("SkillType", SkillType.None),
                Cost = row.GetInt("Cost"),
                CoolTurn = row.GetInt("CoolTurn"),
                Range = row.GetInt("Range"),
                EnterDelay = row.GetFloat("EnterDelay"),
            };

            if (skillData.SkillType == SkillType.None)
            {
                Debug.LogError($"[CSV] {skillTable.Name} line {row.Line}: invalid SkillType.");
                continue;
            }

            if (skillDict.TryAdd(skillData.Id, skillData) is false)
                Debug.LogError($"[CSV] {skillTable.Name} line {row.Line}: duplicate Id {skillData.Id}.");
        }

        // SkillFlow.csv: SkillId,Step,TaskType,EffectId,Delay
        var flowTable = Load(TableKey.SkillFlow);
        if (flowTable == null)
            return;

        foreach (var row in flowTable.Rows)
        {
            var skillId = row.GetInt("SkillId");
            if (skillDict.TryGetValue(skillId, out var skillData) is false)
            {
                Debug.LogError($"[CSV] {flowTable.Name} line {row.Line}: SkillId {skillId} is not in Skill.");
                continue;
            }

            var step = new SkillFlowStepData
            {
                Step = row.GetInt("Step"),
                TaskType = row.GetEnum("TaskType", SkillTaskType.None),
                EffectId = row.GetInt("EffectId"),
                Delay = row.GetFloat("Delay"),
            };

            if (TryLinkEffect(step) is false)
            {
                Debug.LogError($"[CSV] {flowTable.Name} line {row.Line}: invalid TaskType {step.TaskType} or EffectId {step.EffectId}.");
                continue;
            }

            skillData.FlowSteps.Add(step);
        }

        foreach (var skillData in skillDict.Values)
        {
            skillData.FlowSteps.Sort((a, b) => a.Step.CompareTo(b.Step));
            if (skillData.FlowSteps.Count == 0)
                Debug.LogWarning($"[CSV] Skill {skillData.Id} has no SkillFlow.");
        }
    }

    private bool TryLinkEffect(SkillFlowStepData step)
    {
        switch (step.TaskType)
        {
            case SkillTaskType.Instant:
                return instantEffectDict.TryGetValue(step.EffectId, out step.InstantEffect);
            case SkillTaskType.StatChange:
                return statChangeEffectDict.TryGetValue(step.EffectId, out step.StatChangeEffect);
            case SkillTaskType.Delay:
                return true;
            default:
                return false;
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
