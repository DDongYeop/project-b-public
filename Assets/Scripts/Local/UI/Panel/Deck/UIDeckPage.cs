using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 덱 탭 (클래시 로얄식): 위에 배틀 덱 8장, 아래에 나머지 카드 목록.
/// 카드를 누르면 상세 창 → "덱에 넣기"를 누르면 교체 모드가 되고, 덱의 카드를 누르면 그 자리와 바뀐다.
/// 전투에서는 덱 순서대로 카드가 나온다.
/// </summary>
public class UIDeckPage : UIElement
{
    [SerializeField] private RectTransform deckGrid = null;
    [SerializeField] private RectTransform collectionGrid = null;
    [SerializeField] private UICardView cardTemplate = null;
    [SerializeField] private TextMeshProUGUI deckTitleText = null;
    [SerializeField] private TextMeshProUGUI collectionTitleText = null;
    [SerializeField] private UICardDetail detail = null;

    [Header("교체 모드")]
    [SerializeField] private GameObject swapBar = null;
    [SerializeField] private TextMeshProUGUI swapText = null;
    [SerializeField] private Button swapCancelButton = null;

    private readonly List<UICardView> deckViews = new();
    private readonly List<UICardView> collectionViews = new();
    private readonly List<CardData> sortBuffer = new();

    private int pendingCardId = 0;      // 0이 아니면 교체 모드

    /// <summary>안내 문구 표시 (로비 토스트)</summary>
    public event Action<string> OnMessage;

    private void Awake()
    {
        BindButton(swapCancelButton, CancelSwap);
    }

    protected override void BindUIEvnet()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.PlayerData.OnChanged += Refresh;
        CancelSwap();
        Refresh();
    }

    protected override void UnBindUIEvnet()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PlayerData.OnChanged -= Refresh;

        if (detail != null)
            detail.Hide();
    }

    private void Refresh()
    {
        var playerData = GameManager.Instance.PlayerData;
        if (playerData.IsLoaded is false)
            return;

        // 배틀 덱
        var deck = playerData.Deck;
        EnsureViews(deckViews, deckGrid, deck.Count);
        int totalCost = 0;
        for (int i = 0; i < deckViews.Count; i++)
        {
            bool active = i < deck.Count;
            deckViews[i].gameObject.SetActive(active);
            if (active is false)
                continue;

            deckViews[i].Set(deck[i], OnClickDeckCard);
            deckViews[i].SetHighlight(pendingCardId != 0);
            totalCost += GlobalInfoStorage.GetSkillData(deck[i])?.Cost ?? 0;
        }

        float average = deck.Count > 0 ? (float)totalCost / deck.Count : 0f;
        deckTitleText.text = $"배틀 덱  <size=75%><color=#9AA0B4>평균 비용 {average:0.0} · 이 순서대로 나옵니다</color></size>";

        // 나머지 카드: 보유 → 획득 가능 → 잠김, 같은 그룹은 등급 → 비용 순
        sortBuffer.Clear();
        int ownedCount = 0;
        foreach (var card in GlobalInfoStorage.GetAllCardData())
        {
            if (playerData.IsOwned(card.Id))
                ownedCount++;
            if (playerData.IsInDeck(card.Id) is false)
                sortBuffer.Add(card);
        }

        sortBuffer.Sort((a, b) =>
        {
            int group = GetGroup(playerData, a).CompareTo(GetGroup(playerData, b));
            if (group != 0)
                return group;
            int rarity = a.Rarity.CompareTo(b.Rarity);
            return rarity != 0 ? rarity : (a.Skill?.Cost ?? 0).CompareTo(b.Skill?.Cost ?? 0);
        });

        EnsureViews(collectionViews, collectionGrid, sortBuffer.Count);
        for (int i = 0; i < collectionViews.Count; i++)
        {
            bool active = i < sortBuffer.Count;
            collectionViews[i].gameObject.SetActive(active);
            if (active)
            {
                collectionViews[i].Set(sortBuffer[i].Id, OnClickCollectionCard);
                collectionViews[i].SetHighlight(false);
            }
        }

        collectionTitleText.text = $"카드 목록  <size=75%><color=#9AA0B4>보유 {ownedCount} / {GlobalInfoStorage.GetAllCardData().Count}</color></size>";
    }

    private static int GetGroup(PlayerDataManager playerData, CardData card)
    {
        if (playerData.IsOwned(card.Id))
            return 0;
        return playerData.IsCardUnlocked(card) ? 1 : 2;
    }

    private void EnsureViews(List<UICardView> views, RectTransform parent, int count)
    {
        while (views.Count < count)
            views.Add(Instantiate(cardTemplate, parent));
    }

    // ---------- 클릭 ----------

    private void OnClickDeckCard(UICardView view)
    {
        if (pendingCardId != 0)
        {
            SwapAsync(deckViews.IndexOf(view), view.CardId, pendingCardId).Forget();
            CancelSwap();
            return;
        }

        ShowDetail(view.CardId);
    }

    private async UniTaskVoid SwapAsync(int slot, int oldCardId, int newCardId)
    {
        var response = await GameManager.Instance.PlayerData.SetDeckCardAsync(slot, newCardId);
        var oldName = GlobalInfoStorage.GetSkillData(oldCardId)?.Name;
        var newName = GlobalInfoStorage.GetSkillData(newCardId)?.Name;
        OnMessage?.Invoke(response.IsSuccess ? $"{oldName} → {newName}" : response.Error);
    }

    private void OnClickCollectionCard(UICardView view)
    {
        if (pendingCardId != 0)
            CancelSwap();

        ShowDetail(view.CardId);
    }

    private void ShowDetail(int cardId)
    {
        if (detail != null)
            detail.Show(cardId, StartSwap, message => OnMessage?.Invoke(message));
    }

    // ---------- 교체 모드 ----------

    private void StartSwap(int cardId)
    {
        pendingCardId = cardId;
        swapBar.SetActive(true);
        swapText.text = $"<b>{GlobalInfoStorage.GetSkillData(cardId)?.Name}</b>와 바꿀 덱 카드를 누르세요";
        foreach (var view in deckViews)
            view.SetHighlight(true);
    }

    private void CancelSwap()
    {
        pendingCardId = 0;
        if (swapBar != null)
            swapBar.SetActive(false);
        foreach (var view in deckViews)
            view.SetHighlight(false);
    }
}
