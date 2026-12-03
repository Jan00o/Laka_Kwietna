using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Scoring;
using LakaKwietna.Tests.Content;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Scoring;

public class GoalPatternTests
{
    private static List<HexCoord> At(params (int Q, int R)[] cells) => cells.Select(c => H(c.Q, c.R)).ToList();

    private static List<HexCoord> Hexagon(int radius) =>
        (from q in Enumerable.Range(-radius, (2 * radius) + 1)
         from r in Enumerable.Range(-radius, (2 * radius) + 1)
         let at = H(q, r)
         where at.Length <= radius
         select at).ToList();

    private static int Measure(IGoalPattern pattern, IReadOnlyCollection<HexCoord> elements) =>
        pattern.Measure(elements, int.MaxValue);

    private static readonly List<HexCoord> FourInALine = At((0, 0), (1, 0), (2, 0), (3, 0));
    private static readonly List<HexCoord> ZigZag = At((0, 0), (1, 0), (2, -1), (3, -1), (4, -2));
    private static readonly List<HexCoord> Triangle = At((0, 0), (1, 0), (0, 1));

    [Fact]
    public void ChainGoesStraightOrTurnsBySixtyDegrees()
    {
        var chain = new ChainPattern();

        Assert.Equal(4, Measure(chain, FourInALine));
        Assert.Equal(5, Measure(chain, ZigZag));
        Assert.Equal(1, Measure(chain, At((0, 0))));
        Assert.Equal(0, Measure(chain, At()));
    }

    [Fact]
    public void TurnOfOneHundredTwentyDegreesBreaksTheChain()
    {
        var chain = new ChainPattern();

        // Prototyp liczył tu 3, bo ścieżka mogła skręcać dowolnie.
        Assert.Equal(2, Measure(chain, Triangle));
        // Romb: każda ścieżka przez 4 pola ma gdzieś zakręt o 120°.
        Assert.Equal(3, Measure(chain, At((0, 0), (1, 0), (0, 1), (1, 1))));
    }

    [Fact]
    public void ChainStopsSearchingAtTheLimit()
    {
        // 37 pól: pełne szukanie trwałoby sekundy, a od 12 punkty karty już nie rosną.
        Assert.Equal(12, new ChainPattern().Measure(Hexagon(3), limit: 12));
        Assert.Equal(15, Measure(new ChainPattern(), Enumerable.Range(0, 15).Select(q => H(q, 0)).ToList()));
    }

    [Fact]
    public void StraightLineFollowsEachOfTheThreeAxes()
    {
        var line = new StraightLinePattern();

        Assert.Equal(4, Measure(line, FourInALine));
        Assert.Equal(3, Measure(line, At((0, 0), (1, -1), (2, -2))));
        Assert.Equal(5, Measure(line, At((0, 0), (0, 1), (0, 2), (0, 3), (0, 4))));
    }

    [Fact]
    public void StraightLineNeedsNoGapsAndNoTurns()
    {
        var line = new StraightLinePattern();

        Assert.Equal(3, Measure(line, At((0, 0), (1, 0), (3, 0), (4, 0), (5, 0))));
        Assert.Equal(2, Measure(line, ZigZag));
        Assert.Equal(2, Measure(line, Triangle));
    }

    [Fact]
    public void GroupsAreSeparatedByFieldsWithoutTheElement()
    {
        var groups = new GroupCountPattern();

        Assert.Equal(3, Measure(groups, At((0, 0), (1, 0), (3, 0), (0, 3), (1, 3), (0, 4))));
        // Pola (0, 0) i (1, 1) nie sąsiadują: dzieli je jedno pole.
        Assert.Equal(2, Measure(groups, At((0, 0), (1, 1))));
        Assert.Equal(0, Measure(groups, At()));
    }

