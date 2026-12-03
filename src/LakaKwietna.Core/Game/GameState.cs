using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Randomness;
using LakaKwietna.Core.Rules;

namespace LakaKwietna.Core.Game
{
    public sealed class GameState
    {
        private readonly PlayerState[] _players;

        private GameState(GameConfig config, PlayerState[] players, TilePool pool, Shop shop, IReadOnlyList<GoalCardDefinition> activeGoalCards)
        {
            Config = config;
            _players = players;
            Pool = pool;
            Shop = shop;
            ActiveGoalCards = activeGoalCards;
            Round = 1;
            StateVersion = 1;
        }

        public GameConfig Config { get; }

        public IReadOnlyList<PlayerState> Players => _players;

        public IReadOnlyList<GoalCardDefinition> ActiveGoalCards { get; }

        public Shop Shop { get; private set; }

        public TilePool Pool { get; }

        public int Round { get; private set; }

        public int CurrentPlayerIndex { get; private set; }

        public PlayerState? CurrentPlayer => IsFinished ? null : _players[CurrentPlayerIndex];

        public int ShopSwapsUsedThisTurn { get; private set; }

        public bool IsFinished { get; private set; }

        public long StateVersion { get; private set; }

        public static GameState Start(GameContent content, IReadOnlyList<PlayerInfo> players, IRandomSource random) =>
            Start(
                content.Config,
                players,
                content.TileKinds.Select(kind => kind.ToTileKind()).ToList(),
                content.GoalCards,
                content.PersonalGoals,
                random);

        public static GameState Start(
            GameConfig config,
            IReadOnlyList<PlayerInfo> players,
            IReadOnlyCollection<TileKind> tileKinds,
            IReadOnlyList<GoalCardDefinition> goalCards,
            IReadOnlyList<PersonalGoalDefinition> personalGoals,
            IRandomSource random)
        {
            if (players.Count < config.MinPlayers || players.Count > config.MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(players), $"W grze bierze udział od {config.MinPlayers} do {config.MaxPlayers} graczy.");
            }

            if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            {
                throw new ArgumentException("Identyfikatory graczy muszą być unikalne.", nameof(players));
            }

            if (!HasEnoughPersonalGoals(personalGoals, players.Count))
            {
                throw new ArgumentException(
                    $"Talia celów osobistych ma {personalGoals.Count(g => g.IsLarge)} większych i {personalGoals.Count(g => g.IsSmall)} mniejszych kart, "
                    + $"a każdy z {players.Count} graczy potrzebuje jednej większej i jednej mniejszej (R12).",
                    nameof(personalGoals));
            }

            // Kolejność losowań jest stała, żeby ta sama losowość dawała tę samą partię.
            var order = players.ToList();
            random.Shuffle(order);
            var pool = TilePool.Create(config, players.Count, tileKinds, random);
            var shop = Shop.Create(config.Shop, pool);
            var activeGoalCards = DrawGoalCards(config, goalCards, random);
            var largeDeck = personalGoals.Where(g => g.IsLarge).ToList();
            var smallDeck = personalGoals.Where(g => g.IsSmall).ToList();
            random.Shuffle(largeDeck);
            random.Shuffle(smallDeck);

            var seated = order
                .Select((player, seat) => new PlayerState(
                    player.Id,
                    player.Name,
                    seat,
                    new Meadow(config.BoardRadius),
                    new[] { largeDeck[seat], smallDeck[seat] }))
                .ToArray();
            return new GameState(config, seated, pool, shop, activeGoalCards);
        }

        public static bool HasEnoughPersonalGoals(IEnumerable<PersonalGoalDefinition> personalGoals, int players)
        {
            var goals = personalGoals.ToList();
            return goals.Count(g => g.IsLarge) >= players && goals.Count(g => g.IsSmall) >= players;
        }

        public PlayerState? FindPlayer(string playerId) => _players.FirstOrDefault(p => p.PlayerId == playerId);

