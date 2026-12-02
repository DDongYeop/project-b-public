/// <summary>
/// 스탯 정의 (Status 탭). 기본값과 최솟값·최댓값 제한.
/// </summary>
[Table("Status.csv")]
public class StatDefinition : ITableValidatable
{
    // <sheet-sync tab="Status"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    [UID] public StatType StatType;

    /// <summary>기본값</summary>
    public float DefaultValue;

    /// <summary>최솟값 (비우면 제한 없음)</summary>
    public float Min = float.NegativeInfinity;

    /// <summary>최댓값 (비우면 제한 없음)</summary>
    public float Max = float.PositiveInfinity;

    /// <summary>설명</summary>
    public string Description = string.Empty;
    // </sheet-sync>

    public string Validate() => StatType == StatType.None ? "invalid StatType" : null;
}
