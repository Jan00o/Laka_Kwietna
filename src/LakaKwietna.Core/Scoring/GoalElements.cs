using System.Collections.Generic;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public static class GoalElements
    {
        public static bool Matches(Cell cell, GoalTarget target)
        {
            if (target.Flower.HasValue)
            {
                return cell.Tile?.Color == target.Flower.Value;
            }

            return target.Insect.HasValue && cell.Insect == target.Insect.Value;
        }

        public static HashSet<HexCoord> On(Meadow meadow, GoalTarget target)
        {
            var positions = new HashSet<HexCoord>();
            foreach (var pair in meadow.Cells)
            {
                if (Matches(pair.Value, target))
                {
                    positions.Add(pair.Key);
                }
            }

            return positions;
        }
    }
}
