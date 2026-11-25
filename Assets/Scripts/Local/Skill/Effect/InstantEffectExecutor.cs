using System.Collections.Generic;

/// <summary>
/// 즉발 효과 실행 (피해, 회복, 이동).
/// </summary>
public static class InstantEffectExecutor
{
    private static readonly List<EntityBaseFSM> targetBuffer = new();

    /// <param name="range">스킬 사거리 (SkillData.Range)</param>
    public static void Execute(EntityBaseFSM caster, SkillInstantEffectData data, int range)
    {
        if (caster == null || data == null)
            return;

        TargetResolver.Resolve(caster, data.Target, data.Area, range, targetBuffer);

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
                case InstantEffectType.Move:
                    Move(caster, target, (int)data.Value);
                    break;
            }
        }

        targetBuffer.Clear();
    }

    /// <summary>
    /// 시전자가 바라보는 방향 기준으로 blocks칸 민다(+앞 / -뒤). 한 칸씩 가다가 막히면(빈 블럭이 아니거나 끝) 멈춘다.
    /// </summary>
    private static void Move(EntityBaseFSM caster, EntityBaseFSM target, int blocks)
    {
        var context = caster.Context;
        if (context == null || blocks == 0)
            return;

        int step = BattleContext.GetForward(caster.Team) * (blocks > 0 ? 1 : -1);
        int destination = target.BlockIndex;

        for (int i = 0; i < System.Math.Abs(blocks); i++)
        {
            int next = destination + step;
            if (context.IsWalkable(next) is false)
                break;

            destination = next;
        }

        target.MoveTo(destination);
    }
}
