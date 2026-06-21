using System;

public enum StageType
{
    None = 0, 
    Adventure = 1,
}

[Serializable]
public struct MonsterSpawnData
{
    public int PositionX;
    public EntityData EntityData;
}