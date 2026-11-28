using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 하단 탭 버튼 하나: 아이콘·이름, 선택 시 넓어지고 강조, 잠기면 자물쇠 표시</summary>
public class UILobbyTabButton : UIElement
{
    private const float SelectedFlexibleWidth = 1.6f;
    private const float NormalFlexibleWidth = 1f;

    private static readonly Color SelectedBackgroundColor = new(0.22f, 0.26f, 0.36f, 1f);
    private static readonly Color NormalBackgroundColor = new(0f, 0f, 0f, 0f);
    private static readonly Color SelectedLabelColor = new(0.96f, 0.72f, 0.28f, 1f);
    private static readonly Color NormalLabelColor = Color.white;
    private static readonly Color LockedLabelColor = new(1f, 1f, 1f, 0.35f);
    private static readonly Color NormalIconColor = new(0.32f, 0.36f, 0.46f, 1f);
    private static readonly Color LockedIconColor = new(0.2f, 0.22f, 0.28f, 1f);

    [SerializeField] private Button button = null;
    [SerializeField] private Image background = null;
    [SerializeField] private Image icon = null;
    [SerializeField] private TextMeshProUGUI iconText = null;
    [SerializeField] private TextMeshProUGUI label = null;
    [SerializeField] private GameObject lockIcon = null;
    [SerializeField] private LayoutElement layoutElement = null;

    public LobbyTab Tab { get; private set; }

    public void Initialize(LobbyTab tab, Action<LobbyTab> onClick)
    {
        Tab = tab;
        var tabName = UILobbyPanel.GetTabName(tab);
        if (label != null)
            label.text = tabName;
        if (iconText != null)
            iconText.text = tabName.Length > 0 ? tabName.Substring(0, 1) : string.Empty;

        BindButton(button, () => onClick?.Invoke(Tab));
    }

    public void SetState(bool isSelected, bool isLocked)
    {
        if (background != null)
            background.color = isSelected ? SelectedBackgroundColor : NormalBackgroundColor;
        if (label != null)
            label.color = isLocked ? LockedLabelColor : isSelected ? SelectedLabelColor : NormalLabelColor;
        if (icon != null)
            icon.color = isLocked ? LockedIconColor : isSelected ? SelectedLabelColor : NormalIconColor;
        if (iconText != null)
            iconText.gameObject.SetActive(isLocked is false);
        if (lockIcon != null)
            lockIcon.SetActive(isLocked);
        if (layoutElement != null)
            layoutElement.flexibleWidth = isSelected ? SelectedFlexibleWidth : NormalFlexibleWidth;
    }
}
