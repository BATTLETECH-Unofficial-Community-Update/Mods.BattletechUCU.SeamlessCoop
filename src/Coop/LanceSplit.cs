namespace Mods.BattletechUCU.Coop
{
    /// <summary>
    /// Who controls a lance slot in a co-op session: a seat, never a stored player id. Seat 1 is the host (Player 1);
    /// seats 2-4 are the other players in the order they first joined this session (UCU's roster order), so a seat
    /// stays the same player for the whole session even if they drop out and come back. Up to four players.
    /// </summary>
    public enum SlotOwner
    {
        /// <summary>The slot holds no Mech, so nobody controls it.</summary>
        None = 0,
        /// <summary>Player 1, the host.</summary>
        Host = 1,
        /// <summary>Player 2: the first other player to join.</summary>
        Guest = 2,
        Player3 = 3,
        Player4 = 4,
    }

    /// <summary>The party's seats: Player 1 the host, Players 2-4 the others (Seats). Who controls which lance slot is
    /// UCU's own OWNER popup.</summary>
    public static class LanceSplit
    {
        /// <summary>The most players in one session (UCU's own limit): the host and three others.</summary>
        public const int MaxPlayers = 4;

        /// <summary>Seat n (1-4) as a SlotOwner; anything else is None.</summary>
        public static SlotOwner Seat(int player) => player >= 1 && player <= MaxPlayers ? (SlotOwner)player : SlotOwner.None;
    }
}
