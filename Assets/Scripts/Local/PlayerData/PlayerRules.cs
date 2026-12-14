using System;
using System.Collections.Generic;

/// <summary>한 번의 스테이지 보상: 골드 + 카드 (같은 카드는 합쳐서)</summary>
public class StageReward
{
    public int Gold;
    public List<RewardCard> Cards = new();
}

public class RewardCard
{
    public int CardId;
    public int Count;
    public bool IsNew;
}

/// <summary>상점 구매 결과: 쓴 골드 + 받은 카드 (같은 카드는 합쳐서)</summary>
public class ShopPurchase
{
    public int ItemId;
    public int SpentGold;
    public List<RewardCard> Cards = new();
}

/// <summary>
/// 플레이어 데이터를 바꾸는 게임 규칙 (진행도·보상·카드 레벨업·덱).
/// UnityEngine에 의존하지 않는다 → 나중에 서버가 이 파일을 그대로 써서 같은 규칙으로 판정한다.
/// 데이터를 바꾸는 함수는 실패하면 에러 문구를, 성공하면 null을 돌려준다 (실패 시 data는 그대로).
/// </summary>
public static class PlayerRules
{
    public const int DeckSize = 8;

    /// <summary>보상 카드 등급 가중치 (해금된 카드 안에서만)</summary>
    public static readonly IReadOnlyDictionary<CardRarity, int> RarityWeights = new Dictionary<CardRarity, int>
    {
        { CardRarity.Common, 60 },
        { CardRarity.Rare, 28 },
        { CardRarity.Epic, 10 },
        { CardRarity.Legendary, 2 },
    };

    // ---------- 조회 ----------

    public static StageRecord GetStageRecord(PlayerData data, int stageId)
        => data.Stages.TryGetValue(stageId, out var record) ? record : null;

    public static bool IsStageCleared(PlayerData data, int stageId) => GetStageRecord(data, stageId)?.ClearCount > 0;

    /// <summary>Stage.csv 순서대로, 첫 스테이지는 항상 열려 있고 나머지는 바로 앞 스테이지를 깨야 열린다.</summary>
    public static bool IsStageUnlocked(PlayerData data, IGameTables tables, int stageId)
    {
        var stages = tables.Stages;
        for (int i = 0; i < stages.Count; i++)
        {
            if (stages[i].Id == stageId)
                return i == 0 || IsStageCleared(data, stages[i - 1].Id);
        }

        return false;
    }

    /// <summary>보상으로 나올 수 있는 카드인가 (해금 스테이지를 깼거나 처음부터 열림)</summary>
    public static bool IsCardUnlocked(PlayerData data, CardData card) => card.UnlockStageId == 0 || IsStageCleared(data, card.UnlockStageId);

    public static OwnedCard GetOwnedCard(PlayerData data, int cardId) => data.Cards.TryGetValue(cardId, out var card) ? card : null;

    /// <summary>다음 레벨 비용. 최대 레벨이거나 미보유면 null</summary>
    public static CardLevelData GetUpgradeCost(PlayerData data, IGameTables tables, int cardId)
    {
        var owned = GetOwnedCard(data, cardId);
        var card = tables.GetCard(cardId);
        return owned != null && card != null ? tables.GetUpgradeCost(card.Rarity, owned.Level) : null;
    }

    // ---------- 변경 ----------

    /// <summary>스테이지 클리어: 기록 갱신 + 보상 지급. 잠긴 스테이지면 실패.</summary>
    public static string ClearStage(PlayerData data, IGameTables tables, int stageId, int turn, Random random, long now, out StageReward reward)
    {
        reward = null;
        var stage = tables.GetStage(stageId);
        if (stage == null)
            return $"없는 스테이지입니다 ({stageId})";
        if (IsStageUnlocked(data, tables, stageId) is false)
            return $"잠긴 스테이지입니다 ({stage.Name})";

        if (data.Stages.TryGetValue(stageId, out var record) is false)
        {
            record = new StageRecord { FirstClearTime = now };
            data.Stages.Add(stageId, record);
        }

        record.ClearCount++;
        if (turn > 0 && (record.BestTurn <= 0 || turn < record.BestTurn))
            record.BestTurn = turn;

        reward = GrantReward(data, tables, stage, random);
        return null;
    }

