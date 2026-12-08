using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SrpgEngineTests
{
    private readonly List<Object> createdAssets = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < createdAssets.Count; i++)
        {
            if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
        }
        createdAssets.Clear();
    }

    private UnitData CreateUnitData(string id, string name, TeamSide team, int hp, int atk, int def, int spd, int mov, int rng, params SkillData[] skills)
    {
        UnitData u = ScriptableObject.CreateInstance<UnitData>();
        u.UnitId = id;
        u.UnitName = name;
        u.Team = team;
        u.MaxHp = hp;
        u.Attack = atk;
        u.Defense = def;
        u.Speed = spd;
        u.MoveRange = mov;
        u.AttackRange = rng;
        u.Skills = new List<SkillData>(skills);
        createdAssets.Add(u);
        return u;
    }

    private SkillData CreateSkill(string id, string name, SkillEffectType effect, SkillTargetType target, int power, int minR, int maxR, int radius, int cd)
    {
        SkillData s = ScriptableObject.CreateInstance<SkillData>();
        s.SkillId = id;
        s.SkillName = name;
        s.EffectType = effect;
        s.TargetType = target;
        s.Power = power;
        s.MinRange = minR;
        s.MaxRange = maxR;
        s.AreaRadius = radius;
        s.CooldownTurns = cd;
        createdAssets.Add(s);
        return s;
    }

    [Test]
    public void GridMap_BfsReachableTiles_RespectsObstaclesAndEnemyBlocking()
    {
        SrpgGridMap map = new SrpgGridMap(5, 5);
        map.SetTileType(new Vector2Int(1, 0), TileType.Obstacle);

        UnitData allyData = CreateUnitData("ally", "아군", TeamSide.Ally, 30, 10, 2, 10, 2, 1);
        UnitData enemyData = CreateUnitData("enemy", "적", TeamSide.Enemy, 30, 10, 2, 8, 2, 1);

        TacticalUnit ally = new TacticalUnit(allyData, new Vector2Int(0, 0), 0);
        TacticalUnit enemy = new TacticalUnit(enemyData, new Vector2Int(0, 1), 1);

        map.PlaceUnit(ally, ally.Position);
        map.PlaceUnit(enemy, enemy.Position);

        // (1,0)은 장애물, (0,1)은 적이 막고 있으므로 이동 가능한 칸 0개
        List<Vector2Int> reachable = map.GetReachableTiles(ally);
        Assert.AreEqual(0, reachable.Count);
    }

    [Test]
    public void TurnOrderQueue_OrdersBySpeedDescendingAndSkipsDeadUnits()
    {
        UnitData slowAlly = CreateUnitData("a1", "탱커", TeamSide.Ally, 50, 10, 4, 8, 2, 1);
        UnitData fastEnemy = CreateUnitData("e1", "드론", TeamSide.Enemy, 20, 8, 1, 15, 2, 2);
        UnitData midAlly = CreateUnitData("a2", "스나이퍼", TeamSide.Ally, 30, 14, 1, 12, 2, 3);

        TacticalUnit u1 = new TacticalUnit(slowAlly, new Vector2Int(0, 0), 0);
        TacticalUnit u2 = new TacticalUnit(fastEnemy, new Vector2Int(4, 0), 1);
        TacticalUnit u3 = new TacticalUnit(midAlly, new Vector2Int(0, 2), 2);

        SrpgGridMap map = new SrpgGridMap(5, 5);
        TacticalBattleManager battle = new TacticalBattleManager();
        battle.StartBattle(map, new List<TacticalUnit> { u1, u2, u3 });

        // 가장 빠른 드론(SPD 15)이 첫 턴
        Assert.AreEqual(u2, battle.GetActiveUnit());
        Assert.AreEqual(SrpgBattleState.EnemyTurn, battle.State);

        // 드론 턴 종료 → 다음은 스나이퍼(SPD 12)
        battle.EndActiveUnitTurn();
        Assert.AreEqual(u3, battle.GetActiveUnit());
        Assert.AreEqual(SrpgBattleState.WaitingForAllyInput, battle.State);

        // 탱커 사망 시 다음 라운드/턴에서 건너뜀
        u1.TakeDamage(999, true);
        battle.EndActiveUnitTurn();
        Assert.AreEqual(u2, battle.GetActiveUnit());
    }

    [Test]
    public void BasicAttack_AppliesCoverDefenseBonus_AndTransitionsToVictory()
    {
        SrpgGridMap map = new SrpgGridMap(5, 5);
        map.SetTileType(new Vector2Int(1, 0), TileType.Cover); // 방어 +3

        UnitData allyData = CreateUnitData("a", "스트라이커", TeamSide.Ally, 40, 15, 2, 15, 2, 1);
        UnitData enemyData = CreateUnitData("e", "적", TeamSide.Enemy, 10, 8, 2, 5, 2, 1);

        TacticalUnit ally = new TacticalUnit(allyData, new Vector2Int(0, 0), 0);
        TacticalUnit enemy = new TacticalUnit(enemyData, new Vector2Int(1, 0), 1);

        TacticalBattleManager battle = new TacticalBattleManager();
        battle.StartBattle(map, new List<TacticalUnit> { ally, enemy });

        // 공격 15 - (기본방어 2 + 엄폐 3) = 10 피해 → 적 HP 10 -> 0 → 승리!
        Assert.IsTrue(battle.TryBasicAttack(new Vector2Int(1, 0)));
        Assert.IsTrue(enemy.IsDead());
        Assert.AreEqual(SrpgBattleState.Victory, battle.State);
    }

    [Test]
    public void SkillAoeAndHeal_AndCooldown_WorkProperly()
    {
        SkillData aoe = CreateSkill("aoe", "포격", SkillEffectType.Damage, SkillTargetType.Enemy, 12, 1, 3, 1, 2);
        SkillData heal = CreateSkill("heal", "치유", SkillEffectType.Heal, SkillTargetType.Ally, 15, 0, 2, 0, 1);

        UnitData sniperData = CreateUnitData("sniper", "스나이퍼", TeamSide.Ally, 30, 10, 1, 16, 2, 3, aoe);
        UnitData medicData = CreateUnitData("medic", "메딕", TeamSide.Ally, 30, 6, 1, 14, 2, 2, heal);
        UnitData enemyData = CreateUnitData("e", "드론", TeamSide.Enemy, 25, 8, 2, 5, 2, 1);

        TacticalUnit sniper = new TacticalUnit(sniperData, new Vector2Int(0, 2), 0);
        TacticalUnit medic = new TacticalUnit(medicData, new Vector2Int(0, 3), 1);
        TacticalUnit e1 = new TacticalUnit(enemyData, new Vector2Int(2, 2), 2);
        TacticalUnit e2 = new TacticalUnit(enemyData, new Vector2Int(2, 3), 3);

        sniper.TakeDamage(15, true); // HP 15

        SrpgGridMap map = new SrpgGridMap(5, 5);
        TacticalBattleManager battle = new TacticalBattleManager();
        battle.StartBattle(map, new List<TacticalUnit> { sniper, medic, e1, e2 });

        // 스나이퍼 십자 광역 포격 (2,2) 중심 → (2,2)와 (2,3) 둘 다 12 - 2 = 10 피해!
        Assert.IsTrue(battle.TryUseSkill(aoe, new Vector2Int(2, 2)));
        Assert.AreEqual(15, e1.CurrentHp);
        Assert.AreEqual(15, e2.CurrentHp);
        Assert.AreEqual(2, sniper.GetSkillCooldown(aoe));

        // 턴 종료 → 쿨타임 2 -> 1 감소, 다음 턴 메딕이 스나이퍼 치유 (15 + 15 = 30)
        battle.EndActiveUnitTurn();
        Assert.AreEqual(1, sniper.GetSkillCooldown(aoe));
        Assert.AreEqual(medic, battle.GetActiveUnit());
        Assert.IsTrue(battle.TryUseSkill(heal, sniper.Position));
        Assert.AreEqual(30, sniper.CurrentHp);
    }

    [Test]
    public void EnemyAI_ApproachesAndAttacksAlly()
    {
        UnitData allyData = CreateUnitData("ally", "아군", TeamSide.Ally, 40, 10, 1, 5, 2, 1);
        UnitData enemyData = CreateUnitData("enemy", "강습 봇", TeamSide.Enemy, 30, 12, 1, 15, 2, 1);

        TacticalUnit ally = new TacticalUnit(allyData, new Vector2Int(0, 0), 0);
        TacticalUnit enemy = new TacticalUnit(enemyData, new Vector2Int(3, 0), 1);

        SrpgGridMap map = new SrpgGridMap(5, 5);
        TacticalBattleManager battle = new TacticalBattleManager();
        battle.StartBattle(map, new List<TacticalUnit> { ally, enemy });

        // 적 거리 3 → 2칸 이동해 (1,0) 도착 후 사거리 1 공격 (12 - 1 = 11 피해 → 40 -> 29)
        Assert.AreEqual(SrpgBattleState.EnemyTurn, battle.State);
        battle.ExecuteEnemyTurnStep();

        Assert.AreEqual(new Vector2Int(1, 0), enemy.Position);
        Assert.AreEqual(29, ally.CurrentHp);
        Assert.AreEqual(SrpgBattleState.WaitingForAllyInput, battle.State);
    }

    [Test]
    public void UndoMove_RestoresPositionBeforeAction_AndBlocksAfterAttack()
    {
        UnitData allyData = CreateUnitData("ally", "스트라이커", TeamSide.Ally, 40, 12, 2, 15, 2, 1);
        UnitData enemyData = CreateUnitData("enemy", "드론", TeamSide.Enemy, 30, 8, 1, 5, 2, 1);

        TacticalUnit ally = new TacticalUnit(allyData, new Vector2Int(0, 0), 0);
        TacticalUnit enemy = new TacticalUnit(enemyData, new Vector2Int(2, 0), 1);

        SrpgGridMap map = new SrpgGridMap(5, 5);
        TacticalBattleManager battle = new TacticalBattleManager();
        battle.StartBattle(map, new List<TacticalUnit> { ally, enemy });

        // 이동 전에는 취소 불가
        Assert.IsFalse(battle.CanUndoMove());

        // (0,0) -> (0,1) 이동 후 취소 가능
        Assert.IsTrue(battle.TryMoveActiveUnit(new Vector2Int(0, 1)));
        Assert.AreEqual(new Vector2Int(0, 1), ally.Position);
        Assert.IsTrue(battle.CanUndoMove());

        // 이동 취소 → 원래 (0,0) 복귀 & 다시 이동 가능
        Assert.IsTrue(battle.TryUndoMoveActiveUnit());
        Assert.AreEqual(new Vector2Int(0, 0), ally.Position);
        Assert.IsFalse(ally.HasMovedThisTurn);
        Assert.IsFalse(battle.CanUndoMove());

        // (0,0) -> (1,0) 재이동 후 적 (2,0) 공격 → 행동 완료 후에는 이동 취소 불가!
        Assert.IsTrue(battle.TryMoveActiveUnit(new Vector2Int(1, 0)));
        Assert.IsTrue(battle.TryBasicAttack(new Vector2Int(2, 0)));
        Assert.IsFalse(battle.CanUndoMove());
        Assert.IsFalse(battle.TryUndoMoveActiveUnit());
    }
}
