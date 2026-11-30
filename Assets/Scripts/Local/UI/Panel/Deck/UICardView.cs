using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 덱 화면의 카드 한 장: 등급 테두리, 비용, 이름, 레벨, 레벨업 진행 막대.
/// 미보유 카드는 어둡게 + 자물쇠 문구, 교체 대상일 때는 강조 테두리.
/// </summary>
public class UICardView : UIElement
{
    private static readonly Color UpgradeReadyColor = new(0.3f, 0.85f, 0.4f, 1f);
    private static readonly Color ProgressColor = new(0.3f, 0.65f, 1f, 1f);
    private static readonly Color MaxLevelColor = new(0.96f, 0.72f, 0.28f, 1f);

    [SerializeField] private Button button = null;
    [SerializeField] private Image frame = null;
    [SerializeField] private Image background = null;
    [SerializeField] private TextMeshProUGUI costText = null;
    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI levelText = null;
    [SerializeField] private RectTransform progressFill = null;
    [SerializeField] private Image progressFillImage = null;
    [SerializeField] private TextMeshProUGUI progressText = null;
    [SerializeField] private GameObject lockOverlay = null;
    [SerializeField] private TextMeshProUGUI lockText = null;
    [SerializeField] private GameObject highlight = null;
    [SerializeField] private CanvasGroup canvasGroup = null;

    public int CardId { get; private set; }

    public static Color GetRarityColor(CardRarity rarity) => rarity switch
    {
        CardRarity.Common => new Color(0.62f, 0.68f, 0.78f),
        CardRarity.Rare => new Color(0.98f, 0.6f, 0.2f),
        CardRarity.Epic => new Color(0.72f, 0.38f, 0.98f),
        CardRarity.Legendary => new Color(0.35f, 0.95f, 0.88f),
        _ => Color.gray,
    };

    public static string GetRarityName(CardRarity rarity) => rarity switch
    {
        CardRarity.Common => "일반",
        CardRarity.Rare => "희귀",
        CardRarity.Epic => "영웅",
        CardRarity.Legendary => "전설",
        _ => string.Empty,
    };

    public void Set(int cardId, Action<UICardView> onClick)
    {
        CardId = cardId;
        gameObject.SetActive(true);
        Refresh();
        BindButton(button, () => onClick?.Invoke(this));
    }

    public void SetHighlight(bool isOn)
    {
        if (highlight != null)
            highlight.SetActive(isOn);
    }

    public void Refresh()
    {
        var card = GlobalInfoStorage.GetCardData(CardId);
        var skill = card?.Skill;
        if (card == null || skill == null)
        {
            gameObject.SetActive(false);
            return;
        }

        var playerData = GameManager.Instance.PlayerData;
        var owned = playerData.GetOwnedCard(CardId);

        frame.color = GetRarityColor(card.Rarity);
        background.color = UICardSlot.GetCardColor(skill.SkillType);
        costText.text = skill.Cost.ToString();
        nameText.text = skill.Name;

        bool isOwned = owned != null;
        canvasGroup.alpha = isOwned ? 1f : 0.55f;
        lockOverlay.SetActive(isOwned is false);
        if (isOwned is false)
        {
            lockText.text = playerData.IsCardUnlocked(card) ? "미획득" : $"{GetUnlockStageName(card)}\n클리어 후";
            levelText.text = string.Empty;
            SetProgress(0f, string.Empty, ProgressColor);
            return;
        }

        levelText.text = $"Lv.{owned.Level}";

        var cost = playerData.GetUpgradeCost(CardId);
        if (cost == null)
        {
            SetProgress(1f, "MAX", MaxLevelColor);
            return;
        }

        bool ready = owned.Count >= cost.RequiredCards;
        SetProgress(Mathf.Clamp01((float)owned.Count / cost.RequiredCards), $"{owned.Count} / {cost.RequiredCards}", ready ? UpgradeReadyColor : ProgressColor);
    }

    private void SetProgress(float ratio, string text, Color color)
    {
        progressFill.anchorMax = new Vector2(ratio, 1f);
        progressFillImage.color = color;
        progressText.text = text;
    }

    private static string GetUnlockStageName(CardData card)
    {
        var stage = GlobalInfoStorage.GetStageData(card.UnlockStageId);
        return stage != null ? stage.Name : string.Empty;
    }
}
