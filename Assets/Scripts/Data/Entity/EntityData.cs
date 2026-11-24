using System.Collections.Generic;

public class EntityData
{
    public int Id;
    public string Name = string.Empty;
    public string PrefabAddress = string.Empty;

    public EntityStatData BaseStat = new();

    /// <summary>EntitySkill.csv 순서. 액티브 스킬은 이 순서대로 발동 우선순위를 가진다.</summary>
    public readonly List<int> SkillIdList = new();
}
