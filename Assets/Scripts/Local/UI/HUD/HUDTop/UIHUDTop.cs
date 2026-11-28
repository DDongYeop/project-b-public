using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public class UIHUDTop : UIHUD
{
    private const float CurrentWaveIconOffsetY = 15f;

    [Header("Stage Info")]
    [SerializeField] private TextMeshProUGUI stageText = null;

    [Header("Wave Icon")]
    [SerializeField] private Transform waveIconBaseTransform = null;
    [SerializeField] private ResponsiveContainer waveIconContainer = null;

    private List<RectTransform> waveIconList = new();
    private byte currentWaveIndex = 0;

    protected override void BindUIEvnet()
    {
        GameManager.Instance.Stage.OnStageChanged += OnStageChanged;
        GameManager.Instance.Stage.OnWaveChanged += OnWaveChanged;
    }

    protected override void UnBindUIEvnet()
    {
        GameManager.Instance.Stage.OnStageChanged -= OnStageChanged;
        GameManager.Instance.Stage.OnWaveChanged -= OnWaveChanged;
    }

    private void OnStageChanged(StageData stageData)
    {
        SetStageText(stageData);
        RefreshWaveIcon(stageData).Forget();
    }

    private void OnWaveChanged(byte waveIndex)
    {
        currentWaveIndex = waveIndex;
        UpdateWaveIconPosition();
    }

    private void SetStageText(StageData stageData)
    {
        if (stageText == null)
            return;

        stageText.text = stageData == null ? string.Empty : stageData.Name;
    }

    private async UniTask RefreshWaveIcon(StageData stageData)
    {
        ReleaseWaveIcon();

        var isGetData = GameManager.Instance.ProjectSetting.TryGetData(out var projectSettingData);
        if (isGetData is false)
        {
            Log.Error(LogCategory.UI, "Project Setting Data is null.");
            return;
        }

        var waveCount = stageData == null ? 0 : GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().GetListByStageId(stageData.Id).Count;
        for (int i = 0; i < waveCount; i++)
        {
            var waveIcon = await GameManager.Instance.Resource.InstantiateAsync<RectTransform>(projectSettingData.HUDWaveIconAddress, waveIconBaseTransform);
            if (waveIcon == null)
            {
                Log.Error(LogCategory.UI, "Wave Icon is null. Check HUDWaveIconAddress in ProjectSetting.csv.");
                return;
            }

            waveIconList.Add(waveIcon);
        }

        UpdateWaveIconPosition();
    }

    private void UpdateWaveIconPosition()
    {
        if (waveIconContainer == null)
            return;

        waveIconContainer.UpdateLayout();

        if (currentWaveIndex >= waveIconList.Count)
            return;

        var currentWaveIcon = waveIconList[currentWaveIndex];
        currentWaveIcon.anchoredPosition += new Vector2(0f, CurrentWaveIconOffsetY);
    }

    private void ReleaseWaveIcon()
    {
        foreach (var waveIcon in waveIconList)
        {
            if (waveIcon != null)
                GameManager.Instance.Resource.ReleaseInstance(waveIcon.gameObject);
        }

        waveIconList.Clear();
    }
}
