using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Scoring;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.Scoring.MeadowBuilder;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Scoring;

public class PersonalGoalMatcherTests
{
    private static readonly PersonalGoalDefinition Bent = new()
    {
        Id = "bent",
        Cells = [ShapeCell(0, 0, InsectType.Bee), ShapeCell(1, 0, InsectType.Beetle), ShapeCell(1, 1, InsectType.Butterfly)],
        PointsFull = 6,
        PointsMissingOne = 3,
    };

    private static HexCoord Rotate(HexCoord at, int times)
    {
        for (var i = 0; i < times; i++)
        {
            at = at.RotateClockwise();
        }

        return at;
    }

    private static Meadow Placed(PersonalGoalDefinition goal, Func<HexCoord, HexCoord> transform) =>
        InsectsOnFlowers(goal.Cells.Select(c => (transform(H(c.Q, c.R)), c.Insect!.Value, c.Flower ?? FlowerColor.Yellow)).ToArray());

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ShapeIsFoundInEveryRotation(int rotation) // R32
    {
        var meadow = Placed(Bent, at => Rotate(at, rotation) + H(2, -1));

        Assert.Equal(PersonalGoalOutcome.Full, PersonalGoalMatcher.Match(Bent, meadow));
    }

    [Fact]
    public void MirrorImageIsNotTheShape() // R32
    {
        // Odbicie względem osi r: (q, r) → (−q − r, r). Pasują tylko dwa pola, np. pszczoła obok żuka.
        var meadow = Placed(Bent, at => H(-at.Q - at.R, at.R));

        Assert.Equal(PersonalGoalOutcome.MissingOne, PersonalGoalMatcher.Match(Bent, meadow));
    }

    [Fact]
    public void ShapeWithoutOneFieldGivesTheLowerScore() // R33
    {
        var withoutEnd = InsectsOnFlowers((H(0, 0), InsectType.Bee), (H(1, 0), InsectType.Beetle));
        var onlyOne = InsectsOnFlowers((H(0, 0), InsectType.Bee));

        Assert.Equal(PersonalGoalOutcome.MissingOne, PersonalGoalMatcher.Match(Bent, withoutEnd));
        Assert.Equal(PersonalGoalOutcome.NotAchieved, PersonalGoalMatcher.Match(Bent, onlyOne));
        Assert.Equal(PersonalGoalOutcome.NotAchieved, PersonalGoalMatcher.Match(Bent, new Meadow(12)));
    }

    [Fact]
    public void MissingFieldMayBeInTheMiddleOfTheShape() // R33
    {
        // Środkowe pole ma kwiat, ale bez żuka; pszczoła i motyl są na swoich miejscach.
        var meadow = Flowers((0, 0, YellowBee), (1, 0, PinkBee), (1, 1, YellowButterfly))
            .Insect(0, 0, InsectType.Bee)
            .Insect(1, 1, InsectType.Butterfly);

        Assert.Equal(PersonalGoalOutcome.MissingOne, PersonalGoalMatcher.Match(Bent, meadow));
    }

    [Fact]
    public void FreeInsectsDoNotCount() // R31
    {
        // Pszczoła stoi na kwiecie ze swoim symbolem, a żuk i motyl na pustych polach, bez kwiatu pod spodem.
        var meadow = Flowers((0, 0, YellowBee), (0, 1, PinkBee))
            .Insect(0, 0, InsectType.Bee)
            .Insect(1, 0, InsectType.Beetle)
            .Insect(1, 1, InsectType.Butterfly);

        Assert.Equal(PersonalGoalOutcome.NotAchieved, PersonalGoalMatcher.Match(Bent, meadow));
    }

    [Fact]
    public void InsectFieldIgnoresTheFlowerColor() // R31, Z5
    {
        // Każdy owad stoi na kwiecie ze swoim symbolem, ale kolory kwiatów są różne.
        var meadow = Flowers((0, 0, BlueBee), (1, 0, PinkBeetle), (1, 1, YellowButterfly))
            .Insect(0, 0, InsectType.Bee)
            .Insect(1, 0, InsectType.Beetle)
            .Insect(1, 1, InsectType.Butterfly);

        Assert.Equal(PersonalGoalOutcome.Full, PersonalGoalMatcher.Match(Bent, meadow));
    }

