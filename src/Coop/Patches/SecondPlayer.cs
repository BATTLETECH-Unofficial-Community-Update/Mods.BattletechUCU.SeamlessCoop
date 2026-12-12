using System;
using System.IO;
using BattleTech.Save;
using HarmonyLib;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// A real second player on one PC (owner, 2026-12-12, MOD7-T5: "none of this is worth anything unless we can test it";
    /// no second PC, no VM, no port forwarding). A second copy of the game (tools\second-player.ps1: its own folder, the
    /// game data linked, its own Mods, so ModTek's one-game-per-folder lock lets it run) holds coop-second-player.txt in
    /// its game folder. Only there this switch is on: the profile both copies read from the shared profiles.dat becomes
    /// another player in memory (its own id and callsign: the first line of the file), so the host's UCU session sees a
    /// second player; it joins by Direct Address 127.0.0.1 (never leaves the PC), and the party seats it like a Steam
    /// friend. It never writes profiles.dat and never saves a game: both copies share the save folder, and the host's
    /// saves and profile must stay the host's. Without the file nothing changes.
    /// </summary>
    internal static class SecondPlayer
    {
        internal const string FileName = "coop-second-player.txt";
        internal static bool On { get; private set; }
        internal static string Name { get; private set; }

        /// <summary>At start (CoopCore.Start): the file in the game folder (two folders above the mod's).</summary>
        internal static void Init(string modDirectory)
        {
            try
            {
                string file = Path.Combine(Path.GetFullPath(Path.Combine(modDirectory, "..", "..")), FileName);
                if (!File.Exists(file)) return;
                string[] lines = File.ReadAllLines(file);
                Name = CoopRules.SecondPlayerName(lines.Length > 0 ? lines[0] : null);
                On = true;
                Log.Info("SECOND PLAYER copy (" + file + "): plays as \"" + Name + "\" (id " + CoopRules.SecondPlayerId(Name) + "); never saves the profile or a game");
            }
            catch (Exception e) { Log.Error("could not read " + FileName + "; this copy plays as the normal profile", e); }
        }
    }

    /// <summary>The profile read from the shared profiles.dat becomes the second player, in memory only.</summary>
    [HarmonyPatch(typeof(ProfileManager), nameof(ProfileManager.LoadSaveData))]
    internal static class SecondPlayerProfilePatch
    {
        static void Postfix(ProfileManager __instance)
        {
            if (!SecondPlayer.On || __instance.ActiveSession == null) return;
            __instance.ActiveSession.ID = CoopRules.SecondPlayerId(SecondPlayer.Name);
            __instance.ActiveSession.Callsign = SecondPlayer.Name;
            Log.Info("second player: profile is \"" + SecondPlayer.Name + "\" (" + __instance.ActiveSession.ID + ")");
        }
    }

    /// <summary>Never write the shared profiles.dat from the second copy (it would give the host this player's id).</summary>
    [HarmonyPatch(typeof(ProfileManager), nameof(ProfileManager.Save))]
    internal static class SecondPlayerProfileSavePatch
    {
        static bool Prefix() => !SecondPlayer.On;
    }
}
