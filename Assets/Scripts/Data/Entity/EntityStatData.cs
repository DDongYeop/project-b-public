using System;

public enum StatType
{
    None = 0,
    MaxHP = 1,
    Attack = 2,
    Defense = 3,
}

[Serializable]
public struct EntityStatData
{
    public float MaxHP;
    public float Attack;
    public float Defense;
}
