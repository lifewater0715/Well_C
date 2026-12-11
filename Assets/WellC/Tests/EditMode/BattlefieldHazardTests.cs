using System;
using NUnit.Framework;
using WellC.Core;

namespace WellC.Tests
{
    public sealed class BattlefieldHazardTests
    {
        [Test]
        public void BoatKeepsClearOfLogsAcrossRepeatedWraps()
        {
            var lanes = new LaneSimulation();
            var player = new BoardPlayer();
            LaneObject boat = lanes.Attacks[2].Source;
            for (int step = 0; step < 6000; step++)
            {
                foreach (LaneObject log in lanes.Objects)
                {
                    if (log.Kind != MovingKind.Log || log.Row != boat.Row) continue;
                    double separation = Math.Abs(log.X - boat.X);
                    separation = Math.Min(separation, LaneSimulation.WrapMax - LaneSimulation.WrapMin - separation);
                    Assert.That(separation - (log.Length + boat.Length) * .5, Is.GreaterThan(.24));
                    Assert.That(log.Speed, Is.EqualTo(boat.Speed));
                }
                Assert.That(lanes.SupportingLog(boat.X, boat.Row), Is.Null);
                player.Advance(lanes, .05);
            }
        }

        [Test]
        public void ArtilleryWarnsLocksItsTargetImpactsAndThenStopsDealingDamage()
        {
            var level = new LevelDefinition();
            var lanes = new LaneSimulation(level, 42);
            var player = new BoardPlayer();
            ArtillerySimulation artillery = lanes.Artillery;
            double warningTime = artillery.WarningTime;
            Assert.That(warningTime, Is.InRange(8, 12));
            player.Advance(lanes, warningTime + .1);
            Assert.That(artillery.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            int x = artillery.TargetX, row = artillery.TargetRow;
            Assert.That(row, Is.InRange(1, 3));
            Assert.That(level.CanOccupy(x, row), Is.True);
            Assert.That(lanes.HazardDamage(x, row), Is.Zero);
            player.Move(1, 0, lanes);
            player.Advance(lanes, ArtillerySimulation.WarningSeconds);
            Assert.That(artillery.Phase, Is.EqualTo(LaneAttackPhase.Impact));
            Assert.That(artillery.TargetX, Is.EqualTo(x));
            Assert.That(artillery.TargetRow, Is.EqualTo(row));
            Assert.That(lanes.HazardDamage(x, row), Is.EqualTo(ArtillerySimulation.Damage));
            Assert.That(lanes.HazardDamage(x + 1, row), Is.Zero);
            Assert.That(lanes.HazardDamage(x, 0), Is.Zero);
            player.Advance(lanes, ArtillerySimulation.ImpactSeconds);
            Assert.That(artillery.Phase, Is.EqualTo(LaneAttackPhase.Rest));
            Assert.That(lanes.HazardDamage(x, row), Is.Zero);
            lanes.Reset();
            Assert.That(artillery.ShotId, Is.Zero);
            Assert.That(artillery.Phase, Is.EqualTo(LaneAttackPhase.Rest));
            Assert.That(artillery.WarningTime, Is.EqualTo(warningTime));
            Assert.That(lanes.HazardDamage(x, row, true), Is.Zero);
        }

        [Test]
        public void ArtilleryLargeStepKeepsSkippedImpactsAndMatchesTheSchedule()
        {
            var large = new LaneSimulation(new LevelDefinition(), 42);
            var small = new LaneSimulation(new LevelDefinition(), 42);
            var a = new BoardPlayer(); var b = new BoardPlayer();
            double warningTime = large.Artillery.WarningTime;
            b.Advance(small, warningTime + .1);
            int x = small.Artillery.TargetX, row = small.Artillery.TargetRow;
            b.Advance(small, 1.5);
            a.Advance(large, warningTime + 1.6);
            Assert.That(large.Artillery.Phase, Is.EqualTo(LaneAttackPhase.Rest));
            Assert.That(large.HazardDamage(x, row), Is.Zero);
            Assert.That(large.HazardDamage(x, row, true), Is.EqualTo(ArtillerySimulation.Damage));
            Assert.That(large.Artillery.WarningTime, Is.EqualTo(small.Artillery.WarningTime));
            Assert.That(large.Artillery.TargetX, Is.EqualTo(small.Artillery.TargetX));
            a.Advance(large, .01);
            Assert.That(large.HazardDamage(x, row, true), Is.Zero);
        }

        [Test]
        public void ArtilleryVariesPositionsAndIntervalsWhileAvoidingBlockedCellsAndSell()
        {
            var level = new LevelDefinition();
            var lanes = new LaneSimulation(level, 7);
            var player = new BoardPlayer();
            var cells = new System.Collections.Generic.HashSet<string>();
            double time = 0, lastWarning = -1, lastInterval = -1;
            bool variedInterval = false;
            for (int shot = 0; shot < 20; shot++)
            {
                double warning = lanes.Artillery.WarningTime;
                player.Advance(lanes, warning + .01 - time);
                time = warning + .01;
                Assert.That(lanes.Artillery.Phase, Is.EqualTo(LaneAttackPhase.Warning));
                Assert.That(lanes.Artillery.TargetRow, Is.GreaterThan(0));
                Assert.That(level.CanOccupy(lanes.Artillery.TargetX, lanes.Artillery.TargetRow), Is.True);
                cells.Add(lanes.Artillery.TargetX + "," + lanes.Artillery.TargetRow);
                if (lastWarning >= 0)
                {
                    double interval = warning - lastWarning;
                    Assert.That(interval, Is.InRange(9.48, 15.48));
                    if (lastInterval > 0 && Math.Abs(interval - lastInterval) > .01) variedInterval = true;
                    lastInterval = interval;
                }
                lastWarning = warning;
                player.Advance(lanes, 1.5); time += 1.5;
            }
            Assert.That(cells.Count, Is.GreaterThan(5));
            Assert.That(variedInterval, Is.True);
        }
    }
}
