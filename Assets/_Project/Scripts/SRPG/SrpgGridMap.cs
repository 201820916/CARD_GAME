using System;
using System.Collections.Generic;
using UnityEngine;

// 5x5 SRPG 전장 타일 맵 (지형, 유닛 점유, BFS 이동 가능 칸, 맨해튼 사거리 계산)
public class SrpgGridMap
{
    public const int DefaultSize = 5;
    public const int CoverDefenseBonus = 3;

    public int Width;
    public int Height;

    private TileType[,] tiles;
    private TacticalUnit[,] occupants;

    public SrpgGridMap(int width = DefaultSize, int height = DefaultSize)
    {
        Width = Mathf.Max(1, width);
        Height = Mathf.Max(1, height);
        tiles = new TileType[Width, Height];
        occupants = new TacticalUnit[Width, Height];
    }

    public bool IsInBounds(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < Width && pos.y >= 0 && pos.y < Height;
    }

    public TileType GetTileType(Vector2Int pos)
    {
        if (!IsInBounds(pos)) return TileType.Obstacle;
        return tiles[pos.x, pos.y];
    }

    public void SetTileType(Vector2Int pos, TileType type)
    {
        if (!IsInBounds(pos)) return;
        tiles[pos.x, pos.y] = type;
    }

    // 해당 칸의 엄폐 방어력 보너스 반환
    public int GetDefenseBonusAt(Vector2Int pos)
    {
        return GetTileType(pos) == TileType.Cover ? CoverDefenseBonus : 0;
    }

    public TacticalUnit GetUnitAt(Vector2Int pos)
    {
        if (!IsInBounds(pos)) return null;
        return occupants[pos.x, pos.y];
    }

    public bool IsWalkableTerrain(Vector2Int pos)
    {
        return IsInBounds(pos) && tiles[pos.x, pos.y] != TileType.Obstacle;
    }

    public bool PlaceUnit(TacticalUnit unit, Vector2Int pos)
    {
        if (unit == null || !IsWalkableTerrain(pos)) return false;
        if (occupants[pos.x, pos.y] != null) return false;

        occupants[pos.x, pos.y] = unit;
        unit.Position = pos;
        return true;
    }

    public bool MoveUnit(TacticalUnit unit, Vector2Int dest)
    {
        if (unit == null || !IsWalkableTerrain(dest)) return false;
        if (unit.Position == dest) return true;
        if (occupants[dest.x, dest.y] != null) return false;

        if (IsInBounds(unit.Position) && occupants[unit.Position.x, unit.Position.y] == unit)
        {
            occupants[unit.Position.x, unit.Position.y] = null;
        }

        occupants[dest.x, dest.y] = unit;
        unit.Position = dest;
        return true;
    }

    public void RemoveUnit(TacticalUnit unit)
    {
        if (unit == null) return;
        if (IsInBounds(unit.Position) && occupants[unit.Position.x, unit.Position.y] == unit)
        {
            occupants[unit.Position.x, unit.Position.y] = null;
        }
    }

    // BFS로 이동 가능한 모든 빈 타일 계산 (장애물·적 점유 칸 통과 불가, 아군 칸은 통과 가능하나 정지 불가)
    public List<Vector2Int> GetReachableTiles(TacticalUnit unit)
    {
        List<Vector2Int> reachable = new List<Vector2Int>();
        if (unit == null || unit.IsDead()) return reachable;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, int> dist = new Dictionary<Vector2Int, int>();

        queue.Enqueue(unit.Position);
        dist[unit.Position] = 0;

        Vector2Int[] dirs = new Vector2Int[]
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int currentDist = dist[current];
            if (currentDist >= unit.MoveRange) continue;

            for (int i = 0; i < dirs.Length; i++)
            {
                Vector2Int next = current + dirs[i];
                if (!IsWalkableTerrain(next) || dist.ContainsKey(next)) continue;

                TacticalUnit occ = occupants[next.x, next.y];
                // 적 유닛이 점유한 칸은 통과 불가
                if (occ != null && !occ.IsDead() && occ.Team != unit.Team) continue;

                dist[next] = currentDist + 1;
                queue.Enqueue(next);

                // 빈 칸일 때만 정지 가능 목록에 추가
                if (occ == null || occ.IsDead())
                {
                    reachable.Add(next);
                }
            }
        }

        return reachable;
    }

    // 기준 좌표에서 맨해튼 거리 [minRange, maxRange] 안에 있는 모든 타일 반환
    public List<Vector2Int> GetTilesInRange(Vector2Int origin, int minRange, int maxRange)
    {
        List<Vector2Int> result = new List<Vector2Int>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                int d = GetManhattanDistance(origin, pos);
                if (d >= minRange && d <= maxRange)
                {
                    result.Add(pos);
                }
            }
        }
        return result;
    }

    public static int GetManhattanDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
