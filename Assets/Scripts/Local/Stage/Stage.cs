using UnityEngine;

public class Stage : MonoBehaviour
{
    public void InitializeStage(StageData stageData)
    {
        
    }

    public void ReleaseStage()
    {
        // @Todo: 차후 Pooling으로 변경 
        Destroy(gameObject);
    }
}
