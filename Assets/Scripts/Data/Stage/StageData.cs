using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageData", menuName = "ScriptableObject/Stage/StageData", order = 0)]
public class StageData : ScriptableObject 
{
    [Header("Stage")]
    public Stage StagePrefab = null;

    [Header("Stage Data")]
    public StageType StageType = StageType.None;
    public List<StageWaveData> StageWaveDataList = new List<StageWaveData>();

    [Header("Stage Platform Data")]
    public Platform PlatformPrefab = null;
    public List<PlatformSpawnData> PlatformSpawnDataList = new List<PlatformSpawnData>();

    [Header("Stage Player Data")]
    public int PlayerPositionX = 0;
}
