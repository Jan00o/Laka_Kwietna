using System;
using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Content
{
    public static class ContentValidator
    {
        // Kierunki sąsiedztwa w układzie osiowym, potrzebne do sprawdzenia spójności kształtów celów osobistych.
        private static readonly (int Q, int R)[] NeighborOffsets =
        {
            (1, 0), (1, -1), (0, -1), (-1, 0), (-1, 1), (0, 1),
        };

        public static IReadOnlyList<string> Validate(GameContent content)
        {
            var errors = new List<string>();
            ValidateConfig(content.Config, errors);
            ValidateTileKinds(content.TileKinds, errors);
            ValidateGoalCards(content.GoalCards, content.Config, errors);
            ValidatePersonalGoals(content.PersonalGoals, content.Config, errors);
            return errors;
        }

        private static void ValidateConfig(GameConfig config, List<string> errors)
        {
            if (config.Rounds < 1)
            {
                errors.Add("Liczba rund musi być dodatnia.");
            }

            if (config.MinPlayers < 1 || config.MinPlayers > config.MaxPlayers)
            {
                errors.Add($"Niepoprawny zakres liczby graczy: {config.MinPlayers}–{config.MaxPlayers}.");
            }

            if (config.BoardRadius < config.Rounds)
            {
                errors.Add("Promień łąki musi pozwalać ułożyć ciąg wszystkich kafelków gracza od środka planszy.");
            }

            if (config.MaxPollinationsPerTurn < 0 || config.ShopSwapsPerTurn < 0)
            {
                errors.Add("Limity w konfiguracji nie mogą być ujemne.");
            }

            if (config.TilePool.SurplusFactor < 1.0)
            {
                errors.Add("Pula kafelków nie może być mniejsza niż liczba kafelków zużywanych w partii.");
            }

            var shop = config.Shop;

            // Owad na miejscu j pochodzi z symbolu kafelka w polu j, więc liczba miejsc musi równać się liczbie pól.
            if (shop.FieldCount < 1 || shop.SlotsPerField != shop.FieldCount)
            {
                errors.Add("Sklep musi mieć tyle miejsc na owady w polu, ile jest pól.");
            }

            if (shop.InsectCosts.Count != shop.FieldCount
                || shop.InsectCosts.Any(row => row.Count != shop.SlotsPerField))
            {
                errors.Add($"Tabela kosztów owadów musi mieć wymiar {shop.FieldCount}×{shop.SlotsPerField}.");
            }
            else if (shop.InsectCosts.SelectMany(row => row).Any(cost => cost < 1))
            {
                errors.Add("Koszt zwabienia owada musi wynosić co najmniej 1.");
            }
        }

        private static void ValidateTileKinds(List<TileKindDefinition> tileKinds, List<string> errors)
        {
            AddDuplicateIdErrors(tileKinds.Select(t => t.Id), "rodzaju kafelka", errors);

            var defined = tileKinds.Select(t => t.ToTileKind()).ToList();
            foreach (var kind in TileKind.All)
            {
                var count = defined.Count(d => d == kind);
                if (count != 1)
                {
                    errors.Add($"Rodzaj kafelka {kind} musi wystąpić dokładnie raz (jest {count}).");
                }
            }
        }

        private static void ValidateGoalCards(List<GoalCardDefinition> cards, GameConfig config, List<string> errors)
        {
            AddDuplicateIdErrors(cards.Select(c => c.Id), "karty celu", errors);

            // R11: na partię losuje się po GoalCardsPerElement kart dla każdego koloru kwiatu i rodzaju owada,
            // więc talia musi mieć co najmniej tyle kart dla każdego z nich.
            if (config.GoalCardsPerElement < 1)
            {
                errors.Add("Liczba kart celów losowanych na element musi wynosić co najmniej 1.");
            }
            else
            {
                foreach (var color in (FlowerColor[])Enum.GetValues(typeof(FlowerColor)))
                {
                    AddMissingCardsError(cards.Count(c => c.Target.Flower == color), $"kolor kwiatu {color}", config, errors);
                }

                foreach (var insect in (InsectType[])Enum.GetValues(typeof(InsectType)))
                {
                    AddMissingCardsError(cards.Count(c => c.Target.Insect == insect), $"rodzaj owada {insect}", config, errors);
                }
            }

            foreach (var card in cards)
            {
                var label = $"Karta celu \"{card.Id}\"";

                if (card.Target.Flower.HasValue == card.Target.Insect.HasValue)
                {
                    errors.Add($"{label}: element musi być kolorem kwiatu albo rodzajem owada.");
                }

                var needsCount = card.Pattern.Type == GoalPatternType.NeighborsAtLeast;
                if (needsCount && (!card.Pattern.Count.HasValue || card.Pattern.Count.Value < 1))
                {
                    errors.Add($"{label}: wzór neighborsAtLeast wymaga dodatniego parametru count.");
                }
                else if (!needsCount && card.Pattern.Count.HasValue)
                {
                    errors.Add($"{label}: wzór {card.Pattern.Type} nie przyjmuje parametru count.");
                }

                ValidateScoring(card.Scoring, label, errors);
            }
        }

        private static void AddMissingCardsError(int count, string element, GameConfig config, List<string> errors)
        {
            if (count < config.GoalCardsPerElement)
            {
                errors.Add($"Za mało kart celów dla elementu {element}: w talii {count}, a na partię losowanych jest {config.GoalCardsPerElement}.");
            }
        }

        private static void ValidateScoring(List<ScoreBracket> scoring, string label, List<string> errors)
        {
            if (scoring.Count == 0)
            {
                errors.Add($"{label}: brak tabeli punktów.");
                return;
            }

            for (var i = 0; i < scoring.Count; i++)
            {
                var bracket = scoring[i];
                var isLast = i == scoring.Count - 1;

                if (bracket.Min < 0 || bracket.Points < 0)
                {
                    errors.Add($"{label}: przedział {i + 1} ma ujemne wartości.");
                }

                if (bracket.Max.HasValue && bracket.Max.Value < bracket.Min)
                {
                    errors.Add($"{label}: przedział {i + 1} ma górną granicę mniejszą niż dolną.");
                }

                if (!bracket.Max.HasValue && !isLast)
                {
                    errors.Add($"{label}: tylko ostatni przedział może być otwarty.");
                }

                if (i > 0)
                {
                    var previous = scoring[i - 1];
                    if (previous.Max.HasValue && bracket.Min <= previous.Max.Value)
                    {
                        errors.Add($"{label}: przedziały {i} i {i + 1} nachodzą na siebie.");
                    }

                    if (bracket.Points < previous.Points)
                    {
                        errors.Add($"{label}: punkty w przedziale {i + 1} są mniejsze niż w poprzednim.");
                    }
                }
            }
        }

        private static void ValidatePersonalGoals(List<PersonalGoalDefinition> goals, GameConfig config, List<string> errors)
        {
            AddDuplicateIdErrors(goals.Select(g => g.Id), "celu osobistego", errors);

            // Każdy gracz dostaje jedną większą i jedną mniejszą kartę (R12).
            if (goals.Count(g => g.IsLarge) < config.MaxPlayers || goals.Count(g => g.IsSmall) < config.MaxPlayers)
            {
                errors.Add($"Talia celów osobistych musi mieć co najmniej {config.MaxPlayers} większych i {config.MaxPlayers} mniejszych kart.");
            }

            foreach (var goal in goals)
            {
                var label = $"Cel osobisty \"{goal.Id}\"";

                if (!goal.IsSmall && !goal.IsLarge)
                {
                    errors.Add($"{label}: kształt musi mieć {PersonalGoalDefinition.SmallCellCount} pola (mniejsza karta) "
                        + $"albo {PersonalGoalDefinition.LargeCellCount} pola (większa karta).");
                }

                if (goal.Cells.Any(c => !c.Insect.HasValue && !c.Flower.HasValue))
                {
                    errors.Add($"{label}: każde pole kształtu musi wymagać owada lub kwiatu.");
                }

                var coords = goal.Cells.Select(c => (c.Q, c.R)).ToList();
                if (coords.Distinct().Count() != coords.Count)
                {
                    errors.Add($"{label}: kształt ma powtórzone pola.");
                }
                else if (coords.Count > 0 && !IsConnected(coords))
                {
                    errors.Add($"{label}: kształt musi być spójny.");
                }

                if (goal.PointsMissingOne < 0 || goal.PointsFull <= goal.PointsMissingOne)
                {
                    errors.Add($"{label}: punkty za pełny kształt muszą być większe niż za kształt bez jednego pola.");
                }
            }
        }

        private static bool IsConnected(List<(int Q, int R)> cells)
        {
            var remaining = new HashSet<(int Q, int R)>(cells);
            var queue = new Queue<(int Q, int R)>();
            queue.Enqueue(cells[0]);
            remaining.Remove(cells[0]);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var (dq, dr) in NeighborOffsets)
                {
                    var neighbor = (current.Q + dq, current.R + dr);
                    if (remaining.Remove(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return remaining.Count == 0;
        }

        private static void AddDuplicateIdErrors(IEnumerable<string> ids, string kind, List<string> errors)
        {
            foreach (var group in ids.GroupBy(id => id))
            {
                if (string.IsNullOrWhiteSpace(group.Key))
                {
                    errors.Add($"Pusty identyfikator {kind}.");
                }
                else if (group.Count() > 1)
                {
                    errors.Add($"Powtórzony identyfikator {kind}: \"{group.Key}\".");
                }
            }
        }
    }
}
