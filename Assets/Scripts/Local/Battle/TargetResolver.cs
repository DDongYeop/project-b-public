using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대상 선정. ① Target으로 기준 대상 1명을 고르고 → ② 사거리(range) 밖이면 빗나감 → ③ Area 안에 있는 기준 대상의 같은 편을 함께 고른다.
/// 줄(위아래): 단일 대상(Front/Back/Random)은 같은 줄의 적만 노린다 → 줄을 바꾸면 공격을 피할 수 있다.
/// Area는 가로·세로 모두 적용된다 (Area 1 = 주변 8칸). AllEnemy는 줄과 상관없이 전부.
/// </summary>
public static class TargetResolver
{
    /// <summary>가로 거리(블럭 수)</summary>
    public static int GetDistance(EntityBaseFSM a, EntityBaseFSM b) => Mathf.Abs(a.BlockIndex - b.BlockIndex);

    public static int GetLaneDistance(EntityBaseFSM a, EntityBaseFSM b) => Mathf.Abs(a.Lane - b.Lane);

    /// <summary>가장 가까운 살아 있는 적과 그 가로 거리</summary>
    /// <param name="sameLaneOnly">true면 같은 줄의 적만 본다 (공격 판정). false면 줄 무시 (추적용)</param>
    public static bool TryGetNearestEnemy(EntityBaseFSM caster, out EntityBaseFSM nearest, out int distance, bool sameLaneOnly = true)
    {
        nearest = FindByDistance(caster, GetOpponents(caster), findNearest: true, sameLaneOnly);
        distance = nearest != null ? GetDistance(caster, nearest) : int.MaxValue;
        return nearest != null;
    }

    /// <param name="range">스킬 사거리(블럭 수). 적 기준 대상이 이보다 멀면 아무도 맞지 않는다. 0이면 제한 없음.</param>
    /// <param name="result">결과를 담을 리스트. 먼저 비운다.</param>
    public static void Resolve(EntityBaseFSM caster, SkillTargetType targetType, int area, int range, List<EntityBaseFSM> result)
    {
        result.Clear();
        if (caster == null || caster.Context == null)
            return;

        var opponents = GetOpponents(caster);
        EntityBaseFSM primary = null;

        switch (targetType)
        {
            case SkillTargetType.Self:
                primary = caster;
                break;
            case SkillTargetType.FrontEnemy:
                primary = FindByDistance(caster, opponents, findNearest: true, sameLaneOnly: true);
                break;
            case SkillTargetType.BackEnemy:
                primary = FindByDistance(caster, opponents, findNearest: false, sameLaneOnly: true);
                break;
            case SkillTargetType.RandomEnemy:
                primary = FindRandom(caster, opponents);
                break;
            case SkillTargetType.AllEnemy:
                AddAlive(opponents, result);
                return;
        }

        if (primary == null)
            return;

        if (range > 0 && primary != caster && GetDistance(caster, primary) > range)
            return;

        if (area <= 0)
        {
            result.Add(primary);
            return;
        }

        foreach (var member in caster.Context.GetMembers(primary.Team))
        {
            if (IsAlive(member) && GetDistance(primary, member) <= area && GetLaneDistance(primary, member) <= area)
                result.Add(member);
        }
    }

    private static IReadOnlyList<EntityBaseFSM> GetOpponents(EntityBaseFSM caster)
    {
        if (caster == null || caster.Context == null)
            return System.Array.Empty<EntityBaseFSM>();

        return caster.Context.GetOpponents(caster.Team);
    }

    private static EntityBaseFSM FindByDistance(EntityBaseFSM caster, IReadOnlyList<EntityBaseFSM> candidates, bool findNearest, bool sameLaneOnly)
    {
        EntityBaseFSM found = null;
        int foundDistance = 0;

        foreach (var candidate in candidates)
        {
            if (IsAlive(candidate) is false || (sameLaneOnly && candidate.Lane != caster.Lane))
                continue;

            // 줄이 다르면 줄 차이도 거리에 더해서 가까운 줄을 먼저 본다 (추적용)
            int distance = GetDistance(caster, candidate) + GetLaneDistance(caster, candidate);
            bool isBetter = findNearest ? distance < foundDistance : distance > foundDistance;
            if (found == null || isBetter)
            {
                found = candidate;
                foundDistance = distance;
            }
        }

        return found;
    }

    private static EntityBaseFSM FindRandom(EntityBaseFSM caster, IReadOnlyList<EntityBaseFSM> candidates)
    {
        int aliveCount = 0;
        foreach (var candidate in candidates)
        {
            if (IsAlive(candidate) && candidate.Lane == caster.Lane)
                aliveCount++;
        }

        if (aliveCount == 0)
            return null;

        int pick = Random.Range(0, aliveCount);
        foreach (var candidate in candidates)
        {
            if (IsAlive(candidate) is false || candidate.Lane != caster.Lane)
                continue;

            if (pick == 0)
                return candidate;

            pick--;
        }

        return null;
    }

    private static void AddAlive(IReadOnlyList<EntityBaseFSM> candidates, List<EntityBaseFSM> result)
    {
        foreach (var candidate in candidates)
        {
            if (IsAlive(candidate))
                result.Add(candidate);
        }
    }

    private static bool IsAlive(EntityBaseFSM entity) => entity != null && entity.IsDead is false;
}
