using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Game;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Game;

public class GameStateTests
{
    private readonly GameConfig _config = RepositoryContent.Load().Config;
    private readonly List<GoalCardDefinition> _goalCards = RepositoryContent.Load().GoalCards;

    private static List<PlayerInfo> Players(int count) =>
        Enumerable.Range(1, count).Select(i => new PlayerInfo($"p{i}", $"Gracz {i}")).ToList();

    private GameState Start(int players, ulong seed = 1) =>
        GameState.Start(_config, Players(players), TileKind.All.ToList(), _goalCards, PersonalGoals(10), new SeededRandom(seed));

    private static void PlaySimpleTurn(GameState game)
    {
        var player = game.CurrentPlayer!;
        game.PlayTurn(player.PlayerId, new TurnPlan(0, player.Meadow.AllowedFlowerPositions().First()));
    }

    [Fact]
    public void PlayerOrderIsRandomButReproducibleFromTheSeed() // R8
    {
        var first = Start(5, seed: 1).Players.Select(p => p.PlayerId).ToList();
        var again = Start(5, seed: 1).Players.Select(p => p.PlayerId).ToList();
        var orders = Enumerable.Range(1, 20)
            .Select(seed => string.Join(",", Start(5, (ulong)seed).Players.Select(p => p.PlayerId)))
            .Distinct()
            .Count();

        Assert.Equal(first, again);
        Assert.Equal(Players(5).Select(p => p.Id).Order(), first.Order());
        Assert.True(orders > 1);
    }

