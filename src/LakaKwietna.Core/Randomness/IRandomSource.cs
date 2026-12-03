namespace LakaKwietna.Core.Randomness
{
    public interface IRandomSource
    {
        int Next(int maxExclusive);
    }
}
