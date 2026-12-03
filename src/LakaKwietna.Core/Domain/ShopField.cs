using System.Collections.Generic;

namespace LakaKwietna.Core.Domain
{
    public sealed class ShopField
    {
        private readonly InsectType?[] _slots;

        internal ShopField(int index, int slotCount)
        {
            Index = index;
            _slots = new InsectType?[slotCount];
        }

        private ShopField(ShopField source)
        {
            Index = source.Index;
            Tile = source.Tile;
            _slots = (InsectType?[])source._slots.Clone();
        }

        public int Index { get; }

        public TileKind? Tile { get; internal set; }

        public IReadOnlyList<InsectType?> Slots => _slots;

        internal void SetSlot(int slot, InsectType? insect) => _slots[slot] = insect;

        internal ShopField Clone() => new ShopField(this);
    }
}
