using System.Collections.Generic;

public class Stat
{
    private readonly float baseValue;
    private readonly List<StatModifier> modifiers = new();

    private float cachedValue;
    private bool isDirty = true;

    public Stat(float baseValue)
    {
        this.baseValue = baseValue;
    }

    public float Value
    {
        get
        {
            if (isDirty)
            {
                cachedValue = Calculate();
                isDirty = false;
            }

            return cachedValue;
        }
    }

    public void AddModifier(StatModifier modifier)
    {
        modifiers.Add(modifier);
        isDirty = true;
    }

    public void RemoveFromSource(object source)
    {
        if (modifiers.RemoveAll(m => ReferenceEquals(m.Source, source)) > 0)
            isDirty = true;
    }

    private float Calculate()
    {
        float flat = baseValue;
        float percent = 0f;

        foreach (var modifier in modifiers)
        {
            if (modifier.ModType == StatModType.Flat)
                flat += modifier.Amount;
            else
                percent += modifier.Amount;
        }

        return flat * (1f + percent);
    }
}
