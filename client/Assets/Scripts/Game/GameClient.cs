using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LakaKwietna.Client.Network;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using UnityEngine;

namespace LakaKwietna.Client.Game
{
    public enum ConnectionState
    {
        Offline,
        Connecting,
        Online,

        Reconnecting,
    }

    public sealed class GameClient : IGameClient, IDisposable
    {
        private const string GameIdKey = "lk.gameId";
        private const string TokenKey = "lk.token";
        private const string PlayerIdKey = "lk.playerId";
        private const string JoinCodeKey = "lk.joinCode";
        private const float ReconnectDelaySeconds = 2f;

        private readonly Dictionary<string, TurnPreviewDto> _previews = new Dictionary<string, TurnPreviewDto>();
        private GameConnection _connection;
        private string _token;
        private float _nextReconnectAt;
        private bool _reconnecting;

        public GameClient(string serverAddress)
        {
            ServerAddress = serverAddress;
            GameId = BrowserTools.Get(GameIdKey);
            _token = BrowserTools.Get(TokenKey);
            PlayerId = BrowserTools.Get(PlayerIdKey);
            JoinCode = BrowserTools.Get(JoinCodeKey);
            if (string.IsNullOrEmpty(GameId) || string.IsNullOrEmpty(_token))
            {
                ForgetSession();
            }
        }

        public event Action Changed;

        public event Action<TurnCompletedEventDto> TurnApplied;

        public string ServerAddress { get; }

        public ConnectionState State { get; private set; } = ConnectionState.Offline;

        public string GameId { get; private set; }

        public string JoinCode { get; private set; }

        public string PlayerId { get; private set; }

        public LobbyStateDto Lobby { get; private set; }

        public GameSnapshotDto Snapshot { get; private set; }

        public bool InSession => !string.IsNullOrEmpty(GameId);

        public bool IsMyTurn => Snapshot != null && Snapshot.Phase == GamePhase.InProgress && Snapshot.CurrentPlayerId == PlayerId;

        public IReadOnlyDictionary<string, TurnPreviewDto> Previews => _previews;

        public string LastSyncNote { get; private set; }

        public PlayerStateDto Me => Snapshot?.Players.FirstOrDefault(p => p.PlayerId == PlayerId);

        public PlayerStateDto FindPlayer(string playerId) => Snapshot?.Players.FirstOrDefault(p => p.PlayerId == playerId);

        // ---------- połączenie ----------

        public void Tick(float now)
        {
            if (State == ConnectionState.Reconnecting && !_reconnecting && now >= _nextReconnectAt)
            {
                _ = ReconnectAsync();
            }
        }

        private async Task<bool> ConnectAsync()
        {
            if (_connection != null && _connection.IsConnected)
            {
                return true;
            }

            CloseConnection();
            if (State != ConnectionState.Reconnecting)
            {
                SetState(ConnectionState.Connecting);
            }

            var connection = new GameConnection(GameConnection.HubUrl(ServerAddress), this);
            connection.Closed += error => OnClosed(connection, error);
            _connection = connection;
            try
            {
                await connection.StartAsync();
                SetState(ConnectionState.Online);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Nie udało się połączyć z serwerem: " + exception.Message);
                if (_connection == connection)
                {
                    CloseConnection();
                }

                SetState(InSession ? ConnectionState.Reconnecting : ConnectionState.Offline);
                return false;
            }
        }

        private void OnClosed(GameConnection connection, string error)
        {
            if (connection != _connection)
            {
                return;
            }

            _connection = null;
            Debug.LogWarning("Połączenie z serwerem zerwane: " + error);
            if (InSession)
            {
                _nextReconnectAt = Time.realtimeSinceStartup + ReconnectDelaySeconds;
                SetState(ConnectionState.Reconnecting);
            }
            else
            {
                SetState(ConnectionState.Offline);
            }
        }

        private void CloseConnection()
        {
            var connection = _connection;
            _connection = null;
            connection?.Dispose();
        }

