using System.Collections.Generic;
using NUnit.Framework;
using WellC.Core;

namespace WellC.Tests
{
    public sealed class ScatterAndStageTests
    {
        [Test]
        public void DamageScattersAcrossAllEightNeighborsAndPreservesRemainder()
        {
            var game = new ScrapGame();
            game.CollectScrap(40);
            HitResult hit = game.Hit(3, 0, 1, new LevelDefinition());
            Assert.That(hit.DroppedScrap, Is.EqualTo(18));
            Assert.That(game.Drops.Active.Count, Is.EqualTo(8));
            Assert.That(hit.DropId, Is.EqualTo(game.Drops.Active[0].Id));
            var cells = new HashSet<string>();
            int sum = 0;
            foreach (ScrapDrop drop in game.Drops.Active)
            {
                Assert.That(drop.HasCell, Is.True);
                Assert.That(drop.X, Is.InRange(-1, 1));
                Assert.That(drop.Row, Is.InRange(0, 2));
                Assert.That(drop.X != 0 || drop.Row != 1, Is.True);
                Assert.That(drop.Amount, Is.InRange(2, 3));
                cells.Add(drop.X + ":" + drop.Row);
                sum += drop.Amount;
            }
            Assert.That(cells.Count, Is.EqualTo(8));
            Assert.That(sum, Is.EqualTo(hit.DroppedScrap));
            Assert.That(game.Wallet.CarriedScrap + sum + hit.SpentScrap, Is.EqualTo(40));
        }

        [TestCase(-5, 0, 2)]
        [TestCase(-5, 5, 3)]
        [TestCase(-3, 9, 6)]
        public void ScatterExcludesBoundsObstaclesRocksAndRiver(int x, int row, int expectedCount)
        {
            var level = new LevelDefinition();
            var game = new ScrapGame();
            game.CollectScrap(40);
            HitResult hit = game.Hit(3, x, row, level);
            Assert.That(game.Drops.Active.Count, Is.EqualTo(expectedCount));
            int sum = 0;
            foreach (ScrapDrop drop in game.Drops.Active)
            {
                Assert.That(level.CanOccupy(drop.X, drop.Row), Is.True);
                Assert.That(level.KindAt(drop.Row), Is.Not.EqualTo(LaneKind.River));
                Assert.That(drop.X != x || drop.Row != row, Is.True);
                sum += drop.Amount;
            }
            Assert.That(sum, Is.EqualTo(hit.DroppedScrap));
        }

        [Test]
        public void SmallAmountProducesOnlyPositiveDropsAndCollectsOnlyOnce()
        {
            var game = new ScrapGame();
            game.CollectScrap(9);
            game.Hit(3, 0, 1, new LevelDefinition());
            Assert.That(game.Drops.Active.Count, Is.EqualTo(3));
            var ids = new List<int>();
            foreach (ScrapDrop drop in game.Drops.Active)
            {
                Assert.That(drop.Amount, Is.EqualTo(1));
                ids.Add(drop.Id);
            }
            foreach (int id in ids)
            {
                Assert.That(game.CollectDrop(id), Is.True);
                Assert.That(game.CollectDrop(id), Is.False);
            }
            Assert.That(game.Wallet.CarriedScrap, Is.EqualTo(6));
        }

        [Test]
        public void ScatteredDropsExpireAndCanStillFulfillRecovery()
        {
            var game = new ScrapGame(new GameRules(invulnerabilitySeconds: 0));
            game.CollectScrap(19);
            game.Hit(3, 0, 1, new LevelDefinition());
            int firstId = game.Drops.Active[0].Id;
            Assert.That(game.Hit(9, 0, 1, new LevelDefinition()).Outcome, Is.EqualTo(HitOutcome.RecoveryStarted));
            Assert.That(game.CollectDrop(firstId), Is.True);
            Assert.That(game.Recovery.IsActive, Is.False);
            Assert.That(game.Wallet.CarriedScrap, Is.Zero);
            game.Tick(2);
            Assert.That(game.Drops.Active, Is.Empty);
        }

        [Test]
        public void DefaultCampaignOnlyOffersStageOneAndClearsThroughSales()
        {
            var campaign = new StageCampaign();
            Assert.That(campaign.Stages.Count, Is.EqualTo(1));
            Assert.That(campaign.CurrentStage.Number, Is.EqualTo(1));
            Assert.That(campaign.CurrentStage.TargetRevenue, Is.EqualTo(10000000));
            Assert.That(campaign.HasNextStage, Is.False);
            Assert.That(campaign.TryAdvance(), Is.False);
            campaign.Game.CollectScrap(100);
            Assert.That(campaign.IsStageCleared, Is.False);
            campaign.Game.SellScrap();
            Assert.That(campaign.IsStageCleared, Is.True);
            Assert.That(campaign.TryAdvance(), Is.False);
            Assert.That(campaign.CurrentStage.Number, Is.EqualTo(1));
            campaign.RestartStage();
            Assert.That(campaign.IsStageCleared, Is.False);
            Assert.That(campaign.Game.Wallet.TotalRevenue, Is.Zero);
        }
    }
}
