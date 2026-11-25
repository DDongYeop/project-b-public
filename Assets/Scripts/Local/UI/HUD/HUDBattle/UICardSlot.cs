using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손패의 카드 한 장. 누르면 handIndex로 콜백한다.
/// </summary>
public class UICardSlot : UIElement
{
    private const float DisabledAlpha = 0.4f;

    [SerializeField] private Button button = null;
    [SerializeField] private Image background = null;
    [SerializeField] private CanvasGroup canvasGroup = null;
    [SerializeField] private TextMeshProUGUI costText = null;
    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI infoText = null;

    private int handIndex = 0;
    private Action<int> onClick = null;
    private Skill currentCard = null;

    public void Initialize(int index, Action<int> onClickCallback)
    {
        handIndex = index;
        onClick = onClickCallback;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke(handIndex));
    }

    public void SetCard(Skill card, bool isPlayable)
    {
        gameObject.SetActive(card != null);
        if (card == null)
            return;

        if (currentCard != card)
        {
            currentCard = card;
            costText.text = card.Cost.ToString();
            nameText.text = card.Name;
            infoText.text = GetInfoText(card.Data);
            background.color = GetCardColor(card.Data.SkillType);
        }

        button.interactable = isPlayable;
        canvasGroup.alpha = isPlayable ? 1f : DisabledAlpha;
    }

    private static string GetInfoText(SkillData data)
    {
        var typeName = data.SkillType switch
        {
            SkillType.Normal => "공격",
            SkillType.Active => "스킬",
            SkillType.Move => "이동",
            _ => string.Empty,
        };

        return data.Range > 0 ? $"{typeName} · 사거리 {data.Range}" : typeName;
    }

    public static Color GetCardColor(SkillType skillType) => skillType switch
    {
        SkillType.Normal => new Color(0.55f, 0.24f, 0.22f),
        SkillType.Active => new Color(0.42f, 0.27f, 0.6f),
        SkillType.Move => new Color(0.2f, 0.43f, 0.35f),
        _ => new Color(0.3f, 0.3f, 0.3f),
    };
}
