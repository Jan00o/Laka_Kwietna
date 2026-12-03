using System.Collections.Generic;

namespace LakaKwietna.Core.Content
{
    public sealed class GameConfig
    {
        public int Rounds { get; set; } = 12;

        public int MinPlayers { get; set; } = 2;

        public int MaxPlayers { get; set; } = 5;

        public int BoardRadius { get; set; } = 12;

        public int MaxPollinationsPerTurn { get; set; } = 1;

        public int? ShopSwapsPerTurn { get; set; }

        public int GoalCardsPerElement { get; set; } = 1;

        public ShopConfig Shop { get; set; } = new ShopConfig();

        public TilePoolConfig TilePool { get; set; } = new TilePoolConfig();
    }

    public sealed class ShopConfig
    {
        public int FieldCount { get; set; } = 3;

        public int SlotsPerField { get; set; } = 3;

        public List<List<int>> InsectCosts { get; set; } = new List<List<int>>();
    }

    public sealed class TilePoolConfig
    {
        public double SurplusFactor { get; set; } = 1.25;
    }
}
