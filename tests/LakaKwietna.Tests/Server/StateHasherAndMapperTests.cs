using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Domain;
using LakaKwietna.Server.Mapping;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Server;

public class StateHasherAndMapperTests
{
    private static GameSnapshotDto Sample(string viewer = "p1") => new()
    {
        YourPlayerId = viewer,
        StateVersion = 5,
        Round = 2,
        CurrentPlayerId = "p2",
        TilePoolRemaining = 30,
        Players =
        [
            new PlayerStateDto
            {
                PlayerId = "p1",
                SeatOrder = 0,
                Meadow =
                [
                    new MeadowCellDto { Q = 1, R = 0, Insect = InsectType.Bee },
                    new MeadowCellDto { Q = 0, R = 0, Tile = new TileKindDto { Color = FlowerColor.Blue, Symbol = InsectType.Bee } },
                ],
            },
            new PlayerStateDto { PlayerId = "p2", SeatOrder = 1 },
        ],
        Shop = new ShopDto { Fields = [new ShopFieldDto { Index = 0, Slots = [new ShopSlotDto { Index = 0, Insect = InsectType.Beetle }] }] },
    };

    [Fact]
    public void HashIgnoresViewerNamesConnectionsPersonalGoalsAndTheOrderOfLists()
    {
        var mine = Sample("p1");
        var theirs = Sample("p2");
        theirs.Players[0].PersonalGoals = PersonalGoals(2);
        theirs.Players[0].Name = "Inna nazwa";
        theirs.Players[0].IsConnected = true;
        theirs.Players[0].Meadow.Reverse();
        theirs.Players.Reverse();

        Assert.Equal(StateHasher.Compute(mine), StateHasher.Compute(theirs));
        Assert.Matches("^[0-9a-f]{64}$", StateHasher.Compute(mine));
    }

    [Fact]
    public void HashChangesWithTheMeadowTheShopAndTheVersion()
    {
        var original = StateHasher.Compute(Sample());

        var moved = Sample();
        moved.Players[0].Meadow[0].Q = 2;
        var shop = Sample();
        shop.Shop.Fields[0].Slots[0].Insect = InsectType.Butterfly;
        var version = Sample();
        version.StateVersion = 6;

        Assert.All(new[] { moved, shop, version }, s => Assert.NotEqual(original, StateHasher.Compute(s)));
    }

    private static TurnCompletedEventDto TurnAfterSample()
    {
        var refilled = new ShopFieldDto { Index = 0, Tile = new TileKindDto { Color = FlowerColor.Yellow, Symbol = InsectType.Butterfly } };
        var expected = Sample();
        expected.StateVersion = 6;
        expected.Round = 3;
        expected.CurrentPlayerId = "p1";
        expected.TilePoolRemaining = 29;
        expected.Players[0].Meadow.RemoveAt(0);
        expected.Players[0].Meadow.Add(new MeadowCellDto { Q = 2, R = 0, Tile = new TileKindDto { Color = FlowerColor.Pink, Symbol = InsectType.Butterfly } });
        expected.Shop.Fields[0] = refilled;

        return new TurnCompletedEventDto
        {
            StateVersion = 6,
            StateHash = StateHasher.Compute(expected),
            PlayerId = "p1",
            ChangedCells =
            [
                new MeadowCellDto { Q = 1, R = 0 },
                new MeadowCellDto { Q = 2, R = 0, Tile = new TileKindDto { Color = FlowerColor.Pink, Symbol = InsectType.Butterfly } },
            ],
            RefilledField = refilled,
            TilePoolRemaining = 29,
            Round = 3,
            NextPlayerId = "p1",
        };
    }

    [Fact]
    public void ClientAppliesTheNextEventAndChecksTheHash()
    {
        var state = Sample();

        var result = StateUpdates.Apply(state, TurnAfterSample());

        Assert.Equal(StateUpdateResult.Applied, result);
        Assert.Equal([(0, 0), (2, 0)], state.Players[0].Meadow.Select(c => (c.Q, c.R)));
        Assert.Equal((6L, 3, "p1", 29), (state.StateVersion, state.Round, state.CurrentPlayerId, state.TilePoolRemaining));
        Assert.Equal(FlowerColor.Yellow, state.Shop.Fields[0].Tile!.Color);
        Assert.Equal(TurnAfterSample().StateHash, state.StateHash);
    }

    [Fact]
    public void OldMissingOrForeignEventsAreReported()
    {
        var original = StateHasher.Compute(Sample());
        var known = Sample();
        known.StateVersion = 6;
        var tooNew = TurnAfterSample();
        tooNew.StateVersion = 7;
        var gapState = Sample();
        var wrongHash = TurnAfterSample();
        wrongHash.StateHash = original;
        var unknownPlayer = TurnAfterSample();
        unknownPlayer.PlayerId = "p9";

        Assert.Equal(StateUpdateResult.Duplicate, StateUpdates.Apply(known, TurnAfterSample()));
        Assert.Equal(StateUpdateResult.Gap, StateUpdates.Apply(gapState, tooNew));
        Assert.Equal(original, StateHasher.Compute(gapState));
        Assert.Equal(StateUpdateResult.Inconsistent, StateUpdates.Apply(Sample(), wrongHash));
        Assert.Equal(StateUpdateResult.Inconsistent, StateUpdates.Apply(Sample(), unknownPlayer));
    }

    [Fact]
    public void ChangedCellsListOnlyFieldsThatDiffer()
    {
        var before = new Meadow(12);
        before.PlaceFlower(H(0, 0), YellowBee);
        before.PlaceInsect(H(1, 0), InsectType.Bee);
        var after = before.Clone();
        after.PlaceFlower(H(1, 0), BlueBeetle, displacedInsectTo: H(2, 0));

        var changed = DtoMapper.ChangedCells(before, after);

        Assert.Equal([(1, 0), (2, 0)], changed.Select(c => (c.Q, c.R)));
        Assert.Equal(FlowerColor.Blue, changed[0].Tile!.Color);
        Assert.Null(changed[0].Insect);
        Assert.Equal(InsectType.Bee, changed[1].Insect);
    }

    [Fact]
    public void TurnWithoutAFlowerFieldCannotBeTranslated()
    {
        var plan = DtoMapper.ToCore(new TurnSubmissionDto
        {
            FieldIndex = 2,
            FlowerAt = new HexCoordDto { Q = 1, R = -1 },
            Insects = [new InsectPlacementDto { SlotIndex = 0 }, new InsectPlacementDto { SlotIndex = 1, Target = new HexCoordDto { Q = 2, R = -1 } }],
        });

        Assert.Null(DtoMapper.ToCore(new TurnSubmissionDto { FlowerAt = null! }));
        Assert.Null(DtoMapper.ToCore((TurnSubmissionDto?)null));
        Assert.Equal((2, H(1, -1)), (plan!.FieldIndex, plan.FlowerAt));
        Assert.Equal([null, H(2, -1)], plan.Insects.Select(i => i.Target));
    }

    [Fact]
    public void ShopCostsComeFromTheConfiguration()
    {
        var config = RepositoryContent.Load().Config;
        var shop = Core.Domain.Shop.Create(config.Shop, Pool(YellowBee, BlueBeetle, PinkButterfly));

        var dto = DtoMapper.ToDto(shop);

        Assert.Equal([2, 1, 1], dto.Fields[0].Slots.Select(s => s.Cost));
        Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Butterfly], dto.Fields[1].Slots.Select(s => s.Insect));
        Assert.Equal(FlowerColor.Pink, dto.Fields[2].Tile!.Color);
    }
}
