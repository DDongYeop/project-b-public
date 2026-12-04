using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

/// <summary>
/// 전투 손맛 연출: 떠오르는 피해 숫자, 화면 흔들림, 히트 스톱(아주 짧은 멈춤).
/// BattleEvents를 듣기만 하고 전투 규칙에는 영향을 주지 않는다. Stage가 전투마다 만들고 Dispose한다.
/// (피격 번쩍임·밀려남·사망 페이드는 EntityAnimator가 한다)
/// </summary>
public class BattleFeedback
{
    public const string FontAddress = "Assets/Assets/Font/PFStartdust/PFStardust 3.0 SDF.asset";

    // 피해 숫자
    private const float TextRise = 1.3f;
    private const float TextDuration = 0.75f;
    private const float TextFontSize = 7f;
    private const float CritFontScale = 1.45f;
    private const int TextSortingOrder = 1000;
    private static readonly Vector3 TextOffset = new(0f, 1.6f, 0f);

    private static readonly Color EnemyHitColor = Color.white;
    private static readonly Color PlayerHitColor = new(1f, 0.35f, 0.35f);
    private static readonly Color CritColor = new(1f, 0.82f, 0.2f);
    private static readonly Color HealColor = new(0.45f, 1f, 0.5f);
    private static readonly Color EvadeColor = new(0.45f, 0.9f, 1f);
    private static readonly Color MissColor = new(0.7f, 0.7f, 0.75f);

    // 흔들림 (월드 단위, 초)
    private const float PlayerHitShake = 0.22f;
    private const float CritShake = 0.16f;
    private const float KillShake = 0.12f;
    private const float ShakeDuration = 0.2f;

    // 히트 스톱 (실제 시간 초)
    private const float HitStopDuration = 0.06f;
    private const float HitStopTimeScale = 0.05f;

    private readonly BattleCamera battleCamera;
    private readonly Transform root;
    private readonly CancellationToken token;
    private readonly Stack<TextMeshPro> pool = new();
    private TMP_FontAsset font;
    private bool isHitStopping;

    public BattleFeedback(BattleCamera battleCamera, Transform root, CancellationToken token)
    {
        this.battleCamera = battleCamera;
        this.root = root;
        this.token = token;

        BattleEvents.Damaged += OnDamaged;
        BattleEvents.Evaded += OnEvaded;
        BattleEvents.Healed += OnHealed;
        BattleEvents.Blocked += OnBlocked;
        BattleEvents.Died += OnDied;
        LoadFont().Forget();
    }

    public void Dispose()
    {
        BattleEvents.Damaged -= OnDamaged;
        BattleEvents.Evaded -= OnEvaded;
        BattleEvents.Healed -= OnHealed;
        BattleEvents.Blocked -= OnBlocked;
        BattleEvents.Died -= OnDied;
        RestoreTimeScale();
    }

    // ---------- 이벤트 ----------

    private void OnDamaged(EntityBaseFSM target, EntityBaseFSM attacker, DamageResult result)
    {
        if (result.IsMiss)
        {
            ShowText(target, "MISS", MissColor, 0.85f);
            return;
        }

        int damage = Mathf.Max(1, Mathf.RoundToInt(result.Damage));
        bool isPlayer = target.Team == Team.Player;
        if (result.IsCritical)
        {
            ShowText(target, $"{damage}!", CritColor, CritFontScale);
            battleCamera?.Shake(CritShake, ShakeDuration);
            HitStop().Forget();
        }
        else
        {
            ShowText(target, damage.ToString(), isPlayer ? PlayerHitColor : EnemyHitColor, 1f);
        }

        if (isPlayer)
            battleCamera?.Shake(PlayerHitShake, ShakeDuration);
    }

    private void OnEvaded(EntityBaseFSM target, EvadeType evade)
    {
        ShowText(target, evade == EvadeType.Jump ? "점프 회피!" : "숙여 회피!", EvadeColor, 0.95f);
    }

    private void OnHealed(EntityBaseFSM target, float amount)
    {
        ShowText(target, $"+{Mathf.RoundToInt(amount)}", HealColor, 1f);
    }

    private void OnBlocked(EntityBaseFSM target)
    {
        ShowText(target, "무적", MissColor, 0.85f);
    }

    private void OnDied(EntityBaseFSM target)
    {
        if (target.Team != Team.Enemy)
            return;

        battleCamera?.Shake(KillShake, ShakeDuration);
        HitStop().Forget();
    }

    // ---------- 떠오르는 글자 ----------

    private void ShowText(EntityBaseFSM target, string text, Color color, float scale)
    {
        if (target == null)
            return;

        var label = Rent();
        if (font != null && label.font != font)
            label.font = font;
        label.text = text;
        label.color = color;
        label.fontSize = TextFontSize * scale;
        // 같은 순간 여러 개가 겹치지 않게 살짝 흩뿌린다
        var start = target.transform.position + TextOffset + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.2f), 0f);
        Animate(label, start, scale).Forget();
    }

    private async UniTaskVoid Animate(TextMeshPro label, Vector3 start, float scale)
    {
        var transform = label.transform;
        var baseColor = label.color;
        for (float t = 0f; t < TextDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / TextDuration;
            transform.position = start + Vector3.up * (TextRise * (1f - (1f - k) * (1f - k)));
            // 처음엔 크게 튀었다가 제 크기로
            float pop = k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f;
            transform.localScale = Vector3.one * pop;
            var color = baseColor;
            color.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            label.color = color;

            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                return;
        }

        Return(label);
    }

    private TextMeshPro Rent()
    {
        while (pool.Count > 0)
        {
            var pooled = pool.Pop();
            if (pooled != null)
            {
                pooled.gameObject.SetActive(true);
                return pooled;
            }
        }

        var go = new GameObject("DamageText");
        go.transform.SetParent(root, false);
        var label = go.AddComponent<TextMeshPro>();
        if (font != null)
            label.font = font;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.sortingOrder = TextSortingOrder;
        label.fontStyle = FontStyles.Bold;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(20, 16, 24, 255);
        return label;
    }

    private void Return(TextMeshPro label)
    {
        if (label == null)
            return;

        label.gameObject.SetActive(false);
        pool.Push(label);
    }

    private async UniTaskVoid LoadFont()
    {
        var (asset, _) = await GameManager.Instance.Resource.LoadAsync<TMP_FontAsset>(FontAddress);
        font = asset;
    }

    // ---------- 히트 스톱 ----------

    private async UniTaskVoid HitStop()
    {
        if (isHitStopping || Time.timeScale <= 0f)
            return;

        isHitStopping = true;
        Time.timeScale = HitStopTimeScale;
        await UniTask.Delay(System.TimeSpan.FromSeconds(HitStopDuration), ignoreTimeScale: true, cancellationToken: token).SuppressCancellationThrow();
        RestoreTimeScale();
    }

    private void RestoreTimeScale()
    {
        if (isHitStopping is false)
            return;

        isHitStopping = false;
        // 그 사이 일시정지(timeScale 0)가 걸렸으면 건드리지 않는다
        if (Mathf.Approximately(Time.timeScale, HitStopTimeScale))
            Time.timeScale = 1f;
    }
}
