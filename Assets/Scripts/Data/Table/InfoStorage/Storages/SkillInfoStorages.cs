using System.Collections.Generic;

// 스킬 관련 전용 저장소.
// 사용: GlobalInfoStorage.GetInfoStorage<SkillFlowStepInfoStorage>().GetListBySkillId(id)

/// <summary>SkillFlow.csv</summary>
public class SkillFlowStepInfoStorage : InfoStorage<SkillFlowStepData>
{
    /// <summary>스킬 순서도 (CSV 줄 순서대로 실행)</summary>
    public IReadOnlyList<SkillFlowStepData> GetListBySkillId(int skillId) => GetAllBy(nameof(SkillFlowStepData.SkillId), skillId);
}
