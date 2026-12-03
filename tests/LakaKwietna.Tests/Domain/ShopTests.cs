using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Domain;

public class ShopTests
{
    private static Dictionary<InsectType, int> Symbols(int bee, int beetle, int butterfly) => new()
    {
        [InsectType.Bee] = bee,
        [InsectType.Beetle] = beetle,
        [InsectType.Butterfly] = butterfly,
    };

    [Fact]
    public void EveryFieldGetsInsectsMatchingTheSymbolsOfAllShopTiles() // R6, R10
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));

        Assert.Equal([YellowBee, BlueBeetle, PinkButterfly], shop.Fields.Select(f => f.Tile));
        Assert.All(shop.Fields, field =>
            Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Butterfly], field.Slots));
    }

    [Fact]
    public void InsectOnTheFieldsOwnSlotCostsTwo() // R7
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));

        for (var field = 0; field < 3; field++)
        {
            for (var slot = 0; slot < 3; slot++)
            {
                Assert.Equal(field == slot ? 2 : 1, shop.CostOf(field, slot));
            }
        }
    }

    [Fact]
    public void AffordableSlotsCompareActiveSymbolsWithCost() // R21
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));

        // Lewe pole: pszczoła kosztuje 2, żuk i motyl po 1.
        Assert.Equal([1], shop.AffordableSlots(0, Symbols(bee: 1, beetle: 2, butterfly: 0)));
        Assert.Equal([0, 1, 2], shop.AffordableSlots(0, Symbols(bee: 2, beetle: 1, butterfly: 1)));
        Assert.Empty(shop.AffordableSlots(1, Symbols(bee: 0, beetle: 1, butterfly: 0)));
    }

    [Fact]
    public void InsectsOfOneTypeShareItsActiveSymbols() // R21
    {
        // Środkowe pole: pszczoła za 1, żuk za 2, pszczoła za 1. Jeden symbol pszczoły to jeden punkt, więc starcza na jedną pszczołę.
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkBee));
        var oneBee = Symbols(bee: 1, beetle: 2, butterfly: 0);

        Assert.Null(shop.CheckInsectSelection(1, [0], oneBee));
        Assert.Null(shop.CheckInsectSelection(1, [0, 1], oneBee));
        Assert.Equal(RuleCodes.InsectNotAffordable, shop.CheckInsectSelection(1, [0, 2], oneBee)?.Code);
        Assert.Null(shop.CheckInsectSelection(1, [0, 2], Symbols(bee: 2, beetle: 0, butterfly: 0)));
    }

    [Fact]
    public void AffordableSlotsSubtractTheCostOfInsectsAlreadyChosen() // R21
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkBee));
        var symbols = Symbols(bee: 1, beetle: 2, butterfly: 0);

        Assert.Equal([0, 1, 2], shop.AffordableSlots(1, symbols));
        Assert.Equal([1], shop.AffordableSlots(1, symbols, [0]));
        Assert.Empty(shop.AffordableSlots(1, symbols, [0, 1]));
        Assert.Equal(0, shop.RemainingSymbols(1, symbols, [0])[InsectType.Bee]);
        Assert.Equal(0, shop.RemainingSymbols(1, symbols, [0, 1])[InsectType.Beetle]);
    }

    [Fact]
    public void SelectionRejectsEmptyRepeatedAndUnaffordableSlots() // R21
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));
        var rich = Symbols(bee: 3, beetle: 3, butterfly: 3);
        shop.TakeInsects(0, [2]);

        Assert.Null(shop.CheckInsectSelection(0, [0, 1], rich));
        Assert.Equal(RuleCodes.InvalidInsectSlot, shop.CheckInsectSelection(0, [2], rich)?.Code);
        Assert.Equal(RuleCodes.InvalidInsectSlot, shop.CheckInsectSelection(0, [1, 1], rich)?.Code);
        Assert.Equal(RuleCodes.InvalidInsectSlot, shop.CheckInsectSelection(0, [3], rich)?.Code);
        Assert.Equal(RuleCodes.InsectNotAffordable, shop.CheckInsectSelection(0, [0], Symbols(1, 3, 3))?.Code);
        Assert.Equal(RuleCodes.InvalidShopField, shop.CheckInsectSelection(5, [0], rich)?.Code);
    }

    [Fact]
    public void RefillReplacesTheTileAndRelaysInsectsOnlyInThatField() // R26
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly, PinkBeetle));
        var pool = Pool(PinkBeetle);
        shop.TakeTile(0);
        shop.TakeInsects(0, [1]);

        shop.RefillField(0, pool);

        Assert.Equal(PinkBeetle, shop.Fields[0].Tile);
        Assert.Equal([InsectType.Beetle, InsectType.Beetle, InsectType.Butterfly], shop.Fields[0].Slots);
        // Pozostałe pola zostają przy owadach ułożonych wcześniej, choć symbol lewego kafelka się zmienił.
        Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Butterfly], shop.Fields[1].Slots);
        Assert.Equal(0, pool.Remaining);
    }

    [Fact]
    public void RefillFromAnEmptyPoolLeavesTheFieldWithoutATile()
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));
        shop.TakeTile(1);

        shop.RefillField(1, Pool());

        Assert.Null(shop.Fields[1].Tile);
        Assert.Equal([InsectType.Bee, null, InsectType.Butterfly], shop.Fields[1].Slots);
        Assert.Equal(RuleCodes.InvalidShopField, shop.CheckField(1)?.Code);
    }

    [Fact]
    public void SwapDrawsTheNewTileBeforeReturningTheOldOne() // R13, Z2
    {
        var pool = Pool(YellowBee, BlueBeetle, PinkButterfly, PinkBee);
        var shop = Shop(pool);

        shop.SwapField(2, pool);

        Assert.Equal(PinkBee, shop.Fields[2].Tile);
        Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Bee], shop.Fields[2].Slots);
        Assert.Equal(1, pool.Remaining);
        Assert.Equal(1, pool.Count(PinkButterfly));
    }

    [Fact]
    public void SwapNeedsATileInThePool() // R13
    {
        var pool = Pool(YellowBee, BlueBeetle, PinkButterfly);
        var shop = Shop(pool);

        Assert.Equal(RuleCodes.TilePoolEmpty, shop.CheckSwap(0, pool)?.Code);
        Assert.Equal(RuleCodes.InvalidShopField, shop.CheckSwap(3, pool)?.Code);
    }

    [Fact]
    public void CloneDoesNotShareState()
    {
        var shop = Shop(Pool(YellowBee, BlueBeetle, PinkButterfly));
        var copy = shop.Clone();

        copy.TakeTile(0);
        copy.TakeInsects(1, [0]);

        Assert.Equal(YellowBee, shop.Fields[0].Tile);
        Assert.Equal(InsectType.Bee, shop.Fields[1].Slots[0]);
    }
}
