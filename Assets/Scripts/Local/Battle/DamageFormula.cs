using UnityEngine;

public enum DamageType
{
    Normal,     // 평타
    Skill,      // 스킬
    Combo,      // 콤보
    Counter,    // 반격
}

public readonly struct DamageResult
{
    public readonly float Damage;
    public readonly bool IsMiss;
    public readonly bool IsCritical;

    public DamageResult(float damage, bool isMiss, bool isCritical)
    {
        Damage = damage;
        IsMiss = isMiss;
        IsCritical = isCritical;
    }

    public static DamageResult Miss => new(0f, true, false);
}

/// <summary>
/// 피해 계산. ① 맞았나(회피) → ② 기본 피해 × 종류별 배율 × 치명타 → ③ 최종 보정 순서.
/// </summary>
public static class DamageFormula
{
    /// <summary>방어력 계수. 기본 피해 = max(공격력 − 방어력 × 계수, 1)</summary>
    public const float DefenseFactor = 0.6f;
    public const float MinDamage = 1f;

    /// <param name="skillRate">스킬 데이터의 피해 배율 (평타는 1)</param>
    /// <param name="ratio">반격 등 특수 비율 (보통 1)</param>
    public static DamageResult Calculate(
        EntityStats attacker,
        EntityStats defender,
        DamageType damageType,
        float skillRate = 1f,
        float ratio = 1f,
        bool isAttackerBoss = false,
        bool isDefenderBoss = false)
    {
        // ① 회피: 평타만
        if (damageType == DamageType.Normal && RollMiss(attacker, defender))
            return DamageResult.Miss;

        // ② 기본 피해 → 종류별 배율 → 치명타
        float baseDamage = GetBaseDamage(attacker, defender);
        bool isCritical = RollCritical(attacker, damageType);
        float criticalMultiplier = isCritical ? GetCriticalMultiplier(attacker, defender, damageType) : 1f;

        float damage = baseDamage
            * attacker.Get(GetDamageStat(damageType))
            * (1f - defender.Get(GetResistStat(damageType)))
            * criticalMultiplier
            * skillRate;

        // ③ 최종 보정
        damage *= ratio;
        damage *= 1f - defender.Get(StatType.AllDMGResist);

        if (isDefenderBoss)
            damage *= 1f + attacker.Get(StatType.BossDMG);

        if (isAttackerBoss)
            damage *= 1f - defender.Get(StatType.BossDMGResist);

        damage = Mathf.Max(Mathf.Floor(damage), MinDamage);
        return new DamageResult(damage, false, isCritical);
    }

    public static float GetBaseDamage(EntityStats attacker, EntityStats defender)
    {
        float damage = attacker.Get(StatType.Attack) - defender.Get(StatType.Defense) * DefenseFactor;
        return Mathf.Max(damage, MinDamage);
    }

    /// <summary>회피 확률 = 방어자 Miss − 공격자 MissResist (0 미만이면 0)</summary>
    public static bool RollMiss(EntityStats attacker, EntityStats defender)
    {
        float chance = Mathf.Max(0f, defender.Get(StatType.Miss) - attacker.Get(StatType.MissResist));
        return Roll(chance);
    }

    /// <summary>스킬은 SkillCritRate, 평타·콤보·반격은 CritRate</summary>
    public static bool RollCritical(EntityStats attacker, DamageType damageType)
    {
        var rateStat = damageType == DamageType.Skill ? StatType.SkillCritRate : StatType.CritRate;
        return Roll(attacker.Get(rateStat));
    }

    /// <summary>콤보: 평타에서만 굴린다.</summary>
    public static bool RollCombo(EntityStats attacker) => Roll(attacker.Get(StatType.ComboRate));

    /// <summary>반격: 평타를 맞은 방어자가 굴린다.</summary>
    public static bool RollCounter(EntityStats defender) => Roll(defender.Get(StatType.CounterRate));

    /// <summary>스턴: 공격자 StunRate를 통과한 뒤 방어자 StunResist에 걸리지 않아야 한다.</summary>
    public static bool RollStun(EntityStats attacker, EntityStats defender)
    {
        return Roll(attacker.Get(StatType.StunRate)) && Roll(defender.Get(StatType.StunResist)) is false;
    }

    /// <summary>치명타 배율 = 치명 피해 ÷ (1 + 방어자 CritDMGResist)</summary>
    private static float GetCriticalMultiplier(EntityStats attacker, EntityStats defender, DamageType damageType)
    {
        var critDamageStat = damageType == DamageType.Skill ? StatType.SkillCritDMG : StatType.CritDMG;
        return attacker.Get(critDamageStat) / (1f + defender.Get(StatType.CritDMGResist));
    }

    private static StatType GetDamageStat(DamageType damageType) => damageType switch
    {
        DamageType.Skill => StatType.SkillDMG,
        DamageType.Combo => StatType.ComboDMG,
        DamageType.Counter => StatType.CounterDMG,
        _ => StatType.NormalDMG,
    };

    private static StatType GetResistStat(DamageType damageType) => damageType switch
    {
        DamageType.Skill => StatType.SkillDMGResist,
        DamageType.Combo => StatType.ComboDMGResist,
        DamageType.Counter => StatType.CounterDMGResist,
        _ => StatType.NormalDMGResist,
    };

    private static bool Roll(float chance)
    {
        if (chance <= 0f)
            return false;

        return Random.value < chance;
    }
}
