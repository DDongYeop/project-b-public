using UnityEngine;

public class UIManager : IManager
{
    private Transform hudCanvas = null;
    private Transform panelCanvas = null;
    private Transform popupCanvas = null;

    public void Awake()
    {
        InitializeCanvas();
    }

    public void Start()
    {
    }

    public void OnDestory()
    {
    }

    private void InitializeCanvas()
    {
        hudCanvas = GameManager.Instance.transform.Find("UI_HUD");
        panelCanvas = GameManager.Instance.transform.Find("UI_Panel");
        popupCanvas = GameManager.Instance.transform.Find("UI_Popup");
    }
}
