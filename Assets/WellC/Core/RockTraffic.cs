using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public sealed class TrafficCrash
    {
        public LaneObject Vehicle { get; }
        public BoardCell Rock { get; }

        internal TrafficCrash(LaneObject vehicle, BoardCell rock)
        {
            Vehicle = vehicle;
            Rock = rock;
        }
    }

    internal sealed class RockTraffic
    {
        private const double RockHalfWidth = .42;
        private const double BoardSpan = LaneSimulation.WrapMax - LaneSimulation.WrapMin;
        private readonly LaneObject vehicle;
        private readonly BoardCell leftRock, rightRock;
        private readonly double left, right, width;
        private readonly double speed;
        private double phase, sweptMin, sweptMax;

        internal RockTraffic(LaneObject vehicle, IReadOnlyList<BoardCell> rocks)
        {
            this.vehicle = vehicle;
            speed = Math.Abs(vehicle.Speed);
            left = double.NegativeInfinity;
            right = double.PositiveInfinity;
            double clearance = vehicle.Length * .5 + RockHalfWidth;
            foreach (var rock in rocks)
            {
                if (rock.Row != vehicle.Row) continue;
                double centre = rock.X;
                if (centre > vehicle.StartX) centre -= BoardSpan;
                if (centre + clearance > left)
                {
                    left = centre + clearance;
                    leftRock = rock;
                }
                if (centre + BoardSpan - clearance < right)
                {
                    right = centre + BoardSpan - clearance;
                    rightRock = rock;
                }
            }
            width = right - left;
            Reset();
        }

        internal TrafficCrash Advance(double seconds)
        {
            double from = TrackPosition();
            bool headingRight = phase < width;
            double distanceToRock = width - phase % width;
            double period = 2 * width / speed;
            phase = (phase + speed * (seconds % period)) % (2 * width);

            double to = TrackPosition();
            vehicle.X = LaneSimulation.Wrap(to);
            vehicle.Velocity = speed;
            if (phase >= width) vehicle.Velocity = -speed;
            sweptMin = Math.Min(from, to);
            sweptMax = Math.Max(from, to);

            if (seconds < distanceToRock / speed)
            {
                vehicle.CrashSecondsRemaining = Math.Max(0, vehicle.CrashSecondsRemaining - seconds);
                return null;
            }

            if (seconds >= (distanceToRock + width) / speed || !headingRight) sweptMin = left;
            if (seconds >= (distanceToRock + width) / speed || headingRight) sweptMax = right;

            double secondsSinceCrash = phase % width / speed;
            vehicle.CrashSecondsRemaining = Math.Max(0, LaneSimulation.TrafficCrashSeconds - secondsSinceCrash);
            BoardCell hitRock = leftRock;
            if (phase >= width) hitRock = rightRock;
            return new TrafficCrash(vehicle, hitRock);
        }

        private double TrackPosition()
        {
            // Reflect around the rock, then wrap the displayed position at the lane edges.
            return left + width - Math.Abs(width - phase);
        }

        internal bool Sweeps(double x, double radius)
        {
            return Covers(x, radius) || Covers(x - BoardSpan, radius) || Covers(x + BoardSpan, radius);
        }

        private bool Covers(double x, double radius)
        {
            return x >= sweptMin - radius && x <= sweptMax + radius;
        }

        internal void Reset()
        {
            double startDistance = vehicle.StartX - left;
            phase = startDistance;
            if (vehicle.Speed < 0) phase = 2 * width - startDistance;
            sweptMin = vehicle.StartX;
            sweptMax = vehicle.StartX;
        }
    }
}
