#if UNITY_EDITOR
using System.Collections.Generic;

public partial class Stage
{
    private void OnValidate()
    {
        if (platformBaseTransform == null)
            return;

        platformList = new List<Platform>(platformBaseTransform.GetComponentsInChildren<Platform>());
    }
}
#endif
