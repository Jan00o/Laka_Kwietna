using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Server.Sessions;
using LakaKwietna.Tests.Content;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Server;

public class GameSessionTests
{
    private readonly RecordingClientChannel _clients = new();
    private readonly ManualTimeProvider _time = new();

    private SessionManager Manager(int maxSessions = 20, int personalGoals = 10, ulong? seed = null)
    {
        var content = RepositoryContent.Load();
        content.PersonalGoals = PersonalGoals(personalGoals);

        var options = Options.Create(new GameSessionOptions { MaxSessions = maxSessions });
        return new SessionManager(content, _clients, options, _time, NullLoggerFactory.Instance, seed is null ? null : () => seed.Value);
    }

    private async Task<(SessionManager Manager, GameSession Session, List<JoinResultDto> Joined)> Lobby(
        int players, int maxPlayers = 5, int personalGoals = 10, ulong? seed = null)
    {
        var manager = Manager(personalGoals: personalGoals, seed: seed);
        var host = await manager.CreateAsync(new CreateGameRequest { PlayerName = "Ania", MaxPlayers = maxPlayers }, "c1");
        Assert.True(host.Success, host.ErrorMessage);
        var session = manager.FindById(host.GameId)!;
        var joined = new List<JoinResultDto> { host };
        for (var i = 2; i <= players; i++)
        {
            joined.Add(await session.JoinAsync($"Gracz {i}", $"c{i}"));
        }

        return (manager, session, joined);
    }

    private async Task<GameSession> Started(int players)
    {
        var (_, session, _) = await Lobby(players);
        var started = await session.StartAsync("p1", "c1");
        Assert.True(started.Success, started.ErrorMessage);
        return session;
    }

    private static string ConnectionOf(string playerId) => "c" + playerId[1..];

    private static Task<ActionResultDto> SimpleTurn(GameSession session, long? version = null)
    {
        var player = session.Game!.CurrentPlayer!;
        var turn = new TurnSubmissionDto
        {
            ExpectedStateVersion = version ?? session.Game.StateVersion,
            FieldIndex = 0,
            FlowerAt = new HexCoordDto { Q = player.TurnsPlayed, R = 0 },
        };
        return session.SubmitTurnAsync(player.PlayerId, ConnectionOf(player.PlayerId), turn);
    }

    [Fact]
    public async Task CreatorBecomesTheHostOfANewLobby() // UC1
    {
        var (_, session, joined) = await Lobby(1);
        var host = joined[0];

        Assert.Equal("p1", host.PlayerId);
        Assert.Equal(SessionManager.CodeLength, host.JoinCode.Length);
        Assert.All(host.JoinCode, c => Assert.Contains(c, SessionManager.CodeAlphabet));
        Assert.True(host.PlayerToken.Length >= 40);
        Assert.Equal("p1", host.Lobby!.HostPlayerId);
        Assert.False(host.Lobby.CanStart);
        Assert.Equal(GamePhase.Lobby, session.Phase);
    }

    [Theory]
    [InlineData("", 3, ErrorCodes.InvalidPlayerName)]
    [InlineData("   ", 3, ErrorCodes.InvalidPlayerName)]
    [InlineData("Bardzo długa nazwa gracza", 3, ErrorCodes.InvalidPlayerName)]
    [InlineData("Ania", 1, ErrorCodes.InvalidMaxPlayers)]
    [InlineData("Ania", 6, ErrorCodes.InvalidMaxPlayers)]
    public async Task CreateChecksNameAndPlayerCount(string name, int maxPlayers, string error) // WF1
    {
        var manager = Manager();

        var result = await manager.CreateAsync(new CreateGameRequest { PlayerName = name, MaxPlayers = maxPlayers }, "c1");

        Assert.False(result.Success);
        Assert.Equal(error, result.ErrorCode);
        Assert.Equal(0, manager.Count);
    }

    [Fact]
    public async Task ServerRunsAtMostTheConfiguredNumberOfGames() // WNF14
    {
        var manager = Manager(maxSessions: 2);
        var request = new CreateGameRequest { PlayerName = "Ania", MaxPlayers = 2 };

        await manager.CreateAsync(request, "c1");
        await manager.CreateAsync(request, "c2");
        var third = await manager.CreateAsync(request, "c3");

        Assert.Equal(ErrorCodes.ServerFull, third.ErrorCode);
        Assert.Equal(2, manager.Count);
    }