        public async Task<string> ReconnectAsync()
        {
            if (!InSession || _reconnecting)
            {
                return null;
            }

            _reconnecting = true;
            try
            {
                if (!await ConnectAsync())
                {
                    _nextReconnectAt = Time.realtimeSinceStartup + ReconnectDelaySeconds;
                    SetState(ConnectionState.Reconnecting);
                    return "Brak połączenia z serwerem. Ponawiam...";
                }

                var result = await _connection.Reconnect(new ReconnectRequest { GameId = GameId, PlayerToken = _token });
                if (!result.Success)
                {
                    ForgetSession();
                    Changed?.Invoke();
                    return result.ErrorMessage ?? "Nie udało się wrócić do gry.";
                }

                Lobby = result.Lobby;
                Snapshot = result.Snapshot;
                _previews.Clear();
                Changed?.Invoke();
                return null;
            }
            catch (Exception exception)
            {
                _nextReconnectAt = Time.realtimeSinceStartup + ReconnectDelaySeconds;
                SetState(ConnectionState.Reconnecting);
                return "Błąd połączenia: " + exception.Message;
            }
            finally
            {
                _reconnecting = false;
            }
        }

        // ---------- lobby ----------

        public Task<string> CreateGameAsync(string playerName, int maxPlayers) =>
            JoinWith(c => c.CreateGame(new CreateGameRequest { PlayerName = playerName, MaxPlayers = maxPlayers }));

        public Task<string> JoinGameAsync(string joinCode, string playerName) =>
            JoinWith(c => c.JoinGame(new JoinGameRequest { JoinCode = joinCode, PlayerName = playerName }));

        private async Task<string> JoinWith(Func<GameConnection, Task<JoinResultDto>> call)
        {
            if (!await ConnectAsync())
            {
                return "Brak połączenia z serwerem " + ServerAddress + ".";
            }

            try
            {
                var result = await call(_connection);
                if (!result.Success)
                {
                    return result.ErrorMessage ?? "Serwer odrzucił żądanie.";
                }

                GameId = result.GameId;
                JoinCode = result.JoinCode;
                PlayerId = result.PlayerId;
                _token = result.PlayerToken;
                Lobby = result.Lobby;
                Snapshot = null;
                _previews.Clear();
                RememberSession();
                Changed?.Invoke();
                return null;
            }
            catch (Exception exception)
            {
                return "Błąd połączenia: " + exception.Message;
            }
        }

