using Cysharp.Threading.Tasks;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 카드 상세 (덱 화면 위에 뜨는 창): 설명·능력치, 레벨업(카드 장수 + 골드), 덱에 넣기.
/// </summary>
public class UICardDetail : UIElement
{
    private static readonly Color UpgradeColor = new(0.3f, 0.75f, 0.4f, 1f);
    private static readonly Color DisabledColor = new(0.32f, 0.34f, 0.4f, 1f);

    [SerializeField] private Button dimButton = null;
    [SerializeField] private Button closeButton = null;
    [SerializeField] private UICardView cardView = null;
    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI rarityText = null;
    [SerializeField] private TextMeshProUGUI descriptionText = null;
    [SerializeField] private TextMeshProUGUI statsText = null;
    [SerializeField] private Button upgradeButton = null;
    [SerializeField] private Image upgradeButtonImage = null;
    [SerializeField] private TextMeshProUGUI upgradeLabel = null;
    [SerializeField] private Button useButton = null;
    [SerializeField] private TextMeshProUGUI useLabel = null;

    private int cardId;
    private Action<int> onUse = null;
    private Action<string> onMessage = null;

    // 프리팹에서는 꺼진 채로 둔다. 처음 Show 때 켜지면서 Awake가 불린다.
    private void Awake()
    {
        BindButton(dimButton, Hide);
        BindButton(closeButton, Hide);
        BindButton(upgradeButton, OnClickUpgrade);
        BindButton(useButton, OnClickUse);
    }

    /// <param name="onUseCallback">덱에 넣기를 눌렀을 때 (덱 화면이 교체 모드로 들어간다)</param>
    /// <param name="onMessageCallback">안내 문구 (골드 부족 등)</param>
    public void Show(int id, Action<int> onUseCallback, Action<string> onMessageCallback)
    {
        cardId = id;
        onUse = onUseCallback;
        onMessage = onMessageCallback;
        gameObject.SetActive(true);     // 그리는 순서는 프리팹 순서 그대로 (토스트가 이 창 위에 보이도록)
        Refresh();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        var card = GlobalInfoStorage.GetCardData(cardId);
        var skill = card?.Skill;
        if (card == null || skill == null)
        {
            Hide();
            return;
        }

        var playerData = GameManager.Instance.PlayerData;
        var owned = playerData.GetOwnedCard(cardId);
        int level = owned?.Level ?? 1;

        cardView.Set(cardId, null);
        nameText.text = skill.Name;
        rarityText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(UICardView.GetRarityColor(card.Rarity))}>{UICardView.GetRarityName(card.Rarity)}</color>   최대 Lv.{playerData.GetMaxLevel(cardId)}";
        descriptionText.text = card.Description;
        statsText.text = BuildStats(skill, level);

        // 덱에 넣기
        bool isOwned = owned != null;
        bool inDeck = playerData.IsInDeck(cardId);
        useButton.gameObject.SetActive(isOwned);
        useButton.interactable = inDeck is false;
        useLabel.text = inDeck ? "덱에 있음" : "덱에 넣기";

        // 레벨업
        var cost = playerData.GetUpgradeCost(cardId);
        upgradeButton.gameObject.SetActive(isOwned);
        if (cost == null)
        {
            upgradeLabel.text = "최대 레벨";
            upgradeButton.interactable = false;
            upgradeButtonImage.color = DisabledColor;
        }
        else
        {
            bool hasCards = owned != null && owned.Count >= cost.RequiredCards;
            upgradeLabel.text = $"레벨업  <size=80%>카드 {owned?.Count ?? 0}/{cost.RequiredCards} · 골드 {cost.Gold}</size>";
            upgradeButton.interactable = hasCards;
            upgradeButtonImage.color = hasCards ? UpgradeColor : DisabledColor;
        }
    }

    private static string BuildStats(SkillData skill, int level)
    {
        string type = skill.SkillType switch
        {
            SkillType.Normal => "공격",
            SkillType.Active => "스킬",
            SkillType.Move => "이동",
            _ => string.Empty,
        };

        string range = skill.Range > 0 ? $"{skill.Range}칸" : "제한 없음";
        int bonus = Mathf.RoundToInt((PlayerDataManager.GetPowerRate(level) - 1f) * 100f);
        return $"비용<pos=40%><b>{skill.Cost}</b>\n종류<pos=40%><b>{type}</b>\n사거리<pos=40%><b>{range}</b>\n레벨 보정<pos=40%><b>피해·회복 +{bonus}%</b>";
    }

    private void OnClickUpgrade()
    {
        UpgradeAsync().Forget();
    }

    private async UniTaskVoid UpgradeAsync()
    {
        int id = cardId;
        upgradeButton.interactable = false;
        var playerData = GameManager.Instance.PlayerData;
        var response = await playerData.UpgradeCardAsync(id);

        if (response.IsSuccess)
            GameSound.Play(SoundKey.LevelUp);

        // 실패 이유(골드 부족 등)는 API가 알려 준다
        onMessage?.Invoke(response.IsSuccess ? $"{GlobalInfoStorage.GetSkillData(id)?.Name} Lv.{playerData.GetCardLevel(id)}!" : response.Error);

        if (this != null && gameObject.activeInHierarchy && cardId == id)
            Refresh();
    }

    private void OnClickUse()
    {
        Hide();
        onUse?.Invoke(cardId);
    }
}
