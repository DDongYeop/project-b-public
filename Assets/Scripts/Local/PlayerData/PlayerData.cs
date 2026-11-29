using System.Collections.Generic;

/// <summary>
/// 저장되는 플레이어 데이터 (save.json). 나중에 서버를 붙이면 이 구조가 그대로 서버와 주고받는 형식이 된다.
/// 필드를 바꾸면 CurrentVersion을 올리고 LocalPlayerDataService.Migrate에 변환을 추가한다.
/// </summary>
public class PlayerData
{
    public const int CurrentVersion = 1;

    public int Version = CurrentVersion;

    /// <summary>스테이지 Id → 기록. 한 번도 클리어하지 않은 스테이지는 없다.</summary>
    public Dictionary<int, StageRecord> Stages = new();
}

public class StageRecord
{
    public int ClearCount;

    /// <summary>클리어까지 걸린 가장 적은 턴</summary>
    public int BestTurn;

    /// <summary>첫 클리어 시각 (Unix 초, UTC)</summary>
    public long FirstClearTime;
}
