using System;
using UnityEngine;
using UnityEngine.UI;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// PLAYERS, the party (invites, YOUR ADDRESS, kick, who is waiting), in a centred window over a dimmed game, opened by
    /// the players icon in the upper-right corner (CornerMenu); a second click, CLOSE or ESC closes it. On the ship, in
    /// missions and on the main menu with InviteFromMainMenu (a party forms there); never over a loading screen.
    /// </summary>
    internal sealed class PlayersScreen : MonoBehaviour
    {
        static PlayersScreen _instance;
        bool _open;
        string _openedOn;
        Texture2D _playersIcon;
        GameObject _catcher;
        GUIStyle _title, _button;
        int _font;

        internal static bool IsOpen => _instance != null && _instance._open;

        /// <summary>Where the icons and this window are: the ship and missions, and the main menu with InviteFromMainMenu (a
        /// party can form there); never over a loading screen.</summary>
        internal static bool Allowed(BattleTech.GameInstance game) =>
            game != null && !Unity.LoadingCurtainUp() && (game.Simulation != null || game.Combat != null || CoopCore.Settings.InviteFromMainMenu);

        /// <summary>The players icon's click: open the window, or close it if it is open.</summary>
        internal static void Toggle()
        {
            if (IsOpen) Close();
            else Show();
        }

        static void Show()
        {
            try
            {
                if (_instance == null)
                {
                    var go = new GameObject("Mods.BattletechUCU.SeamlessCoop.Screen");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<PlayersScreen>();
                }
                _instance._open = true;
                _instance._openedOn = PlayersOverlay.ScreenKey;
                Log.Info("PLAYERS opened");
            }
            catch (Exception e) { Log.Error("could not open PLAYERS", e); }
        }

        internal static void Close()
        {
            if (_instance == null || !_instance._open) return;
            _instance._open = false;
            _instance.Catch(false);
            Log.Info("PLAYERS closed");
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
                GUI.Label(new Rect(panel.x + pad, panel.y + pad, panel.width - 3 * pad - bw, bh), "PLAYERS", _title);
                bool close = CoopLook.Btn(new Rect(panel.xMax - pad - bw, panel.y + pad, bw, bh), "CLOSE", true, false, _button);
                var body = new Rect(panel.x + pad, panel.y + headH, panel.width - 2 * pad, panel.height - headH - pad);
                PlayersOverlay.Draw(body, font);
                // The players icon stays in its corner over the window and toggles it.
                if (_playersIcon == null) _playersIcon = CornerIcons.HexIcon(CoopRules.PlayersIcon);
                if (CornerIcons.Draw(CornerIcons.Players(_playersIcon), _playersIcon)) { Close(); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); close = true; }
                // Nothing under the window takes the mouse while it is open.
                if (e.isMouse || e.type == EventType.ScrollWheel) e.Use();
                if (close) Close();
            }
            catch (Exception ex)
            {
                _open = false;
                Catch(false);
                Log.Error("PLAYERS failed and closed", ex);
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
                    canvas.sortingOrder = 31998; // under the game's popups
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
            catch (Exception e) { Log.Error("PLAYERS: could not keep clicks off the game", e); }
        }
    }
}