    [Fact]
    public void PairsAreTheLargestNumberOfDisjointNeighbouringPairs()
    {
        var pairs = new PairsPattern();

        Assert.Equal(0, Measure(pairs, At((0, 0))));
        Assert.Equal(1, Measure(pairs, At((0, 0), (1, 0), (2, 0))));
        Assert.Equal(1, Measure(pairs, Triangle));
        Assert.Equal(2, Measure(pairs, At((0, 0), (1, 0), (3, 0), (4, 0))));
        // Kwiat z płatkami: pierścień 6 pól daje 3 pary, a środek zostaje sam.
        Assert.Equal(3, Measure(pairs, Hexagon(1)));
        Assert.Equal(9, Measure(pairs, Hexagon(2)));
    }

    [Fact]
    public void PairsDoNotDependOnTheOrderOfElements()
    {
        // Prototyp łączył pary zachłannie: zaczynając od środkowej pary ciągu 4, dostawał tylko 1 parę.
        var pairs = new PairsPattern();

        Assert.Equal(2, Measure(pairs, At((1, 0), (2, 0), (0, 0), (3, 0))));
        Assert.Equal(2, Measure(pairs, At((3, 0), (0, 0), (2, 0), (1, 0))));
    }

    [Fact]
    public void TriplesHaveAnyConnectedShape()
    {
        var triples = new TriplesPattern();

        Assert.Equal(1, Measure(triples, At((0, 0), (1, 0), (2, 0))));
        Assert.Equal(1, Measure(triples, At((0, 0), (1, 0), (1, 1))));
        Assert.Equal(1, Measure(triples, Triangle));
        Assert.Equal(1, Measure(triples, At((0, 0), (1, 0), (2, 0), (3, 0), (4, 0))));
        Assert.Equal(2, Measure(triples, At((0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (5, 0))));
        // Dwie pary w osobnych grupach nie tworzą trójki.
        Assert.Equal(0, Measure(triples, At((0, 0), (1, 0), (3, 0), (4, 0))));
        // 19 pól: 4 trójki z zewnętrznego pierścienia i 2 z wewnętrznego.
        Assert.Equal(6, Measure(triples, Hexagon(2)));
    }

    [Fact]
    public void NeighborsAtLeastCountsElementsWithEnoughNeighboursOfTheSameElement()
    {
        Assert.Equal(7, Measure(new NeighborsAtLeastPattern(3), Hexagon(1)));
        Assert.Equal(1, Measure(new NeighborsAtLeastPattern(4), Hexagon(1)));
        Assert.Equal(0, Measure(new NeighborsAtLeastPattern(3), At((0, 0), (1, 0), (2, 0), (3, 0), (4, 0))));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NeighborsAtLeastPattern(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NeighborsAtLeastPattern(7));
    }

    [Fact]
    public void ResultNeverExceedsTheLimit()
    {
        var elements = Hexagon(2);
        IGoalPattern[] patterns =
        [
            new ChainPattern(), new StraightLinePattern(), new GroupCountPattern(),
            new PairsPattern(), new TriplesPattern(), new NeighborsAtLeastPattern(3),
        ];

        Assert.All(patterns, pattern => Assert.True(pattern.Measure(elements, limit: 1) <= 1));
    }

    [Fact]
    public void EveryRepositoryCardGetsThePatternFromItsDefinition()
    {
        var expected = new Dictionary<GoalPatternType, Type>
        {
            [GoalPatternType.Chain] = typeof(ChainPattern),
            [GoalPatternType.StraightLine] = typeof(StraightLinePattern),
            [GoalPatternType.GroupCount] = typeof(GroupCountPattern),
            [GoalPatternType.Pairs] = typeof(PairsPattern),
            [GoalPatternType.Triples] = typeof(TriplesPattern),
            [GoalPatternType.NeighborsAtLeast] = typeof(NeighborsAtLeastPattern),
        };

        Assert.All(RepositoryContent.Load().GoalCards, card =>
            Assert.IsType(expected[card.Pattern.Type], GoalPatterns.Create(card.Pattern)));
        Assert.Equal(3, ((NeighborsAtLeastPattern)GoalPatterns.Create(new GoalPatternDefinition { Type = GoalPatternType.NeighborsAtLeast, Count = 3 })).Neighbors);
    }
}
