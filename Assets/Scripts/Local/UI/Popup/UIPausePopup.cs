using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>일시정지: 계속하기 / 다시하기 / 로비로</summary>
public class UIPausePopup : UIPopup
{
    [SerializeField] private Button resumeButton = null;
    [SerializeField] private Button retryButton = null;
    [SerializeField] private Button lobbyButton = null;

    public void Bind(Action onResume, Action onRetry, Action onLobby)
    {
        BindButton(resumeButton, () => onResume?.Invoke());
        BindButton(retryButton, () => onRetry?.Invoke());
        BindButton(lobbyButton, () => onLobby?.Invoke());
    }
}
