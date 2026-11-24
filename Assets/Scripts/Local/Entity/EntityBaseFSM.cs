using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public enum EntityState
{
    None,
    Idle,       // 쓸 수 있는 스킬을 기다리는 중
    Attack,     // 스킬 실행 중
    Dead,
}

public class EntityBaseFSM : MonoBehaviour
{
    private EntityData entityData = null;
    private EntityStats stats = null;
    private StatusEffectController statusEffect = null;
    private BattleContext context = null;

    private Skill normalSkill = null;
    private readonly List<Skill> activeSkillList = new();
    private readonly List<Skill> passiveSkillList = new();
    private Skill runningSkill = null;

    private EntityState state = EntityState.None;

    public EntityData EntityData => entityData;
    public EntityStats Stats => stats;
    public StatusEffectController StatusEffect => statusEffect;
    public BattleContext Context => context;
    public Team Team { get; private set; }
    public int BlockIndex { get; private set; }
    public EntityState State => state;
    public bool IsDead => state == EntityState.Dead;
    public CancellationToken DestroyCancellationToken => destroyCancellationToken;
    public string DisplayName => entityData != null ? $"{entityData.Name}[{BlockIndex}]" : name;

    public event Action<EntityBaseFSM> OnDead;

    /// <summary>
    /// 스탯과 스킬을 만든다. 전투는 StartBattle을 호출해야 시작된다.
    /// </summary>
    public void Initialize(EntityData data, Team team)
    {
        entityData = data;
        Team = team;

        stats = new EntityStats(data.BaseStat);
        statusEffect = new StatusEffectController(stats);
        CreateSkills(data.SkillIdList);

        state = EntityState.Idle;
    }

    public void SetBlockIndex(int blockIndex)
    {
        BlockIndex = blockIndex;
    }

    /// <summary>
    /// 모든 엔티티가 배치된 뒤 Stage가 호출한다.
    /// 패시브를 발동하고, 패시브로 늘어난 MaxHP까지 HP를 채운 뒤 Update에서 싸우기 시작한다.
    /// </summary>
    public void StartBattle(BattleContext battleContext)
    {
        if (IsDead)
            return;

        context = battleContext;

        foreach (var passive in passiveSkillList)
            passive.Fire();

        stats.FillHP();
    }

    private void Update()
    {
        if (context == null || IsDead)
            return;

        float deltaTime = Time.deltaTime;
        statusEffect.Tick(deltaTime);

        normalSkill?.Tick(deltaTime);
        foreach (var skill in activeSkillList)
            skill.Tick(deltaTime);

        if (runningSkill != null)
        {
            if (runningSkill.IsRunning)
                return;

            runningSkill = null;
            state = EntityState.Idle;
        }

        var nextSkill = SelectSkill();
        if (nextSkill == null)
            return;

        runningSkill = nextSkill;
        state = EntityState.Attack;
        nextSkill.Fire();
    }

    /// <summary>액티브 스킬(EntitySkill.csv 순서)을 먼저 보고, 쓸 게 없으면 평타.</summary>
    private Skill SelectSkill()
    {
        foreach (var skill in activeSkillList)
        {
            if (skill.IsReady && skill.CanUse())
                return skill;
        }

        if (normalSkill != null && normalSkill.IsReady && normalSkill.CanUse())
            return normalSkill;

        return null;
    }

    /// <summary>DamageFormula로 계산이 끝난 피해를 받는다.</summary>
    public void ApplyDamage(DamageResult result, EntityBaseFSM attacker)
    {
        if (IsDead)
            return;

        var attackerName = attacker != null ? attacker.DisplayName : "?";
        if (result.IsMiss)
        {
            Debug.Log($"[Battle] {attackerName} → {DisplayName}: Miss");
            return;
        }

        stats.TakeDamage(result.Damage);
        Debug.Log($"[Battle] {attackerName} → {DisplayName}: {result.Damage}{(result.IsCritical ? " (Crit)" : string.Empty)}  HP {stats.CurrentHP}/{stats.MaxHP}");

        if (stats.IsDead)
            Die();
    }

    private void Die()
    {
        if (IsDead)
            return;

        state = EntityState.Dead;
        runningSkill = null;
        statusEffect.Clear();

        Debug.Log($"[Battle] {DisplayName} dead");
        OnDead?.Invoke(this);

        // @Todo: 사망 연출. 지금은 바로 숨긴다. (해제는 Stage가 한다)
        gameObject.SetActive(false);
    }

    private void CreateSkills(List<int> skillIdList)
    {
        normalSkill = null;
        activeSkillList.Clear();
        passiveSkillList.Clear();
        runningSkill = null;

        foreach (var skillId in skillIdList)
        {
            if (GameManager.Instance.Table.TryGetSkill(skillId, out var skillData) is false)
            {
                Debug.LogError($"SkillData is null. EntityId={entityData.Id}, SkillId={skillId}");
                continue;
            }

            var skill = new Skill(skillData, this);
            switch (skillData.SkillType)
            {
                case SkillType.Normal:
                    if (normalSkill != null)
                        Debug.LogWarning($"Entity {entityData.Id} has multiple Normal skills. SkillId {skillId} replaces {normalSkill.Data.Id}.");
                    normalSkill = skill;
                    break;
                case SkillType.Active:
                    activeSkillList.Add(skill);
                    break;
                case SkillType.Passive:
                    passiveSkillList.Add(skill);
                    break;
            }
        }
    }

    private void OnDestroy()
    {
        OnDead = null;
    }
}