    [Fact]
    public async Task JoiningByCodeIgnoresCaseAndUpdatesTheLobbyForEveryone() // UC2
    {
        var (manager, session, joined) = await Lobby(1);

        var found = manager.FindByCode(" " + joined[0].JoinCode.ToLowerInvariant() + " ");
        var bartek = await found!.JoinAsync("  Bartek ", "c2");

        Assert.Same(session, found);
        Assert.True(bartek.Success);
        Assert.Equal("p2", bartek.PlayerId);
        Assert.NotEqual(joined[0].PlayerToken, bartek.PlayerToken);
        var lobby = _clients["c1"].Of<LobbyStateDto>().Last();
        Assert.Equal(["Ania", "Bartek"], lobby.Players.Select(p => p.Name));
        Assert.True(lobby.CanStart);
        Assert.Equal(lobby.Players, _clients["c2"].Of<LobbyStateDto>().Last().Players, new LobbyPlayerComparer());
    }

    [Fact]
    public async Task FullOrStartedGamesCannotBeJoined() // WF2
    {
        var (_, full, _) = await Lobby(2, maxPlayers: 2);
        var (_, started, _) = await Lobby(2, maxPlayers: 3);
        await started.StartAsync("p1", "c1");

        Assert.Equal(ErrorCodes.GameFull, (await full.JoinAsync("Celina", "x1")).ErrorCode);
        Assert.Equal(ErrorCodes.GameAlreadyStarted, (await started.JoinAsync("Celina", "x2")).ErrorCode);
    }

    [Fact]
    public async Task OnlyTheHostStartsAndAtLeastTwoPlayersAreNeeded() // UC3
    {
        var (_, alone, _) = await Lobby(1);
        var (_, pair, _) = await Lobby(2);

        Assert.Equal(ErrorCodes.NotEnoughPlayers, (await alone.StartAsync("p1", "c1")).ErrorCode);
        Assert.Equal(ErrorCodes.NotHost, (await pair.StartAsync("p2", "c2")).ErrorCode);
        Assert.True((await pair.StartAsync("p1", "c1")).Success);
        Assert.Equal(ErrorCodes.GameAlreadyStarted, (await pair.StartAsync("p1", "c1")).ErrorCode);
    }

    [Fact]
    public async Task GameNeedsALargeAndASmallPersonalGoalForEveryPlayer() // R12
    {
        // 5 kart testowych to 3 większe i 2 mniejsze: wystarczą dla 2 graczy, ale nie dla 3.
        var (_, session, _) = await Lobby(3, personalGoals: 5);

        var result = await session.StartAsync("p1", "c1");

        Assert.Equal(ErrorCodes.NotEnoughPersonalGoals, result.ErrorCode);
        Assert.False(session.Lobby().CanStart);
        Assert.Equal(GamePhase.Lobby, session.Phase);
    }

    [Fact]
    public async Task EveryPlayerStartsWithTheSameStateIncludingAllPersonalGoals()
    {
        var session = await Started(3);

        var snapshots = Enumerable.Range(1, 3).Select(i => _clients[$"c{i}"].Of<GameSnapshotDto>().Single()).ToList();
        string[] GoalIds(GameSnapshotDto s) => s.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id).ToArray();

