using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Tests.Content;

public class ContentValidatorTests
{
    [Fact]
    public void RejectsOverlappingScoreBrackets()
    {
        var content = RepositoryContent.Load();
        content.GoalCards[0].Scoring[1].Min = content.GoalCards[0].Scoring[0].Max!.Value;

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("nachodzą na siebie"));
    }

    [Fact]
    public void RejectsMissingTileKind()
    {
        var content = RepositoryContent.Load();
        content.TileKinds.RemoveAt(0);

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("musi wystąpić dokładnie raz"));
    }

    [Fact]
    public void RejectsGoalCardWithTwoTargets()
    {
        var content = RepositoryContent.Load();
        content.GoalCards[0].Target = new GoalTarget { Flower = FlowerColor.Pink, Insect = InsectType.Bee };

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("element musi być"));
    }

    [Fact]
    public void RejectsDisconnectedPersonalGoalShape()
    {
        var content = RepositoryContent.Load();
        content.PersonalGoals[0].Cells =
        [
            new PatternCellDefinition { Q = 0, R = 0, Insect = InsectType.Bee },
            new PatternCellDefinition { Q = 2, R = 0, Insect = InsectType.Bee },
        ];

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("spójny"));
    }

    [Fact]
    public void PersonalGoalShapeHasThreeOrFourFields() // R12
    {
        var content = RepositoryContent.Load();
        content.PersonalGoals[0].Cells.RemoveRange(2, 2);

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("musi mieć 3 pola"));
    }

    [Fact]
    public void RejectsPersonalGoalDeckWithTooFewSmallCards() // R12
    {
        var content = RepositoryContent.Load();
        content.PersonalGoals.RemoveAll(g => g.IsSmall && g.Id != "example-triangle-3");

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("co najmniej 5 większych i 5 mniejszych"));
    }

    [Fact]
    public void RejectsShopCostTableOfWrongSize()
    {
        var content = RepositoryContent.Load();
        content.Config.Shop.InsectCosts.RemoveAt(2);

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("Tabela kosztów"));
    }

    [Fact]
    public void RejectsDeckWithoutAGoalCardForSomeElement() // R11
    {
        var content = RepositoryContent.Load();
        content.GoalCards.RemoveAll(c => c.Target.Flower == FlowerColor.Pink);

        var errors = ContentValidator.Validate(content);

        Assert.Contains(errors, e => e.Contains("kolor kwiatu Pink"));
    }

    [Fact]
    public void RejectsDrawingMoreCardsPerElementThanTheDeckHas() // R11
    {
        var content = RepositoryContent.Load();
        content.Config.GoalCardsPerElement = 2;

        var errors = ContentValidator.Validate(content);

        // Pszczoły, motyle i różowe kwiaty mają w talii po jednej karcie.
        Assert.Equal(3, errors.Count(e => e.StartsWith("Za mało kart celów") && e.Contains("w talii 1,")));
    }
}
