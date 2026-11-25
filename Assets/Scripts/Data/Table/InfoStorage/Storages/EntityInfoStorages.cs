using System.Collections.Generic;

// 엔티티 관련 전용 저장소. InfoStorage<T>를 상속하면 GlobalInfoStorage가 자동으로 이걸 쓴다.
// 사용: GlobalInfoStorage.GetInfoStorage<EntitySkillInfoStorage>().GetListByEntityId(id)

/// <summary>EntitySkill.csv</summary>
public class EntitySkillInfoStorage : InfoStorage<EntitySkillData>
{
    /// <summary>엔티티가 가진 스킬 (줄 순서 = 액티브 스킬 우선순위)</summary>
    public IReadOnlyList<EntitySkillData> GetListByEntityId(int entityId) => GetAllBy(nameof(EntitySkillData.EntityId), entityId);
}

/// <summary>EntityStat.csv</summary>
public class EntityStatValueInfoStorage : InfoStorage<EntityStatValueData>
{
    public IReadOnlyList<EntityStatValueData> GetListByEntityId(int entityId) => GetAllBy(nameof(EntityStatValueData.EntityId), entityId);
}
