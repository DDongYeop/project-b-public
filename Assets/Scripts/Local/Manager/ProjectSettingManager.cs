using UnityEngine;

public class ProjectSettingManager : IManager
{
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

    // ProjectSetting.csv 형식: Key,Value
    private void Load()
    {
        var table = GameManager.Instance.Resource.LoadCsv(TableKey.ProjectSetting);
        if (table == null)
        {
            Debug.LogError($"ProjectSetting table not found. key={TableKey.ProjectSetting}");
            return;
        }

        data = new ProjectSettingData();
        foreach (var row in table.Rows)
        {
            var key = row.GetString("Key");
            switch (key)
            {
                case nameof(ProjectSettingData.DefaultStageId):
                    data.DefaultStageId = row.GetInt("Value");
                    break;
                case nameof(ProjectSettingData.DefaultPlayerEntityId):
                    data.DefaultPlayerEntityId = row.GetInt("Value");
                    break;
                case nameof(ProjectSettingData.HUDWaveIconAddress):
                    data.HUDWaveIconAddress = row.GetString("Value");
                    break;
                default:
                    Debug.LogWarning($"[CSV] {table.Name} line {row.Line}: unknown key \"{key}\".");
                    break;
            }
        }
    }
}
