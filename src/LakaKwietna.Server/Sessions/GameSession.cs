using System.Security.Cryptography;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Game;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;
using LakaKwietna.Core.Scoring;
using LakaKwietna.Server.Mapping;

namespace LakaKwietna.Server.Sessions;

public sealed class GameSession
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly List<SessionPlayer> _players = [];
    private readonly GameContent _content;
    private readonly IClientChannel _clients;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private readonly int _maxNameLength;
    private readonly Func<ulong> _seedSource;
    private long _lastActivityTicks;
    private int _nextPlayerNumber = 1;

    public GameSession(
        string gameId,
        string joinCode,
        int maxPlayers,
        GameContent content,
        IClientChannel clients,
        TimeProvider time,
        ILogger logger,
        int maxNameLength = 20,
        Func<ulong>? seedSource = null)
    {
        GameId = gameId;
        JoinCode = joinCode;
        MaxPlayers = maxPlayers;
        _content = content;
        _clients = clients;
        _time = time;
        _logger = logger;
        _maxNameLength = maxNameLength;
        _seedSource = seedSource ?? RandomSeed;
        Touch();
    }

    public string GameId { get; }

    public string JoinCode { get; }

    public int MaxPlayers { get; }

    public string HostPlayerId { get; private set; } = string.Empty;

    public GamePhase Phase { get; private set; } = GamePhase.Lobby;

    public GameState? Game { get; private set; }

    public ulong? Seed { get; private set; }

    public GameResult? Result { get; private set; }

    public bool IsAbandoned { get; private set; }

    public DateTimeOffset LastActivity => new(Interlocked.Read(ref _lastActivityTicks), TimeSpan.Zero);

    public IReadOnlyList<SessionPlayer> Players => _players;

    public static string? NormalizeName(string? name, int maxLength)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength ? null : trimmed;
    }

    // ---------- lobby ----------

    public Task<JoinResultDto> JoinAsync(string? playerName, string connectionId) => Locked(async () =>
    {
        var name = NormalizeName(playerName, _maxNameLength);
        if (name is null)
        {
            return JoinFailed(ErrorCodes.InvalidPlayerName, $"Nazwa gracza musi mieć od 1 do {_maxNameLength} znaków.");
        }

        if (Phase != GamePhase.Lobby)
        {
            return JoinFailed(ErrorCodes.GameAlreadyStarted, "Ta gra już się zaczęła.");
        }

        if (_players.Count >= MaxPlayers)
        {
            return JoinFailed(ErrorCodes.GameFull, $"W tej grze jest już {MaxPlayers} graczy.");
        }

        var player = new SessionPlayer($"p{_nextPlayerNumber++}", name, SessionPlayer.NewToken()) { ConnectionId = connectionId };
        _players.Add(player);
        if (HostPlayerId.Length == 0)
        {
            HostPlayerId = player.PlayerId;
        }

        await SendLobbyAsync();
        return new JoinResultDto
        {
            Success = true,
            GameId = GameId,
            JoinCode = JoinCode,
            PlayerId = player.PlayerId,
            PlayerToken = player.Token,
            Lobby = Lobby(),
        };
    });

    public Task<(ReconnectResultDto Result, string? PlayerId)> ReconnectAsync(string? token, string connectionId) => Locked(async () =>
    {
        var player = _players.FirstOrDefault(p => p.HasToken(token));
        if (player is null)
        {
            var failed = new ReconnectResultDto
            {
                ErrorCode = ErrorCodes.InvalidPlayerToken,
                ErrorMessage = "Nieznany token gracza.",
            };
            return (failed, (string?)null);
        }

        player.ConnectionId = connectionId;
        await SendToOthersAsync(player, c => c.PlayerConnectionChanged(new PlayerConnectionChangedEventDto { PlayerId = player.PlayerId, IsConnected = true }));
        if (Phase == GamePhase.Lobby)
        {
            await SendLobbyAsync();
        }

        var result = new ReconnectResultDto
        {
            Success = true,
            Lobby = Phase == GamePhase.Lobby ? Lobby() : null,
            Snapshot = Phase == GamePhase.Lobby ? null : Snapshot(player),
        };
        return (result, player.PlayerId);
    });

    public Task<ActionResultDto> LeaveAsync(string playerId, string connectionId) => Locked(async () =>
    {
        var (player, error) = Caller(playerId, connectionId);
        if (player is null)
        {
            return error!;
        }

        if (Phase == GamePhase.Lobby)
        {
            _players.Remove(player);
            if (HostPlayerId == player.PlayerId)
            {
                HostPlayerId = _players.FirstOrDefault()?.PlayerId ?? string.Empty;
            }

            IsAbandoned = _players.Count == 0;
            await SendLobbyAsync();
        }
        else
        {
            await MarkDisconnectedAsync(player);
        }

        return Ok();
    });

    public Task DisconnectAsync(string playerId, string connectionId) => Locked(async () =>
    {
        var player = _players.FirstOrDefault(p => p.PlayerId == playerId);
        if (player is not null && player.ConnectionId == connectionId)
        {
            await MarkDisconnectedAsync(player);
            if (Phase == GamePhase.Lobby)
            {
                await SendLobbyAsync();
            }
        }

        return true;
    });

    public Task<ActionResultDto> StartAsync(string playerId, string connectionId) => Locked(async () =>
    {
        var (player, error) = Caller(playerId, connectionId);
        if (player is null)
        {
            return error!;
        }

        if (Phase != GamePhase.Lobby)
        {
            return Failed(ErrorCodes.GameAlreadyStarted, "Gra już się zaczęła.");
        }

        if (player.PlayerId != HostPlayerId)
        {
            return Failed(ErrorCodes.NotHost, "Grę może rozpocząć tylko gospodarz.");
        }

        var config = _content.Config;
        if (_players.Count < config.MinPlayers)
        {
            return Failed(ErrorCodes.NotEnoughPlayers, $"Do rozpoczęcia gry potrzeba co najmniej {config.MinPlayers} graczy.");
        }

        if (!GameState.HasEnoughPersonalGoals(_content.PersonalGoals, _players.Count))
        {
            return Failed(
                ErrorCodes.NotEnoughPersonalGoals,
                $"Talia celów osobistych nie wystarczy dla {_players.Count} graczy: każdy potrzebuje jednej większej i jednej mniejszej karty.");
        }

        Seed = _seedSource();
        var infos = _players.Select(p => new PlayerInfo(p.PlayerId, p.Name)).ToList();
        Game = GameState.Start(_content, infos, new SeededRandom(Seed.Value));
        Phase = GamePhase.InProgress;
        _logger.LogInformation("Gra {JoinCode} ({GameId}) rozpoczęta: {Players} graczy, ziarno {Seed}.", JoinCode, GameId, _players.Count, Seed);

        foreach (var receiver in _players.Where(p => p.IsConnected))
        {
            await _clients.Client(receiver.ConnectionId!).GameStarted(Snapshot(receiver));
        }

        return Ok();
    });

    // ---------- rozgrywka ----------

    public Task<ActionResultDto> SwapShopFieldAsync(string playerId, string connectionId, SwapShopFieldRequest? request) => Locked(async () =>
    {
        var (player, game, error) = ActivePlayer(playerId, connectionId, request?.ExpectedStateVersion);
        if (game is null)
        {
            return error!;
        }

        if (request?.FreeInsectAt is null)
        {
            return Failed(ErrorCodes.InvalidRequest, "Brakuje pola z wolnym owadem.");
        }

        var at = DtoMapper.ToCore(request.FreeInsectAt);
        var violation = game.CheckSwap(player!.PlayerId, at, request.FieldIndex);
        if (violation is not null)
        {
            return Failed(violation);
        }

        game.SwapShopField(player.PlayerId, at, request.FieldIndex);
        var swapped = new ShopFieldSwappedEventDto
        {
            StateVersion = game.StateVersion,
            StateHash = StateHash(),
            PlayerId = player.PlayerId,
            RemovedInsectAt = request.FreeInsectAt,
            Field = DtoMapper.ToDto(game.Shop, request.FieldIndex),
            TilePoolRemaining = game.Pool.Remaining,
        };
        await SendToAllAsync(c => c.ShopFieldSwapped(swapped));
        return Ok();
    });

    public Task<ActionResultDto> SubmitTurnAsync(string playerId, string connectionId, TurnSubmissionDto? turn) => Locked(async () =>
    {
        var (player, game, error) = ActivePlayer(playerId, connectionId, turn?.ExpectedStateVersion);
        if (game is null)
        {
            return error!;
        }

        var plan = DtoMapper.ToCore(turn);
        if (plan is null)
        {
            return Failed(ErrorCodes.InvalidRequest, "Brakuje pola, na którym ma leżeć kafelek.");
        }

        var violation = game.CheckTurn(player!.PlayerId, plan);
        if (violation is not null)
        {
            return Failed(violation);
        }

        var before = game.FindPlayer(player.PlayerId)!.Meadow;
        game.PlayTurn(player.PlayerId, plan);
        var completed = new TurnCompletedEventDto
        {
            StateVersion = game.StateVersion,
            StateHash = StateHash(),
            PlayerId = player.PlayerId,
            Turn = new TurnSubmissionDto
            {
                ExpectedStateVersion = turn!.ExpectedStateVersion,
                FieldIndex = turn.FieldIndex,
                FlowerAt = turn.FlowerAt,
                DisplacedInsectTo = turn.DisplacedInsectTo,
                Insects = turn.Insects ?? [],
            },
            ChangedCells = DtoMapper.ChangedCells(before, game.FindPlayer(player.PlayerId)!.Meadow),
            RefilledField = DtoMapper.ToDto(game.Shop, plan.FieldIndex),
            TilePoolRemaining = game.Pool.Remaining,
            Round = game.Round,
            NextPlayerId = game.CurrentPlayer?.PlayerId,
        };
        await SendToAllAsync(c => c.TurnCompleted(completed));

        if (game.IsFinished)
        {
            Phase = GamePhase.Finished;
            Result = ScoreCalculator.ScoreGame(game);
            _logger.LogInformation("Gra {JoinCode} zakończona; wygrali: {Winners}.", JoinCode, string.Join(", ", Result.WinnerIds));
            var result = DtoMapper.ToDto(Result);
            await SendToAllAsync(c => c.GameFinished(result));
        }

        return Ok();
    });

    public Task SharePreviewAsync(string playerId, string connectionId, TurnPreviewDto? preview) => Locked(async () =>
    {
        var (player, game, _) = ActivePlayer(playerId, connectionId, expectedVersion: null);
        if (game is not null && preview is not null)
        {
            preview.PlayerId = player!.PlayerId;
            preview.Insects ??= [];
            await SendToOthersAsync(player, c => c.TurnPreviewShared(preview));
        }

        return true;
    });

    public Task<GameSnapshotDto?> GetSnapshotAsync(string playerId, string connectionId) => Locked(() =>
    {
        var (player, _) = Caller(playerId, connectionId);
        return Task.FromResult(player is null ? null : Snapshot(player));
    });

    // ---------- widoki stanu ----------

    public LobbyStateDto Lobby()
    {
        var config = _content.Config;
        return new LobbyStateDto
        {
            GameId = GameId,
            JoinCode = JoinCode,
            HostPlayerId = HostPlayerId,
            MaxPlayers = MaxPlayers,
            Players = _players.Select(p => new LobbyPlayerDto { PlayerId = p.PlayerId, Name = p.Name, IsConnected = p.IsConnected }).ToList(),
            CanStart = Phase == GamePhase.Lobby
                && _players.Count >= config.MinPlayers
                && GameState.HasEnoughPersonalGoals(_content.PersonalGoals, _players.Count),
        };
    }

    public GameSnapshotDto Snapshot(SessionPlayer viewer)
    {
        var snapshot = new GameSnapshotDto
        {
            GameId = GameId,
            YourPlayerId = viewer.PlayerId,
            Phase = Phase,
            Rounds = _content.Config.Rounds,
            Config = _content.Config,
        };

        if (Game is null)
        {
            snapshot.Players = _players
                .Select((p, seat) => new PlayerStateDto { PlayerId = p.PlayerId, Name = p.Name, SeatOrder = seat, IsConnected = p.IsConnected })
                .ToList();
        }
        else
        {
            snapshot.StateVersion = Game.StateVersion;
            snapshot.Round = Game.Round;
            snapshot.CurrentPlayerId = Game.CurrentPlayer?.PlayerId;
            snapshot.ShopSwapsUsedThisTurn = Game.ShopSwapsUsedThisTurn;
            snapshot.Players = Game.Players.Select(p => new PlayerStateDto
            {
                PlayerId = p.PlayerId,
                Name = p.Name,
                SeatOrder = p.SeatOrder,
                IsConnected = _players.First(s => s.PlayerId == p.PlayerId).IsConnected,
                Meadow = DtoMapper.ToDto(p.Meadow),
                PersonalGoals = p.PersonalGoals.ToList(),
            }).ToList();
            snapshot.Shop = DtoMapper.ToDto(Game.Shop);
            snapshot.TilePoolRemaining = Game.Pool.Remaining;
            snapshot.ActiveGoalCards = Game.ActiveGoalCards.ToList();
            snapshot.Result = Result is null ? null : DtoMapper.ToDto(Result);
        }

        snapshot.StateHash = StateHasher.Compute(snapshot);
        return snapshot;
    }

    // ---------- pomocnicze ----------

    private static ulong RandomSeed() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));

    private string StateHash() => StateHasher.Compute(Snapshot(_players[0]));

    private (SessionPlayer? Player, ActionResultDto? Error) Caller(string playerId, string connectionId)
    {
        var player = _players.FirstOrDefault(p => p.PlayerId == playerId);
        if (player is null)
        {
            return (null, Failed(ErrorCodes.GameNotFound, "Nie jesteś w tej grze."));
        }

        return player.ConnectionId == connectionId
            ? (player, null)
            : (null, Failed(ErrorCodes.ConnectionReplaced, "To połączenie zostało zastąpione nowym. Połącz się ponownie."));
    }

    private (SessionPlayer? Player, GameState? Game, ActionResultDto? Error) ActivePlayer(string playerId, string connectionId, long? expectedVersion)
    {
        var (player, error) = Caller(playerId, connectionId);
        if (player is null)
        {
            return (null, null, error);
        }

        if (Game is null || Game.IsFinished)
        {
            return (player, null, Failed(ErrorCodes.GameNotInProgress, Game is null ? "Gra jeszcze się nie zaczęła." : "Gra się zakończyła."));
        }

        var current = Game.CurrentPlayer!;
        if (current.PlayerId != player.PlayerId)
        {
            return (player, null, Failed(ErrorCodes.NotYourTurn, $"Teraz jest tura gracza {current.Name}."));
        }

        if (expectedVersion.HasValue && expectedVersion.Value != Game.StateVersion)
        {
            return (player, null, Failed(ErrorCodes.StaleState, $"Stan gry zmienił się (wersja {Game.StateVersion}); pobierz aktualny stan."));
        }

        return (player, Game, null);
    }

    private async Task MarkDisconnectedAsync(SessionPlayer player)
    {
        player.ConnectionId = null;
        await SendToOthersAsync(player, c => c.PlayerConnectionChanged(new PlayerConnectionChangedEventDto { PlayerId = player.PlayerId, IsConnected = false }));
    }

    private async Task SendLobbyAsync()
    {
        var lobby = Lobby();
        await SendToAllAsync(c => c.LobbyUpdated(lobby));
    }

    private Task SendToAllAsync(Func<IGameClient, Task> send) => SendAsync(_players.Where(p => p.IsConnected), send);

    private Task SendToOthersAsync(SessionPlayer except, Func<IGameClient, Task> send) =>
        SendAsync(_players.Where(p => p.IsConnected && p != except), send);

    private async Task SendAsync(IEnumerable<SessionPlayer> receivers, Func<IGameClient, Task> send)
    {
        foreach (var receiver in receivers.ToList())
        {
            await send(_clients.Client(receiver.ConnectionId!));
        }
    }

    private ActionResultDto Ok() => new() { Success = true, StateVersion = Game?.StateVersion ?? 0 };

    private ActionResultDto Failed(string code, string message) =>
        new() { Success = false, ErrorCode = code, ErrorMessage = message, StateVersion = Game?.StateVersion ?? 0 };

    private ActionResultDto Failed(RuleViolation violation) => Failed(violation.Code, $"{violation.RuleId}: {violation.Message}");

    private static JoinResultDto JoinFailed(string code, string message) => new() { ErrorCode = code, ErrorMessage = message };

    private void Touch() => Interlocked.Exchange(ref _lastActivityTicks, _time.GetUtcNow().UtcTicks);

    private async Task<T> Locked<T>(Func<Task<T>> action)
    {
        await _lock.WaitAsync();
        try
        {
            Touch();
            return await action();
        }
        finally
        {
            _lock.Release();
        }
    }
}
