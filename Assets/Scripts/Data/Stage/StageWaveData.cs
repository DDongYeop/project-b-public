/// <summary>StageWave.csv: 스테이지의 웨이브 하나</summary>
[Table("StageWave.csv")]
public class StageWaveData
{
    [TableRef(typeof(StageData))] public int StageId;
    public byte WaveIndex = 0;
}

/// <summary>StageWaveMonster.csv: 웨이브에 나오는 몬스터 하나</summary>
[Table("StageWaveMonster.csv")]
public class StageWaveMonsterData
{
    [TableRef(typeof(StageData))] public int StageId;
    public byte WaveIndex;
    [TableRef(typeof(EntityData))] public int EntityId;
    public int PositionX;

    /// <summary>줄 (0 = 맨 아래, LaneCount-1 = 맨 위). -1이면 가운데 줄</summary>
    public int Lane = -1;
}
