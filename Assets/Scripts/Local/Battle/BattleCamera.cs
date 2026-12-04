using UnityEngine;

/// <summary>
/// 전투 카메라: 살아 있는 캐릭터들이 있는 블럭 범위(앞뒤 여유 1칸, 최소 MinVisibleBlocks칸)가 화면 가로에 꽉 차게 부드럽게 줌한다.
/// 모바일 세로 화면에서 쓰지 않는 블럭까지 담느라 캐릭터가 작아지는 것을 막는다.
/// </summary>
public class BattleCamera
{
    private const int EdgeBlocks = 1;
    private const int MinVisibleBlocks = 6;
    private const float SideMargin = 1.2f;  // 월드 단위
    private const float FollowSpeed = 5f;

    private readonly Camera camera;
    private bool isFirstUpdate = true;

    // 화면 흔들림: 매 프레임 지난 흔들림을 빼고 새 흔들림을 더한다 (위치 따라가기와 섞이지 않게)
    private Vector3 shakeOffset;
    private float shakeAmplitude;
    private float shakeRemain;
    private float shakeDuration;

    public BattleCamera(Camera camera)
    {
        this.camera = camera;
    }

    public void Update(BattleContext context)
    {
        if (camera == null || camera.orthographic is false || context == null)
            return;

        camera.transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;

        if (TryGetVisibleRange(context, out int minBlock, out int maxBlock) is false)
            return;

        if (TryGetBlockX(context, minBlock, out float minX) is false || TryGetBlockX(context, maxBlock, out float maxX) is false)
            return;

        float targetX = (minX + maxX) * 0.5f;
        float targetSize = ((maxX - minX) * 0.5f + SideMargin) / camera.aspect;

        float t = isFirstUpdate ? 1f : 1f - Mathf.Exp(-FollowSpeed * Time.unscaledDeltaTime);
        isFirstUpdate = false;

        var position = camera.transform.position;
        position.x = Mathf.Lerp(position.x, targetX, t);
        camera.transform.position = position;
        camera.orthographicSize = Mathf.Lerp(camera.orthographicSize, targetSize, t);

        UpdateShake();
    }

    /// <summary>화면을 흔든다. 이미 흔들리는 중이면 더 센 쪽을 쓴다. amplitude는 월드 단위.</summary>
    public void Shake(float amplitude, float duration)
    {
        float current = shakeRemain > 0f ? shakeAmplitude * shakeRemain / shakeDuration : 0f;
        if (amplitude < current)
            return;

        shakeAmplitude = amplitude;
        shakeDuration = duration;
        shakeRemain = duration;
    }

    private void UpdateShake()
    {
        if (shakeRemain <= 0f)
            return;

        shakeRemain -= Time.unscaledDeltaTime;
        float strength = shakeAmplitude * Mathf.Clamp01(shakeRemain / shakeDuration);
        shakeOffset = (Vector3)(Random.insideUnitCircle * strength);
        camera.transform.position += shakeOffset;
    }

    private static bool TryGetVisibleRange(BattleContext context, out int minBlock, out int maxBlock)
    {
        minBlock = int.MaxValue;
        maxBlock = int.MinValue;

        foreach (var team in new[] { Team.Player, Team.Enemy })
        {
            foreach (var entity in context.GetMembers(team))
            {
                if (entity == null || entity.IsDead)
                    continue;

                minBlock = Mathf.Min(minBlock, entity.BlockIndex);
                maxBlock = Mathf.Max(maxBlock, entity.BlockIndex);
            }
        }

        if (minBlock > maxBlock)
            return false;

        minBlock -= EdgeBlocks;
        maxBlock += EdgeBlocks;

        // 너무 좁으면 양쪽으로 넓혀서 최소 칸 수를 보장
        int lack = MinVisibleBlocks - (maxBlock - minBlock + 1);
        if (lack > 0)
        {
            minBlock -= lack / 2;
            maxBlock += lack - lack / 2;
        }

        return true;
    }

    /// <summary>블럭의 월드 X. 발판이 없는 블럭(맵 밖 여유 칸)은 블럭 간격으로 이어서 계산한다.</summary>
    private static bool TryGetBlockX(BattleContext context, int block, out float x)
    {
        if (context.TryGetBlockPosition(block, out var position))
        {
            x = position.x;
            return true;
        }

        for (int offset = 1; offset <= 20; offset++)
        {
            foreach (int known in new[] { block - offset, block + offset })
            {
                if (context.TryGetBlockPosition(known, out var a) is false)
                    continue;

                int neighbor = known < block ? known - 1 : known + 1;
                if (context.TryGetBlockPosition(neighbor, out var b) is false)
                    continue;

                float spacing = Mathf.Abs(a.x - b.x);
                x = a.x + (block - known) * spacing;
                return true;
            }
        }

        x = 0f;
        return false;
    }
}
