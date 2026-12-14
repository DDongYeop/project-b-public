using System.Collections.Generic;

/// <summary>
/// PlayerRules가 쓰는 게임 테이블 조회. 클라이언트는 GlobalInfoStorage로(GlobalGameTables),
/// 서버는 같은 CSV를 자기 방식으로 읽어 구현한다.
/// </summary>
public interface IGameTables
{
    /// <summary>Stage.csv 순서 (잠금 순서)</summary>
    IReadOnlyList<StageData> Stages { get; }

    IReadOnlyList<CardData> Cards { get; }

    StageData GetStage(int stageId);

    CardData GetCard(int cardId);

    /// <summary>level → level+1 비용. 최대 레벨이면 null</summary>
    CardLevelData GetUpgradeCost(CardRarity rarity, int level);

    int GetMaxLevel(CardRarity rarity);

    /// <summary>Shop.csv 순서 (상점 진열 순서)</summary>
    IReadOnlyList<ShopData> ShopItems { get; }

    ShopData GetShopItem(int itemId);
}
