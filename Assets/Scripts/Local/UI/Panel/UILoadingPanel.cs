using TMPro;
using UnityEngine;

/// <summary>앱 시작 로딩 화면: 진행 바 + 퍼센트 + 상태 문구</summary>
public class UILoadingPanel : UIPanel
{
    [SerializeField] private RectTransform progressFill = null;
    [SerializeField] private TextMeshProUGUI progressText = null;
    [SerializeField] private TextMeshProUGUI statusText = null;

    public void SetProgress(float progress, string status)
    {
        progress = Mathf.Clamp01(progress);
        progressFill.anchorMax = new Vector2(progress, 1f);
        progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
        statusText.text = status;
    }
}
