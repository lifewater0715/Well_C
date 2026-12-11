using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public enum MovingKind { Car, Truck, Log, Train, Tank, PatrolBoat }
    public enum TrainPhase { Warning, Passing, Rest }

    public sealed class LaneObject
    {
        public int Row { get; }
        public MovingKind Kind { get; }
        public double StartX { get; }
        public double Speed { get; }
        public double Length { get; }
        public double X { get; internal set; }
        public double PreviousX { get; internal set; }
        public double Velocity { get; internal set; }
        public double CrashSecondsRemaining { get; internal set; }
        internal LaneObject(int row, MovingKind kind, double x, double speed, double length)
        {
            Row = row; Kind = kind; StartX = x; X = x; PreviousX = x;
            Speed = speed; Velocity = speed; Length = length;
        }
    }

    // Advance through BoardPlayer.Advance only; views read Objects without moving them again.
    public sealed class LaneSimulation
    {
        public const double WrapMin = -9, WrapMax = 9;
        public const double TrainCycle = 7, TrainWarningSeconds = .9, TrainPassSeconds = 1.5;
        public const double TrafficCrashSeconds = .45;
        public const int RoadDamage = 3, TrainDamage = 12;
        private readonly IReadOnlyList<LaneObject> objects;
        private readonly Dictionary<LaneObject, RockTraffic> rockTraffic = new Dictionary<LaneObject, RockTraffic>();
        private readonly List<TrafficCrash> crashes = new List<TrafficCrash>();
        private double time;
        private double previousTime;
        private double lastDelta;
        public IReadOnlyList<LaneObject> Objects { get { return objects; } }
        public IReadOnlyList<LaneAttack> Attacks { get; }
        public ArtillerySimulation Artillery { get; }
        public IReadOnlyList<TrafficCrash> Crashes { get; }
        public TrainPhase RailPhase
        {
            get
            {
                double phase = time % TrainCycle;
                if (phase < TrainWarningSeconds) return TrainPhase.Warning;
                if (phase < TrainWarningSeconds + TrainPassSeconds) return TrainPhase.Passing;
                return TrainPhase.Rest;
            }
        }
        public LaneSimulation() : this(new LevelDefinition()) {}

        public LaneSimulation(LevelDefinition level, int artillerySeed = 1337)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            var tank = new LaneObject(4, MovingKind.Tank, -7, 1.5, 2.65);
            // The boat occupies a reserved gap in the log convoy, at the same velocity.
            var patrolBoat = new LaneObject(7, MovingKind.PatrolBoat, 3, -.65, 2.5);
            objects = Array.AsReadOnly(new[] {
                new LaneObject(6, MovingKind.Log, -6, .8, 3.6), new LaneObject(6, MovingKind.Log, 0, .8, 3.6), new LaneObject(6, MovingKind.Log, 6, .8, 3.6),
                new LaneObject(7, MovingKind.Log, -6, -.65, 3), new LaneObject(7, MovingKind.Log, 0, -.65, 3), new LaneObject(7, MovingKind.Log, 6, -.65, 3),
                new LaneObject(9, MovingKind.Train, -12, 16, 8), tank, patrolBoat
            });
            foreach (var item in objects)
                if (level.KindAt(item.Row) == LaneKind.SandRoad) rockTraffic.Add(item, new RockTraffic(item, level.RockCells));
            Attacks = Array.AsReadOnly(new[] {
                new LaneAttack(tank, LaneAttackKind.TankSweep, TankMotion.SweepOffset, 4),
                new LaneAttack(tank, LaneAttackKind.TankShell, TankMotion.ShellOffset, 6),
                new LaneAttack(patrolBoat, LaneAttackKind.PatrolShot, 5, 4)
            });
            Crashes = crashes.AsReadOnly();
            Artillery = new ArtillerySimulation(level, artillerySeed);
            Reset();
        }

        internal void Advance(double seconds, double playerX, int playerRow, double playerVelocity)
        {
            GameRules.RequireNonnegativeFinite(seconds, nameof(seconds));
            if (double.IsInfinity(time + seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            previousTime = time; time += seconds; lastDelta = seconds;
            crashes.Clear();
            foreach (var item in objects)
            {
                item.PreviousX = item.X;
                if (item.Kind == MovingKind.Train)
                {
                    item.X = -12;
                    if (RailPhase == TrainPhase.Passing) item.X += (time % TrainCycle - TrainWarningSeconds) * item.Speed;
                }
                else if (item.Kind == MovingKind.Tank)
                {
                    item.X = TankMotion.PositionAt(item, time);
                    item.Velocity = item.Speed;
                    if (TankMotion.IsStopped(time)) item.Velocity = 0;
                }
                else if (rockTraffic.TryGetValue(item, out RockTraffic traffic))
                {
                    TrafficCrash crash = traffic.Advance(seconds);
                    if (crash != null) crashes.Add(crash);
                }
                else
                {
                    double period = (WrapMax - WrapMin) / Math.Abs(item.Speed);
                    item.X = Wrap(item.X + item.Speed * (seconds % period));
                }
            }
            foreach (var attack in Attacks) attack.Advance(previousTime, time, playerX, playerRow, playerVelocity);
            Artillery.Advance(previousTime, time, playerRow);
        }

        public LaneObject SupportingLog(double x, int row)
        {
            foreach (var item in objects)
                if (item.Kind == MovingKind.Log && item.Row == row && Math.Abs(item.X - x) <= item.Length * .5 - .18) return item;
            return null;
        }

        public int HazardDamage(double x, int row, bool swept = false)
        {
            int damage = 0;
            foreach (var item in objects)
            {
                if (item.Row != row || item.Kind == MovingKind.Log) continue;
                double radius = item.Length * .5 + .22;
                if (item.Kind == MovingKind.Train)
                {
                    if (swept && TrainSweeps(x, radius)) return TrainDamage;
                    if (RailPhase == TrainPhase.Passing && Math.Abs(item.X - x) <= radius) return TrainDamage;
                }
                else
                {
                    if ((swept && BodySweeps(item, x, radius)) || Math.Abs(item.X - x) <= radius)
                        damage = RoadDamage;
                }
            }
            foreach (var attack in Attacks)
                if (attack.Hits(x, row, swept)) damage = Math.Max(damage, attack.Damage);
            if (Artillery.Hits(x, row, swept)) damage = Math.Max(damage, ArtillerySimulation.Damage);
            return damage;
        }

        private bool TrainSweeps(double x, double radius)
        {
            // Crossing time interval for this position, clipped to the actual passing window.
            double enter = Math.Max(0, (x - radius + 12) / 16);
            double exit = Math.Min(TrainPassSeconds, (x + radius + 12) / 16);
            if (enter > exit) return false;
            double cycleStart = Math.Floor((time - TrainWarningSeconds - enter) / TrainCycle) * TrainCycle;
            return time >= cycleStart + TrainWarningSeconds + enter && previousTime <= cycleStart + TrainWarningSeconds + exit;
        }

        private bool BodySweeps(LaneObject item, double x, double radius)
        {
            if (rockTraffic.TryGetValue(item, out RockTraffic traffic)) return traffic.Sweeps(x, radius);
            double travel = item.Speed * lastDelta;
            if (item.Kind == MovingKind.Tank)
                travel = item.Speed * (TankMotion.MovingSeconds(time) - TankMotion.MovingSeconds(previousTime));
            if (Math.Abs(travel) >= WrapMax - WrapMin) return true;
            double end = item.PreviousX + travel;
            if (end > WrapMax)
                return Between(x, item.PreviousX, WrapMax, radius) || Between(x, WrapMin, item.X, radius);
            if (end < WrapMin)
                return Between(x, WrapMin, item.PreviousX, radius) || Between(x, item.X, WrapMax, radius);
            return Between(x, item.PreviousX, end, radius);
        }
        private static bool Between(double x, double a, double b, double radius)
        { return x >= Math.Min(a, b) - radius && x <= Math.Max(a, b) + radius; }
        internal static double Wrap(double x)
        { double value = (x - WrapMin) % (WrapMax - WrapMin); if (value < 0) value += WrapMax - WrapMin; return WrapMin + value; }

        public void Reset()
        {
            time = 0; previousTime = 0; lastDelta = 0;
            crashes.Clear();
            foreach (var item in objects)
            {
                item.X = item.StartX; item.PreviousX = item.StartX;
                item.Velocity = item.Speed;
                item.CrashSecondsRemaining = 0;
            }
            foreach (var traffic in rockTraffic.Values) traffic.Reset();
            foreach (var attack in Attacks) attack.Reset();
            Artillery.Reset();
        }
    }
}
