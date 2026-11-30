/// <summary>회피 자세. SkillInstantEffect.csv의 Evade 효과 Value와 같은 값.</summary>
public enum EvadeType
{
    None = 0,
    Jump = 1,   // 붙어서(1칸 이내) 하는 공격을 피한다
    Duck = 2,   // 떨어져서(2칸 이상) 하는 공격을 피한다
}

/// <summary>줄별 그리기 순서. 아래 줄(카메라 쪽)일수록 앞에 그린다.</summary>
public static class BattleSorting
{
    public const int MaxLanes = 8;
    public const int LaneOrderStep = 10;

    /// <summary>발판은 같은 줄 캐릭터보다 뒤</summary>
    public static int GetPlatformOrder(int lane) => (MaxLanes - lane) * LaneOrderStep - 5;
}
