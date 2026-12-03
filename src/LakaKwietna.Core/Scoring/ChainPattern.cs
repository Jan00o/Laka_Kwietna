using System;
using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public sealed class ChainPattern : IGoalPattern
    {
        public int Measure(IReadOnlyCollection<HexCoord> elements, int limit)
        {
            var set = new HashSet<HexCoord>(elements);
            var enough = Math.Min(limit, set.Count);
            var visited = new HashSet<HexCoord>();
            var best = 0;

            // direction: kierunek ostatniego kroku (0–5 jak w HexCoord.Directions), -1 przed pierwszym krokiem.
            void Extend(HexCoord at, int direction, int length)
            {
                best = Math.Max(best, length);

                // Pierwszy krok w dowolnym z 6 kierunków; potem tylko skręt o 60° w lewo, prosto albo o 60° w prawo.
                var first = direction < 0 ? 0 : direction + 5;
                var count = direction < 0 ? 6 : 3;
                for (var i = 0; i < count && best < enough; i++)
                {
                    var next = (first + i) % 6;
                    var to = at.Neighbor(next);
                    if (set.Contains(to) && visited.Add(to))
                    {
                        Extend(to, next, length + 1);
                        visited.Remove(to);
                    }
                }
            }

            foreach (var start in set)
            {
                if (best >= enough)
                {
                    break;
                }

                visited.Add(start);
                Extend(start, -1, 1);
                visited.Remove(start);
            }

            return Math.Min(best, limit);
        }
    }
}
