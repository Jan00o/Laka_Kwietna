using System.Collections.Generic;

namespace LakaKwietna.Contracts.Dto
{
    public sealed class CreateGameRequest
    {
        public string PlayerName { get; set; } = string.Empty;

        public int MaxPlayers { get; set; }
    }

    public sealed class JoinGameRequest
    {
        public string JoinCode { get; set; } = string.Empty;

        public string PlayerName { get; set; } = string.Empty;
    }

    public sealed class ReconnectRequest
    {
        public string GameId { get; set; } = string.Empty;

        public string PlayerToken { get; set; } = string.Empty;
    }

    public sealed class ActionResultDto
    {
        public bool Success { get; set; }

        public string? ErrorCode { get; set; }

        public string? ErrorMessage { get; set; }

        public long StateVersion { get; set; }
    }

    public sealed class JoinResultDto
    {
        public bool Success { get; set; }

        public string? ErrorCode { get; set; }

        public string? ErrorMessage { get; set; }

        public string GameId { get; set; } = string.Empty;

        public string JoinCode { get; set; } = string.Empty;

        public string PlayerId { get; set; } = string.Empty;

        public string PlayerToken { get; set; } = string.Empty;

        public LobbyStateDto? Lobby { get; set; }
    }

    public sealed class ReconnectResultDto
    {
        public bool Success { get; set; }

        public string? ErrorCode { get; set; }

        public string? ErrorMessage { get; set; }

        public LobbyStateDto? Lobby { get; set; }

        public GameSnapshotDto? Snapshot { get; set; }
    }

    public sealed class LobbyStateDto
    {
        public string GameId { get; set; } = string.Empty;

        public string JoinCode { get; set; } = string.Empty;

        public string HostPlayerId { get; set; } = string.Empty;

        public int MaxPlayers { get; set; }

        public List<LobbyPlayerDto> Players { get; set; } = new List<LobbyPlayerDto>();

        public bool CanStart { get; set; }
    }

    public sealed class LobbyPlayerDto
    {
        public string PlayerId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public bool IsConnected { get; set; }
    }
}
