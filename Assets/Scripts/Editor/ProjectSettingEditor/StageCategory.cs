using UnityEditor;
using UnityEngine;

public class StageCategory : ProjectSettingCategory
{
    public override string CategoryName => "Stage";

    private ProjectSettingData _data;
    private StageData _stageData;
    private EntityData _playerData;

    public StageCategory()
    {
        _data = ProjectSettingIO.Load();
        _stageData = GuidToAsset<StageData>(_data.DefaultStageDataGuid);
        _playerData = GuidToAsset<EntityData>(_data.DefaultPlayerDataGuid);
    }

    public override void OnGUI()
    {
        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField("Stage", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        var newStage = EditorGUILayout.ObjectField("Default Stage Data", _stageData, typeof(StageData), false) as StageData;
        EditorGUI.indentLevel--;

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField("Player", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        var newPlayer = EditorGUILayout.ObjectField("Default Player Entity", _playerData, typeof(EntityData), false) as EntityData;
        EditorGUI.indentLevel--;

        if (newStage != _stageData || newPlayer != _playerData)
        {
            _stageData = newStage;
            _playerData = newPlayer;
            _data.DefaultStageDataGuid = AssetToGuid(_stageData);
            _data.DefaultPlayerDataGuid = AssetToGuid(_playerData);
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
