using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Server.Sessions;

namespace LakaKwietna.Tests.Server;

internal sealed class RecordingClientChannel : IClientChannel
{
    private readonly Dictionary<string, RecordingClient> _clients = [];

    public IGameClient Client(string connectionId) => this[connectionId];

    public RecordingClient this[string connectionId]
    {
        get
        {
            lock (_clients)
            {
                if (!_clients.TryGetValue(connectionId, out var client))
                {
                    client = new RecordingClient();
                    _clients[connectionId] = client;
                }

                return client;
            }
        }
    }

    public void ClearAll()
    {
        lock (_clients)
        {
            foreach (var client in _clients.Values)
            {
                client.Clear();
            }
        }
    }
}

internal sealed class RecordingClient : IGameClient
{
    private readonly List<(string Name, object Payload)> _events = [];

    public IReadOnlyList<(string Name, object Payload)> Events
    {
        get
        {
            lock (_events)
            {
                return _events.ToList();
            }
        }
    }

    public IReadOnlyList<string> Names => Events.Select(e => e.Name).ToList();

    public List<T> Of<T>() => Events.Select(e => e.Payload).OfType<T>().ToList();

    public void Clear()
    {
        lock (_events)
        {
            _events.Clear();
        }
    }

    public Task LobbyUpdated(LobbyStateDto lobby) => Record(nameof(LobbyUpdated), lobby);

    public Task GameStarted(GameSnapshotDto snapshot) => Record(nameof(GameStarted), snapshot);

    public Task ShopFieldSwapped(ShopFieldSwappedEventDto swapped) => Record(nameof(ShopFieldSwapped), swapped);

    public Task TurnCompleted(TurnCompletedEventDto completed) => Record(nameof(TurnCompleted), completed);

    public Task TurnPreviewShared(TurnPreviewDto preview) => Record(nameof(TurnPreviewShared), preview);

    public Task PlayerConnectionChanged(PlayerConnectionChangedEventDto change) => Record(nameof(PlayerConnectionChanged), change);

    public Task GameFinished(GameResultDto result) => Record(nameof(GameFinished), result);

    private Task Record(string name, object payload)
    {
        lock (_events)
        {
            _events.Add((name, payload));
        }

        return Task.CompletedTask;
    }
}

internal sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 11, 8, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
