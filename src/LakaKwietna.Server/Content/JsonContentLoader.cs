using System.Text.Json;
using System.Text.Json.Serialization;
using LakaKwietna.Core.Content;

namespace LakaKwietna.Server.Content;

public static class JsonContentLoader
{
    public const string ConfigFile = "game-config.json";
    public const string ElementsFile = "elements.json";
    public const string TilesFile = "tiles.json";
    public const string GoalCardsFile = "goal-cards.json";
    public const string PersonalGoalsFile = "personal-goals.json";

    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static GameContent Load(string directory)
    {
        return new GameContent
        {
            Config = Read<GameConfig>(directory, ConfigFile),
            Elements = Read<ElementCatalog>(directory, ElementsFile),
            TileKinds = Read<TilesFileModel>(directory, TilesFile).TileKinds,
            GoalCards = Read<GoalCardsFileModel>(directory, GoalCardsFile).GoalCards,
            PersonalGoals = Read<PersonalGoalsFileModel>(directory, PersonalGoalsFile).PersonalGoals,
        };
    }

    private static T Read<T>(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        using var stream = File.OpenRead(path);
        try
        {
            return JsonSerializer.Deserialize<T>(stream, SerializerOptions)
                ?? throw new InvalidDataException($"Plik {fileName} jest pusty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Niepoprawny plik {fileName}: {error.Message}", error);
        }
    }

    private sealed class TilesFileModel
    {
        public List<TileKindDefinition> TileKinds { get; set; } = [];
    }

    private sealed class GoalCardsFileModel
    {
        public List<GoalCardDefinition> GoalCards { get; set; } = [];
    }

    private sealed class PersonalGoalsFileModel
    {
        public List<PersonalGoalDefinition> PersonalGoals { get; set; } = [];
    }
}
