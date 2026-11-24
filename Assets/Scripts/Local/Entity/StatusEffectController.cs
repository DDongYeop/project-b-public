using System.Collections.Generic;

/// <summary>
/// 엔티티에 걸린 지속 효과를 관리한다.
/// 1단계는 스탯 변경(버프·디버프)만 있다. 2단계에서 도트·스턴·실드를 여기에 추가한다.
/// </summary>
public class StatusEffectController
{
    /// <summary>걸려 있는 스탯 변경 1개. StatModifier의 Source 키로도 쓴다.</summary>
    private class StatChangeInstance
    {
        public readonly SkillStatChangeEffectData Data;
        public float RemainTime;

        public StatChangeInstance(SkillStatChangeEffectData data)
        {
            Data = data;
            RemainTime = data.Duration;
        }

        public bool IsPermanent => Data.Duration <= 0f;
    }

    private readonly EntityStats stats;
    private readonly List<StatChangeInstance> statChangeList = new();

    public StatusEffectController(EntityStats stats)
    {
        this.stats = stats;
    }

    /// <summary>
    /// 같은 효과가 이미 걸려 있으면 중첩하지 않고 새로 건다 (지속 시간 갱신).
    /// 지속 시간이 있으면 Buff, 없으면(패시브) Skill 카테고리로 넣는다.
    /// </summary>
    public void ApplyStatChange(SkillStatChangeEffectData data)
    {
        if (data == null)
            return;

        for (int i = statChangeList.Count - 1; i >= 0; i--)
        {
            if (statChangeList[i].Data == data)
                RemoveStatChangeAt(i);
        }

        var instance = new StatChangeInstance(data);
        var category = instance.IsPermanent ? StatSource.Skill : StatSource.Buff;
        stats.AddModifier(new StatModifier(data.StatType, data.StatStage, category, data.Value, instance));
        statChangeList.Add(instance);
    }

    public void Tick(float deltaTime)
    {
        for (int i = statChangeList.Count - 1; i >= 0; i--)
        {
            var instance = statChangeList[i];
            if (instance.IsPermanent)
                continue;

            instance.RemainTime -= deltaTime;
            if (instance.RemainTime <= 0f)
                RemoveStatChangeAt(i);
        }
    }

    public void Clear()
    {
        for (int i = statChangeList.Count - 1; i >= 0; i--)
            RemoveStatChangeAt(i);
    }

    private void RemoveStatChangeAt(int index)
    {
        stats.RemoveFromSource(statChangeList[index]);
        statChangeList.RemoveAt(index);
    }
}
