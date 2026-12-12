using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// COOP > JOIN BY ADDRESS at the main menu (MOD7-T5): join a host by its address instead of a Steam invite, UCU's own
    /// Direct Address (the host's party opens it for every hosted game). UCU's browser held it behind the MULTIPLAYER
    /// button, which COOP replaces, so without this a friend could only come in by a Steam invite. Opens UCU's campaign
    /// (or career) browser with the game's own command, then UCU's DIRECT ADDRESS popup: type the host's address (or
    /// SteamID), e.g. 127.0.0.1 for a second copy of the game on the same PC (tools\second-player.ps1), or a LAN address.
    /// </summary>
    internal static class JoinByAddress
    {
        static readonly Type Browser = AccessTools.TypeByName("BattleTech.UI.GameBrowser"); // a Unity type: by name
        static readonly MethodInfo Popup = Browser == null ? null : AccessTools.Method(Browser, "ShowDirectAddressPopup");
        static float _until;

        internal static void Open(BattleTech.UI.MainMenu menu, bool career)
        {
            if (menu == null) return;
            Log.Info("COOP: join by address (" + (career ? "career" : "campaign") + ")");
            menu.ReceiveButtonPress(career ? "Career_Multiplayer" : "Campaign_Multiplayer"); // UCU's browser, campaign mode
            _until = Time.unscaledTime + 10f; // it opens after the profile check: the popup follows (Tick)
        }

        /// <summary>Every frame (Invite.Tick): once UCU's browser is up, its DIRECT ADDRESS popup.</summary>
        internal static void Tick()
        {
            if (_until == 0f) return;
            if (Time.unscaledTime > _until) { _until = 0f; Log.Info("join by address: UCU's browser didn't open"); return; }
            try
            {
                var open = Browser == null ? null : UnityEngine.Object.FindObjectOfType(Browser) as Component;
                if (open == null || !open.gameObject.activeInHierarchy) return;
                _until = 0f;
                Popup.Invoke(open, null);
            }
            catch (Exception e) { _until = 0f; Log.Error("could not open UCU's DIRECT ADDRESS popup; its Join by address is in the browser", e); }
        }
    }
}
