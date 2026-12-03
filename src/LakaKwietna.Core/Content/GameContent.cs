using System.Collections.Generic;

namespace LakaKwietna.Core.Content
{
    public sealed class GameContent
    {
        public GameConfig Config { get; set; } = new GameConfig();

        public ElementCatalog Elements { get; set; } = new ElementCatalog();

        public List<TileKindDefinition> TileKinds { get; set; } = new List<TileKindDefinition>();

        public List<GoalCardDefinition> GoalCards { get; set; } = new List<GoalCardDefinition>();

        public List<PersonalGoalDefinition> PersonalGoals { get; set; } = new List<PersonalGoalDefinition>();
    }
}
