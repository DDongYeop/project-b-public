using UnityEngine;

[CreateAssetMenu(fileName = "StageData", menuName = "ScriptableObject/Stage/MonsterSpawnData", order = 2)]
public class EntityData : ScriptableObject
{
    public EntityBaseFSM EntityBaseFSM = null;

    //TODO: Stat 관련 데이터 추가 
}