    public static string UpgradeCard(PlayerData data, IGameTables tables, int cardId)
    {
        var owned = GetOwnedCard(data, cardId);
        if (owned == null)
            return "갖고 있지 않은 카드입니다";

        var cost = GetUpgradeCost(data, tables, cardId);
        if (cost == null)
            return "이미 최대 레벨입니다";
        if (owned.Count < cost.RequiredCards)
            return $"카드가 부족합니다 ({owned.Count} / {cost.RequiredCards})";
        if (data.Gold < cost.Gold)
            return $"골드가 부족합니다 ({data.Gold} / {cost.Gold})";

        owned.Count -= cost.RequiredCards;
        owned.Level++;
        data.Gold -= cost.Gold;
        return null;
    }

    /// <summary>상점 상품 구매: 골드를 내고 해금된 카드 중에서 CardCount장. GuaranteedRarity 이상 1장 보장.</summary>
    public static string BuyShopItem(PlayerData data, IGameTables tables, int itemId, Random random, out ShopPurchase purchase)
    {
        purchase = null;
        var item = tables.GetShopItem(itemId);
        if (item == null)
            return $"없는 상품입니다 ({itemId})";
        if (data.Gold < item.Price)
            return $"골드가 부족합니다 ({data.Gold} / {item.Price})";

        var rolled = new List<CardData>();
        for (int i = 0; i < item.CardCount; i++)
        {
            // 첫 장은 보장 등급 이상에서 뽑는다 (해금된 카드에 그 등급이 없으면 일반 뽑기)
            var minRarity = i == 0 ? item.GuaranteedRarity : CardRarity.None;
            var card = RollRewardCard(data, tables, random, minRarity) ?? RollRewardCard(data, tables, random);
            if (card == null)
                return "뽑을 수 있는 카드가 없습니다";
            rolled.Add(card);
        }

        data.Gold -= item.Price;
        purchase = new ShopPurchase { ItemId = item.Id, SpentGold = item.Price, Cards = GrantCards(data, rolled) };
        return null;
    }

    /// <summary>덱 slotIndex 자리에 카드를 넣는다. 이미 덱에 있는 카드면 두 자리를 맞바꾼다.</summary>
    public static string SetDeckCard(PlayerData data, int slotIndex, int cardId)
    {
        if (slotIndex < 0 || slotIndex >= data.Deck.Count)
            return "잘못된 덱 자리입니다";
        if (data.Cards.ContainsKey(cardId) is false)
            return "갖고 있지 않은 카드입니다";

        int existingIndex = data.Deck.IndexOf(cardId);
        if (existingIndex == slotIndex)
            return null;

        if (existingIndex >= 0)
            data.Deck[existingIndex] = data.Deck[slotIndex];
        data.Deck[slotIndex] = cardId;
        return null;
    }

    /// <summary>시작 카드를 주고 덱을 8장으로 맞춘다 (처음 시작·데이터 이전 때).</summary>
    /// <returns>바뀌었으면 true</returns>
    public static bool EnsureStarterCards(PlayerData data, IGameTables tables)
    {
        bool changed = false;
        foreach (var card in tables.Cards)
        {
            if (card.IsStarter && data.Cards.ContainsKey(card.Id) is false)
            {
                data.Cards[card.Id] = new OwnedCard();
                changed = true;
            }
        }

        // 덱 정리: 없는 카드·중복 제거 → 보유 카드로 8장 채우기
        var deck = new List<int>();
        foreach (var cardId in data.Deck)
        {
            if (data.Cards.ContainsKey(cardId) && tables.GetCard(cardId) != null && deck.Contains(cardId) is false)
                deck.Add(cardId);
        }

        foreach (var card in tables.Cards)
        {
            if (deck.Count >= DeckSize)
                break;
            if (data.Cards.ContainsKey(card.Id) && deck.Contains(card.Id) is false)
                deck.Add(card.Id);
        }

        if (deck.Count > DeckSize)
            deck.RemoveRange(DeckSize, deck.Count - DeckSize);

        bool deckChanged = deck.Count != data.Deck.Count;
        for (int i = 0; deckChanged is false && i < deck.Count; i++)
            deckChanged = deck[i] != data.Deck[i];

        if (deckChanged)
        {
            data.Deck = deck;
            changed = true;
        }

        return changed;
    }

