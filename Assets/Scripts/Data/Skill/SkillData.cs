using System.Collections.Generic;

// 값은 Skill.csv의 SkillType 컬럼에 이름 그대로 쓰인다.
public enum SkillType
{
    None = 0,
    Normal = 1,     // 평타. 쿨타임이 AttackSpeed 배율로 줄어든다.
    Active = 2,     // 쿨타임마다 자동 발동. 쿨타임이 CoolDownSpeed 배율로 줄어든다.
    Passive = 3,    // 전투 시작 때 1회 발동.
}

/// <summary>
/// 스킬 하나 (Skill.csv). 무엇을 하는지는 FlowSteps(SkillFlow.csv)가 정한다.
/// </summary>
public class SkillData
{
    public int Id;
    public string Name = string.Empty;
    public SkillType SkillType = SkillType.None;

    /// <summary>쿨타임(초)</summary>
    public float CoolTime;

    /// <summary>발동 사거리(블럭 수). 가장 가까운 적이 이 거리 안에 있어야 발동한다. 0이면 거리 검사 없음.</summary>
    public int Range;

    /// <summary>발동 후 첫 단계까지 기다리는 시간(초)</summary>
    public float EnterDelay;

    /// <summary>Step 오름차순</summary>
    public readonly List<SkillFlowStepData> FlowSteps = new();
}
