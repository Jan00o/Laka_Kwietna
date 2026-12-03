using LakaKwietna.Core.Content;
using LakaKwietna.Server.Content;

namespace LakaKwietna.Tests.Content;

internal static class RepositoryContent
{
    public static string Directory { get; } = FindContentDirectory();

    public static GameContent Load() => JsonContentLoader.Load(Directory);

    private static string FindContentDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data", "content");
            if (File.Exists(Path.Combine(candidate, JsonContentLoader.ConfigFile)))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Nie znaleziono katalogu data/content nad katalogiem testów.");
    }
}
