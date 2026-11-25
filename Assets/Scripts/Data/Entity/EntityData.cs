/// <summary>Entity.csv</summary>
[Table("Entity.csv")]
public class EntityData
{
    public int Id;
    public string Name = string.Empty;
    public string PrefabAddress = string.Empty;
}

/// <summary>EntityStat.csv: 엔티티의 기본 스탯 한 줄. 없는 스탯은 Status.csv의 DefaultValue.</summary>
[Table("EntityStat.csv")]
public class EntityStatValueData : ITableValidatable
{
    [TableRef(typeof(EntityData))] public int EntityId;
    public StatType StatType = StatType.None;
    public float Value;

    public string Validate() => StatType == StatType.None ? "invalid StatType" : null;
}

/// <summary>EntitySkill.csv: 엔티티가 가진 스킬 한 줄. 줄 순서 = 액티브 스킬 우선순위.</summary>
[Table("EntitySkill.csv")]
public class EntitySkillData
{
    [TableRef(typeof(EntityData))] public int EntityId;
    [TableRef(typeof(SkillData))] public int SkillId;
}
