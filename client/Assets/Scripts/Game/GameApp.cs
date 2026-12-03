using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LakaKwietna.Client.Board;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;
using LakaKwietna.Core.Scoring;
using UnityEngine;

namespace LakaKwietna.Client.Game
{
    public sealed class GameApp : MonoBehaviour
    {
        private enum View
        {
            None,
            Menu,
            Lobby,
            Game,
            Results,
        }

        private const string NameKey = "lk.name";
        private const float TopBar = 48f;
        private const float Margin = 16f;
        private const float LeftWidth = 236f;
        private const float RightWidth = 380f;
        private const float HintHeight = 54f;
        private const float ShopHeader = 38f;
        private const float ShopHeight = 176f;
        private const float ResultsWidth = 580f;
        private const float MinZoom = 1.5f;
        private const float MaxZoom = 14f;

        private static readonly string[] PlayerCounts = { "2", "3", "4", "5" };

        [SerializeField]
        private MeadowView meadowView;

        [SerializeField]
        private ShopView shopView;

        private readonly TurnPlanner _planner = new TurnPlanner();
        private readonly List<Rect> _blockers = new List<Rect>();
        private readonly Dictionary<string, int> _points = new Dictionary<string, int>();

        private GameClient _client;
        private Camera _camera;
        private View _view;
        private bool _dirty = true;
        private bool _busy;
        private string _status = string.Empty;
        private bool _statusError;
        private string _name = string.Empty;
        private string _code = string.Empty;
        private int _playerCountIndex;
        private string _viewedPlayerId;
        private string _expandedCardId;
        private bool _wasMyTurn;
        private bool _fitPending;
        private float _uiScale = 1f;
        private float _width = 1280f;
        private float _height = 720f;
        private Rect _meadowRegion;
        private Rect _shopRegion;
        private HexCoord? _hovered;
        private Vector3 _lastMouse;
        private MeadowScore _viewedScore;
        private Vector2 _resultsScroll;

        private bool ViewingMe => _client.PlayerId != null && _viewedPlayerId == _client.PlayerId;

        // ---------- cykl życia ----------

        private void Awake()
        {
            Application.runInBackground = true;
            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            }

            BoardSandbox.ConfigureCamera(_camera);
            if (meadowView == null)
            {
                meadowView = new GameObject("Łąka").AddComponent<MeadowView>();
                meadowView.transform.SetParent(transform, false);
            }

            meadowView.transform.rotation = Quaternion.identity;
            if (shopView == null)
            {
                shopView = new GameObject("Sklep").AddComponent<ShopView>();
            }

            shopView.AttachTo(_camera);
            shopView.gameObject.SetActive(false);

            _client = new GameClient(BrowserTools.ServerAddress());
            _client.Changed += () => _dirty = true;
            _name = PlayerPrefs.GetString(NameKey, string.Empty);
            _code = (BrowserTools.QueryParameter("kod") ?? string.Empty).Trim().ToUpperInvariant();
        }

        private async void Start()
        {
            if (_client.InSession)
            {
                _busy = true;
                SetStatus("Wracam do gry...");
                var error = await _client.ReconnectAsync();
                _busy = false;
                SetStatus(error ?? string.Empty, error != null);
            }
        }

        private void OnDestroy() => _client?.Dispose();

        private View CurrentView()
        {
            if (!_client.InSession)
            {
                return View.Menu;
            }

            var snapshot = _client.Snapshot;
            if (snapshot == null)
            {
                return View.Lobby;
            }

            return snapshot.Phase == GamePhase.Finished ? View.Results : View.Game;
        }

        private void Update()
        {
            _client.Tick(Time.realtimeSinceStartup);
            var view = CurrentView();
            if (view != _view)
            {
                EnterView(view);
            }

            ComputeLayout();
            if (_dirty)
            {
                _dirty = false;
                RefreshWorld();
            }

            if (_view == View.Game)
            {
                // Sklep leży w panelu interfejsu, więc po zmianie rozmiaru okna musi się przesunąć razem z nim.
                shopView.FitTo(ToScreen(_shopRegion));
            }

            HandleInput();
        }

        private void EnterView(View view)
        {
            _view = view;
            _dirty = true;
            _hovered = null;
            meadowView.ShowHover(null);
            switch (view)
            {
                case View.Game:
                    _viewedPlayerId = _client.PlayerId;
                    _fitPending = true;
                    _wasMyTurn = false;
                    SetStatus(string.Empty);
                    break;
                case View.Results:
                    _viewedPlayerId = _client.Snapshot.Result?.WinnerIds.FirstOrDefault() ?? _client.PlayerId;
                    _fitPending = true;
                    break;
                default:
                    BoardSandbox.ConfigureCamera(_camera);
                    break;
            }
        }

        // ---------- świat: łąka i sklep ----------

        private void RefreshWorld()
        {
            switch (_view)
            {
                case View.Game:
                    RefreshGame();
                    break;
                case View.Results:
                    RefreshResults();
                    break;
                default:
                    shopView.gameObject.SetActive(false);
                    meadowView.Render(new Meadow(12), Enumerable.Empty<HexCoord>());
                    break;
            }
        }

