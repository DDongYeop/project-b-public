using System;
using System.Collections.Generic;
using UnityEngine;

public class EntityStats
{
    private static readonly StatType[] AllStatTypes = (StatType[])Enum.GetValues(typeof(StatType));

    private readonly Dictionary<StatType, Stat> stats = new();

    public float CurrentHP { get; private set; }
    public float MaxHP => Get(StatType.MaxHP);
    public bool IsDead => CurrentHP <= 0f;

    /// <summary>(현재 HP, 최대 HP)</summary>
    public event Action<float, float> OnHPChanged;

    /// <summary>
    /// 기본값을 넣고 HP를 가득 채운다.
    /// 몬스터처럼 스탯을 더 얹어야 하면 AddModifier 후 FillHP를 다시 호출한다. (HP는 모든 스탯이 얹힌 뒤에 채운다)
    /// </summary>
    public EntityStats(EntityStatData data)
    {
        var table = GameManager.Instance.Table;

        foreach (var type in AllStatTypes)
        {
            if (type == StatType.None)
                continue;

            float min = float.NegativeInfinity;
            float max = float.PositiveInfinity;
            float baseValue = 0f;

            if (table.TryGetStatDefinition(type, out var definition))
            {
                min = definition.Min;
                max = definition.Max;
                baseValue = definition.DefaultValue;
            }

            if (data != null && data.TryGetValue(type, out var value))
                baseValue = value;

            stats[type] = new Stat(type, baseValue, min, max);
        }

        FillHP();
    }

    public float Get(StatType type)
    {
        return stats.TryGetValue(type, out var stat) ? stat.Value : 0f;
    }

    public float GetWithout(StatType type, StatSource excludeCategory)
    {
        return stats.TryGetValue(type, out var stat) ? stat.GetValueWithout(excludeCategory) : 0f;
    }

    public void AddModifier(StatModifier modifier)
    {
        if (stats.TryGetValue(modifier.StatType, out var stat) is false)
            return;

        stat.AddModifier(modifier);
        if (modifier.StatType == StatType.MaxHP)
            ClampHP();
    }

    public void AddModifiers(IEnumerable<StatModifier> modifiers)
    {
        if (modifiers == null)
            return;

        foreach (var modifier in modifiers)
            AddModifier(modifier);
    }

    public void RemoveFromSource(object source)
    {
        foreach (var stat in stats.Values)
            stat.RemoveFromSource(source);

        ClampHP();
    }

    public void RemoveCategory(StatSource category)
    {
        foreach (var stat in stats.Values)
            stat.RemoveCategory(category);

        ClampHP();
    }

    public void FillHP()
    {
        SetHP(MaxHP);
    }

    /// <summary>
    /// 이미 계산된 최종 피해를 그대로 적용한다. 피해 계산은 DamageFormula에서 한다.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        SetHP(CurrentHP - damage);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        SetHP(CurrentHP + amount * Get(StatType.HealRate));
    }

    private void ClampHP()
    {
        if (CurrentHP > MaxHP)
            SetHP(MaxHP);
    }

    private void SetHP(float hp)
    {
        var newHP = Mathf.Clamp(hp, 0f, MaxHP);
        if (Mathf.Approximately(newHP, CurrentHP))
            return;

        CurrentHP = newHP;
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }
}
