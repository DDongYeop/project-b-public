using UnityEngine;

public class Platform : MonoBehaviour
{
    private int platformIndex = 0;
    public int PlatformIndex => platformIndex;

    public void InitializePlatform(int newPlatformIndex)
    {
        platformIndex = newPlatformIndex;
    }
}