        private void RefreshGame()
        {
            var snapshot = _client.Snapshot;
            _planner.Load(snapshot, _client.PlayerId);
            if (_planner.IsActive && !_wasMyTurn)
            {
                // Na początku własnej tury widok wraca na własną łąkę.
                _viewedPlayerId = _client.PlayerId;
                _fitPending = true;
            }

            _wasMyTurn = _planner.IsActive;
            if (_client.FindPlayer(_viewedPlayerId) == null)
            {
                _viewedPlayerId = _client.PlayerId;
            }

            Meadow meadow;
            Shop shop;
            IEnumerable<HexCoord> allowed = Enumerable.Empty<HexCoord>();
            HexCoord? selected = null;
            var shopState = ShopViewState.Idle;
            if (ViewingMe)
            {
                meadow = _planner.DisplayMeadow;
                shop = _planner.DisplayShop;
                allowed = _planner.Allowed();
                selected = _planner.Selected;
                if (_planner.IsActive)
                {
                    shopState = _planner.ShopState();
                }
            }
            else
            {
                OtherPlayerView(snapshot, _client.FindPlayer(_viewedPlayerId), out meadow, out shop, out selected, out shopState);
            }

            meadowView.Render(meadow, allowed, selected);
            shopView.gameObject.SetActive(true);
            shopView.FitTo(ToScreen(_shopRegion));
            shopView.Render(shop, shopState);

            var personal = _client.FindPlayer(_viewedPlayerId)?.PersonalGoals ?? new List<PersonalGoalDefinition>();
            _viewedScore = ScoreCalculator.ScoreMeadow(meadow, snapshot.ActiveGoalCards, personal);
            ComputePoints(snapshot);

            if (_fitPending)
            {
                _fitPending = false;
                FitCamera(meadow);
            }
        }

        private void OtherPlayerView(GameSnapshotDto snapshot, PlayerStateDto player, out Meadow meadow, out Shop shop, out HexCoord? selected, out ShopViewState state)
        {
            var config = snapshot.Config;
            meadow = CoreMapper.ToMeadow(player.Meadow, config.BoardRadius);
            shop = CoreMapper.ToShop(snapshot.Shop, config.Shop);
            selected = null;
            state = ShopViewState.Idle;
            if (player.PlayerId != snapshot.CurrentPlayerId || !_client.Previews.TryGetValue(player.PlayerId, out var preview))
            {
                return;
            }

            state = new ShopViewState { SelectedField = preview.FieldIndex };
            var plan = CoreMapper.ToPlan(preview);
            if (plan == null || TurnRules.Validate(meadow, shop, plan, config) != null)
            {
                return;
            }

            var outcome = TurnRules.Apply(meadow, shop, plan, config);
            meadow = outcome.Meadow;
            shop = outcome.Shop;
            selected = plan.FlowerAt;
        }

        private void ComputePoints(GameSnapshotDto snapshot)
        {
            _points.Clear();
            foreach (var player in snapshot.Players)
            {
                var meadow = CoreMapper.ToMeadow(player.Meadow, snapshot.Config.BoardRadius);
                _points[player.PlayerId] = ScoreCalculator.ScoreMeadow(meadow, snapshot.ActiveGoalCards, player.PersonalGoals).Total;
            }
        }

        private void RefreshResults()
        {
            var snapshot = _client.Snapshot;
            shopView.gameObject.SetActive(false);
            var player = _client.FindPlayer(_viewedPlayerId) ?? _client.Me;
            var meadow = CoreMapper.ToMeadow(player.Meadow, snapshot.Config.BoardRadius);
            meadowView.Render(meadow, Enumerable.Empty<HexCoord>());
            if (_fitPending)
            {
                _fitPending = false;
                FitCamera(meadow);
            }
        }

        private void FitCamera(Meadow meadow)
        {
            var size = meadowView.HexSize;
            var cells = meadow.Cells.Keys.ToList();
            if (cells.Count == 0)
            {
                cells.Add(HexCoord.Zero);
            }

            var points = cells.Select(c => HexLayout.ToWorld(c, size)).ToList();
            var min = new Vector2(points.Min(p => p.x), points.Min(p => p.y)) - (Vector2.one * size * 2.6f);
            var max = new Vector2(points.Max(p => p.x), points.Max(p => p.y)) + (Vector2.one * size * 2.6f);
            var region = ToScreen(_meadowRegion);
            var ortho = Mathf.Max(
                (max.y - min.y) * Screen.height / (2f * region.height),
                (max.x - min.x) * Screen.height / (2f * region.width));
            _camera.orthographicSize = Mathf.Clamp(ortho, 2.4f, MaxZoom);
            CenterOn((min + max) / 2f);
        }

        private void CenterOn(Vector2 world)
        {
            var region = ToScreen(_meadowRegion);
            var worldPerPixel = 2f * _camera.orthographicSize / Screen.height;
            var x = world.x + (((Screen.width / 2f) - region.center.x) * worldPerPixel);
            var y = world.y + ((region.center.y - (Screen.height / 2f)) * worldPerPixel);
            _camera.transform.position = new Vector3(x, y, -10f);
        }

        // ---------- mysz ----------

        private void HandleInput()
        {
            if (_view != View.Game && _view != View.Results)
            {
                return;
            }

            var mouse = Input.mousePosition;
            var gui = new Vector2(mouse.x / _uiScale, (Screen.height - mouse.y) / _uiScale);
            var overUi = _blockers.Any(r => r.Contains(gui));
            var overShop = _view == View.Game && !overUi && shopView.gameObject.activeSelf && shopView.Contains(_camera, mouse);
            var inMeadow = !overUi && !overShop && _meadowRegion.Contains(gui);

            HexCoord? hovered = null;
            if (inMeadow && meadowView.TryGetHexAt(_camera, mouse, out var underMouse))
            {
                hovered = underMouse;
            }

            if (hovered != _hovered)
            {
                _hovered = hovered;
                meadowView.ShowHover(hovered);
            }

            if (_view == View.Game && Input.GetMouseButtonDown(0) && !_busy && _planner.IsActive && ViewingMe)
            {
                if (overShop && shopView.TryGetItemAt(_camera, mouse, out var field, out var slot))
                {
                    _planner.ClickShop(field, slot);
                    PlanChanged();
                }
                else if (hovered is HexCoord hex)
                {
                    var swap = _planner.ClickMeadow(hex);
                    PlanChanged();
                    if (swap.HasValue)
                    {
                        var chosen = swap.Value;
                        Run(() => SwapAsync(chosen.Field, chosen.At));
                    }
                }
            }

            if ((Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) && inMeadow)
            {
                _lastMouse = mouse;
                _panning = true;
            }
            else if (_panning && (Input.GetMouseButton(1) || Input.GetMouseButton(2)))
            {
                var worldPerPixel = 2f * _camera.orthographicSize / Screen.height;
                var delta = mouse - _lastMouse;
                _camera.transform.position -= new Vector3(delta.x * worldPerPixel, delta.y * worldPerPixel, 0f);
                _lastMouse = mouse;
            }
            else
            {
                _panning = false;
            }

            var scroll = Input.mouseScrollDelta.y;
            if (inMeadow && Mathf.Abs(scroll) > 0.01f)
            {
                Zoom(1f - (Mathf.Sign(scroll) * 0.1f));
            }
        }

