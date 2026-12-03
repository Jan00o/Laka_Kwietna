using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public static class PersonalGoalMatcher
    {
        public static bool Fits(Cell cell, PatternCellDefinition required) =>
            (!required.Insect.HasValue
                || (cell.IsPollinated && cell.Insect == required.Insect.Value && cell.Tile!.Value.Symbol == required.Insect.Value))
            && (!required.Flower.HasValue || cell.Tile?.Color == required.Flower.Value);

        public static int BestMatchCount(PersonalGoalDefinition goal, Meadow meadow)
        {
            var shape = goal.Cells;
            var rotated = shape.Select(c => new HexCoord(c.Q, c.R)).ToArray();
            var best = 0;
            for (var rotation = 0; rotation < 6 && best < shape.Count; rotation++)
            {
                // Wystarczy sprawdzić przesunięcia, przy których któreś pole kształtu trafia na pasujące pole łąki:
                // bez tego żadne pole nie pasuje.
                var offsets = new HashSet<HexCoord>();
                foreach (var pair in meadow.Cells)
                {
                    for (var i = 0; i < shape.Count; i++)
                    {
                        if (Fits(pair.Value, shape[i]))
                        {
                            offsets.Add(pair.Key - rotated[i]);
                        }
                    }
                }

                foreach (var offset in offsets)
                {
                    var matched = 0;
                    for (var i = 0; i < shape.Count; i++)
                    {
                        if (Fits(meadow[offset + rotated[i]], shape[i]))
                        {
                            matched++;
                        }
                    }

                    best = Math.Max(best, matched);
                }

                for (var i = 0; i < rotated.Length; i++)
                {
                    rotated[i] = rotated[i].RotateClockwise();
                }
            }

            return best;
        }

        public static PersonalGoalOutcome Match(PersonalGoalDefinition goal, Meadow meadow)
        {
            var size = goal.Cells.Count;
            var matched = BestMatchCount(goal, meadow);
            if (size > 0 && matched == size)
            {
                return PersonalGoalOutcome.Full;
            }

            return matched >= 1 && matched == size - 1 ? PersonalGoalOutcome.MissingOne : PersonalGoalOutcome.NotAchieved;
        }

        public static int PointsFor(PersonalGoalDefinition goal, PersonalGoalOutcome outcome)
        {
            switch (outcome)
            {
                case PersonalGoalOutcome.Full:
                    return goal.PointsFull;
                case PersonalGoalOutcome.MissingOne:
                    return goal.PointsMissingOne;
                default:
                    return 0;
            }
        }
    }
}
