/// <summary>
/// 스탯 계산 단계. 최종 스탯 = (기본값 + ΣBase) × (1 + ΣBonus) × (1 + ΣBonusAdd) × (1 + ΣFinal)
/// </summary>
public enum StatStage
{
    Base,       // 기본 가산
    Bonus,      // 배율
    BonusAdd,   // 증폭
    Final,      // 최종
}

/// <summary>
/// 스탯 출처 카테고리. "버프만 제거", "장비만 빼고 계산" 등에 사용한다.
/// </summary>
public enum StatSource
{
    Basic,
    StagePower,
    Equipment,
    Skill,
    Buff,
}

public readonly struct StatModifier
{
    public readonly StatType StatType;
    public readonly StatStage Stage;
    public readonly StatSource Category;
    public readonly float Amount;
    public readonly object Source;

    /// <param name="amount">Base는 더할 값, 그 외 단계는 비율(0.1 = +10%, -0.2 = -20%)</param>
    /// <param name="source">같은 출처의 수정치를 한 번에 제거하기 위한 키 (스킬·버프 인스턴스 등). 없으면 null</param>
    public StatModifier(StatType statType, StatStage stage, StatSource category, float amount, object source = null)
    {
        StatType = statType;
        Stage = stage;
        Category = category;
        Amount = amount;
        Source = source;
    }
}
