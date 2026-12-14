using System.Collections.Generic;

/// <summary>클라이언트용 IGameTables: GlobalInfoStorage(CSV) 그대로. 서버는 ServerGameTables를 쓴다.</summary>
public class GlobalGameTables : IGameTables
{
    public IReadOnlyList<StageData> Stages => GlobalInfoStorage.GetAllStageData();
    public IReadOnlyList<CardData> Cards => GlobalInfoStorage.GetAllCardData();
    public StageData GetStage(int stageId) => GlobalInfoStorage.GetStageData(stageId);
    public CardData GetCard(int cardId) => GlobalInfoStorage.GetCardData(cardId);
    public CardLevelData GetUpgradeCost(CardRarity rarity, int level) => GlobalInfoStorage.GetInfoStorage<CardLevelInfoStorage>().Get(rarity, level);
    public int GetMaxLevel(CardRarity rarity) => GlobalInfoStorage.GetInfoStorage<CardLevelInfoStorage>().GetMaxLevel(rarity);
    public IReadOnlyList<ShopData> ShopItems => GlobalInfoStorage.GetAllShopData();
    public ShopData GetShopItem(int itemId) => GlobalInfoStorage.GetShopData(itemId);
}
