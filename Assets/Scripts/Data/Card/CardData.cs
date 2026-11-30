// 값은 Card.csv / CardLevel.csv의 Rarity 컬럼에 이름 그대로 쓰인다.
public enum CardRarity
{
    None = 0,
    Common = 1,
    Rare = 2,
    Epic = 3,
    Legendary = 4,
}

/// <summary>
/// 플레이어가 덱에 넣을 수 있는 카드 (Card.csv). Id = Skill.csv의 Id (카드가 하는 일은 스킬이 정한다).
/// </summary>
[Table("Card.csv")]
public class CardData : ITableValidatable
{
    [TableRef(typeof(SkillData))] public int Id;
    public CardRarity Rarity = CardRarity.None;

    /// <summary>이 스테이지를 클리어하면 보상으로 나오기 시작한다. 0 = 처음부터</summary>
    public int UnlockStageId;

    /// <summary>처음 시작할 때 갖고 있는 카드 (시작 덱)</summary>
    public bool IsStarter;

    public string Description = string.Empty;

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
/// 카드 레벨업 비용 (CardLevel.csv). Level에서 Level+1로 올릴 때 필요한 카드 장수와 골드.
/// 등급별로 마지막 행의 Level+1이 최대 레벨이다.
/// </summary>
[Table("CardLevel.csv")]
public class CardLevelData : ITableValidatable
{
    public CardRarity Rarity = CardRarity.None;
    public int Level;
    public int RequiredCards;
    public int Gold;

    public string Validate() => Rarity == CardRarity.None || Level < 1 ? "invalid Rarity or Level" : null;
}