        public RuleViolation? CheckTurn(string playerId, TurnPlan plan) =>
            CheckActivePlayer(playerId) ?? TurnRules.Validate(_players[CurrentPlayerIndex].Meadow, Shop, plan, Config);

        public TurnOutcome PlayTurn(string playerId, TurnPlan plan)
        {
            RuleViolationException.ThrowIf(CheckActivePlayer(playerId));

            var player = _players[CurrentPlayerIndex];
            var outcome = TurnRules.Apply(player.Meadow, Shop, plan, Config);
            player.Meadow = outcome.Meadow.Clone();
            player.TurnsPlayed++;
            Shop = outcome.Shop.Clone();

            AdvanceTurn();
            if (!IsFinished)
            {
                Shop.RefillField(plan.FieldIndex, Pool);
            }

            StateVersion++;
            return outcome;
        }

        public RuleViolation? CheckSwap(string playerId, HexCoord freeInsectAt, int field) =>
            CheckActivePlayer(playerId)
            ?? TurnRules.CheckSwap(_players[CurrentPlayerIndex].Meadow, Shop, Pool, freeInsectAt, field, ShopSwapsUsedThisTurn, Config);

        public void SwapShopField(string playerId, HexCoord freeInsectAt, int field)
        {
            RuleViolationException.ThrowIf(CheckSwap(playerId, freeInsectAt, field));
            TurnRules.ApplySwap(_players[CurrentPlayerIndex].Meadow, Shop, Pool, freeInsectAt, field, ShopSwapsUsedThisTurn, Config);
            ShopSwapsUsedThisTurn++;
            StateVersion++;
        }

        private RuleViolation? CheckActivePlayer(string playerId)
        {
            if (IsFinished)
            {
                return new RuleViolation(RuleCodes.GameNotInProgress, "R28", $"Gra zakończyła się po {Config.Rounds} rundach.");
            }

            var current = _players[CurrentPlayerIndex];
            return current.PlayerId == playerId
                ? null
                : new RuleViolation(RuleCodes.NotYourTurn, "R27", $"Teraz jest tura gracza {current.Name}.");
        }

        private static List<GoalCardDefinition> DrawGoalCards(GameConfig config, IReadOnlyList<GoalCardDefinition> deck, IRandomSource random)
        {
            var drawn = new List<GoalCardDefinition>();
            foreach (FlowerColor color in Enum.GetValues(typeof(FlowerColor)))
            {
                var candidates = deck.Where(card => card.Target.Flower == color).ToList();
                drawn.AddRange(DrawCards(candidates, config.GoalCardsPerElement, $"kolor kwiatu {color}", random));
            }

            foreach (InsectType insect in Enum.GetValues(typeof(InsectType)))
            {
                var candidates = deck.Where(card => card.Target.Insect == insect).ToList();
                drawn.AddRange(DrawCards(candidates, config.GoalCardsPerElement, $"rodzaj owada {insect}", random));
            }

            return drawn;
        }

        private static List<GoalCardDefinition> DrawCards(List<GoalCardDefinition> candidates, int count, string element, IRandomSource random)
        {
            if (candidates.Count < count)
            {
                throw new ArgumentException(
                    $"Za mało kart celów dla elementu {element}: w talii {candidates.Count}, a losuje się {count} (R11).",
                    "goalCards");
            }

            var drawn = new List<GoalCardDefinition>();
            for (var i = 0; i < count; i++)
            {
                var index = random.Next(candidates.Count);
                drawn.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            return drawn;
        }

        private void AdvanceTurn()
        {
            ShopSwapsUsedThisTurn = 0;
            if (CurrentPlayerIndex < _players.Length - 1)
            {
                CurrentPlayerIndex++;
            }
            else if (Round < Config.Rounds)
            {
                CurrentPlayerIndex = 0;
                Round++;
            }
            else
            {
                IsFinished = true;
            }
        }
    }
}
