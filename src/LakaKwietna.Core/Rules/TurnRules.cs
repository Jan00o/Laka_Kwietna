using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Rules
{
    public static class TurnRules
    {
        public static TurnOutcome Apply(Meadow meadow, Shop shop, TurnPlan plan, GameConfig config)
        {
            var nextMeadow = meadow.Clone();
            var nextShop = shop.Clone();

            // R15–R18: kafelek z wybranego pola na łąkę, ewentualnie z przestawieniem owada.
            RuleViolationException.ThrowIf(nextShop.CheckField(plan.FieldIndex));
            var tile = nextShop.Fields[plan.FieldIndex].Tile!.Value;
            RuleViolationException.ThrowIf(nextMeadow.CheckFlowerPlacement(plan.FlowerAt, plan.DisplacedInsectTo));
            nextMeadow.PlaceFlower(plan.FlowerAt, tile, plan.DisplacedInsectTo);
            nextShop.TakeTile(plan.FieldIndex);

            // R20–R22: aktywne symbole liczone raz, po położeniu kafelka. To punkty na owady: wybrane owady jednego rodzaju
            // zużywają je razem, każdy tyle, ile kosztuje.
            var activeSymbols = nextMeadow.ActiveSymbols();
            var slots = plan.Insects.Select(i => i.SlotIndex).ToList();
            RuleViolationException.ThrowIf(nextShop.CheckInsectSelection(plan.FieldIndex, slots, activeSymbols));
            var taken = nextShop.TakeInsects(plan.FieldIndex, slots);

            // R23–R25: rozmieszczenie zwabionych owadów, najwyżej jedno zapylenie.
            var pollinations = 0;
            for (var i = 0; i < plan.Insects.Count; i++)
            {
                if (!(plan.Insects[i].Target is HexCoord target))
                {
                    continue;
                }

                RuleViolationException.ThrowIf(nextMeadow.CheckInsectPlacement(target, taken[i]));
                if (nextMeadow[target].HasFlower && ++pollinations > config.MaxPollinationsPerTurn)
                {
                    throw new RuleViolationException(new RuleViolation(
                        RuleCodes.PollinationLimitExceeded, "R24", $"W jednej turze można zapylić najwyżej {config.MaxPollinationsPerTurn} kwiat."));
                }

                nextMeadow.PlaceInsect(target, taken[i]);
            }

            return new TurnOutcome(nextMeadow, nextShop, tile, taken, pollinations);
        }

        public static RuleViolation? Validate(Meadow meadow, Shop shop, TurnPlan plan, GameConfig config)
        {
            try
            {
                Apply(meadow, shop, plan, config);
                return null;
            }
            catch (RuleViolationException error)
            {
                return error.Violation;
            }
        }

        public static RuleViolation? CheckSwap(Meadow meadow, Shop shop, TilePool pool, HexCoord freeInsectAt, int field, int swapsUsedThisTurn, GameConfig config)
        {
            if (config.ShopSwapsPerTurn is int limit && swapsUsedThisTurn >= limit)
            {
                return new RuleViolation(RuleCodes.SwapLimitReached, "R14", $"W tej turze wykorzystano już limit wymian ({limit}).");
            }

            return meadow.CheckFreeInsectRemoval(freeInsectAt) ?? shop.CheckSwap(field, pool);
        }

        public static void ApplySwap(Meadow meadow, Shop shop, TilePool pool, HexCoord freeInsectAt, int field, int swapsUsedThisTurn, GameConfig config)
        {
            RuleViolationException.ThrowIf(CheckSwap(meadow, shop, pool, freeInsectAt, field, swapsUsedThisTurn, config));
            meadow.RemoveFreeInsect(freeInsectAt);
            shop.SwapField(field, pool);
        }
    }
}
