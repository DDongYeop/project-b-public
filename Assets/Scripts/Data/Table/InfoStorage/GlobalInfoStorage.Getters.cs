using System.Collections.Generic;

/// <summary>
/// 데이터별 기본 조회: UID로 하나 / 전체.
/// 새 데이터를 추가하면 여기에 두 줄 추가한다:
///   public static XxxData GetXxxData(int uid) => Get&lt;XxxData&gt;(uid);       // UID가 있는 테이블만
///   public static IReadOnlyList&lt;XxxData&gt; GetAllXxxData() => GetAll&lt;XxxData&gt;();
///
/// 그 밖의 조회(부모 Id로 찾기 등)는 전용 저장소에 둔다 → Storages/*InfoStorages.cs
///   GlobalInfoStorage.GetInfoStorage&lt;EntitySkillInfoStorage&gt;().GetListByEntityId(id)
/// </summary>
public static partial class GlobalInfoStorage
{
    // ---------- 스탯 ----------

    public static StatDefinition GetStatDefinition(StatType statType) => TryGet(statType, out StatDefinition data) ? data : null;
    public static IReadOnlyList<StatDefinition> GetAllStatDefinition() => GetAll<StatDefinition>();

    // ---------- 엔티티 ----------

    public static EntityData GetEntityData(int uid) => Get<EntityData>(uid);
    public static IReadOnlyList<EntityData> GetAllEntityData() => GetAll<EntityData>();

    public static IReadOnlyList<EntitySkillData> GetAllEntitySkillData() => GetAll<EntitySkillData>();
    public static IReadOnlyList<EntityStatValueData> GetAllEntityStatValueData() => GetAll<EntityStatValueData>();

    // ---------- 스킬 ----------

    public static SkillData GetSkillData(int uid) => Get<SkillData>(uid);
    public static IReadOnlyList<SkillData> GetAllSkillData() => GetAll<SkillData>();

    public static SkillInstantEffectData GetSkillInstantEffectData(int uid) => Get<SkillInstantEffectData>(uid);
    public static IReadOnlyList<SkillInstantEffectData> GetAllSkillInstantEffectData() => GetAll<SkillInstantEffectData>();

    public static SkillStatChangeEffectData GetSkillStatChangeEffectData(int uid) => Get<SkillStatChangeEffectData>(uid);
    public static IReadOnlyList<SkillStatChangeEffectData> GetAllSkillStatChangeEffectData() => GetAll<SkillStatChangeEffectData>();

    public static IReadOnlyList<SkillFlowStepData> GetAllSkillFlowStepData() => GetAll<SkillFlowStepData>();

    // ---------- 스테이지 ----------

    public static StageData GetStageData(int uid) => Get<StageData>(uid);
    public static IReadOnlyList<StageData> GetAllStageData() => GetAll<StageData>();

    public static IReadOnlyList<StagePlatformData> GetAllStagePlatformData() => GetAll<StagePlatformData>();
    public static IReadOnlyList<StageWaveData> GetAllStageWaveData() => GetAll<StageWaveData>();
    public static IReadOnlyList<StageWaveMonsterData> GetAllStageWaveMonsterData() => GetAll<StageWaveMonsterData>();

    // ---------- 카드 ----------

    public static CardData GetCardData(int uid) => Get<CardData>(uid);
    public static IReadOnlyList<CardData> GetAllCardData() => GetAll<CardData>();

    public static IReadOnlyList<CardLevelData> GetAllCardLevelData() => GetAll<CardLevelData>();

    // ---------- 상점 ----------

    public static ShopData GetShopData(int uid) => Get<ShopData>(uid);
    public static IReadOnlyList<ShopData> GetAllShopData() => GetAll<ShopData>();
}
