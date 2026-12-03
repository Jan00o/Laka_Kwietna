using System.Collections.Generic;

namespace LakaKwietna.Contracts.Dto
{
    public sealed class ShopFieldSwappedEventDto
    {
        public long StateVersion { get; set; }

        public string StateHash { get; set; } = string.Empty;

        public string PlayerId { get; set; } = string.Empty;

        public HexCoordDto RemovedInsectAt { get; set; } = new HexCoordDto();

        public ShopFieldDto Field { get; set; } = new ShopFieldDto();

        public int TilePoolRemaining { get; set; }
    }

    public sealed class TurnCompletedEventDto
    {
        public long StateVersion { get; set; }

        public string StateHash { get; set; } = string.Empty;

        public string PlayerId { get; set; } = string.Empty;

        public TurnSubmissionDto Turn { get; set; } = new TurnSubmissionDto();

        public List<MeadowCellDto> ChangedCells { get; set; } = new List<MeadowCellDto>();

        public ShopFieldDto RefilledField { get; set; } = new ShopFieldDto();

        public int TilePoolRemaining { get; set; }

        public int Round { get; set; }

        public string? NextPlayerId { get; set; }
    }

    public sealed class PlayerConnectionChangedEventDto
    {
        public string PlayerId { get; set; } = string.Empty;

        public bool IsConnected { get; set; }
    }
}
