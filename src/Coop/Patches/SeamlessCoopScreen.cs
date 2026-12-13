using System;
using UnityEngine;
using UnityEngine.UI;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// SEAMLESS COOP: the mod's one settings page in a window of its own (owner, 2026-12-12: "all settings properly
    /// organized in one simple screen"; "a cog icon next to the party icon that pops up the stand alone Seamless Coop
    /// settings screen"), opened by the cog in the upper-right corner (drawn by CornerMenu), on the ship and in missions only.
    /// Nothing is added to the main menu or the game's Settings ("main menu remains untouched").
    /// It draws CoopSettingsPage in a centred window over a dimmed game;
    /// CLOSE or ESC closes it. The chat is the LOG, the icon in the lower left.
    ///
    /// PLAYERS, the party (invites, YOUR ADDRESS, kick, who controls which Mech), opens in the same window (owner,
    /// 2026-12-12: "make PARTY window open in the same style as the SEAMLESS COOP SETTINGS popup, that way you can more
    /// easily work with it and rearrange who own what mechs once deployed"), from the players icon in the upper right.
    /// Both icons stay drawn over the window and toggle it.
    /// </summary>
    internal sealed class SeamlessCoopScreen : MonoBehaviour
    {
        static SeamlessCoopScreen _instance;
        bool _open;
        bool _players; // which page: PLAYERS, else the settings
        string _openedOn;
        Texture2D _playersIcon;
        GameObject _catcher;
        Texture2D _cog, _chat;
        GUIStyle _title, _button;
        int _font;

        internal static bool IsOpen => _instance != null && _instance._open;

        /// <summary>Where the icons and this window are: the ship and missions, and the main menu with InviteFromMainMenu (a
        /// party can form there); never over a loading screen.</summary>
        internal static bool Allowed(BattleTech.GameInstance game) =>
            game != null && !Unity.LoadingCurtainUp() && (game.Simulation != null || game.Combat != null || CoopCore.Settings.InviteFromMainMenu);

        /// <summary>The settings page; a second click on the cog closes it.</summary>
        internal static void Open() => Show(players: false);

        /// <summary>The PLAYERS page; a second click on the players icon closes it.</summary>
        internal static void OpenPlayers() => Show(players: true);

        /// <summary>An icon's click: open its page, or close the window if that page is already showing.</summary>
        static void Toggle(bool players)
        {
            if (IsOpen && _instance._players == players) Close();
            else Show(players);
        }

        static void Show(bool players)
        {
            try
            {
                if (_instance == null)
                {
                    var go = new GameObject("Mods.BattletechUCU.SeamlessCoop.Screen");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<SeamlessCoopScreen>();
                }
                PlayersOverlay.CancelDrag();
                _instance._open = true;
                _instance._players = players;
                _instance._openedOn = PlayersOverlay.ScreenKey;
                Log.Info((players ? "PLAYERS" : "SEAMLESS COOP") + " opened");
            }
            catch (Exception e) { Log.Error("could not open SEAMLESS COOP", e); }
        }

        internal static void Close()
        {
            if (_instance == null || !_instance._open) return;
            _instance._open = false;
            _instance.Catch(false);
            PlayersOverlay.CancelDrag();
            Log.Info((_instance._players ? "PLAYERS" : "SEAMLESS COOP") + " closed");
        }

        void OnGUI()
        {
            if (!_open) { Catch(false); return; }
            try
            {
                // On the ship and in missions only; a new screen (ship, lance, battle) or a loading screen closes it.
                BattleTech.GameInstance game = BattleTech.UnityGameInstance.BattleTechGame;
                if (!Allowed(game) || PlayersOverlay.ScreenKey != _openedOn)
                { Close(); return; }
                Catch(true);
                CoopLook.Begin();
                GUI.depth = -80;
                Event e = Event.current;
                int font = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 55f, 13, 28));
                if (_title == null || _font != font)
                {
                    _font = font;
                    _title = new GUIStyle(CoopLook.Label) { fontSize = Mathf.RoundToInt(font * 1.5f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = CoopLook.Amber } };
                    _button = new GUIStyle(CoopLook.Button) { fontSize = font };
                }
                var screen = new Rect(0, 0, Screen.width, Screen.height);
                GameLook.Box(screen, new Color(0, 0, 0, 0.6f)); // the game behind, dimmed
                float w = Mathf.Min(Screen.width * 0.6f, font * 48f), h = Screen.height * 0.8f;
                var panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
                GameLook.Box(panel, new Color(GameLook.Panel.r, GameLook.Panel.g, GameLook.Panel.b, 0.97f));
                GameLook.Outline(panel, new Color(1f, 1f, 1f, 0.25f), 1);
                // The head: the title and CLOSE share one margin from the window's edges (owner, 2026-12-12: "fix the offset
                // of the close button").
                float pad = font * 0.8f, bw = font * 7f, bh = font * 1.9f, headH = bh + 2 * pad;
                GUI.Label(new Rect(panel.x + pad, panel.y + pad, panel.width - 3 * pad - bw, bh), _players ? "PLAYERS" : "SEAMLESS COOP", _title);
                bool close = CoopLook.Btn(new Rect(panel.xMax - pad - bw, panel.y + pad, bw, bh), "CLOSE", true, false, _button);
                var body = new Rect(panel.x + pad, panel.y + headH, panel.width - 2 * pad, panel.height - headH - pad);
                if (_players) PlayersOverlay.Draw(body, Mathf.RoundToInt(font * BattleLog.PanelOptions.TextScale));
                else CoopSettingsPage.Draw(body, font, e);
                // Both icons stay in their corners over the window and toggle it (owner, 2026-12-12: "dont make players and
                // settings icons dissappear they are toggleable").
                if (_cog == null) _cog = BattleLog.LogPanel.HexIcon(CoopRules.SettingsIcon);
                if (_playersIcon == null) _playersIcon = BattleLog.LogPanel.HexIcon(CoopRules.PlayersIcon);
                bool cog = CornerIcons.Draw(CornerIcons.Cog(_cog), _cog);
                bool party = CornerIcons.Draw(CornerIcons.Players(_playersIcon, _cog), _playersIcon);
                if (_chat == null) _chat = BattleLog.LogPanel.HexIcon(CoopRules.ChatIcon);
                bool chat = CornerIcons.Draw(CornerIcons.Chat(_chat, _playersIcon, _cog), _chat);
                if (chat) { CornerIcons.ToggleLog(); Close(); return; } // the log shows under no window: close it to show the change
                if (cog || party) { Toggle(players: party); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); close = true; }
                // Nothing under the window takes the mouse while it is open.
                if (e.isMouse || e.type == EventType.ScrollWheel) e.Use();
                if (close) Close();
            }
            catch (Exception ex)
            {
                _open = false;
                Catch(false);
                Log.Error("SEAMLESS COOP failed and closed", ex);
            }
        }

        /// <summary>
        /// A full-screen, invisible uGUI image while the window is open: IMGUI's Event.Use stops only IMGUI, so without it a
        /// click on a setting also pressed the game's own button under it (the ship's rooms, the battle HUD). The same
        /// way Shared's FloatingPanel keeps clicks off the game.
        /// </summary>
        void Catch(bool on)
        {
            try
            {
                if (_catcher == null && on)
                {
                    _catcher = new GameObject("Mods.BattletechUCU.SeamlessCoop.Screen.ClickCatcher");
                    DontDestroyOnLoad(_catcher);
                    Canvas canvas = _catcher.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 31998; // under the game's popups (the MANUAL opens over this window's place)
                    _catcher.AddComponent<GraphicRaycaster>();
                    var area = new GameObject("Area");
                    area.transform.SetParent(_catcher.transform, false);
                    Image image = area.AddComponent<Image>();
                    image.color = new Color(0, 0, 0, 0);
                    image.raycastTarget = true;
                    RectTransform rt = image.rectTransform;
                    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
                if (_catcher != null && _catcher.activeSelf != on) _catcher.SetActive(on);
            }
            catch (Exception e) { Log.Error("SEAMLESS COOP: could not keep clicks off the game", e); }
        }
    }
}