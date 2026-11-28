using UnityEngine;

/// <summary>UI 공통 베이스. 버튼 등 UI 이벤트 등록은 UIBase.Event.cs 참고.</summary>
public partial class UIBase : MonoBehaviour
{
    public virtual UIBaseType BaseType => UIBaseType.Noen;

    private void OnEnable()
    {
        BindUIEvnet();
    }

    private void OnDisable()
    {
        UnBindUIEvnet();
    }

    protected virtual void BindUIEvnet()
    {
    }

    protected virtual void UnBindUIEvnet()
    {
    }
}
