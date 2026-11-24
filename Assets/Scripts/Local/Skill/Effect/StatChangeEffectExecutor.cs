using System.Collections.Generic;

/// <summary>
/// 스탯 변경 효과 실행 (버프·디버프). 실제 유지·해제는 대상의 StatusEffectController가 한다.
/// </summary>
public static class StatChangeEffectExecutor
{
    private static readonly List<EntityBaseFSM> targetBuffer = new();

    public static void Execute(EntityBaseFSM caster, SkillStatChangeEffectData data)
    {
        if (caster == null || data == null)
            return;

        TargetResolver.Resolve(caster, data.Target, data.Area, targetBuffer);

        foreach (var target in targetBuffer)
        {
            if (target == null || target.IsDead)
                continue;

            target.StatusEffect.ApplyStatChange(data);
        }

        targetBuffer.Clear();
    }
}
