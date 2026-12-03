using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Client.Board;
using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;

namespace LakaKwietna.Client.Game
{
    public sealed class TurnPlanner
    {
        private readonly List<InsectPlacement> _placements = new List<InsectPlacement>();

        private Meadow _meadow;
        private Shop _shop;
        private GameConfig _config;
        private long _version = -1;
        private int _swapsUsed;
        private int _poolRemaining;

        // Plan tury: pole sklepu, kafelek, owad spod kafelka i zwabione owady.
        private int? _field;
        private HexCoord? _pendingFlower;
        private HexCoord? _flowerAt;
        private HexCoord? _displacedTo;
        private int? _pendingSlot;
        private TurnOutcome _preview;

        // Wymiana pola sklepu: najpierw pole sklepu, potem wolny owad na łące.
        private bool _swapping;
        private int? _swapField;

        public bool IsActive { get; private set; }

        public string Message { get; private set; } = string.Empty;

        public bool MessageIsError { get; private set; }

        public Meadow DisplayMeadow => _preview?.Meadow ?? _meadow;

        public Shop DisplayShop => _preview?.Shop ?? _shop;

        public int Pollinations => _preview?.Pollinations ?? 0;

        public int MaxPollinations => _config?.MaxPollinationsPerTurn ?? 1;

        public bool HasTile => _flowerAt.HasValue;

        public bool IsSwapping => _swapping;

        public bool CanSubmit => IsActive && _flowerAt.HasValue && !_pendingSlot.HasValue && !_pendingFlower.HasValue;

        public bool HasChanges => _field.HasValue || _swapping;

        public bool CanSwap =>
            IsActive && !_field.HasValue && _poolRemaining > 0
            && (!_config.ShopSwapsPerTurn.HasValue || _swapsUsed < _config.ShopSwapsPerTurn.Value)
            && _meadow.Cells.Values.Any(c => c.IsFreeInsect);

        public void Load(GameSnapshotDto snapshot, string playerId)
        {
            var me = snapshot.Players.First(p => p.PlayerId == playerId);
            var active = snapshot.Phase == GamePhase.InProgress && snapshot.CurrentPlayerId == playerId;
            var same = snapshot.StateVersion == _version && active == IsActive;

            _config = snapshot.Config;
            _meadow = CoreMapper.ToMeadow(me.Meadow, _config.BoardRadius);
            _shop = CoreMapper.ToShop(snapshot.Shop, _config.Shop);
            _swapsUsed = snapshot.ShopSwapsUsedThisTurn;
            _poolRemaining = snapshot.TilePoolRemaining;
            _version = snapshot.StateVersion;
            IsActive = active;

            if (!same)
            {
                Reset();
                if (IsActive)
                {
                    Info(_meadow.FlowerCount == 0
                        ? "Twoja tura. Wybierz kafelek w sklepie i połóż go na środku łąki."
                        : "Twoja tura. Wybierz kafelek w sklepie albo najpierw wymień pole sklepu za wolnego owada.");
                }
                else
                {
                    Info(string.Empty);
                }
            }

            Recompute();
        }

        // ---------- plan tury ----------

        public TurnPlan Plan() => new TurnPlan(_field.Value, _flowerAt.Value, _displacedTo, _placements);

        public TurnSubmissionDto Submission() => CoreMapper.ToDto(Plan(), _version);

        public TurnPreviewDto PreviewDto() => new TurnPreviewDto
        {
            FieldIndex = _field,
            FlowerAt = _flowerAt is HexCoord at ? CoreMapper.ToDto(at) : null,
            DisplacedInsectTo = _displacedTo is HexCoord to ? CoreMapper.ToDto(to) : null,
            Insects = _placements.Select(CoreMapper.ToDto).ToList(),
        };

        public void Undo()
        {
            Reset();
            Info("Cofnięto ruchy tury.");
            Recompute();
        }

        public void ClickShop(int field, int? slot)
        {
            if (!IsActive)
            {
                return;
            }

            if (_swapping)
            {
                ChooseSwapField(field);
            }
            else if (slot is int s)
            {
                SelectInsect(field, s);
            }
            else
            {
                SelectTile(field);
            }

            Recompute();
        }

