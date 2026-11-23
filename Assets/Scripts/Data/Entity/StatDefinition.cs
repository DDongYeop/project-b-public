/// <summary>
/// 스탯 정의 (Status.csv). 기본값과 최솟값·최댓값 제한.
/// </summary>
public class StatDefinition
{
    public StatType StatType;
    public float DefaultValue;
    public float Min = float.NegativeInfinity;
    public float Max = float.PositiveInfinity;
}
