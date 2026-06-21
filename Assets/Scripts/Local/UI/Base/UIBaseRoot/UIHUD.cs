using UnityEngine;

public class UIHUD : UIBase
{
    public override UIBaseType BaseType => UIBaseType.HUD;

    [Header("HUD Index")]
    public int HudIndex = 0;
}
