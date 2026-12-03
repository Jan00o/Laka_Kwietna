using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Tests.Content;

namespace LakaKwietna.Tests.Domain;

public class TilePoolTests
{
    private readonly LakaKwietna.Core.Content.GameConfig _config = RepositoryContent.Load().Config;

    [Theory]
    [InlineData(2, 4)]
    [InlineData(3, 6)]
    [InlineData(4, 8)]
    [InlineData(5, 9)]
    public void CopiesPerKindMatchTheTableInTheRules(int players, int copies) // R3
    {
        Assert.Equal(copies, TilePool.CopiesPerKind(_config, players, TileKind.All.Count));
    }

    [Fact]
    public void PoolHasTheSameNumberOfEveryKind() // R3
    {
        var pool = TilePool.Create(_config, 3, TileKind.All.ToList(), new SeededRandom(7));

        Assert.Equal(54, pool.Remaining);
        Assert.All(TileKind.All, kind => Assert.Equal(6, pool.Count(kind)));
    }

    [Fact]
    public void TheSameSeedGivesTheSameOrder()
    {
        var first = TilePool.Create(_config, 2, TileKind.All.ToList(), new SeededRandom(42));
        var second = TilePool.Create(_config, 2, TileKind.All.ToList(), new SeededRandom(42));
        var other = TilePool.Create(_config, 2, TileKind.All.ToList(), new SeededRandom(43));

        var a = Enumerable.Range(0, 36).Select(_ => first.Draw()).ToList();
        var b = Enumerable.Range(0, 36).Select(_ => second.Draw()).ToList();
        var c = Enumerable.Range(0, 36).Select(_ => other.Draw()).ToList();

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void EmptyPoolReturnsNoTile()
    {
        var pool = new TilePool([], new SeededRandom(1));

        Assert.Null(pool.Draw());
    }

    [Fact]
    public void PlayerCountOutsideTheAllowedRangeIsRejected() // R1
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TilePool.CopiesPerKind(_config, 1, 9));
        Assert.Throws<ArgumentOutOfRangeException>(() => TilePool.CopiesPerKind(_config, 6, 9));
    }
}
