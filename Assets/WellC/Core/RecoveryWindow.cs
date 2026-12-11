namespace WellC.Core
{
    public sealed class RecoveryWindow
    {
        public bool IsActive { get; private set; }
        public int RequiredScrap { get; private set; }
        public int CollectedScrap { get; private set; }
        public double SecondsRemaining { get; private set; }

        internal void Start(int missing, double duration)
        {
            IsActive = true;
            RequiredScrap = missing;
            CollectedScrap = 0;
            SecondsRemaining = duration;
        }

        internal bool Collect(int amount)
        {
            // Cap at the requirement; every scrap in the successful pickup is consumed.
            long collected = (long)CollectedScrap + amount;
            if (collected >= RequiredScrap)
            {
                CollectedScrap = RequiredScrap;
                IsActive = false;
                SecondsRemaining = 0;
                return true;
            }
            CollectedScrap = (int)collected;
            return false;
        }

        internal bool Advance(double seconds)
        {
            if (!IsActive) return false;
            SecondsRemaining = System.Math.Max(0, SecondsRemaining - seconds);
            if (SecondsRemaining > 0) return false;
            IsActive = false;
            return true;
        }

        internal void Reset()
        {
            IsActive = false;
            RequiredScrap = 0;
            CollectedScrap = 0;
            SecondsRemaining = 0;
        }
    }
}
