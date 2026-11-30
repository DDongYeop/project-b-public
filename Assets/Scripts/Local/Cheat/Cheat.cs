/// <summary>
/// 치트 스위치. 에디터·DEV·QA 빌드에서만 켜진다 (LIVE에서는 IsAvailable = false, 모든 치트가 꺼진 값).
/// 화면은 UICheatPanel (Popup_Cheat 프리팹), 부팅 때 FlowManager가 띄운다.
/// </summary>
public static class Cheat
{
#if UNITY_EDITOR || DEV || QA
    public static readonly bool IsAvailable = true;
#else
    public static readonly bool IsAvailable = false;
#endif

    private static bool godMode;

    /// <summary>무적: 플레이어가 피해를 받지 않는다</summary>
    public static bool IsGodMode
    {
        get => IsAvailable && godMode;
        set => godMode = value;
    }
}
