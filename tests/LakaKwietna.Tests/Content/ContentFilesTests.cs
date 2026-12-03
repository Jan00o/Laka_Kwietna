using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Tests.Content;

public class ContentFilesTests
{
    private readonly GameContent _content = RepositoryContent.Load();

    [Fact]
    public void RepositoryContentPassesValidation()
    {
        var errors = ContentValidator.Validate(_content);

        Assert.Empty(errors);
    }

    [Fact]
    public void DefinesEveryTileKindOnce()
    {
        var kinds = _content.TileKinds.Select(t => t.ToTileKind()).ToHashSet();

        Assert.Equal(9, _content.TileKinds.Count);
        Assert.True(kinds.SetEquals(TileKind.All));
    }

    [Fact]
    public void ShopCostsAreTwoOnTheFieldsOwnSlot()
    {
        int[][] expected = [[2, 1, 1], [1, 2, 1], [1, 1, 2]];

        var actual = _content.Config.Shop.InsectCosts.Select(row => row.ToArray()).ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GoalCardsCoverEveryFlowerColorAndInsectType()
    {
        var flowers = _content.GoalCards.Select(c => c.Target.Flower).OfType<FlowerColor>().ToHashSet();
        var insects = _content.GoalCards.Select(c => c.Target.Insect).OfType<InsectType>().ToHashSet();

        Assert.Equal(Enum.GetValues<FlowerColor>().ToHashSet(), flowers);
        Assert.Equal(Enum.GetValues<InsectType>().ToHashSet(), insects);
    }

    [Theory]
    [InlineData("bee-longest-chain", GoalPatternType.Chain)]
    [InlineData("yellow-longest-chain", GoalPatternType.Chain)]
    [InlineData("yellow-one-line", GoalPatternType.StraightLine)]
    public void ChainAndLineCardsUseTheirOwnPatterns(string cardId, GoalPatternType expected)
    {
        var card = _content.GoalCards.Single(c => c.Id == cardId);

        Assert.Equal(expected, card.Pattern.Type);
    }

    [Fact]
    public void ShopSwapsAreUnlimited()
    {
        Assert.Null(_content.Config.ShopSwapsPerTurn);
    }

    [Fact]
    public void ReadsOptionalFieldsOfGoalCards()
    {
        var neighbours = _content.GoalCards.Single(c => c.Id == "blue-three-neighbours");
        var chain = _content.GoalCards.Single(c => c.Id == "bee-longest-chain");

        Assert.Equal(GoalPatternType.NeighborsAtLeast, neighbours.Pattern.Type);
        Assert.Equal(3, neighbours.Pattern.Count);
        Assert.Equal(FlowerColor.Blue, neighbours.Target.Flower);
        Assert.Null(neighbours.Target.Insect);
        Assert.Null(chain.Scoring[^1].Max);
    }
}
