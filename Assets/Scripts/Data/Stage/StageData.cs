using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageData", menuName = "Stage/StageData", order = 0)]
public class StageData : ScriptableObject 
{
    [Header("Stage Data")]
    public StageType StageType = StageType.None;
    public List<StageWaveData> StageWaveDataList = new List<StageWaveData>();

    [Header("Stage Player Data")]
    public int PlayerPositionX;
}
