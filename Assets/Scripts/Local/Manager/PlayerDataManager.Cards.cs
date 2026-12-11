using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 조회 전용 (화면 표시용). 판정은 PlayerRules와 같은 함수를 쓴다.
/// - 카드는 레벨 1로 얻고, 같은 카드를 모아 골드와 함께 쓰면 레벨이 오른다 (CardLevel 탭).
/// - 레벨 1당 피해·회복이 CardLevelPowerRate만큼 오른다.
/// - 덱은 8장. 전투에서는 덱 순서대로 나온다.
/// </summary>
public partial class PlayerDataManager
{
    public const int DeckSize = PlayerRules.DeckSize;

    public int Gold => Data.Gold;
    public IReadOnlyList<int> Deck => Data.Deck;

    // ---------- 스테이지 ----------

    public StageRecord GetStageRecord(int stageId) => PlayerRules.GetStageRecord(Data, stageId);

    public bool IsStageCleared(int stageId) => PlayerRules.IsStageCleared(Data, stageId);

    public bool IsStageUnlocked(StageData stage) => stage != null && PlayerRules.IsStageUnlocked(Data, tables, stage.Id);

    // ---------- 카드 ----------

    public OwnedCard GetOwnedCard(int cardId) => PlayerRules.GetOwnedCard(Data, cardId);

    public bool IsOwned(int cardId) => Data.Cards.ContainsKey(cardId);

    public bool IsInDeck(int cardId) => Data.Deck.Contains(cardId);

    public int GetCardLevel(int cardId) => GetOwnedCard(cardId)?.Level ?? 1;

    /// <summary>보상으로 나올 수 있는 카드인가 (해금 스테이지를 깼거나 처음부터 열림)</summary>
    public bool IsCardUnlocked(CardData card) => PlayerRules.IsCardUnlocked(Data, card);

    /// <summary>다음 레벨 비용. 최대 레벨이거나 미보유면 null</summary>
    public CardLevelData GetUpgradeCost(int cardId) => PlayerRules.GetUpgradeCost(Data, tables, cardId);

    public int GetMaxLevel(int cardId)
    {
        var card = tables.GetCard(cardId);
        return card != null ? tables.GetMaxLevel(card.Rarity) : 1;
    }

    /// <summary>카드 장수는 충분한가 (골드는 따로)</summary>
    public bool HasEnoughCards(int cardId)
    {
        var cost = GetUpgradeCost(cardId);
        return cost != null && GetOwnedCard(cardId).Count >= cost.RequiredCards;
    }

    /// <summary>레벨에 따른 피해·회복 배율 (레벨 1 = 1)</summary>
    public static float GetPowerRate(int level)
    {
        float rate = GameManager.Instance.ProjectSetting.TryGetData(out var setting) ? setting.CardLevelPowerRate : 0.1f;
        return 1f + Mathf.Max(0, level - 1) * rate;
    }
}
