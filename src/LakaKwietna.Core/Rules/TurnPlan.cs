using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Rules
{
    public readonly struct InsectPlacement
    {
        public InsectPlacement(int slotIndex, HexCoord? target)
        {
            SlotIndex = slotIndex;
            Target = target;
        }

        public int SlotIndex { get; }

        public HexCoord? Target { get; }

        public static InsectPlacement Discard(int slotIndex) => new InsectPlacement(slotIndex, null);
    }

    public sealed class TurnPlan
    {
        public TurnPlan(int fieldIndex, HexCoord flowerAt, HexCoord? displacedInsectTo = null, IEnumerable<InsectPlacement>? insects = null)
        {
            FieldIndex = fieldIndex;
            FlowerAt = flowerAt;
            DisplacedInsectTo = displacedInsectTo;
            Insects = (insects ?? Enumerable.Empty<InsectPlacement>()).ToList();
        }

        public int FieldIndex { get; }

        public HexCoord FlowerAt { get; }

        public HexCoord? DisplacedInsectTo { get; }

        public IReadOnlyList<InsectPlacement> Insects { get; }
    }

    public sealed class TurnOutcome
    {
        public TurnOutcome(Meadow meadow, Shop shop, TileKind tile, IReadOnlyList<InsectType> takenInsects, int pollinations)
        {
            Meadow = meadow;
            Shop = shop;
            Tile = tile;
            TakenInsects = takenInsects;
            Pollinations = pollinations;
        }

        public Meadow Meadow { get; }

        public Shop Shop { get; }

        public TileKind Tile { get; }

        public IReadOnlyList<InsectType> TakenInsects { get; }

        public int Pollinations { get; }
    }
}
