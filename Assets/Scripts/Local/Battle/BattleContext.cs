using System.Collections.Generic;

public enum Team
{
    Player,
    Enemy,
}

/// <summary>
/// 한 전투에 참여한 엔티티 목록. Stage가 채우고, 타게팅이 여기서 대상을 찾는다.
/// </summary>
public class BattleContext
{
    private readonly List<EntityBaseFSM> players = new();
    private readonly List<EntityBaseFSM> enemies = new();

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
    }

    private List<EntityBaseFSM> GetList(Team team) => team == Team.Player ? players : enemies;
}
