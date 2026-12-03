namespace LakaKwietna.Core.Rules
{
    public static class RuleCodes
    {
        // Łąka
        public const string PositionOutsideBoard = "position_outside_board";
        public const string FieldOccupiedByFlower = "field_occupied_by_flower";
        public const string FlowerNotAdjacent = "flower_not_adjacent";
        public const string DisplacementRequired = "displacement_required";
        public const string InvalidDisplacementTarget = "invalid_displacement_target";
        public const string InvalidInsectPosition = "invalid_insect_position";
        public const string PollinationSymbolMismatch = "pollination_symbol_mismatch";
        public const string NoFreeInsectAtPosition = "no_free_insect_at_position";

        // Sklep
        public const string InvalidShopField = "invalid_shop_field";
        public const string InvalidInsectSlot = "invalid_insect_slot";
        public const string InsectNotAffordable = "insect_not_affordable";
        public const string TilePoolEmpty = "tile_pool_empty";

        // Tura
        public const string PollinationLimitExceeded = "pollination_limit_exceeded";
        public const string SwapLimitReached = "swap_limit_reached";

        // Przebieg partii
        public const string NotYourTurn = "not_your_turn";
        public const string GameNotInProgress = "game_not_in_progress";
    }
}
