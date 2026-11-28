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
    // Key가 ProjectSettingData의 필드 이름이다. 설정을 추가하려면 필드만 추가하면 된다 (CsvMapper.MapKeyValue).
    private void Load()
    {
        var table = GameManager.Instance.Resource.LoadCsv(TableKey.ProjectSetting);
        if (table == null)
        {
            Log.Error(LogCategory.System, $"ProjectSetting table not found. key={TableKey.ProjectSetting}");
            return;
        }

        data = CsvMapper.MapKeyValue<ProjectSettingData>(table);
    }
}
