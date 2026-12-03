using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Server.Sessions;
using Microsoft.AspNetCore.SignalR;

namespace LakaKwietna.Server.Hubs;

public sealed class GameHub(SessionManager sessions) : Hub<IGameClient>, IGameHub
{
    private const string GameIdKey = "gameId";
    private const string PlayerIdKey = "playerId";

    public async Task<JoinResultDto> CreateGame(CreateGameRequest request)
    {
        await LeaveCurrentAsync();
        var result = await sessions.CreateAsync(request, Context.ConnectionId);
        Bind(result.Success ? result.GameId : null, result.PlayerId);
        return result;
    }

    public async Task<JoinResultDto> JoinGame(JoinGameRequest request)
    {
        var session = sessions.FindByCode(request?.JoinCode);
        if (session is null)
        {
            return new JoinResultDto { ErrorCode = ErrorCodes.GameNotFound, ErrorMessage = "Nie ma gry o takim kodzie." };
        }

        await LeaveCurrentAsync();
        var result = await session.JoinAsync(request!.PlayerName, Context.ConnectionId);
        Bind(result.Success ? result.GameId : null, result.PlayerId);
        return result;
    }

    public async Task<ReconnectResultDto> Reconnect(ReconnectRequest request)
    {
        var session = sessions.FindById(request?.GameId);
        if (session is null)
        {
            return new ReconnectResultDto { ErrorCode = ErrorCodes.GameNotFound, ErrorMessage = "Ta gra już nie istnieje." };
        }

        var (result, playerId) = await session.ReconnectAsync(request!.PlayerToken, Context.ConnectionId);
        if (result.Success)
        {
            Bind(session.GameId, playerId);
        }

        return result;
    }

    public async Task<ActionResultDto> LeaveGame()
    {
        var (session, playerId) = Current();
        if (session is null)
        {
            return NotInGame();
        }

        var result = await session.LeaveAsync(playerId!, Context.ConnectionId);
        if (result.Success)
        {
            Bind(null, null);
            if (session.IsAbandoned)
            {
                sessions.Remove(session.GameId);
            }
        }

        return result;
    }

    public Task<ActionResultDto> StartGame()
    {
        var (session, playerId) = Current();
        return session is null ? Task.FromResult(NotInGame()) : session.StartAsync(playerId!, Context.ConnectionId);
    }

    public Task<ActionResultDto> SwapShopField(SwapShopFieldRequest request)
    {
        var (session, playerId) = Current();
        return session is null ? Task.FromResult(NotInGame()) : session.SwapShopFieldAsync(playerId!, Context.ConnectionId, request);
    }

    public Task<ActionResultDto> SubmitTurn(TurnSubmissionDto turn)
    {
        var (session, playerId) = Current();
        return session is null ? Task.FromResult(NotInGame()) : session.SubmitTurnAsync(playerId!, Context.ConnectionId, turn);
    }

    public Task ShareTurnPreview(TurnPreviewDto preview)
    {
        var (session, playerId) = Current();
        return session is null ? Task.CompletedTask : session.SharePreviewAsync(playerId!, Context.ConnectionId, preview);
    }

    public async Task<GameSnapshotDto> GetSnapshot()
    {
        var (session, playerId) = Current();
        var snapshot = session is null ? null : await session.GetSnapshotAsync(playerId!, Context.ConnectionId);
        return snapshot ?? throw new HubException("Nie jesteś w żadnej grze albo to połączenie zostało zastąpione nowym.");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var (session, playerId) = Current();
        if (session is not null)
        {
            await session.DisconnectAsync(playerId!, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private (GameSession? Session, string? PlayerId) Current()
    {
        var session = sessions.FindById(Context.Items.TryGetValue(GameIdKey, out var id) ? id as string : null);
        var playerId = Context.Items.TryGetValue(PlayerIdKey, out var player) ? player as string : null;
        return session is null || playerId is null ? (null, null) : (session, playerId);
    }

    private void Bind(string? gameId, string? playerId)
    {
        if (gameId is null || string.IsNullOrEmpty(playerId))
        {
            Context.Items.Remove(GameIdKey);
            Context.Items.Remove(PlayerIdKey);
            return;
        }

        Context.Items[GameIdKey] = gameId;
        Context.Items[PlayerIdKey] = playerId;
    }

    private async Task LeaveCurrentAsync()
    {
        if (Current().Session is not null)
        {
            await LeaveGame();
        }
    }

    private static ActionResultDto NotInGame() =>
        new() { Success = false, ErrorCode = ErrorCodes.GameNotFound, ErrorMessage = "Nie jesteś w żadnej grze." };
}
