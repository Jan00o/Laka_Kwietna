using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using LakaKwietna.Contracts.Dto;

namespace LakaKwietna.Contracts
{
    public static class StateHasher
    {
        public static string Compute(GameSnapshotDto snapshot)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(CanonicalText(snapshot)));
                var hex = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                {
                    hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
        }

        public static string CanonicalText(GameSnapshotDto snapshot)
        {
            var text = new StringBuilder();
            text.Append("version=").Append(Number(snapshot.StateVersion))
                .Append(";round=").Append(Number(snapshot.Round))
                .Append(";current=").Append(snapshot.CurrentPlayerId ?? "-")
                .Append(";pool=").Append(Number(snapshot.TilePoolRemaining))
                .Append('\n');

            foreach (var player in snapshot.Players.OrderBy(p => p.SeatOrder))
            {
                text.Append("player=").Append(player.PlayerId).Append(':');
                foreach (var cell in player.Meadow.Where(c => c.Tile != null || c.Insect.HasValue).OrderBy(c => c.R).ThenBy(c => c.Q))
                {
                    text.Append(Number(cell.Q)).Append(',').Append(Number(cell.R)).Append(',')
                        .Append(Tile(cell.Tile)).Append(',').Append(cell.Insect?.ToString() ?? "-").Append(';');
                }

                text.Append('\n');
            }

            foreach (var field in snapshot.Shop.Fields.OrderBy(f => f.Index))
            {
                text.Append("field=").Append(Number(field.Index)).Append(':').Append(Tile(field.Tile)).Append(':');
                foreach (var slot in field.Slots.OrderBy(s => s.Index))
                {
                    text.Append(slot.Insect?.ToString() ?? "-").Append(',');
                }

                text.Append('\n');
            }

            return text.ToString();
        }

        private static string Tile(TileKindDto? tile) => tile == null ? "-" : tile.Color + "/" + tile.Symbol;

        private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
