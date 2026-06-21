using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class UISortControllerEditor : EditorWindow
{
    private Dictionary<UIBaseType, List<(GameObject prefab, string path)>> groupedPrefabs = new();

    [MenuItem("Project-B/UI/UI Sort Controller")]
    public static void Open()
    {
        GetWindow<UISortControllerEditor>("UI Sort Controller");
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Refresh()
    {
        groupedPrefabs.Clear();

        foreach (UIBaseType type in System.Enum.GetValues(typeof(UIBaseType)))
        {
            if (type == UIBaseType.Noen) continue;
            groupedPrefabs[type] = new List<(GameObject, string)>();
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            UIBase uiBase = prefab.GetComponent<UIBase>();
            if (uiBase == null || uiBase.BaseType == UIBaseType.Noen) continue;

            if (groupedPrefabs.ContainsKey(uiBase.BaseType))
                groupedPrefabs[uiBase.BaseType].Add((prefab, path));
        }

        // HUD는 HudIndex 기준 정렬
        if (groupedPrefabs.ContainsKey(UIBaseType.HUD))
        {
            groupedPrefabs[UIBaseType.HUD] = groupedPrefabs[UIBaseType.HUD]
                .OrderBy(e => e.prefab.GetComponent<UIHUD>()?.HudIndex ?? 0)
                .ToList();
        }
    }

    private void AddItemsToMenu(GenericMenu menu)
    {
        menu.AddItem(new GUIContent("Refresh"), false, () =>
        {
            Refresh();
            Repaint();
        });
    }

    private void OnGUI()
    {
        foreach (var (type, prefabs) in groupedPrefabs)
        {
            DrawTypeGroup(type, prefabs);
            EditorGUILayout.Space(6);
        }
    }

    private void DrawTypeGroup(UIBaseType type, List<(GameObject prefab, string path)> prefabs)
    {
        Color headerColor = GetTypeColor(type);
        Rect headerRect = EditorGUILayout.GetControlRect(false, 22);
        EditorGUI.DrawRect(headerRect, headerColor);
        EditorGUI.LabelField(headerRect, $"  {type}  ({prefabs.Count})",
            new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = Color.white } });

        if (prefabs.Count == 0)
        {
            EditorGUILayout.LabelField($" There is no prefab that matches Type {type.ToString()}.", EditorStyles.miniLabel);
            return;
        }

        for (int i = 0; i < prefabs.Count; i++)
        {
            var (prefab, path) = prefabs[i];
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField($"{i}", GUILayout.Width(24));

            if (GUILayout.Button(prefab.name, EditorStyles.objectField))
                EditorGUIUtility.PingObject(prefab);

            if (type == UIBaseType.HUD)
            {
                UIHUD hud = prefab.GetComponent<UIHUD>();
                if (hud != null)
                {
                    EditorGUI.BeginChangeCheck();
                    int newIndex = EditorGUILayout.IntField(hud.HudIndex, GUILayout.Width(40));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(hud, "Change HUD Index");
                        hud.HudIndex = newIndex;
                        EditorUtility.SetDirty(prefab);

                        // 변경 즉시 재정렬
                        groupedPrefabs[UIBaseType.HUD] = groupedPrefabs[UIBaseType.HUD]
                            .OrderBy(e => e.prefab.GetComponent<UIHUD>()?.HudIndex ?? 0)
                            .ToList();
                        Repaint();
                    }
                }
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    private Color GetTypeColor(UIBaseType type) => type switch
    {
        UIBaseType.HUD     => new Color(0.2f, 0.5f, 0.2f),
        UIBaseType.Panel   => new Color(0.2f, 0.3f, 0.6f),
        UIBaseType.Popup   => new Color(0.6f, 0.4f, 0.1f),
        UIBaseType.Overlay => new Color(0.5f, 0.1f, 0.5f),
        _                  => Color.gray,
    };
}
