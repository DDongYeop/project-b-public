using System.Collections.Generic;

public class StageData
{
    public int Id;
    public string Name = string.Empty;
    public StageType StageType = StageType.None;

    public string StagePrefabAddress = string.Empty;
    public string PlatformPrefabAddress = string.Empty;

    public int PlayerPositionX = 0;

    public List<StageWaveData> StageWaveDataList = new();
    public List<PlatformSpawnData> PlatformSpawnDataList = new();
}
