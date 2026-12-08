using System;
using System.Collections.Generic;
using UnityEngine;

// 5x5 타일 그리드 + SPD 순 개별 턴제 SRPG 전투 규칙을 총괄하는 순수 C# 엔진
public class TacticalBattleManager
{
    public SrpgBattleState State;
    public SrpgGridMap Map;
    public List<TacticalUnit> AllUnits;
    public TurnOrderQueue TurnQueue;

    // UI 바인딩용 단방향 이벤트
    public event Action<SrpgBattleState> OnBattleStateChanged;
    public event Action<TacticalUnit> OnActiveUnitChanged;
    public event Action<TacticalUnit, Vector2Int, Vector2Int> OnUnitMoved;
    public event Action<string> OnBattleLog;

    public TacticalBattleManager()
    {
        State = SrpgBattleState.NotStarted;
        AllUnits = new List<TacticalUnit>();
        TurnQueue = new TurnOrderQueue();
    }

    // 전투 시작: 맵에 유닛 배치 → SPD 턴 큐 초기화 → 첫 유닛 턴 개시
    public void StartBattle(SrpgGridMap gridMap, List<TacticalUnit> units)
    {
        Map = gridMap != null ? gridMap : new SrpgGridMap(5, 5);
        AllUnits = units != null ? new List<TacticalUnit>(units) : new List<TacticalUnit>();

        for (int i = 0; i < AllUnits.Count; i++)
        {
            TacticalUnit u = AllUnits[i];
            if (u != null && !u.IsDead())
            {
                Map.PlaceUnit(u, u.Position);
            }
        }

        TurnQueue.Initialize(AllUnits);
        if (CheckBattleEnd()) return;

        StartNextUnitTurn();
    }

    public TacticalUnit GetActiveUnit()
    {
        return TurnQueue.GetCurrentUnit();
    }

    public List<TacticalUnit> GetUpcomingTurnOrder(int count = 6)
    {
        return TurnQueue.GetUpcomingOrder(count);
    }

    public List<TacticalUnit> GetUnitsByTeam(TeamSide team)
    {
        List<TacticalUnit> list = new List<TacticalUnit>();
        for (int i = 0; i < AllUnits.Count; i++)
        {
            if (AllUnits[i] != null && AllUnits[i].Team == team)
            {
                list.Add(AllUnits[i]);
            }
        }
        return list;
    }

