using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 스킬 순서도(SkillFlow.csv)를 위에서부터 실행한다. 시전자가 죽거나 파괴되면 멈춘다.
/// </summary>
public static class SkillFlowRunner
{
    public static async UniTask Run(Skill skill, EntityBaseFSM caster, CancellationToken cancellationToken)
    {
        if (await WaitSeconds(skill.Data.EnterDelay, cancellationToken) is false)
            return;

        foreach (var step in skill.Data.FlowSteps)
        {
            if (caster == null || caster.IsDead)
                return;

            switch (step.TaskType)
            {
                case SkillTaskType.Instant:
                    InstantEffectExecutor.Execute(caster, step.InstantEffect, skill.Data.Range);
                    break;
                case SkillTaskType.StatChange:
                    StatChangeEffectExecutor.Execute(caster, step.StatChangeEffect, skill.Data.Range);
                    break;
                case SkillTaskType.Delay:
                    if (await WaitSeconds(step.Delay, cancellationToken) is false)
                        return;
                    break;
            }
        }
    }

    /// <returns>취소되지 않고 기다렸으면 true</returns>
    private static async UniTask<bool> WaitSeconds(float seconds, CancellationToken cancellationToken)
    {
        // 0초는 기다리지 않는다. 지연 없는 스킬(패시브 등)이 호출한 프레임 안에서 끝나게 하기 위함.
        if (seconds <= 0f)
            return cancellationToken.IsCancellationRequested is false;

        var isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: cancellationToken).SuppressCancellationThrow();
        return isCanceled is false;
    }
}
