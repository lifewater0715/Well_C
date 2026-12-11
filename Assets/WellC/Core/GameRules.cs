using System;

namespace WellC.Core
{
    public sealed class GameRules
    {
        public long TargetRevenue { get; }
        public int ScrapSalePrice { get; }
        public int DefaultDamage { get; }
        public double RecoverySecondsPerMissingScrap { get; }
        public double DropLifetimeSeconds { get; }
        public double InvulnerabilitySeconds { get; }

        public GameRules(long targetRevenue = 10000000, int scrapSalePrice = 100000,
            int defaultDamage = 3, double recoverySecondsPerMissingScrap = 2,
            double dropLifetimeSeconds = 2, double invulnerabilitySeconds = 1)
        {
            if (targetRevenue <= 0) throw new ArgumentOutOfRangeException(nameof(targetRevenue));
            if (scrapSalePrice <= 0) throw new ArgumentOutOfRangeException(nameof(scrapSalePrice));
            if (defaultDamage <= 0) throw new ArgumentOutOfRangeException(nameof(defaultDamage));
            RequirePositiveFinite(recoverySecondsPerMissingScrap, nameof(recoverySecondsPerMissingScrap));
            RequirePositiveFinite(dropLifetimeSeconds, nameof(dropLifetimeSeconds));
            RequireNonnegativeFinite(invulnerabilitySeconds, nameof(invulnerabilitySeconds));
            TargetRevenue = targetRevenue;
            ScrapSalePrice = scrapSalePrice;
            DefaultDamage = defaultDamage;
            RecoverySecondsPerMissingScrap = recoverySecondsPerMissingScrap;
            DropLifetimeSeconds = dropLifetimeSeconds;
            InvulnerabilitySeconds = invulnerabilitySeconds;
        }

        internal static void RequirePositiveFinite(double value, string name)
        {
            RequireNonnegativeFinite(value, name);
            if (value == 0) throw new ArgumentOutOfRangeException(name);
        }

        internal static void RequireNonnegativeFinite(double value, string name)
        {
            if (value < 0 || double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
