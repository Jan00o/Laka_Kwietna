using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Game;

namespace LakaKwietna.Core.Scoring
{
    public static class ScoreCalculator
    {
        public static GoalCardScore ScoreGoalCard(GoalCardDefinition card, Meadow meadow)
        {
            var elements = GoalElements.On(meadow, card.Target);
            var measured = GoalPatterns.Create(card.Pattern).Measure(elements, ScoreTable.Limit(card.Scoring));
            return new GoalCardScore(card, measured, ScoreTable.PointsFor(card.Scoring, measured));
        }

        public static PersonalGoalScore ScorePersonalGoal(PersonalGoalDefinition goal, Meadow meadow)
        {
            var outcome = PersonalGoalMatcher.Match(goal, meadow);
            return new PersonalGoalScore(goal, outcome, PersonalGoalMatcher.PointsFor(goal, outcome));
        }

        public static int PollinationPoints(Meadow meadow) => meadow.Cells.Values.Count(cell => cell.IsPollinated);

        public static MeadowScore ScoreMeadow(
            Meadow meadow,
            IReadOnlyList<GoalCardDefinition> goalCards,
            IReadOnlyList<PersonalGoalDefinition> personalGoals)
        {
            var cards = goalCards.Select(card => ScoreGoalCard(card, meadow)).ToList();
            var goals = personalGoals.Select(goal => ScorePersonalGoal(goal, meadow)).ToList();
            return new MeadowScore(cards, goals, PollinationPoints(meadow));
        }

        public static int[] Ranks(IReadOnlyList<int> totals) =>
            totals.Select(total => 1 + totals.Count(other => other > total)).ToArray();

        public static GameResult ScoreGame(GameState game)
        {
            var scores = game.Players
                .Select(player => ScoreMeadow(player.Meadow, game.ActiveGoalCards, player.PersonalGoals))
                .ToList();
            var ranks = Ranks(scores.Select(score => score.Total).ToList());
            var results = game.Players
                .Select((player, i) => new PlayerResult(player, ranks[i], scores[i]))
                .OrderBy(result => result.Rank)
                .ThenBy(result => result.Player.SeatOrder)
                .ToList();
            var winners = results.Where(result => result.Rank == 1).Select(result => result.Player.PlayerId).ToList();
            return new GameResult(results, winners);
        }
    }
}
