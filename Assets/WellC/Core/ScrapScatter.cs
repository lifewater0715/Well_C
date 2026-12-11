using System;
using System.Collections.Generic;

namespace WellC.Core
{
    // Cell selection and amount allocation are independent from damage and recovery rules.
    internal static class ScrapScatter
    {
        internal static IReadOnlyList<BoardCell> FindCells(int x, int row, LevelDefinition level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (x < LevelDefinition.MinX || x > LevelDefinition.MaxX)
                throw new ArgumentOutOfRangeException(nameof(x));
            if (row < 0 || row > LevelDefinition.LastRow)
                throw new ArgumentOutOfRangeException(nameof(row));
            var cells = new List<BoardCell>(8);
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int targetX = x + dx;
                    int targetRow = row + dy;
                    if (!level.CanOccupy(targetX, targetRow)) continue;
                    if (level.KindAt(targetRow) == LaneKind.River) continue;
                    cells.Add(new BoardCell(targetX, targetRow));
                }
            }
            return cells;
        }

        internal static int AddDrops(ScrapDrops drops, int total, double lifetime, IReadOnlyList<BoardCell> cells)
        {
            int count = Math.Min(total, cells.Count);
            int amount = total / count;
            int remainder = total % count;
            int firstId = 0;
            for (int i = 0; i < count; i++)
            {
                int share = amount;
                if (i < remainder) share++;
                ScrapDrop drop = drops.Add(share, lifetime, cells[i]);
                if (firstId == 0) firstId = drop.Id;
            }
            return firstId;
        }
    }
}
