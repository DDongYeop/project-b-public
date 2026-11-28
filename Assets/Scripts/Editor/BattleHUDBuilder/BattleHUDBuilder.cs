using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static UIBuildKit;

/// <summary>
/// 전투 HUD 프리팹(HUD_Battle)을 코드로 만든다. (메뉴 Tools > Project B > Battle HUD) 레이아웃을 바꾸려면 여기를 고치고 메뉴로 다시 생성한다.
/// 생성 후 프리팹을 에디터에서 직접 손봐도 되지만, 다시 생성하면 덮어써진다.
/// </summary>
public static class BattleHUDBuilder
{
    private const string PrefabPath = "Assets/Assets/Prefab/HUD/HUD_Battle.prefab";
    private const string PreviewDirectory = "Temp/HUDPreview";

    // 모바일 세로(1080x1920) 기준
    private const float BottomPanelHeight = 420f;
    private const float CardWidth = 200f;
    private const float CardMinWidth = 120f;
    private const float CardHeight = 290f;
    private const float SideColumnWidth = 190f;



    [MenuItem("Tools/Project B/Battle HUD/Build Prefab")]
    public static void BuildPrefab()
    {
        LoadAssets();

        var root = CreateRect("HUD_Battle", null);
        Stretch(root);
        var hud = root.gameObject.AddComponent<UIHUDBattle>();

        // 템플릿 보관용 (비활성). 런타임에 복제해서 쓴다.
        var templates = CreateRect("Templates", root);
        templates.gameObject.SetActive(false);
        var cardTemplate = BuildCardSlot(templates);
        var infoTemplate = BuildEntityInfo(templates);

        // 캐릭터 발밑 정보 레이어 (화면 전체, 입력 막지 않음)
        var infoLayer = CreateRect("EntityInfoLayer", root);
        Stretch(infoLayer);

        // 하단 패널
        var bottom = CreateRect("BottomPanel", root);
        bottom.anchorMin = new Vector2(0f, 0f);
        bottom.anchorMax = new Vector2(1f, 0f);
        bottom.pivot = new Vector2(0.5f, 0f);
        bottom.sizeDelta = new Vector2(0f, BottomPanelHeight);
        AddImage(bottom, PanelColor, roundSprite, raycastTarget: true);

        // 상태 줄: 턴 | 행동력 바
        var statusRow = CreateRect("StatusRow", bottom);
        statusRow.anchorMin = new Vector2(0f, 1f);
        statusRow.anchorMax = new Vector2(1f, 1f);
        statusRow.pivot = new Vector2(0.5f, 1f);
        statusRow.sizeDelta = new Vector2(-40f, 64f);
        statusRow.anchoredPosition = new Vector2(0f, -16f);

        var turnText = CreateText("TurnText", statusRow, "Wave 1   Turn 1", 38, TextAlignmentOptions.MidlineLeft);
        var turnRect = turnText.rectTransform;
        turnRect.anchorMin = new Vector2(0f, 0f);
        turnRect.anchorMax = new Vector2(0.4f, 1f);
        turnRect.sizeDelta = Vector2.zero;

        var energyBar = CreateRect("EnergyBar", statusRow);
        energyBar.anchorMin = new Vector2(0.4f, 0.1f);
        energyBar.anchorMax = new Vector2(1f, 0.9f);
        energyBar.sizeDelta = Vector2.zero;
        AddImage(energyBar, SlotColor, roundSprite);
        var energyFill = CreateFill("Fill", energyBar, EnergyColor);
        var energyText = CreateText("EnergyText", energyBar, "행동력 0 / 10", 36, TextAlignmentOptions.Center);
        Stretch(energyText.rectTransform);

        // 카드 줄: 손패(가로 배치) + 오른쪽 열(다음 카드, 대기)
        var cardRow = CreateRect("CardRow", bottom);
        cardRow.anchorMin = new Vector2(0f, 0f);
        cardRow.anchorMax = new Vector2(1f, 1f);
        cardRow.offsetMin = new Vector2(20f, 20f);
        cardRow.offsetMax = new Vector2(-20f, -96f);
        var rowLayout = cardRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        var cardContainer = CreateRect("CardContainer", cardRow);
        var cardLayout = cardContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
        cardLayout.spacing = 12f;
        cardLayout.childAlignment = TextAnchor.MiddleCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = false;
        cardLayout.childForceExpandHeight = false;
        SetLayout(cardContainer, CardMinWidth, CardWidth * 4f + 36f, CardHeight, flexibleWidth: 1f);

        var side = CreateRect("SideColumn", cardRow);
        var sideLayout = side.gameObject.AddComponent<VerticalLayoutGroup>();
        sideLayout.spacing = 12f;
        sideLayout.childControlWidth = true;
        sideLayout.childControlHeight = true;
        sideLayout.childForceExpandWidth = true;
        sideLayout.childForceExpandHeight = false;
        SetLayout(side, SideColumnWidth, SideColumnWidth, CardHeight);

        var nextBox = CreateRect("NextCard", side);
        AddImage(nextBox, SlotColor, roundSprite);
        SetLayout(nextBox, SideColumnWidth, SideColumnWidth, 160f);
        var nextLabel = CreateText("Label", nextBox, "다음 카드", 28, TextAlignmentOptions.Top);
        nextLabel.color = new Color(0.7f, 0.72f, 0.8f);
        Stretch(nextLabel.rectTransform, 10f);
        var nextCardText = CreateText("NextCardText", nextBox, "-", 38, TextAlignmentOptions.Center);
        nextCardText.enableAutoSizing = true;
        nextCardText.fontSizeMin = 24;
        nextCardText.fontSizeMax = 38;
        Stretch(nextCardText.rectTransform, 10f);
        nextCardText.rectTransform.offsetMax = new Vector2(-10f, -44f);

        var waitButton = CreateButton("WaitButton", side, "대기\n<size=60%>카드 순환</size>", new Color(0.32f, 0.34f, 0.4f));
        SetLayout((RectTransform)waitButton.transform, SideColumnWidth, SideColumnWidth, 110f);

        // 상단 바: 스테이지 이름 | 일시정지 버튼
        var topBar = CreateBand("TopBar", root, top: true, height: 120f);
        AddImage(topBar, PanelColor, null, raycastTarget: false);
        var stageNameText = CreateText("StageNameText", topBar, "Stage", 40, TextAlignmentOptions.MidlineLeft);
        stageNameText.rectTransform.anchorMin = new Vector2(0f, 0f);
        stageNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
        stageNameText.rectTransform.offsetMin = new Vector2(36f, 0f);
        stageNameText.rectTransform.offsetMax = new Vector2(-160f, 0f);
        var pauseButton = CreateButton("PauseButton", topBar, "II", ButtonColor);
        var pauseRect = (RectTransform)pauseButton.transform;
        pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = new Vector2(1f, 0.5f);
        pauseRect.sizeDelta = new Vector2(96f, 88f);
        pauseRect.anchoredPosition = new Vector2(-24f, 0f);

        // 직렬화 필드 연결
        var so = new SerializedObject(hud);
        Set(so, "turnText", turnText);
        Set(so, "energyText", energyText);
        Set(so, "energyFill", energyFill);
        Set(so, "cardContainer", cardContainer);
        Set(so, "cardSlotTemplate", cardTemplate);
        Set(so, "nextCardText", nextCardText);
        Set(so, "waitButton", waitButton);
        Set(so, "entityInfoLayer", infoLayer);
        Set(so, "entityInfoTemplate", infoTemplate);
        Set(so, "stageNameText", stageNameText);
        Set(so, "pauseButton", pauseButton);
        so.FindProperty("HudIndex").intValue = 10;
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath, out var success);
        Object.DestroyImmediate(root.gameObject);
        AssetDatabase.SaveAssets();

