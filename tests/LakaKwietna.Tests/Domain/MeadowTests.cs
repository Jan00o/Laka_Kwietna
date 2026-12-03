using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Domain;

public class MeadowTests
{
    private readonly Meadow _meadow = new(12);

    [Fact]
    public void FirstFlowerCanBePlacedAnywhereOnTheBoard() // R17
    {
        _meadow.PlaceFlower(H(3, -2), YellowBee);

        Assert.Equal(1, _meadow.FlowerCount);
        Assert.Equal(YellowBee, _meadow[H(3, -2)].Tile);
    }

    [Fact]
    public void FieldsBeyondRadiusAreOutsideTheBoard() // R5
    {
        Assert.Null(_meadow.CheckFlowerPlacement(H(12, -12)));
        Assert.Equal(RuleCodes.PositionOutsideBoard, _meadow.CheckFlowerPlacement(H(13, 0))?.Code);
        Assert.Equal(RuleCodes.PositionOutsideBoard, _meadow.CheckInsectPlacement(H(0, -13), InsectType.Bee)?.Code);
    }

    [Fact]
    public void NextFlowerMustTouchAnotherFlower() // R17
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);

        Assert.Equal(RuleCodes.FlowerNotAdjacent, _meadow.CheckFlowerPlacement(H(2, 0))?.Code);
        Assert.Null(_meadow.CheckFlowerPlacement(H(1, 0)));
    }

    [Fact]
    public void FlowerCannotCoverAnotherFlower() // R16
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);

        var violation = Assert.Throws<RuleViolationException>(() => _meadow.PlaceFlower(H(0, 0), BlueBee)).Violation;

        Assert.Equal(RuleCodes.FieldOccupiedByFlower, violation.Code);
        Assert.Equal("R16", violation.RuleId);
    }

    [Fact]
    public void FlowerPlacedOnAnInsectMovesItToAnEmptyNeighbor() // R18
    {
        _meadow.PlaceFlower(H(0, 0), PinkBeetle);
        _meadow.PlaceInsect(H(1, 0), InsectType.Bee);

        Assert.Equal(RuleCodes.DisplacementRequired, _meadow.CheckFlowerPlacement(H(1, 0))?.Code);

        _meadow.PlaceFlower(H(1, 0), YellowBee, displacedInsectTo: H(2, 0));

        Assert.Equal(new Cell(YellowBee, null), _meadow[H(1, 0)]);
        Assert.Equal(new Cell(null, InsectType.Bee), _meadow[H(2, 0)]);
        Assert.Equal(2, _meadow.FlowerCount);
    }

    [Fact]
    public void DisplacedInsectMustGoToAnEmptyNeighbor() // R18
    {
        _meadow.PlaceFlower(H(0, 0), PinkBeetle);
        _meadow.PlaceInsect(H(1, 0), InsectType.Bee);

        Assert.Equal(RuleCodes.InvalidDisplacementTarget, _meadow.CheckFlowerPlacement(H(1, 0), H(0, 0))?.Code);
        Assert.Equal(RuleCodes.InvalidDisplacementTarget, _meadow.CheckFlowerPlacement(H(1, 0), H(3, 0))?.Code);
        Assert.Equal(RuleCodes.InvalidDisplacementTarget, _meadow.CheckFlowerPlacement(H(0, 1), H(-1, 2))?.Code);
    }

    [Fact]
    public void FlowerCannotGoOnAnInsectWithNoEmptyNeighbor() // R18
    {
        foreach (var direction in HexCoord.Directions)
        {
            _meadow.PlaceFlower(direction, PinkBeetle);
        }

        _meadow.PlaceInsect(H(0, 0), InsectType.Bee);

        Assert.Empty(_meadow.DisplacementTargets(H(0, 0)));
        Assert.All(HexCoord.Directions, d =>
            Assert.Equal(RuleCodes.InvalidDisplacementTarget, _meadow.CheckFlowerPlacement(H(0, 0), d)?.Code));
        Assert.DoesNotContain(H(0, 0), _meadow.AllowedFlowerPositions());
    }

    [Fact]
    public void ActiveSymbolsCountOnlyFlowersWithoutInsects() // R20
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);
        _meadow.PlaceFlower(H(1, 0), BlueBee);
        _meadow.PlaceFlower(H(0, 1), PinkBeetle);
        _meadow.PlaceInsect(H(1, 0), InsectType.Bee);
        _meadow.PlaceInsect(H(-1, 0), InsectType.Butterfly);

        var symbols = _meadow.ActiveSymbols();

        Assert.Equal(1, symbols[InsectType.Bee]);
        Assert.Equal(1, symbols[InsectType.Beetle]);
        Assert.Equal(0, symbols[InsectType.Butterfly]);
    }

    [Fact]
    public void InsectPollinatesOnlyAFlowerWithItsOwnSymbol() // R23
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);

        Assert.Equal(RuleCodes.PollinationSymbolMismatch, _meadow.CheckInsectPlacement(H(0, 0), InsectType.Beetle)?.Code);

        _meadow.PlaceInsect(H(0, 0), InsectType.Bee);

        Assert.True(_meadow[H(0, 0)].IsPollinated);
    }

    [Fact]
    public void InsectOffAFlowerMustStandNextToAFlower() // R23
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);

        Assert.Equal(RuleCodes.InvalidInsectPosition, _meadow.CheckInsectPlacement(H(2, 0), InsectType.Bee)?.Code);
        Assert.Null(_meadow.CheckInsectPlacement(H(1, 0), InsectType.Beetle));
    }

    [Fact]
    public void InsectCannotStandOnAnotherInsect() // R23
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);
        _meadow.PlaceInsect(H(1, 0), InsectType.Beetle);
        _meadow.PlaceInsect(H(0, 0), InsectType.Bee);

        Assert.Equal(RuleCodes.InvalidInsectPosition, _meadow.CheckInsectPlacement(H(1, 0), InsectType.Bee)?.Code);
        Assert.Equal(RuleCodes.InvalidInsectPosition, _meadow.CheckInsectPlacement(H(0, 0), InsectType.Bee)?.Code);
    }

    [Fact]
    public void OnlyFreeInsectsCanBeRemoved() // R13
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);
        _meadow.PlaceInsect(H(0, 0), InsectType.Bee);
        _meadow.PlaceInsect(H(1, 0), InsectType.Beetle);

        Assert.Equal(RuleCodes.NoFreeInsectAtPosition, _meadow.CheckFreeInsectRemoval(H(0, 0))?.Code);
        Assert.Equal(RuleCodes.NoFreeInsectAtPosition, _meadow.CheckFreeInsectRemoval(H(2, 0))?.Code);
        Assert.Equal(InsectType.Beetle, _meadow.RemoveFreeInsect(H(1, 0)));
        Assert.True(_meadow[H(1, 0)].IsEmpty);
        Assert.False(_meadow.Cells.ContainsKey(H(1, 0)));
    }

    [Fact]
    public void AllowedPositionsFollowTheRules()
    {
        Assert.Equal([HexCoord.Zero], _meadow.AllowedFlowerPositions());

        _meadow.PlaceFlower(H(0, 0), YellowBee);
        _meadow.PlaceFlower(H(1, 0), PinkBeetle);

        var flowerPositions = _meadow.AllowedFlowerPositions().ToHashSet();
        var beePositions = _meadow.AllowedInsectPositions(InsectType.Bee).ToHashSet();

        Assert.Equal(8, flowerPositions.Count);
        Assert.All(flowerPositions, p => Assert.Null(_meadow.CheckFlowerPlacement(p)));
        Assert.Contains(H(0, 0), beePositions);
        Assert.DoesNotContain(H(1, 0), beePositions);
        Assert.All(beePositions, p => Assert.Null(_meadow.CheckInsectPlacement(p, InsectType.Bee)));
    }

    [Fact]
    public void CloneDoesNotShareState()
    {
        _meadow.PlaceFlower(H(0, 0), YellowBee);
        var copy = _meadow.Clone();

        copy.PlaceFlower(H(1, 0), BlueBee);

        Assert.Equal(1, _meadow.FlowerCount);
        Assert.True(_meadow[H(1, 0)].IsEmpty);
        Assert.Equal(2, copy.FlowerCount);
    }
}
