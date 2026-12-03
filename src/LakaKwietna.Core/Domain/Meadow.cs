using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Rules;

namespace LakaKwietna.Core.Domain
{
    public sealed class Meadow
    {
        private readonly Dictionary<HexCoord, Cell> _cells;

        public Meadow(int radius)
            : this(radius, new Dictionary<HexCoord, Cell>(), 0)
        {
        }

        private Meadow(int radius, Dictionary<HexCoord, Cell> cells, int flowerCount)
        {
            if (radius < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            Radius = radius;
            _cells = cells;
            FlowerCount = flowerCount;
        }

        public static Meadow Restore(int radius, IEnumerable<KeyValuePair<HexCoord, Cell>> cells)
        {
            var stored = new Dictionary<HexCoord, Cell>();
            foreach (var pair in cells)
            {
                if (!pair.Value.IsEmpty)
                {
                    stored[pair.Key] = pair.Value;
                }
            }

            return new Meadow(radius, stored, stored.Values.Count(c => c.HasFlower));
        }

        public int Radius { get; }

        public int FlowerCount { get; private set; }

        public IReadOnlyDictionary<HexCoord, Cell> Cells => _cells;

        public Cell this[HexCoord at] => _cells.TryGetValue(at, out var cell) ? cell : default;

        public bool Contains(HexCoord at) => at.Length <= Radius;

        public bool HasFlowerNeighbor(HexCoord at) => at.Neighbors().Any(n => this[n].HasFlower);

        public IReadOnlyDictionary<InsectType, int> ActiveSymbols()
        {
            var counts = new Dictionary<InsectType, int>
            {
                [InsectType.Bee] = 0,
                [InsectType.Beetle] = 0,
                [InsectType.Butterfly] = 0,
            };
            foreach (var cell in _cells.Values)
            {
                if (cell.ActiveSymbol is InsectType symbol)
                {
                    counts[symbol]++;
                }
            }

            return counts;
        }

        // ---------- kafelki ----------

        public IEnumerable<HexCoord> DisplacementTargets(HexCoord at) =>
            at.Neighbors().Where(n => Contains(n) && this[n].IsEmpty);

        public RuleViolation? CheckFlowerPlacement(HexCoord at, HexCoord? displacedInsectTo = null)
        {
            if (!Contains(at))
            {
                return new RuleViolation(RuleCodes.PositionOutsideBoard, "R5", $"Pole {at} leży poza łąką.");
            }

            var cell = this[at];
            if (cell.HasFlower)
            {
                return new RuleViolation(RuleCodes.FieldOccupiedByFlower, "R16", $"Na polu {at} leży już kwiat.");
            }

            if (FlowerCount > 0 && !HasFlowerNeighbor(at))
            {
                return new RuleViolation(RuleCodes.FlowerNotAdjacent, "R17", $"Kafelek na polu {at} musi sąsiadować z innym kwiatem.");
            }

            if (cell.HasInsect)
            {
                if (!displacedInsectTo.HasValue)
                {
                    return new RuleViolation(RuleCodes.DisplacementRequired, "R18", $"Na polu {at} stoi owad; wskaż puste pole obok, na które go przestawić.");
                }

                var target = displacedInsectTo.Value;
                if (!target.IsNeighborOf(at) || !Contains(target) || !this[target].IsEmpty)
                {
                    return new RuleViolation(RuleCodes.InvalidDisplacementTarget, "R18", $"Owada można przestawić tylko na puste pole sąsiadujące z {at}.");
                }
            }
            else if (displacedInsectTo.HasValue)
            {
                return new RuleViolation(RuleCodes.InvalidDisplacementTarget, "R18", $"Na polu {at} nie ma owada do przestawienia.");
            }

            return null;
        }

        public void PlaceFlower(HexCoord at, TileKind tile, HexCoord? displacedInsectTo = null)
        {
            RuleViolationException.ThrowIf(CheckFlowerPlacement(at, displacedInsectTo));

            var cell = this[at];
            if (cell.HasInsect)
            {
                Set(displacedInsectTo!.Value, new Cell(null, cell.Insect));
            }

            Set(at, new Cell(tile, null));
            FlowerCount++;
        }

        public IEnumerable<HexCoord> AllowedFlowerPositions()
        {
            if (FlowerCount == 0)
            {
                return new[] { HexCoord.Zero };
            }

            return _cells.Where(c => c.Value.HasFlower)
                .SelectMany(c => c.Key.Neighbors())
                .Distinct()
                .Where(n => Contains(n) && !this[n].HasFlower && (!this[n].HasInsect || DisplacementTargets(n).Any()));
        }

        // ---------- owady ----------

        public RuleViolation? CheckInsectPlacement(HexCoord at, InsectType insect)
        {
            if (!Contains(at))
            {
                return new RuleViolation(RuleCodes.PositionOutsideBoard, "R5", $"Pole {at} leży poza łąką.");
            }

            var cell = this[at];
            if (cell.HasInsect)
            {
                return new RuleViolation(RuleCodes.InvalidInsectPosition, "R23", $"Na polu {at} stoi już owad.");
            }

            if (cell.HasFlower)
            {
                return cell.Tile!.Value.Symbol == insect
                    ? null
                    : new RuleViolation(RuleCodes.PollinationSymbolMismatch, "R23", $"Kwiat na polu {at} ma inny symbol wabienia niż ten owad.");
            }

            return HasFlowerNeighbor(at)
                ? null
                : new RuleViolation(RuleCodes.InvalidInsectPosition, "R23", $"Owad na polu {at} musi stać na kwiecie albo obok kwiatu.");
        }

        public void PlaceInsect(HexCoord at, InsectType insect)
        {
            RuleViolationException.ThrowIf(CheckInsectPlacement(at, insect));
            Set(at, this[at].WithInsect(insect));
        }

        public IEnumerable<HexCoord> AllowedInsectPositions(InsectType insect)
        {
            var pollinations = _cells.Where(c => c.Value.HasFlower && !c.Value.HasInsect && c.Value.Tile!.Value.Symbol == insect)
                .Select(c => c.Key);
            var besideFlowers = _cells.Where(c => c.Value.HasFlower)
                .SelectMany(c => c.Key.Neighbors())
                .Where(n => Contains(n) && this[n].IsEmpty);
            return pollinations.Concat(besideFlowers).Distinct();
        }

        public RuleViolation? CheckFreeInsectRemoval(HexCoord at) =>
            this[at].IsFreeInsect
                ? null
                : new RuleViolation(RuleCodes.NoFreeInsectAtPosition, "R13", $"Na polu {at} nie ma wolnego owada.");

        public InsectType RemoveFreeInsect(HexCoord at)
        {
            RuleViolationException.ThrowIf(CheckFreeInsectRemoval(at));
            var insect = this[at].Insect!.Value;
            _cells.Remove(at);
            return insect;
        }

        public Meadow Clone() => new Meadow(Radius, new Dictionary<HexCoord, Cell>(_cells), FlowerCount);

        private void Set(HexCoord at, Cell cell)
        {
            if (cell.IsEmpty)
            {
                _cells.Remove(at);
            }
            else
            {
                _cells[at] = cell;
            }
        }
    }
}
