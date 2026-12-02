// 값은 Card / CardLevel 탭의 Rarity 컬럼에 이름 그대로 쓰인다.
public enum CardRarity
{
    None = 0,
    Common = 1,
    Rare = 2,
    Epic = 3,
    Legendary = 4,
}

/// <summary>
/// 플레이어가 덱에 넣을 수 있는 카드 (Card 탭). Id = Skill의 Id (카드가 하는 일은 스킬이 정한다).
/// </summary>
[Table("Card.csv")]
public class CardData : ITableValidatable
{
    // <sheet-sync tab="Card"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>스킬 Id (카드가 하는 일)</summary>
    [TableRef(typeof(SkillData))] public int Id;

    /// <summary>Common · Rare · Epic · Legendary</summary>
    public CardRarity Rarity;

    /// <summary>이 스테이지를 깨면 보상으로 나옴 (0 = 처음부터)</summary>
    public int UnlockStageId;

    /// <summary>시작할 때 갖고 있는 카드</summary>
    public bool IsStarter;

    /// <summary>카드 설명</summary>
    public string Description = string.Empty;
    // </sheet-sync>

    public SkillData Skill => GlobalInfoStorage.GetSkillData(Id);

    public string Validate()
    {
        if (Rarity == CardRarity.None)
            return "invalid Rarity";
        if (UnlockStageId != 0 && GlobalInfoStorage.GetStageData(UnlockStageId) == null)
            return $"UnlockStageId {UnlockStageId} is not in StageData";
        if (Skill is { SkillType: SkillType.Passive })
            return "Passive skill cannot be a card";
        return null;
    }
}

/// <summary>
/// 카드 레벨업 비용 (CardLevel 탭). Level에서 Level+1로 올릴 때 필요한 카드 장수와 골드.
/// 등급별로 마지막 행의 Level+1이 최대 레벨이다.
/// </summary>
[Table("CardLevel.csv")]
public class CardLevelData : ITableValidatable
{
    // <sheet-sync tab="CardLevel"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>등급</summary>
    public CardRarity Rarity;

    /// <summary>현재 레벨 (이 레벨 → 다음 레벨 비용)</summary>
    public int Level;

    /// <summary>필요한 카드 장수</summary>
    public int RequiredCards;

    /// <summary>필요한 골드</summary>
    public int Gold;
    // </sheet-sync>

    public string Validate() => Rarity == CardRarity.None || Level < 1 ? "invalid Rarity or Level" : null;
}
