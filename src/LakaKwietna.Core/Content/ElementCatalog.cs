using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Content
{
    public sealed class ElementCatalog
    {
        public List<FlowerColorInfo> FlowerColors { get; set; } = new List<FlowerColorInfo>();

        public List<InsectTypeInfo> InsectTypes { get; set; } = new List<InsectTypeInfo>();
    }

    public sealed class FlowerColorInfo
    {
        public FlowerColor Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string UiColor { get; set; } = string.Empty;
    }

    public sealed class InsectTypeInfo
    {
        public InsectType Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string UiColor { get; set; } = string.Empty;
    }

    public sealed class TileKindDefinition
    {
        public string Id { get; set; } = string.Empty;

        public FlowerColor Color { get; set; }

        public InsectType Symbol { get; set; }

        public TileKind ToTileKind() => new TileKind(Color, Symbol);
    }
}
