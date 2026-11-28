using UnityEngine;

public class BlockShapeUtility
{
    public static Vector2Int[] GetPresetCells(BlockShapeType shapeType)
    {
        switch (shapeType)
        {
            case BlockShapeType.Dot1x1:
                return new Vector2Int[] { new Vector2Int(0, 0) };
            case BlockShapeType.Domino1x2:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0) };
            case BlockShapeType.Line1x3:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) };
            case BlockShapeType.Line1x4:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0) };
            case BlockShapeType.CornerL3:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
            case BlockShapeType.Square2x2:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
            case BlockShapeType.L4:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(1, 2) };
            case BlockShapeType.T4:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) };
            case BlockShapeType.Z4:
                return new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) };
            default:
                return new Vector2Int[] { new Vector2Int(0, 0) };
        }
    }

    public static Vector2Int[] Normalize(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0)
        {
            return new[] { Vector2Int.zero };
        }

        int minX = int.MaxValue;
        int minY = int.MaxValue;

        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].x < minX)
            {
                minX = cells[i].x;
            }

            if (cells[i].y < minY)
            {
                minY = cells[i].y;
            }
        }

        var normalized = new Vector2Int[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            normalized[i] = new Vector2Int(cells[i].x - minX, cells[i].y - minY);
        }
        return normalized;
    }


    public static Vector2Int[] RotateClockwise(Vector2Int[] baseCells, int rotationSteps)
    {
        int steps = ((rotationSteps % 4) + 4) % 4;

        var result = (Vector2Int[])baseCells.Clone();

        for (int s = 0; s < steps; s++)
        {
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = new Vector2Int(-result[i].y, result[i].x);
            }
        }

        return Normalize(result);
    }
}
