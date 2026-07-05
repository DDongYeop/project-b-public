using System.IO;
using UnityEngine;

public class ProjectSettingManager : IManager
{
    private const string JsonPath = "Assets/Data/ProjectSetting/ProjectSettingData.json";

    private ProjectSettingData data = null;

    public void Awake()
    {
        Load();
    }

    public void OnDestory()
    {
        data = null;
    }

    public void Start()
    {
    }

    public bool TryGetData(out ProjectSettingData data)
    {
        data = this.data;
        return data != null;
    }

    private void Load()
    {
        if (File.Exists(JsonPath) is false)
        {
            Debug.LogError($"ProjectSettingData not found at {JsonPath}");
            data = new ProjectSettingData();
            return;
        }

        var json = File.ReadAllText(JsonPath);
        data = JsonUtility.FromJson<ProjectSettingData>(json) ?? new ProjectSettingData();
    }
}
