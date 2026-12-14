/// <summary>Shop 탭 한 줄. 필드는 구글 시트에서 자동 생성 (sheet-sync 구역). 메서드·속성은 구역 밖에 쓴다.</summary>
[Table("Shop.csv")]
public class ShopData : ITableValidatable
{
    // <sheet-sync tab="Shop"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>상품 Id</summary>
    public int Id;

    /// <summary>상품 이름</summary>
    public string Name = string.Empty;

    /// <summary>골드 가격</summary>
    public int Price;

    /// <summary>나오는 카드 장수 (해금된 카드 중에서)</summary>
    public int CardCount;

    /// <summary>이 등급 이상 1장 보장 (None = 보장 없음)</summary>
    public CardRarity GuaranteedRarity = CardRarity.None;

    /// <summary>상점에 보이는 설명</summary>
    public string Description = string.Empty;
    // </sheet-sync>

    public string Validate()
    {
        if (Price < 0)
            return "Price must be 0 or more";
        if (CardCount <= 0)
            return "CardCount must be 1 or more";
        return null;
    }
}
