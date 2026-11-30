using System.Collections.Generic;
using UnityEngine;

public enum Team
{
    Player,
    Enemy,
}

/// <summary>
/// 한 전투의 전장 정보: 참여한 엔티티 목록과 칸 위치. Stage가 채우고, 타게팅·이동이 여기서 찾는다.
/// 전장은 가로 블럭(BlockIndex) × 세로 줄(Lane). 줄 0 = 맨 아래, LaneCount-1 = 맨 위.
/// 블럭 위치는 가운데 줄 기준으로 저장하고, 다른 줄은 LaneSpacing만큼 위아래로 옮긴다.
/// </summary>
public class BattleContext
{
    private readonly List<EntityBaseFSM> players = new();
    private readonly List<EntityBaseFSM> enemies = new();
    private readonly Dictionary<int, Vector3> blockPositions = new();

    public int LaneCount { get; private set; } = 1;
    public float LaneSpacing { get; private set; } = 2f;
    public int MiddleLane => LaneCount / 2;

    /// <summary>바라보는 방향. 플레이어는 +X(오른쪽), 몬스터는 -X(왼쪽)를 본다.</summary>
    public static int GetForward(Team team) => team == Team.Player ? 1 : -1;

    public void SetLanes(int laneCount, float laneSpacing)
    {
        LaneCount = Mathf.Max(1, laneCount);
        LaneSpacing = laneSpacing;
    }

    /// <summary>가운데 줄 기준 블럭 위치</summary>
    public void SetBlock(int blockIndex, Vector3 worldPosition) => blockPositions[blockIndex] = worldPosition;

    public bool TryGetBlockPosition(int blockIndex, out Vector3 worldPosition) => blockPositions.TryGetValue(blockIndex, out worldPosition);

    /// <summary>블럭·줄의 월드 위치</summary>
    public bool TryGetCellPosition(int blockIndex, int lane, out Vector3 worldPosition)
    {
        if (blockPositions.TryGetValue(blockIndex, out worldPosition) is false)
            return false;

        worldPosition += Vector3.up * GetLaneOffset(lane);
        return true;
    }

    public float GetLaneOffset(int lane) => (lane - MiddleLane) * LaneSpacing;

    public bool IsValidBlock(int blockIndex) => blockPositions.ContainsKey(blockIndex);

    public bool IsValidLane(int lane) => lane >= 0 && lane < LaneCount;

    /// <summary>살아 있는 엔티티가 서 있는 칸인가</summary>
    public bool IsOccupied(int blockIndex, int lane)
    {
        return FindAliveAt(players, blockIndex, lane) != null || FindAliveAt(enemies, blockIndex, lane) != null;
    }

    /// <summary>존재하고 비어 있어서 들어갈 수 있는 칸인가</summary>
    public bool IsWalkable(int blockIndex, int lane) => IsValidBlock(blockIndex) && IsValidLane(lane) && IsOccupied(blockIndex, lane) is false;

    public IReadOnlyList<EntityBaseFSM> GetMembers(Team team) => GetList(team);

    public IReadOnlyList<EntityBaseFSM> GetOpponents(Team team) => GetList(GetOpponentTeam(team));

    public static Team GetOpponentTeam(Team team) => team == Team.Player ? Team.Enemy : Team.Player;

    public void Add(EntityBaseFSM entity)
    {
        if (entity == null)
            return;

        var list = GetList(entity.Team);
        if (list.Contains(entity) is false)
            list.Add(entity);
    }

    public void Remove(EntityBaseFSM entity)
    {
        if (entity == null)
            return;

        players.Remove(entity);
        enemies.Remove(entity);
    }

    public bool IsAllDead(Team team)
    {
        foreach (var entity in GetList(team))
        {
            if (entity != null && entity.IsDead is false)
                return false;
        }

        return true;
    }

    public void Clear()
    {
        players.Clear();
        enemies.Clear();
        blockPositions.Clear();
    }

    private List<EntityBaseFSM> GetList(Team team) => team == Team.Player ? players : enemies;

    private static EntityBaseFSM FindAliveAt(List<EntityBaseFSM> list, int blockIndex, int lane)
    {
        foreach (var entity in list)
        {
            if (entity != null && entity.IsDead is false && entity.BlockIndex == blockIndex && entity.Lane == lane)
                return entity;
        }

        return null;
    }
}
