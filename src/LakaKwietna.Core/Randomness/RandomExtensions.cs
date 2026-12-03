using System.Collections.Generic;

namespace LakaKwietna.Core.Randomness
{
    public static class RandomExtensions
    {
        public static void Shuffle<T>(this IRandomSource random, IList<T> items)
        {
            for (var i = items.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
