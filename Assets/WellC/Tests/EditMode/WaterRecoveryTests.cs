using NUnit.Framework;
using WellC.Core;

namespace WellC.Tests
{
    public sealed class WaterRecoveryTests
    {
        [Test]
        public void MissingLogPushesBackOneTileAndAllowsFurtherMovement()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            for (int i = 0; i < 5; i++) player.Move(0, 1, lanes);
            player.Move(1, 0, lanes); player.Move(1, 0, lanes);
            player.Move(0, 1, lanes);
            Assert.That(player.IsFallen, Is.True);
            Assert.That(player.RecoverFromWater(lanes), Is.True);
            Assert.That(player.Row, Is.EqualTo(5));
            Assert.That(player.CellX, Is.EqualTo(2));
            Assert.That(player.IsFallen, Is.False);
            Assert.That(player.Move(0, -1, lanes), Is.True);
            Assert.That(player.RecoverFromWater(lanes), Is.False);
        }

        [Test]
        public void FallFromSecondRiverRowUsesLastDryLandInsteadOfAnotherWaterTile()
        {
            var player = new BoardPlayer(); var lanes = new LaneSimulation();
            for (int i = 0; i < 7; i++) player.Move(0, 1, lanes);
            player.Advance(lanes, 8);
            Assert.That(player.IsFallen, Is.True);
            Assert.That(player.RecoverFromWater(lanes), Is.True);
            Assert.That(player.Row, Is.EqualTo(5));
            Assert.That(player.CellX, Is.Zero);
            Assert.That(player.IsFallen, Is.False);
        }
    }
}
