using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// UI 컴포넌트(Button, Toggle, Slider 등) 이벤트 등록 헬퍼.
/// - 같은 이벤트에 다시 등록하면 이전 리스너를 교체한다 (중복 등록 방지, RemoveAllListeners 불필요).
/// - 컴포넌트/콜백이 null이면 경고만 남기고 무시한다.
/// - 콜백 안에서 난 예외는 잡아서 이 UI를 컨텍스트로 로그를 남긴다 (다른 리스너·입력 처리에 영향 없음).
/// - 등록한 리스너는 OnDestroy에서 한 번에 해제된다.
/// 꺼진 UI는 입력을 받지 않으므로 OnDisable에서 해제하지 않는다. 외부 이벤트 구독은 BindUIEvnet/UnBindUIEvnet을 쓴다.
/// </summary>
public partial class UIBase
{
    // 이벤트 인스턴스 → 등록 해제 함수
    private readonly Dictionary<UnityEventBase, Action> unbindActionDict = new();

    #region Button
    /// <param name="clickSound">누를 때 클릭음 (손패 카드처럼 자체 소리가 있으면 false)</param>
    protected void BindButton(Button button, UnityAction action, bool clickSound = true)
    {
        if (IsValid(button, action, nameof(BindButton)))
            BindEvent(button.onClick, clickSound ? () => { GameSound.Play(SoundKey.Click); action(); } : action);
        else if (button != null)
            UnbindEvent(button.onClick);
    }

    protected void UnbindButton(Button button)
    {
        if (button != null)
            UnbindEvent(button.onClick);
    }
    #endregion

    #region Toggle
    protected void BindToggle(Toggle toggle, UnityAction<bool> action)
    {
        if (IsValid(toggle, action, nameof(BindToggle)))
            BindEvent(toggle.onValueChanged, action);
        else if (toggle != null)
            UnbindEvent(toggle.onValueChanged);
    }

    protected void UnbindToggle(Toggle toggle)
    {
        if (toggle != null)
            UnbindEvent(toggle.onValueChanged);
    }
    #endregion

    #region Slider
    protected void BindSlider(Slider slider, UnityAction<float> action)
    {
        if (IsValid(slider, action, nameof(BindSlider)))
            BindEvent(slider.onValueChanged, action);
        else if (slider != null)
            UnbindEvent(slider.onValueChanged);
    }

    protected void UnbindSlider(Slider slider)
    {
        if (slider != null)
            UnbindEvent(slider.onValueChanged);
    }
    #endregion

    #region Scrollbar
    protected void BindScrollbar(Scrollbar scrollbar, UnityAction<float> action)
    {
        if (IsValid(scrollbar, action, nameof(BindScrollbar)))
            BindEvent(scrollbar.onValueChanged, action);
        else if (scrollbar != null)
            UnbindEvent(scrollbar.onValueChanged);
    }

    protected void UnbindScrollbar(Scrollbar scrollbar)
    {
        if (scrollbar != null)
            UnbindEvent(scrollbar.onValueChanged);
    }
    #endregion

    #region ScrollRect
    protected void BindScrollRect(ScrollRect scrollRect, UnityAction<Vector2> action)
    {
        if (IsValid(scrollRect, action, nameof(BindScrollRect)))
            BindEvent(scrollRect.onValueChanged, action);
        else if (scrollRect != null)
            UnbindEvent(scrollRect.onValueChanged);
    }

    protected void UnbindScrollRect(ScrollRect scrollRect)
    {
        if (scrollRect != null)
            UnbindEvent(scrollRect.onValueChanged);
    }
    #endregion

    #region TMP_Dropdown
    protected void BindDropdown(TMP_Dropdown dropdown, UnityAction<int> action)
    {
        if (IsValid(dropdown, action, nameof(BindDropdown)))
            BindEvent(dropdown.onValueChanged, action);
        else if (dropdown != null)
            UnbindEvent(dropdown.onValueChanged);
    }

