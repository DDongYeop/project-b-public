using UnityEngine;

/// <summary>
/// 엔티티 프리팹 안의 SPUM 유닛을 다룬다: 바라보는 방향, 상태 애니메이션(대기·이동·공격·피격·사망).
/// SPUM 유닛이 없는 프리팹이면 아무것도 하지 않는다.
/// </summary>
public class EntityAnimator
{
    private readonly SPUM_Prefabs spum;
    private readonly bool isReady;

    public Transform VisualRoot => spum != null ? spum.transform : null;

    public EntityAnimator(GameObject owner)
    {
        spum = owner.GetComponentInChildren<SPUM_Prefabs>(true);
        if (spum == null || spum._anim == null)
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
}
