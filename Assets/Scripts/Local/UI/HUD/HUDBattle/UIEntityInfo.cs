using TMPro;
using UnityEngine;

/// <summary>
/// 캐릭터 발밑에 따라다니는 HP 바와 (몬스터의) 다음 행동.
/// </summary>
public class UIEntityInfo : UIElement
{
    [SerializeField] private RectTransform rectTransform = null;
    [SerializeField] private RectTransform hpFill = null;
    [SerializeField] private TextMeshProUGUI hpText = null;
    [SerializeField] private GameObject intentRoot = null;
    [SerializeField] private TextMeshProUGUI intentText = null;

    public EntityBaseFSM Target { get; private set; }

    public void Bind(EntityBaseFSM target)
    {
        Target = target;
        gameObject.SetActive(true);
    }

    /// <param name="layer">이 UI가 놓인 부모 RectTransform</param>
    /// <param name="worldOffset">캐릭터 위치(발밑) 기준 월드 오프셋</param>
    /// <param name="scale">이웃 캐릭터와 겹치지 않게 줄이는 배율</param>
    public void Refresh(RectTransform layer, Camera worldCamera, Vector3 worldOffset, float scale)
    {
        if (Target == null)
            return;

        rectTransform.localScale = new Vector3(scale, scale, 1f);

        var screenPoint = worldCamera.WorldToScreenPoint(Target.transform.position + worldOffset);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPoint, null, out var localPoint))
            rectTransform.anchoredPosition = localPoint;

        var stats = Target.Stats;
        SetHP(stats.CurrentHP, stats.MaxHP);

        var nextAction = Target.Team == Team.Enemy ? Target.NextAction : null;
        SetIntent(Target.Team == Team.Enemy, nextAction != null ? nextAction.Name : "대기", nextAction != null ? nextAction.Data.SkillType : SkillType.None);
    }

    public void SetHP(float currentHP, float maxHP)
    {
        float ratio = maxHP > 0f ? Mathf.Clamp01(currentHP / maxHP) : 0f;
        hpFill.anchorMax = new Vector2(ratio, 1f);
        hpText.text = $"{Mathf.CeilToInt(currentHP)} / {Mathf.CeilToInt(maxHP)}";
    }

    public void SetIntent(bool isVisible, string actionName, SkillType skillType)
    {
        intentRoot.SetActive(isVisible);
        if (isVisible is false)
            return;

        intentText.text = $"다음: {actionName}";
        intentText.color = skillType switch
        {
            SkillType.Normal or SkillType.Active => new Color(1f, 0.55f, 0.5f),
            SkillType.Move => new Color(0.6f, 0.95f, 0.75f),
            _ => new Color(0.8f, 0.8f, 0.8f),
        };
    }
}