        Debug.Log(success ? $"[BattleHUDBuilder] Saved {PrefabPath}" : $"[BattleHUDBuilder] Failed to save {PrefabPath}");
    }

    private static UICardSlot BuildCardSlot(RectTransform parent)
    {
        var card = CreateRect("CardSlot", parent);
        card.sizeDelta = new Vector2(CardWidth, CardHeight);
        var background = AddImage(card, UICardSlot.GetCardColor(SkillType.Normal), roundSprite, raycastTarget: true);
        var canvasGroup = card.gameObject.AddComponent<CanvasGroup>();
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        SetLayout(card, CardMinWidth, CardWidth, CardHeight);

        // 비용 (왼쪽 위 원)
        var cost = CreateRect("Cost", card);
        cost.anchorMin = cost.anchorMax = new Vector2(0f, 1f);
        cost.pivot = new Vector2(0f, 1f);
        cost.sizeDelta = new Vector2(68f, 68f);
        cost.anchoredPosition = new Vector2(8f, -8f);
        AddImage(cost, EnergyColor, circleSprite).type = Image.Type.Simple;
        var costText = CreateText("CostText", cost, "1", 42, TextAlignmentOptions.Center);
        Stretch(costText.rectTransform);

        // 이름 (가운데)
        var nameText = CreateText("NameText", card, "카드", 46, TextAlignmentOptions.Center);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 24;
        nameText.fontSizeMax = 46;
        Stretch(nameText.rectTransform, 10f);
        nameText.rectTransform.offsetMax = new Vector2(-10f, -76f);
        nameText.rectTransform.offsetMin = new Vector2(10f, 60f);

        // 종류·사거리 (아래 띠)
        var infoBand = CreateRect("InfoBand", card);
        infoBand.anchorMin = new Vector2(0f, 0f);
        infoBand.anchorMax = new Vector2(1f, 0f);
        infoBand.pivot = new Vector2(0.5f, 0f);
        infoBand.sizeDelta = new Vector2(-12f, 50f);
        infoBand.anchoredPosition = new Vector2(0f, 6f);
        AddImage(infoBand, DarkColor, roundSprite);
        var infoText = CreateText("InfoText", infoBand, "공격 · 사거리 1", 28, TextAlignmentOptions.Center);
        infoText.enableAutoSizing = true;
        infoText.fontSizeMin = 16;
        infoText.fontSizeMax = 28;
        Stretch(infoText.rectTransform, 4f);

        var slot = card.gameObject.AddComponent<UICardSlot>();
        var so = new SerializedObject(slot);
        Set(so, "button", button);
        Set(so, "background", background);
        Set(so, "canvasGroup", canvasGroup);
        Set(so, "costText", costText);
        Set(so, "nameText", nameText);
        Set(so, "infoText", infoText);
        so.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }

    private static UIEntityInfo BuildEntityInfo(RectTransform parent)
    {
        var info = CreateRect("EntityInfo", parent);
        info.anchorMin = info.anchorMax = new Vector2(0.5f, 0.5f);
        info.pivot = new Vector2(0.5f, 1f);
        info.sizeDelta = new Vector2(180f, 84f);

        var hpBar = CreateRect("HPBar", info);
        hpBar.anchorMin = new Vector2(0f, 1f);
        hpBar.anchorMax = new Vector2(1f, 1f);
        hpBar.pivot = new Vector2(0.5f, 1f);
        hpBar.sizeDelta = new Vector2(0f, 34f);
        AddImage(hpBar, DarkColor, roundSprite);
        var hpFill = CreateFill("Fill", hpBar, HPColor);
        var hpText = CreateText("HPText", hpBar, "30 / 30", 28, TextAlignmentOptions.Center);
        Stretch(hpText.rectTransform);

        var intent = CreateRect("Intent", info);
        intent.anchorMin = new Vector2(0f, 1f);
        intent.anchorMax = new Vector2(1f, 1f);
        intent.pivot = new Vector2(0.5f, 1f);
        intent.sizeDelta = new Vector2(60f, 42f);
        intent.anchoredPosition = new Vector2(0f, -38f);
        AddImage(intent, DarkColor, roundSprite);
        var intentText = CreateText("IntentText", intent, "다음: 대기", 26, TextAlignmentOptions.Center);
        intentText.enableAutoSizing = true;
        intentText.fontSizeMin = 16;
        intentText.fontSizeMax = 26;
        Stretch(intentText.rectTransform, 4f);

        var component = info.gameObject.AddComponent<UIEntityInfo>();
        var so = new SerializedObject(component);
        Set(so, "rectTransform", info);
        Set(so, "hpFill", hpFill);
        Set(so, "hpText", hpText);
        Set(so, "intentRoot", intent.gameObject);
        Set(so, "intentText", intentText);
        so.ApplyModifiedPropertiesWithoutUndo();
        return component;
    }

    /// <summary>
    /// 프리팹을 가짜 데이터로 채워 PNG로 찍는다 (Temp/HUDPreview). 배치모드 확인용.
    /// </summary>
    [MenuItem("Tools/Project B/Battle HUD/Render Preview")]
    public static void RenderPreview()
    {
        Directory.CreateDirectory(PreviewDirectory);
        RenderPreview(1920, 1080);
        RenderPreview(1080, 1920);
    }

    private static void RenderPreview(int width, int height)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var cameraObject = new GameObject("PreviewCamera");
        SceneManager_Move(cameraObject, scene);
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.36f, 0.45f, 0.42f);
        camera.orthographic = true;

        var renderTexture = new RenderTexture(width, height, 24);
        camera.targetTexture = renderTexture;

        var canvasObject = new GameObject("Canvas", typeof(RectTransform));
        SceneManager_Move(canvasObject, scene);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 5f;

        var prefab = AssetDatabase.LoadAssetAtPath<UIHUDBattle>(PrefabPath);
        var hud = (UIHUDBattle)PrefabUtility.InstantiatePrefab(prefab, canvasObject.transform);
        hud.FillPreview();

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)hud.transform);
        Canvas.ForceUpdateCanvases();
        camera.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        var path = Path.Combine(PreviewDirectory, $"HUD_Battle_{width}x{height}.png");
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Debug.Log($"[BattleHUDBuilder] Preview {path}");

        camera.targetTexture = null;
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(renderTexture);
        EditorSceneManager.CloseScene(scene, true);
    }

    private static void SceneManager_Move(GameObject gameObject, UnityEngine.SceneManagement.Scene scene)
    {
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, scene);
    }
}