    [Fact]
    public void TriangleCardCountsOnlyPollinatedFields() // R31, R33
    {
        var triangle = RepositoryContent.Load().PersonalGoals.Single(g => g.Id == "example-triangle-3");

        // Motyl na kwiecie; drugi motyl i pszczoła wolne, tuż obok: pasuje tylko 1 z 3 pól.
        var oneOnFlower = Flowers((0, 0, PinkButterfly))
            .Insect(0, 0, InsectType.Butterfly)
            .Insect(1, 0, InsectType.Butterfly)
            .Insect(0, 1, InsectType.Bee);
        // Oba motyle na kwiatach, pszczoła wolna: pasują 2 z 3 pól.
        var twoOnFlowers = Flowers((0, 0, PinkButterfly), (1, 0, YellowButterfly))
            .Insect(0, 0, InsectType.Butterfly)
            .Insect(1, 0, InsectType.Butterfly)
            .Insect(0, 1, InsectType.Bee);

        Assert.Equal(0, ScoreCalculator.ScorePersonalGoal(triangle, oneOnFlower).Points);
        Assert.Equal(triangle.PointsMissingOne, ScoreCalculator.ScorePersonalGoal(triangle, twoOnFlowers).Points);
    }

    [Fact]
    public void FieldWithFlowerAndInsectNeedsBoth() // R31, R33
    {
        var goal = new PersonalGoalDefinition
        {
            Cells = [ShapeCell(0, 0, flower: FlowerColor.Yellow), ShapeCell(1, 0, InsectType.Bee, FlowerColor.Blue)],
            PointsFull = 4,
            PointsMissingOne = 2,
        };

        var both = Flowers((0, 0, YellowBeetle), (1, 0, BlueBee)).Insect(1, 0, InsectType.Bee);
        var flowerOnly = Flowers((0, 0, YellowBeetle), (1, 0, BlueBee));
        var wrongColor = Flowers((0, 0, YellowBeetle), (1, 0, PinkBee)).Insect(1, 0, InsectType.Bee);

        Assert.Equal(PersonalGoalOutcome.Full, PersonalGoalMatcher.Match(goal, both));
        Assert.Equal(PersonalGoalOutcome.MissingOne, PersonalGoalMatcher.Match(goal, flowerOnly));
        Assert.Equal(PersonalGoalOutcome.MissingOne, PersonalGoalMatcher.Match(goal, wrongColor));
    }

    [Fact]
    public void PointsDependOnTheOutcome() // R33
    {
        var full = Placed(Bent, at => at);
        var missingOne = InsectsOnFlowers((H(0, 0), InsectType.Bee), (H(1, 0), InsectType.Beetle));

        Assert.Equal(6, ScoreCalculator.ScorePersonalGoal(Bent, full).Points);
        Assert.Equal(3, ScoreCalculator.ScorePersonalGoal(Bent, missingOne).Points);
        Assert.Equal(0, ScoreCalculator.ScorePersonalGoal(Bent, new Meadow(12)).Points);
    }

    [Fact]
    public void EveryRepositoryCardIsFoundInEveryRotation() // R12, R32
    {
        var goals = RepositoryContent.Load().PersonalGoals;

        Assert.Equal(7, goals.Count(g => g.IsLarge));
        Assert.Equal(7, goals.Count(g => g.IsSmall));
        Assert.All(goals, goal =>
        {
            for (var rotation = 0; rotation < 6; rotation++)
            {
                var meadow = Placed(goal, at => Rotate(at, rotation) + H(1, -2));
                Assert.Equal(PersonalGoalOutcome.Full, PersonalGoalMatcher.Match(goal, meadow));
            }
        });
    }

    [Fact]
    public void RepositoryExampleCardIsFoundOnTheMeadow()
    {
        var rhombus = RepositoryContent.Load().PersonalGoals.Single(g => g.Id == "example-rhombus-4");
        var meadow = Placed(rhombus, at => Rotate(at, 2) + H(-3, 1));

        Assert.Equal(PersonalGoalOutcome.Full, PersonalGoalMatcher.Match(rhombus, meadow));
        Assert.Equal(rhombus.PointsFull, ScoreCalculator.ScorePersonalGoal(rhombus, meadow).Points);
    }
}
