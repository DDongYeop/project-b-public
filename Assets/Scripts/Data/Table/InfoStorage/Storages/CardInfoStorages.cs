using System.Collections.Generic;

// 카드 관련 전용 저장소.
// 사용: GlobalInfoStorage.GetInfoStorage<CardLevelInfoStorage>().Get(rarity, level)

/// <summary>CardLevel.csv</summary>
public class CardLevelInfoStorage : InfoStorage<CardLevelData>
{
    /// <summary>level → level+1 비용. 최대 레벨이면 null</summary>
    public CardLevelData Get(CardRarity rarity, int level)
    {
        foreach (var data in GetAllBy(nameof(CardLevelData.Rarity), (int)rarity))
        {
            if (data.Level == level)
                return data;
        }

        return null;
    }

    public int GetMaxLevel(CardRarity rarity)
    {
        int max = 1;
        foreach (var data in GetAllBy(nameof(CardLevelData.Rarity), (int)rarity))
        {
            if (data.Level + 1 > max)
                max = data.Level + 1;
        }

        return max;
    }
}
