using System.Collections.Concurrent;
using System.Security.Cryptography;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using Microsoft.Extensions.Options;

namespace LakaKwietna.Server.Sessions;

public sealed class SessionManager(
    GameContent content,
    IClientChannel clients,
    IOptions<GameSessionOptions> options,
    TimeProvider time,
    ILoggerFactory loggers,
    Func<ulong>? seedSource = null)
{
    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public const int CodeLength = 5;

    private readonly ConcurrentDictionary<string, GameSession> _sessions = new();
    private readonly object _createLock = new();
    private readonly ILogger _logger = loggers.CreateLogger<SessionManager>();

    public GameSessionOptions Options { get; } = options.Value;

    public int Count => _sessions.Count;

    public IReadOnlyCollection<GameSession> Sessions => _sessions.Values.ToList();

    public async Task<JoinResultDto> CreateAsync(CreateGameRequest? request, string connectionId)
    {
        var config = content.Config;
        if (GameSession.NormalizeName(request?.PlayerName, Options.MaxNameLength) is null)
        {
            return Failed(ErrorCodes.InvalidPlayerName, $"Nazwa gracza musi mieć od 1 do {Options.MaxNameLength} znaków.");
        }

        if (request!.MaxPlayers < config.MinPlayers || request.MaxPlayers > config.MaxPlayers)
        {
            return Failed(ErrorCodes.InvalidMaxPlayers, $"Liczba graczy musi wynosić od {config.MinPlayers} do {config.MaxPlayers}.");
        }

        GameSession session;
        lock (_createLock)
        {
            if (_sessions.Count >= Options.MaxSessions)
            {
                return Failed(ErrorCodes.ServerFull, "Serwer jest pełny, spróbuj za chwilę.");
            }

            session = new GameSession(
                Guid.NewGuid().ToString("N"),
                NewUniqueCode(),
                request.MaxPlayers,
                content,
                clients,
                time,
                loggers.CreateLogger<GameSession>(),
                Options.MaxNameLength,
                seedSource);
            _sessions[session.GameId] = session;
        }

        _logger.LogInformation("Utworzono grę {JoinCode} ({GameId}); partii na serwerze: {Count}.", session.JoinCode, session.GameId, Count);
        return await session.JoinAsync(request.PlayerName, connectionId);
    }

    public GameSession? FindById(string? gameId) =>
        gameId is not null && _sessions.TryGetValue(gameId, out var session) ? session : null;

    public GameSession? FindByCode(string? joinCode)
    {
        var code = joinCode?.Trim().ToUpperInvariant();
        return code is null ? null : _sessions.Values.FirstOrDefault(s => s.JoinCode == code);
    }

    public void Remove(string gameId)
    {
        if (_sessions.TryRemove(gameId, out var session))
        {
            _logger.LogInformation("Zamknięto grę {JoinCode} ({GameId}).", session.JoinCode, gameId);
        }
    }

    public IReadOnlyList<GameSession> RemoveIdle()
    {
        var limit = time.GetUtcNow() - Options.IdleTimeout;
        var idle = _sessions.Values.Where(s => s.LastActivity < limit).ToList();
        foreach (var session in idle)
        {
            Remove(session.GameId);
        }

        return idle;
    }

    private string NewUniqueCode()
    {
        while (true)
        {
            var code = new string(Enumerable.Range(0, CodeLength)
                .Select(_ => CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)])
                .ToArray());
            if (_sessions.Values.All(s => s.JoinCode != code))
            {
                return code;
            }
        }
    }

    private static JoinResultDto Failed(string code, string message) => new() { ErrorCode = code, ErrorMessage = message };
}
