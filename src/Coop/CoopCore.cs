using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop
{
    /// <summary>
    /// The co-op core of BattletechUCU SeamlessCoop (owner, 2026-12-11: CampaignCoop, CareerCoop and SkirmishCoop merged
    /// into it). Its Main.Init calls <see cref="Start"/>: it reads the settings, switches on the modes they name (Campaign,
    /// Career, Skirmish) and applies every Harmony patch. Should an older co-op mod
    /// (CampaignCoop or CareerCoop) still be installed and have started first, it runs the core and this only adds its
    /// modes (<see cref="CoopModes"/>), so the game is never patched twice.
    /// </summary>
    public static class CoopCore
    {
        public static string ModName { get; private set; } = "BattletechUCU Coop";
        public static string HarmonyId => "mindattic." + ModName;
        public static string ModDirectory { get; private set; }
        public static ModSettings Settings { get; private set; } = new ModSettings();
        static Assembly _assembly = typeof(CoopCore).Assembly;

        /// <summary>The mod's version: the UCU release it is built for ("2.4.4-5B", TARGET_VERSION.txt via the build).</summary>
        public static string ModVersion
        {
            get
            {
                var a = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(_assembly, typeof(AssemblyInformationalVersionAttribute));
                return a?.InformationalVersion ?? _assembly.GetName().Version.ToString();
            }
        }

        /// <summary>Called by SeamlessCoop's Main.Init. <paramref name="modName"/> is the mod's full name (its folder,
        /// DLL and log name).</summary>
        public static void Start(string modName, string modDirectory, string settingsJson)
        {
            Log.Open(Path.Combine(modDirectory, modName + ".log"));
            ModSettings read = new ModSettings();
            try
            {
                if (!string.IsNullOrEmpty(settingsJson))
                    foreach (string name in SettingsReader.Apply(read, SettingsReader.Parse(settingsJson)))
                        Log.Info("setting \"" + name + "\" is unknown or has the wrong type; ignored");
            }
            catch (Exception e)
            {
                Log.Error("settings could not be read, using defaults", e);
                read = new ModSettings();
            }
            // Each mode: mod.json's setting.
            // Every mode is always available (owner, 2026-12-12); mod.json's CampaignCoop, CareerCoop, SkirmishCoop remain.
            CoopModes.ForgetOldSwitches();
            bool campaign = read.CampaignCoop, career = read.CareerCoop;
            // How to use the mod is the PLAYERS' MANUAL tab (CoopRules.InfoPages), not a NEWS popup page (owner, 2026-12-12).
            string runner;
            if (!CoopModes.Join(campaign, career, modName, out runner))
            {
                Log.Error(modName + " loaded v" + ModVersion + ": an older co-op mod, " + runner + ", already runs the co-op core"
                          + " (remove it from the Mods folder: SeamlessCoop replaces it)", null);
                return;
            }
            ModName = modName;
            ModDirectory = modDirectory;
            Settings = read;

            Log.Info(modName + " loaded v" + ModVersion + " | Campaign=" + campaign + " Career=" + career + " (Skirmish: UCU's own)"
                     + " | AutoHost=" + Settings.AutoHost
                     + " InviteFromMainMenu=" + Settings.InviteFromMainMenu
                     + " AutoAcceptJoins=" + Settings.AutoAcceptJoins
                     + " AutoRejoin=" + Settings.AutoRejoin
                     + " BattleSavesAreCoop=" + Settings.BattleSavesAreCoop
                     + " HostedBattlesAreCoop=" + Settings.HostedBattlesAreCoop);

            try
            {
                // One class at a time (2026-12-12: one bad target in PatchAll left the whole mod unpatched): a patch that
                // fails is logged and only its own change is missing.
                var harmony = new Harmony(HarmonyId);
                int applied = 0, failed = 0;
                foreach (Type t in AccessTools.GetTypesFromAssembly(_assembly))
                {
                    if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                    try { harmony.CreateClassProcessor(t).Patch(); applied++; }
                    catch (Exception pe) { failed++; Log.Error("patch " + t.Name + " failed; the game runs without that one change", pe); }
                }
                Log.Info("patches applied: " + applied + (failed > 0 ? ", " + failed + " failed (see above)" : ""));
            }
            catch (Exception e)
            {
                // A failed patch must never stop the game from starting: log it and play on unmodded.
                Log.Error("patching failed; the game runs without " + modName + "'s changes", e);
            }
        }

    }

    public enum CoopMode { Campaign, Career }

    /// <summary>
    /// Which co-op modes are switched on in this game (SeamlessCoop's settings). The list lives in the
    /// AppDomain (a plain List of strings, a type every mod shares), as the older CampaignCoop and CareerCoop kept it, so
    /// one of those still installed beside SeamlessCoop finds the running core instead of patching the game again.
    /// </summary>
    public static class CoopModes
    {
        const string ModesKey = "BattletechUCU.Coop.Modes", RunnerKey = "BattletechUCU.Coop.Runner";

        static List<string> Modes
        {
            get
            {
                try { return AppDomain.CurrentDomain.GetData(ModesKey) as List<string>; }
                catch { return null; }
            }
        }

        /// <summary>Switches on the modes named. True when the caller is the first and must run the core.</summary>
        internal static bool Join(bool campaign, bool career, string modName, out string runner)
        {
            AppDomain domain = AppDomain.CurrentDomain;
            var wanted = new List<string>();
            if (campaign) wanted.Add(CoopMode.Campaign.ToString());
            if (career) wanted.Add(CoopMode.Career.ToString());
            lock (typeof(object))
            {
                var modes = domain.GetData(ModesKey) as List<string>;
                if (modes != null)
                {
                    lock (modes) foreach (string m in wanted) if (!modes.Contains(m)) modes.Add(m);
                    runner = domain.GetData(RunnerKey) as string ?? "another co-op mod";
                    return false;
                }
                domain.SetData(ModesKey, wanted);
                domain.SetData(RunnerKey, modName);
                runner = modName;
                return true;
            }
        }


        const string PrefKey = "Mods.BattletechUCU.Coop.Mode.";

        /// <summary>Every mode is always available (owner, 2026-12-12: the MODES switches are gone): a switch an older
        /// version kept in PlayerPrefs is forgotten so it can't keep a mode off.</summary>
        internal static void ForgetOldSwitches()
        {
            try
            {
                foreach (string mode in new[] { "Campaign", "Career", "Skirmish" }) // Skirmish: an old switch is forgotten too
                    if (UnityEngine.PlayerPrefs.HasKey(PrefKey + mode)) { UnityEngine.PlayerPrefs.DeleteKey(PrefKey + mode); Log.Info(mode + " co-op: an old OFF switch was forgotten (every mode is always on)"); }
                UnityEngine.PlayerPrefs.Save();
            }
            catch (Exception e) { Log.Error("could not forget the old co-op mode switches", e); }
        }

        /// <summary>Co-op is on for this mode in this game.</summary>
        public static bool On(CoopMode mode)
        {
            List<string> modes = Modes;
            if (modes == null) return false;
            lock (modes) return modes.Contains(mode.ToString());
        }

        public static bool On(bool career) => On(career ? CoopMode.Career : CoopMode.Campaign);

        /// <summary>The game loaded now is a mode with co-op on (Campaign or Career by the save; any mode at the main menu).</summary>
        public static bool OnForCurrentGame()
        {
            try
            {
                BattleTech.SimGameState sim = BattleTech.UnityGameInstance.BattleTechGame?.Simulation;
                if (sim != null) return On(sim.IsCareerMode());
            }
            catch { }
            return On(CoopMode.Campaign) || On(CoopMode.Career);
        }
    }

    /// <summary>The "Settings" object of mod.json.</summary>
    public sealed class ModSettings
    {
        /// <summary>Campaign co-op.</summary>
        public bool CampaignCoop = true;

        /// <summary>Career co-op.</summary>
        public bool CareerCoop = true;

        /// <summary>With a party (Party.Formed), a battle save the host loads reopens co-op, so the party can join it.</summary>
        public bool BattleSavesAreCoop = true;

        /// <summary>The most players in a session, the host included (2-4; UCU's limit is 4).</summary>
        public int MaxPlayers = 4;

        /// <summary>When the host loads a different save (another campaign, or Campaign to Career), the guests load it fresh.</summary>
        public bool FollowHostAcrossSaves = true;

        /// <summary>With a party (Party.Formed), loading a save on the ship starts hosting by itself, so the party follows.</summary>
        public bool AutoHost = true;

        /// <summary>The Steam lobby opens at the main menu, so a friend can be invited (Steam's Invite to Game) before a save
        /// is loaded; an accepted invite waits until the host loads one.</summary>
        public bool InviteFromMainMenu = true;

        /// <summary>A join request from a player the host admitted before (UCU "always allow", or a party entry) is let in
        /// without asking; anyone new goes through UCU's own approval. Banned players are refused.</summary>
        public bool AutoAcceptJoins = true;

        /// <summary>Guest: after accepting an invite, how many seconds to keep trying to reach a host who hasn't loaded a save yet.</summary>
        public int WaitForHostSeconds = 300;

        /// <summary>Guest: when the connection to a Steam host drops (not when you leave, are removed, or the host closes the
        /// campaign), rejoin the same host by itself from the main menu, trying for up to WaitForHostSeconds.</summary>
        public bool AutoRejoin = true;

        /// <summary>With a party, a contract the host launches while hosting with nobody connected starts as a co-op battle,
        /// so a friend can still join it mid-battle (as an observer until the next drop).</summary>
        public bool HostedBattlesAreCoop = true;

        /// <summary>PLAYERS: the players icon in the upper-right corner.</summary>
        public bool ShowPlayersOverlay = true;
    }
}
