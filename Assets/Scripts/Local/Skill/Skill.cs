using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 엔티티가 가진 스킬 하나의 런타임 상태. 플레이어에게는 카드, 몬스터에게는 AI가 고르는 행동이다.
/// </summary>
public class Skill
{
    public readonly SkillData Data;
    private readonly EntityBaseFSM owner;

    private int coolTurnRemain = 0;

    public bool IsReady => coolTurnRemain <= 0;
    public int CoolTurnRemain => coolTurnRemain;
    public int Cost => Data.Cost;
    public string Name => Data.Name;

    /// <summary>카드 레벨 1 = 1. 1레벨당 CardLevelPowerRate (10%)</summary>
    public int Level { get; }

    /// <summary>피해·회복 배율 (카드 레벨 보정). 몬스터 스킬은 1</summary>
    public float PowerRate { get; }

    public Skill(SkillData data, EntityBaseFSM owner, int level = 1, float powerRate = 1f)
    {
        Data = data;
        this.owner = owner;
        Level = level;
        PowerRate = powerRate;
    }

    /// <summary>주인의 턴이 끝날 때 호출</summary>
    public void OnTurnEnd()
    {
        if (coolTurnRemain > 0)
            coolTurnRemain--;
    }

    /// <summary>
    /// 지금 쓰면 의미가 있는가. (몬스터 AI가 고를 때, 플레이어 이동 카드가 헛돌지 않게 막을 때)
    /// 이동: 첫 이동 효과의 목적지 칸이 비어 있을 때 (앞뒤 이동 / 줄 이동 / 적 줄 따라가기).
    /// 그 외: 같은 줄의 가장 가까운 적이 사거리 안에 있을 때.
    /// </summary>
    public bool CanUse()
    {
        var context = owner.Context;
        if (context == null)
            return false;

        if (Data.SkillType == SkillType.Move)
            return CanMove(context);

        if (TargetResolver.TryGetNearestEnemy(owner, out _, out var distance) is false)
            return false;

        return Data.Range <= 0 || distance <= Data.Range;
    }

    private bool CanMove(BattleContext context)
    {
        var effect = FindFirstMoveEffect();
        if (effect == null)
            return false;

        if (effect.EffectType == InstantEffectType.LaneShift)
            return InstantEffectExecutor.TryGetLaneShiftDestination(owner, (int)effect.Value, out _);

        int step = BattleContext.GetForward(owner.Team) * (effect.Value >= 0 ? 1 : -1);
        return context.IsWalkable(owner.BlockIndex + step, owner.Lane);
    }

    /// <summary>순서도에서 처음 나오는 자기 이동 효과 (Move / LaneShift)</summary>
    private SkillInstantEffectData FindFirstMoveEffect()
    {
        foreach (var step in GlobalInfoStorage.GetInfoStorage<SkillFlowStepInfoStorage>().GetListBySkillId(Data.Id))
        {
            if (step.TaskType != SkillTaskType.Instant)
                continue;

            var effect = GlobalInfoStorage.GetSkillInstantEffectData(step.EffectId);
            if (effect != null && effect.Target == SkillTargetType.Self && effect.EffectType is InstantEffectType.Move or InstantEffectType.LaneShift)
                return effect;
        }

        return null;
    }

    /// <summary>쿨타임을 다시 걸고 순서도를 끝까지 실행한다.</summary>
    public async UniTask Execute(CancellationToken cancellationToken)
    {
        // 사용한 턴이 끝날 때도 1 줄어들므로 +1. CoolTurn 1 = 다음 1턴 쉬고 그다음 턴부터 사용 가능
        coolTurnRemain = Data.CoolTurn > 0 ? Data.CoolTurn + 1 : 0;
        await SkillFlowRunner.Run(this, owner, cancellationToken);
    }
}