        public (int Field, HexCoord At)? ClickMeadow(HexCoord hex)
        {
            if (!IsActive)
            {
                return null;
            }

            (int, HexCoord)? swap = null;
            if (_swapping)
            {
                swap = ChooseSwapInsect(hex);
            }
            else if (!(_field is int field))
            {
                Error("Najpierw wybierz kafelek w sklepie.");
            }
            else if (!_flowerAt.HasValue)
            {
                PlaceTile(field, hex);
            }
            else if (_pendingSlot is int slot)
            {
                PlaceInsect(field, slot, hex);
            }
            else
            {
                Error("R15: kafelek w tej turze już leży. Żeby położyć owada, najpierw wybierz go w sklepie.");
            }

            Recompute();
            return swap;
        }

        public void Rejected(string message) => Error("Serwer odrzucił turę: " + message);

        public void ShowError(string message) => Error(message);

        public void ShowInfo(string message) => Info(message);

        private void SelectTile(int field)
        {
            if (_flowerAt.HasValue)
            {
                Error("R15: w tej turze kafelek już leży na łące. Cofnij ruchy, żeby wybrać inny.");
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
                Error("R21: owady zwabia się spod kafelka położonego w tej turze. Najpierw weź kafelek z tego pola i połóż go na łące.");
                return;
            }

            if (!(_preview.Shop.Fields[field].Slots[slot] is InsectType insect))
            {
                Error("Tego owada już zabrano w tej turze.");
                return;
            }

            if (_pendingSlot == slot)
            {
                _pendingSlot = null;
                Info("Odznaczono owada.");
                return;
            }

            if (!AffordableSlots(PlacedSlots()).Contains(slot))
            {
                var left = RemainingPoints(PlacedSlots())[insect];
                Error($"R21: ten owad kosztuje {_shop.CostOf(field, slot)} pkt, a zostało {left} pkt na owady typu {BoardPalette.Name(insect)}.");
                return;
            }

            _pendingSlot = slot;
            Info($"Wybrany owad: {BoardPalette.Name(insect)}. Kliknij podświetlone pole na łące albo kliknij owada w sklepie jeszcze raz, żeby z niego zrezygnować.");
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
                    Info("Na tym polu stoi owad. Kliknij puste pole obok, na które go przestawić (R18), albo to samo pole, żeby anulować.");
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
            _flowerAt = at;
            _displacedTo = displacedTo;
            var next = AffordableSlots(Enumerable.Empty<int>()).Count > 0
                ? "Owady w zielonej obwódce możesz zwabić: kliknij owada w sklepie, a potem pole na łące. Na koniec zatwierdź turę."
                : "Nie stać cię na żadnego owada spod tego kafelka (R21). Zatwierdź turę.";
            Info($"Kafelek {Describe(_shop.Fields[field].Tile.Value)} leży na łące. {next}");
        }

        private void PlaceInsect(int field, int slot, HexCoord hex)
        {
            var candidate = _placements.Append(new InsectPlacement(slot, hex)).ToList();
            if (Report(TurnRules.Validate(_meadow, _shop, new TurnPlan(field, _flowerAt.Value, _displacedTo, candidate), _config)))
            {
                return;
            }

            var insect = _shop.Fields[field].Slots[slot].Value;
            var pollinates = _preview.Meadow[hex].HasFlower;
            _placements.Add(candidate[candidate.Count - 1]);
            _pendingSlot = null;
            Info(Capitalize(BoardPalette.Name(insect)) + (pollinates ? " zapyla kwiat." : " stoi na łące."));
        }

        // ---------- wymiana pola sklepu (R13) ----------

        public void BeginSwap()
        {
            if (!CanSwap)
            {
                Error(_field.HasValue
                    ? "R14: pole sklepu wymienia się tylko na początku tury, przed wzięciem kafelka. Cofnij ruchy."
                    : "R13: wymiana kosztuje wolnego owada (stojącego poza kwiatem), a pula nie może być pusta.");
                return;
            }

            _swapping = true;
            _swapField = null;
            Info("Wymiana pola sklepu: kliknij pole sklepu do wymiany.");
            Recompute();
        }

        public void CancelSwap()
        {
            _swapping = false;
            _swapField = null;
            Info("Anulowano wymianę pola sklepu.");
            Recompute();
        }

        private void ChooseSwapField(int field)
        {
            if (field < 0 || field >= _shop.FieldCount)
            {
                return;
            }

            _swapField = field;
            Info($"Wymiana {FieldGenitive(field)} pola: kliknij wolnego owada na łące (podświetlonego). Owad wraca do zapasu.");
        }

