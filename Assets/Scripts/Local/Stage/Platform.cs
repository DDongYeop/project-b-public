using UnityEngine;

public class Platform : MonoBehaviour
{
    [SerializeField] private int platformIndex = 0;
    public int PlatformIndex => platformIndex;
}
