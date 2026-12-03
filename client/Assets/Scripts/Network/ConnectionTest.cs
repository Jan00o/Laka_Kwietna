using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LakaKwietna.Client.Network
{
    public sealed class ConnectionTest : MonoBehaviour
    {
        private const float TimeoutSeconds = 10f;
        private const string LogPrefix = "[Test połączenia] ";
        private const string GuestName = "Łucja Żółć";

        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private readonly List<Step> _steps = new List<Step>();
        private string _summary = "Test w toku…";
        private GUIStyle _style;

        private async void Start()
        {
            if (!HubBridge.IsSupported)
            {
                _summary = "Test działa tylko w buildzie WebGL: połączenie idzie przez JavaScript przeglądarki.";
                return;
            }

            var hubUrl = GameConnection.HubUrl(ServerAddress());
            var hostEvents = new TestPlayer();
            var guestEvents = new TestPlayer();
            GameConnection host = null;
            GameConnection guest = null;
            try
            {
                host = new GameConnection(hubUrl, hostEvents);
                guest = new GameConnection(hubUrl, guestEvents);
                await RunAsync(hubUrl, host, guest, hostEvents, guestEvents);
                _summary = "WYNIK: wszystkie kroki zaliczone (" + _steps.Count + ").";
            }
            catch (Exception exception)
            {
                _summary = "WYNIK: błąd. " + exception.Message;
            }
            finally
            {
                host?.Dispose();
                guest?.Dispose();
                Debug.Log(LogPrefix + _summary);
            }
        }

        private async Task RunAsync(string hubUrl, GameConnection host, GameConnection guest, TestPlayer hostEvents, TestPlayer guestEvents)
        {
            await Check("Połączenie z hubem " + hubUrl, async () =>
            {
                await Wait(host.StartAsync(), "połączenia gospodarza");
                await Wait(guest.StartAsync(), "połączenia gościa");
                return "2 połączenia";
            });

            JoinResultDto hostJoin = null;
            await Check("Utworzenie gry (CreateGame)", async () =>
            {
                var sent = Clock.ElapsedMilliseconds;
                hostJoin = await Wait(host.CreateGame(new CreateGameRequest { PlayerName = "Ania", MaxPlayers = 2 }), "CreateGame");
                Require(hostJoin.Success, hostJoin.ErrorMessage);
                var (_, at) = await hostEvents.Lobby.NextAsync("LobbyUpdated");
                return "kod " + hostJoin.JoinCode + ", LobbyUpdated po " + (at - sent) + " ms";
            });

            await Check("Dołączenie kodem (JoinGame), nazwa z polskimi znakami", async () =>
            {
                var sent = Clock.ElapsedMilliseconds;
                var guestJoin = await Wait(guest.JoinGame(new JoinGameRequest { JoinCode = hostJoin.JoinCode, PlayerName = GuestName }), "JoinGame");
                Require(guestJoin.Success, guestJoin.ErrorMessage);
                var (lobby, at) = await hostEvents.Lobby.NextAsync("LobbyUpdated");
                var names = lobby.Players.Select(p => p.Name).ToList();
                Require(names.Contains(GuestName), "gospodarz widzi nazwy: " + string.Join(", ", names));
                Require(lobby.CanStart, "lobby nie pozwala na start");
                return "gospodarz widzi: " + string.Join(", ", names) + " (po " + (at - sent) + " ms)";
            });

            GameSnapshotDto hostState = null;
            GameSnapshotDto guestState = null;
            await Check("Start gry (StartGame) i zdarzenie GameStarted", async () =>
            {
                var sent = Clock.ElapsedMilliseconds;
                var started = await Wait(host.StartGame(), "StartGame");
                Require(started.Success, started.ErrorMessage);
                var (hostStart, hostAt) = await hostEvents.Started.NextAsync("GameStarted");
                var (guestStart, guestAt) = await guestEvents.Started.NextAsync("GameStarted");
                (hostState, guestState) = (hostStart, guestStart);
                Require(hostState.ActiveGoalCards.Count == 6, "kart celów: " + hostState.ActiveGoalCards.Count);
                Require(hostState.Players.All(p => p.PersonalGoals.Count == 2), "każdy gracz powinien mieć 2 cele osobiste");
                Require(hostState.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id).Distinct().Count() == 4,
                    "gracze dostali te same cele osobiste");
                Require(guestState.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id)
                        .SequenceEqual(hostState.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id)),
                    "gracze widzą różne cele osobiste");
                return "wersja " + hostState.StateVersion + ", " + hostState.ActiveGoalCards.Count + " kart celów, po 2 cele osobiste, u obu graczy po "
                    + (Math.Max(hostAt, guestAt) - sent) + " ms";
            });

            await Check("Suma SHA-256 stanu policzona w przeglądarce", () =>
            {
                var hostHash = StateHasher.Compute(hostState);
                Require(hostHash == hostState.StateHash, "klient: " + hostHash + ", serwer: " + hostState.StateHash);
                Require(StateHasher.Compute(guestState) == guestState.StateHash, "suma gościa różni się od serwerowej");
                Require(hostState.StateHash == guestState.StateHash, "gracze mają różne stany");
                return Task.FromResult(hostHash.Substring(0, 16) + "…");
            });

            var (active, waiting) = hostState.CurrentPlayerId == hostState.YourPlayerId ? (host, guest) : (guest, host);
            await Check("Odrzucona tura poza kolejnością", async () =>
            {
                var rejected = await Wait(waiting.SubmitTurn(new TurnSubmissionDto { ExpectedStateVersion = 1 }), "SubmitTurn");
                Require(!rejected.Success && rejected.ErrorCode == ErrorCodes.NotYourTurn, "oczekiwano " + ErrorCodes.NotYourTurn + ", jest " + rejected.ErrorCode);
                return rejected.ErrorCode + ": " + rejected.ErrorMessage;
            });

            await Check("Tura (SubmitTurn), zdarzenie TurnCompleted i suma po zmianie", async () =>
            {
                var sent = Clock.ElapsedMilliseconds;
                var accepted = await Wait(active.SubmitTurn(new TurnSubmissionDto
                {
                    ExpectedStateVersion = hostState.StateVersion,
                    FieldIndex = 0,
                    FlowerAt = new HexCoordDto { Q = 0, R = 0 },
                }), "SubmitTurn");
                Require(accepted.Success, accepted.ErrorMessage);
                var (hostTurn, hostAt) = await hostEvents.Turns.NextAsync("TurnCompleted");
                var (guestTurn, guestAt) = await guestEvents.Turns.NextAsync("TurnCompleted");
                var hostUpdate = StateUpdates.Apply(hostState, hostTurn);
                var guestUpdate = StateUpdates.Apply(guestState, guestTurn);
                Require(hostUpdate == StateUpdateResult.Applied && guestUpdate == StateUpdateResult.Applied,
                    "gospodarz: " + hostUpdate + ", gość: " + guestUpdate);
                return "TurnCompleted u obu graczy po " + (Math.Max(hostAt, guestAt) - sent) + " ms, wersja " + hostState.StateVersion;
            });

            await Check("Pełny stan (GetSnapshot) zgodny z kopią klienta", async () =>
            {
                var snapshot = await Wait(waiting.GetSnapshot(), "GetSnapshot");
                var copy = waiting == host ? hostState : guestState;
                Require(snapshot.StateHash == copy.StateHash, "serwer: " + snapshot.StateHash + ", klient: " + copy.StateHash);
                return "wersja " + snapshot.StateVersion;
            });
        }

        private async Task Check(string name, Func<Task<string>> body)
        {
            var step = new Step { Name = name };
            _steps.Add(step);
            try
            {
                step.Detail = await body();
                step.Passed = true;
                Debug.Log(LogPrefix + "OK   " + name + ": " + step.Detail);
            }
            catch (Exception exception)
            {
                step.Passed = false;
                step.Detail = exception.Message;
                Debug.LogError(LogPrefix + "BŁĄD " + name + ": " + exception.Message);
                throw new InvalidOperationException("Krok „" + name + "”: " + exception.Message, exception);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static Task Wait(Task task, string what) => Wait(WithResult(task), what);

        private static async Task<T> Wait<T>(Task<T> task, string what)
        {
            var deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!task.IsCompleted)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException("Brak odpowiedzi: " + what + ".");
                }

                await Task.Yield();
            }

            return await task;
        }

        private static async Task<bool> WithResult(Task task)
        {
            await task;
            return true;
        }

        private static string ServerAddress()
        {
            var page = new Uri(Application.absoluteURL);
            foreach (var part in page.Query.TrimStart('?').Split('&'))
            {
                var pair = part.Split(new[] { '=' }, 2);
                if (pair.Length == 2 && pair[0] == "server")
                {
                    return Uri.UnescapeDataString(pair[1]);
                }
            }

            return page.GetLeftPart(UriPartial.Authority);
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16, richText = true };

            // Układ na cały ekran z marginesami zamiast obszaru liczonego z Screen.width: przy powiększeniu ekranu
            // (np. 125%) IMGUI liczy współrzędne w punktach, a Screen.width podaje piksele, więc tekst wychodziłby poza okno.
            GUILayout.BeginHorizontal();
            GUILayout.Space(20);
            GUILayout.BeginVertical();
            GUILayout.Space(20);
            GUILayout.Label("<b>Łąka Kwietna: test połączenia WebGL z serwerem</b>", _style);
            foreach (var step in _steps)
            {
                var mark = step.Passed == null ? "…" : step.Passed.Value ? "<color=#7CFC7C>OK</color>" : "<color=#FF7070>BŁĄD</color>";
                GUILayout.Label(mark + "  " + step.Name + (string.IsNullOrEmpty(step.Detail) ? string.Empty : ": " + step.Detail), _style);
            }

            GUILayout.Space(10);
            GUILayout.Label("<b>" + _summary + "</b>", _style);
            GUILayout.EndVertical();
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
        }

        private sealed class Step
        {
            public string Name;
            public bool? Passed;
            public string Detail;
        }

        private sealed class TestPlayer : IGameClient
        {
            public readonly EventQueue<LobbyStateDto> Lobby = new EventQueue<LobbyStateDto>();
            public readonly EventQueue<GameSnapshotDto> Started = new EventQueue<GameSnapshotDto>();
            public readonly EventQueue<TurnCompletedEventDto> Turns = new EventQueue<TurnCompletedEventDto>();

            public Task LobbyUpdated(LobbyStateDto lobby) => Lobby.Add(lobby);

            public Task GameStarted(GameSnapshotDto snapshot) => Started.Add(snapshot);

            public Task ShopFieldSwapped(ShopFieldSwappedEventDto swapped) => Task.CompletedTask;

            public Task TurnCompleted(TurnCompletedEventDto completed) => Turns.Add(completed);

            public Task TurnPreviewShared(TurnPreviewDto preview) => Task.CompletedTask;

            public Task PlayerConnectionChanged(PlayerConnectionChangedEventDto change) => Task.CompletedTask;

            public Task GameFinished(GameResultDto result) => Task.CompletedTask;
        }

        private sealed class EventQueue<T>
        {
            private readonly Queue<(T Item, long At)> _items = new Queue<(T Item, long At)>();

            public Task Add(T item)
            {
                _items.Enqueue((item, Clock.ElapsedMilliseconds));
                return Task.CompletedTask;
            }

            public async Task<(T Item, long At)> NextAsync(string eventName)
            {
                var deadline = Time.realtimeSinceStartup + TimeoutSeconds;
                while (_items.Count == 0)
                {
                    if (Time.realtimeSinceStartup > deadline)
                    {
                        throw new TimeoutException("Nie przyszło zdarzenie " + eventName + ".");
                    }

                    await Task.Yield();
                }

                return _items.Dequeue();
            }
        }
    }
}
