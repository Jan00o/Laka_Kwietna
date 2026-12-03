using System;
using System.Threading.Tasks;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;

namespace LakaKwietna.Client.Network
{
    public sealed class GameConnection : IGameHub, IDisposable
    {
        private readonly HubBridge _bridge;

        public GameConnection(string hubUrl, IGameClient receiver)
        {
            _bridge = new HubBridge(hubUrl);
            _bridge.Closed += error => Closed?.Invoke(error);
            Listen<LobbyStateDto>(nameof(IGameClient.LobbyUpdated), receiver.LobbyUpdated);
            Listen<GameSnapshotDto>(nameof(IGameClient.GameStarted), receiver.GameStarted);
            Listen<ShopFieldSwappedEventDto>(nameof(IGameClient.ShopFieldSwapped), receiver.ShopFieldSwapped);
            Listen<TurnCompletedEventDto>(nameof(IGameClient.TurnCompleted), receiver.TurnCompleted);
            Listen<TurnPreviewDto>(nameof(IGameClient.TurnPreviewShared), receiver.TurnPreviewShared);
            Listen<PlayerConnectionChangedEventDto>(nameof(IGameClient.PlayerConnectionChanged), receiver.PlayerConnectionChanged);
            Listen<GameResultDto>(nameof(IGameClient.GameFinished), receiver.GameFinished);
        }

        public event Action<string> Closed;

        public bool IsConnected => _bridge.IsConnected;

        public static string HubUrl(string serverAddress) => serverAddress.TrimEnd('/') + HubRoutes.Game;

        public Task StartAsync() => _bridge.StartAsync();

        public Task<JoinResultDto> CreateGame(CreateGameRequest request) => Invoke<JoinResultDto>(nameof(CreateGame), request);

        public Task<JoinResultDto> JoinGame(JoinGameRequest request) => Invoke<JoinResultDto>(nameof(JoinGame), request);

        public Task<ReconnectResultDto> Reconnect(ReconnectRequest request) => Invoke<ReconnectResultDto>(nameof(Reconnect), request);

        public Task<ActionResultDto> LeaveGame() => Invoke<ActionResultDto>(nameof(LeaveGame));

        public Task<ActionResultDto> StartGame() => Invoke<ActionResultDto>(nameof(StartGame));

        public Task<ActionResultDto> SwapShopField(SwapShopFieldRequest request) => Invoke<ActionResultDto>(nameof(SwapShopField), request);

        public Task<ActionResultDto> SubmitTurn(TurnSubmissionDto turn) => Invoke<ActionResultDto>(nameof(SubmitTurn), turn);

        public Task ShareTurnPreview(TurnPreviewDto preview) => Invoke<object>(nameof(ShareTurnPreview), preview);

        public Task<GameSnapshotDto> GetSnapshot() => Invoke<GameSnapshotDto>(nameof(GetSnapshot));

        public void Dispose() => _bridge.Dispose();

        private async Task<T> Invoke<T>(string method, params object[] arguments)
        {
            var result = await _bridge.InvokeAsync(method, HubJson.Serialize(arguments));
            return HubJson.Deserialize<T>(result);
        }

        private void Listen<T>(string eventName, Func<T, Task> handler) =>
            _bridge.On(eventName, json => handler(HubJson.Deserialize<T>(json)));
    }
}
