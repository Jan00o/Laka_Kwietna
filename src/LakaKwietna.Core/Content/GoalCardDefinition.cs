using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Content
{
    public sealed class GoalCardDefinition
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public GoalTarget Target { get; set; } = new GoalTarget();

        public GoalPatternDefinition Pattern { get; set; } = new GoalPatternDefinition();

        public List<ScoreBracket> Scoring { get; set; } = new List<ScoreBracket>();

        public List<string> Sources { get; set; } = new List<string>();
    }

    public sealed class GoalTarget
    {
        public FlowerColor? Flower { get; set; }

        public InsectType? Insect { get; set; }
    }

    public enum GoalPatternType
    {
        Chain,

        StraightLine,

        GroupCount,

        Pairs,

        Triples,

        NeighborsAtLeast,
    }

    public sealed class GoalPatternDefinition
    {
        public GoalPatternType Type { get; set; }

        public int? Count { get; set; }
    }

    public sealed class ScoreBracket
    {
        public int Min { get; set; }

        public int? Max { get; set; }

        public int Points { get; set; }
    }
}
