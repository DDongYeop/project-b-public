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
                case nameof(ProjectSettingData.WaveEnergy):
                    data.WaveEnergy = row.GetInt("Value", data.WaveEnergy);
                    break;
                case nameof(ProjectSettingData.KillEnergy):
                    data.KillEnergy = row.GetInt("Value", data.KillEnergy);
                    break;
                case nameof(ProjectSettingData.TurnEnergy):
                    data.TurnEnergy = row.GetInt("Value", data.TurnEnergy);
                    break;
                case nameof(ProjectSettingData.MaxEnergy):
                    data.MaxEnergy = row.GetInt("Value", data.MaxEnergy);
                    break;
                case nameof(ProjectSettingData.HandSize):
                    data.HandSize = row.GetInt("Value", data.HandSize);
                    break;
                default:
                    Debug.LogWarning($"[CSV] {table.Name} line {row.Line}: unknown key \"{key}\".");
                    break;
            }
        }
    }
}