    // ---------- 치트 (DEV·QA. 서버도 개발 환경에서만 허용) ----------

    public static string ApplyCheat(PlayerData data, IGameTables tables, CheatCommand command, long now)
    {
        switch (command)
        {
            case CheatCommand.AddGold:
                data.Gold += 1000;
                return null;
            case CheatCommand.AddAllCards:
                foreach (var card in tables.Cards)
                    AddCard(data, card.Id, 10);
                return null;
            case CheatCommand.MaxAllCards:
                foreach (var card in tables.Cards)
                {
                    AddCard(data, card.Id, 1);
                    data.Cards[card.Id].Level = tables.GetMaxLevel(card.Rarity);
                }
                return null;
            case CheatCommand.ClearAllStages:
                foreach (var stage in tables.Stages)
                {
                    if (data.Stages.ContainsKey(stage.Id) is false)
                        data.Stages[stage.Id] = new StageRecord { ClearCount = 1, BestTurn = 99, FirstClearTime = now };
                }
                return null;
            default:
                return $"알 수 없는 치트 {command}";
        }
    }

    // ---------- 내부 ----------

    private static StageReward GrantReward(PlayerData data, IGameTables tables, StageData stage, Random random)
    {
        var reward = new StageReward { Gold = stage.RewardGold };
        data.Gold += reward.Gold;

        var rolled = new List<CardData>();
        for (int i = 0; i < stage.RewardCards; i++)
        {
            var card = RollRewardCard(data, tables, random);
            if (card == null)
                break;
            rolled.Add(card);
        }

        reward.Cards = GrantCards(data, rolled);
        return reward;
    }

    /// <summary>뽑은 카드를 지급하고 카드별로 합친 목록을 돌려준다 (뽑힌 순서)</summary>
    private static List<RewardCard> GrantCards(PlayerData data, List<CardData> rolled)
    {
        var counts = new Dictionary<int, int>();
        var order = new List<int>();
        foreach (var card in rolled)
        {
            if (counts.ContainsKey(card.Id) is false)
            {
                counts[card.Id] = 0;
                order.Add(card.Id);
            }

            counts[card.Id]++;
        }

        var result = new List<RewardCard>();
        foreach (var cardId in order)
        {
            bool isNew = AddCard(data, cardId, counts[cardId]);
            result.Add(new RewardCard { CardId = cardId, Count = counts[cardId], IsNew = isNew });
        }

        return result;
    }

    /// <returns>처음 얻은 카드면 true. 처음 얻은 카드는 1장이 카드 자체가 되고 나머지가 여분이 된다.</returns>
    private static bool AddCard(PlayerData data, int cardId, int count)
    {
        if (count <= 0)
            return false;

        if (data.Cards.TryGetValue(cardId, out var owned))
        {
            owned.Count += count;
            return false;
        }

        data.Cards[cardId] = new OwnedCard { Level = 1, Count = count - 1 };
        return true;
    }

    /// <param name="minRarity">이 등급 이상만 (None = 전부)</param>
    private static CardData RollRewardCard(PlayerData data, IGameTables tables, Random random, CardRarity minRarity = CardRarity.None)
    {
        var pool = new List<CardData>();
        int totalWeight = 0;
        foreach (var card in tables.Cards)
        {
            if (card.Rarity < minRarity || IsCardUnlocked(data, card) is false || RarityWeights.TryGetValue(card.Rarity, out int weight) is false)
                continue;

            pool.Add(card);
            totalWeight += weight;
        }

        if (totalWeight <= 0)
            return null;

        int roll = random.Next(totalWeight);
        foreach (var card in pool)
        {
            roll -= RarityWeights[card.Rarity];
            if (roll < 0)
                return card;
        }

        return pool[^1];
    }
}
