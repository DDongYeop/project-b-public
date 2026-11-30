using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>한 번의 스테이지 보상: 골드 + 카드 (같은 카드는 합쳐서)</summary>
public class StageReward
{
    public int Gold;
    public readonly List<(int CardId, int Count, bool IsNew)> Cards = new();
}

/// <summary>
/// 카드 보유·레벨업·덱 (클래시 로얄식).
/// - 카드는 레벨 1로 얻고, 같은 카드를 모아 골드와 함께 쓰면 레벨이 오른다 (CardLevel.csv).
/// - 레벨 1당 피해·회복이 CardLevelPowerRate만큼 오른다.
/// - 덱은 8장. 전투에서는 덱 순서대로 나온다.
/// - 보상 카드는 해금된 카드(Card.csv UnlockStageId) 중에서 등급 확률로 뽑는다.
/// </summary>
public partial class PlayerDataManager
{
    public const int DeckSize = 8;

    // 보상 카드 등급 가중치 (해금된 카드 안에서만)
    private static readonly Dictionary<CardRarity, int> RarityWeights = new()
    {
        { CardRarity.Common, 60 },
        { CardRarity.Rare, 28 },
        { CardRarity.Epic, 10 },
        { CardRarity.Legendary, 2 },
    };

    private readonly List<CardData> rewardPool = new();

    public int Gold => Data.Gold;
    public IReadOnlyList<int> Deck => Data.Deck;

    // ---------- 조회 ----------

    public OwnedCard GetOwnedCard(int cardId) => Data.Cards.TryGetValue(cardId, out var card) ? card : null;

    public bool IsOwned(int cardId) => Data.Cards.ContainsKey(cardId);

    public bool IsInDeck(int cardId) => Data.Deck.Contains(cardId);

    public int GetCardLevel(int cardId) => GetOwnedCard(cardId)?.Level ?? 1;

    /// <summary>레벨에 따른 피해·회복 배율 (레벨 1 = 1)</summary>
    public static float GetPowerRate(int level)
    {
        float rate = GameManager.Instance.ProjectSetting.TryGetData(out var setting) ? setting.CardLevelPowerRate : 0.1f;
        return 1f + Mathf.Max(0, level - 1) * rate;
    }

    /// <summary>보상으로 나올 수 있는 카드인가 (해금 스테이지를 깼거나 처음부터 열림)</summary>
    public bool IsCardUnlocked(CardData card) => card.UnlockStageId == 0 || IsStageCleared(card.UnlockStageId);

    /// <summary>다음 레벨 비용. 최대 레벨이거나 미보유면 null</summary>
    public CardLevelData GetUpgradeCost(int cardId)
    {
        var owned = GetOwnedCard(cardId);
        var card = GlobalInfoStorage.GetCardData(cardId);
        if (owned == null || card == null)
            return null;

        return GlobalInfoStorage.GetInfoStorage<CardLevelInfoStorage>().Get(card.Rarity, owned.Level);
    }

    public int GetMaxLevel(int cardId)
    {
        var card = GlobalInfoStorage.GetCardData(cardId);
        return card != null ? GlobalInfoStorage.GetInfoStorage<CardLevelInfoStorage>().GetMaxLevel(card.Rarity) : 1;
    }

    /// <summary>카드 장수는 충분한가 (골드는 따로)</summary>
    public bool HasEnoughCards(int cardId)
    {
        var cost = GetUpgradeCost(cardId);
        return cost != null && GetOwnedCard(cardId).Count >= cost.RequiredCards;
    }

    public bool CanUpgrade(int cardId)
    {
        var cost = GetUpgradeCost(cardId);
        return cost != null && GetOwnedCard(cardId).Count >= cost.RequiredCards && Data.Gold >= cost.Gold;
    }

    // ---------- 변경 ----------

    public bool TryUpgrade(int cardId)
    {
        if (CanUpgrade(cardId) is false)
            return false;

        var cost = GetUpgradeCost(cardId);
        var owned = GetOwnedCard(cardId);
        owned.Count -= cost.RequiredCards;
        owned.Level++;
        Data.Gold -= cost.Gold;

        Log.Info(LogCategory.System, $"Card upgraded: {cardId} → Lv.{owned.Level} (-{cost.Gold} gold)");
        SaveAndNotify();
        return true;
    }

    /// <summary>덱 slotIndex 자리에 카드를 넣는다. 이미 덱에 있는 카드면 두 자리를 맞바꾼다.</summary>
    public bool SetDeckCard(int slotIndex, int cardId)
    {
        if (slotIndex < 0 || slotIndex >= Data.Deck.Count || IsOwned(cardId) is false)
            return false;

        int existingIndex = Data.Deck.IndexOf(cardId);
        if (existingIndex == slotIndex)
            return false;

        if (existingIndex >= 0)
            Data.Deck[existingIndex] = Data.Deck[slotIndex];
        Data.Deck[slotIndex] = cardId;

        SaveAndNotify();
        return true;
    }

