using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 공용 안내 팝업: 제목 + 내용 + 버튼 1~2개 (확인 / 취소).
/// 보통은 FlowManager.ShowMessageAsync로 띄운다 (누른 버튼을 기다렸다가 닫는다).
/// </summary>
public class UIMessagePopup : UIPopup
{
    [SerializeField] private TextMeshProUGUI titleText = null;
    [SerializeField] private TextMeshProUGUI messageText = null;
    [SerializeField] private Button confirmButton = null;
    [SerializeField] private TextMeshProUGUI confirmLabel = null;
    [SerializeField] private Button cancelButton = null;
    [SerializeField] private TextMeshProUGUI cancelLabel = null;

    private UniTaskCompletionSource<bool> completion = null;

    /// <param name="cancel">비우면 확인 버튼만</param>
    /// <returns>확인 = true, 취소 = false</returns>
    public UniTask<bool> ShowAsync(string title, string message, string confirm = "확인", string cancel = null)
    {
        titleText.text = title;
        messageText.text = message;
        confirmLabel.text = confirm;

        bool hasCancel = string.IsNullOrEmpty(cancel) is false;
        cancelButton.gameObject.SetActive(hasCancel);
        if (hasCancel)
            cancelLabel.text = cancel;

        completion = new UniTaskCompletionSource<bool>();
        BindButton(confirmButton, () => Complete(true));
        BindButton(cancelButton, () => Complete(false));
        return completion.Task;
    }

    private void Complete(bool result)
    {
        var source = completion;
        completion = null;      // 연타 방지
        source?.TrySetResult(result);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        // 결과 없이 닫히면 취소로 끝낸다 (기다리는 쪽이 멈추지 않게)
        completion?.TrySetResult(false);
    }
}
