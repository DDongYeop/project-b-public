using System.Collections.Generic;
using UnityEngine;

public enum Team
{
    Player,
    Enemy,
}

/// <summary>
/// 한 전투의 전장 정보: 참여한 엔티티 목록과 블럭(발판) 위치. Stage가 채우고, 타게팅·이동이 여기서 찾는다.
/// </summary>
public class BattleContext
{
    private readonly List<EntityBaseFSM> players = new();
    private readonly List<EntityBaseFSM> enemies = new();
    private readonly Dictionary<int, Vector3> blockPositions = new();

    /// <summary>바라보는 방향. 플레이어는 +X(오른쪽), 몬스터는 -X(왼쪽)를 본다.</summary>
    public static int GetForward(Team team) => team == Team.Player ? 1 : -1;

    public void SetBlock(int blockIndex, Vector3 worldPosition) => blockPositions[blockIndex] = worldPosition;

    public bool TryGetBlockPosition(int blockIndex, out Vector3 worldPosition) => blockPositions.TryGetValue(blockIndex, out worldPosition);

    public bool IsValidBlock(int blockIndex) => blockPositions.ContainsKey(blockIndex);

    /// <summary>살아 있는 엔티티가 서 있는 블럭인가</summary>
    public bool IsOccupied(int blockIndex)
    {
        return FindAliveAt(players, blockIndex) != null || FindAliveAt(enemies, blockIndex) != null;
    }

    /// <summary>존재하고 비어 있어서 들어갈 수 있는 블럭인가</summary>
    public bool IsWalkable(int blockIndex) => IsValidBlock(blockIndex) && IsOccupied(blockIndex) is false;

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

    private static EntityBaseFSM FindAliveAt(List<EntityBaseFSM> list, int blockIndex)
    {
        foreach (var entity in list)
        {
            if (entity != null && entity.IsDead is false && entity.BlockIndex == blockIndex)
                return entity;
        }

        return null;
    }
}