        private bool _panning;

        private void Zoom(float factor)
        {
            // Przybliżenie wokół środka obszaru łąki: punkt świata w środku zostaje na miejscu.
            var region = ToScreen(_meadowRegion);
            var center = _camera.ScreenToWorldPoint(new Vector3(region.center.x, Screen.height - region.center.y, 10f));
            _camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize * factor, MinZoom, MaxZoom);
            CenterOn(center);
        }

        private void PlanChanged()
        {
            _dirty = true;
            if (_planner.IsActive)
            {
                _client.SharePreview(_planner.PreviewDto());
            }
        }

        // ---------- akcje ----------

        private async void Run(Func<Task> action)
        {
            if (_busy)
            {
                return;
            }

            _busy = true;
            try
            {
                await action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SetStatus("Błąd: " + exception.Message, true);
            }
            finally
            {
                _busy = false;
                _dirty = true;
            }
        }

        private async Task CreateAsync()
        {
            if (!RememberName())
            {
                return;
            }

            SetStatus("Tworzę grę...");
            var error = await _client.CreateGameAsync(_name.Trim(), _playerCountIndex + 2);
            SetStatus(error ?? string.Empty, error != null);
        }

        private async Task JoinAsync()
        {
            if (!RememberName())
            {
                return;
            }

            if (_code.Trim().Length == 0)
            {
                SetStatus("Wpisz kod gry, który podał gospodarz.", true);
                return;
            }

            SetStatus("Dołączam...");
            var error = await _client.JoinGameAsync(_code.Trim().ToUpperInvariant(), _name.Trim());
            SetStatus(error ?? string.Empty, error != null);
        }

        private async Task StartGameAsync()
        {
            var result = await _client.StartGameAsync();
            SetStatus(result.Success ? string.Empty : result.ErrorMessage ?? "Nie udało się rozpocząć gry.", !result.Success);
        }

        private async Task LeaveAsync()
        {
            await _client.LeaveAsync();
            SetStatus(string.Empty);
        }

        private async Task SubmitAsync()
        {
            var result = await _client.SubmitTurnAsync(_planner.Submission());
            if (!result.Success)
            {
                _planner.Rejected(result.ErrorMessage ?? result.ErrorCode ?? "nieznany błąd");
            }
        }

        private async Task SwapAsync(int field, HexCoord at)
        {
            var result = await _client.SwapShopFieldAsync(new SwapShopFieldRequest
            {
                ExpectedStateVersion = _client.Snapshot.StateVersion,
                FreeInsectAt = CoreMapper.ToDto(at),
                FieldIndex = field,
            });

            // Zdarzenie ShopFieldSwapped przychodzi przed wynikiem, więc stan jest już nowy.
            RefreshWorld();
            if (result.Success)
            {
                _planner.ShowInfo($"Wymieniono {TurnPlanner.FieldName(field)} pole sklepu. Wybierz kafelek albo wymień kolejne pole.");
            }
            else
            {
                _planner.ShowError("Serwer odrzucił wymianę: " + result.ErrorMessage);
            }
        }

        private bool RememberName()
        {
            var name = _name.Trim();
            if (name.Length == 0)
            {
                SetStatus("Wpisz swoją nazwę.", true);
                return false;
            }

            PlayerPrefs.SetString(NameKey, name);
            PlayerPrefs.Save();
            return true;
        }

        private void SetStatus(string text, bool error = false)
        {
            _status = text;
            _statusError = error;
        }

        // ---------- interfejs (IMGUI) ----------

        private void ComputeLayout()
        {
            _uiScale = Ui.Scale;
            _width = Screen.width / _uiScale;
            _height = Screen.height / _uiScale;
            if (_view == View.Results)
            {
                var left = Margin + ResultsWidth + Margin;
                _meadowRegion = new Rect(left, TopBar + Margin, _width - left - Margin, _height - TopBar - (2f * Margin));
            }
            else
            {
                var left = Margin + LeftWidth + Margin;
                var right = _width - Margin - RightWidth - Margin;
                _meadowRegion = new Rect(left, TopBar + Margin, right - left, _height - TopBar - (3f * Margin) - HintHeight);
            }

            _shopRegion = new Rect(_width - Margin - RightWidth + 6f, TopBar + Margin + ShopHeader, RightWidth - 12f, ShopHeight);
        }

        private Rect ToScreen(Rect rect) => new Rect(rect.x * _uiScale, rect.y * _uiScale, rect.width * _uiScale, rect.height * _uiScale);

        private void OnGUI()
        {
            ComputeLayout();
            GUI.matrix = Matrix4x4.Scale(new Vector3(_uiScale, _uiScale, 1f));
            if (Event.current.type == EventType.Layout)
            {
                _blockers.Clear();
            }

            switch (_view)
            {
                case View.Menu:
                    DrawMenu();
                    break;
                case View.Lobby:
                    DrawLobby();
                    break;
                case View.Game:
                    DrawGame();
                    break;
                case View.Results:
                    DrawResults();
                    break;
            }
        }

        private void Block(Rect rect)
        {
            if (Event.current.type == EventType.Layout || Event.current.type == EventType.Repaint)
            {
                if (!_blockers.Contains(rect))
                {
                    _blockers.Add(rect);
                }
            }
        }

        private void DrawTopBar(string center)
        {
            var bar = new Rect(0f, 0f, _width, TopBar);
            GUI.Box(bar, GUIContent.none, Ui.Bar);
            Block(bar);
            var title = _client.JoinCode != null && _view != View.Menu ? $"Łąka Kwietna  ·  gra {_client.JoinCode}" : "Łąka Kwietna";
            GUI.Label(new Rect(20f, 0f, 320f, TopBar), title, VerticalCenter(Ui.BarText));
            GUI.Label(new Rect(_width / 2f - 300f, 0f, 600f, TopBar), center, VerticalCenter(Ui.BarCenter));

            var (color, text) = ConnectionLabel();
            var style = VerticalCenter(Ui.BarRight);
            GUI.Label(new Rect(_width - 220f, 0f, 200f, TopBar), text, style);
            var textWidth = style.CalcSize(new GUIContent(text)).x;
            Ui.Dot(new Rect(_width - 20f - textWidth - 20f, (TopBar / 2f) - 6f, 12f, 12f), color);
        }

        private (Color Color, string Text) ConnectionLabel()
        {
            switch (_client.State)
            {
                case ConnectionState.Online:
                    return (Ui.Ok, "połączono");
                case ConnectionState.Connecting:
                    return (Ui.Warning, "łączenie...");
                case ConnectionState.Reconnecting:
                    return (Ui.Warning, "ponowne łączenie...");
                default:
                    return (Ui.Muted, "bez połączenia");
            }
        }

        private static GUIStyle VerticalCenter(GUIStyle style)
        {
            switch (style.alignment)
            {
                case TextAnchor.UpperCenter:
                case TextAnchor.LowerCenter:
                    return Ui.Aligned(style, TextAnchor.MiddleCenter);
                case TextAnchor.UpperRight:
                case TextAnchor.LowerRight:
                    return Ui.Aligned(style, TextAnchor.MiddleRight);
                case TextAnchor.UpperLeft:
                case TextAnchor.LowerLeft:
                    return Ui.Aligned(style, TextAnchor.MiddleLeft);
                default:
                    return style;
            }
        }

        // ---------- menu ----------

        private void DrawMenu()
        {
            DrawTopBar(string.Empty);
            var card = new Rect((_width / 2f) - 250f, Mathf.Max(TopBar + 20f, (_height / 2f) - 255f), 500f, 510f);
            GUI.Box(card, GUIContent.none, Ui.Panel);
            GUILayout.BeginArea(new Rect(card.x + 32f, card.y + 24f, card.width - 64f, card.height - 40f));

            GUILayout.Label("Łąka Kwietna", Ui.Title, GUILayout.Height(40f));
            GUILayout.Label("Gra planszowa przez internet dla 2-5 graczy", Ui.MutedCenter);
            GUILayout.Space(18f);

            GUILayout.Label("Twoja nazwa", Ui.Header);
            _name = GUILayout.TextField(_name, 20, Ui.Field, GUILayout.Height(38f));
            GUILayout.Space(16f);

            GUI.enabled = !_busy && _client.State != ConnectionState.Reconnecting;
            GUILayout.Label("Nowa gra", Ui.Header);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Liczba graczy:", Ui.Body, GUILayout.Width(120f), GUILayout.Height(34f));
            for (var i = 0; i < PlayerCounts.Length; i++)
            {
                var style = i == _playerCountIndex ? Ui.Primary : Ui.Secondary;
                if (GUILayout.Button(PlayerCounts[i], style, GUILayout.Width(44f), GUILayout.Height(34f)))
                {
                    _playerCountIndex = i;
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            if (GUILayout.Button("Utwórz grę", Ui.Primary, GUILayout.Height(44f)))
            {
                Run(CreateAsync);
            }

            GUILayout.Space(18f);
            GUILayout.Label("Dołącz do gry", Ui.Header);
            GUILayout.BeginHorizontal();
            _code = GUILayout.TextField(_code, 5, Ui.Field, GUILayout.Height(40f)).ToUpperInvariant();
            if (GUILayout.Button("Dołącz", Ui.Secondary, GUILayout.Width(130f), GUILayout.Height(40f)))
            {
                Run(JoinAsync);
            }

            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUILayout.Space(14f);
            DrawStatus();
            GUILayout.FlexibleSpace();
            GUILayout.Label("Serwer: " + _client.ServerAddress, Ui.MutedCenter);
            GUILayout.EndArea();

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && !_busy)
            {
                Run(_code.Trim().Length > 0 ? (Func<Task>)JoinAsync : CreateAsync);
                Event.current.Use();
            }
        }

        private void DrawStatus()
        {
            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Label(Ui.Colored(_status, _statusError ? Ui.Error : Ui.GreenDark), Ui.BodyCenter);
            }
        }

        // ---------- lobby ----------

        private void DrawLobby()
        {
            var lobby = _client.Lobby;
            DrawTopBar(lobby == null ? string.Empty : "Lobby");
            var card = new Rect((_width / 2f) - 300f, Mathf.Max(TopBar + 20f, (_height / 2f) - 280f), 600f, 560f);
            GUI.Box(card, GUIContent.none, Ui.Panel);
            GUILayout.BeginArea(new Rect(card.x + 36f, card.y + 22f, card.width - 72f, card.height - 36f));
            if (lobby == null)
            {
                GUILayout.Label("Wracam do gry...", Ui.BodyCenter);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Wróć do menu", Ui.Secondary, GUILayout.Height(44f)))
                {
                    Run(LeaveAsync);
                }

                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("Kod gry: przekaż go innym graczom", Ui.MutedCenter);
            GUILayout.Label(Spaced(lobby.JoinCode), Ui.Code, GUILayout.Height(62f));
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Kopiuj kod", Ui.Small, GUILayout.Width(120f), GUILayout.Height(28f)))
            {
                BrowserTools.Copy(lobby.JoinCode);
                SetStatus("Skopiowano kod gry.");
            }

            GUILayout.Space(10f);

            if (GUILayout.Button("Kopiuj link do gry", Ui.Small, GUILayout.Width(160f), GUILayout.Height(28f)))
            {
                BrowserTools.Copy(_client.ServerAddress.TrimEnd('/') + "/?kod=" + lobby.JoinCode);
                SetStatus("Skopiowano link: kto go otworzy, ma od razu wpisany kod.");
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(14f);

            GUILayout.Label($"Gracze {lobby.Players.Count}/{lobby.MaxPlayers}", Ui.Header);
            GUILayout.Space(4f);
            foreach (var player in lobby.Players)
            {
                var rect = GUILayoutUtility.GetRect(10f, 42f, GUILayout.ExpandWidth(true));
                GUI.Box(rect, GUIContent.none, Ui.Row);
                Ui.Dot(new Rect(rect.x + 14f, rect.y + 15f, 12f, 12f), player.IsConnected ? Ui.Ok : Ui.Error);
                var you = player.PlayerId == _client.PlayerId ? " (Ty)" : string.Empty;
                GUI.Label(new Rect(rect.x + 36f, rect.y, rect.width - 160f, rect.height), player.Name + you, VerticalCenter(Ui.Body));
                var note = player.PlayerId == lobby.HostPlayerId ? "gospodarz" : player.IsConnected ? string.Empty : "rozłączony";
                GUI.Label(new Rect(rect.xMax - 130f, rect.y, 116f, rect.height), note, VerticalCenterRight(Ui.MutedRight));
                GUILayout.Space(6f);
            }

            for (var i = lobby.Players.Count; i < lobby.MaxPlayers; i++)
            {
                var rect = GUILayoutUtility.GetRect(10f, 42f, GUILayout.ExpandWidth(true));
                GUI.Box(rect, GUIContent.none, Ui.Frame);
                GUI.Label(rect, "wolne miejsce", VerticalCenterMiddle(Ui.MutedCenter));
                GUILayout.Space(6f);
            }

            GUILayout.FlexibleSpace();
            var isHost = lobby.HostPlayerId == _client.PlayerId;
            GUILayout.Label(LobbyHint(lobby, isHost), Ui.MutedCenter);
            DrawStatus();
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUI.enabled = !_busy;
            if (GUILayout.Button("Opuść", Ui.Secondary, GUILayout.Width(200f), GUILayout.Height(46f)))
            {
                Run(LeaveAsync);
            }

            GUILayout.FlexibleSpace();
            if (isHost)
            {
                GUI.enabled = !_busy && lobby.CanStart;
                if (GUILayout.Button("Rozpocznij grę", Ui.Primary, GUILayout.Width(220f), GUILayout.Height(46f)))
                {
                    Run(StartGameAsync);
                }
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static string LobbyHint(LobbyStateDto lobby, bool isHost)
        {
            if (!isHost)
            {
                return "Czekamy, aż gospodarz rozpocznie grę.";
            }

            if (lobby.Players.Count < 2)
            {
                return "Do rozpoczęcia gry potrzeba co najmniej 2 graczy.";
            }

            return lobby.CanStart
                ? "Możesz rozpocząć grę."
                : "Za mało kart celów osobistych dla tylu graczy: każdy potrzebuje jednej większej i jednej mniejszej karty.";
        }

        private static string Spaced(string code) => string.Join(" ", (code ?? string.Empty).ToCharArray());

        // ---------- rozgrywka ----------

        private void DrawGame()
        {
            var snapshot = _client.Snapshot;
            var current = _client.FindPlayer(snapshot.CurrentPlayerId);
            var turn = current == null ? "koniec gry" : current.PlayerId == _client.PlayerId ? $"{current.Name} (Ty)" : current.Name;
            DrawTopBar($"Runda {snapshot.Round} / {snapshot.Rounds}  ·  Tura: {turn}");

            DrawPlayers(snapshot, out var playersBottom);
            DrawGoalCards(snapshot, playersBottom + 10f);
            DrawMeadowFrame(snapshot);
            DrawHint(snapshot, current);
            DrawRightColumn(snapshot);
        }

        private void DrawPlayers(GameSnapshotDto snapshot, out float bottom)
        {
            var players = snapshot.Players.OrderBy(p => p.SeatOrder).ToList();
            var panel = new Rect(Margin, TopBar + Margin, LeftWidth, 46f + (players.Count * 40f));
            GUI.Box(panel, GUIContent.none, Ui.Panel);
            Block(panel);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 10f, 120f, 24f), "Gracze", Ui.Header);
            GUI.Label(new Rect(panel.xMax - 110f, panel.y + 13f, 96f, 20f), "punkty", Ui.MutedRight);

            var y = panel.y + 40f;
            foreach (var player in players)
            {
                var row = new Rect(panel.x + 8f, y, panel.width - 16f, 36f);
                var selected = player.PlayerId == _viewedPlayerId;
                if (GUI.Button(row, GUIContent.none, selected ? Ui.RowSelected : Ui.Row))
                {
                    _viewedPlayerId = player.PlayerId;
                    _fitPending = true;
                    _dirty = true;
                }

                var isCurrent = player.PlayerId == snapshot.CurrentPlayerId;
                var name = $"{player.SeatOrder + 1}. {player.Name}" + (player.PlayerId == _client.PlayerId ? " (Ty)" : string.Empty);
                GUI.Label(new Rect(row.x + 10f, row.y, row.width - 70f, row.height), isCurrent ? $"<b>{name}</b>" : name, VerticalCenter(Ui.Body));
                if (isCurrent)
                {
                    Ui.Dot(new Rect(row.xMax - 104f, row.y + 13f, 10f, 10f), Ui.Green);
                }

                var points = _points.TryGetValue(player.PlayerId, out var value) ? value : 0;
                var right = player.IsConnected ? $"{points}" : Ui.Colored("rozłączony", Ui.Error);
                GUI.Label(new Rect(row.xMax - 96f, row.y, 86f, row.height), right, VerticalCenterRight(Ui.MutedRight));
                y += 40f;
            }

            bottom = panel.yMax;
        }

        private void DrawGoalCards(GameSnapshotDto snapshot, float top)
        {
            var panel = new Rect(Margin, top, LeftWidth, _height - top - Margin);
            GUI.Box(panel, GUIContent.none, Ui.Panel);
            Block(panel);
            var whose = ViewingMe ? "twoja łąka" : (_client.FindPlayer(_viewedPlayerId)?.Name ?? string.Empty);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 10f, 140f, 24f), "Karty celów", Ui.Header);
            GUI.Label(new Rect(panel.xMax - 110f, panel.y + 13f, 96f, 20f), whose, Ui.MutedRight);

            var y = panel.y + 42f;
            foreach (var card in snapshot.ActiveGoalCards)
            {
                var score = _viewedScore?.GoalCards.FirstOrDefault(c => c.Card.Id == card.Id);
                var expanded = _expandedCardId == card.Id;
                var row = new Rect(panel.x + 8f, y, panel.width - 16f, 44f);
                if (GUI.Button(row, GUIContent.none, expanded ? Ui.RowSelected : Ui.Row))
                {
                    _expandedCardId = expanded ? null : card.Id;
                }

                Ui.GoalChip(new Rect(row.x + 8f, row.y + 8f, 28f, 28f), card.Target);
                GUI.Label(new Rect(row.x + 44f, row.y + 3f, row.width - 96f, 22f), ShortName(card), Ui.Body);
                GUI.Label(new Rect(row.x + 44f, row.y + 23f, row.width - 96f, 18f), ElementName(card.Target), Ui.MutedText);
                var points = score == null ? "-" : $"{score.Points} pkt";
                GUI.Label(new Rect(row.xMax - 60f, row.y, 52f, row.height), points, VerticalCenterRight(Ui.MutedRight));
                y += 48f;

                if (expanded)
                {
                    var measured = score == null ? string.Empty : $"Teraz: {score.Measured} = {score.Points} pkt. ";
                    var text = $"{card.Name}: {card.Description}\n{measured}Punkty: {ScoringText(card)}";
                    var height = Ui.MutedText.CalcHeight(new GUIContent(text), panel.width - 32f) + 8f;
                    GUI.Label(new Rect(panel.x + 16f, y, panel.width - 32f, height), text, Ui.MutedText);
                    y += height + 6f;
                }
            }

            if (y + 22f < panel.yMax)
            {
                GUI.Label(new Rect(panel.x + 14f, panel.yMax - 26f, panel.width - 28f, 20f), "Kliknij kartę, żeby zobaczyć punktację.", Ui.MutedText);
            }
        }

        private void DrawMeadowFrame(GameSnapshotDto snapshot)
        {
            GUI.Box(_meadowRegion, GUIContent.none, Ui.Frame);
            var viewed = _client.FindPlayer(_viewedPlayerId);
            var title = ViewingMe ? "Moja łąka" : $"Łąka: {viewed?.Name}";
            if (!ViewingMe && viewed != null && viewed.PlayerId == snapshot.CurrentPlayerId && _client.Previews.ContainsKey(viewed.PlayerId))
            {
                title += "  (podgląd niezatwierdzonej tury)";
            }

            GUI.Label(new Rect(_meadowRegion.x + 16f, _meadowRegion.y + 10f, 460f, 24f), title, Ui.Header);

            var buttons = new Rect(_meadowRegion.xMax - 150f, _meadowRegion.y + 10f, 136f, 32f);
            Block(buttons);
            if (GUI.Button(new Rect(buttons.x, buttons.y, 32f, 32f), "-", Ui.Small))
            {
                Zoom(1.2f);
            }

            if (GUI.Button(new Rect(buttons.x + 38f, buttons.y, 32f, 32f), "+", Ui.Small))
            {
                Zoom(1f / 1.2f);
            }

            if (GUI.Button(new Rect(buttons.x + 76f, buttons.y, 60f, 32f), "Cała", Ui.Small))
            {
                _fitPending = true;
                _dirty = true;
            }

            if (ViewingMe || viewed == null)
            {
                return;
            }

            var back = new Rect(_meadowRegion.x + 16f, _meadowRegion.y + 40f, 170f, 30f);
            Block(back);
            if (GUI.Button(back, "Wróć do mojej łąki", Ui.Small))
            {
                _viewedPlayerId = _client.PlayerId;
                _fitPending = true;
                _dirty = true;
            }
        }

        private void DrawHint(GameSnapshotDto snapshot, PlayerStateDto current)
        {
            var bar = new Rect(_meadowRegion.x, _meadowRegion.yMax + Margin, _meadowRegion.width, HintHeight);
            GUI.Box(bar, GUIContent.none, Ui.Panel);
            Block(bar);
            // Pasek pokazuje tylko błędy: niedozwolony ruch, odrzuconą turę albo zerwane połączenie.
            var text = string.Empty;
            if (_client.State == ConnectionState.Reconnecting)
            {
                text = Ui.Colored("Połączenie zerwane. Wracam do gry...", Ui.Error);
            }
            else if (_planner.IsActive && _planner.MessageIsError && !string.IsNullOrEmpty(_planner.Message))
            {
                text = Ui.Colored(_planner.Message, Ui.Error);
            }

            var counter = _planner.IsActive ? $"zapylenia {_planner.Pollinations}/{_planner.MaxPollinations}" : string.Empty;
            GUI.Label(new Rect(bar.x + 16f, bar.y, bar.width - 150f, bar.height), text, VerticalCenter(Ui.Body));
            GUI.Label(new Rect(bar.xMax - 130f, bar.y, 116f, bar.height), counter, VerticalCenterRight(Ui.MutedRight));
        }

        private void DrawRightColumn(GameSnapshotDto snapshot)
        {
            var x = _width - Margin - RightWidth;
            var top = TopBar + Margin;

            // Sklep: ramka z nagłówkiem; sam sklep rysuje ShopView w prostokącie _shopRegion.
            var shopFrame = new Rect(x, top, RightWidth, ShopHeader + ShopHeight);
            GUI.Box(shopFrame, GUIContent.none, Ui.Frame);
            var header = new Rect(x, top, RightWidth, ShopHeader);
            Block(header);
            GUI.Label(new Rect(x + 14f, top + 8f, 120f, 24f), "Sklep", Ui.Header);
            GUI.Label(new Rect(shopFrame.xMax - 170f, top + 11f, 156f, 20f), $"w puli: {snapshot.TilePoolRemaining}", Ui.MutedRight);

            // Przyciski akcji od dołu.
            var buttonsTop = _height - Margin - 48f;
            var swapTop = buttonsTop - 8f - 38f;
            var goalsTop = shopFrame.yMax + 10f;
            DrawPersonalGoals(snapshot, new Rect(x, goalsTop, RightWidth, swapTop - 10f - goalsTop));

            var swap = new Rect(x, swapTop, RightWidth, 38f);
            var undo = new Rect(x, buttonsTop, 130f, 48f);
            var submit = new Rect(x + 140f, buttonsTop, RightWidth - 140f, 48f);
            Block(swap);
            Block(new Rect(x, buttonsTop, RightWidth, 48f));
            var canAct = !_busy && _planner.IsActive && ViewingMe && _client.State == ConnectionState.Online;

            GUI.enabled = canAct && (_planner.IsSwapping || _planner.CanSwap);
            var swapLabel = _planner.IsSwapping ? "Anuluj wymianę pola" : "Wymień pole sklepu (za wolnego owada)";
            if (GUI.Button(swap, swapLabel, Ui.Small))
            {
                if (_planner.IsSwapping)
                {
                    _planner.CancelSwap();
                }
                else
                {
                    _planner.BeginSwap();
                }

                PlanChanged();
            }

            GUI.enabled = canAct && _planner.HasChanges;
            if (GUI.Button(undo, "Cofnij", Ui.Secondary))
            {
                _planner.Undo();
                PlanChanged();
            }

            GUI.enabled = canAct && _planner.CanSubmit;
            if (GUI.Button(submit, _busy ? "Wysyłanie..." : "Zatwierdź turę", Ui.Primary))
            {
                Run(SubmitAsync);
            }

            GUI.enabled = true;
        }

        private void DrawPersonalGoals(GameSnapshotDto snapshot, Rect panel)
        {
            GUI.Box(panel, GUIContent.none, Ui.Panel);
            Block(panel);
            var viewed = _client.FindPlayer(_viewedPlayerId);
            var title = ViewingMe || viewed == null ? "Twoje cele osobiste" : $"Cele osobiste: {viewed.Name}";
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, 22f), title, Ui.Header);
            var goals = viewed?.PersonalGoals ?? new List<PersonalGoalDefinition>();
            if (goals.Count == 0)
            {
                return;
            }

            // _viewedScore liczy łąkę oglądanego gracza z jego celami osobistymi (RefreshGame).
            var score = _viewedScore;
            var cardWidth = (panel.width - 28f - ((goals.Count - 1) * 10f)) / goals.Count;
            for (var i = 0; i < goals.Count; i++)
            {
                var goal = goals[i];
                var card = new Rect(panel.x + 14f + (i * (cardWidth + 10f)), panel.y + 36f, cardWidth, panel.height - 46f);
                GUI.Box(card, GUIContent.none, Ui.Row);
                Ui.PersonalGoalShape(new Rect(card.x + 8f, card.y + 6f, card.width - 16f, card.height - 52f), goal);
                GUI.Label(new Rect(card.x, card.yMax - 44f, card.width, 20f), $"{goal.PointsFull} / {goal.PointsMissingOne} pkt", Ui.BodyCenter);
                var outcome = score?.PersonalGoals.FirstOrDefault(g => g.Goal.Id == goal.Id)?.Outcome ?? PersonalGoalOutcome.NotAchieved;
                GUI.Label(new Rect(card.x, card.yMax - 24f, card.width, 18f), OutcomeText(outcome), Ui.MutedCenter);
            }
        }

        // ---------- wyniki ----------

        private void DrawResults()
        {
            var snapshot = _client.Snapshot;
            DrawTopBar("Koniec gry  ·  wyniki");
            var result = snapshot.Result;
            var panel = new Rect(Margin, TopBar + Margin, ResultsWidth, _height - TopBar - (2f * Margin));
            GUI.Box(panel, GUIContent.none, Ui.Panel);
            Block(panel);
            GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 14f, panel.width - 40f, panel.height - 24f));
            if (result == null)
            {
                GUILayout.Label("Liczenie punktów...", Ui.BodyCenter);
                GUILayout.EndArea();
                return;
            }

            var winners = result.Scores.Where(s => result.WinnerIds.Contains(s.PlayerId)).ToList();
            var best = winners.FirstOrDefault()?.Total ?? 0;
            var headline = winners.Count > 1
                ? $"Remis: {string.Join(", ", winners.Select(w => w.Name))}: {best} pkt"
                : $"Wygrywa {winners.FirstOrDefault()?.Name}: {best} pkt";
            GUILayout.Label(headline, Ui.Title, GUILayout.Height(44f));
            GUILayout.Space(8f);

            var header = GUILayoutUtility.GetRect(10f, 20f, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(header.x + 10f, header.y, 200f, header.height), "Miejsce i gracz", VerticalCenter(Ui.MutedText));
            Cell(header, 210f, "zapylenia", 80f);
            Cell(header, 290f, "karty", 70f);
            Cell(header, 360f, "cele os.", 70f);
            Cell(header, 430f, "suma", 70f);

            foreach (var score in result.Scores)
            {
                var rect = GUILayoutUtility.GetRect(10f, 38f, GUILayout.ExpandWidth(true));
                var selected = score.PlayerId == _viewedPlayerId;
                if (GUI.Button(rect, GUIContent.none, selected ? Ui.RowSelected : Ui.Row))
                {
                    _viewedPlayerId = score.PlayerId;
                    _fitPending = true;
                    _dirty = true;
                }

                var you = score.PlayerId == _client.PlayerId ? " (Ty)" : string.Empty;
                GUI.Label(new Rect(rect.x + 10f, rect.y, 200f, rect.height), $"{score.Rank}. {score.Name}{you}", VerticalCenter(Ui.Body));
                var cards = score.GoalCards.Sum(c => c.Points);
                var personal = score.PersonalGoals.Sum(g => g.Points);
                Cell(rect, 210f, score.PollinationPoints.ToString(), 80f);
                Cell(rect, 290f, cards.ToString(), 70f);
                Cell(rect, 360f, personal.ToString(), 70f);
                Cell(rect, 430f, $"<b>{score.Total}</b>", 70f);
                GUILayout.Space(4f);
            }

            GUILayout.Space(10f);
            var viewed = result.Scores.FirstOrDefault(s => s.PlayerId == _viewedPlayerId) ?? result.Scores.First();
            GUILayout.Label($"Szczegóły: {viewed.Name}", Ui.Header);
            _resultsScroll = GUILayout.BeginScrollView(_resultsScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            foreach (var cardScore in viewed.GoalCards)
            {
                var card = snapshot.ActiveGoalCards.FirstOrDefault(c => c.Id == cardScore.CardId);
                var rect = GUILayoutUtility.GetRect(10f, 30f, GUILayout.ExpandWidth(true));
                if (card != null)
                {
                    Ui.GoalChip(new Rect(rect.x + 2f, rect.y + 4f, 22f, 22f), card.Target);
                }

                var name = card == null ? cardScore.CardId : $"{card.Name} ({ElementName(card.Target)})";
                GUI.Label(new Rect(rect.x + 32f, rect.y, rect.width - 170f, rect.height), name, VerticalCenter(Ui.Body));
                GUI.Label(new Rect(rect.xMax - 140f, rect.y, 130f, rect.height), $"wynik {cardScore.Measured} = {cardScore.Points} pkt", VerticalCenterRight(Ui.MutedRight));
            }

            GUILayout.Space(8f);
            GUILayout.Label("Cele osobiste", Ui.Header);
            var goalsRow = GUILayoutUtility.GetRect(10f, 150f, GUILayout.ExpandWidth(true));
            var count = Math.Max(1, viewed.PersonalGoals.Count);
            var width = (goalsRow.width - ((count - 1) * 10f)) / count;
            for (var i = 0; i < viewed.PersonalGoals.Count; i++)
            {
                var goal = viewed.PersonalGoals[i];
                var card = new Rect(goalsRow.x + (i * (width + 10f)), goalsRow.y + 4f, width, goalsRow.height - 8f);
                GUI.Box(card, GUIContent.none, Ui.Row);
                Ui.PersonalGoalShape(new Rect(card.x + 8f, card.y + 6f, card.width - 16f, card.height - 54f), goal.Goal);
                var outcomeText = OutcomeText(goal.Outcome);
                var summary = outcomeText.Length > 0 ? $"{outcomeText}: {goal.Points} pkt" : $"{goal.Points} pkt";
                GUI.Label(new Rect(card.x, card.yMax - 46f, card.width, 20f), summary, Ui.BodyCenter);
                GUI.Label(new Rect(card.x, card.yMax - 25f, card.width, 18f), $"cały {goal.Goal.PointsFull} / bez 1 pola {goal.Goal.PointsMissingOne}", Ui.MutedCenter);
            }

            GUILayout.EndScrollView();
            GUILayout.Space(8f);
            GUI.enabled = !_busy;
            if (GUILayout.Button("Wróć do menu", Ui.Primary, GUILayout.Height(46f)))
            {
                Run(LeaveAsync);
            }

            GUI.enabled = true;
            GUILayout.EndArea();

            var title = new Rect(_meadowRegion.x + 16f, _meadowRegion.y + 10f, 400f, 24f);
            GUI.Box(_meadowRegion, GUIContent.none, Ui.Frame);
            GUI.Label(title, $"Łąka: {viewed.Name}", Ui.Header);
        }

        private static void Cell(Rect row, float x, string text, float width) =>
            GUI.Label(new Rect(row.x + x, row.y, width, row.height), text, VerticalCenterRight(Ui.MutedRight));

        // ---------- teksty ----------

        private static string ElementName(GoalTarget target)
        {
            if (target.Flower is FlowerColor flower)
            {
                return flower switch
                {
                    FlowerColor.Yellow => "żółte kwiaty",
                    FlowerColor.Blue => "niebieskie kwiaty",
                    _ => "różowe kwiaty",
                };
            }

            return target.Insect switch
            {
                InsectType.Bee => "pszczoły",
                InsectType.Beetle => "żuki",
                InsectType.Butterfly => "motyle",
                _ => string.Empty,
            };
        }

        private static string ShortName(GoalCardDefinition card) => card.Pattern.Type switch
        {
            GoalPatternType.Chain => "Najdłuższy ciąg",
            GoalPatternType.StraightLine => "W jednej linii",
            GoalPatternType.GroupCount => "Osobne grupy",
            GoalPatternType.Pairs => "Najwięcej par",
            GoalPatternType.Triples => "Najwięcej trójek",
            GoalPatternType.NeighborsAtLeast => $"Sąsiedzi: co najmniej {card.Pattern.Count}",
            _ => card.Name,
        };

        private static string ScoringText(GoalCardDefinition card) =>
            string.Join(" · ", card.Scoring.Select(b =>
                (b.Max.HasValue ? (b.Max.Value == b.Min ? $"{b.Min}" : $"{b.Min}-{b.Max.Value}") : $"{b.Min}+") + $": {b.Points}"));

        private static string OutcomeText(PersonalGoalOutcome outcome) => outcome switch
        {
            PersonalGoalOutcome.Full => "cały kształt",
            PersonalGoalOutcome.MissingOne => "bez 1 pola",
            _ => string.Empty,
        };

        private static GUIStyle VerticalCenterRight(GUIStyle style) => Ui.Aligned(style, TextAnchor.MiddleRight);

        private static GUIStyle VerticalCenterMiddle(GUIStyle style) => Ui.Aligned(style, TextAnchor.MiddleCenter);
    }
}
