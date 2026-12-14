using System;
using System.Collections.Generic;
using System.Linq;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop
{
    /// <summary>
    /// Everything the patches decide, as plain functions with no game types, so tests/ can check it without the game.
    /// The patches only read UCU's state, call these, and write the result back.
    /// </summary>
    public static class CoopRules
    {

        /// <summary>PLAYERS when nobody else is here.</summary>
        public const string NobodyHereYet = "Nobody else is here. STEAM INVITE asks a friend in.";

        // ---- the waiting room (owner, 2026-12-12: "setup a party under the PLAYERS menu on the main screen by inviting
        // people via steam or direct address"). UCU can host only with a save loaded, so at the main menu friends who
        // accepted wait in the host's Steam lobby and join when the host loads a save.

        /// <summary>The friends waiting in the host's Steam lobby: every member but the host and anyone already
        /// connected, by Steam id, in lobby order, at most max (a lance has room for three friends).</summary>
        public static List<KeyValuePair<ulong, string>> WaitingFriends(IEnumerable<KeyValuePair<ulong, string>> members, ulong self, ICollection<ulong> connected, int max = 3)
        {
            var friends = new List<KeyValuePair<ulong, string>>();
            var seen = new HashSet<ulong>();
            foreach (var m in members ?? Enumerable.Empty<KeyValuePair<ulong, string>>())
            {
                if (m.Key == 0 || m.Key == self || (connected != null && connected.Contains(m.Key)) || !seen.Add(m.Key)) continue;
                friends.Add(new KeyValuePair<ulong, string>(m.Key, string.IsNullOrEmpty(m.Value) ? m.Key.ToString() : m.Value));
                if (friends.Count >= max) break;
            }
            return friends;
        }

        /// <summary>The Steam id in a join request's address ("steam:&lt;id&gt;", a Steam P2P join), or 0 (an IP address).</summary>
        public static ulong SteamIdOfAddress(string address) =>
            address != null && address.StartsWith("steam:", StringComparison.Ordinal) && ulong.TryParse(address.Substring(6), out ulong id) ? id : 0;

        // ---- grants in PLAYERS (Sam, 2026-12-14: grants set before a friend joins, not only in a loaded save). The bits
        // and their order are UCU's CampaignPermission and CampaignPlayerRow.Columns; Full Control sets every box, and
        // taking it off leaves the others, as in UCU's MULTIPLAYER panel.
        public static readonly int[] GrantBits = { 1 << 0, 1 << 1, 1 << 2, 1 << 3, 1 << 4, 1 << 5, 1 << 8, 1 << 6 };
        public static readonly string[] GrantNames = { "MECH BAY", "STARMAP", "STORE", "ENGINEERING", "MECHWARRIORS", "CONTRACTS", "EVENTS", "FULL CONTROL" };
        public const int FullControlBit = 1 << 6;

        public static int ToggleGrant(int flags, int bit, bool on)
        {
            if (bit == FullControlBit && on) return GrantBits.Aggregate(flags, (all, b) => all | b);
            return on ? flags | bit : flags & ~bit;
        }

        public static bool GrantShownOn(int flags, int bit) => (flags & bit) != 0 || (flags & FullControlBit) != 0;

        public static string WaitingFriendLine(string name) => name + " · waiting, joins when you load a save";

        public static string GuestWaitingLine(string host) => "Waiting for " + (string.IsNullOrEmpty(host) ? "the host" : host) + " to load a save";

        public static string RejoiningLine(string name) => name + " · joining: comes in when a Mech's turn ends"; // MOD7-T57: say what it waits on

        public static string RejoiningText(string name) => name + " is rejoining: finish this Mech's turn and they come in.";

        public const int MinLanceSlots = 4;

        /// <summary>The session size to host with: the MaxPlayers setting kept to 2-4 (UCU allows at most 4).</summary>
        public static int SessionSize(int setting) => Math.Max(2, Math.Min(LanceSplit.MaxPlayers, setting));

        /// <summary>
        /// The player id in each seat for the lance split (index 0 = seat 1, the host, always ""): the connected
        /// players in the seats the seat book gives them (it remembers each player's seat for the whole session).
        /// Alone with Impersonate Player: the pretend players in seats 2-4. A 5th player has no seat (they spectate).
        /// </summary>
        public static string[] SplitSeats(SeatBook book, IList<string> connectedInOrder, bool impersonate, IList<string> simulatedIds)
        {
            int connected = connectedInOrder == null ? 0 : connectedInOrder.Count(id => !string.IsNullOrEmpty(id));
            if (connected == 0)
            {
                var seats = new string[LanceSplit.MaxPlayers];
                seats[0] = "";
                if (impersonate && simulatedIds != null)
                    for (int i = 0; i < simulatedIds.Count && i + 1 < seats.Length; i++) seats[i + 1] = simulatedIds[i];
                return seats;
            }
            return (book ?? new SeatBook()).Seat(connectedInOrder);
        }

        /// <summary>The seat (Host, Guest, Player3, Player4) a player id sits in, from SplitSeats; None if no seat.</summary>
        public static SlotOwner SeatOf(string[] seats, string playerId, string hostId)
        {
            if (string.IsNullOrEmpty(playerId)) return SlotOwner.None;
            if (playerId == hostId || playerId == "") return SlotOwner.Host;
            for (int i = 1; seats != null && i < seats.Length; i++) if (seats[i] == playerId) return LanceSplit.Seat(i + 1);
            return SlotOwner.None;
        }

        /// <summary>
        /// Who sits in seats 2-4 (Players 2-4), kept for the whole co-op session so a player who drops out and comes
        /// back (or who follows the host through a load, a mission or the main menu) keeps their seat, colour and
        /// Mechs. A new player gets the lowest seat nobody connected holds, preferring one nobody has held.
        /// Memory only: nothing is saved.
        /// </summary>
        public sealed class SeatBook
        {
            readonly Dictionary<string, int> _seats = new Dictionary<string, int>(StringComparer.Ordinal);
            readonly object _lock = new object();

            /// <summary>The remembered seat (2-4) of a player, 0 if none.</summary>
            public int SeatOf(string id)
            {
                lock (_lock) return id != null && _seats.TryGetValue(id, out int s) ? s : 0;
            }

            public Dictionary<string, int> All()
            {
                lock (_lock) return new Dictionary<string, int>(_seats, StringComparer.Ordinal);
            }

            /// <summary>Guest side: the host's seat book.</summary>
            public void Replace(IDictionary<string, int> seats)
            {
                lock (_lock)
                {
                    _seats.Clear();
                    if (seats != null) foreach (var kv in seats) if (!string.IsNullOrEmpty(kv.Key) && kv.Value >= 2 && kv.Value <= LanceSplit.MaxPlayers) _seats[kv.Key] = kv.Value;
                }
            }

            public void Clear() { lock (_lock) _seats.Clear(); }

            /// <summary>
            /// The host puts a player in seat 2-4 (PLAYERS, the players icon). Whoever is connected in that seat swaps into the
            /// mover's old seat; someone remembered there who isn't connected is forgotten (they get a free seat when
            /// they come back). Returns whether anything changed. Seats own the Mechs, so the mover takes that seat's.
            /// </summary>
            public bool Move(string id, int seat, ICollection<string> connected)
            {
                if (string.IsNullOrEmpty(id) || seat < 2 || seat > LanceSplit.MaxPlayers) return false;
                lock (_lock)
                {
                    int from = _seats.TryGetValue(id, out int f) ? f : 0;
                    if (from == seat) return false;
                    foreach (string other in _seats.Where(kv => kv.Value == seat && kv.Key != id).Select(kv => kv.Key).ToList())
                    {
                        if (from >= 2 && connected != null && connected.Contains(other)) _seats[other] = from;
                        else _seats.Remove(other);
                    }
                    _seats[id] = seat;
                    return true;
                }
            }

            /// <summary>
            /// Seats the connected players (in connection order) and remembers them: index 0 is the host (""),
            /// index n-1 the player id in seat n, null for an empty seat. Players with no seat left are not seated.
            /// </summary>
            public string[] Seat(IList<string> connectedInOrder)
            {
                var seats = new string[LanceSplit.MaxPlayers];
                seats[0] = "";
                if (connectedInOrder == null) return seats;
                var ids = connectedInOrder.Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToList();
                lock (_lock)
                {
                    var unseated = new List<string>();
                    foreach (string id in ids)
                        if (_seats.TryGetValue(id, out int s) && seats[s - 1] == null) seats[s - 1] = id;
                        else unseated.Add(id);
                    foreach (string id in unseated)
                    {
                        int free = -1;
                        for (int i = 1; i < seats.Length && free < 0; i++) if (seats[i] == null && !_seats.ContainsValue(i + 1)) free = i;
                        for (int i = 1; i < seats.Length && free < 0; i++) if (seats[i] == null) free = i; // a seat held by someone gone
                        if (free < 0) { _seats.Remove(id); continue; }
                        foreach (string gone in _seats.Where(kv => kv.Value == free + 1).Select(kv => kv.Key).ToList()) _seats.Remove(gone);
                        seats[free] = id;
                        _seats[id] = free + 1;
                    }
                }
                return seats;
            }
        }

        /// <summary>The seat book for the guests: "ccoop|seats|v1|id:2,id:3" (ids with ':', ',' or '|' are skipped).</summary>
        public static string EncodeSeats(IDictionary<string, int> seats) =>
            SyncPrefix + "seats|v1|" + string.Join(",", (seats ?? new Dictionary<string, int>())
                .Where(c => !string.IsNullOrEmpty(c.Key) && c.Key.IndexOfAny(new[] { ':', ',', '|' }) < 0 && c.Value >= 2 && c.Value <= LanceSplit.MaxPlayers)
                .OrderBy(c => c.Value)
                .Select(c => c.Key + ":" + c.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray());

        /// <summary>The seats in a seats message, or null if it isn't one. Bad entries are skipped.</summary>
        public static Dictionary<string, int> DecodeSeats(string payload)
        {
            const string head = SyncPrefix + "seats|v1|";
            if (payload == null || !payload.StartsWith(head, StringComparison.Ordinal)) return null;
            var result = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string entry in payload.Substring(head.Length).Split(','))
            {
                int colon = entry.LastIndexOf(':');
                if (colon <= 0 || !int.TryParse(entry.Substring(colon + 1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int s)) continue;
                if (s < 2 || s > LanceSplit.MaxPlayers) continue;
                result[entry.Substring(0, colon)] = s;
            }
            return result;
        }

        /// <summary>
        /// Guest: whether the host's campaign snapshot is for another campaign than the one this game has loaded (the
        /// host loaded a different save, or went from Campaign to Career): then it must be loaded fresh, not applied
        /// on top. Unknown ids (empty) are never "other".
        /// </summary>
        public static bool IsOtherCampaign(string loadedInstance, bool loadedCareer, string snapshotInstance, bool snapshotCareer)
        {
            if (string.IsNullOrEmpty(loadedInstance) || string.IsNullOrEmpty(snapshotInstance)) return false;
            return !string.Equals(loadedInstance, snapshotInstance, StringComparison.Ordinal) || loadedCareer != snapshotCareer;
        }

        /// <summary>
        /// Loading a battle save: UCU reopens co-op only if the campaign's co-op record is for this contract and this
        /// host. Otherwise (a single-player battle save, a different battle, or a save the guest made) the mod writes
        /// one, so any battle save opens a co-op session.
        /// </summary>
        public static bool NeedsCoopRecord(string recordContract, string recordHost, string contract, string hostId) =>
            !string.Equals(recordContract, contract, StringComparison.Ordinal) || !string.Equals(recordHost, hostId, StringComparison.Ordinal);

        /// <summary>The launch owners written for a battle save that had no co-op record: the host has every Mech until Player 2 joins.</summary>
        public static List<string> HostOwnsAll(string hostId, int slotCount)
        {
            var owners = new List<string>();
            for (int i = 0; i < Math.Max(MinLanceSlots, slotCount); i++) owners.Add(hostId);
            return owners;
        }

        /// <summary>
        /// Whether a player connecting during a hosted or loaded co-op battle may join it: never the host or a banned player;
        /// someone already in the battle always may (a rejoin); anyone else while there are fewer than three others.
        /// </summary>
        public static bool CanJoinBattle(string playerId, string hostId, bool banned, bool alreadyInBattle, int connectedGuests)
        {
            if (string.IsNullOrEmpty(playerId) || banned || string.Equals(playerId, hostId, StringComparison.Ordinal)) return false;
            return alreadyInBattle || connectedGuests < LanceSplit.MaxPlayers - 1;
        }


        /// <summary>
        /// The player colours (owner, 2026-12-11): one palette in the style of the first two, bright and the same strength
        /// (each channel 40, 9F or FF). P1 starts sky blue, P2 orange (the LOG's), P3 purple, P4 green (the first four; owner, 2026-12-12, MOD7-T60: red reads as damage); each seat may pick
        /// another from the palette in PLAYERS, never one another seat has (SeatColour, NextColour).
        /// </summary>
        public static readonly string[] ColourNames = { "Blue", "Orange", "Purple", "Green", "Yellow", "Cyan", "Red", "Magenta", "Lime", "Pink" };
        public static readonly string[] ColourHex = { "409FFF", "FF9F40", "9F40FF", "40FF40", "FFFF40", "40FFFF", "FF4040", "FF40FF", "9FFF40", "FF409F" };

        /// <summary>The key a seat's picked colour is kept under (and sent to the guests by): "P1".."P4".</summary>
        public static string SeatColourKey(int seat) => "P" + seat;

        /// <summary>A seat's colour: the one picked for it, else its default (P1 blue, P2 orange, P3 purple, P4 green).</summary>
        public static int SeatColour(IDictionary<string, int> picked, int seat) =>
            picked != null && picked.TryGetValue(SeatColourKey(seat), out int c) && c >= 0 && c < ColourHex.Length ? c : DefaultColour(seat - 1);

        /// <summary>The colours the other seats (1-4, not `seat`) have now.</summary>
        public static HashSet<int> OtherSeatColours(IDictionary<string, int> picked, int seat) =>
            new HashSet<int>(Enumerable.Range(1, LanceSplit.MaxPlayers).Where(s => s != seat).Select(s => SeatColour(picked, s)));

        /// <summary>The colour a player starts with: their place in the player list (host first).</summary>
        public static int DefaultColour(int playerIndex) => ((playerIndex % ColourHex.Length) + ColourHex.Length) % ColourHex.Length;

        /// <summary>A colour as red, green, blue (0-1) for the portrait border.</summary>
        public static float[] Rgb(int colour)
        {
            string h = ColourHex[DefaultColour(colour)];
            return new[] { 0, 2, 4 }.Select(i => Convert.ToInt32(h.Substring(i, 2), 16) / 255f).ToArray();
        }

        /// <summary>Popup text reads left-aligned (the game's popups centre everything).</summary>
        public static string LeftAligned(string body) => "<align=left>" + (body ?? "") + "</align>";

        // ---- The COOP menu's look: one heading colour, grey help text, rows laid out in columns (TextMeshPro tags). ----

        public const string MutedColour = "9AA4AD";

        /// <summary>Secondary text (help lines, notes): grey.</summary>
        public static string Muted(string text) => "<color=#" + MutedColour + ">" + text + "</color>";

        /// <summary>The corner player list: only in a co-op session with someone else there (or the impersonated Player 2),
        /// on the ship or in battle (not at the main menu or while loading).</summary>
        /// <remarks>Owner, 2026-12-11: the PARTY panel is always there, like the battle log: alone, at the main menu and in
        /// every session, so the seats, Steam ids and Mechs can always be seen. Only a loading screen hides it.
        /// inSession, inGame and players are kept for callers.</remarks>
        public static bool ShowPlayersOverlay(bool enabled, bool inSession, bool inGame, bool loading, int players) =>
            enabled && !loading;

        /// <summary>One seat of the PARTY panel: who sits there, their Steam id, and the Mechs they pilot.</summary>
        public sealed class PartySeat
        {
            /// <summary>1-4: P1 is the host.</summary>
            public int Seat;
            /// <summary>The seat's colour, an index into ColourHex.</summary>
            public int Colour;
            /// <summary>Null: an open seat.</summary>
            public string Name, SteamId;
            public bool Host, You, Away, Pretend;
            /// <summary>The Mechs they pilot, each "Mech" or "Mech (MechWarrior)".</summary>
            public IList<string> Mechs;
        }

        /// <summary>
        /// The PARTY panel (owner, 2026-12-11): always P1-P4 in order, each in its seat's colour (the badge and the "P1"),
        /// then the player's name, host/you/away, and their Steam id; under them one line per Mech they pilot, or
        /// "spectating"; an open seat says so. Rows are (colour, text): colour -1 is a line with no badge.
        /// </summary>
        /// <summary>A seat's first line in PLAYERS: "P2   Name (host, you)   Steam id", or "P3   open seat".</summary>
        public static string PartyHeader(PartySeat s)
        {
            int colour = DefaultColour(s.Colour);
            string label = "<color=#" + ColourHex[colour] + "><b>P" + s.Seat + "</b></color>";
            if (s.Name == null) return label + "   open seat";
            var tags = new List<string>();
            if (s.Host) tags.Add("host");
            if (s.You) tags.Add("you");
            if (s.Pretend) tags.Add("pretend");
            if (s.Away) tags.Add("away");
            string steam = s.Pretend ? "" : "   Steam " + (string.IsNullOrEmpty(s.SteamId) ? "unknown" : s.SteamId);
            return label + "   " + s.Name + (tags.Count > 0 ? " (" + string.Join(", ", tags.ToArray()) + ")" : "") + steam;
        }

        /// <summary>Sorts a player's Mech keys by a display order: those in it by their place, the rest after, as they came.</summary>
        public static List<string> InOrder(IList<string> keys, IList<string> order)
        {
            var list = (keys ?? new List<string>()).ToList();
            return list.Select((k, i) => (k, i)).OrderBy(p => { int at = order == null ? -1 : order.IndexOf(p.k); return at < 0 ? int.MaxValue : at; })
                       .ThenBy(p => p.i).Select(p => p.k).ToList();
        }

        /// <summary>
        /// A player's colour badge (owner, 2026-12-10): a perfect square as wide as the letter M in the text beside it, in
        /// whole pixels, with a 1 px white border, then a gap of half an M before the text. It takes its own space, so it
        /// never overlaps the text or anything else. <paramref name="mWidth"/> is the M's width in pixels.
        /// </summary>
        public static int BadgeSide(float mWidth) => Math.Max(6, (int)Math.Round(mWidth));

        /// <summary>The space after a badge, before its text: half an M, at least 3 px.</summary>
        public static int BadgeGap(float mWidth) => Math.Max(3, (int)Math.Round(mWidth * 0.5f));

        /// <summary>A player in the session, as the Cooperative menu lists them.</summary>
        public sealed class SessionPlayer
        {
            public string Id, Name;
            public bool Host;
            /// <summary>Player number 1-4 (1 = host), 0 = no seat (spectates).</summary>
            public int Seat;
            public override string ToString() => Name + (Host ? " (host)" : "") + " [" + Id + "]";
        }

        /// <summary>A row of UCU's roster (CampaignRosterEntry): who has been in the session, and whether they're connected now.</summary>
        public sealed class RosterRow
        {
            public string Id, Handle;
            public bool Connected;
            public RosterRow(string id, string handle, bool connected) { Id = id; Handle = handle; Connected = connected; }
        }

        /// <summary>
        /// The players to list: the host first, then everyone connected now, in roster order, each once.
        /// UCU's roster never includes the host (CampaignSessionHost.GetRoster skips them), and also keeps players who
        /// were here before and left (not connected): those aren't listed.
        /// Host side: hostId/hostName are you. Guest side: you're in the roster; hostId may be unknown (null), then
        /// "HOST" stands in. Solo test (simulatedId set) with nobody connected: the simulated Player 2 is listed.
        /// </summary>
        public static List<SessionPlayer> SessionPlayers(string hostId, string hostName, IEnumerable<RosterRow> roster,
            string simulatedId = null, string simulatedName = null) =>
            SessionPlayers(hostId, hostName, roster, string.IsNullOrEmpty(simulatedId) ? null : new[] { (simulatedId, simulatedName) });

        /// <summary>As above, with any number of pretend players (Impersonate Player: Players 2-4), listed only when nobody is connected.</summary>
        public static List<SessionPlayer> SessionPlayers(string hostId, string hostName, IEnumerable<RosterRow> roster, IList<(string id, string name)> simulated)
        {
            var list = new List<SessionPlayer> { new SessionPlayer { Id = string.IsNullOrEmpty(hostId) ? "HOST" : hostId, Name = string.IsNullOrEmpty(hostName) ? "Host" : hostName, Host = true } };
            if (roster != null)
                foreach (RosterRow r in roster)
                    if (r != null && r.Connected && !string.IsNullOrEmpty(r.Id) && list.All(p => p.Id != r.Id))
                        list.Add(new SessionPlayer { Id = r.Id, Name = string.IsNullOrEmpty(r.Handle) ? r.Id : r.Handle });
            if (list.Count == 1 && simulated != null)
                foreach (var (id, name) in simulated)
                    if (!string.IsNullOrEmpty(id)) list.Add(new SessionPlayer { Id = id, Name = string.IsNullOrEmpty(name) ? id : name });
            return list;
        }

        /// <summary>
        /// AutoHost: whether to open the co-op session now. Only with a party (Party.Formed: a player who never forms
        /// one never hosts), on the ship with a loaded campaign, not as a guest, not if a session is already open, not
        /// while the ship is moving (UCU refuses then), and once per loaded campaign.
        /// </summary>
        public static bool ShouldAutoHost(bool enabled, bool party, bool alreadyTriedThisCampaign, bool uiReady, bool inBattle, bool isGuest, bool hosting, bool shipMoving) =>
            enabled && party && !alreadyTriedThisCampaign && uiReady && !inBattle && !isGuest && !hosting && !shipMoving;

        public static bool ShouldHostBeforeContract(bool enabled, bool party, bool modeOn, bool isGuest, bool hosting) =>
            enabled && party && modeOn && !isGuest && !hosting;


        public enum ShipReturn { Wait, Send, Drop }

        /// <summary>
        /// The host left a battle without its result (Esc > LOAD of a ship save): UCU sends friends home to the ship only
        /// after a mission's result (cmp8|return), so they stayed on the battle screen with the ship applied under it
        /// (played 2026-12-13, MOD7-T63). Once the host is on the ship, send UCU's own return; a battle loaded instead
        /// (another battle save, RESTART MISSION) brings them along by UCU's rejoin, so nothing is sent; no session, nothing.
        /// </summary>
        public static ShipReturn GuestsHomeAfterUnresolvedBattle(bool hosting, bool inBattle, bool shipReady, int friends)
        {
            if (!hosting || inBattle) return ShipReturn.Drop;
            if (!shipReady) return ShipReturn.Wait;
            return friends > 0 ? ShipReturn.Send : ShipReturn.Drop;
        }

        /// <summary>
        /// The host loaded another save with a friend connected (the session survives loads): send the friend the new
        /// campaign once it is up on the ship. Not for the first campaign the session saw, not while loading or moving.
        /// </summary>
        public static bool ShouldResendCampaign(bool hosting, bool friendConnected, bool hadCampaign, bool sameCampaign, bool uiReady, bool shipMoving) =>
            hosting && friendConnected && hadCampaign && !sameCampaign && uiReady && !shipMoving;

        /// <summary>
        /// The host presses LOAD in the Esc menu (ship or battle). UCU asks "END THE SESSION?" and closes it before the load
        /// screen opens, which drops the whole party. The party follows the host through loads instead: open the load
        /// screen and keep the session (the friends load the host's save with them). Only for the host, with co-op on for
        /// this game and FollowHostAcrossSaves.
        /// </summary>
        public static bool HostLoadKeepsParty(string button, bool hosting, bool isGuest, bool coopOn, bool followHost) =>
            button == "Load_Campaign" && hosting && !isGuest && coopOn && followHost;

        /// <summary>
        /// Guest: UCU sent this game to the main menu with a popup (CampaignSessionClient.GoToMainMenu). Rejoin the same
        /// Steam host by itself when the connection dropped ("CONNECTION LOST": the link failed, or the host's game closed
        /// or restarted) or a mid-battle rejoin failed; never after being removed, after the host closed the campaign on
        /// purpose, or when this game couldn't load the campaign (rejoining would fail the same way).
        /// </summary>
        public static bool ShouldAutoRejoin(string title, ulong knownSteamHost, bool enabled, bool leaving) =>
            enabled && !leaving && knownSteamHost != 0 && (title == "CONNECTION LOST" || title == "REJOIN FAILED");

        /// <summary>The players list keeps a place of its own on each kind of screen (their layouts differ).</summary>
        public static string OverlayScreenKey(bool inBattle, bool onShip, bool lanceScreen = false) =>
            inBattle ? "Battle" : lanceScreen ? "Lance" : onShip ? "Ship" : "Menu";

        /// <summary>The players icon, upper right: PLAYERS (owner, 2026-12-12, "make these the icons"): 20x20: the white symbol, most of its frame trimmed off (owner,
        /// 2026-12-12: "try making the 24x24 pixel buttons smaller by trimming off the brown exterior"), one RRGGBBAA per pixel, rows top to bottom; drawn bare, as it is.</summary>
        public static readonly string[] PlayersIcon =
        {
"FFFFFF92FFFFFFC2FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC2FFFFFFC1FFFFFFC2FFFFFFC2FFFFFFC2FFFFFFC2FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC1FFFFFFC2FFFFFF92",
"FFFFFFA2FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFFA2",
"FFFFFFA2FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFFA2",
"FFFFFF9CFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF0BFFFFFF0BFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF9C",
"FFFFFF9CFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF5BFFFFFFC3FFFFFFC3FFFFFF5BFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF9C",
"FFFFFF9CFFFFFF00FFFFFF00FFFFFF08FFFFFF00FFFFFF00FFFFFF00FFFFFF4BFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF4AFFFFFF00FFFFFF00FFFFFF00FFFFFF08FFFFFF00FFFFFF00FFFFFF9C",
"FFFFFF9CFFFFFF03FFFFFF5CFFFFFFB1FFFFFF62FFFFFF00FFFFFF00FFFFFF7CFFFFFFFFFFFFFFF5FFFFFFF5FFFFFFFFFFFFFF7BFFFFFF00FFFFFF01FFFFFF63FFFFFFB1FFFFFF5BFFFFFF02FFFFFF9C",
"FFFFFFA3FFFFFF1BFFFFFFE4FFFFFFFFFFFFFFEFFFFFFF16FFFFFF00FFFFFF42FFFFFFFDFFFFFFFFFFFFFFFFFFFFFFFCFFFFFF42FFFFFF00FFFFFF17FFFFFFF0FFFFFFFFFFFFFFE3FFFFFF19FFFFFFA3",
"FFFFFFA3FFFFFF08FFFFFF8CFFFFFFF0FFFFFF95FFFFFF0BFFFFFF00FFFFFF00FFFFFF3BFFFFFFA6FFFFFFA5FFFFFF3AFFFFFF00FFFFFF00FFFFFF0BFFFFFF96FFFFFFF0FFFFFF8BFFFFFF08FFFFFFA3",
"FFFFFFA3FFFFFF00FFFFFF00FFFFFF52FFFFFF04FFFFFF00FFFFFF00FFFFFF00FFFFFF08FFFFFF59FFFFFF58FFFFFF07FFFFFF00FFFFFF00FFFFFF00FFFFFF05FFFFFF52FFFFFF00FFFFFF00FFFFFFA3",
"FFFFFF8CFFFFFF2DFFFFFFC0FFFFFFDEFFFFFFC5FFFFFF4CFFFFFF00FFFFFF69FFFFFFEEFFFFFFFFFFFFFFFFFFFFFFEDFFFFFF69FFFFFF00FFFFFF4CFFFFFFC7FFFFFFDEFFFFFFC1FFFFFF2FFFFFFF8B",
"FFFFFF3DFFFFFFB3FFFFFFFFFFFFFFFFFFFFFFFFFFFFFF8FFFFFFF36FFFFFFFFFFFFFFFFFFFFFFF7FFFFFFF7FFFFFFFFFFFFFFFFFFFFFF37FFFFFF93FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFB3FFFFFF3D",
"FFFFFF5BFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF57FFFFFFCCFFFFFFFFFFFFFFF4FFFFFFF6FFFFFFF6FFFFFFF4FFFFFFFFFFFFFFC0FFFFFF4BFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF5D",
"FFFFFF43FFFFFFA3FFFFFFD5FFFFFFDEFFFFFFA9FFFFFF54FFFFFFFFFFFFFFFBFFFFFFF6FFFFFFF6FFFFFFF6FFFFFFF6FFFFFFFBFFFFFFFFFFFFFF51FFFFFFABFFFFFFDEFFFFFFD5FFFFFFA7FFFFFF42",
"FFFFFF80FFFFFF01FFFFFF22FFFFFF21FFFFFF0EFFFFFF4FFFFFFFFFFFFFFFFFFFFFFFFDFFFFFFFCFFFFFFFCFFFFFFFDFFFFFFFFFFFFFFFFFFFFFF4FFFFFFF0EFFFFFF21FFFFFF22FFFFFF00FFFFFF80",
"FFFFFF9CFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF1FFFFFFF8CFFFFFFD8FFFFFFECFFFFFFF2FFFFFFF2FFFFFFECFFFFFFD7FFFFFF87FFFFFF19FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF9C",
"FFFFFF9CFFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF28FFFFFF43FFFFFF51FFFFFF4FFFFFFF42FFFFFF28FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF9C",
"FFFFFFA2FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFFA2",
"FFFFFFA2FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFF00FFFFFFA2",
"FFFFFF63FFFFFF88FFFFFF86FFFFFF87FFFFFF87FFFFFF86FFFFFF88FFFFFF88FFFFFF88FFFFFF88FFFFFF88FFFFFF88FFFFFF88FFFFFF88FFFFFF86FFFFFF86FFFFFF86FFFFFF86FFFFFF88FFFFFF63"
        };

        /// <summary>A pixel of an icon given as rows of RRGGBBAA (the owner's icons, white with alpha): false where it is
        /// fully transparent or the grid is malformed.</summary>
        public static bool HexIconPixel(string[] icon, int x, int y, out byte r, out byte g, out byte b, out byte a)
        {
            r = g = b = a = 0;
            if (icon == null || y < 0 || y >= icon.Length || x < 0 || (x + 1) * 8 > icon[y].Length) return false;
            string hex = icon[y].Substring(x * 8, 8);
            r = Convert.ToByte(hex.Substring(0, 2), 16); g = Convert.ToByte(hex.Substring(2, 2), 16);
            b = Convert.ToByte(hex.Substring(4, 2), 16); a = Convert.ToByte(hex.Substring(6, 2), 16);
            return a != 0;
        }

        /// <summary>The note shown while the guest rejoins by itself.</summary>
        public static string RejoiningText(int waitSeconds) =>
            "Your game rejoins the host by itself" +
            (waitSeconds > 0 ? ", trying for up to " + (waitSeconds >= 120 ? waitSeconds / 60 + " minutes" : waitSeconds + " seconds") : "") +
            ". Press Continue and stay on Join Campaign; leave it to stop.";


        /// <summary>AutoAcceptJoins: a join request is let in without asking from a player the host invited or admitted before
        /// (Sam, 2026-12-14: "If you invite them, they should get in without any additional approval"), unless banned;
        /// anyone else (a Direct Address join from a stranger) goes through UCU's own approval.</summary>
        public static bool ShouldAutoAccept(bool enabled, string playerId, bool banned, bool admitted) =>
            enabled && !string.IsNullOrEmpty(playerId) && !banned && admitted;

        /// <summary>
        /// HostedBattlesAreCoop: a contract launched while hosting with nobody connected starts as a co-op battle (so a
        /// friend can join mid-battle). UCU already does this when a guest is connected. Not while Impersonate Player is on.
        /// </summary>
        public static bool HostedBattleIsCoop(bool enabled, bool hosting, int connectedGuests, bool impersonating) =>
            enabled && hosting && connectedGuests == 0 && !impersonating;

        /// <summary>Players in the earlier list who aren't in the new one.</summary>
        public static List<string> Left(ICollection<string> before, ICollection<string> now) =>
            (before ?? new string[0]).Where(id => !string.IsNullOrEmpty(id) && (now == null || !now.Contains(id))).Distinct().ToList();

        /// <summary>What the host is told when a friend leaves (UCU gives their Mechs to the host in battle).</summary>
        public static string LeftText(string name, bool inBattle) =>
            (string.IsNullOrEmpty(name) ? "A player" : name) + " has left." +
            (inBattle ? " You control their Mechs; if they rejoin they get them back between Mech turns." : "");

        /// <summary>The friend's message while their game waits for a host who hasn't loaded a save yet.</summary>
        public static string WaitingText(int waitSeconds) =>
            "The host isn't hosting yet (still at their main menu?). Your game keeps trying for " +
            (waitSeconds >= 120 ? waitSeconds / 60 + " minutes" : waitSeconds + " seconds") +
            " and joins as soon as they load a save. Leave Join Campaign to stop.";

        /// <summary>Messages this mod sends the guest over UCU's campaign channel start with this (UCU ignores unknown ones).</summary>
        public const string SyncPrefix = "ccoop|";

        /// <summary>The host's colours for the guest: "ccoop|colours|v1|id:colour,id:colour" (ids with ':' or ',' are skipped).</summary>
        public static string EncodeColours(IDictionary<string, int> colours) =>
            SyncPrefix + "colours|v1|" + string.Join(",", (colours ?? new Dictionary<string, int>())
                .Where(c => !string.IsNullOrEmpty(c.Key) && c.Key.IndexOfAny(new[] { ':', ',', '|' }) < 0)
                .OrderBy(c => c.Key, StringComparer.Ordinal)
                .Select(c => c.Key + ":" + DefaultColour(c.Value)).ToArray());

        /// <summary>The colours in a colours message, or null if it isn't one. Bad entries are skipped.</summary>
        public static Dictionary<string, int> DecodeColours(string payload)
        {
            const string head = SyncPrefix + "colours|v1|";
            if (payload == null || !payload.StartsWith(head, StringComparison.Ordinal)) return null;
            var result = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string entry in payload.Substring(head.Length).Split(','))
            {
                int colon = entry.LastIndexOf(':');
                if (colon <= 0 || !int.TryParse(entry.Substring(colon + 1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int c)) continue;
                if (c < 0 || c >= ColourHex.Length) continue;
                result[entry.Substring(0, colon)] = c;
            }
            return result;
        }

        /// <summary>
        /// The players in seat order (the host, then Players 2-4; anyone with no seat last), numbering them with seatOf.
        /// </summary>
        public static List<SessionPlayer> InSeatOrder(List<SessionPlayer> players, Func<string, int> seatOf)
        {
            if (players == null) return new List<SessionPlayer>();
            foreach (SessionPlayer p in players) p.Seat = p.Host ? 1 : seatOf == null ? 0 : seatOf(p.Id);
            return players.Select((p, i) => (p, i)).OrderBy(x => x.p.Seat == 0 ? int.MaxValue : x.p.Seat).ThenBy(x => x.i).Select(x => x.p).ToList();
        }

        static string Few(List<string> items) =>
            string.Join(", ", items.Take(4).ToArray()) + (items.Count > 4 ? " and " + (items.Count - 4) + " more" : "");

        /// <summary>The host went to the main menu with the team connected: "ccoop|status|v1|menu".</summary>
        public const string HostAtMenuMessage = SyncPrefix + "status|v1|menu";

        /// <summary>What the team is told while the host is at the main menu.</summary>
        public const string HostAtMenuText =
            "The host is at the main menu choosing the next game. Stay here: you're still in the team, and your game follows as soon as they load a Campaign or Career save or start a new one.";

        /// <summary>
        /// Host: whether to tell the team it's at the main menu now: hosting with someone connected, no campaign loaded
        /// (not mid-load), and not told yet since the last campaign was up.
        /// </summary>
        public static bool ShouldTellHostAtMenu(bool hosting, int connected, bool campaignLoaded, bool loading, bool alreadyTold) =>
            hosting && connected > 0 && !campaignLoaded && !loading && !alreadyTold;

        /// <summary>The host's hello to a guest who connects: its mod version and player id.</summary>
        public static string EncodeHello(string modVersion, string hostId) => SyncPrefix + "hello|v1|" + modVersion + "|" + hostId;

        /// <summary>The host's name and Steam id for the guests' PARTY panel (MOD7-T6, played 2026-12-12: a guest that joined
        /// by address showed P1 as "Host", Steam unknown). Its own message, so an older guest just ignores it. '|' can't
        /// be in either: a name's bars become '/'.</summary>
        public static string EncodeHost(string name, string steamId) =>
            SyncPrefix + "host|v1|" + (name ?? "").Replace('|', '/') + "|" + (steamId ?? "").Replace('|', '/');

        /// <summary>(name, steamId) from EncodeHost, or null if it isn't one; an empty part is null.</summary>
        public static string[] DecodeHost(string payload)
        {
            const string head = SyncPrefix + "host|v1|";
            if (payload == null || !payload.StartsWith(head, StringComparison.Ordinal)) return null;
            string[] parts = payload.Substring(head.Length).Split('|');
            string name = parts.Length > 0 && parts[0].Trim().Length > 0 ? parts[0].Trim() : null;
            string steam = parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1].Trim() : null;
            return new[] { name, steam };
        }

        /// <summary>(version, hostId) from a hello, or null if it isn't one. The id may be empty.</summary>
        public static string[] DecodeHello(string payload)
        {
            const string head = SyncPrefix + "hello|v1|";
            if (payload == null || !payload.StartsWith(head, StringComparison.Ordinal)) return null;
            string rest = payload.Substring(head.Length);
            int bar = rest.IndexOf('|');
            return bar < 0 ? new[] { rest, "" } : new[] { rest.Substring(0, bar), rest.Substring(bar + 1) };
        }

        /// <summary>The guest's warning when the host runs another version of this mod (null when they match).</summary>
        public static string VersionMismatchText(string hostVersion, string myVersion) =>
            string.IsNullOrEmpty(hostVersion) || string.Equals(hostVersion, myVersion, StringComparison.Ordinal) ? null
            : "The host has Campaign Co-op " + hostVersion + " and you have " + (string.IsNullOrEmpty(myVersion) ? "another version" : myVersion) +
              ". Install the same version on both PCs, or battles may not stay in step.";

        /// <summary>One installed BattletechUCU mod: its short name ("BattleMechs", or a Mech model folder "CAB-IS-CivilWar"), version, and imported Mechs (count and a fingerprint of their files; 0 and "" for none).</summary>
        public sealed class ModEntry
        {
            public string Name = "", Version = "", Hash = "";
            public int Mechs;
        }

        /// <summary>The host's installed mods, sent to a guest who connects: "ccoop|mods|v1|Name:version:mechs:hash;...".</summary>
        public static string EncodeModSet(IEnumerable<ModEntry> mods) =>
            SyncPrefix + "mods|v1|" + string.Join(";", mods.OrderBy(m => m.Name, StringComparer.Ordinal)
                .Select(m => Clean(m.Name) + ":" + Clean(m.Version) + ":" + m.Mechs + ":" + Clean(m.Hash)).ToArray());

        static string Clean(string s) => (s ?? "").Replace(":", "").Replace(";", "").Replace("|", "");

        /// <summary>The mods in a mods message, or null if it isn't one. Bad entries are skipped.</summary>
        public static List<ModEntry> DecodeModSet(string payload)
        {
            const string head = SyncPrefix + "mods|v1|";
            if (payload == null || !payload.StartsWith(head, StringComparison.Ordinal)) return null;
            var list = new List<ModEntry>();
            foreach (string item in payload.Substring(head.Length).Split(';'))
            {
                string[] f = item.Split(':');
                if (f.Length != 4 || f[0].Length == 0 || !int.TryParse(f[2], out int mechs)) continue;
                list.Add(new ModEntry { Name = f[0], Version = f[1], Mechs = mechs, Hash = f[3] });
            }
            return list;
        }

        /// <summary>
        /// The guest's warning when its BattletechUCU mods or imported Mechs differ from the host's (null when they match):
        /// one line per difference, then what to do. A Mech, weapon or part the guest doesn't have can hang the guest's game.
        /// </summary>
        public static string ModSetMismatchText(IList<ModEntry> host, IList<ModEntry> mine)
        {
            if (host == null || mine == null) return null;
            var lines = new List<string>();
            var have = mine.ToDictionary(m => m.Name, StringComparer.Ordinal);
            var theirs = host.ToDictionary(m => m.Name, StringComparer.Ordinal);
            foreach (ModEntry h in host.OrderBy(m => m.Name, StringComparer.Ordinal))
            {
                if (!have.TryGetValue(h.Name, out ModEntry m))
                {
                    lines.Add("- " + h.Name + (IsModelFolder(h.Name) ? " (Mech models)" : "") + ": the host has it, you don't.");
                    continue;
                }
                if (h.Version != m.Version) lines.Add("- " + h.Name + ": the host has " + h.Version + ", you have " + m.Version + ".");
                if (h.Mechs != m.Mechs || h.Hash != m.Hash)
                    lines.Add("- " + h.Name + ": the host has " + MechCount(h.Mechs) + " imported, you have " + MechCount(m.Mechs) +
                              (h.Mechs == m.Mechs ? " (different files)." : "."));
            }
            foreach (ModEntry m in mine.OrderBy(x => x.Name, StringComparer.Ordinal))
                if (!theirs.ContainsKey(m.Name) && !IsModelFolder(m.Name)) lines.Add("- " + m.Name + ": you have it, the host doesn't."); // extra models do no harm
            if (lines.Count == 0) return null;
            return "Your mods don't match the host's. Your game can hang when it loads one of the host's Mechs, weapons or parts that you don't have:\n" +
                   string.Join("\n", lines.ToArray()) +
                   "\n\nInstall the same mods as the host. For imported Mechs, copy the host's BattleMechs\\imported folder into the same folder on your PC; " +
                   "Mech model folders (CAB-...) come from BattletechModders on GitHub. Then restart the game.";
        }

        public static string ModFolderName(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return folder ?? "";
            var m = System.Text.RegularExpressions.Regex.Match(folder, @"^(.+?)\.\d+\.\d+\.\d+-\w+$");
            return m.Success ? m.Groups[1].Value : folder;
        }

        /// <summary>A Community Asset Bundle folder in Mods (the imported Mechs' models), as the mod check lists it.</summary>
        public static bool IsModelFolder(string name) => name != null && name.StartsWith("CAB-", StringComparison.OrdinalIgnoreCase);

        static string MechCount(int n) => n == 0 ? "no Mechs" : n == 1 ? "1 Mech" : n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " Mechs";

        /// <summary>Told to a friend who accepts an invite from inside a campaign (UCU ignores it there).</summary>
        /// <summary>The popup when a Steam invite is accepted while in a game: JOIN goes to the main menu and joins by itself.</summary>
        public const string JoinInviteTitle = "JOIN YOUR FRIEND?";

        public static string JoinInviteText(bool alreadyAGuest, bool inBattle) =>
            "You accepted a Steam invite. To join, your game goes to the main menu and joins your friend from there, by itself.\n\n" +
            (alreadyAGuest
                ? "You leave the co-op game you're in now (its host keeps playing)."
                : "Your own campaign closes: anything since your last save " + (inBattle ? "(including this battle) " : "") + "is lost. Choose NOT NOW and save first if you want to keep it, then accept the invite again.");

        /// <summary>Fallback if going to the main menu fails: do it by hand.</summary>
        public static string InviteIgnoredText(bool alreadyAGuest) =>
            alreadyAGuest
                ? "You accepted an invite, but you're already in someone's co-op game. Leave it first (Esc > Quit to main menu), then accept the invite again."
                : "You accepted an invite, but you're in your own campaign. Go to the main menu (Esc > Quit to main menu, no need to save), then accept the invite again from Steam.";

        /// <summary>INVITE FRIEND when Steam's overlay isn't available (the game wasn't started through Steam, or the
        /// overlay is off): the mod opens the friends list in Steam instead.</summary>
        public const string InviteWithoutOverlayText =
            "Steam's in-game overlay isn't available, so its invite list can't open here. Your friends list is open in Steam: "
            + "right-click your friend > Invite to Game. (Start the game through Steam, with the Steam overlay on, and INVITE FRIEND opens the list in the game.)";

        public enum LobbyStep { Nothing, Open, HandOver, Close }

        /// <summary>
        /// InviteFromMainMenu: the Steam lobby the mod opens at the main menu so Invite to Game works before a save is
        /// loaded. Opened at the main menu (no campaign, no battle, not hosting, not a guest). Kept while a campaign loads
        /// (the auto-host session takes over the same lobby, so invites already sent stay valid), handed over once hosting.
        /// Closed for anything else: joining someone as a guest, a skirmish battle, or a campaign without AutoHost.
        /// </summary>
        public static LobbyStep MenuLobby(bool open, bool campaignLoaded, bool inBattle, bool hosting, bool isGuest, bool autoHost)
        {
            bool atMenu = !campaignLoaded && !inBattle && !hosting && !isGuest;
            if (!open) return atMenu ? LobbyStep.Open : LobbyStep.Nothing;
            if (atMenu) return LobbyStep.Nothing;
            if (isGuest) return LobbyStep.Close;
            if (hosting) return LobbyStep.HandOver;
            if (campaignLoaded && autoHost) return LobbyStep.Nothing; // loading: auto-host is about to open the session
            return LobbyStep.Close;
        }

        /// <summary>What the host is told when a friend connects.</summary>
        public static string ConnectedText(string name, bool inBattle) =>
            (string.IsNullOrEmpty(name) ? "A player" : name) + " has connected." +
            (inBattle ? " They watch this battle; from the next drop the lance screen's OWNER gives them Mechs."
                      : " The lance screen's OWNER gives them Mechs; GRANTS in PLAYERS sets what they may do on the ship.");


        /// <summary>Guest: whether to keep retrying a Steam host who isn't hosting yet (they're still at their main menu).</summary>
        public static bool KeepWaitingForHost(DateTime since, DateTime now, int waitSeconds) =>
            waitSeconds > 0 && since != default(DateTime) && now >= since && (now - since).TotalSeconds < waitSeconds;


    }
}
