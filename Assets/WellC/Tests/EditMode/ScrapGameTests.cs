using System;
using NUnit.Framework;
using WellC.Core;

namespace WellC.Tests
{
    public sealed class ScrapGameTests
    {
        [Test]
        public void CarriedScrapDoesNotCountAsRevenue()
        {
            var game = new ScrapGame();
            game.CollectScrap(100);
            Assert.That(game.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(game.Wallet.TotalRevenue, Is.Zero);
            Assert.That(game.SellScrap(), Is.EqualTo(10000000));
            Assert.That(game.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(game.Wallet.CarriedScrap, Is.Zero);
        }

        [Test]
        public void SalesAccumulateAndOvershootingTargetWins()
        {
            var game = new ScrapGame(new GameRules(targetRevenue: 250, scrapSalePrice: 100));
            game.CollectScrap(1);
            game.SellScrap();
            Assert.That(game.Status, Is.EqualTo(GameStatus.Playing));
            game.CollectScrap(2);
            game.SellScrap();
            Assert.That(game.Wallet.TotalRevenue, Is.EqualTo(300));
            Assert.That(game.Status, Is.EqualTo(GameStatus.Won));
        }

        [Test]
        public void HitWithoutScrapEndsGame()
        {
            var game = new ScrapGame();
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.GameOver));
            Assert.That(game.Status, Is.EqualTo(GameStatus.GameOver));
        }

        [Test]
        public void ExactDamageLeavesZeroButSurvivesUntilNextUnprotectedHit()
        {
            var game = new ScrapGame();
            game.CollectScrap(3);
            HitResult result = game.Hit();
            Assert.That(result.Outcome, Is.EqualTo(HitOutcome.ScrapLost));
            Assert.That(result.DroppedScrap, Is.Zero);
            Assert.That(result.DropId, Is.Zero);
            Assert.That(game.Wallet.CarriedScrap, Is.Zero);
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.Ignored));
            game.Tick(1);
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.GameOver));
        }

        [TestCase(8, 2, 3)]
        [TestCase(9, 3, 3)]
        [TestCase(4, 0, 1)]
        public void DamageThenHalfRemainingIsDroppedWithFloorRounding(int initial, int dropped, int retained)
        {
            var game = new ScrapGame();
            game.CollectScrap(initial);
            HitResult result = game.Hit();
            Assert.That(result.SpentScrap, Is.EqualTo(3));
            Assert.That(result.DroppedScrap, Is.EqualTo(dropped));
            Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(retained));
        }

        [Test]
        public void DropCanOnlyBeCollectedOnce()
        {
            var game = new ScrapGame();
            game.CollectScrap(9);
            int id = game.Hit().DropId;
            game.Tick(1.999);
            Assert.That(game.CollectDrop(id), Is.True);
            Assert.That(game.CollectDrop(id), Is.False);
            Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(6));
        }

        [Test]
        public void DropExpiresAtTwoSeconds()
        {
            var game = new ScrapGame();
            game.CollectScrap(9);
            int id = game.Hit().DropId;
            game.Tick(2);
            Assert.That(game.Drops.Active, Is.Empty);
            Assert.That(game.CollectDrop(id), Is.False);
        }

        [Test]
        public void RecoveryConsumesCumulativePickupsIncludingSuccessfulPickupExcess()
        {
            var game = new ScrapGame();
            game.CollectScrap(1);
            Assert.That(game.Hit(4).Outcome, Is.EqualTo(HitOutcome.RecoveryStarted));
            Assert.That(game.Recovery.RequiredScrap, Is.EqualTo(3));
            Assert.That(game.Recovery.SecondsRemaining, Is.EqualTo(6));
            game.CollectScrap(1);
            Assert.That(game.Recovery.IsActive, Is.True);
            Assert.That(game.Recovery.CollectedScrap, Is.EqualTo(1));
            Assert.That(game.SellScrap(), Is.Zero);
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.Ignored));
            game.Tick(5.99);
            game.CollectScrap(5);
            Assert.That(game.Recovery.IsActive, Is.False);
            Assert.That(game.Wallet.CarriedScrap, Is.Zero);
            Assert.That(game.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(game.InvulnerabilitySecondsRemaining, Is.EqualTo(1));
            game.CollectScrap(2);
            Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(2));
        }

        [Test]
        public void PartialRecoveryFailsAtExactDeadline()
        {
            var game = new ScrapGame();
            game.CollectScrap(1);
            game.Hit(3);
            game.CollectScrap(1);
            game.Tick(4);
            Assert.That(game.Status, Is.EqualTo(GameStatus.GameOver));
            Assert.That(game.Recovery.SecondsRemaining, Is.Zero);
            Assert.That(game.CollectScrap(1), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TerminalStateRejectsFurtherGameplay(bool win)
        {
            var game = new ScrapGame(new GameRules(targetRevenue: 1));
            if (win)
            {
                game.CollectScrap(1);
                game.SellScrap();
            }
            else game.Hit();
            Assert.That(game.CollectScrap(9), Is.False);
            Assert.That(game.SellScrap(), Is.Zero);
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.Ignored));
        }

        [Test]
        public void RestartClearsAllStateAndDoesNotReuseDropIds()
        {
            var game = new ScrapGame();
            game.CollectScrap(1);
            game.SellScrap();
            game.CollectScrap(9);
            int oldId = game.Hit().DropId;
            game.Tick(1);
            game.Hit(4);
            Assert.That(game.Recovery.IsActive, Is.True);
            game.Restart();
            Assert.That(game.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(game.Wallet.TotalRevenue, Is.Zero);
            Assert.That(game.Wallet.CarriedScrap, Is.Zero);
            Assert.That(game.InvulnerabilitySecondsRemaining, Is.Zero);
            Assert.That(game.Recovery.RequiredScrap, Is.Zero);
            Assert.That(game.Drops.Active, Is.Empty);
            game.CollectScrap(9);
            int newId = game.Hit().DropId;
            Assert.That(newId, Is.GreaterThan(oldId));
            Assert.That(game.CollectDrop(oldId), Is.False);
        }

        [Test]
        public void CustomRulesControlDamagePriceInvulnerabilityAndLifetime()
        {
            var game = new ScrapGame(new GameRules(defaultDamage: 1, scrapSalePrice: 5,
                dropLifetimeSeconds: 7, invulnerabilitySeconds: 0));
            game.CollectScrap(5);
            HitResult result = game.Hit();
            Assert.That(result.SpentScrap, Is.EqualTo(1));
            Assert.That(game.Drops.Active[0].SecondsRemaining, Is.EqualTo(7));
            Assert.That(game.SellScrap(), Is.EqualTo(10));
            Assert.That(game.Hit().Outcome, Is.EqualTo(HitOutcome.GameOver));
        }

        [Test]
        public void InvalidInputsAndInventoryOverflowAreRejectedWithoutMutation()
        {
            var game = new ScrapGame();
            Assert.Throws<ArgumentOutOfRangeException>(() => game.CollectScrap(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Hit(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Tick(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Tick(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Tick(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(targetRevenue: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(recoverySecondsPerMissingScrap: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(dropLifetimeSeconds: double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(invulnerabilitySeconds: -1));
            game.CollectScrap(int.MaxValue);
            Assert.Throws<OverflowException>(() => game.CollectScrap(1));
            Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(int.MaxValue));
        }
    }
}
