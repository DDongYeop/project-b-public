/// <summary>Entity 탭</summary>
[Table("Entity.csv")]
public class EntityData
{
    // <sheet-sync tab="Entity"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    public int Id;

    /// <summary>이름</summary>
    public string Name = string.Empty;

    /// <summary>프리팹 주소 (Addressables)</summary>
    public string PrefabAddress = string.Empty;
    // </sheet-sync>
}

/// <summary>EntityStat 탭: 엔티티의 기본 스탯 한 줄. 없는 스탯은 Status 탭의 DefaultValue.</summary>
[Table("EntityStat.csv")]
public class EntityStatValueData : ITableValidatable
{
    // <sheet-sync tab="EntityStat"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>엔티티</summary>
    [TableRef(typeof(EntityData))] public int EntityId;

    /// <summary>스탯 (Status 탭)</summary>
    public StatType StatType;

    /// <summary>기본값</summary>
    public float Value;
    // </sheet-sync>

    public string Validate() => StatType == StatType.None ? "invalid StatType" : null;
}

/// <summary>EntitySkill 탭: 엔티티가 가진 스킬 한 줄. 줄 순서 = 액티브 스킬 우선순위.</summary>
[Table("EntitySkill.csv")]
public class EntitySkillData
{
    // <sheet-sync tab="EntitySkill"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>엔티티</summary>
    [TableRef(typeof(EntityData))] public int EntityId;

    /// <summary>스킬 (줄 순서 = 액티브 스킬 우선순위)</summary>
    [TableRef(typeof(SkillData))] public int SkillId;
    // </sheet-sync>
}
