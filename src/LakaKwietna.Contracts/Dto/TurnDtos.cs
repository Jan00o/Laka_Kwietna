using System.Collections.Generic;

namespace LakaKwietna.Contracts.Dto
{
    public sealed class SwapShopFieldRequest
    {
        public long ExpectedStateVersion { get; set; }

        public HexCoordDto FreeInsectAt { get; set; } = new HexCoordDto();

        public int FieldIndex { get; set; }
    }

    public sealed class TurnSubmissionDto
    {
        public long ExpectedStateVersion { get; set; }

        public int FieldIndex { get; set; }

        public HexCoordDto FlowerAt { get; set; } = new HexCoordDto();

        public HexCoordDto? DisplacedInsectTo { get; set; }

        public List<InsectPlacementDto> Insects { get; set; } = new List<InsectPlacementDto>();
    }

    public sealed class InsectPlacementDto
    {
        public int SlotIndex { get; set; }

        public HexCoordDto? Target { get; set; }
    }

    public sealed class TurnPreviewDto
    {
        public string PlayerId { get; set; } = string.Empty;

        public int? FieldIndex { get; set; }

        public HexCoordDto? FlowerAt { get; set; }

        public HexCoordDto? DisplacedInsectTo { get; set; }

        public List<InsectPlacementDto> Insects { get; set; } = new List<InsectPlacementDto>();
    }
}
