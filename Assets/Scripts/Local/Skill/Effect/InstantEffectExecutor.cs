using System.Collections.Generic;

/// <summary>
/// 즉발 효과 실행 (피해, 회복).
/// </summary>
public static class InstantEffectExecutor
{
    private static readonly List<EntityBaseFSM> targetBuffer = new();

    public static void Execute(EntityBaseFSM caster, SkillInstantEffectData data)
    {
        if (caster == null || data == null)
            return;

        TargetResolver.Resolve(caster, data.Target, data.Area, targetBuffer);

        foreach (var target in targetBuffer)
        {
            if (target == null || target.IsDead)
                continue;

            switch (data.EffectType)
            {
                case InstantEffectType.Damage:
                    var result = DamageFormula.Calculate(caster.Stats, target.Stats, data.DamageType, data.Value);
                    target.ApplyDamage(result, caster);
                    break;
                case InstantEffectType.Heal:
                    target.Stats.Heal(caster.Stats.Get(StatType.Attack) * data.Value);
                    break;
            }
        }

        targetBuffer.Clear();
    }
}
