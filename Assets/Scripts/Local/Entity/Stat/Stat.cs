using System;
using System.Collections.Generic;
using UnityEngine;

public class Stat
{
    public readonly StatType StatType;

    private readonly float baseValue;
    private readonly float min;
    private readonly float max;
    private readonly List<StatModifier> modifiers = new();

    private float cachedValue;
    private bool isDirty = true;

    public Stat(StatType statType, float baseValue, float min, float max)
    {
        StatType = statType;
        this.baseValue = baseValue;
        this.min = min;
        this.max = max;
    }

    public float BaseValue => baseValue;

    public float Value
    {
        get
        {
            if (isDirty)
            {
                cachedValue = Calculate(null);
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

    public bool RemoveFromSource(object source)
    {
        return RemoveAll(m => ReferenceEquals(m.Source, source));
    }

    public bool RemoveCategory(StatSource category)
    {
        return RemoveAll(m => m.Category == category);
    }

    /// <summary>
    /// 특정 출처 카테고리를 제외한 값. (예: 버프를 뺀 순수 스탯)
    /// </summary>
    public float GetValueWithout(StatSource excludeCategory)
    {
        return Calculate(m => m.Category != excludeCategory);
    }

    private bool RemoveAll(Predicate<StatModifier> match)
    {
        if (modifiers.RemoveAll(match) == 0)
            return false;

        isDirty = true;
        return true;
    }

    private float Calculate(Predicate<StatModifier> include)
    {
        float baseSum = baseValue;
        float bonus = 0f;
        float bonusAdd = 0f;
        float final = 0f;

        foreach (var modifier in modifiers)
        {
            if (include != null && include(modifier) is false)
                continue;

            switch (modifier.Stage)
            {
                case StatStage.Base:
                    baseSum += modifier.Amount;
                    break;
                case StatStage.Bonus:
                    bonus += modifier.Amount;
                    break;
                case StatStage.BonusAdd:
                    bonusAdd += modifier.Amount;
                    break;
                case StatStage.Final:
                    final += modifier.Amount;
                    break;
            }
        }

        float value = baseSum * (1f + bonus) * (1f + bonusAdd) * (1f + final);
        return Mathf.Clamp(value, min, max);
    }
}
