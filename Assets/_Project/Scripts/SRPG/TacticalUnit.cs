using System;
using System.Collections.Generic;
using UnityEngine;

// 5x5 전장 위에 배치되는 유닛 1체의 런타임 상태 (HP, 실드, 스탯, 좌표, 쿨타임, 상태이상)
public class TacticalUnit
{
    private static int nextRuntimeId = 1;

    public int RuntimeId;
    public UnitData Data;
    public string UnitName;
    public string ClassName;
    public TeamSide Team;
    public int SpawnOrder;

    public int MaxHp;
    public int CurrentHp;
    public int Shield;
    public int Attack;
    public int Defense;
    public int Speed;
    public int MoveRange;
    public int AttackRange;

    public Vector2Int Position;
    public Vector2Int TurnStartPosition;
    public bool HasMovedThisTurn;
    public bool HasActedThisTurn;

    public StatusContainer Status;
    public List<SkillData> Skills;

    private Dictionary<string, int> skillCooldowns = new Dictionary<string, int>();

    // UI 바인딩용 단방향 이벤트
    public event Action<TacticalUnit> OnStatsChanged;
    public event Action<TacticalUnit, int, bool> OnDamaged;   // (unit, actualHpDamage, ignoredShield)
    public event Action<TacticalUnit, int> OnHealed;          // (unit, actualHealed)
    public event Action<TacticalUnit> OnDied;

    public TacticalUnit(UnitData data, Vector2Int startPos, int spawnOrder = 0)
    {
        if (data == null) throw new ArgumentNullException("data");

        RuntimeId = nextRuntimeId;
        nextRuntimeId++;

        Data = data;
        UnitName = string.IsNullOrEmpty(data.UnitName) ? "Unit" : data.UnitName;
        ClassName = string.IsNullOrEmpty(data.ClassName) ? "" : data.ClassName;
        Team = data.Team;
        SpawnOrder = spawnOrder;

        MaxHp = Mathf.Max(1, data.MaxHp);
        CurrentHp = MaxHp;
        Shield = 0;
        Attack = Mathf.Max(1, data.Attack);
        Defense = Mathf.Max(0, data.Defense);
        Speed = Mathf.Max(1, data.Speed);
        MoveRange = Mathf.Max(1, data.MoveRange);
        AttackRange = Mathf.Max(1, data.AttackRange);

        Position = startPos;
        TurnStartPosition = startPos;
        HasMovedThisTurn = false;
        HasActedThisTurn = false;

        Status = new StatusContainer();
        Skills = data.Skills != null ? new List<SkillData>(data.Skills) : new List<SkillData>();
    }

    public bool IsDead()
    {
        return CurrentHp <= 0;
    }

    // 내 턴이 시작될 때 시작 좌표 및 이동/행동 플래그 초기화
    public void BeginTurn()
    {
        TurnStartPosition = Position;
        HasMovedThisTurn = false;
        HasActedThisTurn = false;
        NotifyStatsChanged();
    }

    // 피해 적용 (ignoreShield가 false면 실드 먼저 흡수)
    public int TakeDamage(int amount, bool ignoreShield = false)
    {
        if (IsDead() || amount <= 0) return 0;

        int remaining = amount;
        if (!ignoreShield && Shield > 0)
        {
            int absorbed = Mathf.Min(Shield, remaining);
            Shield -= absorbed;
            remaining -= absorbed;
        }

        int actualHpDamage = 0;
        if (remaining > 0)
        {
            int prevHp = CurrentHp;
            CurrentHp = Mathf.Max(0, CurrentHp - remaining);
            actualHpDamage = prevHp - CurrentHp;
        }

        NotifyStatsChanged();
        if (OnDamaged != null) OnDamaged.Invoke(this, actualHpDamage, ignoreShield);

        if (IsDead() && OnDied != null)
        {
            OnDied.Invoke(this);
        }

        return actualHpDamage;
    }

    public void GainShield(int amount)
    {
        if (IsDead() || amount <= 0) return;
        Shield += amount;
        NotifyStatsChanged();
    }

    public int Heal(int amount)
    {
        if (IsDead() || amount <= 0) return 0;

        int prevHp = CurrentHp;
        CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        int actualHealed = CurrentHp - prevHp;

        if (actualHealed > 0)
        {
            NotifyStatsChanged();
            if (OnHealed != null) OnHealed.Invoke(this, actualHealed);
        }
        return actualHealed;
    }

    // 스킬 쿨타임 조회/설정/감소
    public int GetSkillCooldown(SkillData skill)
    {
        if (skill == null || string.IsNullOrEmpty(skill.SkillId)) return 0;
        int cd;
        if (skillCooldowns.TryGetValue(skill.SkillId, out cd))
        {
            return cd;
        }
        return 0;
    }

    public bool IsSkillReady(SkillData skill)
    {
        return skill != null && GetSkillCooldown(skill) <= 0;
    }

    public void StartSkillCooldown(SkillData skill)
    {
        if (skill == null || string.IsNullOrEmpty(skill.SkillId) || skill.CooldownTurns <= 0) return;
        skillCooldowns[skill.SkillId] = skill.CooldownTurns;
    }

    // 턴 종료 시 쿨타임 1 감소 + 상태이상(Virus/Exposed/Weak) 처리
    public int EndTurnAndProcessStatuses()
    {
        if (IsDead()) return 0;

        List<string> keys = new List<string>(skillCooldowns.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string k = keys[i];
            int next = skillCooldowns[k] - 1;
            if (next <= 0) skillCooldowns.Remove(k);
            else skillCooldowns[k] = next;
        }

        int virusDamage = Status.ProcessTurnEnd();
        int actualDamage = 0;
        if (virusDamage > 0)
        {
            actualDamage = TakeDamage(virusDamage, true);
        }
        else
        {
            NotifyStatsChanged();
        }

        return actualDamage;
    }

    private void NotifyStatsChanged()
    {
        if (OnStatsChanged != null)
        {
            OnStatsChanged.Invoke(this);
        }
    }
}
