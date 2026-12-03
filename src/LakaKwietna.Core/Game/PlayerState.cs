using System.Collections.Generic;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;

namespace LakaKwietna.Core.Game
{
    public sealed class PlayerInfo
    {
        public PlayerInfo(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }

        public string Name { get; }
    }

    public sealed class PlayerState
    {
        internal PlayerState(string playerId, string name, int seatOrder, Meadow meadow, IReadOnlyList<PersonalGoalDefinition> personalGoals)
        {
            PlayerId = playerId;
            Name = name;
            SeatOrder = seatOrder;
            Meadow = meadow;
            PersonalGoals = personalGoals;
        }

        public string PlayerId { get; }

        public string Name { get; }

        public int SeatOrder { get; }

        public Meadow Meadow { get; internal set; }

        public IReadOnlyList<PersonalGoalDefinition> PersonalGoals { get; }

        public int TurnsPlayed { get; internal set; }
    }
}
