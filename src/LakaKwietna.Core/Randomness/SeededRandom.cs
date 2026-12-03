using System;

namespace LakaKwietna.Core.Randomness
{
    public sealed class SeededRandom : IRandomSource
    {
        private ulong _state;

        public SeededRandom(ulong seed)
        {
            _state = seed;
        }

        public ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                var z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            // Odrzucanie wartości z niepełnego ostatniego przedziału daje rozkład bez obciążenia.
            var bound = (ulong)maxExclusive;
            var threshold = unchecked(0UL - bound) % bound;
            while (true)
            {
                var value = NextUInt64();
                if (value >= threshold)
                {
                    return (int)(value % bound);
                }
            }
        }
    }
}
