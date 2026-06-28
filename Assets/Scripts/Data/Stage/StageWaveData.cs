using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageData", menuName = "ScriptableObject/Stage/StageData", order = 1)]
public class StageWaveData : ScriptableObject
{
    [Header("Stage Wave Default Data")]
    public byte WaveIndex = 0;
    public List<MonsterSpawnData> MonsterSpawnDataList = new List<MonsterSpawnData>();
}
