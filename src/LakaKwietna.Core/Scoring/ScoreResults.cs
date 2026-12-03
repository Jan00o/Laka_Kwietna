using System.Collections.Generic;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Game;

namespace LakaKwietna.Core.Scoring
{
    public sealed class GoalCardScore
    {
        public GoalCardScore(GoalCardDefinition card, int measured, int points)
        {
            Card = card;
            Measured = measured;
            Points = points;
        }

        public GoalCardDefinition Card { get; }

        public int Measured { get; }

        public int Points { get; }
    }

    public sealed class PersonalGoalScore
    {
        public PersonalGoalScore(PersonalGoalDefinition goal, PersonalGoalOutcome outcome, int points)
        {
            Goal = goal;
            Outcome = outcome;
            Points = points;
        }

        public PersonalGoalDefinition Goal { get; }

        public PersonalGoalOutcome Outcome { get; }

        public int Points { get; }
    }

    public sealed class MeadowScore
    {
        public MeadowScore(IReadOnlyList<GoalCardScore> goalCards, IReadOnlyList<PersonalGoalScore> personalGoals, int pollinationPoints)
        {
            GoalCards = goalCards;
            PersonalGoals = personalGoals;
            PollinationPoints = pollinationPoints;

            var total = pollinationPoints;
            foreach (var card in goalCards)
            {
                total += card.Points;
            }

            foreach (var goal in personalGoals)
            {
                total += goal.Points;
            }

            Total = total;
        }

        public IReadOnlyList<GoalCardScore> GoalCards { get; }

        public IReadOnlyList<PersonalGoalScore> PersonalGoals { get; }

        public int PollinationPoints { get; }

        public int Total { get; }
    }

    public sealed class PlayerResult
    {
        public PlayerResult(PlayerState player, int rank, MeadowScore score)
        {
            Player = player;
            Rank = rank;
            Score = score;
        }

        public PlayerState Player { get; }

        public int Rank { get; }

        public MeadowScore Score { get; }
    }

    public sealed class GameResult
    {
        public GameResult(IReadOnlyList<PlayerResult> players, IReadOnlyList<string> winnerIds)
        {
            Players = players;
            WinnerIds = winnerIds;
        }

        public IReadOnlyList<PlayerResult> Players { get; }

        public IReadOnlyList<string> WinnerIds { get; }
    }
}
