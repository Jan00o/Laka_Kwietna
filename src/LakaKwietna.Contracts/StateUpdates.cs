using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Contracts.Dto;

namespace LakaKwietna.Contracts
{
    public enum StateUpdateResult
    {
        Applied,

        Duplicate,

        Gap,

        Inconsistent,
    }

    public static class StateUpdates
    {
        public static StateUpdateResult Apply(GameSnapshotDto state, TurnCompletedEventDto completed)
        {
            var order = CheckOrder(state, completed.StateVersion);
            if (order.HasValue)
            {
                return order.Value;
            }

            var meadow = MeadowOf(state, completed.PlayerId);
            if (meadow == null || !ReplaceField(state, completed.RefilledField))
            {
                return StateUpdateResult.Inconsistent;
            }

            foreach (var cell in completed.ChangedCells)
            {
                meadow.RemoveAll(c => c.Q == cell.Q && c.R == cell.R);
                if (cell.Tile != null || cell.Insect.HasValue)
                {
                    meadow.Add(cell);
                }
            }

            state.TilePoolRemaining = completed.TilePoolRemaining;
            state.Round = completed.Round;
            state.CurrentPlayerId = completed.NextPlayerId;
            state.StateVersion = completed.StateVersion;
            return Verify(state, completed.StateHash);
        }

        public static StateUpdateResult Apply(GameSnapshotDto state, ShopFieldSwappedEventDto swapped)
        {
            var order = CheckOrder(state, swapped.StateVersion);
            if (order.HasValue)
            {
                return order.Value;
            }

            var cell = MeadowOf(state, swapped.PlayerId)?
                .FirstOrDefault(c => c.Q == swapped.RemovedInsectAt.Q && c.R == swapped.RemovedInsectAt.R && c.Insect.HasValue);
            if (cell == null || !ReplaceField(state, swapped.Field))
            {
                return StateUpdateResult.Inconsistent;
            }

            cell.Insect = null;
            if (cell.Tile == null)
            {
                MeadowOf(state, swapped.PlayerId)!.Remove(cell);
            }

            state.TilePoolRemaining = swapped.TilePoolRemaining;
            state.StateVersion = swapped.StateVersion;
            return Verify(state, swapped.StateHash);
        }

        private static StateUpdateResult? CheckOrder(GameSnapshotDto state, long eventVersion)
        {
            if (eventVersion <= state.StateVersion)
            {
                return StateUpdateResult.Duplicate;
            }

            return eventVersion > state.StateVersion + 1 ? StateUpdateResult.Gap : (StateUpdateResult?)null;
        }

        private static List<MeadowCellDto>? MeadowOf(GameSnapshotDto state, string playerId) =>
            state.Players.FirstOrDefault(p => p.PlayerId == playerId)?.Meadow;

        private static bool ReplaceField(GameSnapshotDto state, ShopFieldDto field)
        {
            var index = state.Shop.Fields.FindIndex(f => f.Index == field.Index);
            if (index < 0)
            {
                return false;
            }

            state.Shop.Fields[index] = field;
            return true;
        }

        private static StateUpdateResult Verify(GameSnapshotDto state, string serverHash)
        {
            state.StateHash = StateHasher.Compute(state);
            return state.StateHash == serverHash ? StateUpdateResult.Applied : StateUpdateResult.Inconsistent;
        }
    }
}