    /// <summary>스테이지 클리어 보상을 주고 저장한다.</summary>
    public StageReward GrantStageReward(StageData stage)
    {
        var reward = new StageReward { Gold = stage != null ? stage.RewardGold : 0 };
        Data.Gold += reward.Gold;

        var counts = new Dictionary<int, int>();
        var order = new List<int>();
        int cardCount = stage != null ? stage.RewardCards : 0;
        for (int i = 0; i < cardCount; i++)
        {
            var card = RollRewardCard();
            if (card == null)
                break;

            if (counts.ContainsKey(card.Id) is false)
            {
                counts[card.Id] = 0;
                order.Add(card.Id);
            }

            counts[card.Id]++;
        }

        foreach (var cardId in order)
        {
            bool isNew = AddCard(cardId, counts[cardId]);
            reward.Cards.Add((cardId, counts[cardId], isNew));
        }

        SaveAndNotify();
        return reward;
    }

    // ---------- 내부 ----------

    /// <returns>처음 얻은 카드면 true. 처음 얻은 카드는 1장이 카드 자체가 되고 나머지가 여분이 된다.</returns>
    private bool AddCard(int cardId, int count)
    {
        if (count <= 0)
            return false;

        if (Data.Cards.TryGetValue(cardId, out var owned))
        {
            owned.Count += count;
            return false;
        }

        Data.Cards[cardId] = new OwnedCard { Level = 1, Count = count - 1 };
        return true;
    }

    private CardData RollRewardCard()
    {
        rewardPool.Clear();
        int totalWeight = 0;
        foreach (var card in GlobalInfoStorage.GetAllCardData())
        {
            if (IsCardUnlocked(card) is false || RarityWeights.TryGetValue(card.Rarity, out int weight) is false)
                continue;

            rewardPool.Add(card);
            totalWeight += weight;
        }

        if (totalWeight <= 0)
            return null;

        int roll = Random.Range(0, totalWeight);
        foreach (var card in rewardPool)
        {
            roll -= RarityWeights[card.Rarity];
            if (roll < 0)
                return card;
        }

        return rewardPool[^1];
    }

    /// <summary>카드가 하나도 없으면 시작 카드를 주고 덱을 채운다. 덱이 8장이 아니면 보유 카드로 맞춘다.</summary>
    /// <returns>바뀌었으면 true</returns>
    private bool EnsureStarterCards()
    {
        bool changed = false;

        // 시작 카드는 항상 갖고 있다 (나중에 시작 카드가 추가돼도 기존 세이브에 들어간다)
        foreach (var card in GlobalInfoStorage.GetAllCardData())
        {
            if (card.IsStarter && IsOwned(card.Id) is false)
            {
                Data.Cards[card.Id] = new OwnedCard();
                changed = true;
            }
        }

        // 덱 정리: 없는 카드 제거, 중복 제거, 8장 맞추기
        var deck = new List<int>();
        foreach (var cardId in Data.Deck)
        {
            if (IsOwned(cardId) && GlobalInfoStorage.GetCardData(cardId) != null && deck.Contains(cardId) is false)
                deck.Add(cardId);
        }

        foreach (var card in GlobalInfoStorage.GetAllCardData())
        {
            if (deck.Count >= DeckSize)
                break;
            if (IsOwned(card.Id) && deck.Contains(card.Id) is false)
                deck.Add(card.Id);
        }

        if (deck.Count > DeckSize)
            deck.RemoveRange(DeckSize, deck.Count - DeckSize);

        if (deck.Count != Data.Deck.Count || deck.Exists(id => Data.Deck.IndexOf(id) != deck.IndexOf(id)))
        {
            Data.Deck = deck;
            changed = true;
        }

        return changed;
    }

    private void SaveAndNotify()
    {
        SaveAsync().Forget();
        OnChanged?.Invoke();
    }

#if UNITY_EDITOR || DEV || QA
    // ---------- 디버그 (Tools > Project B > Save, 게임 안 치트) ----------

    public void DebugAddGold(int amount)
    {
        Data.Gold += amount;
        SaveAndNotify();
    }

    /// <summary>모든 카드를 count장씩 (미보유 카드는 획득 처리)</summary>
    public void DebugAddAllCards(int count)
    {
        foreach (var card in GlobalInfoStorage.GetAllCardData())
            AddCard(card.Id, count);
        SaveAndNotify();
    }

    /// <summary>모든 카드를 얻고 최대 레벨로</summary>
    public void DebugMaxAllCards()
    {
        foreach (var card in GlobalInfoStorage.GetAllCardData())
        {
            AddCard(card.Id, 1);
            Data.Cards[card.Id].Level = GetMaxLevel(card.Id);
        }

        SaveAndNotify();
    }
#endif
}
