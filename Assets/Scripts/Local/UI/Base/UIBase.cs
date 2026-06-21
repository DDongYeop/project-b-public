using UnityEngine;

public class UIBase : MonoBehaviour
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
