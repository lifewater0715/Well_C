using System;

namespace WellC.Core
{
    public sealed class ScrapWallet
    {
        public int CarriedScrap { get; private set; }
        public long TotalRevenue { get; private set; }

        internal void Collect(int amount) { CarriedScrap = checked(CarriedScrap + amount); }
        internal void Spend(int amount) { CarriedScrap -= amount; }
        internal void ClearScrap() { CarriedScrap = 0; }

        internal long Sell(int price)
        {
            long proceeds = checked((long)CarriedScrap * price);
            long total = checked(TotalRevenue + proceeds);
            TotalRevenue = total;
            CarriedScrap = 0;
            return proceeds;
        }

        internal void Reset() { CarriedScrap = 0; TotalRevenue = 0; }
    }
}
