using System;
using System.Reflection;
using BattleTech;
using HarmonyLib;
using UnityEngine;

using Mods.BattletechUCU.Coop.BattleLog;
using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The three icons in the upper-right corner, side by side (owner, 2026-12-12): the chat icon turns the LOG on and off,
    /// the players icon opens PLAYERS, the party
    /// (who is here, which lance slots M1-M4 each controls, KICK, STEAM INVITE, YOUR ADDRESS; PlayersOverlay draws it), and
    /// the cog (between it and the chat icon in the corner) opens SEAMLESS COOP, the settings. Both open in the same centred window
    /// (SeamlessCoopScreen: "make PARTY window open in the same style as the SEAMLESS COOP SETTINGS popup"), which draws
    /// the icons itself while it is open. On the ship, in missions and on the main menu (InviteFromMainMenu: a party forms
    /// there), never over a loading screen (SeamlessCoopScreen.Allowed). Bare icons, no box or border, and invisible until
    /// the mouse is in their 64x20 px corner (CornerIcons.Area).
    /// </summary>
    internal sealed class CornerMenu : MonoBehaviour
    {
        static CornerMenu _instance;
        static bool _failed;

        internal static void Ensure()
        {
            if (_instance != null || _failed || !CoopCore.Settings.ShowPlayersOverlay) return;
            try
            {
                var go = new GameObject("Mods.BattletechUCU.SeamlessCoop.CornerMenu");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<CornerMenu>();
                Log.Info("PLAYERS ready: the chat icon, the players icon and the cog side by side in the upper right, on the ship and in missions");
            }
            catch (Exception e) { _failed = true; Log.Error("could not create PLAYERS", e); }
        }

        /// <summary>On the ship, in missions and, with InviteFromMainMenu, on the main menu (owner, 2026-12-12: "invite from menu
        /// is okay now since its just forming that connection with a user, as long as that can survive loading a map"), not
        /// over a loading screen; while the window is open it draws the icons itself.</summary>
        static bool Showing(GameInstance game) => SeamlessCoopScreen.Allowed(game) && !SeamlessCoopScreen.IsOpen;

        static Texture2D _cog, _players, _chat;

        void OnGUI()
        {
            try
            {
                GameInstance game = UnityGameInstance.BattleTechGame;
                if (game?.Combat != null && Event.current.type == EventType.Repaint) { GameLook.Begin(); PortraitNames.Draw(); } // MOD7-T60
                if (!Showing(game) || !PlayersOverlay.Exists || !CornerIcons.Pointed) return; // hidden until pointed at
                GameLook.Begin();
                GUI.depth = -50;
                if (_cog == null) _cog = LogPanel.HexIcon(CoopRules.SettingsIcon);
                if (_players == null) _players = LogPanel.HexIcon(CoopRules.PlayersIcon);
                if (CornerIcons.Draw(CornerIcons.Cog(_cog), _cog)) SeamlessCoopScreen.Open();
                if (CornerIcons.Draw(CornerIcons.Players(_players, _cog), _players)) SeamlessCoopScreen.OpenPlayers();
                if (_chat == null) _chat = LogPanel.HexIcon(CoopRules.ChatIcon);
                if (CornerIcons.Draw(CornerIcons.Chat(_chat, _players, _cog), _chat)) CornerIcons.ToggleLog();
            }
            catch (Exception ex)
            {
                _failed = true;
                enabled = false;
                Log.Error("PLAYERS failed and is off for this session", ex);
            }
        }
    }
}
