using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public sealed class ScrapGame
    {
        public GameRules Rules { get; }
        public ScrapWallet Wallet { get; } = new ScrapWallet();
        public RecoveryWindow Recovery { get; } = new RecoveryWindow();
        public ScrapDrops Drops { get; } = new ScrapDrops();
        public GameStatus Status { get; private set; } = GameStatus.Playing;
        public double InvulnerabilitySecondsRemaining { get; private set; }

        public ScrapGame(GameRules rules = null)
        {
            if (rules == null) rules = new GameRules();
            Rules = rules;
        }

        public bool CollectScrap(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (Status != GameStatus.Playing) return false;
            if (Recovery.IsActive)
            {
                if (Recovery.Collect(amount))
                    InvulnerabilitySecondsRemaining = Rules.InvulnerabilitySeconds;
                return true;
            }
            Wallet.Collect(amount);
            return true;
        }

        public bool CollectDrop(int id)
        {
            if (Status != GameStatus.Playing) return false;
            ScrapDrop drop = Drops.Find(id);
            if (drop == null) return false;
            CollectScrap(drop.Amount);
            Drops.Remove(drop);
            return true;
        }

        public long SellScrap(bool completeOnRevenue = true)
        {
            if (Status != GameStatus.Playing || Recovery.IsActive) return 0;
            long proceeds = Wallet.Sell(Rules.ScrapSalePrice);
            if (completeOnRevenue && Wallet.TotalRevenue >= Rules.TargetRevenue) Status = GameStatus.Won;
            return proceeds;
        }

        public bool CompleteCollection()
        {
            if (Status != GameStatus.Playing || Recovery.IsActive) return false;
            Status = GameStatus.Won;
            return true;
        }

        public HitResult Hit() { return Hit(Rules.DefaultDamage); }

        public HitResult Hit(int damage)
        {
            return HitCore(damage, null);
        }

        public HitResult Hit(int damage, int x, int row, LevelDefinition level)
        {
            return HitCore(damage, ScrapScatter.FindCells(x, row, level));
        }

        private HitResult HitCore(int damage, IReadOnlyList<BoardCell> scatterCells)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (Status != GameStatus.Playing || Recovery.IsActive || InvulnerabilitySecondsRemaining > 0)
                return new HitResult(HitOutcome.Ignored);
            int carried = Wallet.CarriedScrap;
            if (carried == 0)
            {
                Status = GameStatus.GameOver;
                return new HitResult(HitOutcome.GameOver);
            }
            if (carried < damage)
            {
                int missing = damage - carried;
                double duration = missing * Rules.RecoverySecondsPerMissingScrap;
                if (double.IsInfinity(duration)) throw new InvalidOperationException("Recovery duration overflow.");
                Wallet.ClearScrap();
                Recovery.Start(missing, duration);
                return new HitResult(HitOutcome.RecoveryStarted, carried);
            }

            Wallet.Spend(damage);
            int dropped = Wallet.CarriedScrap / 2;
            int dropId = 0;
            if (dropped > 0)
            {
                if (scatterCells == null)
                    dropId = Drops.Add(dropped, Rules.DropLifetimeSeconds).Id;
                else if (scatterCells.Count == 0)
                    dropped = 0;
                else
                    dropId = ScrapScatter.AddDrops(Drops, dropped, Rules.DropLifetimeSeconds, scatterCells);
                Wallet.Spend(dropped);
            }
            InvulnerabilitySecondsRemaining = Rules.InvulnerabilitySeconds;
            return new HitResult(HitOutcome.ScrapLost, damage, dropped, dropId);
        }

        public void Tick(double elapsedSeconds)
        {
            GameRules.RequireNonnegativeFinite(elapsedSeconds, nameof(elapsedSeconds));
            if (Status != GameStatus.Playing) return;
            Drops.Advance(elapsedSeconds);
            InvulnerabilitySecondsRemaining = Math.Max(0, InvulnerabilitySecondsRemaining - elapsedSeconds);
            if (Recovery.Advance(elapsedSeconds)) Status = GameStatus.GameOver;
        }

        public void FailRun()
        {
            if (Status == GameStatus.Playing) Status = GameStatus.GameOver;
        }

        public void Restart()
        {
            Wallet.Reset();
            Recovery.Reset();
            Drops.Reset();
            InvulnerabilitySecondsRemaining = 0;
            Status = GameStatus.Playing;
        }
    }
}
