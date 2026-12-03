using LakaKwietna.Contracts;
using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Game;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;
using LakaKwietna.Server.Mapping;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Server;

public class CoreMapperTests
{
    private readonly GameConfig _config = RepositoryContent.Load().Config;

    private static GameState PlayedGame()
    {
        var content = RepositoryContent.Load();
        var game = GameState.Start(content.Config, [new("p1", "Ania"), new("p2", "Bartek")], TileKind.All.ToList(),
            content.GoalCards, PersonalGoals(4), new TopOfDeckRandom());

        // Pula się nie tasuje, więc w sklepie leżą żółte kwiaty z pszczołą (jak w GameStateTests).
        game.PlayTurn("p1", new TurnPlan(0, H(0, 0), insects: [new InsectPlacement(1, H(1, 0))]));
        game.PlayTurn("p2", new TurnPlan(0, H(0, 0)));
        game.PlayTurn("p1", new TurnPlan(1, H(0, 1)));
        return game;
    }

    [Fact]
    public void MeadowFromMessagesEqualsTheServerMeadow()
    {
        var meadow = PlayedGame().FindPlayer("p1")!.Meadow;

        var restored = CoreMapper.ToMeadow(DtoMapper.ToDto(meadow), _config.BoardRadius);

        Assert.Equal(meadow.FlowerCount, restored.FlowerCount);
        Assert.Equal(meadow.Cells.OrderBy(c => c.Key.R).ThenBy(c => c.Key.Q), restored.Cells.OrderBy(c => c.Key.R).ThenBy(c => c.Key.Q));
        Assert.True(restored[H(1, 0)].IsFreeInsect);
        Assert.Equal(meadow.AllowedFlowerPositions().OrderBy(p => p.R).ThenBy(p => p.Q), restored.AllowedFlowerPositions().OrderBy(p => p.R).ThenBy(p => p.Q));
    }

    [Fact]
    public void ShopFromMessagesHasTheSameTilesInsectsAndCosts()
    {
        var shop = PlayedGame().Shop;

        var restored = CoreMapper.ToShop(DtoMapper.ToDto(shop), _config.Shop);

        Assert.Equal(shop.FieldCount, restored.FieldCount);
        for (var field = 0; field < shop.FieldCount; field++)
        {
            Assert.Equal(shop.Fields[field].Tile, restored.Fields[field].Tile);
            Assert.Equal(shop.Fields[field].Slots, restored.Fields[field].Slots);
            for (var slot = 0; slot < 3; slot++)
            {
                Assert.Equal(shop.CostOf(field, slot), restored.CostOf(field, slot));
            }
        }
    }

    [Fact]
    public void PlanCheckedOnRestoredStateIsAcceptedByTheServerRules()
    {
        var game = PlayedGame();
        var player = game.CurrentPlayer!;
        var meadow = CoreMapper.ToMeadow(DtoMapper.ToDto(player.Meadow), _config.BoardRadius);
        var shop = CoreMapper.ToShop(DtoMapper.ToDto(game.Shop), _config.Shop);
        var plan = new TurnPlan(2, meadow.AllowedFlowerPositions().First());

        Assert.Null(TurnRules.Validate(meadow, shop, plan, _config));
        var sent = DtoMapper.ToCore(CoreMapper.ToDto(plan, game.StateVersion))!;
        Assert.Null(game.CheckTurn(player.PlayerId, sent));
        Assert.Equal(plan.FlowerAt, sent.FlowerAt);
        Assert.Equal(plan.FieldIndex, sent.FieldIndex);
    }

    [Fact]
    public void TurnPlanTravelsToTheServerUnchanged()
    {
        var plan = new TurnPlan(1, H(2, -1), H(3, -1), [new InsectPlacement(0, H(1, 0)), InsectPlacement.Discard(2)]);

        var dto = CoreMapper.ToDto(plan, expectedVersion: 7);
        var back = DtoMapper.ToCore(dto)!;

        Assert.Equal(7, dto.ExpectedStateVersion);
        Assert.Equal((plan.FieldIndex, plan.FlowerAt, plan.DisplacedInsectTo), (back.FieldIndex, back.FlowerAt, back.DisplacedInsectTo));
        Assert.Equal(plan.Insects, back.Insects);
    }

    [Fact]
    public void PreviewBecomesAPlanOnlyOnceTheTileIsPlaced() // WF16
    {
        var chosenField = new TurnPreviewDto { PlayerId = "p1", FieldIndex = 1 };
        var placed = new TurnPreviewDto
        {
            PlayerId = "p1",
            FieldIndex = 1,
            FlowerAt = new HexCoordDto { Q = 1, R = 0 },
            Insects = [new InsectPlacementDto { SlotIndex = 2, Target = new HexCoordDto { Q = 2, R = 0 } }],
        };

        Assert.Null(CoreMapper.ToPlan(chosenField));
        var plan = CoreMapper.ToPlan(placed)!;
        Assert.Equal(H(1, 0), plan.FlowerAt);
        Assert.Equal([new InsectPlacement(2, H(2, 0))], plan.Insects);
    }

    [Fact]
    public void RestoreSkipsEmptyCellsAndRejectsAShopOfAnotherSize()
    {
        var meadow = Meadow.Restore(12, [
            new(H(0, 0), new Cell(YellowBee, InsectType.Bee)),
            new(H(1, 0), default),
            new(H(0, 1), new Cell(null, InsectType.Beetle)),
        ]);

        Assert.Equal(1, meadow.FlowerCount);
        Assert.Equal(2, meadow.Cells.Count);
        Assert.Throws<ArgumentException>(() => Core.Domain.Shop.Restore(_config.Shop, [YellowBee], [new InsectType?[] { null, null, null }]));
    }
}
