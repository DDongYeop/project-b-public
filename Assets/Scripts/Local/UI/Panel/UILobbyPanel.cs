using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비: 스테이지 목록에서 골라 출전</summary>
public class UILobbyPanel : UIPanel
{
    [SerializeField] private RectTransform listContent = null;
    [SerializeField] private UIStageSlot stageSlotTemplate = null;
    [SerializeField] private Button backButton = null;

    private readonly List<UIStageSlot> slotList = new();
    private Action<StageData> onSelectStage = null;
    private Action onBack = null;

    public void Bind(Action<StageData> onSelectStageCallback, Action onBackCallback)
    {
        onSelectStage = onSelectStageCallback;
        onBack = onBackCallback;
        RefreshList();
    }

    private void Awake()
    {
        BindButton(backButton, OnClickBack);
    }

    private void RefreshList()
    {
        foreach (var slot in slotList)
            Destroy(slot.gameObject);
        slotList.Clear();

        foreach (var stage in GlobalInfoStorage.GetAllStageData())
        {
            var slot = Instantiate(stageSlotTemplate, listContent);
            slot.Set(stage, OnSelectStage);
            slotList.Add(slot);
        }
    }

    private void OnSelectStage(StageData stage)
    {
        var callback = onSelectStage;
        onSelectStage = null;   // 연타 방지
        callback?.Invoke(stage);
    }

    private void OnClickBack()
    {
        onBack?.Invoke();
    }
}
