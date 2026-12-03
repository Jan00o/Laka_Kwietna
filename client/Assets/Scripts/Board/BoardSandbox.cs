using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public sealed class BoardSandbox : MonoBehaviour
    {
        private enum Mode
        {
            Shop,
            Insect,
            RemoveFreeInsect,
        }

        private const int BoardRadius = 12;
        private const float PanelWidth = 320f;
        private const float MinZoom = 1.5f;
        private const float MaxZoom = 12f;
        private const int PoolPlayers = 2;
        private const ulong ShopSeed = 2026;

        private static readonly string[] ModeLabels = { "Sklep", "Owad", "Usuń wolnego owada" };
        private static readonly InsectType[] Insects = { InsectType.Bee, InsectType.Beetle, InsectType.Butterfly };

        [SerializeField]
        private MeadowView meadowView;

        [SerializeField]
        private ShopView shopView;

        private readonly GameConfig _config = CreateConfig();
        private readonly List<InsectPlacement> _placements = new List<InsectPlacement>();

        private Camera _camera;
        private Meadow _meadow = new Meadow(BoardRadius);
        private Shop _shop;
        private TilePool _pool;
        private Mode _mode = Mode.Shop;
        private int _insectIndex;
        private HexCoord? _hovered;
        private Vector3 _lastMouse;
        private string _message = string.Empty;
        private bool _messageIsError;
        private GUIStyle _wrapStyle;

        // Tura w toku. Łąka i sklep z początku tury się nie zmieniają; widać podgląd (_preview) po zastosowaniu planu.
        private int? _field;
        private HexCoord? _pendingFlower;
        private HexCoord? _flowerAt;
        private HexCoord? _displacedTo;
        private int? _pendingSlot;
        private TurnOutcome _preview;
        private IReadOnlyDictionary<InsectType, int> _points;

        private InsectType SelectedInsect => Insects[_insectIndex];

        public static GameConfig CreateConfig() => new GameConfig
        {
            Shop = new ShopConfig
            {
                FieldCount = 3,
                SlotsPerField = 3,
                InsectCosts = new List<List<int>>
                {
                    new List<int> { 2, 1, 1 },
                    new List<int> { 1, 2, 1 },
                    new List<int> { 1, 1, 2 },
                },
            },
        };

        public static Shop CreateExampleShop(GameConfig config, out TilePool pool)
        {
            pool = TilePool.Create(config, PoolPlayers, TileKind.All.ToList(), new SeededRandom(ShopSeed));
            return Shop.Create(config.Shop, pool);
        }

        public static void ConfigureCamera(Camera camera)
        {
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BoardPalette.Background;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
        }

        public static Meadow CreateExampleMeadow()
        {
            var meadow = new Meadow(BoardRadius);
            meadow.PlaceFlower(new HexCoord(0, 0), new TileKind(FlowerColor.Yellow, InsectType.Bee));
            meadow.PlaceFlower(new HexCoord(1, 0), new TileKind(FlowerColor.Blue, InsectType.Butterfly));
            meadow.PlaceFlower(new HexCoord(0, 1), new TileKind(FlowerColor.Pink, InsectType.Beetle));
            meadow.PlaceFlower(new HexCoord(-1, 1), new TileKind(FlowerColor.Yellow, InsectType.Beetle));
            meadow.PlaceFlower(new HexCoord(1, -1), new TileKind(FlowerColor.Pink, InsectType.Bee));
            meadow.PlaceFlower(new HexCoord(2, -1), new TileKind(FlowerColor.Blue, InsectType.Bee));
            meadow.PlaceFlower(new HexCoord(1, 1), new TileKind(FlowerColor.Yellow, InsectType.Butterfly));
            meadow.PlaceInsect(new HexCoord(1, 0), InsectType.Butterfly);
            meadow.PlaceInsect(new HexCoord(-1, 0), InsectType.Beetle);
            meadow.PlaceInsect(new HexCoord(2, 0), InsectType.Bee);
            return meadow;
        }

        private void Awake()
        {
            if (meadowView == null)
            {
                meadowView = GetComponentInChildren<MeadowView>();
            }

            if (meadowView == null)
            {
                var view = new GameObject("Łąka");
                view.transform.SetParent(transform, false);
                meadowView = view.AddComponent<MeadowView>();
            }

            // Łąka zawsze leży płasko w płaszczyźnie XY, nawet jeśli w scenie zapisano jej obrót
            // (np. po przypadkowym użyciu narzędzia Rotate). Skala zostaje, bo nie zmienia kąta patrzenia.
            meadowView.transform.rotation = Quaternion.identity;

            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                _camera = cameraObject.AddComponent<Camera>();
            }

            ConfigureCamera(_camera);

            // Sklep jest przypięty do kamery, więc nie przesuwa się razem z łąką.
            if (shopView == null)
            {
                shopView = new GameObject("Sklep").AddComponent<ShopView>();
            }

            shopView.AttachTo(_camera);
        }

        private void Start()
        {
            LoadExample();
        }

        private void LoadExample()
        {
            _meadow = CreateExampleMeadow();
            _shop = CreateExampleShop(_config, out _pool);
            ResetTurn();
            Info("Przykładowa łąka z makiety. Wybierz kafelek w sklepie (prawy górny róg) i połóż go na podświetlonym polu.");
            Refresh();
        }

        private void LoadEmpty()
        {
            _meadow = new Meadow(BoardRadius);
            _shop = CreateExampleShop(_config, out _pool);
            ResetTurn();
            Info("Pusta łąka. Wybierz kafelek w sklepie; pierwszy połóż na podświetlonym środku.");
            Refresh();
        }

        // ---------- tura ze sklepem ----------

        private TurnPlan Plan(IEnumerable<InsectPlacement> placements) =>
            new TurnPlan(_field.Value, _flowerAt.Value, _displacedTo, placements);

        private IReadOnlyDictionary<InsectType, int> SymbolsAfterTile() =>
            TurnRules.Apply(_meadow, _shop, Plan(Enumerable.Empty<InsectPlacement>()), _config).Meadow.ActiveSymbols();

        private IEnumerable<int> PlacedSlots() => _placements.Select(p => p.SlotIndex);

        private IReadOnlyList<int> AffordableSlots(IEnumerable<int> chosen) =>
            _shop.AffordableSlots(_field.Value, SymbolsAfterTile(), chosen);

        private IReadOnlyDictionary<InsectType, int> RemainingPoints(IEnumerable<int> chosen) =>
            _shop.RemainingSymbols(_field.Value, SymbolsAfterTile(), chosen);

        private IEnumerable<int> ChosenSlots() =>
            _pendingSlot is int pending ? PlacedSlots().Append(pending) : PlacedSlots();

        private void ResetTurn()
        {
            _field = null;
            _pendingFlower = null;
            _flowerAt = null;
            _displacedTo = null;
            _pendingSlot = null;
            _placements.Clear();
        }

        private void HandleShopClick(int field, int? slot)
        {
            if (_mode != Mode.Shop)
            {
                _mode = Mode.Shop;
                ResetTurn();
            }

            if (slot is int s)
            {
                SelectInsect(field, s);
            }
            else
            {
                SelectTile(field);
            }

            Refresh();
        }

        private void SelectTile(int field)
        {
            if (_flowerAt.HasValue)
            {
                Error("R15: w tej turze kafelek już leży na łące. Cofnij turę, żeby wybrać inny.");
                return;
            }

            var violation = _shop.CheckField(field);
            if (violation != null)
            {
                Error($"{violation.RuleId}: {violation.Message}");
                return;
            }

            _pendingFlower = null;
            if (_field == field)
            {
                _field = null;
                Info("Odznaczono kafelek.");
                return;
            }

            _field = field;
            Info($"Wybrany kafelek: {Describe(_shop.Fields[field].Tile.Value)}. Kliknij podświetlone pole na łące.");
        }

        private void SelectInsect(int field, int slot)
        {
            if (_field != field || !_flowerAt.HasValue)
            {
                Info("R21: owady zwabia się spod kafelka położonego w tej turze. Najpierw weź kafelek z tego pola i połóż go na łące.");
                return;
            }

            if (!(_preview.Shop.Fields[field].Slots[slot] is InsectType insect))
            {
                Info("Tego owada już zabrano w tej turze.");
                return;
            }

            if (_pendingSlot == slot)
            {
                _pendingSlot = null;
                Info("Odznaczono owada.");
                return;
            }

            // Punkty liczy się bez wybranego wcześniej owada, bo nowy wybór go zastępuje.
            if (!AffordableSlots(PlacedSlots()).Contains(slot))
            {
                var left = RemainingPoints(PlacedSlots())[insect];
                Error($"R21: ten owad kosztuje {_shop.CostOf(field, slot)} pkt, a zostało {left} pkt na owady typu {BoardPalette.Name(insect)} "
                    + $"(aktywnych symboli po położeniu kafelka: {SymbolsAfterTile()[insect]}; resztę zużyły owady już zwabione w tej turze).");
                return;
            }

            _pendingSlot = slot;
            Info($"Wybrany owad: {BoardPalette.Name(insect)}. Kliknij podświetlone pole na łące albo odrzuć owada.");
        }

        private void HandleTurnClick(HexCoord hex)
        {
            if (!(_field is int field))
            {
                Error("Najpierw wybierz kafelek w sklepie (prawy górny róg).");
                return;
            }

            if (!_flowerAt.HasValue)
            {
                PlaceTile(field, hex);
            }
            else if (_pendingSlot is int slot)
            {
                PlaceInsect(field, slot, hex);
            }
            else
            {
                Info("Kafelek już leży. Wybierz owada w sklepie albo zakończ turę.");
            }
        }

        private void PlaceTile(int field, HexCoord hex)
        {
            // Drugi krok: kafelek czeka na pole, na które trzeba przestawić owada (R18).
            if (_pendingFlower is HexCoord pending)
            {
                if (hex == pending)
                {
                    _pendingFlower = null;
                    Info("Anulowano kładzenie kafelka.");
                    return;
                }

                if (Report(_meadow.CheckFlowerPlacement(pending, hex)))
                {
                    return;
                }

                _pendingFlower = null;
                AcceptTile(field, pending, hex);
                return;
            }

            var violation = _meadow.CheckFlowerPlacement(hex);
            if (violation?.Code == RuleCodes.DisplacementRequired)
            {
                if (_meadow.DisplacementTargets(hex).Any())
                {
                    _pendingFlower = hex;
                    Info("Na tym polu stoi owad. Kliknij puste pole obok, na które go przestawić (R18), albo kliknij to samo pole, żeby anulować.");
                }
                else
                {
                    Error("R18: owad nie ma obok pustego pola, więc nie można tu położyć kafelka.");
                }

                return;
            }

            if (!Report(violation))
            {
                AcceptTile(field, hex, null);
            }
        }

        private void AcceptTile(int field, HexCoord at, HexCoord? displacedTo)
        {
            var tile = _shop.Fields[field].Tile.Value;
            _flowerAt = at;
            _displacedTo = displacedTo;

            var moved = displacedTo is HexCoord to ? $"; owad przestawiony na {to}" : string.Empty;
            var next = AffordableSlots(Enumerable.Empty<int>()).Count > 0
                ? "Owady w zielonej obwódce możesz zwabić: kliknij owada w sklepie, a potem pole na łące. Potem zakończ turę."
                : "Nie stać cię na żadnego owada spod tego kafelka (R21). Zakończ turę.";
            Info($"Kafelek {Describe(tile)} na polu {at}{moved}. {next}");
        }

        private void PlaceInsect(int field, int slot, HexCoord hex)
        {
            var candidate = _placements.Append(new InsectPlacement(slot, hex)).ToList();
            if (Report(TurnRules.Validate(_meadow, _shop, Plan(candidate), _config)))
            {
                return;
            }

            var insect = _shop.Fields[field].Slots[slot].Value;
            var pollinates = _preview.Meadow[hex].HasFlower;
            _placements.Add(candidate[candidate.Count - 1]);
            _pendingSlot = null;
            Info($"{Capitalize(BoardPalette.Name(insect))} na polu {hex}" + (pollinates ? " zapyla kwiat." : "."));
        }

        private void DiscardPendingInsect()
        {
            if (!(_pendingSlot is int slot))
            {
                return;
            }

            _placements.Add(InsectPlacement.Discard(slot));
            _pendingSlot = null;
            Info("Odrzucono owada; wraca do zapasu (Z1).");
        }

        private void EndTurn()
        {
            var field = _field.Value;
            var outcome = TurnRules.Apply(_meadow, _shop, Plan(_placements), _config);
            _meadow = outcome.Meadow;
            _shop = outcome.Shop;
            _shop.RefillField(field, _pool);
            ResetTurn();
            Info($"Tura zakończona: zwabione owady {outcome.TakenInsects.Count}, zapylenia {outcome.Pollinations}. "
                + $"Pole sklepu uzupełnione z puli (R26), w puli zostało {_pool.Remaining} kafelków.");
        }

        // ---------- pozostałe tryby ----------

        private void HandleMeadowClick(HexCoord hex)
        {
            switch (_mode)
            {
                case Mode.Shop:
                    HandleTurnClick(hex);
                    break;
                case Mode.Insect:
                    var insect = SelectedInsect;
                    if (!Report(_meadow.CheckInsectPlacement(hex, insect)))
                    {
                        var pollinates = _meadow[hex].HasFlower;
                        _meadow.PlaceInsect(hex, insect);
                        Info($"{Capitalize(BoardPalette.Name(insect))} na polu {hex}" + (pollinates ? " zapyla kwiat." : "."));
                    }

                    break;
                case Mode.RemoveFreeInsect:
                    if (!Report(_meadow.CheckFreeInsectRemoval(hex)))
                    {
                        _meadow.RemoveFreeInsect(hex);
                        Info($"Usunięto wolnego owada z pola {hex} (tak jak przy wymianie pola sklepu).");
                    }

                    break;
            }

            Refresh();
        }

        // ---------- rysowanie ----------

        private void Refresh()
        {
            _preview = _flowerAt.HasValue ? TurnRules.Apply(_meadow, _shop, Plan(_placements), _config) : null;
            _points = _flowerAt.HasValue ? RemainingPoints(ChosenSlots()) : null;
            var meadow = _preview?.Meadow ?? _meadow;
            meadowView.Render(meadow, AllowedPositions(meadow), _pendingFlower ?? _flowerAt);
            shopView.Render(_preview?.Shop ?? _shop, new ShopViewState
            {
                SelectedField = _field,
                AffordableSlots = _flowerAt.HasValue ? DisplayedAffordableSlots() : null,
                PendingSlot = _pendingSlot,
            });
        }

        private ISet<int> DisplayedAffordableSlots()
        {
            var slots = new HashSet<int>(AffordableSlots(ChosenSlots()));
            if (_pendingSlot is int pending)
            {
                slots.Add(pending);
            }

            return slots;
        }

        private IEnumerable<HexCoord> AllowedPositions(Meadow meadow)
        {
            switch (_mode)
            {
                case Mode.Shop:
                    if (!_field.HasValue)
                    {
                        return Enumerable.Empty<HexCoord>();
                    }

                    if (!_flowerAt.HasValue)
                    {
                        return _pendingFlower is HexCoord pending
                            ? _meadow.DisplacementTargets(pending)
                            : _meadow.AllowedFlowerPositions();
                    }

                    if (_pendingSlot is int slot)
                    {
                        // Po wykorzystaniu limitu zapyleń (R24) owad może stanąć już tylko obok kwiatów.
                        var insect = _shop.Fields[_field.Value].Slots[slot].Value;
                        var canPollinate = _preview.Pollinations < _config.MaxPollinationsPerTurn;
                        return meadow.AllowedInsectPositions(insect).Where(p => canPollinate || !meadow[p].HasFlower);
                    }

                    return Enumerable.Empty<HexCoord>();
                case Mode.Insect:
                    return meadow.AllowedInsectPositions(SelectedInsect);
                default:
                    return meadow.Cells.Where(c => c.Value.IsFreeInsect).Select(c => c.Key);
            }
        }

        // ---------- obsługa myszy ----------

        // Panel w układzie IMGUI: początek w lewym górnym rogu ekranu.
        private static Rect PanelRect => new Rect(10f, 10f, PanelWidth, Screen.height - 20f);

        // Mysz jest czytana przez Input.mousePosition, czyli w pikselach ekranu gry (wymaga starego systemu
        // wejścia, ustawionego w tym projekcie domyślnie). Pole pod kursorem wyznacza MeadowView.TryGetHexAt,
        // a element sklepu ShopView.TryGetItemAt.
        private void Update()
        {
            var mouse = Input.mousePosition;
            var overPanel = PanelRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y));
            var overShop = !overPanel && shopView.Contains(_camera, mouse);
            HexCoord? hovered = null;
            if (!overPanel && !overShop && meadowView.TryGetHexAt(_camera, mouse, out var underMouse))
            {
                hovered = underMouse;
            }

            if (hovered != _hovered)
            {
                _hovered = hovered;
                meadowView.ShowHover(hovered);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (overShop && shopView.TryGetItemAt(_camera, mouse, out var field, out var slot))
                {
                    HandleShopClick(field, slot);
                }
                else if (hovered is HexCoord clicked)
                {
                    HandleMeadowClick(clicked);
                }
            }

            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                _lastMouse = mouse;
            }
            else if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                var worldPerPixel = 2f * _camera.orthographicSize / Screen.height;
                var delta = mouse - _lastMouse;
                _camera.transform.position -= new Vector3(delta.x * worldPerPixel, delta.y * worldPerPixel, 0f);
                _lastMouse = mouse;
            }

            var scroll = Input.mouseScrollDelta.y;
            if (!overPanel && !overShop && Mathf.Abs(scroll) > 0.01f)
            {
                _camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize * (1f - (scroll * 0.1f)), MinZoom, MaxZoom);
            }
        }

        // ---------- panel (IMGUI) ----------

        private void OnGUI()
        {
            var panel = PanelRect;

            if (_wrapStyle == null)
            {
                _wrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            }

            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 10f, panel.y + 10f, panel.width - 20f, panel.height - 20f));

            GUILayout.Label("<b>Łąka Kwietna – test planszy</b>", _wrapStyle);
            GUILayout.Space(6f);

            var mode = (Mode)GUILayout.Toolbar((int)_mode, ModeLabels);
            if (mode != _mode)
            {
                _mode = mode;
                ResetTurn();
                Refresh();
            }

            GUILayout.Space(6f);
            if (_mode == Mode.Shop)
            {
                DrawTurnPanel();
            }
            else if (_mode == Mode.Insect)
            {
                var insectIndex = GUILayout.Toolbar(_insectIndex, Insects.Select(i => BoardPalette.Name(i)).ToArray());
                if (insectIndex != _insectIndex)
                {
                    _insectIndex = insectIndex;
                    Refresh();
                }
            }

            GUILayout.Space(8f);
            var shown = _preview?.Meadow ?? _meadow;
            var symbols = shown.ActiveSymbols();
            GUILayout.Label($"Kwiaty na łące: {shown.FlowerCount}", _wrapStyle);
            GUILayout.Label(
                $"Aktywne symbole: pszczoła {symbols[InsectType.Bee]}, żuk {symbols[InsectType.Beetle]}, motyl {symbols[InsectType.Butterfly]}",
                _wrapStyle);
            GUILayout.Label($"Pole pod kursorem: {(_hovered.HasValue ? _hovered.Value.ToString() : "–")}", _wrapStyle);

            GUILayout.Space(8f);
            var color = _messageIsError ? "#ff8a80" : "#b9f6ca";
            GUILayout.Label($"<color={color}>{_message}</color>", _wrapStyle);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Przykładowa łąka"))
            {
                LoadExample();
            }

            if (GUILayout.Button("Pusta łąka"))
            {
                LoadEmpty();
            }

            if (GUILayout.Button("Wyśrodkuj widok"))
            {
                ConfigureCamera(_camera);
            }

            GUILayout.Label("Lewy przycisk: akcja. Prawy lub środkowy: przesuwanie widoku. Kółko: przybliżenie.", _wrapStyle);
            GUILayout.EndArea();
        }

        private void DrawTurnPanel()
        {
            GUILayout.Label(
                "Sklep jest w prawym górnym rogu. Każdy aktywny symbol to punkt na owada tego rodzaju; "
                + "owad uniesiony wyżej kosztuje 2 punkty, pozostałe po 1.",
                _wrapStyle);
            GUILayout.Label($"Teraz: {CurrentStep()}", _wrapStyle);
            if (_preview != null)
            {
                GUILayout.Label($"Zapylenia w tej turze: {_preview.Pollinations}/{_config.MaxPollinationsPerTurn}", _wrapStyle);
            }

            if (_points != null)
            {
                GUILayout.Label(
                    $"Zostało punktów na owady: pszczoła {_points[InsectType.Bee]}, żuk {_points[InsectType.Beetle]}, motyl {_points[InsectType.Butterfly]}",
                    _wrapStyle);
            }

            GUILayout.BeginHorizontal();
            GUI.enabled = _pendingSlot.HasValue;
            if (GUILayout.Button("Odrzuć owada"))
            {
                DiscardPendingInsect();
                Refresh();
            }

            GUI.enabled = _flowerAt.HasValue;
            if (GUILayout.Button("Zakończ turę"))
            {
                EndTurn();
                Refresh();
            }

            GUI.enabled = _field.HasValue;
            if (GUILayout.Button("Cofnij turę"))
            {
                ResetTurn();
                Info("Cofnięto turę: łąka i sklep są takie jak na jej początku.");
                Refresh();
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label($"Kafelków w puli: {_pool.Remaining}", _wrapStyle);
        }

        private string CurrentStep()
        {
            if (!_field.HasValue)
            {
                return "wybierz kafelek w sklepie.";
            }

            if (!_flowerAt.HasValue)
            {
                return _pendingFlower.HasValue ? "wskaż puste pole obok dla przestawianego owada." : "połóż kafelek na podświetlonym polu łąki.";
            }

            return _pendingSlot.HasValue ? "połóż owada na podświetlonym polu albo go odrzuć." : "zwab owady spod kafelka albo zakończ turę.";
        }

        // Zwraca true i pokazuje komunikat, jeśli ruch narusza regułę.
        private bool Report(RuleViolation violation)
        {
            if (violation == null)
            {
                return false;
            }

            Error($"{violation.RuleId}: {violation.Message}");
            return true;
        }

        private void Info(string text)
        {
            _message = text;
            _messageIsError = false;
        }

        private void Error(string text)
        {
            _message = text;
            _messageIsError = true;
        }

        private static string Describe(TileKind tile) => $"{BoardPalette.Name(tile.Color)} z symbolem: {BoardPalette.Name(tile.Symbol)}";

        private static string Capitalize(string text) => char.ToUpper(text[0]) + text.Substring(1);
    }
}
