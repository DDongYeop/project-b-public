using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 엔티티 프리팹 안의 SPUM 유닛을 다룬다: 바라보는 방향, 상태 애니메이션(대기·이동·공격·피격·사망),
/// 손맛 연출(피격 번쩍임, 밀려남, 회피 자세, 사망 페이드).
/// SPUM 유닛이 없는 프리팹이면 아무것도 하지 않는다.
/// </summary>
public class EntityAnimator
{
    private const float JumpHeight = 0.8f;
    private const float DuckScaleY = 0.6f;
    private const float PoseDuration = 0.12f;
    private const float FlashDuration = 0.12f;
    private const float NudgeDistance = 0.28f;
    private const float NudgeDuration = 0.16f;

    private static readonly Color HitTint = new(1f, 0.35f, 0.35f, 1f);

    private readonly SPUM_Prefabs spum;
    private readonly bool isReady;

    // 보이는 위치 = 기본 + 자세(점프) + 밀려남. 각각 따로 움직이고 ApplyVisual에서 합친다.
    private Vector3 basePosition;
    private float baseScaleY;
    private Vector3 poseOffset;
    private float poseScaleY = 1f;
    private Vector3 nudgeOffset;

    private SpriteRenderer[] renderers;
    private Color[] baseColors;

    private CancellationTokenSource poseCancellation;
    private CancellationTokenSource flashCancellation;
    private CancellationTokenSource nudgeCancellation;

    public Transform VisualRoot => spum != null ? spum.transform : null;

    public EntityAnimator(GameObject owner)
    {
        spum = owner.GetComponentInChildren<SPUM_Prefabs>(true);
        if (spum == null)
            return;

        basePosition = spum.transform.localPosition;
        baseScaleY = spum.transform.localScale.y;

        if (spum._anim == null)
            return;

        if (spum.allListsHaveItemsExist() is false)
            spum.PopulateAnimationLists();

        spum.OverrideControllerInit();
        isReady = true;
    }

    /// <summary>SPUM 유닛은 기본으로 왼쪽을 본다. forward가 +1(오른쪽)이면 뒤집는다.</summary>
    public void SetFacing(int forward)
    {
        if (spum == null)
            return;

        var scale = spum.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (forward > 0 ? -1f : 1f);
        spum.transform.localScale = scale;
    }

    public void Play(PlayerState state, int index = 0)
    {
        if (isReady is false || spum.StateAnimationPairs.TryGetValue(state.ToString(), out var clips) is false || clips.Count == 0)
            return;

        spum.PlayAnimation(state, Mathf.Clamp(index, 0, clips.Count - 1));
    }

    // ---------- 회피 자세 ----------

    /// <summary>회피 자세: 점프 = 위로 뜸, 숙이기 = 납작해짐, None = 원래대로. 짧게 부드럽게 바뀐다.</summary>
    public void SetPose(EvadeType pose, CancellationToken token)
    {
        if (spum == null)
            return;

        var targetOffset = pose == EvadeType.Jump ? Vector3.up * JumpHeight : Vector3.zero;
        var targetScaleY = pose == EvadeType.Duck ? DuckScaleY : 1f;
        Restart(ref poseCancellation, token, out var linked);
        TweenPose(targetOffset, targetScaleY, linked).Forget();
    }

    private async UniTaskVoid TweenPose(Vector3 targetOffset, float targetScaleY, CancellationToken token)
    {
        var startOffset = poseOffset;
        var startScaleY = poseScaleY;
        for (float t = 0f; t < PoseDuration; t += Time.deltaTime)
        {
            float k = EaseOut(t / PoseDuration);
            poseOffset = Vector3.Lerp(startOffset, targetOffset, k);
            poseScaleY = Mathf.Lerp(startScaleY, targetScaleY, k);
            ApplyVisual();
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                return;
        }

        poseOffset = targetOffset;
        poseScaleY = targetScaleY;
        ApplyVisual();
    }

    // ---------- 피격 ----------

    /// <summary>피격: 붉게 번쩍이고 awayDirection(+1 오른쪽 / -1 왼쪽)으로 살짝 밀렸다 돌아온다.</summary>
    public void PlayHit(int awayDirection, CancellationToken token)
    {
        if (spum == null)
            return;

        Restart(ref flashCancellation, token, out var flashToken);
        Flash(flashToken).Forget();

        Restart(ref nudgeCancellation, token, out var nudgeToken);
        Nudge(awayDirection, nudgeToken).Forget();
    }

    private async UniTaskVoid Flash(CancellationToken token)
    {
        CacheRenderers();
        SetTint(HitTint);
        await UniTask.Delay(System.TimeSpan.FromSeconds(FlashDuration), ignoreTimeScale: true, cancellationToken: token).SuppressCancellationThrow();
        SetTint(Color.white);
    }

    private async UniTaskVoid Nudge(int awayDirection, CancellationToken token)
    {
        var peak = Vector3.right * (awayDirection * NudgeDistance);
        for (float t = 0f; t < NudgeDuration; t += Time.deltaTime)
        {
            // 빠르게 밀렸다가(0~30%) 천천히 돌아온다
            float k = t / NudgeDuration;
            float amount = k < 0.3f ? k / 0.3f : 1f - EaseOut((k - 0.3f) / 0.7f);
            nudgeOffset = peak * amount;
            ApplyVisual();
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                break;
        }

        nudgeOffset = Vector3.zero;
        ApplyVisual();
    }

    // ---------- 사망 ----------

    /// <summary>duration 동안 투명해진다</summary>
    public async UniTask FadeOut(float duration, CancellationToken token)
    {
        if (spum == null)
            return;

        CacheRenderers();
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(1f - t / duration);
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                return;
        }

        SetAlpha(0f);
    }

    // ---------- 내부 ----------

    private void ApplyVisual()
    {
        if (spum == null)
            return;

        var visual = spum.transform;
        visual.localPosition = basePosition + poseOffset + nudgeOffset;
        var scale = visual.localScale;
        scale.y = baseScaleY * poseScaleY;
        visual.localScale = scale;
    }

    private void CacheRenderers()
    {
        if (renderers != null)
            return;

        renderers = spum.GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            baseColors[i] = renderers[i].color;
    }

    /// <summary>원래 색에 tint를 곱한다 (white = 원래 색)</summary>
    private void SetTint(Color tint)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            var color = baseColors[i] * tint;
            color.a = renderers[i].color.a;
            renderers[i].color = color;
        }
    }

    private void SetAlpha(float alpha)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            var color = renderers[i].color;
            color.a = baseColors[i].a * alpha;
            renderers[i].color = color;
        }
    }

    private static void Restart(ref CancellationTokenSource source, CancellationToken owner, out CancellationToken token)
    {
        source?.Cancel();
        source?.Dispose();
        source = CancellationTokenSource.CreateLinkedTokenSource(owner);
        token = source.Token;
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
}
