using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    internal static class PieceSearch
    {
        public const int MaxGroupSize = 64;

        public static int MaxPieces(IReadOnlyCollection<HexCoord> elements, int size, int limit)
        {
            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            var total = 0;
            foreach (var group in Groups.Split(elements))
            {
                if (total >= limit)
                {
                    break;
                }

                total += MaxPiecesInGroup(group, size);
            }

            return Math.Min(total, limit);
        }

        private static int MaxPiecesInGroup(List<HexCoord> group, int size)
        {
            if (group.Count < size)
            {
                return 0;
            }

            if (group.Count > MaxGroupSize)
            {
                throw new ArgumentException($"Grupa ma {group.Count} elementów; obsługiwane jest najwyżej {MaxGroupSize}.", nameof(group));
            }

            // Numeracja wierszami: sąsiedzi mają bliskie numery, więc masek wolnych elementów jest niewiele.
            var cells = group.OrderBy(c => c.R).ThenBy(c => c.Q).ToList();
            var index = new Dictionary<HexCoord, int>();
            for (var i = 0; i < cells.Count; i++)
            {
                index[cells[i]] = i;
            }

            var neighbors = cells
                .Select(c => c.Neighbors().Where(index.ContainsKey).Select(n => index[n]).ToArray())
                .ToArray();
            var pieces = new List<ulong>[cells.Count];
            for (var v = 0; v < cells.Count; v++)
            {
                pieces[v] = PiecesStartingAt(v, size, neighbors);
            }

            var all = cells.Count == 64 ? ulong.MaxValue : (1UL << cells.Count) - 1;
            return Best(all, size, pieces, new Dictionary<ulong, int>());
        }

        private static List<ulong> PiecesStartingAt(int v, int size, int[][] neighbors)
        {
            var found = new HashSet<ulong>();

            void Grow(ulong piece, int count)
            {
                if (count == size)
                {
                    found.Add(piece);
                    return;
                }

                for (var member = v; member < neighbors.Length; member++)
                {
                    if ((piece & (1UL << member)) == 0)
                    {
                        continue;
                    }

                    foreach (var n in neighbors[member])
                    {
                        var bit = 1UL << n;
                        if (n > v && (piece & bit) == 0)
                        {
                            Grow(piece | bit, count + 1);
                        }
                    }
                }
            }

            Grow(1UL << v, 1);
            return found.ToList();
        }

        private static int Best(ulong free, int size, List<ulong>[] pieces, Dictionary<ulong, int> memo)
        {
            var upper = BitCount(free) / size;
            if (upper == 0)
            {
                return 0;
            }

            if (memo.TryGetValue(free, out var known))
            {
                return known;
            }

            var v = 0;
            while ((free & (1UL << v)) == 0)
            {
                v++;
            }

            // Najpierw element v w każdym możliwym kawałku, potem v bez kawałka.
            var best = 0;
            foreach (var piece in pieces[v])
            {
                if (best == upper)
                {
                    break;
                }

                if ((piece & free) == piece)
                {
                    best = Math.Max(best, 1 + Best(free & ~piece, size, pieces, memo));
                }
            }

            if (best < upper)
            {
                best = Math.Max(best, Best(free & ~(1UL << v), size, pieces, memo));
            }

            memo[free] = best;
            return best;
        }

        private static int BitCount(ulong value)
        {
            var count = 0;
            while (value != 0)
            {
                value &= value - 1;
                count++;
            }

            return count;
        }
    }
}
