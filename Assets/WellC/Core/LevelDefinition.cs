using System.Collections.Generic;

namespace WellC.Core
{
    public enum LaneKind { Grass, Road, River, Railroad, SandRoad }

    public sealed class BoardCell
    {
        public int X { get; }
        public int Row { get; }
        public BoardCell(int x, int row) { X = x; Row = row; }
    }

    // Fixed finite board. The centre column and all existing pickups stay unobstructed.
    public sealed class LevelDefinition
    {
        public const int MinX = -5, MaxX = 5, LastRow = 12;
        private readonly IReadOnlyList<BoardCell> obstacles = System.Array.AsReadOnly(new[] {
            new BoardCell(-4, 1), new BoardCell(4, 2), new BoardCell(-5, 5),
            new BoardCell(5, 5), new BoardCell(-4, 8), new BoardCell(4, 8),
            new BoardCell(-5, 11), new BoardCell(5, 12)
        });
        private readonly IReadOnlyList<BoardCell> wireCells = System.Array.AsReadOnly(new[] {
            new BoardCell(-2, 3), new BoardCell(2, 4)
        });
        private readonly IReadOnlyList<BoardCell> rockCells = System.Array.AsReadOnly(new[] {
            new BoardCell(-3, 10), new BoardCell(4, 10)
        });
        public IReadOnlyList<BoardCell> Obstacles { get { return obstacles; } }
        public IReadOnlyList<BoardCell> WireCells { get { return wireCells; } }
        public IReadOnlyList<BoardCell> RockCells { get { return rockCells; } }

        public LaneKind KindAt(int row)
        {
            if (row < 0 || row > LastRow) throw new System.ArgumentOutOfRangeException(nameof(row));
            if (row == 3 || row == 4) return LaneKind.Road;
            if (row == 10) return LaneKind.SandRoad;
            if (row == 6 || row == 7) return LaneKind.River;
            if (row == 9) return LaneKind.Railroad;
            return LaneKind.Grass;
        }

        public bool CanOccupy(double x, int row)
        {
            if (double.IsNaN(x) || double.IsInfinity(x) || x < MinX || x > MaxX || row < 0 || row > LastRow) return false;
            return !Contains(obstacles, x, row) && !Contains(rockCells, x, row);
        }

        internal bool ContainsWire(double x, int row)
        {
            return Contains(wireCells, x, row);
        }

        private static bool Contains(IReadOnlyList<BoardCell> cells, double x, int row)
        {
            foreach (var cell in cells)
                if (cell.Row == row && System.Math.Abs(x - cell.X) < .5) return true;
            return false;
        }
    }
}
