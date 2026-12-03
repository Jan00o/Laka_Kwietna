using System;
using System.Collections.Generic;

namespace LakaKwietna.Core.Domain
{
    public readonly struct TileKind : IEquatable<TileKind>
    {
        private static readonly TileKind[] AllKinds = CreateAllKinds();

        public TileKind(FlowerColor color, InsectType symbol)
        {
            Color = color;
            Symbol = symbol;
        }

        public FlowerColor Color { get; }

        public InsectType Symbol { get; }

        public static IReadOnlyList<TileKind> All => AllKinds;

        public bool Equals(TileKind other) => Color == other.Color && Symbol == other.Symbol;

        public override bool Equals(object? obj) => obj is TileKind other && Equals(other);

        public override int GetHashCode() => ((int)Color * 3) + (int)Symbol;

        public override string ToString() => $"{Color}/{Symbol}";

        public static bool operator ==(TileKind left, TileKind right) => left.Equals(right);

        public static bool operator !=(TileKind left, TileKind right) => !left.Equals(right);

        private static TileKind[] CreateAllKinds()
        {
            var colors = (FlowerColor[])Enum.GetValues(typeof(FlowerColor));
            var symbols = (InsectType[])Enum.GetValues(typeof(InsectType));
            var kinds = new List<TileKind>();
            foreach (var color in colors)
            {
                foreach (var symbol in symbols)
                {
                    kinds.Add(new TileKind(color, symbol));
                }
            }

            return kinds.ToArray();
        }
    }
}
