using System.Collections.Generic;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Contracts.Dto
{
    public enum GamePhase
    {
        Lobby,
        InProgress,
        Finished,
    }

    public sealed class HexCoordDto
    {
        public int Q { get; set; }

        public int R { get; set; }
    }

    public sealed class TileKindDto
    {
        public FlowerColor Color { get; set; }

        public InsectType Symbol { get; set; }
    }

    public sealed class MeadowCellDto
    {
        public int Q { get; set; }

        public int R { get; set; }

        public TileKindDto? Tile { get; set; }

        public InsectType? Insect { get; set; }
    }

    public sealed class PlayerStateDto
    {
        public string PlayerId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int SeatOrder { get; set; }

        public bool IsConnected { get; set; }

        public List<MeadowCellDto> Meadow { get; set; } = new List<MeadowCellDto>();

        public List<PersonalGoalDefinition> PersonalGoals { get; set; } = new List<PersonalGoalDefinition>();
    }

    public sealed class ShopDto
    {
        public List<ShopFieldDto> Fields { get; set; } = new List<ShopFieldDto>();
    }

    public sealed class ShopFieldDto
    {
        public int Index { get; set; }

        public TileKindDto? Tile { get; set; }

        public List<ShopSlotDto> Slots { get; set; } = new List<ShopSlotDto>();
    }

    public sealed class ShopSlotDto
    {
        public int Index { get; set; }

        public InsectType? Insect { get; set; }

        public int Cost { get; set; }
    }

    public sealed class GameSnapshotDto
    {
        public string GameId { get; set; } = string.Empty;

        public string YourPlayerId { get; set; } = string.Empty;

        public GamePhase Phase { get; set; }

        public long StateVersion { get; set; }

        public string StateHash { get; set; } = string.Empty;

        public int Round { get; set; }

        public int Rounds { get; set; }

        public string? CurrentPlayerId { get; set; }

        public int ShopSwapsUsedThisTurn { get; set; }

        public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

        public ShopDto Shop { get; set; } = new ShopDto();

        public int TilePoolRemaining { get; set; }

        public GameConfig Config { get; set; } = new GameConfig();

        public List<GoalCardDefinition> ActiveGoalCards { get; set; } = new List<GoalCardDefinition>();

        public GameResultDto? Result { get; set; }
    }
}
