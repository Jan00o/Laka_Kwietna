using System.Collections.Generic;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Content
{
    public sealed class PersonalGoalDefinition
    {
        public const int SmallCellCount = 3;

        public const int LargeCellCount = 4;

        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public bool IsExample { get; set; }

        public List<PatternCellDefinition> Cells { get; set; } = new List<PatternCellDefinition>();

        public int PointsFull { get; set; }

        public int PointsMissingOne { get; set; }

        public bool IsSmall => Cells.Count == SmallCellCount;

        public bool IsLarge => Cells.Count == LargeCellCount;
    }

    public sealed class PatternCellDefinition
    {
        public int Q { get; set; }

        public int R { get; set; }

        public InsectType? Insect { get; set; }

        public FlowerColor? Flower { get; set; }
    }
}
