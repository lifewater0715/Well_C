using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public sealed class StageCampaign
    {
        private readonly IReadOnlyList<StageDefinition> stages;
        private int stageIndex;
        public IReadOnlyList<StageDefinition> Stages { get { return stages; } }
        public StageDefinition CurrentStage { get { return stages[stageIndex]; } }
        public ScrapGame Game { get; private set; }
        public bool IsStageCleared { get { return Game.Status == GameStatus.Won; } }
        public bool HasNextStage { get { return stageIndex + 1 < stages.Count; } }

        // Only stage 1 is playable until further stage definitions are supplied explicitly.
        public StageCampaign() : this(new[] { new StageDefinition(1, new GameRules(dropLifetimeSeconds: double.MaxValue)) }) { }

        public StageCampaign(IEnumerable<StageDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            var configured = new List<StageDefinition>();
            foreach (StageDefinition stage in definitions)
            {
                if (stage == null) throw new ArgumentException("Stage cannot be null.", nameof(definitions));
                if (stage.Number != configured.Count + 1)
                    throw new ArgumentException("Stages must start at 1 and be consecutive.", nameof(definitions));
                configured.Add(stage);
            }
            if (configured.Count == 0) throw new ArgumentException("At least one stage is required.", nameof(definitions));
            stages = configured.AsReadOnly();
            Game = new ScrapGame(CurrentStage.Rules);
        }

        public bool TryAdvance()
        {
            if (!IsStageCleared || !HasNextStage) return false;
            stageIndex++;
            Game = new ScrapGame(CurrentStage.Rules);
            return true;
        }

        public void RestartStage() { Game.Restart(); }
    }
}
