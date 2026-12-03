using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Randomness;

namespace LakaKwietna.Tests;

internal static class TestData
{
    public static readonly TileKind YellowBee = new(FlowerColor.Yellow, InsectType.Bee);
    public static readonly TileKind YellowBeetle = new(FlowerColor.Yellow, InsectType.Beetle);
    public static readonly TileKind YellowButterfly = new(FlowerColor.Yellow, InsectType.Butterfly);
    public static readonly TileKind BlueBee = new(FlowerColor.Blue, InsectType.Bee);
    public static readonly TileKind BlueBeetle = new(FlowerColor.Blue, InsectType.Beetle);
    public static readonly TileKind BlueButterfly = new(FlowerColor.Blue, InsectType.Butterfly);
    public static readonly TileKind PinkBee = new(FlowerColor.Pink, InsectType.Bee);
    public static readonly TileKind PinkBeetle = new(FlowerColor.Pink, InsectType.Beetle);
    public static readonly TileKind PinkButterfly = new(FlowerColor.Pink, InsectType.Butterfly);

    public static GameConfig Config(int? shopSwapsPerTurn = null) => new()
    {
        ShopSwapsPerTurn = shopSwapsPerTurn,
        Shop = new ShopConfig
        {
            FieldCount = 3,
            SlotsPerField = 3,
            InsectCosts = [[2, 1, 1], [1, 2, 1], [1, 1, 2]],
        },
    };

    public static HexCoord H(int q, int r) => new(q, r);

    public static TilePool Pool(params TileKind[] tiles) => new(tiles, new TopOfDeckRandom());

    public static Shop Shop(TilePool pool) => Core.Domain.Shop.Create(Config().Shop, pool);

    public static List<PersonalGoalDefinition> PersonalGoals(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new PersonalGoalDefinition
            {
                Id = $"test-{i}",
                Name = $"Test {i}",
                Cells = Enumerable.Range(0, i % 2 == 1 ? PersonalGoalDefinition.LargeCellCount : PersonalGoalDefinition.SmallCellCount)
                    .Select(q => ShapeCell(q, 0, q % 2 == 0 ? InsectType.Bee : InsectType.Butterfly))
                    .ToList(),
                PointsFull = i % 2 == 1 ? 4 : 3,
                PointsMissingOne = i % 2 == 1 ? 2 : 1,
            })
            .ToList();

    public static PatternCellDefinition ShapeCell(int q, int r, InsectType? insect = null, FlowerColor? flower = null) =>
        new() { Q = q, R = r, Insect = insect, Flower = flower };
}

internal sealed class TopOfDeckRandom : IRandomSource
{
    public int Next(int maxExclusive) => maxExclusive - 1;
}
