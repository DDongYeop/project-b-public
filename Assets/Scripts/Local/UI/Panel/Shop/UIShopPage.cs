using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 로비 상점 탭: Shop 탭(시트)의 상품을 골드로 산다. 판정·지급은 PlayerRules.BuyShopItem (서버도 같은 규칙).
/// 산 카드는 안내 팝업으로 보여 준다.
/// </summary>
public class UIShopPage : UIElement
{
    [SerializeField] private RectTransform listContent = null;
    [SerializeField] private UIShopItemSlot slotTemplate = null;

    private readonly List<UIShopItemSlot> slotList = new();

    /// <summary>안내 문구 (로비 토스트로 띄운다)</summary>
    public event Action<string> OnMessage;

    protected override void BindUIEvnet()
    {
        if (GameManager.Instance == null)
            return;

        if (slotList.Count == 0)
            BuildList();

        GameManager.Instance.PlayerData.OnChanged += RefreshGold;
        RefreshGold();
    }

    protected override void UnBindUIEvnet()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PlayerData.OnChanged -= RefreshGold;
    }

    private void BuildList()
    {
        foreach (var item in GlobalInfoStorage.GetAllShopData())
        {
            var slot = Instantiate(slotTemplate, listContent);
            slot.Set(item, OnBuy);
            slotList.Add(slot);
        }
    }

    private void RefreshGold()
    {
        int gold = GameManager.Instance.PlayerData.Gold;
        foreach (var slot in slotList)
            slot.RefreshGold(gold);
    }

    private void OnBuy(ShopData item)
    {
        BuyAsync(item).Forget();
    }

    private async UniTaskVoid BuyAsync(ShopData item)
    {
        var playerData = GameManager.Instance.PlayerData;
        if (playerData.IsBusy)
            return;

        if (playerData.Gold < item.Price)
        {
            OnMessage?.Invoke($"골드가 부족합니다 ({playerData.Gold:N0} / {item.Price:N0})");
            return;
        }

        bool confirmed = await GameManager.Instance.Flow.ShowMessageAsync(
            item.Name, $"{item.Description}\n\n<color=#F5B847>골드 {item.Price:N0}</color>를 사용합니다.", "구매", "취소");
        if (confirmed is false)
            return;

        var response = await playerData.BuyShopItemAsync(item.Id);
        if (response.IsSuccess is false)
        {
            OnMessage?.Invoke(response.Error);
            return;
        }

        GameSound.Play(SoundKey.Reward);
        await GameManager.Instance.Flow.ShowMessageAsync("구매 완료", UIResultPopup.FormatCards(response.Value.Cards));
    }
}
