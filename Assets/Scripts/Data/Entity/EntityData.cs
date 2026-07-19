using UnityEngine;

[CreateAssetMenu(fileName = "EntityData", menuName = "ScriptableObject/Stage/EntityData", order = 2)]
public class EntityData : ScriptableObject
{
    public EntityBaseFSM EntityBaseFSM = null;

    [Header("Stat")]
    public EntityStatData BaseStat;
}
