using System.Collections.Generic;

public class StageData
{
    public int Id;
    public string Name = string.Empty;
    public StageType StageType = StageType.None;

    public string StagePrefabAddress = string.Empty;
    public string PlatformPrefabAddress = string.Empty;

    public int PlayerPositionX = 0;

    // StagePower: 이 스테이지 몬스터의 HP·공격·방어 배율 (1 = 그대로)
    public float MonsterHPRate = 1f;
    public float MonsterAttackRate = 1f;
    public float MonsterDefenseRate = 1f;

    public List<StageWaveData> StageWaveDataList = new();
    public List<PlatformSpawnData> PlatformSpawnDataList = new();
}
