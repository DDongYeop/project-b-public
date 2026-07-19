public enum StatModType
{
    Flat,
    Percent,
}

public readonly struct StatModifier
{
    public readonly StatType StatType;
    public readonly StatModType ModType;
    public readonly float Amount;
    public readonly object Source;

    public StatModifier(StatType statType, StatModType modType, float amount, object source)
    {
        StatType = statType;
        ModType = modType;
        Amount = amount;
        Source = source;
    }
}
