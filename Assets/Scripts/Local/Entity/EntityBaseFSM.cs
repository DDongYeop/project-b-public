using UnityEngine;

public class EntityBaseFSM : MonoBehaviour
{
    protected EntityStats stats = null;
    public EntityStats Stats => stats;

    public void InitializeStat(EntityStatData statData)
    {
        stats = new EntityStats(statData);
    }
}
