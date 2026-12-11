using System;

namespace WellC.Core
{
    public sealed class BoardPlayer
    {
        public const double WireHoldSeconds = .7;
        private readonly LevelDefinition level;
        private int safeX, safeRow;
        public double X { get; private set; }
        public int Row { get; private set; }
        public int FurthestRow { get; private set; }
        public int CellX { get { return (int)Math.Round(X, MidpointRounding.AwayFromZero); } }
        public bool IsFallen { get; private set; }
        public double EntangledSecondsRemaining { get; private set; }
        public bool IsEntangled { get { return EntangledSecondsRemaining > 0; } }
        public BoardPlayer(LevelDefinition level = null)
        { if (level == null) level = new LevelDefinition(); this.level = level; }

        public bool Move(int dx, int dRow, LaneSimulation lanes)
        {
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            if (IsFallen || IsEntangled || Math.Abs((long)dx) + Math.Abs((long)dRow) != 1) return false;
            int nextRow = Row + dRow;
            if (nextRow < 0 || nextRow > LevelDefinition.LastRow) return false;
            double nextX = X + dx;
            if (level.KindAt(nextRow) != LaneKind.River) nextX = Math.Round(nextX, MidpointRounding.AwayFromZero);
            if (!level.CanOccupy(nextX, nextRow)) return false;
            X = nextX; Row = nextRow;
            if (level.KindAt(Row) != LaneKind.River) { safeX = CellX; safeRow = Row; }
            FurthestRow = Math.Max(FurthestRow, Row);
            if (level.ContainsWire(X, Row)) EntangledSecondsRemaining = WireHoldSeconds;
            if (level.KindAt(Row) == LaneKind.River && lanes.SupportingLog(X, Row) == null) IsFallen = true;
            return true;
        }

        public void Advance(LaneSimulation lanes, double seconds)
        {
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            GameRules.RequireNonnegativeFinite(seconds, nameof(seconds));
            LaneObject support = null;
            bool onRiver = level.KindAt(Row) == LaneKind.River && !IsFallen;
            if (onRiver) support = lanes.SupportingLog(X, Row);
            double carrySpeed = 0;
            if (support != null) carrySpeed = support.Speed;
            lanes.Advance(seconds, X, Row, carrySpeed);
            EntangledSecondsRemaining = Math.Max(0, EntangledSecondsRemaining - seconds);
            if (!onRiver) return;
            if (support == null) { IsFallen = true; return; }
            // Use physical travel, never the wrapped position difference.
            X += carrySpeed * seconds;
            if (X < LevelDefinition.MinX || X > LevelDefinition.MaxX || lanes.SupportingLog(X, Row) == null) IsFallen = true;
        }

        public bool RecoverFromWater(LaneSimulation lanes)
        {
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            if (!IsFallen) return false;
            int targetX = Math.Max(LevelDefinition.MinX, Math.Min(LevelDefinition.MaxX, CellX));
            int targetRow = Row - 1;
            if (targetRow < 0 || level.KindAt(targetRow) == LaneKind.River || !level.CanOccupy(targetX, targetRow))
            { targetX = safeX; targetRow = safeRow; }
            X = targetX; Row = targetRow; IsFallen = false;
            EntangledSecondsRemaining = 0;
            return true;
        }

        public void Reset()
        {
            X = 0; Row = 0; FurthestRow = 0; IsFallen = false;
            EntangledSecondsRemaining = 0;
            safeX = 0; safeRow = 0;
        }
    }
}
