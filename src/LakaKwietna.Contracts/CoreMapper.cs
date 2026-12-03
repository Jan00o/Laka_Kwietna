using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;

namespace LakaKwietna.Contracts
{
    public static class CoreMapper
    {
        public static HexCoord ToCore(HexCoordDto at) => new HexCoord(at.Q, at.R);

        public static HexCoordDto ToDto(HexCoord at) => new HexCoordDto { Q = at.Q, R = at.R };

        public static TileKind? ToCore(TileKindDto? tile) =>
            tile == null ? (TileKind?)null : new TileKind(tile.Color, tile.Symbol);

        public static Meadow ToMeadow(IEnumerable<MeadowCellDto> cells, int radius) =>
            Meadow.Restore(radius, cells.Select(c => new KeyValuePair<HexCoord, Cell>(new HexCoord(c.Q, c.R), new Cell(ToCore(c.Tile), c.Insect))));

        public static Shop ToShop(ShopDto shop, ShopConfig config)
        {
            var fields = shop.Fields.OrderBy(f => f.Index).ToList();
            var tiles = fields.Select(f => ToCore(f.Tile)).ToList();
            var slots = fields
                .Select(f => (IReadOnlyList<InsectType?>)f.Slots.OrderBy(s => s.Index).Select(s => s.Insect).ToList())
                .ToList();
            return Shop.Restore(config, tiles, slots);
        }

        public static TurnSubmissionDto ToDto(TurnPlan plan, long expectedVersion) => new TurnSubmissionDto
        {
            ExpectedStateVersion = expectedVersion,
            FieldIndex = plan.FieldIndex,
            FlowerAt = ToDto(plan.FlowerAt),
            DisplacedInsectTo = plan.DisplacedInsectTo is HexCoord to ? ToDto(to) : null,
            Insects = plan.Insects.Select(ToDto).ToList(),
        };

        public static InsectPlacementDto ToDto(InsectPlacement placement) => new InsectPlacementDto
        {
            SlotIndex = placement.SlotIndex,
            Target = placement.Target is HexCoord target ? ToDto(target) : null,
        };

        public static TurnPlan? ToPlan(TurnPreviewDto preview)
        {
            if (!preview.FieldIndex.HasValue || preview.FlowerAt == null)
            {
                return null;
            }

            var insects = (preview.Insects ?? new List<InsectPlacementDto>())
                .Select(i => new InsectPlacement(i.SlotIndex, i.Target == null ? (HexCoord?)null : ToCore(i.Target)));
            var displaced = preview.DisplacedInsectTo == null ? (HexCoord?)null : ToCore(preview.DisplacedInsectTo);
            return new TurnPlan(preview.FieldIndex.Value, ToCore(preview.FlowerAt), displaced, insects);
        }
    }
}