    protected void UnbindDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown != null)
            UnbindEvent(dropdown.onValueChanged);
    }
    #endregion

    #region TMP_InputField
    /// <summary>입력 중 값이 바뀔 때마다</summary>
    protected void BindInputFieldChanged(TMP_InputField inputField, UnityAction<string> action)
    {
        if (IsValid(inputField, action, nameof(BindInputFieldChanged)))
            BindEvent(inputField.onValueChanged, action);
        else if (inputField != null)
            UnbindEvent(inputField.onValueChanged);
    }

    /// <summary>입력을 마쳤을 때 (포커스 해제 포함)</summary>
    protected void BindInputFieldEndEdit(TMP_InputField inputField, UnityAction<string> action)
    {
        if (IsValid(inputField, action, nameof(BindInputFieldEndEdit)))
            BindEvent(inputField.onEndEdit, action);
        else if (inputField != null)
            UnbindEvent(inputField.onEndEdit);
    }

    /// <summary>엔터로 제출했을 때</summary>
    protected void BindInputFieldSubmit(TMP_InputField inputField, UnityAction<string> action)
    {
        if (IsValid(inputField, action, nameof(BindInputFieldSubmit)))
            BindEvent(inputField.onSubmit, action);
        else if (inputField != null)
            UnbindEvent(inputField.onSubmit);
    }

    protected void UnbindInputField(TMP_InputField inputField)
    {
        if (inputField == null)
            return;

        UnbindEvent(inputField.onValueChanged);
        UnbindEvent(inputField.onEndEdit);
        UnbindEvent(inputField.onSubmit);
    }
    #endregion

    #region Core
    /// <summary>위 헬퍼에 없는 UnityEvent도 같은 규칙(교체·예외 로그·자동 해제)으로 등록한다.</summary>
    protected void BindEvent(UnityEvent unityEvent, UnityAction action)
    {
        if (unityEvent == null || action == null)
        {
            Log.Warning(LogCategory.UI, $"[{GetType().Name}] {nameof(BindEvent)}: event 또는 action이 null입니다.", this);
            return;
        }

        UnbindEvent(unityEvent);

        UnityAction wrapper = () =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Exception(e, this);
            }
        };

        unityEvent.AddListener(wrapper);
        unbindActionDict[unityEvent] = () => unityEvent.RemoveListener(wrapper);
    }

    /// <inheritdoc cref="BindEvent(UnityEvent, UnityAction)"/>
    protected void BindEvent<T>(UnityEvent<T> unityEvent, UnityAction<T> action)
    {
        if (unityEvent == null || action == null)
        {
            Log.Warning(LogCategory.UI, $"[{GetType().Name}] {nameof(BindEvent)}<{typeof(T).Name}>: event 또는 action이 null입니다.", this);
            return;
        }

        UnbindEvent(unityEvent);

        UnityAction<T> wrapper = value =>
        {
            try
            {
                action(value);
            }
            catch (Exception e)
            {
                Log.Exception(e, this);
            }
        };

        unityEvent.AddListener(wrapper);
        unbindActionDict[unityEvent] = () => unityEvent.RemoveListener(wrapper);
    }

    /// <summary>이 UI가 등록한 리스너만 해제한다 (인스펙터에서 연결한 Persistent 리스너는 건드리지 않음).</summary>
    protected void UnbindEvent(UnityEventBase unityEvent)
    {
        if (unityEvent != null && unbindActionDict.Remove(unityEvent, out var unbind))
            unbind();
    }

    /// <summary>이 UI가 등록한 모든 리스너 해제</summary>
    protected void UnbindAllEvents()
    {
        foreach (var unbind in unbindActionDict.Values)
        {
            try
            {
                unbind();
            }
            catch (Exception e)
            {
                Log.Exception(e, this);
            }
        }

        unbindActionDict.Clear();
    }

    protected virtual void OnDestroy()
    {
        UnbindAllEvents();
    }

    /// <summary>컴포넌트가 없거나(파괴 포함) 콜백이 null이면 경고 후 false</summary>
    private bool IsValid(Object component, Delegate action, string methodName)
    {
        if (component == null)
        {
            Log.Warning(LogCategory.UI, $"[{GetType().Name}] {methodName}: 대상 컴포넌트가 없습니다. 인스펙터 연결을 확인하세요.", this);
            return false;
        }

        if (action == null)
        {
            Log.Warning(LogCategory.UI, $"[{GetType().Name}] {methodName}: {component.name}에 등록할 콜백이 null입니다. 기존 리스너만 해제합니다.", this);
            return false;
        }

        return true;
    }
    #endregion
}
