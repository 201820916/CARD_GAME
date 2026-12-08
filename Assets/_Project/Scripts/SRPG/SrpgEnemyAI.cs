using System.Collections.Generic;
using UnityEngine;

// 적 AI가 결정한 이번 턴 행동 계획 (이동 목적지 + 공격할 대상 좌표)
public struct EnemyAiDecision
{
    public Vector2Int MoveDestination;
    public bool HasAttackTarget;
    public Vector2Int AttackTargetTile;
}

// 5x5 전장에서 적 유닛의 이동 및 공격을 결정하는 결정적 전술 AI
public static class SrpgEnemyAI
{
    public static EnemyAiDecision DecideAction(SrpgGridMap map, TacticalUnit enemy, List<TacticalUnit> allUnits)
    {
        EnemyAiDecision decision = new EnemyAiDecision
        {
            MoveDestination = enemy.Position,
            HasAttackTarget = false,
            AttackTargetTile = Vector2Int.zero
        };

        List<TacticalUnit> aliveAllies = new List<TacticalUnit>();
        for (int i = 0; i < allUnits.Count; i++)
        {
            if (allUnits[i] != null && !allUnits[i].IsDead() && allUnits[i].Team == TeamSide.Ally)
            {
                aliveAllies.Add(allUnits[i]);
            }
        }

        if (aliveAllies.Count == 0)
        {
            return decision;
        }

        // 후보 위치: 현재 위치 + 이동 가능한 모든 빈 타일
        List<Vector2Int> candidates = new List<Vector2Int>();
        candidates.Add(enemy.Position);
        List<Vector2Int> reachable = map.GetReachableTiles(enemy);
        for (int i = 0; i < reachable.Count; i++)
        {
            candidates.Add(reachable[i]);
        }

        // 1순위: 이동 후 아군을 공격할 수 있는 위치 중 (가장 HP 낮은 아군 타격 + 엄폐 타일 우선)
        int bestAttackScore = int.MinValue;
        for (int i = 0; i < candidates.Count; i++)
        {
            Vector2Int pos = candidates[i];
            for (int a = 0; a < aliveAllies.Count; a++)
            {
                TacticalUnit ally = aliveAllies[a];
                int dist = SrpgGridMap.GetManhattanDistance(pos, ally.Position);
                if (dist >= 1 && dist <= enemy.AttackRange)
                {
                    int coverBonus = map.GetTileType(pos) == TileType.Cover ? 30 : 0;
                    int score = (1000 - ally.CurrentHp) + coverBonus;
                    if (score > bestAttackScore)
                    {
                        bestAttackScore = score;
                        decision.MoveDestination = pos;
                        decision.HasAttackTarget = true;
                        decision.AttackTargetTile = ally.Position;
                    }
                }
            }
        }

        if (decision.HasAttackTarget)
        {
            return decision;
        }

        // 2순위: 사거리 내 아군이 없으면 가장 가까운 아군에게 최대한 접근
        int bestDist = int.MaxValue;
        int bestCoverTie = -1;
        for (int i = 0; i < candidates.Count; i++)
        {
            Vector2Int pos = candidates[i];
            int minDistToAlly = int.MaxValue;
            for (int a = 0; a < aliveAllies.Count; a++)
            {
                int d = SrpgGridMap.GetManhattanDistance(pos, aliveAllies[a].Position);
                if (d < minDistToAlly) minDistToAlly = d;
            }

            int cover = map.GetTileType(pos) == TileType.Cover ? 1 : 0;
            if (minDistToAlly < bestDist || (minDistToAlly == bestDist && cover > bestCoverTie))
            {
                bestDist = minDistToAlly;
                bestCoverTie = cover;
                decision.MoveDestination = pos;
            }
        }

        return decision;
    }
}
