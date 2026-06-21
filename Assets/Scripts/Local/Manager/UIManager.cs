using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIManager : IManager
{
    private Transform hudCanvas = null;
    private Transform panelCanvas = null;
    private Transform popupCanvas = null;

    private List<UIHUD> hudList = new();
    private List<UIPanel> panelList = new();
    private List<UIPopup> popupList = new();

    public void Awake()
    {
        InitializeCanvas();
    }

    public void Start()
    {
    }

    public void OnDestory()
    {
        Release();
    }

    private void InitializeCanvas()
    {
        hudCanvas = GameManager.Instance.transform.Find("UI_HUD");
        panelCanvas = GameManager.Instance.transform.Find("UI_Panel");
        popupCanvas = GameManager.Instance.transform.Find("UI_Popup");
    }

    public async void OpenUI(string key)
    {
        var uiBase = await GameManager.Instance.Resource.InstantiateUIAsync<UIBase>(key);
        if (uiBase == null)
            return;

        SetUIParent(uiBase);
        AddUIList(uiBase);
    }

    private void SetUIParent(UIBase uiBase)
    {
        var parent = uiBase.BaseType switch
        {
            UIBaseType.HUD => hudCanvas, 
            UIBaseType.Panel => panelCanvas, 
            UIBaseType.Popup => popupCanvas,
            _ => null
        };

        uiBase.transform.SetParent(parent);
    }

    private void AddUIList(UIBase uiBase)
    {
        switch (uiBase.BaseType)
        {
            case UIBaseType.HUD:
                {
                    if (uiBase is UIHUD uiHUD)
                        hudList.Add(uiHUD);
                    SetHUDPriority();
                }
                break;
            case UIBaseType.Panel:
                {
                    if (uiBase is UIPanel uiPanel)
                        panelList.Add(uiPanel);
                }
                break;
            case UIBaseType.Popup:
                {
                    if (uiBase is UIPopup uiPopup)
                        popupList.Add(uiPopup);
                }
                break;
        }
    }

    private void SetHUDPriority()
    {
        foreach (UIHUD hud in hudList.OrderBy(h => h.HudIndex))
            hud.transform.SetAsLastSibling();
    }

    private void Release()
    {
        hudList.ForEach(hud => GameManager.Instance.Resource.Release(hud));
        panelList.ForEach(panel => GameManager.Instance.Resource.Release(panel));
        popupList.ForEach(popup => GameManager.Instance.Resource.Release(popup));

        hudList.Clear();
        panelList.Clear();
        popupList.Clear();
    }

    public void ReleaseUI(UIBase uiBase)
    {
        if (uiBase == null)
            return;

        switch (uiBase.BaseType)
        {
            case UIBaseType.HUD:
                {
                    if (uiBase is UIHUD uiHUD)
                        hudList.Remove(uiHUD);
                }
                break;
            case UIBaseType.Panel:
                {
                    if (uiBase is UIPanel uiPanel)
                        panelList.Remove(uiPanel);
                }
                break;
            case UIBaseType.Popup:
                {
                    if (uiBase is UIPopup uiPopup)
                        popupList.Remove(uiPopup);
                }
                break;
        }

        GameManager.Instance.Resource.Release(uiBase);
    }
}
