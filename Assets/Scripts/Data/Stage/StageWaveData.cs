/// <summary>StageWave 탭: 스테이지의 웨이브 하나</summary>
[Table("StageWave.csv")]
public class StageWaveData
{
    // <sheet-sync tab="StageWave"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>스테이지</summary>
    [TableRef(typeof(StageData))] public int StageId;

    /// <summary>웨이브 순서 (0부터)</summary>
    public byte WaveIndex;
    // </sheet-sync>
}

/// <summary>StageWaveMonster 탭: 웨이브에 나오는 몬스터 하나</summary>
[Table("StageWaveMonster.csv")]
public class StageWaveMonsterData
{
    // <sheet-sync tab="StageWaveMonster"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>스테이지</summary>
    [TableRef(typeof(StageData))] public int StageId;

    /// <summary>웨이브 순서</summary>
    public byte WaveIndex;

    /// <summary>몬스터</summary>
    [TableRef(typeof(EntityData))] public int EntityId;

    /// <summary>시작 블럭</summary>
    public int PositionX;

    /// <summary>줄 (0 = 맨 아래 · 비우면 가운데 줄)</summary>
    public int Lane = -1;
    // </sheet-sync>
}
