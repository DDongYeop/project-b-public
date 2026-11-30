using UnityEngine;

public class Platform : MonoBehaviour
{
    private int platformIndex = 0;
    public int PlatformIndex => platformIndex;

    public void InitializePlatform(int newPlatformIndex)
    {
        platformIndex = newPlatformIndex;
    }

    /// <summary>줄별 그리기 순서 (BattleSorting). 아래 줄 발판이 위 줄 캐릭터를 가리지 않게 한다.</summary>
    public void SetSortingOrder(int order)
    {
        foreach (var spriteRenderer in GetComponentsInChildren<SpriteRenderer>(true))
            spriteRenderer.sortingOrder = order;
    }
}
