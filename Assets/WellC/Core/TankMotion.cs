using System;

namespace WellC.Core
{
    // Shares the attack clock so movement stays consistent across small and large steps.
    internal static class TankMotion
    {
        internal const double SweepOffset = 1.6;
        internal const double ShellOffset = 4;

        private static double HoldThrough(double time, double offset)
        {
            if (time <= offset) return 0;
            double elapsed = time - offset;
            double cycles = Math.Floor(elapsed / LaneAttack.CycleSeconds);
            double duration = LaneAttack.WarningSeconds + LaneAttack.ImpactSeconds;
            return cycles * duration + Math.Min(elapsed % LaneAttack.CycleSeconds, duration);
        }

        internal static double MovingSeconds(double time)
        {
            return time - HoldThrough(time, SweepOffset) - HoldThrough(time, ShellOffset);
        }

        internal static double PositionAt(LaneObject tank, double time)
        {
            return LaneSimulation.Wrap(tank.StartX + tank.Speed * MovingSeconds(time));
        }

        internal static bool IsStopped(double time)
        {
            double phase = time % LaneAttack.CycleSeconds;
            double duration = LaneAttack.WarningSeconds + LaneAttack.ImpactSeconds;
            return (phase >= SweepOffset && phase < SweepOffset + duration) ||
                (phase >= ShellOffset && phase < ShellOffset + duration);
        }
    }
}