        private (int, HexCoord)? ChooseSwapInsect(HexCoord hex)
        {
            if (!(_swapField is int field))
            {
                Error("Najpierw kliknij pole sklepu do wymiany.");
                return null;
            }

            if (Report(_meadow.CheckFreeInsectRemoval(hex)))
            {
                return null;
            }

            _swapping = false;
            _swapField = null;
            Info($"Wymieniam {FieldName(field)} pole...");
            return (field, hex);
        }

        // ---------- widok ----------

        public IEnumerable<HexCoord> Allowed()
        {
            if (!IsActive)
            {
                return Enumerable.Empty<HexCoord>();
            }

            if (_swapping)
            {
                return _swapField.HasValue
                    ? _meadow.Cells.Where(c => c.Value.IsFreeInsect).Select(c => c.Key).ToList()
                    : Enumerable.Empty<HexCoord>();
            }

            if (!_field.HasValue)
            {
                return Enumerable.Empty<HexCoord>();
            }

            if (!_flowerAt.HasValue)
            {
                return _pendingFlower is HexCoord pending
                    ? _meadow.DisplacementTargets(pending).ToList()
                    : _meadow.AllowedFlowerPositions().ToList();
            }

            if (_pendingSlot is int slot)
            {
                // Po wykorzystaniu limitu zapyleń (R24) owad może stanąć już tylko obok kwiatów.
                var meadow = _preview.Meadow;
                var insect = _shop.Fields[_field.Value].Slots[slot].Value;
                var canPollinate = _preview.Pollinations < _config.MaxPollinationsPerTurn;
                return meadow.AllowedInsectPositions(insect).Where(p => canPollinate || !meadow[p].HasFlower).ToList();
            }

            return Enumerable.Empty<HexCoord>();
        }

        public HexCoord? Selected => _pendingFlower ?? _flowerAt;

        public ShopViewState ShopState() => new ShopViewState
        {
            SelectedField = _swapping ? _swapField : _field,
            AffordableSlots = _flowerAt.HasValue ? DisplayedAffordableSlots() : null,
            PendingSlot = _pendingSlot,
        };

        // ---------- pomocnicze ----------

        private void Reset()
        {
            _field = null;
            _pendingFlower = null;
            _flowerAt = null;
            _displacedTo = null;
            _pendingSlot = null;
            _placements.Clear();
            _swapping = false;
            _swapField = null;
        }

        private void Recompute()
        {
            _preview = _flowerAt.HasValue && _field.HasValue ? TurnRules.Apply(_meadow, _shop, Plan(), _config) : null;
        }

        private IReadOnlyDictionary<InsectType, int> SymbolsAfterTile() =>
            TurnRules.Apply(_meadow, _shop, new TurnPlan(_field.Value, _flowerAt.Value, _displacedTo), _config).Meadow.ActiveSymbols();

        private IEnumerable<int> PlacedSlots() => _placements.Select(p => p.SlotIndex);

        private IEnumerable<int> ChosenSlots() =>
            _pendingSlot is int pending ? PlacedSlots().Append(pending) : PlacedSlots();

        private IReadOnlyList<int> AffordableSlots(IEnumerable<int> chosen) =>
            _shop.AffordableSlots(_field.Value, SymbolsAfterTile(), chosen);

        private IReadOnlyDictionary<InsectType, int> RemainingPoints(IEnumerable<int> chosen) =>
            _shop.RemainingSymbols(_field.Value, SymbolsAfterTile(), chosen);

        private ISet<int> DisplayedAffordableSlots()
        {
            var slots = new HashSet<int>(AffordableSlots(ChosenSlots()));
            if (_pendingSlot is int pending)
            {
                slots.Add(pending);
            }

            return slots;
        }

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
            Message = text;
            MessageIsError = false;
        }

        private void Error(string text)
        {
            Message = text;
            MessageIsError = true;
        }

        public static string FieldName(int field) => field switch
        {
            0 => "lewe",
            1 => "środkowe",
            2 => "prawe",
            _ => (field + 1).ToString(),
        };

        public static string FieldGenitive(int field) => field switch
        {
            0 => "lewego",
            1 => "środkowego",
            2 => "prawego",
            _ => (field + 1).ToString(),
        };

        public static string Describe(TileKind tile) => $"{BoardPalette.Name(tile.Color)} z symbolem: {BoardPalette.Name(tile.Symbol)}";

        private static string Capitalize(string text) => char.ToUpper(text[0]) + text.Substring(1);
    }
}
