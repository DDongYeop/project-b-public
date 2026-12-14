using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UIBuildKit;

/// <summary>
/// 화면 프리팹을 코드로 만든다: 로딩 / 타이틀 / 로비 / 결과 팝업 / 일시정지 팝업. (모바일 세로 1080x1920 기준)
/// 레이아웃을 바꾸려면 여기를 고치고 메뉴 Tools > Project B > Screens > Build Prefabs 로 다시 만든다.
/// </summary>
public static class ScreenUIBuilder
{
    private const string GameTitle = "PROJECT B";

    [MenuItem("Tools/Project B/Screens/Build Prefabs")]
    public static void BuildAll()
    {
        LoadAssets();
        BuildLoading();
        BuildTitle();
        BuildLobby();
        BuildResultPopup();
        BuildPausePopup();
        BuildMessagePopup();
        BuildCheatPanel();
        AssetDatabase.SaveAssets();
    }

    // ---------- 로딩 ----------

    private static void BuildLoading()
    {
        var root = CreateScreenRoot("Panel_Loading");
        var panel = root.gameObject.AddComponent<UILoadingPanel>();
        CreateFullscreenImage("Background", root, BackgroundColor);

        var title = CreateText("Title", CreateCentered("TitleArea", root, new Vector2(1000f, 200f), new Vector2(0f, 220f)),
            GameTitle, 130, TextAlignmentOptions.Center);
        title.color = AccentColor;
        Stretch(title.rectTransform);

        var bar = CreateCentered("ProgressBar", root, new Vector2(760f, 44f), new Vector2(0f, -260f));
        AddImage(bar, SlotColor, roundSprite);
        var fill = CreateFill("Fill", bar, EnergyColor);
        fill.anchorMax = new Vector2(0f, 1f);

        var percent = CreateText("ProgressText", CreateCentered("PercentArea", root, new Vector2(760f, 60f), new Vector2(0f, -200f)),
            "0%", 40, TextAlignmentOptions.MidlineRight);
        Stretch(percent.rectTransform);

        var status = CreateText("StatusText", CreateCentered("StatusArea", root, new Vector2(760f, 60f), new Vector2(0f, -330f)),
            "데이터 불러오는 중", 36, TextAlignmentOptions.Center);
        status.color = SubTextColor;
        Stretch(status.rectTransform);

        var so = new SerializedObject(panel);
        Set(so, "progressFill", fill);
        Set(so, "progressText", percent);
        Set(so, "statusText", status);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PanelLoading);
    }

    // ---------- 타이틀 ----------

    private static void BuildTitle()
    {
        var root = CreateScreenRoot("Panel_Title");
        var panel = root.gameObject.AddComponent<UITitlePanel>();
        CreateFullscreenImage("Background", root, BackgroundColor);

        var titleArea = CreateCentered("TitleArea", root, new Vector2(1000f, 400f), new Vector2(0f, 300f));
        var title = CreateText("Title", titleArea, GameTitle, 150, TextAlignmentOptions.Center);
        title.color = AccentColor;
        Stretch(title.rectTransform);
        title.rectTransform.offsetMin = new Vector2(0f, 120f);

        var subtitle = CreateText("Subtitle", titleArea, "턴제 카드 배틀", 48, TextAlignmentOptions.Center);
        subtitle.color = SubTextColor;
        Stretch(subtitle.rectTransform);
        subtitle.rectTransform.offsetMax = new Vector2(0f, -260f);

        var tap = CreateText("TapText", CreateCentered("TapArea", root, new Vector2(900f, 100f), new Vector2(0f, -560f)),
            "화면을 터치하여 시작", 46, TextAlignmentOptions.Center);
        Stretch(tap.rectTransform);

        // 화면 전체가 시작 버튼 (투명)
        var touch = CreateFullscreenImage("StartButton", root, new Color(0f, 0f, 0f, 0f));
        var startButton = touch.gameObject.AddComponent<Button>();
        startButton.targetGraphic = touch;
        startButton.transition = Selectable.Transition.None;

        var so = new SerializedObject(panel);
        Set(so, "startButton", startButton);
        Set(so, "tapText", tap);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PanelTitle);
    }

    // ---------- 로비 ----------

    private const float LobbyHeaderHeight = 170f;
    private const float LobbyTabBarHeight = 220f;
    private static readonly Color TabBarColor = new(0.05f, 0.06f, 0.09f, 1f);
    private static readonly Color LockColor = new(0.62f, 0.64f, 0.7f, 1f);

    private static void BuildLobby()
    {
        var root = CreateScreenRoot("Panel_Lobby");
        var panel = root.gameObject.AddComponent<UILobbyPanel>();
        CreateFullscreenImage("Background", root, BackgroundColor);

        // 탭별 화면 (헤더와 탭 바 사이)
        var pageArea = CreateRect("Pages", root);
        Stretch(pageArea);
        pageArea.offsetMin = new Vector2(0f, LobbyTabBarHeight);
        pageArea.offsetMax = new Vector2(0f, -LobbyHeaderHeight);

        // 템플릿 (비활성): 스테이지 슬롯, 카드
        var templates = CreateRect("Templates", root);
        templates.gameObject.SetActive(false);
        var slot = BuildStageSlot(templates);
        var cardTemplate = BuildCardView(templates, "CardView");

        var tabs = (LobbyTab[])System.Enum.GetValues(typeof(LobbyTab));
        var pages = new Object[tabs.Length];
        RectTransform content = null;
        UIDeckPage deckPage = null;
        UIShopPage shopPage = null;
        foreach (var tab in tabs)
        {
            var page = CreateRect($"Page_{tab}", pageArea);
            Stretch(page);
            pages[(int)tab] = page.gameObject;

            if (tab == LobbyTab.Battle)
                content = BuildStageList(page);
            else if (tab == LobbyTab.Deck)
                deckPage = BuildDeckPage(page, cardTemplate);
            else if (tab == LobbyTab.Shop)
                shopPage = BuildShopPage(page, templates);
            else
                BuildPlaceholderPage(page, tab);
        }

        // 상단: 뒤로 | 제목
        var header = CreateBand("Header", root, top: true, height: LobbyHeaderHeight);
        AddImage(header, PanelColor, null);
        var headerTitle = CreateText("Title", header, "스테이지 선택", 56, TextAlignmentOptions.Center);
        Stretch(headerTitle.rectTransform);
        var backButton = CreateButton("BackButton", header, "<", ButtonColor);
        var backRect = (RectTransform)backButton.transform;
        backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(0f, 0.5f);
        backRect.sizeDelta = new Vector2(110f, 100f);
        backRect.anchoredPosition = new Vector2(28f, 0f);

        // 골드 (오른쪽)
        var goldArea = CreateRect("Gold", header);
        goldArea.anchorMin = goldArea.anchorMax = goldArea.pivot = new Vector2(1f, 0.5f);
        goldArea.sizeDelta = new Vector2(300f, 80f);
        goldArea.anchoredPosition = new Vector2(-28f, 0f);
        AddImage(goldArea, DarkColor, roundSprite);
        var coin = CreateRect("Coin", goldArea);
        coin.anchorMin = coin.anchorMax = coin.pivot = new Vector2(0f, 0.5f);
        coin.sizeDelta = new Vector2(56f, 56f);
        coin.anchoredPosition = new Vector2(14f, 0f);
        AddImage(coin, AccentColor, circleSprite).type = Image.Type.Simple;
        var goldText = CreateText("GoldText", goldArea, "0", 44, TextAlignmentOptions.MidlineRight);
        Stretch(goldText.rectTransform);
        goldText.rectTransform.offsetMin = new Vector2(80f, 0f);
        goldText.rectTransform.offsetMax = new Vector2(-20f, 0f);
        goldText.color = AccentColor;

        // 하단 탭 바
        var tabBar = CreateBand("TabBar", root, top: false, height: LobbyTabBarHeight);
        AddImage(tabBar, TabBarColor, null, raycastTarget: true);
        var tabLayout = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 6f;
        tabLayout.padding = new RectOffset(8, 8, 10, 10);
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = false;
        tabLayout.childForceExpandHeight = true;

        var tabButtons = new Object[tabs.Length];
        foreach (var tab in tabs)
            tabButtons[(int)tab] = BuildTabButton(tabBar, tab);

        // 카드 상세 창 (덱 탭에서 띄움, 토스트보다 아래)
        var detail = BuildCardDetail(root);
        var deckSo = new SerializedObject(deckPage);
        Set(deckSo, "detail", detail);
        deckSo.ApplyModifiedPropertiesWithoutUndo();

        // 잠긴 탭 안내 토스트
        var toast = CreateCentered("Toast", root, new Vector2(860f, 120f));
        toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 0f);
        toast.anchoredPosition = new Vector2(0f, LobbyTabBarHeight + 110f);
        AddImage(toast, new Color(0f, 0f, 0f, 0.8f), roundSprite);
        var toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        var toastText = CreateText("Text", toast, "준비 중인 기능입니다", 40, TextAlignmentOptions.Center);
        Stretch(toastText.rectTransform);

        var so = new SerializedObject(panel);
        Set(so, "headerTitle", headerTitle);
        Set(so, "goldText", goldText);
        Set(so, "deckPage", deckPage);
        Set(so, "shopPage", shopPage);
        Set(so, "backButton", backButton);
        SetArray(so, "tabButtons", tabButtons);
        SetArray(so, "pages", pages);
        Set(so, "listContent", content);
        Set(so, "stageSlotTemplate", slot);
        Set(so, "toastGroup", toastGroup);
        Set(so, "toastText", toastText);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PanelLobby);
    }

    private static UILobbyTabButton BuildTabButton(RectTransform parent, LobbyTab tab)
    {
        var tabName = UILobbyPanel.GetTabName(tab);
        bool isSelected = tab == LobbyTab.Battle;
        bool isLocked = UILobbyPanel.IsUnlocked(tab) is false;

        var rect = CreateRect($"Tab_{tab}", parent);
        var background = AddImage(rect, Color.clear, roundSprite, raycastTarget: true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var layoutElement = rect.gameObject.AddComponent<LayoutElement>();
        layoutElement.minWidth = 0f;

        // 아이콘 자리 (임시: 원 + 첫 글자)
        var iconRect = CreateRect("Icon", rect);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.sizeDelta = new Vector2(110f, 110f);
        iconRect.anchoredPosition = new Vector2(0f, -14f);
        var icon = AddImage(iconRect, Color.white, circleSprite);
        icon.type = Image.Type.Simple;
        var iconText = CreateText("IconText", iconRect, tabName.Substring(0, 1), 52, TextAlignmentOptions.Center);
        Stretch(iconText.rectTransform);

        var lockIcon = BuildLockIcon(iconRect);

        var label = CreateText("Label", rect, tabName, 38, TextAlignmentOptions.Center);
        var labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.sizeDelta = new Vector2(0f, 60f);
        labelRect.anchoredPosition = new Vector2(0f, 8f);

        var tabButton = rect.gameObject.AddComponent<UILobbyTabButton>();
        var so = new SerializedObject(tabButton);
        Set(so, "button", button);
        Set(so, "background", background);
        Set(so, "icon", icon);
        Set(so, "iconText", iconText);
        Set(so, "label", label);
        Set(so, "lockIcon", lockIcon);
        Set(so, "layoutElement", layoutElement);
        so.ApplyModifiedPropertiesWithoutUndo();

        // 프리팹 미리보기용 초기 상태 (런타임엔 UILobbyPanel이 다시 설정)
        tabButton.SetState(isSelected, isLocked);
        return tabButton;
    }

    /// <summary>자물쇠: 고리(원 테두리처럼 보이게 원 두 겹) + 몸통</summary>
    private static GameObject BuildLockIcon(RectTransform parent)
    {
        var lockRect = CreateCentered("Lock", parent, new Vector2(60f, 70f));

        var shackle = CreateRect("Shackle", lockRect);
        shackle.anchorMin = shackle.anchorMax = shackle.pivot = new Vector2(0.5f, 1f);
        shackle.sizeDelta = new Vector2(44f, 44f);
        AddImage(shackle, LockColor, circleSprite).type = Image.Type.Simple;

        var hole = CreateCentered("Hole", shackle, new Vector2(24f, 24f));
        AddImage(hole, new Color(0.2f, 0.22f, 0.28f, 1f), circleSprite).type = Image.Type.Simple;

        var body = CreateRect("Body", lockRect);
        body.anchorMin = body.anchorMax = body.pivot = new Vector2(0.5f, 0f);
        body.sizeDelta = new Vector2(60f, 44f);
        AddImage(body, LockColor, roundSprite);

        return lockRect.gameObject;
    }

    // ---------- 덱 탭 ----------

    private static readonly Vector2 CardCellSize = new(220f, 320f);
    private const float CardProgressHeight = 50f;

    /// <summary>덱 화면 카드 한 장 (220x320): 등급 테두리 + 카드 몸통 + 아래 레벨업 진행 막대</summary>
    private static UICardView BuildCardView(RectTransform parent, string name)
    {
        var rect = CreateRect(name, parent);
        rect.sizeDelta = CardCellSize;
        var canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();

        // 교체 대상 강조 (테두리 바깥, 맨 뒤)
        var highlight = CreateRect("Highlight", rect);
        Stretch(highlight, -10f);
        AddImage(highlight, AccentColor, roundSprite);

        var frameRect = CreateRect("Frame", rect);
        Stretch(frameRect);
        frameRect.offsetMin = new Vector2(0f, CardProgressHeight + 6f);
        var frame = AddImage(frameRect, Color.white, roundSprite, raycastTarget: true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;

        var backgroundRect = CreateRect("Background", frameRect);
        Stretch(backgroundRect, 8f);
        var background = AddImage(backgroundRect, SlotColor, roundSprite);

        var costRect = CreateRect("Cost", backgroundRect);
        costRect.anchorMin = costRect.anchorMax = costRect.pivot = new Vector2(0f, 1f);
        costRect.sizeDelta = new Vector2(64f, 64f);
        costRect.anchoredPosition = new Vector2(8f, -8f);
        AddImage(costRect, EnergyColor, circleSprite).type = Image.Type.Simple;
        var costText = CreateText("Text", costRect, "1", 38, TextAlignmentOptions.Center);
        Stretch(costText.rectTransform);

        var nameText = CreateText("Name", backgroundRect, "카드", 40, TextAlignmentOptions.Center);
        Stretch(nameText.rectTransform, 8f);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 22f;
        nameText.fontSizeMax = 40f;

        var levelText = CreateText("Level", backgroundRect, "Lv.1", 30, TextAlignmentOptions.Bottom);
        Stretch(levelText.rectTransform, 10f);
        levelText.color = AccentColor;

        // 미보유 덮개
        var lockRect = CreateRect("Lock", frameRect);
        Stretch(lockRect);
        AddImage(lockRect, new Color(0f, 0f, 0f, 0.6f), roundSprite);
        var lockText = CreateText("Text", lockRect, "미획득", 28, TextAlignmentOptions.Bottom);
        Stretch(lockText.rectTransform, 14f);
        lockText.textWrappingMode = TextWrappingModes.Normal;
        lockText.color = SubTextColor;

        // 레벨업 진행 막대
        var bar = CreateBand("Progress", rect, top: false, height: CardProgressHeight);
        AddImage(bar, DarkColor, roundSprite);
        var fill = CreateFill("Fill", bar, EnergyColor);
        var fillImage = fill.GetComponent<Image>();
        var progressText = CreateText("Text", bar, "0 / 2", 26, TextAlignmentOptions.Center);
        Stretch(progressText.rectTransform);

        var view = rect.gameObject.AddComponent<UICardView>();
        var so = new SerializedObject(view);
        Set(so, "button", button);
        Set(so, "frame", frame);
        Set(so, "background", background);
        Set(so, "costText", costText);
        Set(so, "nameText", nameText);
        Set(so, "levelText", levelText);
        Set(so, "progressFill", fill);
        Set(so, "progressFillImage", fillImage);
        Set(so, "progressText", progressText);
        Set(so, "lockOverlay", lockRect.gameObject);
        Set(so, "lockText", lockText);
        Set(so, "highlight", highlight.gameObject);
        Set(so, "canvasGroup", canvasGroup);
        so.ApplyModifiedPropertiesWithoutUndo();

        highlight.gameObject.SetActive(false);
        lockRect.gameObject.SetActive(false);
        return view;
    }

    /// <summary>덱 탭: 스크롤 (배틀 덱 8장 + 카드 목록) + 교체 모드 안내 바</summary>
    private static UIDeckPage BuildDeckPage(RectTransform page, UICardView cardTemplate)
    {
        const float SwapBarHeight = 140f;

        var scrollRect = CreateRect("Scroll", page);
        Stretch(scrollRect);
        var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;

        var viewport = CreateRect("Viewport", scrollRect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        AddImage(viewport, new Color(0f, 0f, 0f, 0f), null, raycastTarget: true);

        var content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        AddVerticalLayout(content, 24f, new RectOffset(40, 40, 30, (int)SwapBarHeight + 40));
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;

        var deckTitle = CreateText("DeckTitle", content, "배틀 덱", 46, TextAlignmentOptions.MidlineLeft);
        SetLayout(deckTitle.rectTransform, 0f, 1000f, 70f);
        var deckGrid = CreateCardGrid("DeckGrid", content);

        var collectionTitle = CreateText("CollectionTitle", content, "카드 목록", 46, TextAlignmentOptions.MidlineLeft);
        SetLayout(collectionTitle.rectTransform, 0f, 1000f, 90f);
        collectionTitle.alignment = TextAlignmentOptions.BottomLeft;
        var collectionGrid = CreateCardGrid("CollectionGrid", content);

        // 교체 모드 안내 (페이지 아래쪽 고정)
        var swapBar = CreateBand("SwapBar", page, top: false, height: SwapBarHeight);
        AddImage(swapBar, new Color(0.08f, 0.09f, 0.13f, 0.95f), null, raycastTarget: true);
        var swapText = CreateText("Text", swapBar, "바꿀 덱 카드를 누르세요", 38, TextAlignmentOptions.MidlineLeft);
        Stretch(swapText.rectTransform);
        swapText.rectTransform.offsetMin = new Vector2(40f, 0f);
        swapText.rectTransform.offsetMax = new Vector2(-260f, 0f);
        var cancelButton = CreateButton("CancelButton", swapBar, "취소", ButtonColor);
        var cancelRect = (RectTransform)cancelButton.transform;
        cancelRect.anchorMin = cancelRect.anchorMax = cancelRect.pivot = new Vector2(1f, 0.5f);
        cancelRect.sizeDelta = new Vector2(200f, 96f);
        cancelRect.anchoredPosition = new Vector2(-30f, 0f);
        swapBar.gameObject.SetActive(false);

        var deckPage = page.gameObject.AddComponent<UIDeckPage>();
        var so = new SerializedObject(deckPage);
        Set(so, "deckGrid", deckGrid);
        Set(so, "collectionGrid", collectionGrid);
        Set(so, "cardTemplate", cardTemplate);
        Set(so, "deckTitleText", deckTitle);
        Set(so, "collectionTitleText", collectionTitle);
        Set(so, "swapBar", swapBar.gameObject);
        Set(so, "swapText", swapText);
        Set(so, "swapCancelButton", cancelButton);
        so.ApplyModifiedPropertiesWithoutUndo();
        return deckPage;
    }

    private static RectTransform CreateCardGrid(string name, RectTransform parent)
    {
        var grid = CreateRect(name, parent);
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = CardCellSize;
        layout.spacing = new Vector2(24f, 30f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.padding = new RectOffset(0, 0, 10, 10);
        return grid;
    }

    /// <summary>카드 상세 창 (로비 전체를 덮음, 처음엔 꺼져 있음)</summary>
    private static UICardDetail BuildCardDetail(RectTransform root)
    {
        var rect = CreateRect("CardDetail", root);
        Stretch(rect);

        var dim = CreateFullscreenImage("Dim", rect, new Color(0f, 0f, 0f, 0.7f));
        var dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.targetGraphic = dim;
        dimButton.transition = Selectable.Transition.None;

        var card = CreateCentered("Card", rect, new Vector2(920f, 1240f));
        AddImage(card, SlotColor, roundSprite, raycastTarget: true);

        var nameText = CreateText("Name", CreateBand("NameArea", card, top: true, height: 100f, offset: 40f), "카드 이름", 64, TextAlignmentOptions.Center);
        Stretch(nameText.rectTransform);
        var rarityText = CreateText("Rarity", CreateBand("RarityArea", card, top: true, height: 60f, offset: 140f), "일반", 36, TextAlignmentOptions.Center);
        Stretch(rarityText.rectTransform);
        rarityText.color = SubTextColor;

        var closeButton = CreateButton("CloseButton", card, "X", ButtonColor);
        var closeRect = (RectTransform)closeButton.transform;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(90f, 90f);
        closeRect.anchoredPosition = new Vector2(-24f, -24f);

        var cardView = BuildCardView(card, "CardView");
        var cardRect = (RectTransform)cardView.transform;
        cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0f, 1f);
        cardRect.anchoredPosition = new Vector2(70f, -230f);

        var statsText = CreateText("Stats", card, "비용", 40, TextAlignmentOptions.TopLeft);
        var statsRect = statsText.rectTransform;
        statsRect.anchorMin = new Vector2(0f, 1f);
        statsRect.anchorMax = new Vector2(1f, 1f);
        statsRect.pivot = new Vector2(0f, 1f);
        statsRect.offsetMin = new Vector2(340f, -230f - 330f);
        statsRect.offsetMax = new Vector2(-50f, -240f);
        statsText.lineSpacing = 24f;

        var descriptionArea = CreateBand("DescriptionArea", card, top: true, height: 220f, offset: 600f);
        AddImage(descriptionArea, DarkColor, roundSprite);
        descriptionArea.offsetMin = new Vector2(50f, descriptionArea.offsetMin.y);
        descriptionArea.offsetMax = new Vector2(-50f, descriptionArea.offsetMax.y);
        var descriptionText = CreateText("Description", descriptionArea, "설명", 42, TextAlignmentOptions.Center);
        Stretch(descriptionText.rectTransform, 24f);
        descriptionText.textWrappingMode = TextWrappingModes.Normal;

        var upgradeButton = CreateButton("UpgradeButton", CreateBand("UpgradeArea", card, top: false, height: 140f, offset: 210f), "레벨업", ButtonColor);
        Stretch((RectTransform)upgradeButton.transform);
        ((RectTransform)upgradeButton.transform).offsetMin = new Vector2(60f, 0f);
        ((RectTransform)upgradeButton.transform).offsetMax = new Vector2(-60f, 0f);
        var upgradeLabel = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
        upgradeLabel.fontSize = 42;

        var useButton = CreateButton("UseButton", CreateBand("UseArea", card, top: false, height: 140f, offset: 50f), "덱에 넣기", PrimaryButtonColor);
        Stretch((RectTransform)useButton.transform);
        ((RectTransform)useButton.transform).offsetMin = new Vector2(60f, 0f);
        ((RectTransform)useButton.transform).offsetMax = new Vector2(-60f, 0f);
        var useLabel = useButton.GetComponentInChildren<TextMeshProUGUI>();
        useLabel.fontSize = 42;

        var detail = rect.gameObject.AddComponent<UICardDetail>();
        var so = new SerializedObject(detail);
        Set(so, "dimButton", dimButton);
        Set(so, "closeButton", closeButton);
        Set(so, "cardView", cardView);
        Set(so, "nameText", nameText);
        Set(so, "rarityText", rarityText);
        Set(so, "descriptionText", descriptionText);
        Set(so, "statsText", statsText);
        Set(so, "upgradeButton", upgradeButton);
        Set(so, "upgradeButtonImage", upgradeButton.targetGraphic);
        Set(so, "upgradeLabel", upgradeLabel);
        Set(so, "useButton", useButton);
        Set(so, "useLabel", useLabel);
        so.ApplyModifiedPropertiesWithoutUndo();

        rect.gameObject.SetActive(false);
        return detail;
    }

    // ---------- 상점 탭 ----------

    private static UIShopPage BuildShopPage(RectTransform page, RectTransform templates)
    {
        var content = BuildStageList(page, "ShopList");
        var slot = BuildShopItemSlot(templates);

        var shopPage = page.gameObject.AddComponent<UIShopPage>();
        var so = new SerializedObject(shopPage);
        Set(so, "listContent", content);
        Set(so, "slotTemplate", slot);
        so.ApplyModifiedPropertiesWithoutUndo();
        return shopPage;
    }

    private static UIShopItemSlot BuildShopItemSlot(RectTransform parent)
    {
        const float Height = 230f;
        var slotRect = CreateRect("ShopItemSlot", parent);
        slotRect.sizeDelta = new Vector2(1000f, Height);
        AddImage(slotRect, SlotColor, roundSprite);
        SetLayout(slotRect, 0f, 1000f, Height);

        var nameText = CreateText("NameText", slotRect, "카드 묶음 (중)", 54, TextAlignmentOptions.TopLeft);
        PlaceInSlot(nameText.rectTransform, top: 40f, height: 70f);

        var descriptionText = CreateText("DescriptionText", slotRect, "카드 10장 · 레어 이상 1장 보장", 34, TextAlignmentOptions.TopLeft);
        descriptionText.color = SubTextColor;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        PlaceInSlot(descriptionText.rectTransform, top: 125f, height: 80f);

        // 가격 버튼: 동전 + 가격
        var buyButton = CreateButton("BuyButton", slotRect, string.Empty, ButtonColor);
        var buyRect = (RectTransform)buyButton.transform;
        buyRect.anchorMin = buyRect.anchorMax = buyRect.pivot = new Vector2(1f, 0.5f);
        buyRect.sizeDelta = new Vector2(230f, 130f);
        buyRect.anchoredPosition = new Vector2(-30f, 0f);
        var emptyLabel = buyButton.GetComponentInChildren<TextMeshProUGUI>();
        if (emptyLabel != null)
            Object.DestroyImmediate(emptyLabel.gameObject);

        var coin = CreateRect("Coin", buyRect);
        coin.anchorMin = coin.anchorMax = coin.pivot = new Vector2(0f, 0.5f);
        coin.sizeDelta = new Vector2(48f, 48f);
        coin.anchoredPosition = new Vector2(22f, 0f);
        AddImage(coin, AccentColor, circleSprite).type = Image.Type.Simple;

        var priceText = CreateText("PriceText", buyRect, "300", 44, TextAlignmentOptions.MidlineRight);
        Stretch(priceText.rectTransform);
        priceText.rectTransform.offsetMin = new Vector2(76f, 0f);
        priceText.rectTransform.offsetMax = new Vector2(-22f, 0f);
        priceText.color = AccentColor;

        var slot = slotRect.gameObject.AddComponent<UIShopItemSlot>();
        var so = new SerializedObject(slot);
        Set(so, "nameText", nameText);
        Set(so, "descriptionText", descriptionText);
        Set(so, "buyButton", buyButton);
        Set(so, "priceText", priceText);
        so.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }

    private static void BuildPlaceholderPage(RectTransform page, LobbyTab tab)
    {
        var text = CreateText("ComingSoon", CreateCentered("Center", page, new Vector2(900f, 300f)),
            $"{UILobbyPanel.GetTabName(tab)}\n<size=60%>준비 중</size>", 80, TextAlignmentOptions.Center);
        text.color = SubTextColor;
        text.textWrappingMode = TextWrappingModes.Normal;
        Stretch(text.rectTransform);
    }

    /// <summary>세로 스크롤 목록 (전투 탭 스테이지, 상점 상품). Content를 돌려준다.</summary>
    private static RectTransform BuildStageList(RectTransform page, string name = "StageList")
    {
        var scrollRect = CreateRect(name, page);
        Stretch(scrollRect);
        scrollRect.offsetMin = new Vector2(40f, 30f);
        scrollRect.offsetMax = new Vector2(-40f, -30f);
        var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;

        var viewport = CreateRect("Viewport", scrollRect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        AddImage(viewport, new Color(0f, 0f, 0f, 0f), null, raycastTarget: true); // 빈 곳도 드래그되게

        var content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        AddVerticalLayout(content, 28f);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        return content;
    }

    private static UIStageSlot BuildStageSlot(RectTransform parent)
    {
        const float Height = 250f;
        var slotRect = CreateRect("StageSlot", parent);
        slotRect.sizeDelta = new Vector2(1000f, Height);
        AddImage(slotRect, SlotColor, roundSprite);
        SetLayout(slotRect, 0f, 1000f, Height);

        var nameText = CreateText("NameText", slotRect, "Stage01", 56, TextAlignmentOptions.TopLeft);
        PlaceInSlot(nameText.rectTransform, top: 30f, height: 70f);

        var infoText = CreateText("InfoText", slotRect, "웨이브 3", 38, TextAlignmentOptions.TopLeft);
        infoText.color = AccentColor;
        PlaceInSlot(infoText.rectTransform, top: 110f, height: 50f);

        var monsterText = CreateText("MonsterText", slotRect, "해골 병사 · 고블린 도적", 32, TextAlignmentOptions.TopLeft);
        monsterText.color = SubTextColor;
        PlaceInSlot(monsterText.rectTransform, top: 170f, height: 50f);

        var playButton = CreateButton("PlayButton", slotRect, "출전", PrimaryButtonColor);
        var playRect = (RectTransform)playButton.transform;
        playRect.anchorMin = playRect.anchorMax = playRect.pivot = new Vector2(1f, 0.5f);
        playRect.sizeDelta = new Vector2(220f, 130f);
        playRect.anchoredPosition = new Vector2(-30f, 0f);

        var canvasGroup = slotRect.gameObject.AddComponent<CanvasGroup>();

        var slot = slotRect.gameObject.AddComponent<UIStageSlot>();
        var so = new SerializedObject(slot);
        Set(so, "nameText", nameText);
        Set(so, "infoText", infoText);
        Set(so, "monsterText", monsterText);
        Set(so, "playButton", playButton);
        Set(so, "playButtonLabel", playButton.GetComponentInChildren<TextMeshProUGUI>());
        Set(so, "canvasGroup", canvasGroup);
        so.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }

    /// <summary>슬롯 왼쪽 텍스트 줄 (오른쪽은 출전 버튼 자리)</summary>
    private static void PlaceInSlot(RectTransform rect, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(40f, -top - height);
        rect.offsetMax = new Vector2(-290f, -top);
    }

    // ---------- 결과 팝업 ----------

    private static void BuildResultPopup()
    {
        var root = CreateScreenRoot("Popup_Result");
        var popup = root.gameObject.AddComponent<UIResultPopup>();
        CreateFullscreenImage("Dim", root, new Color(0f, 0f, 0f, 0.7f));

        var card = CreateCentered("Card", root, new Vector2(900f, 1200f));
        AddImage(card, SlotColor, roundSprite, raycastTarget: true);

        var band = CreateBand("TitleBand", card, top: true, height: 170f);
        var bandImage = AddImage(band, AccentColor, roundSprite);
        var titleText = CreateText("TitleText", band, "스테이지 클리어!", 76, TextAlignmentOptions.Center);
        titleText.color = new Color(0.1f, 0.1f, 0.12f);
        Stretch(titleText.rectTransform);

        var stageText = CreateText("StageText", CreateBand("StageArea", card, top: true, height: 80f, offset: 200f),
            "Stage01", 44, TextAlignmentOptions.Center);
        stageText.color = SubTextColor;
        Stretch(stageText.rectTransform);

        var statsArea = CreateBand("StatsArea", card, top: true, height: 330f, offset: 300f);
        var statsText = CreateText("StatsText", statsArea, "진행 턴<pos=55%><b>12</b>\n웨이브<pos=55%><b>3 / 3</b>\n남은 HP<pos=55%><b>37 / 100</b>", 50, TextAlignmentOptions.MidlineLeft);
        statsText.lineSpacing = 30f;
        Stretch(statsText.rectTransform);
        statsText.rectTransform.offsetMin = new Vector2(100f, 0f);
        statsText.rectTransform.offsetMax = new Vector2(-80f, 0f);

        // 보상: 골드 + 카드 (자동 줄바꿈)
        var rewardArea = CreateBand("RewardArea", card, top: true, height: 300f, offset: 650f);
        AddImage(rewardArea, DarkColor, roundSprite);
        rewardArea.offsetMin = new Vector2(50f, rewardArea.offsetMin.y);
        rewardArea.offsetMax = new Vector2(-50f, rewardArea.offsetMax.y);
        var rewardText = CreateText("RewardText", rewardArea, "<color=#F5B847>골드 +50</color>\n베기 ×2   찌르기 ×1 <color=#7CDB8A>NEW</color>", 40, TextAlignmentOptions.Center);
        Stretch(rewardText.rectTransform, 20f);
        rewardText.textWrappingMode = TextWrappingModes.Normal;
        rewardText.lineSpacing = 20f;

        var buttons = CreateBand("Buttons", card, top: false, height: 150f, offset: 50f);
        var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 30f;
        layout.padding = new RectOffset(50, 50, 0, 0);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        var retryButton = CreateButton("RetryButton", buttons, "다시하기", ButtonColor);
        var lobbyButton = CreateButton("LobbyButton", buttons, "로비로", ButtonColor);
        var nextButton = CreateButton("NextButton", buttons, "다음 스테이지", PrimaryButtonColor);

        var so = new SerializedObject(popup);
        Set(so, "nextButton", nextButton);
        Set(so, "rewardText", rewardText);
        Set(so, "titleBand", bandImage);
        Set(so, "titleText", titleText);
        Set(so, "stageText", stageText);
        Set(so, "statsText", statsText);
        Set(so, "retryButton", retryButton);
        Set(so, "lobbyButton", lobbyButton);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PopupResult);
    }

    // ---------- 일시정지 팝업 ----------

    private static void BuildPausePopup()
    {
        var root = CreateScreenRoot("Popup_Pause");
        var popup = root.gameObject.AddComponent<UIPausePopup>();
        CreateFullscreenImage("Dim", root, new Color(0f, 0f, 0f, 0.7f));

        var card = CreateCentered("Card", root, new Vector2(760f, 1150f));
        AddImage(card, SlotColor, roundSprite, raycastTarget: true);

        var title = CreateText("Title", CreateBand("TitleArea", card, top: true, height: 180f), "일시정지", 72, TextAlignmentOptions.Center);
        Stretch(title.rectTransform);

        var list = CreateRect("Buttons", card);
        Stretch(list);
        list.offsetMin = new Vector2(80f, 60f);
        list.offsetMax = new Vector2(-80f, -200f);
        AddVerticalLayout(list, 36f, alignment: TextAnchor.MiddleCenter);

        var resumeButton = CreateButton("ResumeButton", list, "계속하기", PrimaryButtonColor);
        var retryButton = CreateButton("RetryButton", list, "다시하기", ButtonColor);
        var helpButton = CreateButton("HelpButton", list, "도움말", ButtonColor);
        var soundButton = CreateButton("SoundButton", list, "소리: 켜짐", ButtonColor);
        var lobbyButton = CreateButton("LobbyButton", list, "로비로", ButtonColor);
        foreach (var button in new[] { resumeButton, retryButton, helpButton, soundButton, lobbyButton })
            SetLayout((RectTransform)button.transform, 0f, 600f, 140f);

        var so = new SerializedObject(popup);
        Set(so, "resumeButton", resumeButton);
        Set(so, "retryButton", retryButton);
        Set(so, "helpButton", helpButton);
        Set(so, "soundButton", soundButton);
        Set(so, "soundLabel", soundButton.GetComponentInChildren<TextMeshProUGUI>());
        Set(so, "lobbyButton", lobbyButton);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PopupPause);
    }

    // ---------- 안내 팝업 (공용) ----------

    private static void BuildMessagePopup()
    {
        var root = CreateScreenRoot("Popup_Message");
        var popup = root.gameObject.AddComponent<UIMessagePopup>();
        CreateFullscreenImage("Dim", root, new Color(0f, 0f, 0f, 0.7f));

        var card = CreateCentered("Card", root, new Vector2(900f, 900f));
        AddImage(card, SlotColor, roundSprite, raycastTarget: true);

        var title = CreateText("Title", CreateBand("TitleArea", card, top: true, height: 170f), "알림", 60, TextAlignmentOptions.Center);
        title.color = AccentColor;
        Stretch(title.rectTransform, 20f);

        var message = CreateText("Message", card, "내용", 42, TextAlignmentOptions.Center);
        Stretch(message.rectTransform);
        message.rectTransform.offsetMin = new Vector2(60f, 230f);
        message.rectTransform.offsetMax = new Vector2(-60f, -180f);
        message.textWrappingMode = TextWrappingModes.Normal;
        message.enableAutoSizing = true;
        message.fontSizeMin = 26f;
        message.fontSizeMax = 42f;
        message.lineSpacing = 12f;

        var buttons = CreateBand("Buttons", card, top: false, height: 150f, offset: 50f);
        var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 30f;
        layout.padding = new RectOffset(50, 50, 0, 0);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        var cancelButton = CreateButton("CancelButton", buttons, "취소", ButtonColor);
        var confirmButton = CreateButton("ConfirmButton", buttons, "확인", PrimaryButtonColor);
        foreach (var button in new[] { cancelButton, confirmButton })
            button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 46;

        var so = new SerializedObject(popup);
        Set(so, "titleText", title);
        Set(so, "messageText", message);
        Set(so, "confirmButton", confirmButton);
        Set(so, "confirmLabel", confirmButton.GetComponentInChildren<TextMeshProUGUI>());
        Set(so, "cancelButton", cancelButton);
        Set(so, "cancelLabel", cancelButton.GetComponentInChildren<TextMeshProUGUI>());
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PopupMessage);
    }

    // ---------- 치트 (에디터·DEV·QA) ----------

    private static void BuildCheatPanel()
    {
        var root = CreateScreenRoot("Popup_Cheat");
        var canvas = root.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        root.gameObject.AddComponent<GraphicRaycaster>();
        var panel = root.gameObject.AddComponent<UICheatPanel>();

        var toggleButton = CreateButton("ToggleButton", root, "치트", new Color(0.75f, 0.2f, 0.25f, 0.75f));
        var toggleRect = (RectTransform)toggleButton.transform;
        toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = new Vector2(0f, 0.5f);
        toggleRect.sizeDelta = new Vector2(110f, 90f);
        toggleRect.anchoredPosition = new Vector2(10f, 380f);

        var list = CreateRect("List", root);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(0f, 0.5f);
        list.sizeDelta = new Vector2(620f, 1180f);
        list.anchoredPosition = new Vector2(130f, 0f);
        AddImage(list, new Color(0.05f, 0.05f, 0.08f, 0.95f), roundSprite, raycastTarget: true);
        AddVerticalLayout(list, 16f, new RectOffset(30, 30, 30, 30));

        var title = CreateText("Title", list, "치트 (DEV·QA)", 44, TextAlignmentOptions.Center);
        title.color = new Color(1f, 0.5f, 0.5f);
        SetLayout(title.rectTransform, 0f, 560f, 70f);

        Button AddCheatButton(string name, string label, Color color)
        {
            var button = CreateButton(name, list, label, color);
            button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 38;
            SetLayout((RectTransform)button.transform, 0f, 560f, 104f);
            return button;
        }

        var battleColor = new Color(0.75f, 0.3f, 0.3f, 1f);
        var winButton = AddCheatButton("WinButton", "즉시 승리", battleColor);
        var godButton = AddCheatButton("GodButton", "무적: 꺼짐", battleColor);
        var energyButton = AddCheatButton("EnergyButton", "행동력 가득", battleColor);
        var clearStagesButton = AddCheatButton("ClearStagesButton", "모든 스테이지 클리어", PrimaryButtonColor);
        var goldButton = AddCheatButton("GoldButton", "골드 +1000", PrimaryButtonColor);
        var cardsButton = AddCheatButton("CardsButton", "모든 카드 +10장", PrimaryButtonColor);
        var maxLevelButton = AddCheatButton("MaxLevelButton", "카드 전부 최대 레벨", PrimaryButtonColor);
        var resetButton = AddCheatButton("ResetButton", "저장 데이터 초기화", ButtonColor);

        var message = CreateText("Message", list, string.Empty, 34, TextAlignmentOptions.Center);
        message.color = AccentColor;
        SetLayout(message.rectTransform, 0f, 560f, 60f);

        var so = new SerializedObject(panel);
        Set(so, "toggleButton", toggleButton);
        Set(so, "listRoot", list.gameObject);
        Set(so, "winButton", winButton);
        Set(so, "godButton", godButton);
        Set(so, "godLabel", godButton.GetComponentInChildren<TextMeshProUGUI>());
        Set(so, "energyButton", energyButton);
        Set(so, "clearStagesButton", clearStagesButton);
        Set(so, "goldButton", goldButton);
        Set(so, "cardsButton", cardsButton);
        Set(so, "maxLevelButton", maxLevelButton);
        Set(so, "resetButton", resetButton);
        Set(so, "messageText", message);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PopupCheat);
    }

    // ---------- 공통 ----------

    private static RectTransform CreateScreenRoot(string name)
    {
        var root = CreateRect(name, null);
        Stretch(root);
        return root;
    }
}
