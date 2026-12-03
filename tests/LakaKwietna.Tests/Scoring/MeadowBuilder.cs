using LakaKwietna.Core.Domain;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Scoring;

internal static class MeadowBuilder
{
    public static Meadow Flowers(params (int Q, int R, TileKind Tile)[] flowers)
    {
        var meadow = new Meadow(12);
        foreach (var (q, r, tile) in flowers)
        {
            meadow.PlaceFlower(H(q, r), tile);
        }

        return meadow;
    }

    public static Meadow Insect(this Meadow meadow, int q, int r, InsectType insect)
    {
        meadow.PlaceInsect(H(q, r), insect);
        return meadow;
    }

    public static Meadow InsectsOnFlowers(params (HexCoord At, InsectType Insect)[] cells) =>
        InsectsOnFlowers(cells.Select(c => (c.At, c.Insect, FlowerColor.Yellow)).ToArray());

    public static Meadow InsectsOnFlowers(params (HexCoord At, InsectType Insect, FlowerColor Color)[] cells)
    {
        var meadow = new Meadow(12);
        foreach (var (at, insect, color) in cells)
        {
            meadow.PlaceFlower(at, new TileKind(color, insect));
        }

        foreach (var (at, insect, _) in cells)
        {
            meadow.PlaceInsect(at, insect);
        }

        return meadow;
    }
}
