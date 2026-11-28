using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀: 화면 아무 데나 누르면 시작</summary>
public class UITitlePanel : UIPanel
{
    [SerializeField] private Button startButton = null;
    [SerializeField] private TextMeshProUGUI tapText = null;

    private Action onStart = null;

    public void Bind(Action onStartCallback)
    {
        onStart = onStartCallback;
    }

    private void Awake()
    {
        BindButton(startButton, OnClickStart);
    }

    private void OnClickStart()
    {
        var callback = onStart;
        onStart = null;     // 연타 방지
        callback?.Invoke();
    }

    private void Update()
    {
        // "터치하여 시작" 깜빡임
        var color = tapText.color;
        color.a = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
        tapText.color = color;
    }
}