    // 현재 턴 유닛이 이동 가능한 타일 목록
    public List<Vector2Int> GetMoveableTiles()
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasMovedThisTurn)
        {
            return new List<Vector2Int>();
        }
        return Map.GetReachableTiles(active);
    }

    // 현재 턴 유닛의 기본 공격 사거리 내 타일 목록
    public List<Vector2Int> GetBasicAttackTiles()
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasActedThisTurn)
        {
            return new List<Vector2Int>();
        }
        return Map.GetTilesInRange(active.Position, 1, active.AttackRange);
    }

    // 현재 턴 유닛의 특정 스킬 사거리 내 타일 목록
    public List<Vector2Int> GetSkillTargetTiles(SkillData skill)
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasActedThisTurn || skill == null || !active.IsSkillReady(skill))
        {
            return new List<Vector2Int>();
        }
        if (skill.TargetType == SkillTargetType.Self)
        {
            return new List<Vector2Int> { active.Position };
        }
        return Map.GetTilesInRange(active.Position, skill.MinRange, skill.MaxRange);
    }

    // 현재 턴 유닛 이동 실행
    public bool TryMoveActiveUnit(Vector2Int dest)
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasMovedThisTurn) return false;

        List<Vector2Int> reachable = Map.GetReachableTiles(active);
        if (!reachable.Contains(dest)) return false;

        Vector2Int from = active.Position;
        if (!Map.MoveUnit(active, dest)) return false;

        active.HasMovedThisTurn = true;
        if (OnUnitMoved != null) OnUnitMoved.Invoke(active, from, dest);
        Log(active.UnitName + " 이동 (" + dest.x + ", " + dest.y + ")");
        return true;
    }

    // 이동 액션만 완료하고 아직 공격/스킬을 쓰지 않은 상태인지 판정 (이동 되돌리기 가능 여부)
    public bool CanUndoMove()
    {
        if (State != SrpgBattleState.WaitingForAllyInput) return false;
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead()) return false;
        if (!active.HasMovedThisTurn || active.HasActedThisTurn) return false;
        return active.Position != active.TurnStartPosition;
    }

    // 현재 턴 유닛의 이동을 턴 시작 위치로 되돌림 (공격·스킬 실행 후에는 불가)
    public bool TryUndoMoveActiveUnit()
    {
        if (!CanUndoMove()) return false;

        TacticalUnit active = GetActiveUnit();
        Vector2Int from = active.Position;
        Vector2Int origin = active.TurnStartPosition;

        if (!Map.MoveUnit(active, origin)) return false;

        active.HasMovedThisTurn = false;
        if (OnUnitMoved != null) OnUnitMoved.Invoke(active, from, origin);
        Log(active.UnitName + " 이동 취소 (" + origin.x + ", " + origin.y + ")");
        return true;
    }

    // 현재 턴 유닛 기본 공격 실행
    public bool TryBasicAttack(Vector2Int targetTile)
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasActedThisTurn) return false;

        int dist = SrpgGridMap.GetManhattanDistance(active.Position, targetTile);
        if (dist < 1 || dist > active.AttackRange) return false;

        TacticalUnit defender = Map.GetUnitAt(targetTile);
        if (defender == null || defender.IsDead() || defender.Team == active.Team) return false;

        int damage = CalculateDamage(active, defender, active.Attack);
        defender.TakeDamage(damage, false);
        active.HasActedThisTurn = true;

        Log(active.UnitName + " → " + defender.UnitName + " 기본 공격 (" + damage + ")");

        if (defender.IsDead())
        {
            Map.RemoveUnit(defender);
        }

        CheckBattleEnd();
        return true;
    }

    // 현재 턴 유닛 스킬 실행 (단일 / 십자 광역 / 회복 / 실드 / 버프·디버프)
    public bool TryUseSkill(SkillData skill, Vector2Int targetTile)
    {
        TacticalUnit active = GetActiveUnit();
        if (active == null || active.IsDead() || active.HasActedThisTurn || skill == null) return false;
        if (!active.IsSkillReady(skill)) return false;

        int dist = SrpgGridMap.GetManhattanDistance(active.Position, targetTile);
        if (skill.TargetType == SkillTargetType.Self)
        {
            targetTile = active.Position;
        }
        else if (dist < skill.MinRange || dist > skill.MaxRange)
        {
            return false;
        }

        List<TacticalUnit> targets = CollectSkillTargets(active, skill, targetTile);
        if (targets.Count == 0) return false;

        for (int i = 0; i < targets.Count; i++)
        {
            ApplySkillEffect(active, targets[i], skill);
            if (targets[i].IsDead())
            {
                Map.RemoveUnit(targets[i]);
            }
        }

        active.StartSkillCooldown(skill);
        active.HasActedThisTurn = true;
        Log(active.UnitName + " 스킬 [" + skill.SkillName + "] 사용");

        CheckBattleEnd();
        return true;
    }

    // 현재 턴 유닛 행동 종료 → 턴 종료 상태이상/쿨타임 처리 → 다음 SPD 유닛으로 전환
    public void EndActiveUnitTurn()
    {
        if (State == SrpgBattleState.Victory || State == SrpgBattleState.Defeat) return;

        TacticalUnit active = GetActiveUnit();
        if (active != null && !active.IsDead())
        {
            active.EndTurnAndProcessStatuses();
            if (active.IsDead())
            {
                Map.RemoveUnit(active);
            }
        }

        if (CheckBattleEnd()) return;
        StartNextUnitTurn();
    }

    // 적 턴 1회 실행 (AI 판단 → 이동 → 공격 → 턴 종료)
    public void ExecuteEnemyTurnStep()
    {
        if (State != SrpgBattleState.EnemyTurn) return;

        TacticalUnit enemy = GetActiveUnit();
        if (enemy == null || enemy.IsDead() || enemy.Team != TeamSide.Enemy)
        {
            EndActiveUnitTurn();
            return;
        }

        EnemyAiDecision decision = SrpgEnemyAI.DecideAction(Map, enemy, AllUnits);

        if (decision.MoveDestination != enemy.Position)
        {
            TryMoveActiveUnit(decision.MoveDestination);
        }

        if (decision.HasAttackTarget && State == SrpgBattleState.EnemyTurn)
        {
            TryBasicAttack(decision.AttackTargetTile);
        }

        if (State != SrpgBattleState.Victory && State != SrpgBattleState.Defeat)
        {
            EndActiveUnitTurn();
        }
    }

    // 대미지 공식: (공격력 + Overclock) * Weak/Exposed 보정 - (방어력 + 엄폐 보너스), 최소 1
    public int CalculateDamage(TacticalUnit attacker, TacticalUnit defender, int basePower)
    {
        int outgoing = attacker.Status.ModifyOutgoingAttackDamage(basePower);
        int incoming = defender.Status.ModifyIncomingAttackDamage(outgoing);
        int totalDef = defender.Defense + Map.GetDefenseBonusAt(defender.Position);
        return Mathf.Max(1, incoming - totalDef);
    }

    private List<TacticalUnit> CollectSkillTargets(TacticalUnit caster, SkillData skill, Vector2Int center)
    {
        List<TacticalUnit> result = new List<TacticalUnit>();
        List<Vector2Int> areaTiles = Map.GetTilesInRange(center, 0, skill.AreaRadius);

        for (int i = 0; i < areaTiles.Count; i++)
        {
            TacticalUnit unit = Map.GetUnitAt(areaTiles[i]);
            if (unit == null || unit.IsDead()) continue;

            if (skill.TargetType == SkillTargetType.Enemy && unit.Team != caster.Team)
            {
                result.Add(unit);
            }
            else if (skill.TargetType == SkillTargetType.Ally && unit.Team == caster.Team)
            {
                result.Add(unit);
            }
            else if (skill.TargetType == SkillTargetType.Self && unit == caster)
            {
                result.Add(unit);
            }
        }

        return result;
    }

    private void ApplySkillEffect(TacticalUnit caster, TacticalUnit target, SkillData skill)
    {
        switch (skill.EffectType)
        {
            case SkillEffectType.Damage:
                int dmg = CalculateDamage(caster, target, skill.Power);
                target.TakeDamage(dmg, false);
                break;
            case SkillEffectType.Heal:
                target.Heal(skill.Power);
                break;
            case SkillEffectType.GainShield:
                target.GainShield(skill.Power);
                break;
            case SkillEffectType.Buff:
            case SkillEffectType.Debuff:
                target.Status.AddStatus(skill.StatusType, skill.Power);
                break;
        }
    }

    private void StartNextUnitTurn()
    {
        TacticalUnit next = TurnQueue.AdvanceToNextAliveUnit();
        if (next == null)
        {
            CheckBattleEnd();
            return;
        }

        next.BeginTurn();

        SrpgBattleState nextState = next.Team == TeamSide.Ally
            ? SrpgBattleState.WaitingForAllyInput
            : SrpgBattleState.EnemyTurn;

        State = nextState;
        if (OnActiveUnitChanged != null) OnActiveUnitChanged.Invoke(next);
        if (OnBattleStateChanged != null) OnBattleStateChanged.Invoke(State);
    }

    private bool CheckBattleEnd()
    {
        if (State == SrpgBattleState.Victory || State == SrpgBattleState.Defeat) return true;

        bool anyAllyAlive = false;
        bool anyEnemyAlive = false;

        for (int i = 0; i < AllUnits.Count; i++)
        {
            TacticalUnit u = AllUnits[i];
            if (u == null || u.IsDead()) continue;
            if (u.Team == TeamSide.Ally) anyAllyAlive = true;
            else anyEnemyAlive = true;
        }

        if (!anyAllyAlive)
        {
            State = SrpgBattleState.Defeat;
            if (OnBattleStateChanged != null) OnBattleStateChanged.Invoke(State);
            return true;
        }

        if (!anyEnemyAlive)
        {
            State = SrpgBattleState.Victory;
            if (OnBattleStateChanged != null) OnBattleStateChanged.Invoke(State);
            return true;
        }

        return false;
    }

    private void Log(string message)
    {
        if (OnBattleLog != null)
        {
            OnBattleLog.Invoke(message);
        }
    }
}
