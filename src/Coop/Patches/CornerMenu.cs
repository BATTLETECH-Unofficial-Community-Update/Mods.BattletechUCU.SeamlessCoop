using System;
using System.Reflection;
using BattleTech;
using HarmonyLib;
using UnityEngine;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The players icon in the upper-right corner opens PLAYERS, the party (PlayersOverlay draws it in PlayersScreen). On
    /// the ship, in missions and, with InviteFromMainMenu, on the main menu; never over a loading screen. A bare icon,
    /// invisible until the mouse is in its 20x20 px corner (CornerIcons.Area).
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
                Log.Info("PLAYERS ready: the players icon in the upper right");
            }
            catch (Exception e) { _failed = true; Log.Error("could not create PLAYERS", e); }
        }

        static bool Showing(GameInstance game) => PlayersScreen.Allowed(game) && !PlayersScreen.IsOpen;

        static Texture2D _players;

        void OnGUI()
        {
            try
            {
                GameInstance game = UnityGameInstance.BattleTechGame;
                if (!Showing(game) || !PlayersOverlay.Exists || !CornerIcons.Pointed) return; // hidden until pointed at
                GameLook.Begin();
                GUI.depth = -50;
                if (_players == null) _players = CornerIcons.HexIcon(CoopRules.PlayersIcon);
                if (CornerIcons.Draw(CornerIcons.Players(_players), _players)) PlayersScreen.Toggle();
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
