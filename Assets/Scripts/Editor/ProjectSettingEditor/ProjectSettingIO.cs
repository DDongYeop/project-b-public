using System.IO;
using UnityEditor;
using UnityEngine;

public static class ProjectSettingIO
{
    public const string SavePath = "Assets/Data/ProjectSetting/ProjectSettingData.json";

    public static ProjectSettingData Load()
    {
        if (!File.Exists(SavePath))
            return new ProjectSettingData();

        var json = File.ReadAllText(SavePath);
        return JsonUtility.FromJson<ProjectSettingData>(json) ?? new ProjectSettingData();
    }

    public static void Save(ProjectSettingData data)
    {
        var dir = Path.GetDirectoryName(SavePath);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(SavePath, JsonUtility.ToJson(data, prettyPrint: true));
        AssetDatabase.ImportAsset(SavePath);
    }
}
