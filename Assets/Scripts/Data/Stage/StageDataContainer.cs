using UnityEngine;

public enum StageType
{
    None = 0,
    Adventure = 1,
}

/// <summary>StagePlatform.csv: 스테이지의 발판(블럭) 하나</summary>
[Table("StagePlatform.csv")]
public class StagePlatformData
{
    [TableRef(typeof(StageData))] public int StageId;
    public int PlatformIndex;
    public float PositionX;
    public float PositionY;

    public Vector2 Position => new(PositionX, PositionY);
}
