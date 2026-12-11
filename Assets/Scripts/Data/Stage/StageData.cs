public enum StageType
{
    None = 0,
    Adventure = 1,
}

/// <summary>Stage 탭</summary>
[Table("Stage.csv")]
public class StageData
{
    // <sheet-sync tab="Stage"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    public int Id;

    /// <summary>이름</summary>
    public string Name = string.Empty;

    /// <summary>스테이지 종류</summary>
    public StageType StageType;

    /// <summary>스테이지 프리팹 주소</summary>
    public string StagePrefabAddress = string.Empty;

    /// <summary>발판 프리팹 주소</summary>
    public string PlatformPrefabAddress = string.Empty;

    /// <summary>플레이어 시작 블럭</summary>
    public int PlayerPositionX;

    /// <summary>몬스터 HP 배율 (1 = 그대로)</summary>
    public float MonsterHPRate = 1f;

    /// <summary>몬스터 공격 배율</summary>
    public float MonsterAttackRate = 1f;

    /// <summary>몬스터 방어 배율</summary>
    public float MonsterDefenseRate = 1f;

    /// <summary>클리어 보상 골드 (매 클리어)</summary>
    public int RewardGold;

    /// <summary>클리어 보상 카드 장수 (등급 확률로 무작위)</summary>
    public int RewardCards;
    // </sheet-sync>
}