    [Fact]
    public void StartSeatsPlayersAndPreparesThePoolAndShop() // R8–R10
    {
        var game = Start(3);

        Assert.Equal([0, 1, 2], game.Players.Select(p => p.SeatOrder));
        Assert.Same(game.Players[0], game.CurrentPlayer);
        Assert.Equal(1, game.Round);
        Assert.Equal(1, game.StateVersion);
        Assert.False(game.IsFinished);
        Assert.Equal(54 - 3, game.Pool.Remaining);
        Assert.All(game.Shop.Fields, field => Assert.NotNull(field.Tile));
        Assert.All(game.Players, p => Assert.Equal(0, p.Meadow.FlowerCount));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void GameNeedsTwoToFivePlayers(int players) // R1
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Start(players));
    }

    [Fact]
    public void PlayerIdsMustBeUnique()
    {
        var players = new List<PlayerInfo> { new("p1", "Ania"), new("p1", "Bartek") };

        Assert.Throws<ArgumentException>(() => GameState.Start(_config, players, TileKind.All.ToList(), _goalCards, PersonalGoals(10), new SeededRandom(1)));
    }

    [Fact]
    public void OnlyTheCurrentPlayerCanPlay() // R27
    {
        var game = Start(2);
        var waiting = game.Players[1];
        var plan = new TurnPlan(0, HexCoord.Zero);

        var violation = Assert.Throws<RuleViolationException>(() => game.PlayTurn(waiting.PlayerId, plan)).Violation;

        Assert.Equal(RuleCodes.NotYourTurn, violation.Code);
        Assert.Equal(RuleCodes.NotYourTurn, game.CheckTurn("nieznany", plan)?.Code);
        Assert.Null(game.CheckTurn(game.Players[0].PlayerId, plan));
        Assert.Equal(1, game.StateVersion);
        Assert.Equal(0, waiting.Meadow.FlowerCount);
    }

    [Fact]
    public void TurnsFollowTheSeatOrderAndRoundsAdvance() // R27
    {
        var game = Start(3);
        var seen = new List<(int Round, int Seat)>();

        for (var turn = 0; turn < 4; turn++)
        {
            seen.Add((game.Round, game.CurrentPlayer!.SeatOrder));
            PlaySimpleTurn(game);
        }

        Assert.Equal([(1, 0), (1, 1), (1, 2), (2, 0)], seen);
        Assert.Equal(5, game.StateVersion);
    }

    [Fact]
    public void ShopFieldIsRefilledAfterEveryTurn() // R26
    {
        var game = Start(2);
        var poolBefore = game.Pool.Remaining;

        PlaySimpleTurn(game);

        Assert.NotNull(game.Shop.Fields[0].Tile);
        Assert.Equal(poolBefore - 1, game.Pool.Remaining);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void GameEndsWhenEveryPlayerHasPlayedTwelveTurns(int players) // R28
    {
        var game = Start(players, seed: (ulong)players);
        var totalTurns = players * _config.Rounds;

        for (var turn = 0; turn < totalTurns; turn++)
        {
            Assert.False(game.IsFinished);
            PlaySimpleTurn(game);
        }

        Assert.True(game.IsFinished);
        Assert.Null(game.CurrentPlayer);
        Assert.Equal(_config.Rounds, game.Round);
        Assert.All(game.Players, p =>
        {
            Assert.Equal(12, p.TurnsPlayed);
            Assert.Equal(12, p.Meadow.FlowerCount);
        });

        var violation = game.CheckTurn(game.Players[0].PlayerId, new TurnPlan(0, HexCoord.Zero));
        Assert.Equal(RuleCodes.GameNotInProgress, violation?.Code);
        Assert.Equal("R28", violation?.RuleId);
    }

    [Fact]
    public void SwapBelongsToTheCurrentPlayerAndIsCountedPerTurn() // R13, R14
    {
        // Losowość nie zmienia kolejności: gracz p1 zaczyna, w sklepie leżą trzy żółte kwiaty z pszczołą.
        var game = GameState.Start(_config, Players(2), TileKind.All.ToList(), _goalCards, PersonalGoals(10), new TopOfDeckRandom());
        var (ania, bartek) = (game.Players[0], game.Players[1]);

        // Tura 1: kafelek i pszczoła obok, która staje się wolnym owadem.
        game.PlayTurn(ania.PlayerId, new TurnPlan(0, H(0, 0), insects: [new InsectPlacement(1, H(1, 0))]));
        PlaySimpleTurn(game);

        Assert.Equal(RuleCodes.NotYourTurn, game.CheckSwap(bartek.PlayerId, H(1, 0), 1)?.Code);

        game.SwapShopField(ania.PlayerId, H(1, 0), 1);

        Assert.Equal(1, game.ShopSwapsUsedThisTurn);
        Assert.Equal(YellowBeetle, game.Shop.Fields[1].Tile);
        Assert.True(ania.Meadow[H(1, 0)].IsEmpty);
        Assert.Equal(4, game.StateVersion);

        PlaySimpleTurn(game);

        Assert.Equal(0, game.ShopSwapsUsedThisTurn);
        Assert.Same(bartek, game.CurrentPlayer);
    }

    [Fact]
    public void StartDrawsOneGoalCardForEveryFlowerColorAndInsectType() // R11
    {
        var game = Start(2);

        Assert.Equal(6, game.ActiveGoalCards.Count);
        Assert.Equal([FlowerColor.Yellow, FlowerColor.Blue, FlowerColor.Pink], game.ActiveGoalCards.Take(3).Select(c => c.Target.Flower));
        Assert.Equal([InsectType.Bee, InsectType.Beetle, InsectType.Butterfly], game.ActiveGoalCards.Skip(3).Select(c => c.Target.Insect));
        Assert.All(game.ActiveGoalCards, card => Assert.Contains(card, _goalCards));
    }

    [Fact]
    public void GoalCardsAreRandomButReproducibleFromTheSeed() // R11
    {
        static string Cards(GameState game) => string.Join(",", game.ActiveGoalCards.Select(c => c.Id));

        var draws = Enumerable.Range(1, 20).Select(seed => Cards(Start(2, (ulong)seed))).Distinct().Count();

        Assert.Equal(Cards(Start(2, seed: 3)), Cards(Start(2, seed: 3)));
        Assert.True(draws > 1);
    }

    [Fact]
    public void EveryPlayerGetsOneLargeAndOneSmallPersonalGoal() // R12
    {
        var game = Start(5);

        Assert.All(game.Players, p =>
        {
            Assert.Equal(2, p.PersonalGoals.Count);
            Assert.True(p.PersonalGoals[0].IsLarge);
            Assert.True(p.PersonalGoals[1].IsSmall);
        });
        Assert.Equal(10, game.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id).Distinct().Count());
    }

    [Fact]
    public void PersonalGoalsAreRandomButReproducibleFromTheSeed() // R12
    {
        static string Goals(GameState game) => string.Join(",", game.Players.SelectMany(p => p.PersonalGoals).Select(g => g.Id));

        var draws = Enumerable.Range(1, 20).Select(seed => Goals(Start(2, (ulong)seed))).Distinct().Count();

        Assert.Equal(Goals(Start(2, seed: 3)), Goals(Start(2, seed: 3)));
        Assert.True(draws > 1);
    }

    [Fact]
    public void DecksMustBeLargeEnoughForTheGame() // R11, R12
    {
        var noBeetleCards = _goalCards.Where(card => card.Target.Insect != InsectType.Beetle).ToList();

        // 5 kart testowych to 3 większe i 2 mniejsze: za mało mniejszych dla 3 graczy.
        var personal = Assert.Throws<ArgumentException>(() =>
            GameState.Start(_config, Players(3), TileKind.All.ToList(), _goalCards, PersonalGoals(5), new SeededRandom(1)));
        var cards = Assert.Throws<ArgumentException>(() =>
            GameState.Start(_config, Players(2), TileKind.All.ToList(), noBeetleCards, PersonalGoals(4), new SeededRandom(1)));

        Assert.Equal("personalGoals", personal.ParamName);
        Assert.Equal("goalCards", cards.ParamName);
    }

    [Fact]
    public void StartFromRepositoryContentDealsItsDecks()
    {
        var content = RepositoryContent.Load();

        var game = GameState.Start(content, Players(5), new SeededRandom(1));

        Assert.Equal(6, game.ActiveGoalCards.Count);
        Assert.All(game.Players, p => Assert.Equal([4, 3], p.PersonalGoals.Select(g => g.Cells.Count)));
        Assert.Equal((TilePool.CopiesPerKind(content.Config, 5, 9) * 9) - 3, game.Pool.Remaining);
    }
}
