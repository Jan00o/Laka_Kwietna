using System;

namespace LakaKwietna.Core.Domain
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public Cell(TileKind? tile, InsectType? insect)
        {
            Tile = tile;
            Insect = insect;
        }

        public TileKind? Tile { get; }

        public InsectType? Insect { get; }

        public bool HasFlower => Tile.HasValue;

        public bool HasInsect => Insect.HasValue;

        public bool IsEmpty => !HasFlower && !HasInsect;

        public bool IsPollinated => HasFlower && HasInsect;

        public bool IsFreeInsect => !HasFlower && HasInsect;

        public InsectType? ActiveSymbol => HasFlower && !HasInsect ? Tile!.Value.Symbol : (InsectType?)null;

        public Cell WithTile(TileKind tile) => new Cell(tile, Insect);

        public Cell WithInsect(InsectType? insect) => new Cell(Tile, insect);

        public bool Equals(Cell other) => Nullable.Equals(Tile, other.Tile) && Insect == other.Insect;

        public override bool Equals(object? obj) => obj is Cell other && Equals(other);

        public override int GetHashCode() => ((Tile?.GetHashCode() ?? -1) * 31) + ((int?)Insect ?? -1);

        public override string ToString() => $"[{Tile?.ToString() ?? "-"} | {Insect?.ToString() ?? "-"}]";
    }
}
