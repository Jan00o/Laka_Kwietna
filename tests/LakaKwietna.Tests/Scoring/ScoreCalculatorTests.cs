using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Game;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;
using LakaKwietna.Core.Scoring;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.Scoring.MeadowBuilder;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Scoring;

public class ScoreCalculatorTests
{
    private static readonly GameContent Content = RepositoryContent.Load();

    private static GoalCardDefinition Card(string id) => Content.GoalCards.Single(card => card.Id == id);

    private static Meadow SampleMeadow() =>
        Flowers((0, 0, YellowBee), (1, 0, YellowBee), (2, 0, YellowBeetle), (3, 0, YellowButterfly), (0, 1, BlueBee))
            .Insect(0, 0, InsectType.Bee)
            .Insect(1, 0, InsectType.Bee)
            .Insect(2, -1, InsectType.Bee);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 3)]
    [InlineData(11, 11)]
    [InlineData(12, 14)]
    [InlineData(40, 14)]
    public void PointsComeFromTheBracketOfTheMeasuredValue(int measured, int points)
    {
        Assert.Equal(points, ScoreTable.PointsFor(Card("bee-longest-chain").Scoring, measured));
    }

    [Fact]
    public void LimitIsTheLowerBoundOfTheOpenLastBracket()
    {
        Assert.Equal(12, ScoreTable.Limit(Card("bee-longest-chain").Scoring));
        Assert.Equal(8, ScoreTable.Limit(Card("pink-separate-groups").Scoring));
        Assert.Equal(int.MaxValue, ScoreTable.Limit([new ScoreBracket { Min = 1, Max = 3, Points = 2 }]));
        Assert.Equal(0, ScoreTable.PointsFor([new ScoreBracket { Min = 1, Max = 3, Points = 2 }], 4));
    }

    [Fact]
    public void GoalCardMeasuresOnlyItsOwnElement() // 7.1
    {
        var meadow = SampleMeadow();

        var line = ScoreCalculator.ScoreGoalCard(Card("yellow-one-line"), meadow);
        var bees = ScoreCalculator.ScoreGoalCard(Card("bee-longest-chain"), meadow);
        var bluePairs = ScoreCalculator.ScoreGoalCard(Card("blue-most-pairs"), meadow);

        Assert.Equal((4, 3), (line.Measured, line.Points));
        Assert.Equal((3, 1), (bees.Measured, bees.Points));
        Assert.Equal((0, 0), (bluePairs.Measured, bluePairs.Points));
    }

    [Fact]
    public void EveryPollinatedFlowerGivesOnePoint() // R29
    {
        Assert.Equal(2, ScoreCalculator.PollinationPoints(SampleMeadow()));
        Assert.Equal(0, ScoreCalculator.PollinationPoints(new Meadow(12)));
    }

    [Fact]
    public void TotalAddsGoalCardsPersonalGoalsAndPollinations() // R29
    {
        var twoBees = new PersonalGoalDefinition
        {
            Id = "two-bees",
            Cells = [ShapeCell(0, 0, InsectType.Bee), ShapeCell(1, 0, InsectType.Bee)],
            PointsFull = 4,
            PointsMissingOne = 1,
        };
        var twoButterflies = new PersonalGoalDefinition
        {
            Id = "two-butterflies",
            Cells = [ShapeCell(0, 0, InsectType.Butterfly), ShapeCell(1, 0, InsectType.Butterfly)],
            PointsFull = 4,
            PointsMissingOne = 1,
        };

        var score = ScoreCalculator.ScoreMeadow(
            SampleMeadow(),
            [Card("yellow-one-line"), Card("bee-longest-chain"), Card("blue-most-pairs")],
            [twoBees, twoButterflies]);

        Assert.Equal([3, 1, 0], score.GoalCards.Select(c => c.Points));
        Assert.Equal([PersonalGoalOutcome.Full, PersonalGoalOutcome.NotAchieved], score.PersonalGoals.Select(g => g.Outcome));
        Assert.Equal(2, score.PollinationPoints);
        Assert.Equal(3 + 1 + 0 + 4 + 0 + 2, score.Total);
    }

    [Fact]
    public void TiedPlayersShareThePlace() // R30
    {
        Assert.Equal([1, 3, 1, 4], ScoreCalculator.Ranks([30, 25, 30, 10]));
        Assert.Equal([1, 1], ScoreCalculator.Ranks([7, 7]));
    }

    [Fact]
    public void GameResultListsPlayersFromTheBestAndEveryWinner() // R29, R30
    {
        var game = GameState.Start(Content.Config, [new("p1", "Ania"), new("p2", "Bartek"), new("p3", "Celina")],
            TileKind.All.ToList(), Content.GoalCards, PersonalGoals(6), new SeededRandom(7));
        while (!game.IsFinished)
        {
            var player = game.CurrentPlayer!;
            game.PlayTurn(player.PlayerId, new TurnPlan(0, player.Meadow.AllowedFlowerPositions().First()));
        }

        var result = ScoreCalculator.ScoreGame(game);

        Assert.Equal(3, result.Players.Count);
        Assert.Equal(result.Players.OrderBy(p => p.Rank).Select(p => p.Player.PlayerId), result.Players.Select(p => p.Player.PlayerId));
        Assert.Equal(result.Players.Where(p => p.Rank == 1).Select(p => p.Player.PlayerId), result.WinnerIds);
        Assert.All(result.Players, p =>
        {
            Assert.Equal(game.ActiveGoalCards, p.Score.GoalCards.Select(c => c.Card));
            Assert.Equal(p.Player.PersonalGoals, p.Score.PersonalGoals.Select(g => g.Goal));
            Assert.Equal(p.Score.GoalCards.Sum(c => c.Points) + p.Score.PersonalGoals.Sum(g => g.Points) + p.Score.PollinationPoints, p.Score.Total);
            Assert.Equal(1 + result.Players.Count(other => other.Score.Total > p.Score.Total), p.Rank);
        });
    }
}
