using System.Collections.Generic;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Scoring;

namespace LakaKwietna.Contracts.Dto
{
    public sealed class GameResultDto
    {
        public List<PlayerScoreDto> Scores { get; set; } = new List<PlayerScoreDto>();

        public List<string> WinnerIds { get; set; } = new List<string>();
    }

    public sealed class PlayerScoreDto
    {
        public string PlayerId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int Rank { get; set; }

        public int Total { get; set; }

        public int PollinationPoints { get; set; }

        public List<GoalCardScoreDto> GoalCards { get; set; } = new List<GoalCardScoreDto>();

        public List<PersonalGoalScoreDto> PersonalGoals { get; set; } = new List<PersonalGoalScoreDto>();
    }

    public sealed class GoalCardScoreDto
    {
        public string CardId { get; set; } = string.Empty;

        public int Measured { get; set; }

        public int Points { get; set; }
    }

    public sealed class PersonalGoalScoreDto
    {
        public PersonalGoalDefinition Goal { get; set; } = new PersonalGoalDefinition();

        public PersonalGoalOutcome Outcome { get; set; }

        public int Points { get; set; }
    }
}
