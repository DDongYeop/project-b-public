// 값은 SkillInstantEffect.csv / SkillStatChangeEffect.csv의 Target 컬럼에 이름 그대로 쓰인다.
public enum SkillTargetType
{
    None = 0,
    Self = 1,           // 시전자
    FrontEnemy = 2,     // 가장 가까운 적
    BackEnemy = 3,      // 가장 먼 적
    RandomEnemy = 4,    // 살아 있는 적 중 무작위
    AllEnemy = 5,       // 살아 있는 적 전체 (Area 무시)
}

// 값은 SkillInstantEffect.csv의 EffectType 컬럼에 이름 그대로 쓰인다.
public enum InstantEffectType
{
    None = 0,
    Damage = 1,     // Value = 스킬 피해 배율 (DamageFormula의 skillRate)
    Heal = 2,       // Value = 시전자 공격력 대비 회복 비율
    Move = 3,       // Value = 이동 블럭 수. 시전자가 바라보는 방향 기준 +앞 / -뒤 (대상에게 쓰면 넉백·당기기)
    LaneShift = 4,  // 줄 이동. Value = +1 위 / -1 아래 / 0 가장 가까운 적의 줄 쪽으로 한 칸 (몬스터 추적용)
    Evade = 5,      // 회피 자세 (자기 다음 차례까지). Value = 1 점프(근접 공격 회피) / 2 숙이기(원거리 공격 회피)
}

/// <summary>
/// 즉발 효과 (SkillInstantEffect.csv). 피해·회복·이동처럼 한 번에 끝나는 효과.
/// </summary>
[Table("SkillInstantEffect.csv")]
public class SkillInstantEffectData : ITableValidatable
{
    public int Id;
    public InstantEffectType EffectType = InstantEffectType.None;
    public DamageType DamageType = DamageType.Normal;
    public SkillTargetType Target = SkillTargetType.None;

    /// <summary>범위(블럭 수). 기준 대상에서 앞뒤로 이 거리 안에 있는 같은 편도 맞는다. 0이면 기준 대상 1명.</summary>
    public int Area;

    public float Value;

    public string Validate()
        => EffectType == InstantEffectType.None || Target == SkillTargetType.None ? "invalid EffectType or Target" : null;
}

/// <summary>
/// 스탯 변경 효과 (SkillStatChangeEffect.csv). 버프·디버프.
/// </summary>
[Table("SkillStatChangeEffect.csv")]
public class SkillStatChangeEffectData : ITableValidatable
{
    public int Id;
    public SkillTargetType Target = SkillTargetType.None;

    /// <summary>범위(블럭 수). SkillInstantEffectData.Area와 같다.</summary>
    public int Area;

    public StatType StatType = StatType.None;
    public StatStage StatStage = StatStage.Base;

    /// <summary>Base 단계는 더할 값, 그 외 단계는 비율(0.2 = +20%)</summary>
    public float Value;

    /// <summary>지속 턴 수. 대상의 턴이 끝날 때마다 1씩 줄어든다. 0 이하면 해제될 때까지 유지 (패시브용)</summary>
    public int Duration;

    public string Validate()
        => Target == SkillTargetType.None || StatType == StatType.None ? "invalid Target or StatType" : null;
}
