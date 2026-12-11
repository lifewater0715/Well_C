using System;

namespace WellC.Core
{
    public sealed class StageDefinition
    {
        public int Number { get; }
        public GameRules Rules { get; }
        public long TargetRevenue { get { return Rules.TargetRevenue; } }

        public StageDefinition(int number, GameRules rules)
        {
            if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            Number = number;
            Rules = rules;
        }
    }
}
