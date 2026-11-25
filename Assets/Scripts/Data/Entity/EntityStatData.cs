using System.Collections.Generic;

// 값은 CSV(Status.csv, EntityStat.csv)의 StatType 컬럼에 이름 그대로 쓰인다. 이름을 바꾸면 CSV도 같이 바꿔야 한다.
public enum StatType
{
    None = 0,

    // 기본
    MaxHP = 1,
    Attack = 2,
    Defense = 3,

    // 속도·쿨타임 (배율, 기본 1)
    AttackSpeed = 10,
    MoveSpeed = 11,
    CoolDownSpeed = 12,

    // 확률 (0~1)
    CritRate = 20,
    SkillCritRate = 21,
    ComboRate = 22,
    CounterRate = 23,
    StunRate = 24,
    StunResist = 25,
    Miss = 26,
    MissResist = 27,

    // 피해 증가 (배율)
    NormalDMG = 40,
    SkillDMG = 41,
    ComboDMG = 42,
    CounterDMG = 43,
    CritDMG = 44,
    SkillCritDMG = 45,
    BossDMG = 46,

    // 피해 감소 (0~1)
    NormalDMGResist = 60,
    SkillDMGResist = 61,
    ComboDMGResist = 62,
    CounterDMGResist = 63,
    CritDMGResist = 64,
    BossDMGResist = 65,
    AllDMGResist = 66,

    // 회복
    Recovery = 80,
    HealRate = 81,
}

/// <summary>
/// 엔티티 하나의 기본 스탯 묶음 (EntityStat.csv). 없는 스탯은 Status.csv의 DefaultValue를 쓴다.
/// </summary>
public class EntityStatData
{
    public readonly Dictionary<StatType, float> Values = new();

    /// <summary>EntityStat.csv에서 이 엔티티의 줄들을 모은다.</summary>
    public static EntityStatData FromTable(int entityId)
    {
        var data = new EntityStatData();
        foreach (var row in GlobalInfoStorage.GetInfoStorage<EntityStatValueInfoStorage>().GetListByEntityId(entityId))
            data.Values[row.StatType] = row.Value;
        return data;
    }

    public bool TryGetValue(StatType type, out float value) => Values.TryGetValue(type, out value);
}