        public async Task LeaveAsync()
        {
            try
            {
                if (_connection != null && _connection.IsConnected && InSession)
                {
                    await _connection.LeaveGame();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("LeaveGame: " + exception.Message);
            }

            ForgetSession();
            if (State == ConnectionState.Reconnecting)
            {
                SetState(_connection != null && _connection.IsConnected ? ConnectionState.Online : ConnectionState.Offline);
            }

            Changed?.Invoke();
        }

        public Task<ActionResultDto> StartGameAsync() => Act(c => c.StartGame());

        // ---------- rozgrywka ----------

        public Task<ActionResultDto> SubmitTurnAsync(TurnSubmissionDto turn) => Act(c => c.SubmitTurn(turn));

        public Task<ActionResultDto> SwapShopFieldAsync(SwapShopFieldRequest request) => Act(c => c.SwapShopField(request));

        public void SharePreview(TurnPreviewDto preview)
        {
            if (_connection != null && _connection.IsConnected && IsMyTurn)
            {
                _ = SharePreviewAsync(preview);
            }
        }

        private async Task SharePreviewAsync(TurnPreviewDto preview)
        {
            try
            {
                await _connection.ShareTurnPreview(preview);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("ShareTurnPreview: " + exception.Message);
            }
        }

        public async Task RefreshSnapshotAsync()
        {
            if (_connection == null || !_connection.IsConnected)
            {
                return;
            }

            try
            {
                Snapshot = await _connection.GetSnapshot();
                Changed?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("GetSnapshot: " + exception.Message);
            }
        }

        private async Task<ActionResultDto> Act(Func<GameConnection, Task<ActionResultDto>> call)
        {
            if (_connection == null || !_connection.IsConnected)
            {
                return new ActionResultDto { ErrorMessage = "Brak połączenia z serwerem. Trwa ponowne łączenie." };
            }

            try
            {
                var result = await call(_connection);
                if (result.ErrorCode == ErrorCodes.StaleState)
                {
                    await RefreshSnapshotAsync();
                }

                return result;
            }
            catch (Exception exception)
            {
                return new ActionResultDto { ErrorMessage = "Błąd połączenia: " + exception.Message };
            }
        }

        // ---------- zdarzenia serwera (IGameClient) ----------

        public Task LobbyUpdated(LobbyStateDto lobby)
        {
            Lobby = lobby;
            Changed?.Invoke();
            return Task.CompletedTask;
        }

        public Task GameStarted(GameSnapshotDto snapshot)
        {
            Snapshot = snapshot;
            _previews.Clear();
            Changed?.Invoke();
            return Task.CompletedTask;
        }

        public Task ShopFieldSwapped(ShopFieldSwappedEventDto swapped)
        {
            if (Snapshot != null)
            {
                Check(StateUpdates.Apply(Snapshot, swapped), "wymiana pola sklepu");
                _previews.Remove(swapped.PlayerId);
                Changed?.Invoke();
            }

            return Task.CompletedTask;
        }

        public Task TurnCompleted(TurnCompletedEventDto completed)
        {
            if (Snapshot != null)
            {
                Check(StateUpdates.Apply(Snapshot, completed), "tura");
                _previews.Remove(completed.PlayerId);
                TurnApplied?.Invoke(completed);
                Changed?.Invoke();
            }

            return Task.CompletedTask;
        }

        public Task TurnPreviewShared(TurnPreviewDto preview)
        {
            if (preview.PlayerId != PlayerId)
            {
                _previews[preview.PlayerId] = preview;
                Changed?.Invoke();
            }

            return Task.CompletedTask;
        }

        public Task PlayerConnectionChanged(PlayerConnectionChangedEventDto change)
        {
            var player = FindPlayer(change.PlayerId);
            if (player != null)
            {
                player.IsConnected = change.IsConnected;
            }

            var lobbyPlayer = Lobby?.Players.FirstOrDefault(p => p.PlayerId == change.PlayerId);
            if (lobbyPlayer != null)
            {
                lobbyPlayer.IsConnected = change.IsConnected;
            }

            Changed?.Invoke();
            return Task.CompletedTask;
        }

        public Task GameFinished(GameResultDto result)
        {
            if (Snapshot != null)
            {
                Snapshot.Result = result;
                Snapshot.Phase = GamePhase.Finished;
                Snapshot.CurrentPlayerId = null;
                Changed?.Invoke();
            }

            return Task.CompletedTask;
        }

        public void Dispose() => CloseConnection();

        // ---------- pomocnicze ----------

        private void Check(StateUpdateResult result, string what)
        {
            if (result == StateUpdateResult.Gap || result == StateUpdateResult.Inconsistent)
            {
                LastSyncNote = $"Stan po zdarzeniu „{what}” nie zgadzał się z serwerem ({result}); pobrano pełny stan.";
                Debug.LogWarning(LastSyncNote);
                _ = RefreshSnapshotAsync();
            }
        }

        private void SetState(ConnectionState state)
        {
            if (State != state)
            {
                State = state;
                Changed?.Invoke();
            }
        }

        private void RememberSession()
        {
            BrowserTools.Set(GameIdKey, GameId);
            BrowserTools.Set(TokenKey, _token);
            BrowserTools.Set(PlayerIdKey, PlayerId);
            BrowserTools.Set(JoinCodeKey, JoinCode);
        }

        private void ForgetSession()
        {
            GameId = null;
            JoinCode = null;
            PlayerId = null;
            _token = null;
            Lobby = null;
            Snapshot = null;
            _previews.Clear();
            BrowserTools.Remove(GameIdKey);
            BrowserTools.Remove(TokenKey);
            BrowserTools.Remove(PlayerIdKey);
            BrowserTools.Remove(JoinCodeKey);
        }
    }
}
