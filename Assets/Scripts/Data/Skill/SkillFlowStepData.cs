// 값은 SkillFlow.csv의 TaskType 컬럼에 이름 그대로 쓰인다.
public enum SkillTaskType
{
    None = 0,
    Instant = 1,    // SkillInstantEffect.csv의 EffectId 실행
    StatChange = 2, // SkillStatChangeEffect.csv의 EffectId 실행
    Delay = 3,      // Delay초 대기 (연출용. 턴은 넘어가지 않는다)
}

/// <summary>
/// 스킬 순서도의 한 칸 (SkillFlow.csv). 로드할 때 EffectId를 실제 이펙트 데이터로 연결해 둔다.
/// </summary>
public class SkillFlowStepData
{
    public int Step;
    public SkillTaskType TaskType = SkillTaskType.None;
    public int EffectId;
    public float Delay;

    public SkillInstantEffectData InstantEffect;
    public SkillStatChangeEffectData StatChangeEffect;
}
