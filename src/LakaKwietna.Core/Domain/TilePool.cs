using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Randomness;

namespace LakaKwietna.Core.Domain
{
    public sealed class TilePool
    {
        private readonly List<TileKind> _tiles;
        private readonly IRandomSource _random;

        public TilePool(IEnumerable<TileKind> tiles, IRandomSource random)
        {
            _tiles = tiles.ToList();
            _random = random;
            Shuffle();
        }

        public int Remaining => _tiles.Count;

        public static int CopiesPerKind(GameConfig config, int playerCount, int kindCount)
        {
            if (playerCount < config.MinPlayers || playerCount > config.MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCount));
            }

            var needed = (playerCount * config.Rounds) + config.Shop.FieldCount;
            // Mała poprawka chroni przed błędem zaokrąglenia, np. 4,0000000001 → 5.
            return (int)Math.Ceiling((needed * config.TilePool.SurplusFactor / kindCount) - 1e-9);
        }

        public static TilePool Create(GameConfig config, int playerCount, IReadOnlyCollection<TileKind> kinds, IRandomSource random)
        {
            var copies = CopiesPerKind(config, playerCount, kinds.Count);
            return new TilePool(kinds.SelectMany(kind => Enumerable.Repeat(kind, copies)), random);
        }

        public TileKind? Draw()
        {
            if (_tiles.Count == 0)
            {
                return null;
            }

            var tile = _tiles[0];
            _tiles.RemoveAt(0);
            return tile;
        }

        public void Return(TileKind tile) => _tiles.Insert(_random.Next(_tiles.Count + 1), tile);

        public int Count(TileKind kind) => _tiles.Count(t => t == kind);

        private void Shuffle() => _random.Shuffle(_tiles);
    }
}
