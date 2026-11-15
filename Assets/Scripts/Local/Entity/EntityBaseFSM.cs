using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class EntityBaseFSM : MonoBehaviour
{
    protected EntityStats stats = null;
    public EntityStats Stats => stats;

    public List<ISkill> skillList = null;

    public void Initialize(EntityStatData statData)
    {
        InitializeField(statData);
    }

    private void InitializeField(EntityStatData statData)
    {
        stats = new EntityStats(statData);
        skillList = new List<ISkill>();
    }

    public void SkillActivation()
    {
        
    }

    private int GetSkillIndex()
    {
        if (skillList.IsUnityNull())
            return -1;

        return Random.Range(0, skillList.Count - 1);
    }
}
