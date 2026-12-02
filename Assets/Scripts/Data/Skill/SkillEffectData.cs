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
/// 즉발 효과 (SkillInstantEffect 탭). 피해·회복·이동처럼 한 번에 끝나는 효과.
/// </summary>
[Table("SkillInstantEffect.csv")]
public class SkillInstantEffectData : ITableValidatable
{
    // <sheet-sync tab="SkillInstantEffect"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    public int Id;

    /// <summary>Damage · Heal · Move · LaneShift · Evade</summary>
    public InstantEffectType EffectType;

    /// <summary>Normal · Skill (비우면 Normal)</summary>
    public DamageType DamageType = DamageType.Normal;

    /// <summary>대상</summary>
    public SkillTargetType Target;

    /// <summary>범위 (기준 대상 주변 블럭·줄 수. 0 = 1명)</summary>
    public int Area;

    /// <summary>값 (Damage 배율 · Heal 공격력 비율 · Move 칸 수 · LaneShift +1/-1/0 · Evade 1 점프/2 숙이기)</summary>
    public float Value;
    // </sheet-sync>

    public string Validate()
        => EffectType == InstantEffectType.None || Target == SkillTargetType.None ? "invalid EffectType or Target" : null;
}

/// <summary>
/// 스탯 변경 효과 (SkillStatChangeEffect 탭). 버프·디버프.
/// </summary>
[Table("SkillStatChangeEffect.csv")]
public class SkillStatChangeEffectData : ITableValidatable
{
    // <sheet-sync tab="SkillStatChangeEffect"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    public int Id;

    /// <summary>대상</summary>
    public SkillTargetType Target;

    /// <summary>범위 (SkillInstantEffect와 같음)</summary>
    public int Area;

    /// <summary>스탯</summary>
    public StatType StatType;

    /// <summary>Base는 더하기 · 그 외는 비율</summary>
    public StatStage StatStage = StatStage.Base;

    /// <summary>값 (Bonus 0.2 = +20%)</summary>
    public float Value;

    /// <summary>지속 턴 (대상 턴 끝마다 -1. 0 이하 = 영구 · 패시브용)</summary>
    public int Duration;
    // </sheet-sync>

    public string Validate()
        => Target == SkillTargetType.None || StatType == StatType.None ? "invalid Target or StatType" : null;
}
