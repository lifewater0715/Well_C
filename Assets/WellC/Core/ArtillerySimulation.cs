using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public sealed class ArtillerySimulation
    {
        public const double WarningSeconds = 1.2, ImpactSeconds = .28;
        public const int Damage = 6;
        private readonly LevelDefinition level;
        private readonly int seed;
        private Random random;
        private readonly List<BoardCell> sweptImpacts = new List<BoardCell>();
        private bool hasTarget;
        public LaneAttackPhase Phase { get; private set; }
        public double PhaseProgress { get; private set; }
        public double WarningTime { get; private set; }
        public int ShotId { get; private set; }
        public int TargetX { get; private set; }
        public int TargetRow { get; private set; }

        internal ArtillerySimulation(LevelDefinition level, int seed)
        {
            this.level = level;
            this.seed = seed;
            Reset();
        }

        internal void Advance(double previousTime, double time, int playerRow)
        {
            sweptImpacts.Clear();
            while (time >= WarningTime)
            {
                if (!hasTarget)
                {
                    SelectTarget(playerRow);
                    hasTarget = true;
                    ShotId++;
                }
                double impactTime = WarningTime + WarningSeconds;
                double endTime = impactTime + ImpactSeconds;
                if (time >= impactTime && previousTime < endTime)
                    sweptImpacts.Add(new BoardCell(TargetX, TargetRow));
                if (time < impactTime)
                {
                    Phase = LaneAttackPhase.Warning;
                    PhaseProgress = (time - WarningTime) / WarningSeconds;
                    return;
                }
                if (time < endTime)
                {
                    Phase = LaneAttackPhase.Impact;
                    PhaseProgress = (time - impactTime) / ImpactSeconds;
                    return;
                }
                WarningTime = endTime + 8 + random.NextDouble() * 6;
                hasTarget = false;
            }
            Phase = LaneAttackPhase.Rest;
            PhaseProgress = 0;
        }

        private void SelectTarget(int playerRow)
        {
            // Keep the selected cell near the current view and leave SELL outside the barrage.
            int minRow = Math.Max(1, playerRow - 2);
            int maxRow = Math.Min(LevelDefinition.LastRow, playerRow + 3);
            var cells = new List<BoardCell>();
            for (int row = minRow; row <= maxRow; row++)
                for (int x = LevelDefinition.MinX; x <= LevelDefinition.MaxX; x++)
                    if (level.CanOccupy(x, row)) cells.Add(new BoardCell(x, row));
            BoardCell target = cells[random.Next(cells.Count)];
            TargetX = target.X;
            TargetRow = target.Row;
        }

        internal bool Hits(double x, int row, bool swept)
        {
            if (Phase == LaneAttackPhase.Impact && row == TargetRow && Math.Abs(x - TargetX) <= .5) return true;
            if (swept)
                foreach (var impact in sweptImpacts)
                    if (row == impact.Row && Math.Abs(x - impact.X) <= .5) return true;
            return false;
        }

        internal void Reset()
        {
            random = new Random(seed);
            WarningTime = 8 + random.NextDouble() * 4;
            Phase = LaneAttackPhase.Rest;
            PhaseProgress = 0;
            ShotId = 0; TargetX = 0; TargetRow = 0;
            hasTarget = false;
            sweptImpacts.Clear();
        }
    }
}
