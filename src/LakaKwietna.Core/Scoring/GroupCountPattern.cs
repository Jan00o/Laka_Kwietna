using System;
using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public sealed class GroupCountPattern : IGoalPattern
    {
        public int Measure(IReadOnlyCollection<HexCoord> elements, int limit) =>
            Math.Min(Groups.Split(elements).Count, limit);
    }
}
