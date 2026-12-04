using System;

/// <summary>
/// 전투 중 일어난 일을 알리는 이벤트 모음. 판정 코드는 알리기만 하고, 연출(BattleFeedback)이 듣고 보여준다.
/// 전투 규칙에는 영향을 주지 않는다.
/// </summary>
public static class BattleEvents
{
    /// <summary>피해 판정 (빗나감 포함). attacker는 없을 수 있다.</summary>
    public static event Action<EntityBaseFSM, EntityBaseFSM, DamageResult> Damaged;

    /// <summary>회피 자세로 공격을 피했다 (target, 회피 종류)</summary>
    public static event Action<EntityBaseFSM, EvadeType> Evaded;

    /// <summary>실제로 회복된 양 (0이면 알리지 않는다)</summary>
    public static event Action<EntityBaseFSM, float> Healed;

    /// <summary>무적 치트로 피해를 무시했다</summary>
    public static event Action<EntityBaseFSM> Blocked;

    public static event Action<EntityBaseFSM> Died;

    public static void RaiseDamaged(EntityBaseFSM target, EntityBaseFSM attacker, DamageResult result) => Damaged?.Invoke(target, attacker, result);
    public static void RaiseEvaded(EntityBaseFSM target, EvadeType evade) => Evaded?.Invoke(target, evade);
    public static void RaiseBlocked(EntityBaseFSM target) => Blocked?.Invoke(target);
    public static void RaiseDied(EntityBaseFSM target) => Died?.Invoke(target);

    public static void RaiseHealed(EntityBaseFSM target, float amount)
    {
        if (amount > 0f)
            Healed?.Invoke(target, amount);
    }
}
