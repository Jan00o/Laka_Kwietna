using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    internal static class Groups
    {
        public static List<List<HexCoord>> Split(IEnumerable<HexCoord> elements)
        {
            var remaining = new HashSet<HexCoord>(elements);
            var groups = new List<List<HexCoord>>();
            var queue = new Queue<HexCoord>();
            foreach (var start in new List<HexCoord>(remaining))
            {
                if (!remaining.Remove(start))
                {
                    continue;
                }

                var group = new List<HexCoord>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    var at = queue.Dequeue();
                    group.Add(at);
                    foreach (var neighbor in at.Neighbors())
                    {
                        if (remaining.Remove(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                    }
                }

                groups.Add(group);
            }

            return groups;
        }
    }
}
