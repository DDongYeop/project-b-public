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

        var tabs = (LobbyTab[])System.Enum.GetValues(typeof(LobbyTab));
        var pages = new Object[tabs.Length];
        RectTransform content = null;
        foreach (var tab in tabs)
        {
            var page = CreateRect($"Page_{tab}", pageArea);
            Stretch(page);
            pages[(int)tab] = page.gameObject;

            if (tab == LobbyTab.Battle)
                content = BuildStageList(page);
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

        // 슬롯 템플릿 (비활성)
        var templates = CreateRect("Templates", root);
        templates.gameObject.SetActive(false);
        var slot = BuildStageSlot(templates);

        var so = new SerializedObject(panel);
        Set(so, "headerTitle", headerTitle);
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

    private static void BuildPlaceholderPage(RectTransform page, LobbyTab tab)
    {
        var text = CreateText("ComingSoon", CreateCentered("Center", page, new Vector2(900f, 300f)),
            $"{UILobbyPanel.GetTabName(tab)}\n<size=60%>준비 중</size>", 80, TextAlignmentOptions.Center);
        text.color = SubTextColor;
        text.textWrappingMode = TextWrappingModes.Normal;
        Stretch(text.rectTransform);
    }

    /// <summary>전투 탭: 스테이지 스크롤 목록. Content를 돌려준다.</summary>
    private static RectTransform BuildStageList(RectTransform page)
    {
        var scrollRect = CreateRect("StageList", page);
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

        var card = CreateCentered("Card", root, new Vector2(880f, 940f));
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

        var buttons = CreateBand("Buttons", card, top: false, height: 150f, offset: 50f);
        var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 40f;
        layout.padding = new RectOffset(60, 60, 0, 0);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        var retryButton = CreateButton("RetryButton", buttons, "다시하기", ButtonColor);
        var lobbyButton = CreateButton("LobbyButton", buttons, "로비로", PrimaryButtonColor);

        var so = new SerializedObject(popup);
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

        var card = CreateCentered("Card", root, new Vector2(760f, 820f));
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
        var lobbyButton = CreateButton("LobbyButton", list, "로비로", ButtonColor);
        foreach (var button in new[] { resumeButton, retryButton, lobbyButton })
            SetLayout((RectTransform)button.transform, 0f, 600f, 140f);

        var so = new SerializedObject(popup);
        Set(so, "resumeButton", resumeButton);
        Set(so, "retryButton", retryButton);
        Set(so, "lobbyButton", lobbyButton);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root.gameObject, UIKey.PopupPause);
    }

    // ---------- 공통 ----------

    private static RectTransform CreateScreenRoot(string name)
    {
        var root = CreateRect(name, null);
        Stretch(root);
        return root;
    }
}
