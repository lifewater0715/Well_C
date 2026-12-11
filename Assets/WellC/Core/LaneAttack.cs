using System;

namespace WellC.Core
{
    public enum LaneAttackKind { TankSweep, TankShell, PatrolShot }
    public enum LaneAttackPhase { Ready, Warning, Impact, Rest }

    public sealed class LaneAttack
    {
        // Attacks repeat on a shared clock; tank patrol pauses during its attacks.
        public const double CycleSeconds = 12;
        public const double WarningSeconds = .7;
        public const double ImpactSeconds = .22;

        private readonly double warningOffset;
        private AttackArea area;
        private AttackArea sweptImpact;
        private bool hasSweptImpact;
        private double lockedWarningTime = double.NegativeInfinity;

        public LaneObject Source { get; }
        public LaneAttackKind Kind { get; }
        public LaneAttackPhase Phase { get; private set; }
        public double PhaseProgress { get; private set; }
        public double OriginX { get; private set; }
        public int OriginRow { get { return Source.Row; } }
        public int TargetX { get; private set; }
        public int TargetRow { get; private set; }
        public int MinX { get { return area.MinX; } }
        public int MaxX { get { return area.MaxX; } }
        public int MinRow { get { return area.MinRow; } }
        public int MaxRow { get { return area.MaxRow; } }
        public int Damage { get; }

        internal LaneAttack(LaneObject source, LaneAttackKind kind, double warningOffset, int damage)
        {
            Source = source;
            Kind = kind;
            this.warningOffset = warningOffset;
            Damage = damage;
        }

        internal void Advance(double previousTime, double time, double playerX, int playerRow, double playerVelocity)
        {
            hasSweptImpact = false;
            if (time < warningOffset) return;

            double warningTime = Math.Floor((time - warningOffset) / CycleSeconds) * CycleSeconds + warningOffset;
            double impactTime = warningTime + WarningSeconds;
            if (previousTime < time && time >= warningOffset + WarningSeconds)
            {
                double lastImpactTime = impactTime;
                double lastImpactWarningTime = warningTime;
                if (time < impactTime)
                {
                    lastImpactTime -= CycleSeconds;
                    lastImpactWarningTime -= CycleSeconds;
                }

                if (previousTime < lastImpactTime + ImpactSeconds)
                {
                    hasSweptImpact = true;
                    if (lastImpactWarningTime == lockedWarningTime) sweptImpact = area;
                    else
                    {
                        double playerAtWarning = playerX + playerVelocity * Math.Max(0, lastImpactWarningTime - previousTime);
                        sweptImpact = Aim(playerAtWarning, playerRow, lastImpactWarningTime, out _, out _, out _);
                    }
                }
            }

            if (warningTime != lockedWarningTime)
            {
                double playerAtWarning = playerX + playerVelocity * Math.Max(0, warningTime - previousTime);
                area = Aim(playerAtWarning, playerRow, warningTime, out double originX, out int targetX, out int targetRow);
                OriginX = originX;
                TargetX = targetX;
                TargetRow = targetRow;
                lockedWarningTime = warningTime;
            }

            if (time < impactTime)
            {
                Phase = LaneAttackPhase.Warning;
                PhaseProgress = (time - warningTime) / WarningSeconds;
            }
            else if (time < impactTime + ImpactSeconds)
            {
                Phase = LaneAttackPhase.Impact;
                PhaseProgress = (time - impactTime) / ImpactSeconds;
            }
            else
            {
                Phase = LaneAttackPhase.Rest;
                PhaseProgress = 0;
            }
        }

        internal bool Hits(double x, int row, bool swept)
        {
            return (Phase == LaneAttackPhase.Impact && area.Contains(x, row)) ||
                (swept && hasSweptImpact && sweptImpact.Contains(x, row));
        }

        private AttackArea Aim(double playerX, int playerRow, double warningTime, out double originX, out int targetX, out int targetRow)
        {
            originX = LaneSimulation.Wrap(Source.StartX + Source.Speed * (warningTime + WarningSeconds));
            if (Source.Kind == MovingKind.Tank) originX = TankMotion.PositionAt(Source, warningTime);
            targetX = (int)Math.Round(originX, MidpointRounding.AwayFromZero);
            targetRow = Source.Row;
            switch (Kind)
            {
                case LaneAttackKind.TankSweep:
                    return new AttackArea(Math.Max(LevelDefinition.MinX, targetX - 1),
                        Math.Min(LevelDefinition.MaxX, targetX + 1), targetRow - 1, targetRow + 1);
                case LaneAttackKind.TankShell:
                    int firstColumn = targetX + 1;
                    targetX = LevelDefinition.MaxX;
                    return new AttackArea(firstColumn, targetX, targetRow, targetRow);
                default:
                    playerX = Math.Max(LevelDefinition.MinX, Math.Min(LevelDefinition.MaxX, playerX));
                    targetX = (int)Math.Round(playerX, MidpointRounding.AwayFromZero);
                    targetRow = Math.Max(Source.Row - 2, Math.Min(Source.Row + 1, playerRow));
                    return new AttackArea(targetX, targetX, targetRow, targetRow);
            }
        }

        internal void Reset()
        {
            Phase = LaneAttackPhase.Ready;
            PhaseProgress = 0;
            area = default;
            hasSweptImpact = false;
            lockedWarningTime = double.NegativeInfinity;
            OriginX = Source.StartX;
            TargetX = 0;
            TargetRow = Source.Row;
        }

        private readonly struct AttackArea
        {
            internal readonly int MinX, MaxX, MinRow, MaxRow;

            internal AttackArea(int minX, int maxX, int minRow, int maxRow)
            {
                MinX = minX;
                MaxX = maxX;
                MinRow = minRow;
                MaxRow = maxRow;
            }

            internal bool Contains(double x, int row)
            {
                return row >= MinRow && row <= MaxRow && x >= MinX - .5 && x <= MaxX + .5;
            }
        }
    }
}
