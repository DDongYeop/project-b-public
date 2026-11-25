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

    public Skill(SkillData data, EntityBaseFSM owner)
    {
        Data = data;
        this.owner = owner;
    }

    /// <summary>주인의 턴이 끝날 때 호출</summary>
    public void OnTurnEnd()
    {
        if (coolTurnRemain > 0)
            coolTurnRemain--;
    }

    /// <summary>
    /// AI용: 지금 쓰면 의미가 있는가.
    /// 이동은 비어 있는 앞 블럭이 있을 때, 그 외는 가장 가까운 적이 사거리 안에 있을 때.
    /// </summary>
    public bool CanUse()
    {
        var context = owner.Context;
        if (context == null)
            return false;

        if (Data.SkillType == SkillType.Move)
            return context.IsWalkable(owner.BlockIndex + BattleContext.GetForward(owner.Team));

        if (TargetResolver.TryGetNearestEnemy(owner, out _, out var distance) is false)
            return false;

        return Data.Range <= 0 || distance <= Data.Range;
    }

    /// <summary>쿨타임을 다시 걸고 순서도를 끝까지 실행한다.</summary>
    public async UniTask Execute(CancellationToken cancellationToken)
    {
        // 사용한 턴이 끝날 때도 1 줄어들므로 +1. CoolTurn 1 = 다음 1턴 쉬고 그다음 턴부터 사용 가능
        coolTurnRemain = Data.CoolTurn > 0 ? Data.CoolTurn + 1 : 0;
        await SkillFlowRunner.Run(this, owner, cancellationToken);
    }
}
