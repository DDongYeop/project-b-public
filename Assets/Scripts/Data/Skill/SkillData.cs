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
/// 스킬 하나 (Skill 탭). 무엇을 하는지는 SkillFlow 탭(SkillFlowStepData)이 정한다.
/// 플레이어에게는 카드(행동력 Cost 소모)이고, 몬스터는 AI가 Active → Normal → Move 순으로 고른다.
/// </summary>
[Table("Skill.csv")]
public class SkillData : ITableValidatable
{
    // <sheet-sync tab="Skill"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    public int Id;

    /// <summary>이름</summary>
    public string Name = string.Empty;

    /// <summary>Normal 평타 · Active 스킬 · Passive 전투 시작 때 자동 · Move 이동</summary>
    public SkillType SkillType;

    /// <summary>카드 사용 행동력 (플레이어)</summary>
    public int Cost;

    /// <summary>쿨타임 턴 (몬스터 AI용. 플레이어는 덱 순환이 쿨타임)</summary>
    public int CoolTurn;

    /// <summary>사거리 블럭 수 (0 = 제한 없음)</summary>
    public int Range;

    /// <summary>첫 단계 전 연출 대기(초). 판정에는 영향 없음</summary>
    public float EnterDelay;
    // </sheet-sync>

    public string Validate() => SkillType == SkillType.None ? "invalid SkillType" : null;
}
