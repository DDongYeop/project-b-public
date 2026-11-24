using Cysharp.Threading.Tasks;

/// <summary>
/// 엔티티가 가진 스킬 하나의 런타임 상태 (쿨타임, 실행 중 여부).
/// </summary>
public class Skill
{
    public readonly SkillData Data;
    private readonly EntityBaseFSM owner;

    private float coolTimeRemain = 0f;

    public bool IsRunning { get; private set; }
    public bool IsReady => IsRunning is false && coolTimeRemain <= 0f;
    public float CoolTimeRemain => coolTimeRemain;

    public Skill(SkillData data, EntityBaseFSM owner)
    {
        Data = data;
        this.owner = owner;
    }

    /// <summary>평타는 AttackSpeed, 그 외는 CoolDownSpeed 배율만큼 빨리 쿨타임이 돈다.</summary>
    public void Tick(float deltaTime)
    {
        if (coolTimeRemain <= 0f)
            return;

        var speedStat = Data.SkillType == SkillType.Normal ? StatType.AttackSpeed : StatType.CoolDownSpeed;
        coolTimeRemain -= deltaTime * owner.Stats.Get(speedStat);
    }

    /// <summary>살아 있는 적이 있고, 가장 가까운 적이 사거리 안에 있으면 발동할 수 있다.</summary>
    public bool CanUse()
    {
        if (TargetResolver.TryGetNearestEnemy(owner, out _, out var distance) is false)
            return false;

        return Data.Range <= 0 || distance <= Data.Range;
    }

    /// <summary>
    /// 쿨타임을 다시 걸고 순서도를 실행한다.
    /// 지연(EnterDelay·Delay)이 없는 스킬은 이 호출 안에서 바로 끝난다.
    /// </summary>
    public void Fire()
    {
        coolTimeRemain = Data.CoolTime;
        RunAsync().Forget();
    }

    private async UniTaskVoid RunAsync()
    {
        IsRunning = true;
        try
        {
            await SkillFlowRunner.Run(this, owner, owner.DestroyCancellationToken);
        }
        finally
        {
            IsRunning = false;
        }
    }
}
