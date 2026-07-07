using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ProjectSettingEditor : EditorWindow
{
    private List<ProjectSettingCategory> _categories = new();
    private int _selectedIndex;
    private Vector2 _leftScroll;
    private Vector2 _rightScroll;

    private const float LeftPanelWidth = 180f;

    [MenuItem("Project-B/ProjectSetting")]
    public static void Open()
    {
        var window = GetWindow<ProjectSettingEditor>("Project Setting");
        window.minSize = new Vector2(600f, 400f);
        window.Show();
    }

    private void OnEnable()
    {
        _categories = new List<ProjectSettingCategory>
        {
            new StageCategory(),
            new HUDUICategory(),
        };
        _selectedIndex = 0;
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawLeftPanel();
        DrawDivider();
        DrawRightPanel();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawLeftPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(LeftPanelWidth), GUILayout.ExpandHeight(true));
        _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll, false, false);

        for (int i = 0; i < _categories.Count; i++)
            DrawCategoryButton(i);

        GUILayout.FlexibleSpace();

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawCategoryButton(int index)
    {
        bool isSelected = _selectedIndex == index;
        var rect = EditorGUILayout.GetControlRect(false, 26f, GUILayout.Width(LeftPanelWidth));

        if (isSelected)
            EditorGUI.DrawRect(rect, new Color(0.17f, 0.37f, 0.60f));
        else if (rect.Contains(Event.current.mousePosition))
        {
            EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.2f));
            Repaint();
        }

        var labelStyle = new GUIStyle(EditorStyles.label)
        {
            padding = new RectOffset(14, 8, 0, 0),
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            normal = { textColor = isSelected ? Color.white : EditorStyles.label.normal.textColor }
        };

        GUI.Label(rect, _categories[index].CategoryName, labelStyle);

        if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            _selectedIndex = index;
    }

    private void DrawDivider()
    {
        var rect = EditorGUILayout.GetControlRect(false, GUILayout.Width(1f), GUILayout.ExpandHeight(true));
        EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.13f));
    }

    private void DrawRightPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll);

        if (_categories.Count == 0)
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("등록된 카테고리가 없습니다.", EditorStyles.centeredGreyMiniLabel);
            GUILayout.FlexibleSpace();
        }
        else if (_selectedIndex >= 0 && _selectedIndex < _categories.Count)
        {
            _categories[_selectedIndex].OnGUI();
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }
}
