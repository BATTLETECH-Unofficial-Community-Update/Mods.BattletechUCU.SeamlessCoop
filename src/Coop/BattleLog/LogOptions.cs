using System;
using UnityEngine;

using Mods.BattletechUCU.Coop.Patches;
using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.BattleLog
{
    /// <summary>
    /// What the log shows: every kind of line, always (owner, 2026-12-12: "remove everything about the battle log except
    /// the toggle"; the LOG SHOWS switches are gone, so a kind switched off before shows again).
    /// </summary>
    internal static class LogOptions
    {
        /// <summary>Whether the window shows this line: all of them.</summary>
        internal static bool Shows(Entry e) => LogRules.Shows(e, k => true, true);

        /// <summary>Never changes now (the window filtered again when a switch changed).</summary>
        internal const int Version = 0;

        /// <summary>A seat's colour as "RRGGBB": the colour the seat picked in PLAYERS.</summary>
        internal static string SeatHex(int seat)
        {
            int c = CoopMenu.SeatColour(seat);
            return CoopRules.ColourHex[((c % CoopRules.ColourHex.Length) + CoopRules.ColourHex.Length) % CoopRules.ColourHex.Length];
        }
    }

    /// <summary>
    /// The windows' TEXT SIZE (CO-OP SETTINGS), kept in Unity PlayerPrefs.
    /// </summary>
    internal static class PanelOptions
    {
        const string SizePref = "Mods.BattletechUCU.Coop.PanelTextSize";

        /// <summary>The PLAYERS' text size in percent of the game's (owner, 2026-12-12: SETTINGS > TEXT SIZE), 100 to start.</summary>
        internal static int TextSize
        {
            get
            {
                try { if (PlayerPrefs.HasKey(SizePref)) return Mathf.Clamp(PlayerPrefs.GetInt(SizePref), 50, 200); }
                catch (Exception e) { Log.Error("panel: could not read its text size", e); }
                return 100;
            }
            set
            {
                try { PlayerPrefs.SetInt(SizePref, Mathf.Clamp(value, 50, 200)); PlayerPrefs.Save(); }
                catch (Exception e) { Log.Error("panel: could not save its text size", e); }
                Log.Info("panel: text " + value + "%");
            }
        }

        internal static float TextScale => TextSize / 100f;
    }
}
