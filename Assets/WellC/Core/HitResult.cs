namespace WellC.Core
{
    public enum GameStatus { Playing, Won, GameOver }
    public enum HitOutcome { Ignored, GameOver, ScrapLost, RecoveryStarted }

    public readonly struct HitResult
    {
        public HitOutcome Outcome { get; }
        public int SpentScrap { get; }
        public int DroppedScrap { get; }
        public int DropId { get; }

        internal HitResult(HitOutcome outcome, int spent = 0, int dropped = 0, int dropId = 0)
        {
            Outcome = outcome;
            SpentScrap = spent;
            DroppedScrap = dropped;
            DropId = dropId;
        }
    }
}
