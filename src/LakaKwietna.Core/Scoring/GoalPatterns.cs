using System;
using LakaKwietna.Core.Content;

namespace LakaKwietna.Core.Scoring
{
    public static class GoalPatterns
    {
        public static IGoalPattern Create(GoalPatternDefinition definition)
        {
            switch (definition.Type)
            {
                case GoalPatternType.Chain:
                    return new ChainPattern();
                case GoalPatternType.StraightLine:
                    return new StraightLinePattern();
                case GoalPatternType.GroupCount:
                    return new GroupCountPattern();
                case GoalPatternType.Pairs:
                    return new PairsPattern();
                case GoalPatternType.Triples:
                    return new TriplesPattern();
                case GoalPatternType.NeighborsAtLeast:
                    return new NeighborsAtLeastPattern(definition.Count
                        ?? throw new ArgumentException("Wzór neighborsAtLeast wymaga parametru count.", nameof(definition)));
                default:
                    throw new ArgumentOutOfRangeException(nameof(definition), definition.Type, "Nieznany wzór karty celu.");
            }
        }
    }
}
