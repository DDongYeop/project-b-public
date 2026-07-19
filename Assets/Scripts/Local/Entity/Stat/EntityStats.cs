using System;
using System.Collections.Generic;
using UnityEngine;

public class EntityStats
{
    private readonly Dictionary<StatType, Stat> stats = new();

    public float CurrentHP { get; private set; }
    public float MaxHP => Get(StatType.MaxHP);
    public bool IsDead => CurrentHP <= 0f;

    public event Action<float, float> OnHPChanged;

    public EntityStats(EntityStatData data)
    {
        stats[StatType.MaxHP] = new Stat(data.MaxHP);
        stats[StatType.Attack] = new Stat(data.Attack);
        stats[StatType.Defense] = new Stat(data.Defense);

        CurrentHP = MaxHP;
    }

    public float Get(StatType type)
    {
        return stats.TryGetValue(type, out var stat) ? stat.Value : 0f;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead)
            return;

        float dealt = Mathf.Max(1f, amount - Get(StatType.Defense));
        CurrentHP = Mathf.Max(0f, CurrentHP - dealt);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public void Heal(float amount)
    {
        if (IsDead)
            return;

        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public void AddModifier(StatModifier modifier)
    {
        if (stats.TryGetValue(modifier.StatType, out var stat))
            stat.AddModifier(modifier);
    }

    public void RemoveFromSource(object source)
    {
        foreach (var stat in stats.Values)
            stat.RemoveFromSource(source);
    }
}
