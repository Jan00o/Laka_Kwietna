using System.Collections.Concurrent;
using System.Threading.Channels;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Server.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace LakaKwietna.Tests.Server;

internal sealed class HubTestClient : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentDictionary<string, Channel<object>> _events = new();

    private HubTestClient(HubConnection connection)
    {
        Connection = connection;
        Listen<LobbyStateDto>(nameof(IGameClient.LobbyUpdated));
        Listen<GameSnapshotDto>(nameof(IGameClient.GameStarted));
        Listen<ShopFieldSwappedEventDto>(nameof(IGameClient.ShopFieldSwapped));
        Listen<TurnCompletedEventDto>(nameof(IGameClient.TurnCompleted));
        Listen<TurnPreviewDto>(nameof(IGameClient.TurnPreviewShared));
        Listen<PlayerConnectionChangedEventDto>(nameof(IGameClient.PlayerConnectionChanged));
        Listen<GameResultDto>(nameof(IGameClient.GameFinished));
    }

    public HubConnection Connection { get; }

    public static async Task<HubTestClient> ConnectAsync(WebApplicationFactory<Program> factory)
    {
        var server = factory.Server;
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, HubRoutes.Game), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
            })
            .AddJsonProtocol(options => ProtocolJson.Configure(options.PayloadSerializerOptions))
            .Build();
        var client = new HubTestClient(connection);
        await connection.StartAsync();
        return client;
    }

    public Task<T> Invoke<T>(string method, params object?[] arguments) =>
        Connection.InvokeCoreAsync<T>(method, arguments);

    public async Task<T> Next<T>(string eventName)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            return (T)await Channel(eventName).Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"Nie przyszło zdarzenie {eventName}.");
        }
    }

    public bool HasPending(string eventName) => Channel(eventName).Reader.TryPeek(out _);

    public ValueTask DisposeAsync() => Connection.DisposeAsync();

    private void Listen<T>(string eventName) =>
        Connection.On<T>(eventName, payload => Channel(eventName).Writer.TryWrite(payload!));

    private Channel<object> Channel(string eventName) =>
        _events.GetOrAdd(eventName, _ => System.Threading.Channels.Channel.CreateUnbounded<object>());
}
