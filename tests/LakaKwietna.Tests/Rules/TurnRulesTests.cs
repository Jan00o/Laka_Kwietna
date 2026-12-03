using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Rules;

public class TurnRulesTests
{
    // Sklep: lewe pole żółty kwiat z pszczołą, środkowe niebieski z żukiem, prawe różowy z pszczołą.
    // W każdym polu leżą więc: pszczoła, żuk, pszczoła. Lewe pole: koszty 2, 1, 1.
    private readonly Shop _shop = Shop(Pool(YellowBee, BlueBeetle, PinkBee));
    private readonly Meadow _meadow = new(12);

    public TurnRulesTests()
    {
        _meadow.PlaceFlower(H(0, 0), PinkBeetle);
    }

    [Fact]
    public void FullTurnPlacesTheTilePollinatesAndPlacesTheRest() // R15–R25
    {
        var plan = new TurnPlan(0, H(1, 0), insects:
        [
            new InsectPlacement(1, H(0, 0)), // żuk zapyla różowy kwiat z symbolem żuka
            new InsectPlacement(2, H(2, 0)), // pszczoła obok kwiatów
        ]);

        var outcome = TurnRules.Apply(_meadow, _shop, plan, Config());

        Assert.Equal(YellowBee, outcome.Tile);
        Assert.Equal([InsectType.Beetle, InsectType.Bee], outcome.TakenInsects);
        Assert.Equal(1, outcome.Pollinations);
        Assert.True(outcome.Meadow[H(0, 0)].IsPollinated);
        Assert.Equal(new Cell(YellowBee, null), outcome.Meadow[H(1, 0)]);
        Assert.True(outcome.Meadow[H(2, 0)].IsFreeInsect);
        Assert.Null(outcome.Shop.Fields[0].Tile);
        Assert.Equal([InsectType.Bee, null, null], outcome.Shop.Fields[0].Slots);
    }

    [Fact]
    public void SymbolOfTheJustPlacedTileCountsForLuring() // R20
    {
        // Przed turą na łące nie ma symbolu pszczoły; pszczołę za 1 da się wziąć dzięki nowemu kafelkowi.
        Assert.Equal(0, _meadow.ActiveSymbols()[InsectType.Bee]);

        var plan = new TurnPlan(0, H(1, 0), insects: [new InsectPlacement(2, H(2, 0))]);

        Assert.Null(TurnRules.Validate(_meadow, _shop, plan, Config()));
    }

    [Fact]
    public void InsectCostingMoreThanTheActiveSymbolsIsRejected() // R21
    {
        // Pszczoła na miejscu 0 lewego pola kosztuje 2, a po turze jest tylko 1 symbol pszczoły.
        var plan = new TurnPlan(0, H(1, 0), insects: [new InsectPlacement(0, H(2, 0))]);

        Assert.Equal(RuleCodes.InsectNotAffordable, TurnRules.Validate(_meadow, _shop, plan, Config())?.Code);
    }

    [Fact]
    public void InsectsOfOneTypeCannotCostMoreThanItsActiveSymbolsTogether() // R21
    {
        // Prawe pole: dwa żuki po 1 i pszczoła za 2. Po położeniu różowego kwiatu z pszczołą jest 1 symbol żuka,
        // więc starcza na jednego żuka, a nie na oba.
        var shop = Shop(Pool(BlueBeetle, YellowBeetle, PinkBee));
        var oneBeetle = new TurnPlan(2, H(1, 0), insects: [new InsectPlacement(0, H(0, 0))]);
        var twoBeetles = new TurnPlan(2, H(1, 0), insects: [new InsectPlacement(0, H(0, 0)), InsectPlacement.Discard(1)]);

        Assert.Null(TurnRules.Validate(_meadow, shop, oneBeetle, Config()));
        Assert.Equal(RuleCodes.InsectNotAffordable, TurnRules.Validate(_meadow, shop, twoBeetles, Config())?.Code);
    }

    [Fact]
    public void OnlyOneFlowerCanBePollinatedPerTurn() // R24
    {
        // Dwa kwiaty z symbolem żuka na łące i dwa żuki do wzięcia z prawego pola.
        var shop = Shop(Pool(BlueBeetle, YellowBeetle, PinkBee));
        _meadow.PlaceFlower(H(1, 0), YellowBeetle);

        var twoPollinations = new TurnPlan(2, H(0, 1), insects: [new InsectPlacement(0, H(0, 0)), new InsectPlacement(1, H(1, 0))]);
        var onePollination = new TurnPlan(2, H(0, 1), insects: [new InsectPlacement(0, H(0, 0)), new InsectPlacement(1, H(2, 0))]);

        var violation = TurnRules.Validate(_meadow, shop, twoPollinations, Config());
        Assert.Equal(RuleCodes.PollinationLimitExceeded, violation?.Code);
        Assert.Equal("R24", violation?.RuleId);
        Assert.Null(TurnRules.Validate(_meadow, shop, onePollination, Config()));
    }

