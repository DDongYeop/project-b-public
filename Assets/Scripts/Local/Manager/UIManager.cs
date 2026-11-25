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
        // 캔버스들은 GameManager/UI_Base 아래에 있다 (Transform.Find는 직계 자식만 찾음)
        var root = GameManager.Instance.transform;
        var uiBase = root.Find("UI_Base") ?? root;
        hudCanvas = uiBase.Find("UI_HUD");
        panelCanvas = uiBase.Find("UI_Panel");
        popupCanvas = uiBase.Find("UI_Popup");

        if (hudCanvas == null || panelCanvas == null || popupCanvas == null)
            Debug.LogError("[UIManager] UI 캔버스(UI_HUD/UI_Panel/UI_Popup)를 찾지 못했습니다.");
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

        // false: 캔버스 기준 앵커·크기를 프리팹 값 그대로 쓴다 (true면 월드 위치를 유지하려고 값이 틀어짐)
        uiBase.transform.SetParent(parent, false);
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
        hudList.ForEach(ReleaseInstance);
        panelList.ForEach(ReleaseInstance);
        popupList.ForEach(ReleaseInstance);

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

        ReleaseInstance(uiBase);
    }

    /// <summary>
    /// InstantiateAsync로 만든 UI는 ReleaseInstance(GameObject)로 해제해야 한다.
    /// Release(컴포넌트)는 LoadAssetAsync 핸들용이라 "not previously aware of" 에러가 난다.
    /// 씬 종료 중이면 이미 파괴됐을 수 있어 null을 거른다.
    /// </summary>
    private static void ReleaseInstance(UIBase uiBase)
    {
        if (uiBase == null)
            return;

        GameManager.Instance.Resource.ReleaseInstance(uiBase.gameObject);
    }
}
