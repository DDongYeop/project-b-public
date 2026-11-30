using System.Collections.Generic;

/// <summary>
/// 저장되는 플레이어 데이터 (save.json). 나중에 서버를 붙이면 이 구조가 그대로 서버와 주고받는 형식이 된다.
/// 필드를 바꾸면 CurrentVersion을 올리고 LocalPlayerDataService.Migrate에 변환을 추가한다.
/// </summary>
public class PlayerData
{
    /// <summary>1: 스테이지 기록 / 2: 골드·카드·덱</summary>
    public const int CurrentVersion = 2;

    public int Version = CurrentVersion;

    /// <summary>스테이지 Id → 기록. 한 번도 클리어하지 않은 스테이지는 없다.</summary>
    public Dictionary<int, StageRecord> Stages = new();

    public int Gold;

    /// <summary>카드 Id → 보유 정보. 없으면 미획득.</summary>
    public Dictionary<int, OwnedCard> Cards = new();

    /// <summary>배틀 덱 (카드 Id, 순서 = 전투에서 나오는 순서)</summary>
    public List<int> Deck = new();
}

public class StageRecord
{
    public int ClearCount;

    /// <summary>클리어까지 걸린 가장 적은 턴</summary>
    public int BestTurn;

    /// <summary>첫 클리어 시각 (Unix 초, UTC)</summary>
    public long FirstClearTime;
}

public class OwnedCard
{
    public int Level = 1;

    /// <summary>레벨업에 쓸 수 있는 여분 카드 장수</summary>
    public int Count;
}
