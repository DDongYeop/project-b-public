using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>상점 상품 한 칸: 이름, 설명, 가격 버튼 (골드가 모자라면 가격을 흐리게)</summary>
public class UIShopItemSlot : UIElement
{
    private static readonly Color EnoughColor = new(0.96f, 0.72f, 0.28f, 1f);
    private static readonly Color ShortColor = new(0.85f, 0.4f, 0.4f, 1f);

    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI descriptionText = null;
    [SerializeField] private Button buyButton = null;
    [SerializeField] private TextMeshProUGUI priceText = null;

    public ShopData Item { get; private set; }

    public void Set(ShopData item, Action<ShopData> onBuy)
    {
        Item = item;
        gameObject.SetActive(true);
        nameText.text = item.Name;
        descriptionText.text = item.Description;
        priceText.text = item.Price.ToString("N0");
        BindButton(buyButton, () => onBuy?.Invoke(item));
    }

    public void RefreshGold(int gold)
    {
        if (Item != null)
            priceText.color = gold >= Item.Price ? EnoughColor : ShortColor;
    }
}
