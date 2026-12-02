using UnityEngine;

public enum StageType
{
    None = 0,
    Adventure = 1,
}

/// <summary>StagePlatform 탭: 스테이지의 발판(블럭) 하나</summary>
[Table("StagePlatform.csv")]
public class StagePlatformData
{
    // <sheet-sync tab="StagePlatform"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>스테이지</summary>
    [TableRef(typeof(StageData))] public int StageId;

    /// <summary>블럭 번호</summary>
    public int PlatformIndex;

    /// <summary>가운데 줄 기준 X 위치</summary>
    public float PositionX;

    /// <summary>Y 위치</summary>
    public float PositionY;
    // </sheet-sync>

    public Vector2 Position => new(PositionX, PositionY);
}
