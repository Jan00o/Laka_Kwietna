using System.Collections.Generic;
using LakaKwietna.Core.Content;

namespace LakaKwietna.Core.Scoring
{
    public static class ScoreTable
    {
        public static int PointsFor(IReadOnlyList<ScoreBracket> scoring, int value)
        {
            foreach (var bracket in scoring)
            {
                if (value >= bracket.Min && (!bracket.Max.HasValue || value <= bracket.Max.Value))
                {
                    return bracket.Points;
                }
            }

            return 0;
        }

        public static int Limit(IReadOnlyList<ScoreBracket> scoring)
        {
            if (scoring.Count == 0)
            {
                return int.MaxValue;
            }

            var last = scoring[scoring.Count - 1];
            return last.Max.HasValue ? int.MaxValue : last.Min;
        }
    }
}
