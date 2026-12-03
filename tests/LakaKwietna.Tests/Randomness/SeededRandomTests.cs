using LakaKwietna.Core.Randomness;

namespace LakaKwietna.Tests.Randomness;

public class SeededRandomTests
{
    [Fact]
    public void FirstValueMatchesTheSplitMix64Reference()
    {
        // Pierwsza wartość generatora SplitMix64 dla ziarna 0, ta sama na każdej platformie.
        Assert.Equal(0xE220A8397B1DCDAFUL, new SeededRandom(0).NextUInt64());
    }

    [Fact]
    public void TheSameSeedGivesTheSameSequence()
    {
        var first = new SeededRandom(123);
        var second = new SeededRandom(123);

        Assert.Equal(
            Enumerable.Range(0, 20).Select(_ => first.Next(1000)),
            Enumerable.Range(0, 20).Select(_ => second.Next(1000)));
    }

    [Fact]
    public void ValuesStayInRangeAndCoverItEvenly()
    {
        var random = new SeededRandom(99);
        var counts = new int[3];

        for (var i = 0; i < 3000; i++)
        {
            counts[random.Next(3)]++;
        }

        Assert.All(counts, count => Assert.InRange(count, 900, 1100));
        Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(0));
    }
}
