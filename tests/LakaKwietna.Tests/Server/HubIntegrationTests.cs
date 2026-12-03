using System.Net;
using System.Text.Json;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Domain;
using LakaKwietna.Server.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;

namespace LakaKwietna.Tests.Server;

public class HubIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private async Task<(HubTestClient Host, HubTestClient Guest, JoinResultDto HostJoin, JoinResultDto GuestJoin)> StartedGame()
    {
        var host = await HubTestClient.ConnectAsync(factory);
        var guest = await HubTestClient.ConnectAsync(factory);
        var hostJoin = await host.Invoke<JoinResultDto>(nameof(IGameHub.CreateGame), new CreateGameRequest { PlayerName = "Ania", MaxPlayers = 2 });
        var guestJoin = await guest.Invoke<JoinResultDto>(nameof(IGameHub.JoinGame), new JoinGameRequest { JoinCode = hostJoin.JoinCode, PlayerName = "Bartek" });
        Assert.True(guestJoin.Success, guestJoin.ErrorMessage);

        var started = await host.Invoke<ActionResultDto>(nameof(IGameHub.StartGame));
        Assert.True(started.Success, started.ErrorMessage);
        return (host, guest, hostJoin, guestJoin);
    }

    [Fact]
    public async Task HealthShowsContentAndSessionLimit()
    {
        using var http = factory.CreateClient();

        using var health = JsonDocument.Parse(await http.GetStringAsync("/health"));

        Assert.Equal("ok", health.RootElement.GetProperty("status").GetString());
        Assert.Equal(20, health.RootElement.GetProperty("maxSessions").GetInt32());
        Assert.Equal(9, health.RootElement.GetProperty("goalCards").GetInt32());
    }

    [Fact]
    public async Task PlayersCreateJoinAndStartAGameAndSeeTheSameState() // UC1–UC3
    {
        var host = await HubTestClient.ConnectAsync(factory);
        var guest = await HubTestClient.ConnectAsync(factory);

        var hostJoin = await host.Invoke<JoinResultDto>(nameof(IGameHub.CreateGame), new CreateGameRequest { PlayerName = "Ania", MaxPlayers = 2 });
        await host.Next<LobbyStateDto>(nameof(IGameClient.LobbyUpdated));
        var guestJoin = await guest.Invoke<JoinResultDto>(nameof(IGameHub.JoinGame), new JoinGameRequest { JoinCode = hostJoin.JoinCode.ToLowerInvariant(), PlayerName = "Bartek" });
        var lobby = await host.Next<LobbyStateDto>(nameof(IGameClient.LobbyUpdated));
        var notHost = await guest.Invoke<ActionResultDto>(nameof(IGameHub.StartGame));
        var started = await host.Invoke<ActionResultDto>(nameof(IGameHub.StartGame));
        var hostView = await host.Next<GameSnapshotDto>(nameof(IGameClient.GameStarted));
        var guestView = await guest.Next<GameSnapshotDto>(nameof(IGameClient.GameStarted));

        Assert.True(guestJoin.Success, guestJoin.ErrorMessage);
        Assert.Equal(["Ania", "Bartek"], lobby.Players.Select(p => p.Name));
        Assert.True(lobby.CanStart);
        Assert.Equal(ErrorCodes.NotHost, notHost.ErrorCode);
        Assert.True(started.Success);
        Assert.Equal(1, started.StateVersion);
        Assert.Equal((hostJoin.PlayerId, guestJoin.PlayerId), (hostView.YourPlayerId, guestView.YourPlayerId));
        Assert.Equal(4, hostView.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id).Distinct().Count());
        Assert.Equal(
            hostView.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id),
            guestView.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id));
        Assert.Equal(hostView.StateHash, guestView.StateHash);
        // Suma policzona przez klienta z odebranego JSON-a zgadza się z sumą serwera.
        Assert.Equal(hostView.StateHash, StateHasher.Compute(hostView));
        Assert.Equal(6, hostView.ActiveGoalCards.Count);
    }

    [Fact]
    public async Task ClientReproducesTheStateHashAfterApplyingATurn()
    {
        var (host, guest, hostJoin, _) = await StartedGame();
        var hostState = await host.Next<GameSnapshotDto>(nameof(IGameClient.GameStarted));
        var guestState = await guest.Next<GameSnapshotDto>(nameof(IGameClient.GameStarted));
        var (active, waiting) = hostState.CurrentPlayerId == hostJoin.PlayerId ? (host, guest) : (guest, host);

        var rejected = await waiting.Invoke<ActionResultDto>(nameof(IGameHub.SubmitTurn),
            new TurnSubmissionDto { ExpectedStateVersion = 1, FlowerAt = new HexCoordDto() });
        var accepted = await active.Invoke<ActionResultDto>(nameof(IGameHub.SubmitTurn),
            new TurnSubmissionDto { ExpectedStateVersion = 1, FieldIndex = 1, FlowerAt = new HexCoordDto { Q = 0, R = 0 } });
        var atHost = await host.Next<TurnCompletedEventDto>(nameof(IGameClient.TurnCompleted));
        var atGuest = await guest.Next<TurnCompletedEventDto>(nameof(IGameClient.TurnCompleted));
        var hostUpdate = StateUpdates.Apply(hostState, atHost);
        var guestUpdate = StateUpdates.Apply(guestState, atGuest);

        Assert.Equal(ErrorCodes.NotYourTurn, rejected.ErrorCode);
        Assert.True(accepted.Success, accepted.ErrorMessage);
        Assert.Equal(2, atHost.StateVersion);
        Assert.Equal((StateUpdateResult.Applied, StateUpdateResult.Applied), (hostUpdate, guestUpdate));
        Assert.Equal(atHost.StateHash, hostState.StateHash);
        Assert.Equal(StateUpdateResult.Duplicate, StateUpdates.Apply(hostState, atHost));
        Assert.Equal(atHost.StateHash, (await waiting.Invoke<GameSnapshotDto>(nameof(IGameHub.GetSnapshot))).StateHash);
    }

    [Fact]
    public async Task PlayerReturnsWithTheTokenAfterLosingTheConnection() // WF17, UC11
    {
        var (host, guest, _, guestJoin) = await StartedGame();

        await guest.DisposeAsync();
        var gone = await host.Next<PlayerConnectionChangedEventDto>(nameof(IGameClient.PlayerConnectionChanged));
        await using var again = await HubTestClient.ConnectAsync(factory);
        var back = await again.Invoke<ReconnectResultDto>(nameof(IGameHub.Reconnect),
            new ReconnectRequest { GameId = guestJoin.GameId, PlayerToken = guestJoin.PlayerToken });
        var returned = await host.Next<PlayerConnectionChangedEventDto>(nameof(IGameClient.PlayerConnectionChanged));

        Assert.Equal((guestJoin.PlayerId, false), (gone.PlayerId, gone.IsConnected));
        Assert.True(back.Success, back.ErrorMessage);
        Assert.Equal(guestJoin.PlayerId, back.Snapshot!.YourPlayerId);
        Assert.All(back.Snapshot.Players, p => Assert.Equal(2, p.PersonalGoals.Count));
        Assert.Equal((guestJoin.PlayerId, true), (returned.PlayerId, returned.IsConnected));
    }

    [Fact]
    public async Task ActionsOutsideAGameAreRejected()
    {
        await using var client = await HubTestClient.ConnectAsync(factory);

        var start = await client.Invoke<ActionResultDto>(nameof(IGameHub.StartGame));
        var join = await client.Invoke<JoinResultDto>(nameof(IGameHub.JoinGame), new JoinGameRequest { JoinCode = "ZZZZZ", PlayerName = "Ania" });
        var reconnect = await client.Invoke<ReconnectResultDto>(nameof(IGameHub.Reconnect), new ReconnectRequest { GameId = "brak", PlayerToken = "x" });

        Assert.Equal(ErrorCodes.GameNotFound, start.ErrorCode);
        Assert.Equal(ErrorCodes.GameNotFound, join.ErrorCode);
        Assert.Equal(ErrorCodes.GameNotFound, reconnect.ErrorCode);
        await Assert.ThrowsAsync<HubException>(() => client.Invoke<GameSnapshotDto>(nameof(IGameHub.GetSnapshot)));
    }

    [Fact]
    public void EnumsTravelAsCamelCaseText()
    {
        var options = new JsonSerializerOptions();
        ProtocolJson.Configure(options);
        var snapshot = new GameSnapshotDto
        {
            Phase = GamePhase.InProgress,
            Players = [new PlayerStateDto { Meadow = [new MeadowCellDto { Insect = InsectType.Butterfly, Tile = new TileKindDto { Color = FlowerColor.Pink } }] }],
        };

        var json = JsonSerializer.Serialize(snapshot, options);

        Assert.Contains("\"phase\":\"inProgress\"", json);
        Assert.Contains("\"insect\":\"butterfly\"", json);
        Assert.Contains("\"color\":\"pink\"", json);
        Assert.Contains("\"yourPlayerId\":", json);
    }

    [Fact]
    public async Task WebGlBuildIsServedWithItsCompression()
    {
        var directory = Directory.CreateTempSubdirectory("lakakwietna-webgl-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "Build"));
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "index.html"), "<html>gra</html>");
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "Build", "game.wasm.br"), [1, 2, 3]);
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "Build", "game.framework.js.gz"), [4, 5]);
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "Build", "game.data.br"), [6]);
            using var withGame = factory.WithWebHostBuilder(builder => builder.UseSetting("WebGL:Path", directory.FullName));
            using var http = withGame.CreateClient();

            var index = await http.GetAsync("/");
            var wasm = await http.GetAsync("/Build/game.wasm.br");
            var script = await http.GetAsync("/Build/game.framework.js.gz");
            var data = await http.GetAsync("/Build/game.data.br");

            Assert.Equal(HttpStatusCode.OK, index.StatusCode);
            Assert.Equal("<html>gra</html>", await index.Content.ReadAsStringAsync());
            Assert.Equal("application/wasm", wasm.Content.Headers.ContentType?.MediaType);
            Assert.Equal(["br"], wasm.Content.Headers.ContentEncoding);
            Assert.Equal("text/javascript", script.Content.Headers.ContentType?.MediaType);
            Assert.Equal(["gzip"], script.Content.Headers.ContentEncoding);
            Assert.Equal("application/octet-stream", data.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
