using System;
using UnityEngine;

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

[Serializable]
public struct PlatformSpawnData
{
    public int PlatformIndex;
    public Vector2 Position;
}