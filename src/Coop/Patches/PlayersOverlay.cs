using System;
using System.Collections.Generic;
using System.Linq;
using BattleTech;
using BattleTech.Network;
using BattleTech.Network.Server;
using UnityEngine;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// PLAYERS, the party page, drawn in the centred window (PlayersScreen, opened from CornerMenu's players icon). It lists
    /// the players here (P1-P4 in their colours, names, Steam ids) and, as notes, friends waiting in the main-menu lobby and
    /// who is rejoining (WaitingRoom). Under the list the host has STEAM INVITE (Steam's invite list) and YOUR ADDRESS
    /// (copies the Steam id for a friend's Direct Address); a waiting guest has STOP WAITING; each friend's row has KICK.
    /// Who controls which lance slot is UCU's own OWNER popup on the lance screen. What a friend may do on the ship is set
    /// with GRANTS on their row, also at the main menu while they wait (Sam, 2026-12-14), or in UCU's MULTIPLAYER panel;
    /// either way the party keeps it from save to save (Party). The rows are rebuilt twice a second
    /// (Refresh); the font is monospace (CoopLook.Mono). Any error switches it off for the session (logged).
    /// </summary>
    internal sealed class PlayersOverlay : MonoBehaviour
    {
        static PlayersOverlay _instance;
        internal static bool Exists => _instance != null;
        static bool _failed;

        /// <summary>The screen kind PLAYERS is on ("Menu", "Ship", "Battle"): the window closes when it changes.</summary>
        internal static string ScreenKey { get; private set; } = "";

        /// <summary>Every frame from Invite.Tick: create it once.</summary>
        internal static void Ensure()
        {
            if (_instance != null || _failed || !CoopCore.Settings.ShowPlayersOverlay) return;
            try
            {
                var go = new GameObject("BattletechUCU.Coop.PlayersOverlay");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<PlayersOverlay>();
                Log.Info("PLAYERS ready");
            }
            catch (Exception e)
            {
                _failed = true;
                Log.Error("could not create PLAYERS", e);
            }
        }

        sealed class PlayerBlock
        {
            internal int Seat, Colour;
            internal string Id, Header, Name;
            internal ulong SteamId; // a friend waiting in the lobby has only this
            internal string Key => Id ?? Party.SteamKey(SteamId);
        }

        /// <summary>The row whose GRANTS are open (PlayerBlock.Key), or null.</summary>
        string _grantsFor;

        List<PlayerBlock> _blocks = new List<PlayerBlock>();
        /// <summary>Lines under the players: friends waiting for a save (the waiting room), who is rejoining.</summary>
        List<string> _notes = new List<string>();
        float _refreshAt;

        void Update()
        {
            if (_failed || Time.unscaledTime < _refreshAt) return;
            _refreshAt = Time.unscaledTime + 0.5f;
            try { Refresh(); }
            catch (Exception e) { _failed = true; Log.Error("PLAYERS failed and is off for this session", e); }
        }

        void Refresh()
        {
            GameInstance game = UnityGameInstance.BattleTechGame;
            ScreenKey = CoopRules.OverlayScreenKey(game?.Combat != null, game?.Simulation != null);
            if (Unity.LoadingCurtainUp()) return; // keep the last rows while loading
            bool inSession = CampaignSessionHost.Active != null || CampaignPermissions.IsClient;
            var players = inSession ? CoopMenu.Players() : new List<CoopRules.SessionPlayer>();

            // Who is here: P1 always (you, before hosting starts), then each connected seat.
            var here = new Dictionary<int, CoopRules.SessionPlayer>();
            foreach (CoopRules.SessionPlayer p in players)
            {
                int seat = p.Host ? 1 : Seats.NumberOf(p.Id);
                if (seat >= 1 && seat <= LanceSplit.MaxPlayers && !here.ContainsKey(seat)) here[seat] = p;
            }
            if (!here.ContainsKey(1))
                here[1] = new CoopRules.SessionPlayer { Id = CoopMenu.LocalId, Name = game?.ProfileManager?.ActiveSession?.Callsign ?? "You", Host = true, Seat = 1 };

            // The waiting room: friends waiting in the Steam lobby, a guest's own wait, rejoins.
            var notes = new List<string>();
            if (GuestWait.Waiting && !CampaignPermissions.IsClient) notes.Add(CoopRules.GuestWaitingLine(GuestWait.WaitingFor));
            foreach (string r in WaitingRoom.Rejoining) notes.Add(CoopRules.RejoiningLine(r));
            _notes = notes;

            string me = CoopMenu.LocalId;
            _blocks = here.OrderBy(kv => kv.Key).Select(kv =>
            {
                CoopRules.SessionPlayer p = kv.Value;
                var info = new CoopRules.PartySeat
                {
                    Seat = kv.Key,
                    Colour = CoopMenu.SeatColour(kv.Key),
                    Name = p.Name,
                    SteamId = SteamIds.Of(p.Id),
                    Host = kv.Key == 1,
                    You = p.Id == me,
                };
                return new PlayerBlock { Seat = kv.Key, Id = p.Id, Name = p.Name, Colour = CoopRules.DefaultColour(info.Colour), Header = CoopRules.PartyHeader(info) };
            }).ToList();
            foreach (var w in WaitingRoom.Waiting) // friends waiting for a save: no seat yet
                _blocks.Add(new PlayerBlock { SteamId = w.Key, Name = w.Value, Header = CoopRules.WaitingFriendLine(w.Value) });
        }

        // ------------------------------------------------------------------ drawing PLAYERS

        GUIStyle _style, _button;
        float _scroll;

        /// <summary>Draws PLAYERS into area (called by PlayersScreen).</summary>
        internal static void Draw(Rect area, int font)
        {
            if (_instance == null) return;
            try { _instance.DrawTab(area, font); }
            catch (Exception e)
            {
                _failed = true;
                Log.Error("PLAYERS failed and is off for this session", e);
            }
        }

        void DrawTab(Rect area, int font)
        {
            CoopLook.Begin();
            if (_style == null || _style.font != CoopLook.Mono || _style.fontSize != font)
            {
                // Monospace: Steam ids and P1-P4 line up and read clearly.
                _style = new GUIStyle(CoopLook.Label) { font = CoopLook.Mono, alignment = TextAnchor.MiddleLeft, fontSize = font, padding = new RectOffset(0, 0, 0, 0), wordWrap = false };
                _button = new GUIStyle(CoopLook.Button) { fontSize = Mathf.RoundToInt(font * 0.85f) };
            }
            Event e = Event.current;
            bool host = CampaignSessionHost.Active != null || !CampaignPermissions.IsClient;

            float rowH = Mathf.Ceil(_style.CalcSize(new GUIContent("M")).y);
            const float padX = 10, padY = 6, gap = 4f;
            float buttonH = font * 1.9f;
            GameInstance game = UnityGameInstance.BattleTechGame;
            bool guestWaiting = GuestWait.Waiting && !CampaignPermissions.IsClient;
            bool canInvite = host && !guestWaiting && (game?.Simulation != null || CoopCore.Settings.InviteFromMainMenu);
            // YOUR ADDRESS: this game's Steam id, which a friend types into DIRECT ADDRESS (UCU takes a SteamID there).
            bool canShare = canInvite;
            bool inviteRow = canInvite || canShare || guestWaiting;
            var list = new Rect(area.x, area.y, area.width, Mathf.Max(0, area.height - (inviteRow ? buttonH + gap + padY : 0)));
            float kickW = _button.CalcSize(new GUIContent("KICK")).x + 12;
            float grantsW = _button.CalcSize(new GUIContent("GRANTS")).x + 12;
            bool grants = host && !guestWaiting && !CampaignPermissions.IsClient;

            if (e.type == EventType.ScrollWheel && list.Contains(e.mousePosition)) { _scroll = Mathf.Max(0, _scroll + e.delta.y * rowH); e.Use(); }

            float y = list.y + padY - _scroll, totalTop = y;
            string kick = null;
            GUI.BeginGroup(list);
            PlayerBlock grantFor = null;
            int grantFlags = 0;
            foreach (PlayerBlock b in _blocks)
            {
                var line = new Rect(padX, y - list.y, list.width - 2 * padX, rowH);
                bool waiting = b.Id == null;
                float x = waiting ? padX : padX + CoopLook.Badge(line, padX, b.Colour, _style);
                bool kickable = host && b.Seat >= 2 && CampaignSessionHost.Active != null;
                bool grantable = grants && (waiting || b.Seat >= 2);
                float right = (kickable ? kickW + 4 : 0) + (grantable ? grantsW + 4 : 0);
                GUI.Label(new Rect(x, line.y, line.width - x - right, rowH), waiting ? "<color=#9DA6AE>" + b.Header + "</color>" : b.Header, _style);
                if (kickable && CoopLook.Btn(new Rect(line.xMax - kickW, line.y, kickW, rowH), "KICK", true, true, _button)) kick = b.Id;
                bool open = grantable && _grantsFor == b.Key;
                if (grantable && CoopLook.Btn(new Rect(line.xMax - right, line.y, grantsW, rowH), "GRANTS", true, open, _button)) _grantsFor = open ? null : b.Key;
                y += rowH + gap;
                if (!open) continue;
                // UCU's grant columns, four to a line; a friend with none plays the battle map only.
                int flags = CurrentGrant(b);
                int perLine = 4, lines = (CoopRules.GrantBits.Length + perLine - 1) / perLine;
                float cw = (line.width - x - (perLine - 1) * gap) / perLine;
                for (int i = 0; i < CoopRules.GrantBits.Length; i++)
                {
                    var cell = new Rect(x + (i % perLine) * (cw + gap), y - list.y + (i / perLine) * (rowH + gap), cw, rowH);
                    bool on = CoopRules.GrantShownOn(flags, CoopRules.GrantBits[i]);
                    if (CoopLook.Btn(cell, CoopRules.GrantNames[i], true, on, _button)) { grantFor = b; grantFlags = CoopRules.ToggleGrant(flags, CoopRules.GrantBits[i], !on); }
                }
                y += lines * (rowH + gap);
            }
            foreach (string note in _notes)
            {
                GUI.Label(new Rect(padX, y - list.y, list.width - 2 * padX, rowH), "<color=#9DA6AE>" + note + "</color>", _style);
                y += rowH;
            }
            if (_blocks.Count < 2 && _notes.Count == 0)
            {
                GUI.Label(new Rect(padX, y - list.y, list.width - 2 * padX, rowH), "<color=#9DA6AE>" + CoopRules.NobodyHereYet + "</color>", _style);
                y += rowH;
            }
            GUI.EndGroup();
            _scroll = Mathf.Clamp(_scroll, 0, Mathf.Max(0, (y - totalTop) - list.height + padY));

            if (inviteRow)
            {
                var row = new Rect(area.x + padX, area.yMax - buttonH - padY, area.width - 2 * padX, buttonH);
                int n = (canInvite ? 1 : 0) + (canShare ? 1 : 0) + (guestWaiting ? 1 : 0);
                float bw = (row.width - (n - 1) * gap) / n, bx = row.x;
                if (guestWaiting) { if (CoopLook.Btn(new Rect(bx, row.y, bw, buttonH), "STOP WAITING", true, false, _button)) { GuestWait.Stop(); _refreshAt = 0; } bx += bw + gap; }
                if (canInvite) { if (CoopLook.Btn(new Rect(bx, row.y, bw, buttonH), "STEAM INVITE", true, true, _button)) CoopMenu.InviteFriend(); bx += bw + gap; }
                if (canShare && CoopLook.Btn(new Rect(bx, row.y, bw, buttonH), Time.unscaledTime < _copiedUntil ? "COPIED" : "YOUR ADDRESS", true, false, _button)) CopyAddress();
            }
            if (kick != null && CoopMenu.Kick(kick, false)) _refreshAt = 0;
            if (grantFor != null)
            {
                Party.SetGrant(grantFor.Id, grantFor.SteamId, (CampaignPermission)grantFlags, grantFor.Name);
                Log.Info("GRANTS: " + grantFor.Name + " now " + (CampaignPermission)grantFlags);
            }
        }

        /// <summary>A connected friend's grant is UCU's for this campaign; a waiting friend's is the party's.</summary>
        static int CurrentGrant(PlayerBlock b)
        {
            CampaignSessionHost host = CampaignSessionHost.Active;
            if (b.Id != null && host != null)
            {
                Dictionary<string, CampaignPermission> now = PartyGrantRecordPatch.PermissionsRef(host);
                return now != null && now.TryGetValue(b.Id, out CampaignPermission f) ? (int)f : 0;
            }
            return Party.TryGrant(b.Key, out CampaignPermission g) ? (int)g : 0;
        }

        float _copiedUntil;

        /// <summary>YOUR ADDRESS: this game's Steam id onto the clipboard, for a friend's DIRECT ADDRESS.</summary>
        void CopyAddress()
        {
            string id = WaitingRoom.MySteamId();
            if (string.IsNullOrEmpty(id)) { Notice.Show("PLAYERS", "Steam isn't running, so there is no Steam id to give. Start the game from Steam."); return; }
            GUIUtility.systemCopyBuffer = id;
            _copiedUntil = Time.unscaledTime + 2f;
            Log.Info("YOUR ADDRESS copied (this game's Steam id)");
        }
    }
}
