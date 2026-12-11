using System;
using NUnit.Framework;
using WellC.Core;

namespace WellC.Tests
{
    public sealed class CrossingTests
    {
        private static void Reach(BoardPlayer player, LaneSimulation lanes, int row)
        { while (player.Row < row) Assert.That(player.Move(0, 1, lanes), Is.True); }

        [Test]
        public void TopologyKeepsPickupsAndCentreReturnRouteOpen()
        {
            var level = new LevelDefinition();
            int[,] pickups = { { -1, 1 }, { 1, 2 }, { -3, 5 }, { 3, 5 }, { -2, 8 }, { 2, 8 }, { -3, 11 }, { 0, 12 }, { 3, 11 } };
            for (int i = 0; i < pickups.GetLength(0); i++)
            {
                Assert.That(level.KindAt(pickups[i, 1]), Is.EqualTo(LaneKind.Grass));
                Assert.That(level.CanOccupy(pickups[i, 0], pickups[i, 1]), Is.True);
            }
            var player = new BoardPlayer(level); var lanes = new LaneSimulation();
            Reach(player, lanes, 12);
            for (int row = 12; row > 0; row--) Assert.That(player.Move(0, -1, lanes), Is.True);
            Assert.That(player.Row, Is.Zero); Assert.That(player.IsFallen, Is.False);
            Assert.That(player.FurthestRow, Is.EqualTo(12));
            player.Reset(); Assert.That(player.FurthestRow, Is.Zero);
            Assert.That(level.KindAt(3), Is.EqualTo(LaneKind.Road));
            Assert.That(level.KindAt(6), Is.EqualTo(LaneKind.River));
            Assert.That(level.KindAt(9), Is.EqualTo(LaneKind.Railroad));
        }

        [Test]
        public void BoundaryObstacleAndInvalidInputRejectWithoutChangingPosition()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            Assert.That(player.Move(0, -1, lanes), Is.False);
            Assert.That(player.Move(1, 1, lanes), Is.False);
            Assert.That(player.Move(int.MinValue, 0, lanes), Is.False);
            for (int i = 0; i < 4; i++) player.Move(-1, 0, lanes);
            Assert.That(player.Move(0, 1, lanes), Is.False);
            Assert.That(player.X, Is.EqualTo(-4)); Assert.That(player.Row, Is.Zero);
            player.Move(-1, 0, lanes);
            Assert.That(player.Move(-1, 0, lanes), Is.False);
            Assert.That(player.X, Is.EqualTo(-5));
        }

