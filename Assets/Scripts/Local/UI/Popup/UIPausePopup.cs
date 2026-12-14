using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>일시정지: 계속하기 / 다시하기 / 도움말 / 소리 켜기·끄기 / 로비로</summary>
public class UIPausePopup : UIPopup
{
    [SerializeField] private Button resumeButton = null;
    [SerializeField] private Button retryButton = null;
    [SerializeField] private Button helpButton = null;
    [SerializeField] private Button soundButton = null;
    [SerializeField] private TextMeshProUGUI soundLabel = null;
    [SerializeField] private Button lobbyButton = null;

    public void Bind(Action onResume, Action onRetry, Action onHelp, Action onLobby)
    {
        BindButton(resumeButton, () => onResume?.Invoke());
        BindButton(retryButton, () => onRetry?.Invoke());
        BindButton(helpButton, () => onHelp?.Invoke());
        BindButton(soundButton, ToggleSound);
        BindButton(lobbyButton, () => onLobby?.Invoke());
        RefreshSoundLabel();
    }

    private void ToggleSound()
    {
        var sound = GameManager.Instance.Sound;
        sound.SetOn(sound.IsOn is false);
        RefreshSoundLabel();
    }

    private void RefreshSoundLabel()
    {
        if (soundLabel != null)
            soundLabel.text = GameManager.Instance.Sound.IsOn ? "소리: 켜짐" : "소리: 꺼짐";
    }
}
