using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public sealed class NeighborsAtLeastPattern : IGoalPattern
    {
        public NeighborsAtLeastPattern(int neighbors)
        {
            if (neighbors < 1 || neighbors > 6)
            {
                throw new ArgumentOutOfRangeException(nameof(neighbors), "Pole ma od 1 do 6 sąsiadów.");
            }

            Neighbors = neighbors;
        }

        public int Neighbors { get; }

        public int Measure(IReadOnlyCollection<HexCoord> elements, int limit)
        {
            var set = new HashSet<HexCoord>(elements);
            var count = set.Count(at => at.Neighbors().Count(set.Contains) >= Neighbors);
            return Math.Min(count, limit);
        }
    }
}