        [Test]
        public void RiverCarriesExactlyOnceAndLandExitSnapsToGrid()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation(); Reach(player, lanes, 6);
            player.Advance(lanes, .4);
            Assert.That(player.X, Is.EqualTo(.32).Within(1e-9));
            Assert.That(lanes.SupportingLog(player.X, 6), Is.Not.Null);
            // Reading views and collision state never carries a second time.
            lanes.HazardDamage(player.X, 6, true); lanes.SupportingLog(player.X, 6);
            Assert.That(player.X, Is.EqualTo(.32).Within(1e-9));
            Assert.That(player.Move(0, 1, lanes), Is.True);
            Assert.That(player.X, Is.EqualTo(.32).Within(1e-9));
            Assert.That(player.Move(0, 1, lanes), Is.True);
            Assert.That(player.X, Is.Zero); Assert.That(player.CellX, Is.Zero); Assert.That(player.IsFallen, Is.False);
        }

        [Test]
        public void MissingLogAndLeavingLogCauseTerminalFallUntilReset()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation(); Reach(player, lanes, 5);
            player.Move(1, 0, lanes); player.Move(1, 0, lanes); player.Move(0, 1, lanes);
            Assert.That(player.IsFallen, Is.True);
            Assert.That(player.Move(0, -1, lanes), Is.False);
            player.Reset(); lanes.Reset(); Reach(player, lanes, 6);
            player.Move(1, 0, lanes); player.Move(1, 0, lanes);
            Assert.That(player.IsFallen, Is.True);
            player.Reset(); Assert.That(player.X, Is.Zero); Assert.That(player.IsFallen, Is.False);
        }

        [Test]
        public void RiverEdgeFallsUsingTravelRatherThanLogTeleport()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation(); Reach(player, lanes, 6);
            player.Advance(lanes, 12);
            Assert.That(player.IsFallen, Is.True);
            Assert.That(player.X, Is.EqualTo(9.6).Within(1e-9));
            Assert.That(lanes.Objects[1].X, Is.EqualTo(-8.4).Within(1e-9));
        }

        [Test]
        public void RiverIncludesExactRightEdgeAndFallsBeyondEitherEdge()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation(); Reach(player, lanes, 6);
            player.Advance(lanes, 6.25);
            Assert.That(player.X, Is.EqualTo(5)); Assert.That(player.IsFallen, Is.False);
            player.Advance(lanes, .01); Assert.That(player.IsFallen, Is.True);
            player.Reset(); lanes.Reset(); Reach(player, lanes, 7);
            player.Advance(lanes, 8);
            Assert.That(player.X, Is.EqualTo(-5.2).Within(1e-9)); Assert.That(player.IsFallen, Is.True);
        }

        [Test]
        public void RoadsHaveNoCivilianTrafficOrGhostCollisions()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            foreach (var body in lanes.Objects)
            {
                Assert.That(body.Kind, Is.Not.EqualTo(MovingKind.Car));
                Assert.That(body.Kind, Is.Not.EqualTo(MovingKind.Truck));
            }
            player.Advance(lanes, 30);
            player.Advance(lanes, .1);
            for (int x = LevelDefinition.MinX; x <= LevelDefinition.MaxX; x++)
            {
                Assert.That(lanes.HazardDamage(x, 3, true), Is.Zero);
                Assert.That(lanes.HazardDamage(x, 10, true), Is.Zero);
            }
            Assert.That(lanes.Crashes, Is.Empty);
        }

        [Test]
        public void TrainWarnsPassesRestsRepeatsAndLargeStepStillHits()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            Assert.That(lanes.RailPhase, Is.EqualTo(TrainPhase.Warning));
            Assert.That(lanes.HazardDamage(0, 9), Is.Zero);
            player.Advance(lanes, .9);
            Assert.That(lanes.RailPhase, Is.EqualTo(TrainPhase.Passing));
            player.Advance(lanes, .75);
            Assert.That(lanes.HazardDamage(0, 9), Is.EqualTo(12));
            player.Advance(lanes, 1);
            Assert.That(lanes.RailPhase, Is.EqualTo(TrainPhase.Rest));
            Assert.That(lanes.HazardDamage(0, 9), Is.Zero);
            player.Advance(lanes, 4.35);
            Assert.That(lanes.RailPhase, Is.EqualTo(TrainPhase.Warning));
            lanes.Reset(); player.Advance(lanes, 20);
            Assert.That(lanes.HazardDamage(0, 9, true), Is.EqualTo(12));
            lanes.Reset(); Assert.That(lanes.RailPhase, Is.EqualTo(TrainPhase.Warning));
            Assert.That(lanes.Objects[0].X, Is.EqualTo(-6));
            Assert.That(lanes.HazardDamage(0, 9, true), Is.Zero);
        }

        [Test]
        public void WireHoldsOnEntryAndRearmsAfterThePlayerLeaves()
        {
            var level = new LevelDefinition();
            var player = new BoardPlayer(level);
            var lanes = new LaneSimulation(level);
            BoardCell wire = level.WireCells[0];
            Reach(player, lanes, wire.Row);
            for (int i = 0; i > wire.X; i--) Assert.That(player.Move(-1, 0, lanes), Is.True);

            Assert.That(player.IsEntangled, Is.True);
            Assert.That(lanes.HazardDamage(player.X, player.Row), Is.Zero);
            Assert.That(player.Move(0, -1, lanes), Is.False);
            player.Advance(lanes, BoardPlayer.WireHoldSeconds + .01);
            Assert.That(player.IsEntangled, Is.False);
            player.Advance(lanes, .2);
            Assert.That(player.IsEntangled, Is.False);
            Assert.That(player.Move(0, -1, lanes), Is.True);
            Assert.That(player.Move(0, 1, lanes), Is.True);
            Assert.That(player.EntangledSecondsRemaining, Is.EqualTo(BoardPlayer.WireHoldSeconds));
            player.Reset();
            Assert.That(player.IsEntangled, Is.False);
        }

        [Test]
        public void TankWarnsBeforeSweepingAndFiresOnlyAlongItsForwardLane()
        {
            var player = new BoardPlayer();
            var lanes = new LaneSimulation();
            LaneAttack sweep = lanes.Attacks[0];
            LaneAttack shell = lanes.Attacks[1];

            Assert.That(sweep.Source.Kind, Is.EqualTo(MovingKind.Tank));
            Assert.That(sweep.Kind, Is.EqualTo(LaneAttackKind.TankSweep));
            player.Advance(lanes, 1.65);
            Assert.That(lanes.HazardDamage(sweep.Source.X, sweep.Source.Row), Is.EqualTo(LaneSimulation.RoadDamage));
            Assert.That(sweep.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            Assert.That(lanes.HazardDamage(sweep.TargetX, sweep.MaxRow), Is.Zero);

            player.Advance(lanes, .7);
            Assert.That(sweep.Phase, Is.EqualTo(LaneAttackPhase.Impact));
            Assert.That(lanes.HazardDamage(sweep.MinX, sweep.MaxRow), Is.EqualTo(sweep.Damage));
            Assert.That(lanes.HazardDamage(sweep.MaxX + 1, sweep.MaxRow), Is.Zero);

            player.Advance(lanes, 1.75);
            Assert.That(shell.Kind, Is.EqualTo(LaneAttackKind.TankShell));
            Assert.That(shell.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            Assert.That(shell.MinX, Is.GreaterThan(shell.OriginX));
            Assert.That(shell.MinRow, Is.EqualTo(shell.MaxRow));
            player.Advance(lanes, .7);
            Assert.That(shell.Phase, Is.EqualTo(LaneAttackPhase.Impact));
            Assert.That(lanes.HazardDamage(shell.MaxX, shell.TargetRow), Is.EqualTo(shell.Damage));
            Assert.That(lanes.HazardDamage(shell.MaxX, shell.TargetRow + 1), Is.Zero);

            lanes.Reset();
            player.Advance(lanes, 5.1);
            Assert.That(shell.Phase, Is.EqualTo(LaneAttackPhase.Rest));
            Assert.That(lanes.HazardDamage(shell.MaxX, shell.TargetRow, true), Is.EqualTo(shell.Damage));
        }

        [Test]
        public void PatrolBoatCanCollideAndItsShotKeepsTheWarnedCellAfterThePlayerMoves()
        {
            var player = new BoardPlayer();
            var lanes = new LaneSimulation();
            LaneAttack shot = lanes.Attacks[2];
            Assert.That(shot.Source.Kind, Is.EqualTo(MovingKind.PatrolBoat));
            Reach(player, lanes, 8);
            Assert.That(player.Move(-1, 0, lanes), Is.True);
            player.Advance(lanes, 5.05);
            Assert.That(lanes.HazardDamage(shot.Source.X, shot.Source.Row), Is.EqualTo(LaneSimulation.RoadDamage));
            Assert.That(shot.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            Assert.That(shot.TargetX, Is.EqualTo(-1));
            Assert.That(shot.TargetRow, Is.EqualTo(8));
            Assert.That(lanes.HazardDamage(player.X, player.Row), Is.Zero);
            Assert.That(player.Move(1, 0, lanes), Is.True);

            player.Advance(lanes, .7);
            Assert.That(shot.Phase, Is.EqualTo(LaneAttackPhase.Impact));
            Assert.That(lanes.HazardDamage(-1, 8), Is.EqualTo(shot.Damage));
            Assert.That(lanes.HazardDamage(player.X, player.Row), Is.Zero);
            lanes.Reset();
            Assert.That(shot.Phase, Is.EqualTo(LaneAttackPhase.Ready));
        }

        [Test]
        public void PatrolBoatAimsAtTheCellReachedByRiverCarryWhenItsWarningStarts()
        {
            var player = new BoardPlayer();
            var lanes = new LaneSimulation();
            Reach(player, lanes, 6);

            player.Advance(lanes, 5.1);

            LaneAttack shot = lanes.Attacks[2];
            Assert.That(shot.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            Assert.That(shot.TargetX, Is.EqualTo(4));
            Assert.That(shot.TargetRow, Is.EqualTo(6));
            Assert.That(player.IsFallen, Is.False);
        }

        [Test]
        public void SandRocksStillBlockPlayerWithoutCivilianTraffic()
        {
            var level = new LevelDefinition();
            var player = new BoardPlayer(level);
            var lanes = new LaneSimulation(level);
            BoardCell rightRock = level.RockCells[1];
            Assert.That(level.KindAt(rightRock.Row), Is.EqualTo(LaneKind.SandRoad));
            Reach(player, lanes, rightRock.Row - 1);
            for (int i = 0; i < rightRock.X; i++) Assert.That(player.Move(1, 0, lanes), Is.True);
            Assert.That(player.Move(0, 1, lanes), Is.False);
            player.Advance(lanes, 30);
            Assert.That(lanes.Crashes, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TankStopsThroughoutEachAttackAndResumesAfterwards(int attackIndex)
        {
            var player = new BoardPlayer();
            var lanes = new LaneSimulation();
            LaneAttack attack = lanes.Attacks[attackIndex];
            double warning = 1.6;
            if (attackIndex == 1) warning = 4;
            player.Advance(lanes, warning + .05);
            double stoppedX = attack.Source.X;
            Assert.That(attack.Phase, Is.EqualTo(LaneAttackPhase.Warning));
            Assert.That(attack.Source.Velocity, Is.Zero);
            Assert.That(attack.OriginX, Is.EqualTo(stoppedX).Within(1e-9));
            player.Advance(lanes, .7);
            Assert.That(attack.Phase, Is.EqualTo(LaneAttackPhase.Impact));
            Assert.That(attack.Source.X, Is.EqualTo(stoppedX).Within(1e-9));
            Assert.That(attack.Source.Velocity, Is.Zero);
            player.Advance(lanes, .01);
            double beyondHull = stoppedX - attack.Source.Length * .5 - .23;
            Assert.That(lanes.HazardDamage(beyondHull, attack.Source.Row, true), Is.Zero);
            player.Advance(lanes, .26);
            Assert.That(attack.Phase, Is.EqualTo(LaneAttackPhase.Rest));
            Assert.That(attack.Source.X, Is.EqualTo(stoppedX + .15).Within(1e-9));
            Assert.That(attack.Source.Velocity, Is.EqualTo(attack.Source.Speed));
            lanes.Reset();
            Assert.That(attack.Source.X, Is.EqualTo(attack.Source.StartX));
            Assert.That(attack.Source.Velocity, Is.EqualTo(attack.Source.Speed));
        }

        [Test]
        public void TankLargeStepMatchesSmallStepsAcrossRepeatedAttacksAndWrap()
        {
            var oneStep = new LaneSimulation();
            var smallSteps = new LaneSimulation();
            var a = new BoardPlayer(); var b = new BoardPlayer();
            a.Advance(oneStep, 38.5);
            for (int i = 0; i < 385; i++) b.Advance(smallSteps, .1);
            Assert.That(oneStep.Attacks[0].Source.X, Is.EqualTo(smallSteps.Attacks[0].Source.X).Within(1e-9));
            Assert.That(oneStep.Attacks[0].OriginX, Is.EqualTo(smallSteps.Attacks[0].OriginX).Within(1e-9));
            Assert.That(oneStep.Attacks[0].Source.Velocity, Is.EqualTo(smallSteps.Attacks[0].Source.Velocity));
            oneStep.Reset();
            a.Advance(oneStep, 13.7);
            Assert.That(oneStep.Attacks[0].OriginX, Is.EqualTo(oneStep.Attacks[0].Source.X).Within(1e-9));
        }

        [Test]
        public void FallIgnoresScrapProtectionAndPreservesExistingTerminalState()
        {
            var game = new ScrapGame(); game.CollectScrap(9); game.Hit();
            Assert.That(game.InvulnerabilitySecondsRemaining, Is.GreaterThan(0));
            int carried = game.Wallet.CarriedScrap;
            game.FailRun(); game.FailRun();
            Assert.That(game.Status, Is.EqualTo(GameStatus.GameOver)); Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(carried));
            game.Restart(); game.CollectScrap(100); game.SellScrap(); game.FailRun();
            Assert.That(game.Status, Is.EqualTo(GameStatus.Won));
            game.Restart(); game.CollectScrap(1); game.Hit(12); game.FailRun();
            Assert.That(game.Status, Is.EqualTo(GameStatus.GameOver));
        }

        [Test]
        public void InvalidTimeIsRejectedBeforeMovingAnything()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(lanes, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(lanes, -1));
            Assert.That(lanes.Objects[0].X, Is.EqualTo(-6));
        }
    }
}