    [Fact]
    public void InsectCannotPollinateAFlowerWithAnotherSymbol() // R23
    {
        var plan = new TurnPlan(0, H(1, 0), insects: [new InsectPlacement(2, H(0, 0))]);

        Assert.Equal(RuleCodes.PollinationSymbolMismatch, TurnRules.Validate(_meadow, _shop, plan, Config())?.Code);
    }

    [Fact]
    public void LuredInsectCanBeDiscarded() // Z1
    {
        var plan = new TurnPlan(0, H(1, 0), insects: [InsectPlacement.Discard(1)]);

        var outcome = TurnRules.Apply(_meadow, _shop, plan, Config());

        Assert.Equal([InsectType.Beetle], outcome.TakenInsects);
        Assert.DoesNotContain(outcome.Meadow.Cells.Values, c => c.HasInsect);
    }

    [Fact]
    public void TilePlacedOnAnInsectMovesItAsPartOfTheTurn() // R18
    {
        _meadow.PlaceInsect(H(1, 0), InsectType.Butterfly);
        var plan = new TurnPlan(0, H(1, 0), displacedInsectTo: H(2, 0));

        var outcome = TurnRules.Apply(_meadow, _shop, plan, Config());

        Assert.Equal(new Cell(YellowBee, null), outcome.Meadow[H(1, 0)]);
        Assert.Equal(new Cell(null, InsectType.Butterfly), outcome.Meadow[H(2, 0)]);
    }

    [Fact]
    public void RejectedTurnLeavesMeadowAndShopUnchanged()
    {
        var plan = new TurnPlan(0, H(1, 0), insects: [new InsectPlacement(0, H(2, 0))]);

        Assert.Throws<RuleViolationException>(() => TurnRules.Apply(_meadow, _shop, plan, Config()));

        Assert.Equal(1, _meadow.FlowerCount);
        Assert.Single(_meadow.Cells);
        Assert.Equal(YellowBee, _shop.Fields[0].Tile);
        Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Bee], _shop.Fields[0].Slots);
    }

    [Fact]
    public void TurnNeedsAnExistingShopFieldWithATile() // R15
    {
        Assert.Equal(RuleCodes.InvalidShopField, TurnRules.Validate(_meadow, _shop, new TurnPlan(3, H(1, 0)), Config())?.Code);

        _shop.TakeTile(1);
        Assert.Equal(RuleCodes.InvalidShopField, TurnRules.Validate(_meadow, _shop, new TurnPlan(1, H(1, 0)), Config())?.Code);
    }

    [Fact]
    public void SwapCostsAFreeInsectAndReplacesTheField() // R13
    {
        var pool = Pool(YellowBee, BlueBeetle, PinkBee, BlueButterfly);
        var shop = Shop(pool);
        _meadow.PlaceInsect(H(1, 0), InsectType.Bee);

        TurnRules.ApplySwap(_meadow, shop, pool, H(1, 0), field: 1, swapsUsedThisTurn: 0, Config());

        Assert.True(_meadow[H(1, 0)].IsEmpty);
        Assert.Equal(BlueButterfly, shop.Fields[1].Tile);
        Assert.Equal([InsectType.Bee, InsectType.Butterfly, InsectType.Bee], shop.Fields[1].Slots);
        Assert.Equal(1, pool.Count(BlueBeetle));
    }

    [Fact]
    public void SwapNeedsAFreeInsect() // R13
    {
        var pool = Pool(YellowBee, BlueBeetle, PinkBee, BlueButterfly);
        var shop = Shop(pool);

        Assert.Equal(RuleCodes.NoFreeInsectAtPosition, TurnRules.CheckSwap(_meadow, shop, pool, H(1, 0), 1, 0, Config())?.Code);
    }

    [Fact]
    public void SwapsAreUnlimitedUnlessTheConfigurationSetsALimit() // R14
    {
        var pool = Pool(YellowBee, BlueBeetle, PinkBee, BlueButterfly);
        var shop = Shop(pool);
        _meadow.PlaceInsect(H(1, 0), InsectType.Bee);

        Assert.Null(TurnRules.CheckSwap(_meadow, shop, pool, H(1, 0), 0, swapsUsedThisTurn: 5, Config()));
        Assert.Equal(RuleCodes.SwapLimitReached, TurnRules.CheckSwap(_meadow, shop, pool, H(1, 0), 0, swapsUsedThisTurn: 1, Config(shopSwapsPerTurn: 1))?.Code);
    }
}
