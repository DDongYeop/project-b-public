using UnityEngine;

[CreateAssetMenu(fileName = "EntityData", menuName = "ScriptableObject/Stage/EntityData", order = 2)]
public class EntityData : ScriptableObject
{
    public EntityBaseFSM EntityBaseFSM = null;

    //TODO: Stat 관련 데이터 추가 
}
