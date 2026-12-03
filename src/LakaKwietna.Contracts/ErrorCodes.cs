using LakaKwietna.Core.Rules;

namespace LakaKwietna.Contracts
{
    public static class ErrorCodes
    {
        // Sesje i lobby
        public const string GameNotFound = "game_not_found";
        public const string GameFull = "game_full";
        public const string GameAlreadyStarted = "game_already_started";
        public const string NotHost = "not_host";
        public const string NotEnoughPlayers = "not_enough_players";
        public const string InvalidPlayerName = "invalid_player_name";
        public const string InvalidPlayerToken = "invalid_player_token";

        public const string InvalidMaxPlayers = "invalid_max_players";

        public const string ServerFull = "server_full";

        public const string NotEnoughPersonalGoals = "not_enough_personal_goals";

        public const string ConnectionReplaced = "connection_replaced";

        public const string InvalidRequest = "invalid_request";

        // Kolejność i synchronizacja
        public const string NotYourTurn = RuleCodes.NotYourTurn;
        public const string GameNotInProgress = RuleCodes.GameNotInProgress;
        public const string StaleState = "stale_state";

        // Wymiana pola sklepu
        public const string SwapLimitReached = RuleCodes.SwapLimitReached;
        public const string NoFreeInsectAtPosition = RuleCodes.NoFreeInsectAtPosition;
        public const string TilePoolEmpty = RuleCodes.TilePoolEmpty;

        // Położenie kafelka
        public const string InvalidShopField = RuleCodes.InvalidShopField;
        public const string PositionOutsideBoard = RuleCodes.PositionOutsideBoard;
        public const string FieldOccupiedByFlower = RuleCodes.FieldOccupiedByFlower;
        public const string FlowerNotAdjacent = RuleCodes.FlowerNotAdjacent;
        public const string DisplacementRequired = RuleCodes.DisplacementRequired;
        public const string InvalidDisplacementTarget = RuleCodes.InvalidDisplacementTarget;

        // Owady
        public const string InvalidInsectSlot = RuleCodes.InvalidInsectSlot;
        public const string InsectNotAffordable = RuleCodes.InsectNotAffordable;
        public const string InvalidInsectPosition = RuleCodes.InvalidInsectPosition;
        public const string PollinationSymbolMismatch = RuleCodes.PollinationSymbolMismatch;
        public const string PollinationLimitExceeded = RuleCodes.PollinationLimitExceeded;
    }
}
