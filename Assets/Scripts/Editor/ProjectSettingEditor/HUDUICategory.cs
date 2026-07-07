using UnityEditor;
using UnityEngine;

public class HUDUICategory : ProjectSettingCategory
{
    public override string CategoryName => "HUD UI";

    private ProjectSettingData _data;
    private GameObject _waveIcon;

    public HUDUICategory()
    {
        _data = ProjectSettingIO.Load();
        _waveIcon = GuidToAsset<GameObject>(_data.HUDWaveIconGuid);
    }

    public override void OnGUI()
    {
        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField("Wave", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        var newWaveIcon = EditorGUILayout.ObjectField("Wave Icon", _waveIcon, typeof(GameObject), false) as GameObject;
        EditorGUI.indentLevel--;

        if (newWaveIcon != _waveIcon)
        {
            _waveIcon = newWaveIcon;
            _data.HUDWaveIconGuid = AssetToGuid(_waveIcon);
            ProjectSettingIO.Save(_data);
        }
    }

    private static T GuidToAsset<T>(string guid) where T : Object
    {
        if (string.IsNullOrEmpty(guid)) return null;
        var path = AssetDatabase.GUIDToAssetPath(guid);
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private static string AssetToGuid(Object asset)
    {
        if (asset == null) return string.Empty;
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long _);
        return guid;
    }
}
