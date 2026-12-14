using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 하단 탭. 순서 = 화면 왼쪽부터. 탭을 늘리거나 줄이면 ScreenUIBuilder로 프리팹을 다시 만든다.</summary>
public enum LobbyTab
{
    Shop,
    Deck,
    Battle,
    Collection,
    Event,
}

/// <summary>
/// 로비: 하단 탭으로 화면을 나눈다 (상점 / 덱 / 전투 / 도감 / 이벤트).
/// 지금은 상점·덱·전투만 열려 있고 나머지는 잠김 — 누르면 "준비 중" 안내만 띄운다.
/// </summary>
public class UILobbyPanel : UIPanel
{
    private const LobbyTab DefaultTab = LobbyTab.Battle;
    private const float ToastSeconds = 1.4f;
    private const float ToastFadeSeconds = 0.3f;

    [Header("Header")]
    [SerializeField] private TextMeshProUGUI headerTitle = null;
    [SerializeField] private TextMeshProUGUI goldText = null;
    [SerializeField] private Button backButton = null;

    [Header("Tabs (LobbyTab 순서)")]
    [SerializeField] private UILobbyTabButton[] tabButtons = Array.Empty<UILobbyTabButton>();
    [SerializeField] private GameObject[] pages = Array.Empty<GameObject>();

    [Header("Battle Page")]
    [SerializeField] private RectTransform listContent = null;
    [SerializeField] private UIStageSlot stageSlotTemplate = null;

    [Header("Deck Page")]
    [SerializeField] private UIDeckPage deckPage = null;

    [Header("Shop Page")]
    [SerializeField] private UIShopPage shopPage = null;

    [Header("Toast")]
    [SerializeField] private CanvasGroup toastGroup = null;
    [SerializeField] private TextMeshProUGUI toastText = null;

    private readonly List<UIStageSlot> slotList = new();
    private Action<StageData> onSelectStage = null;
    private Action onBack = null;
    private LobbyTab currentTab = DefaultTab;
    private float toastRemain = 0f;

    public static string GetTabName(LobbyTab tab) => tab switch
    {
        LobbyTab.Shop => "상점",
        LobbyTab.Deck => "덱",
        LobbyTab.Battle => "전투",
        LobbyTab.Collection => "도감",
        LobbyTab.Event => "이벤트",
        _ => tab.ToString(),
    };

    /// <summary>열린 탭. 콘텐츠가 생기면 여기서 푼다 (나중엔 진행도·서버 데이터 기준으로).</summary>
    public static bool IsUnlocked(LobbyTab tab) => tab is LobbyTab.Battle or LobbyTab.Deck or LobbyTab.Shop;

    private void Awake()
    {
        BindButton(backButton, OnClickBack);

        int tabCount = Enum.GetValues(typeof(LobbyTab)).Length;
        if (tabButtons.Length != tabCount || pages.Length != tabCount)
            Log.Error(LogCategory.UI, $"탭 개수가 맞지 않습니다. LobbyTab={tabCount}, tabButtons={tabButtons.Length}, pages={pages.Length}. ScreenUIBuilder로 프리팹을 다시 만드세요.", this);

        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] != null)
                tabButtons[i].Initialize((LobbyTab)i, OnClickTab);
        }

        if (deckPage != null)
            deckPage.OnMessage += ShowToast;
        if (shopPage != null)
            shopPage.OnMessage += ShowToast;

        SetToastAlpha(0f);
        SelectTab(DefaultTab);
    }

    public void Bind(Action<StageData> onSelectStageCallback, Action onBackCallback)
    {
        onSelectStage = onSelectStageCallback;
        onBack = onBackCallback;
        SelectTab(DefaultTab);
        RefreshList();
    }

    // ---------- 탭 ----------

    private void OnClickTab(LobbyTab tab)
    {
        if (IsUnlocked(tab) is false)
        {
            ShowToast($"{GetTabName(tab)}: 준비 중인 기능입니다");
            return;
        }

        SelectTab(tab);
    }

    private void SelectTab(LobbyTab tab)
    {
        currentTab = tab;

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null)
                pages[i].SetActive(i == (int)tab);
        }

        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] != null)
                tabButtons[i].SetState(i == (int)tab, IsUnlocked((LobbyTab)i) is false);
        }

        if (headerTitle != null)
            headerTitle.text = tab switch
            {
                LobbyTab.Battle => "스테이지 선택",
                LobbyTab.Deck => "덱 편성",
                LobbyTab.Shop => "상점",
                _ => GetTabName(tab),
            };
    }

    // ---------- 전투 탭: 스테이지 목록 ----------

    private void RefreshList()
    {
        foreach (var slot in slotList)
            Destroy(slot.gameObject);
        slotList.Clear();

        var playerData = GameManager.Instance.PlayerData;
        foreach (var stage in GlobalInfoStorage.GetAllStageData())
        {
            var slot = Instantiate(stageSlotTemplate, listContent);
            slot.Set(stage, playerData.GetStageRecord(stage.Id), playerData.IsStageUnlocked(stage), OnSelectStage);
            slotList.Add(slot);
        }
    }

    private void OnSelectStage(StageData stage)
    {
        var callback = onSelectStage;
        onSelectStage = null;   // 연타 방지
        callback?.Invoke(stage);
    }

    private void OnClickBack()
    {
        onBack?.Invoke();
    }

    // ---------- 안내 토스트 ----------

    private void ShowToast(string message)
    {
        if (toastText != null)
            toastText.text = message;
        toastRemain = ToastSeconds;
        SetToastAlpha(1f);
    }

    protected override void BindUIEvnet()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.PlayerData.OnChanged += RefreshGold;
        RefreshGold();
    }

    protected override void UnBindUIEvnet()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PlayerData.OnChanged -= RefreshGold;
    }

    private void RefreshGold()
    {
        if (goldText != null)
            goldText.text = GameManager.Instance.PlayerData.Gold.ToString("N0");
    }

    private void Update()
    {
        if (toastRemain <= 0f)
            return;

        toastRemain -= Time.unscaledDeltaTime;
        SetToastAlpha(Mathf.Clamp01(toastRemain / ToastFadeSeconds));
    }

    private void SetToastAlpha(float alpha)
    {
        if (toastGroup != null)
            toastGroup.alpha = alpha;
    }
}