        Assert.Equal(["p1", "p2", "p3"], snapshots.Select(s => s.YourPlayerId));
        Assert.All(snapshots, s => Assert.Equal(GamePhase.InProgress, s.Phase));
        Assert.All(snapshots, s => Assert.All(s.Players, p => Assert.Equal(2, p.PersonalGoals.Count)));
        Assert.Equal(6, GoalIds(snapshots[0]).Distinct().Count());
        Assert.All(snapshots, s => Assert.Equal(GoalIds(snapshots[0]), GoalIds(s)));
        Assert.Single(snapshots.Select(s => s.StateHash).Distinct());
        Assert.All(snapshots, s => Assert.Equal(StateHasher.Compute(s), s.StateHash));
        Assert.Equal(6, snapshots[0].ActiveGoalCards.Count);
        Assert.NotNull(session.Seed);
    }

    [Fact]
    public async Task AcceptedTurnIsSentToEveryoneWithTheNewVersionAndHash() // WF13, WF15
    {
        var session = await Started(2);
        var active = session.Game!.CurrentPlayer!;
        var before = (await session.GetSnapshotAsync("p2", "c2"))!;
        _clients.ClearAll();

        var result = await SimpleTurn(session);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(2, result.StateVersion);
        var events = new[] { _clients["c1"], _clients["c2"] }.Select(c => c.Of<TurnCompletedEventDto>().Single()).ToList();
        Assert.All(events, e => Assert.Equal(active.PlayerId, e.PlayerId));
        Assert.All(events, e => Assert.Equal(2, e.StateVersion));
        var snapshot = (await session.GetSnapshotAsync("p1", "c1"))!;
        Assert.All(events, e => Assert.Equal(snapshot.StateHash, e.StateHash));
        Assert.Equal(StateUpdateResult.Applied, StateUpdates.Apply(before, events[1]));
        var cell = Assert.Single(events[0].ChangedCells);
        Assert.Equal((0, 0), (cell.Q, cell.R));
        Assert.NotNull(cell.Tile);
        Assert.Equal(session.Game.CurrentPlayer!.PlayerId, events[0].NextPlayerId);
    }

    [Fact]
    public async Task RejectedActionsChangeNothingAndSendNoEvents() // WF14
    {
        var session = await Started(2);
        var active = session.Game!.CurrentPlayer!;
        var waiting = session.Game.Players.Single(p => p != active);
        _clients.ClearAll();

        var notYours = await session.SubmitTurnAsync(waiting.PlayerId, ConnectionOf(waiting.PlayerId),
            new TurnSubmissionDto { ExpectedStateVersion = 1, FlowerAt = new HexCoordDto() });
        var stale = await SimpleTurn(session, version: 0);
        var badField = await session.SubmitTurnAsync(active.PlayerId, ConnectionOf(active.PlayerId),
            new TurnSubmissionDto { ExpectedStateVersion = 1, FieldIndex = 7, FlowerAt = new HexCoordDto() });
        var noFlower = await session.SubmitTurnAsync(active.PlayerId, ConnectionOf(active.PlayerId),
            new TurnSubmissionDto { ExpectedStateVersion = 1, FlowerAt = null! });

        Assert.Equal(ErrorCodes.NotYourTurn, notYours.ErrorCode);
        Assert.Equal(ErrorCodes.StaleState, stale.ErrorCode);
        Assert.Equal(ErrorCodes.InvalidShopField, badField.ErrorCode);
        Assert.StartsWith("R15", badField.ErrorMessage);
        Assert.Equal(ErrorCodes.InvalidRequest, noFlower.ErrorCode);
        Assert.All(new[] { notYours, stale, badField, noFlower }, r => Assert.Equal(1, r.StateVersion));
        Assert.Empty(_clients["c1"].Events);
        Assert.Empty(_clients["c2"].Events);
        Assert.Equal(1, session.Game.StateVersion);
    }

    [Fact]
    public async Task SwapIsSentToEveryone() // R13
    {
        // Do wymiany pierwszy gracz potrzebuje wolnego owada: kładzie kafelek i zwabia owada za 1 z symbolem
        // tego kafelka. Taki owad jest w sklepie tylko przy niektórych ziarnach, więc test bierze pierwsze
        // pasujące ziarno; dla danego ziarna partia jest zawsze ta sama.
        GameSession? session = null;
        var (field, slot) = (0, 0);
        for (ulong seed = 1; session is null; seed++)
        {
            var (_, candidate, _) = await Lobby(2, seed: seed);
            await candidate.StartAsync("p1", "c1");
            var shop = candidate.Game!.Shop;
            var option = (from f in Enumerable.Range(0, shop.FieldCount)
                          from s in Enumerable.Range(0, 3)
                          where shop.CostOf(f, s) == 1 && shop.Fields[f].Slots[s] == shop.Fields[f].Tile!.Value.Symbol
                          select ((int Field, int Slot)?)(f, s)).FirstOrDefault();
            if (option is { } found)
            {
                (session, field, slot) = (candidate, found.Field, found.Slot);
            }
        }

        var game = session.Game!;
        var first = game.CurrentPlayer!;
        var lured = await session.SubmitTurnAsync(first.PlayerId, ConnectionOf(first.PlayerId), new TurnSubmissionDto
        {
            ExpectedStateVersion = 1,
            FieldIndex = field,
            FlowerAt = new HexCoordDto { Q = 0, R = 0 },
            Insects = [new InsectPlacementDto { SlotIndex = slot, Target = new HexCoordDto { Q = 1, R = 0 } }],
        });
        Assert.True(lured.Success, lured.ErrorMessage);
        await SimpleTurn(session);
        var before = (await session.GetSnapshotAsync("p2", "c2"))!;
        _clients.ClearAll();

        var swap = await session.SwapShopFieldAsync(first.PlayerId, ConnectionOf(first.PlayerId), new SwapShopFieldRequest
        {
            ExpectedStateVersion = game.StateVersion,
            FreeInsectAt = new HexCoordDto { Q = 1, R = 0 },
            FieldIndex = 2,
        });

        Assert.True(swap.Success, swap.ErrorMessage);
        var events = new[] { _clients["c1"], _clients["c2"] }.Select(c => c.Of<ShopFieldSwappedEventDto>().Single()).ToList();
        Assert.All(events, e => Assert.Equal((2, 1, 0), (e.Field.Index, e.RemovedInsectAt.Q, e.RemovedInsectAt.R)));
        Assert.Equal((await session.GetSnapshotAsync("p1", "c1"))!.StateHash, events[0].StateHash);
        Assert.True(first.Meadow[H(1, 0)].IsEmpty);
        Assert.Equal(StateUpdateResult.Applied, StateUpdates.Apply(before, events[1]));
        Assert.DoesNotContain(before.Players.Single(p => p.PlayerId == first.PlayerId).Meadow, c => (c.Q, c.R) == (1, 0));
    }

    [Fact]
    public async Task PreviewGoesOnlyToTheOtherPlayers() // WF16
    {
        var session = await Started(2);
        var active = session.Game!.CurrentPlayer!;
        var other = session.Game.Players.Single(p => p != active);
        _clients.ClearAll();

        await session.SharePreviewAsync(active.PlayerId, ConnectionOf(active.PlayerId), new TurnPreviewDto { PlayerId = "ktoś inny", FieldIndex = 1 });
        await session.SharePreviewAsync(other.PlayerId, ConnectionOf(other.PlayerId), new TurnPreviewDto { FieldIndex = 2 });

        Assert.Empty(_clients[ConnectionOf(active.PlayerId)].Events);
        var preview = Assert.Single(_clients[ConnectionOf(other.PlayerId)].Of<TurnPreviewDto>());
        Assert.Equal((active.PlayerId, 1), (preview.PlayerId, preview.FieldIndex));
    }

    [Fact]
    public async Task HostLeavingTheLobbyPassesTheRoleOnAndAnEmptyLobbyIsAbandoned() // UC4
    {
        var (_, session, _) = await Lobby(2);

        await session.LeaveAsync("p1", "c1");

        Assert.Equal("p2", session.HostPlayerId);
        Assert.Equal(["p2"], _clients["c2"].Of<LobbyStateDto>().Last().Players.Select(p => p.PlayerId));
        Assert.False(session.IsAbandoned);

        await session.LeaveAsync("p2", "c2");

        Assert.True(session.IsAbandoned);
    }

    [Fact]
    public async Task DisconnectedPlayerReturnsWithTheTokenAndTheOldConnectionStopsWorking() // WF17, UC11
    {
        var (_, session, joined) = await Lobby(2);
        await session.StartAsync("p1", "c1");
        _clients.ClearAll();

        await session.DisconnectAsync("p2", "c2");
        var wrong = await session.ReconnectAsync("zły token", "c2-nowe");
        var (back, playerId) = await session.ReconnectAsync(joined[1].PlayerToken, "c2-nowe");

        Assert.Equal(ErrorCodes.InvalidPlayerToken, wrong.Result.ErrorCode);
        Assert.True(back.Success);
        Assert.Equal("p2", playerId);
        Assert.Equal("p2", back.Snapshot!.YourPlayerId);
        Assert.Null(back.Lobby);
        Assert.Equal([false, true], _clients["c1"].Of<PlayerConnectionChangedEventDto>().Select(c => c.IsConnected));
        Assert.Equal(ErrorCodes.ConnectionReplaced, (await session.LeaveAsync("p2", "c2")).ErrorCode);
        Assert.Null(await session.GetSnapshotAsync("p2", "c2"));
        Assert.NotNull(await session.GetSnapshotAsync("p2", "c2-nowe"));
    }

    [Fact]
    public async Task LeavingARunningGameWorksLikeADisconnect() // UC4
    {
        var (_, session, joined) = await Lobby(2);
        await session.StartAsync("p1", "c1");

        var left = await session.LeaveAsync("p2", "c2");
        var (back, _) = await session.ReconnectAsync(joined[1].PlayerToken, "c3");

        Assert.True(left.Success);
        Assert.Equal(2, session.Players.Count);
        Assert.True(back.Success);
    }

    [Fact]
    public async Task IdleGamesAreClosedAfterFifteenMinutes() // WNF14
    {
        var (manager, session, _) = await Lobby(2);

        _time.Advance(TimeSpan.FromMinutes(14));
        await session.StartAsync("p1", "c1");
        _time.Advance(TimeSpan.FromMinutes(14));
        var stillThere = manager.RemoveIdle();
        _time.Advance(TimeSpan.FromMinutes(2));
        var closed = manager.RemoveIdle();

        Assert.Empty(stillThere);
        Assert.Same(session, Assert.Single(closed));
        Assert.Null(manager.FindById(session.GameId));
    }

    [Fact]
    public async Task GameEndsAfterTwelveRoundsAndEveryoneGetsTheScores() // WF18, WF19
    {
        var session = await Started(2);

        while (!session.Game!.IsFinished)
        {
            var result = await SimpleTurn(session);
            Assert.True(result.Success, result.ErrorMessage);
        }

        Assert.Equal(GamePhase.Finished, session.Phase);
        Assert.Null(_clients["c1"].Of<TurnCompletedEventDto>().Last().NextPlayerId);
        Assert.Equal("GameFinished", _clients["c1"].Names.Last());
        var result1 = _clients["c1"].Of<GameResultDto>().Single();
        var result2 = _clients["c2"].Of<GameResultDto>().Single();
        Assert.Equal(2, result1.Scores.Count);
        Assert.Equal(result1.WinnerIds, result2.WinnerIds);
        Assert.All(result1.Scores, s => Assert.Equal(6, s.GoalCards.Count));
        Assert.All(result1.Scores, s => Assert.Equal(2, s.PersonalGoals.Count));
        Assert.Equal(ErrorCodes.GameNotInProgress, (await session.SubmitTurnAsync("p1", "c1", new TurnSubmissionDto { FlowerAt = new HexCoordDto() })).ErrorCode);
        Assert.NotNull((await session.GetSnapshotAsync("p2", "c2"))!.Result);
    }

    [Fact]
    public async Task SnapshotCarriesTheConfigurationTheClientChecksTurnsWith()
    {
        var session = await Started(2);
        var config = RepositoryContent.Load().Config;

        var snapshot = (await session.GetSnapshotAsync("p1", "c1"))!;

        Assert.Equal(config.Rounds, snapshot.Config.Rounds);
        Assert.Equal(config.BoardRadius, snapshot.Config.BoardRadius);
        Assert.Equal(config.MaxPollinationsPerTurn, snapshot.Config.MaxPollinationsPerTurn);
        Assert.Equal(config.Shop.InsectCosts, snapshot.Config.Shop.InsectCosts);
        // Konfiguracja się nie zmienia, więc nie wchodzi do sumy kontrolnej stanu.
        Assert.Equal(StateHasher.Compute(snapshot), snapshot.StateHash);
    }

    private sealed class LobbyPlayerComparer : IEqualityComparer<LobbyPlayerDto>
    {
        public bool Equals(LobbyPlayerDto? x, LobbyPlayerDto? y) =>
            x?.PlayerId == y?.PlayerId && x?.Name == y?.Name && x?.IsConnected == y?.IsConnected;

        public int GetHashCode(LobbyPlayerDto obj) => obj.PlayerId.GetHashCode();
    }
}
