using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public interface IGoalPattern
    {
        int Measure(IReadOnlyCollection<HexCoord> elements, int limit);
    }
}
