using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Scoring
{
    public sealed class PairsPattern : IGoalPattern
    {
        public int Measure(IReadOnlyCollection<HexCoord> elements, int limit) =>
            PieceSearch.MaxPieces(elements, 2, limit);
    }
}
