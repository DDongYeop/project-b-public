using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 에디터에서 UI 프리팹을 코드로 만들 때 쓰는 공용 도구 (BattleHUDBuilder, ScreenUIBuilder).
/// 사용하는 쪽에서 using static UIBuildKit; 으로 바로 호출한다.
/// </summary>
public static class UIBuildKit
{
    public const string FontPath = "Assets/Assets/Font/PFStartdust/PFStardust 3.0 SDF.asset";

    // 공통 색
    public static readonly Color PanelColor = new(0.06f, 0.07f, 0.1f, 0.85f);
    public static readonly Color SlotColor = new(0.14f, 0.16f, 0.22f, 1f);
    public static readonly Color EnergyColor = new(0.3f, 0.65f, 1f, 1f);
    public static readonly Color HPColor = new(0.85f, 0.25f, 0.25f, 1f);
    public static readonly Color DarkColor = new(0f, 0f, 0f, 0.55f);
    public static readonly Color BackgroundColor = new(0.09f, 0.11f, 0.16f, 1f);
    public static readonly Color AccentColor = new(0.96f, 0.72f, 0.28f, 1f);
    public static readonly Color ButtonColor = new(0.32f, 0.34f, 0.4f, 1f);
    public static readonly Color PrimaryButtonColor = new(0.25f, 0.55f, 0.95f, 1f);
    public static readonly Color SubTextColor = new(0.7f, 0.72f, 0.8f, 1f);

    public static TMP_FontAsset font;
    public static Sprite roundSprite;
    public static Sprite circleSprite;


    public static void LoadAssets()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
            Debug.LogWarning($"[UIBuildKit] Font not found: {FontPath}. TMP default font will be used.");

        roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)gameObject.transform;
        if (parent != null)
            rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    public static Image AddImage(RectTransform rect, Color color, Sprite sprite, bool raycastTarget = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = raycastTarget;
        return image;
    }

    /// <summary>anchorMax.x로 채우는 막대 (0~1)</summary>
    public static RectTransform CreateFill(string name, RectTransform parent, Color color)
    {
        var fill = CreateRect(name, parent);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        AddImage(fill, color, roundSprite);
        return fill;
    }

    public static TextMeshProUGUI CreateText(string name, RectTransform parent, string text, float fontSize, TextAlignmentOptions alignment)
    {
        var rect = CreateRect(name, parent);
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        return tmp;
    }

    public static Button CreateButton(string name, RectTransform parent, string label, Color color)
    {
        var rect = CreateRect(name, parent);
        var image = AddImage(rect, color, roundSprite, raycastTarget: true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var text = CreateText("Label", rect, label, 32, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }

    public static void SetLayout(RectTransform rect, float minWidth, float preferredWidth, float preferredHeight, float flexibleWidth = 0f)
    {
        if (rect.TryGetComponent(out LayoutElement layout) is false)
            layout = rect.gameObject.AddComponent<LayoutElement>();
        layout.minWidth = minWidth;
        layout.preferredWidth = preferredWidth;
        layout.minHeight = preferredHeight;
        layout.preferredHeight = preferredHeight;
        layout.flexibleWidth = flexibleWidth;
    }

    public static void Set(SerializedObject so, string field, Object value)
    {
        var property = so.FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"[UIBuildKit] Field not found: {so.targetObject.GetType().Name}.{field}");
            return;
        }

        property.objectReferenceValue = value;
    }

    public static void SetArray(SerializedObject so, string field, System.Collections.Generic.IReadOnlyList<Object> values)
    {
        var property = so.FindProperty(field);
        if (property == null || property.isArray is false)
        {
            Debug.LogError($"[UIBuildKit] Array field not found: {so.targetObject.GetType().Name}.{field}");
            return;
        }

        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    /// <summary>화면 전체를 덮는 이미지 (배경·딤)</summary>
    public static Image CreateFullscreenImage(string name, RectTransform parent, Color color, bool raycastTarget = true)
    {
        var rect = CreateRect(name, parent);
        Stretch(rect);
        return AddImage(rect, color, null, raycastTarget);
    }

    /// <summary>위·아래 앵커 기준으로 가로 꽉 차는 영역</summary>
    public static RectTransform CreateBand(string name, RectTransform parent, bool top, float height, float offset = 0f)
    {
        var rect = CreateRect(name, parent);
        rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rect.sizeDelta = new Vector2(0f, height);
        rect.anchoredPosition = new Vector2(0f, top ? -offset : offset);
        return rect;
    }

    /// <summary>가운데 고정 크기 영역</summary>
    public static RectTransform CreateCentered(string name, RectTransform parent, Vector2 size, Vector2 offset = default)
    {
        var rect = CreateRect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    public static VerticalLayoutGroup AddVerticalLayout(RectTransform rect, float spacing, RectOffset padding = null, TextAnchor alignment = TextAnchor.UpperCenter)
    {
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset();
        layout.childAlignment = alignment;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return layout;
    }

    /// <summary>프리팹 저장 후 씬에서 임시 오브젝트 제거</summary>
    public static bool SavePrefab(GameObject root, string path)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        PrefabUtility.SaveAsPrefabAsset(root, path, out var success);
        Object.DestroyImmediate(root);
        Debug.Log(success ? $"[UIBuildKit] Saved {path}" : $"[UIBuildKit] Failed to save {path}");
        return success;
    }
}
