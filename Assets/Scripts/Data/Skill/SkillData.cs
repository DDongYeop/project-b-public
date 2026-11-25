// 값은 Skill.csv의 SkillType 컬럼에 이름 그대로 쓰인다.
public enum SkillType
{
    None = 0,
    Normal = 1,     // 평타
    Active = 2,     // 스킬
    Passive = 3,    // 전투 시작 때 1회 자동 발동. 카드가 아니다.
    Move = 4,       // 이동
}

/// <summary>
/// 스킬 하나 (Skill.csv). 무엇을 하는지는 SkillFlow.csv(SkillFlowStepData)가 정한다.
/// 플레이어에게는 카드(행동력 Cost 소모)이고, 몬스터는 AI가 Active → Normal → Move 순으로 고른다.
/// </summary>
[Table("Skill.csv")]
public class SkillData : ITableValidatable
{
    public int Id;
    public string Name = string.Empty;
    public SkillType SkillType = SkillType.None;

    /// <summary>카드 사용에 드는 행동력 (플레이어)</summary>
    public int Cost;

    /// <summary>쿨타임(턴). 사용 후 쉬는 턴 수. 0이면 매 턴 사용 가능. (몬스터 AI용. 플레이어 카드는 덱 순환이 쿨타임 역할)</summary>
    public int CoolTurn;

    /// <summary>사거리(블럭 수). 적 대상은 이 거리 안에 있어야 맞는다. 0이면 거리 제한 없음.</summary>
    public int Range;

    /// <summary>발동 후 첫 단계까지 기다리는 연출 시간(초). 판정에는 영향 없음.</summary>
    public float EnterDelay;

    public string Validate() => SkillType == SkillType.None ? "invalid SkillType" : null;
}
