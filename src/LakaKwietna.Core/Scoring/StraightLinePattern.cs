using System;
using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public sealed class StraightLinePattern : IGoalPattern
    {
        public int Measure(IReadOnlyCollection<HexCoord> elements, int limit)
        {
            var set = new HashSet<HexCoord>(elements);
            var best = 0;

            // Kierunki 0, 1, 2 wyznaczają trzy osie; kierunki 3, 4, 5 są do nich przeciwne i dają te same proste.
            for (var axis = 0; axis < 3; axis++)
            {
                foreach (var start in set)
                {
                    // Odcinek liczy się tylko od jego początku: przed nim (w kierunku przeciwnym) nie ma elementu.
                    if (set.Contains(start.Neighbor(axis + 3)))
                    {
                        continue;
                    }

                    var length = 1;
                    for (var at = start.Neighbor(axis); set.Contains(at); at = at.Neighbor(axis))
                    {
                        length++;
                    }

                    best = Math.Max(best, length);
                }
            }

            return Math.Min(best, limit);
        }
    }
}
