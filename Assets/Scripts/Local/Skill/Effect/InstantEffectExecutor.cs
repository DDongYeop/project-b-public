using System.Collections.Generic;

/// <summary>
/// 즉발 효과 실행 (피해, 회복, 이동, 줄 이동, 회피 자세).
/// </summary>
public static class InstantEffectExecutor
{
    private static readonly List<EntityBaseFSM> targetBuffer = new();

    /// <param name="range">스킬 사거리 (SkillData.Range)</param>
    /// <param name="powerRate">피해·회복 배율 (카드 레벨 보정). 이동에는 쓰지 않는다.</param>
    public static void Execute(EntityBaseFSM caster, SkillInstantEffectData data, int range, float powerRate = 1f)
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
                    if (target != caster && target.IsEvading(TargetResolver.GetDistance(caster, target)))
                    {
                        Log.Info(LogCategory.Battle, $"{caster.DisplayName} → {target.DisplayName}: 회피 ({target.Evade})");
                        BattleEvents.RaiseEvaded(target, target.Evade);
                        continue;
                    }

                    var result = DamageFormula.Calculate(caster.Stats, target.Stats, data.DamageType, data.Value * powerRate);
                    target.ApplyDamage(result, caster);
                    break;
                case InstantEffectType.Heal:
                    float before = target.Stats.CurrentHP;
                    target.Stats.Heal(caster.Stats.Get(StatType.Attack) * data.Value * powerRate);
                    BattleEvents.RaiseHealed(target, target.Stats.CurrentHP - before);
                    break;
                case InstantEffectType.Move:
                    Move(caster, target, (int)data.Value);
                    break;
                case InstantEffectType.LaneShift:
                    if (TryGetLaneShiftDestination(target, (int)data.Value, out int lane))
                        target.MoveTo(target.BlockIndex, lane);
                    break;
                case InstantEffectType.Evade:
                    target.SetEvade((EvadeType)(int)data.Value);
                    break;
            }
        }

        targetBuffer.Clear();
    }

    /// <summary>
    /// 줄 이동 목적지. value: +1 위 / -1 아래 / 0 가장 가까운 적(줄 무시)의 줄 쪽으로 한 칸.
    /// 같은 블럭의 그 줄이 비어 있어야 한다. 이미 적과 같은 줄이면(value 0) false.
    /// </summary>
    public static bool TryGetLaneShiftDestination(EntityBaseFSM entity, int value, out int lane)
    {
        lane = entity.Lane;
        var context = entity.Context;
        if (context == null)
            return false;

        int direction = value;
        if (value == 0)
        {
            if (TargetResolver.TryGetNearestEnemy(entity, out var nearest, out _, sameLaneOnly: false) is false || nearest.Lane == entity.Lane)
                return false;

            direction = nearest.Lane > entity.Lane ? 1 : -1;
        }

        lane = entity.Lane + (direction > 0 ? 1 : -1);
        return context.IsWalkable(entity.BlockIndex, lane);
    }

    /// <summary>
    /// 시전자가 바라보는 방향 기준으로 blocks칸 민다(+앞 / -뒤). 한 칸씩 가다가 막히면(빈 칸이 아니거나 끝) 멈춘다. 줄은 그대로.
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
            if (context.IsWalkable(next, target.Lane) is false)
                break;

            destination = next;
        }

        target.MoveTo(destination);
    }
}
