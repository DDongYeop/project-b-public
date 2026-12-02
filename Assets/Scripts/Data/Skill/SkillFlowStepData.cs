// 값은 SkillFlow.csv의 TaskType 컬럼에 이름 그대로 쓰인다.
public enum SkillTaskType
{
    None = 0,
    Instant = 1,    // SkillInstantEffect.csv의 EffectId 실행
    StatChange = 2, // SkillStatChangeEffect.csv의 EffectId 실행
    Delay = 3,      // Delay초 대기 (연출용. 턴은 넘어가지 않는다)
}

/// <summary>
/// 스킬 순서도의 한 칸 (SkillFlow 탭). 같은 스킬의 행은 줄 순서대로 실행된다.
/// EffectId는 TaskType에 따라 Instant/StatChange 이펙트 테이블의 Id.
/// </summary>
[Table("SkillFlow.csv")]
public class SkillFlowStepData : ITableValidatable
{
    // <sheet-sync tab="SkillFlow"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    /// <summary>스킬</summary>
    [TableRef(typeof(SkillData))] public int SkillId;

    /// <summary>순서 (같은 스킬은 줄 순서대로 실행)</summary>
    public int Step;

    /// <summary>Instant · StatChange · Delay</summary>
    public SkillTaskType TaskType;

    /// <summary>효과 Id (TaskType에 맞는 효과 탭)</summary>
    public int EffectId;

    /// <summary>Delay일 때 대기(초)</summary>
    public float Delay;
    // </sheet-sync>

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
