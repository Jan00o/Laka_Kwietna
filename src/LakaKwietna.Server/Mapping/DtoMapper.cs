using LakaKwietna.Contracts.Dto;
using LakaKwietna.Core.Domain;
using LakaKwietna.Core.Rules;
using LakaKwietna.Core.Scoring;

namespace LakaKwietna.Server.Mapping;

public static class DtoMapper
{
    public static HexCoordDto ToDto(HexCoord at) => new() { Q = at.Q, R = at.R };

    public static HexCoord ToCore(HexCoordDto at) => new(at.Q, at.R);

    public static TileKindDto? ToDto(TileKind? tile) =>
        tile is { } kind ? new TileKindDto { Color = kind.Color, Symbol = kind.Symbol } : null;

    public static MeadowCellDto ToDto(HexCoord at, Cell cell) =>
        new() { Q = at.Q, R = at.R, Tile = ToDto(cell.Tile), Insect = cell.Insect };

    public static List<MeadowCellDto> ToDto(Meadow meadow) =>
        meadow.Cells
            .OrderBy(c => c.Key.R).ThenBy(c => c.Key.Q)
            .Select(c => ToDto(c.Key, c.Value))
            .ToList();

    public static List<MeadowCellDto> ChangedCells(Meadow before, Meadow after) =>
        before.Cells.Keys.Union(after.Cells.Keys)
            .Where(at => !before[at].Equals(after[at]))
            .OrderBy(at => at.R).ThenBy(at => at.Q)
            .Select(at => ToDto(at, after[at]))
            .ToList();

    public static ShopFieldDto ToDto(Shop shop, int field) => new()
    {
        Index = field,
        Tile = ToDto(shop.Fields[field].Tile),
        Slots = shop.Fields[field].Slots
            .Select((insect, slot) => new ShopSlotDto { Index = slot, Insect = insect, Cost = shop.CostOf(field, slot) })
            .ToList(),
    };

    public static ShopDto ToDto(Shop shop) =>
        new() { Fields = Enumerable.Range(0, shop.FieldCount).Select(field => ToDto(shop, field)).ToList() };

    public static TurnPlan? ToCore(TurnSubmissionDto? turn)
    {
        if (turn?.FlowerAt is null)
        {
            return null;
        }

        var insects = (turn.Insects ?? [])
            .Select(i => new InsectPlacement(i.SlotIndex, i.Target is null ? null : ToCore(i.Target)))
            .ToList();
        var displaced = turn.DisplacedInsectTo is null ? (HexCoord?)null : ToCore(turn.DisplacedInsectTo);
        return new TurnPlan(turn.FieldIndex, ToCore(turn.FlowerAt), displaced, insects);
    }

    public static GameResultDto ToDto(GameResult result) => new()
    {
        Scores = result.Players.Select(ToDto).ToList(),
        WinnerIds = result.WinnerIds.ToList(),
    };

    public static PlayerScoreDto ToDto(PlayerResult player) => new()
    {
        PlayerId = player.Player.PlayerId,
        Name = player.Player.Name,
        Rank = player.Rank,
        Total = player.Score.Total,
        PollinationPoints = player.Score.PollinationPoints,
        GoalCards = player.Score.GoalCards
            .Select(c => new GoalCardScoreDto { CardId = c.Card.Id, Measured = c.Measured, Points = c.Points })
            .ToList(),
        PersonalGoals = player.Score.PersonalGoals
            .Select(g => new PersonalGoalScoreDto { Goal = g.Goal, Outcome = g.Outcome, Points = g.Points })
            .ToList(),
    };
}
