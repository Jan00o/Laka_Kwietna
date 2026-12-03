using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Rules;

namespace LakaKwietna.Core.Domain
{
    public sealed class Shop
    {
        private readonly ShopField[] _fields;
        private readonly int[][] _costs;

        public Shop(ShopConfig config)
        {
            if (config.SlotsPerField != config.FieldCount
                || config.InsectCosts.Count != config.FieldCount
                || config.InsectCosts.Any(row => row.Count != config.SlotsPerField))
            {
                throw new ArgumentException("Niepoprawna konfiguracja sklepu.", nameof(config));
            }

            _costs = config.InsectCosts.Select(row => row.ToArray()).ToArray();
            _fields = Enumerable.Range(0, config.FieldCount).Select(i => new ShopField(i, config.SlotsPerField)).ToArray();
        }

        private Shop(Shop source)
        {
            _costs = source._costs;
            _fields = source._fields.Select(f => f.Clone()).ToArray();
        }

        public IReadOnlyList<ShopField> Fields => _fields;

        public int FieldCount => _fields.Length;

        public static Shop Create(ShopConfig config, TilePool pool)
        {
            var shop = new Shop(config);
            foreach (var field in shop._fields)
            {
                field.Tile = pool.Draw();
            }

            for (var i = 0; i < shop.FieldCount; i++)
            {
                shop.LayInsects(i);
            }

            return shop;
        }

        public static Shop Restore(ShopConfig config, IReadOnlyList<TileKind?> tiles, IReadOnlyList<IReadOnlyList<InsectType?>> slots)
        {
            var shop = new Shop(config);
            if (tiles.Count != shop.FieldCount || slots.Count != shop.FieldCount
                || slots.Any(row => row.Count != config.SlotsPerField))
            {
                throw new ArgumentException("Stan sklepu nie pasuje do jego konfiguracji.", nameof(slots));
            }

            for (var field = 0; field < shop.FieldCount; field++)
            {
                shop._fields[field].Tile = tiles[field];
                for (var slot = 0; slot < config.SlotsPerField; slot++)
                {
                    shop._fields[field].SetSlot(slot, slots[field][slot]);
                }
            }

            return shop;
        }

        public int CostOf(int field, int slot) => _costs[field][slot];

        public IReadOnlyDictionary<InsectType, int> RemainingSymbols(int field, IReadOnlyDictionary<InsectType, int> activeSymbols, IEnumerable<int> chosenSlots)
        {
            var remaining = new Dictionary<InsectType, int>
            {
                [InsectType.Bee] = Symbols(activeSymbols, InsectType.Bee),
                [InsectType.Beetle] = Symbols(activeSymbols, InsectType.Beetle),
                [InsectType.Butterfly] = Symbols(activeSymbols, InsectType.Butterfly),
            };
            foreach (var slot in chosenSlots.Distinct())
            {
                if (slot >= 0 && slot < _fields[field].Slots.Count && _fields[field].Slots[slot] is InsectType insect)
                {
                    remaining[insect] -= CostOf(field, slot);
                }
            }

            return remaining;
        }

        public IReadOnlyList<int> AffordableSlots(int field, IReadOnlyDictionary<InsectType, int> activeSymbols, IEnumerable<int>? chosenSlots = null)
        {
            var chosen = new HashSet<int>(chosenSlots ?? Enumerable.Empty<int>());
            var remaining = RemainingSymbols(field, activeSymbols, chosen);
            var result = new List<int>();
            var slots = _fields[field].Slots;
            for (var slot = 0; slot < slots.Count; slot++)
            {
                if (!chosen.Contains(slot) && slots[slot] is InsectType insect && remaining[insect] >= CostOf(field, slot))
                {
                    result.Add(slot);
                }
            }

            return result;
        }

        public RuleViolation? CheckField(int field)
        {
            return CheckFieldIndex(field, "R15")
                ?? (_fields[field].Tile.HasValue
                    ? null
                    : new RuleViolation(RuleCodes.InvalidShopField, "R15", $"W polu sklepu {field} nie ma kafelka."));
        }

        public RuleViolation? CheckInsectSelection(int field, IReadOnlyCollection<int> slots, IReadOnlyDictionary<InsectType, int> activeSymbols)
        {
            var fieldViolation = CheckFieldIndex(field, "R21");
            if (fieldViolation != null)
            {
                return fieldViolation;
            }

            var seen = new HashSet<int>();
            var spent = new Dictionary<InsectType, int>();
            foreach (var slot in slots)
            {
                if (slot < 0 || slot >= _fields[field].Slots.Count || !_fields[field].Slots[slot].HasValue || !seen.Add(slot))
                {
                    return new RuleViolation(RuleCodes.InvalidInsectSlot, "R21", $"Miejsce {slot} w polu sklepu {field} jest puste, nie istnieje albo wybrano je dwa razy.");
                }

                var insect = _fields[field].Slots[slot]!.Value;
                spent[insect] = (spent.TryGetValue(insect, out var sum) ? sum : 0) + CostOf(field, slot);
                var available = Symbols(activeSymbols, insect);
                if (spent[insect] > available)
                {
                    return new RuleViolation(RuleCodes.InsectNotAffordable, "R21",
                        $"Owady tego rodzaju co na miejscu {slot} kosztują razem {spent[insect]}, a aktywnych symboli tego owada jest {available}.");
                }
            }

            return null;
        }

        public TileKind TakeTile(int field)
        {
            RuleViolationException.ThrowIf(CheckField(field));
            var tile = _fields[field].Tile!.Value;
            _fields[field].Tile = null;
            return tile;
        }

        public IReadOnlyList<InsectType> TakeInsects(int field, IEnumerable<int> slots)
        {
            var taken = new List<InsectType>();
            foreach (var slot in slots)
            {
                var insect = _fields[field].Slots[slot]
                    ?? throw new RuleViolationException(new RuleViolation(RuleCodes.InvalidInsectSlot, "R21", $"Miejsce {slot} w polu sklepu {field} jest puste."));
                taken.Add(insect);
                _fields[field].SetSlot(slot, null);
            }

            return taken;
        }

        public void RefillField(int field, TilePool pool)
        {
            _fields[field].Tile = pool.Draw();
            LayInsects(field);
        }

        public RuleViolation? CheckSwap(int field, TilePool pool)
        {
            return CheckFieldIndex(field, "R13")
                ?? (pool.Remaining > 0
                    ? null
                    : new RuleViolation(RuleCodes.TilePoolEmpty, "R13", "Pula kafelków jest pusta, więc nie można wymienić pola."));
        }

        public void SwapField(int field, TilePool pool)
        {
            RuleViolationException.ThrowIf(CheckSwap(field, pool));
            var old = _fields[field].Tile;
            _fields[field].Tile = pool.Draw();
            if (old.HasValue)
            {
                pool.Return(old.Value);
            }

            LayInsects(field);
        }

        public Shop Clone() => new Shop(this);

        private RuleViolation? CheckFieldIndex(int field, string ruleId) =>
            field >= 0 && field < FieldCount
                ? null
                : new RuleViolation(RuleCodes.InvalidShopField, ruleId, $"Sklep nie ma pola {field}.");

        private void LayInsects(int field)
        {
            for (var slot = 0; slot < _fields[field].Slots.Count; slot++)
            {
                _fields[field].SetSlot(slot, _fields[slot].Tile?.Symbol);
            }
        }

        private static int Symbols(IReadOnlyDictionary<InsectType, int> activeSymbols, InsectType insect) =>
            activeSymbols.TryGetValue(insect, out var count) ? count : 0;
    }
}
