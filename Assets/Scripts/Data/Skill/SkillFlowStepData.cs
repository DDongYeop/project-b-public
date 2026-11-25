// 값은 SkillFlow.csv의 TaskType 컬럼에 이름 그대로 쓰인다.
public enum SkillTaskType
{
    None = 0,
    Instant = 1,    // SkillInstantEffect.csv의 EffectId 실행
    StatChange = 2, // SkillStatChangeEffect.csv의 EffectId 실행
    Delay = 3,      // Delay초 대기 (연출용. 턴은 넘어가지 않는다)
}

/// <summary>
/// 스킬 순서도의 한 칸 (SkillFlow.csv). 같은 스킬의 행은 CSV 줄 순서대로 실행된다.
/// EffectId는 TaskType에 따라 Instant/StatChange 이펙트 테이블의 Id.
/// </summary>
[Table("SkillFlow.csv")]
public class SkillFlowStepData : ITableValidatable
{
    [TableRef(typeof(SkillData))] public int SkillId;
    public int Step;
    public SkillTaskType TaskType = SkillTaskType.None;
    public int EffectId;
    public float Delay;

    public string Validate()
    {
        // 실행은 CSV 줄 순서대로 한다. Step이 줄 순서와 어긋나면 알려준다.
        var steps = GlobalInfoStorage.GetInfoStorage<SkillFlowStepInfoStorage>().GetListBySkillId(SkillId);
        int index = -1;
        for (int i = 0; i < steps.Count; i++)
        {
            if (ReferenceEquals(steps[i], this))
                index = i;
        }

        if (index > 0 && steps[index - 1].Step >= Step)
            return $"Step {Step} must be greater than previous step {steps[index - 1].Step} (rows run in CSV order)";

        return TaskType switch
        {
            SkillTaskType.Instant => GlobalInfoStorage.GetSkillInstantEffectData(EffectId) != null ? null : $"Instant effect {EffectId} not found",
            SkillTaskType.StatChange => GlobalInfoStorage.GetSkillStatChangeEffectData(EffectId) != null ? null : $"StatChange effect {EffectId} not found",
            SkillTaskType.Delay => null,
            _ => "invalid TaskType",
        };
    }
}
