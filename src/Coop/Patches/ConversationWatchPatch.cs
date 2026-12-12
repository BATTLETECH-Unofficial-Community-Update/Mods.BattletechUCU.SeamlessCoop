using System;
using System.Linq;
using System.Reflection;
using BattleTech.Network;
using BattleTech.Network.Server;
using BattleTech.Network.Server.Sessions;
using HarmonyLib;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// Player 2 watches conversations (GuestWatchesConversations). UCU plays the host's conversations and videos on the
    /// friend's screen and, with the full grant this mod gives, lets the friend pick answers too. Now the friend's answer
    /// clicks do nothing (a short note says why) and the scene follows the host's choices; the host's game also refuses a
    /// choice sent by an older or unpatched friend. Videos and the host's choices play for both as before.
    /// </summary>
    [HarmonyPatch]
    internal static class GuestConversationClickPatch
    {
        static readonly FieldInfo Replaying = AccessTools.Field(AccessTools.TypeByName("BattleTech.Network.Client.CampaignStoryClient"), "replaying");
        static readonly FieldInfo ApplyingTape = AccessTools.Field(AccessTools.TypeByName("BattleTech.Network.Client.CampaignStoryClient"), "applyingTape");
        internal static readonly MethodInfo Toast = AccessTools.Method(AccessTools.TypeByName("BattleTech.Network.Client.CampaignStoryClient"), "Toast");
        static DateTime _toldAt = DateTime.MinValue;

        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("BattleTech.Network.Client.CampaignStoryClient"), "InterceptOptionClick");

        static bool Prefix(ref bool __result)
        {
            try
            {
                // Solo test: acting as P2-P4 (Impersonate Player) you watch like a friend; only P1 picks answers.
                if (CoopRules.PretendPlayerWatches(CoopCore.Settings.ImpersonatePlayer, CoopCore.Settings.GuestWatchesConversations,
                        CampaignPermissions.IsClient, CyclePlayers.ActingPlayer))
                {
                    __result = true; // the click is taken: nothing happens
                    DateTime at = DateTime.UtcNow;
                    if ((at - _toldAt).TotalSeconds > 4)
                    {
                        _toldAt = at;
                        string who = CyclePlayers.NameOf(CyclePlayers.ActingPlayer);
                        Log.Info("conversation: " + who + " clicked an answer; refused (the host chooses)");
                        Toast?.Invoke(null, new object[] { CoopRules.PretendWatchText(who), new object[0] });
                    }
                    return false;
                }
                if (!CoopCore.Settings.GuestWatchesConversations || !CampaignPermissions.IsClient) return true;
                if (Replaying == null || !(bool)Replaying.GetValue(null)) return true; // not the host's conversation
                // UCU plays the host's choice on this screen by clicking that answer itself (CampaignStoryClient.DriveReplay,
                // applyingTape set): that click must go through, or the friend's conversation stops at the first choice.
                if (ApplyingTape == null || (bool)ApplyingTape.GetValue(null)) return true;
                __result = true; // the click is taken: nothing happens on the friend's screen
                DateTime now = DateTime.UtcNow;
                if ((now - _toldAt).TotalSeconds > 4)
                {
                    _toldAt = now;
                    Toast?.Invoke(null, new object[] { CoopRules.WatchConversationText, new object[0] });
                }
                return false;
            }
            catch (Exception e) { Log.Error("conversation watch failed; UCU handles the click", e); return true; }
        }
    }

    /// <summary>
    /// Ship events (the staff briefings and other "what do we do?" pop-ups) are the host's decisions too
    /// (GuestWatchesConversations, owner 2026-12-11: everyone watches the host's discussions). Host: a friend's choice is
    /// refused with the same note; closing the result stays free. UCU shows the event and its result on every screen.
    /// </summary>
    [HarmonyPatch]
    internal static class GuestEventChoicePatch
    {
        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("BattleTech.Network.Server.CampaignEventRequests"), "Apply");

        static bool Prefix(NetworkSession session, string args, ref string text, ref string reason, ref bool dirty, ref bool __result)
        {
            try
            {
                if (!CoopRules.RefuseGuestEventOp(CoopCore.Settings.GuestWatchesConversations, args)) return true;
                text = ""; dirty = false; reason = CoopRules.WatchConversationText; __result = false;
                Log.Info("refused " + CoopMenu.NameOf(session?.PlayerID) + "'s ship event choice: the host chooses");
                return false;
            }
            catch (Exception e) { Log.Error("event watch failed on the host; UCU takes the choice", e); return true; }
        }
    }

    /// <summary>Solo test: acting as P2-P4 (Impersonate Player) an event answer does nothing; P1 chooses.</summary>
    [HarmonyPatch(typeof(BattleTech.UI.SGEventPanel), "OnOptionSelected")]
    internal static class PretendEventChoicePatch
    {
        static DateTime _toldAt = DateTime.MinValue;

        static bool Prefix(BattleTech.UI.SGEventPanel __instance)
        {
            try
            {
                if (!__instance.CMP14InEventState) return true; // the result's CONTINUE: free
                if (!CoopRules.PretendPlayerWatches(CoopCore.Settings.ImpersonatePlayer, CoopCore.Settings.GuestWatchesConversations,
                        CampaignPermissions.IsClient, CyclePlayers.ActingPlayer)) return true;
                DateTime now = DateTime.UtcNow;
                if ((now - _toldAt).TotalSeconds > 4)
                {
                    _toldAt = now;
                    string who = CyclePlayers.NameOf(CyclePlayers.ActingPlayer);
                    Log.Info("ship event: " + who + " clicked an answer; refused (the host chooses)");
                    GuestConversationClickPatch.Toast?.Invoke(null, new object[] { CoopRules.PretendWatchText(who), new object[0] });
                }
                return false;
            }
            catch (Exception e) { Log.Error("event watch failed; the choice goes through", e); return true; }
        }
    }

    /// <summary>Host: a conversation choice from the friend is refused (the host chooses).</summary>
    [HarmonyPatch]
    internal static class GuestConversationChoicePatch
    {
        static readonly MethodInfo Refuse = AccessTools.Method(typeof(CampaignSessionHost), "RefuseRequest");

        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("BattleTech.Network.Server.CampaignStoryMirror"), "HandleChoose");

        static bool Prefix(CampaignSessionHost host, NetworkSession session, string id)
        {
            try
            {
                if (!CoopCore.Settings.GuestWatchesConversations || host == null) return true;
                Refuse.Invoke(host, new object[] { session, id, CoopRules.WatchConversationText });
                Log.Info("refused " + CoopMenu.NameOf(session?.PlayerID) + "'s conversation choice: the host chooses");
                return false;
            }
            catch (Exception e) { Log.Error("conversation watch failed on the host; UCU takes the choice", e); return true; }
        }
    }

    /// <summary>
    /// Main menu > CAMPAIGN and > CAREER: UCU adds a MULTIPLAYER button to each (its own campaign browser). This mod
    /// replaces co-op for both (Career runs on the same UCU session code as Campaign), so the button becomes COOP
    /// (HideMultiplayerButton): it opens the COOP introduction (HOW TO PLAY) with NEW and LOAD for that mode.
    /// UCU builds the button from the menu's own NEW button and wires it to its command, so the mod only changes the
    /// command and the label. Skirmish multiplayer is untouched.
    /// </summary>
    [HarmonyPatch(typeof(BattleTech.UI.MainMenu), "AddMultiplayerButton")]
    internal static class MainMenuCampaignMultiplayerPatch
    {
        internal const string CampaignCoop = "Campaign_Coop", CareerCoop = "Career_Coop";

        /// <summary>For the self test: the main menu's COOP buttons were put in place this game session.</summary>
        internal static bool CampaignAdded, CareerAdded;

        static void Prefix(ref string command)
        {
            if (!CoopCore.Settings.HideMultiplayerButton) return;
            if (command == "Campaign_Multiplayer" && CoopModes.On(CoopMode.Campaign)) command = CampaignCoop;
            else if (command == "Career_Multiplayer" && CoopModes.On(CoopMode.Career)) command = CareerCoop;
        }

        static void Postfix(UnityEngine.GameObject menu, string command)
        {
            if ((command != CampaignCoop && command != CareerCoop) || menu == null) return;
            try
            {
                UnityEngine.Transform button = menu.transform.Find("button-Multiplayer");
                if (button == null) return;
                button.gameObject.name = "button-Coop";
                Type text = AccessTools.TypeByName("BattleTech.UI.TMProWrapper.LocalizableText");
                MethodInfo set = AccessTools.Method(text, "SetText", new[] { typeof(string), typeof(object[]) });
                foreach (UnityEngine.Component label in button.GetComponentsInChildren(text, true))
                    if (label.name == "button_text") set.Invoke(label, new object[] { "COOP", new object[0] });
                if (command == CareerCoop) CareerAdded = true; else CampaignAdded = true;
                Log.Info("main menu: " + (command == CareerCoop ? "Career" : "Campaign") + " > MULTIPLAYER is now COOP");
            }
            catch (Exception e) { Log.Error("main menu: could not relabel the COOP button", e); }
        }
    }

    /// <summary>Main menu: the COOP buttons open the introduction instead of UCU's campaign browser.</summary>
    [HarmonyPatch(typeof(BattleTech.UI.MainMenu), "ReceiveButtonPress")]
    internal static class MainMenuCoopButtonPatch
    {
        static bool Prefix(BattleTech.UI.MainMenu __instance, string button)
        {
            if (button != MainMenuCampaignMultiplayerPatch.CampaignCoop && button != MainMenuCampaignMultiplayerPatch.CareerCoop) return true;
            bool career = button == MainMenuCampaignMultiplayerPatch.CareerCoop;
            try
            {
                if (CoopWindow.OpenIntro(career, __instance)) return false;
                CoopHelp.Show("COOP", CoopRules.IntroText(CoopCore.ProductName, CoopCore.ModVersion));
            }
            catch (Exception e) { Log.Error("main menu: could not open the COOP introduction", e); }
            return false;
        }
    }
}
