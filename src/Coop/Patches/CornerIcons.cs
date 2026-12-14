using BattleTech;
using BattleTech.UI;
using UnityEngine;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The three icons in the upper-right corner, side by side, drawn bare (no box or border): left to right the players icon
    /// (PLAYERS), the cog (CO-OP SETTINGS) and the chat icon (the LOG on and off) in the corner (MOD7-T54) (owner, 2026-12-12: "put Party and Settings in the upper right
    /// corner side by side"; "put them RIGHT in the corner, 0px offset"). Each toggles the one window: a click opens its
    /// page, a second click closes it, a click on the other switches to its page. Invisible, and taking no clicks, until
    /// the mouse is in the 64x20 px area around them (owner, 2026-12-12: "invisible until you hover over a container around
    /// them which is exactly 40px x 20px so it doesnt mess with the UI at all unless you actively want to mess with those
    /// settings"); while their window is open they stay drawn.
    /// </summary>
    internal static class CornerIcons
    {
        /// <summary>The gap between two icons (owner, 2026-12-12: "lets make it 64x20 and put 2px gap between the buttons").</summary>
        internal const float Gap = 2f;

        /// <summary>The 64x20 px area the three icons live in: three 20 px icons and two 2 px gaps (owner, 2026-12-12). In
        /// battle it sits just below the game's own top-right buttons (retreat and menu), right edges lined up, because
        /// a mouse in the screen's corner scrolls the battle camera (owner, 2026-12-12, MOD7-T59: "put the button row below
        /// and aligned right, it starts scrolling as soon as I go that far to the upper right"). Elsewhere: the corner.</summary>
        internal static Rect Area
        {
            get
            {
                Rect? below = BelowGameButtons();
                return below ?? new Rect(Screen.width - 64, 0, 64, 20);
            }
        }

        static CombatHUDRetreatEscMenu _menu;
        static float _menuLookedAt = -10f;
        static Rect? _below;
        static int _belowFrame = -1;

        /// <summary>In battle: the 64x20 area under the game's retreat and menu buttons, right-aligned with them; else null.</summary>
        static Rect? BelowGameButtons()
        {
            if (_belowFrame == Time.frameCount) return _below;
            _belowFrame = Time.frameCount;
            _below = null;
            try
            {
                if (UnityGameInstance.BattleTechGame?.Combat == null) { _menu = null; return null; }
                if (_menu == null && Time.realtimeSinceStartup - _menuLookedAt > 1f)
                {
                    _menuLookedAt = Time.realtimeSinceStartup;
                    _menu = Object.FindObjectOfType<CombatHUDRetreatEscMenu>();
                }
                if (_menu == null) return null;
                float right = float.MinValue, bottom = float.MinValue;
                foreach (var button in new Component[] { _menu.RetreatButton, _menu.EscapeButton, _menu.MenuButton })
                {
                    if (button == null || !button.gameObject.activeInHierarchy) continue;
                    if (!(button.transform is RectTransform rt)) continue;
                    Rect sr = ScreenRect(rt);
                    right = Mathf.Max(right, sr.xMax);
                    bottom = Mathf.Max(bottom, sr.yMax);
                }
                if (right == float.MinValue || right <= 64 || bottom < 0 || bottom > Screen.height / 2f) return null;
                _below = new Rect(Mathf.Round(right) - 64, Mathf.Round(bottom) + 4, 64, 20);
            }
            catch { _below = null; }
            return _below;
        }

        /// <summary>The mouse is in that area: show the icons.</summary>
        internal static bool Pointed => Area.Contains(Event.current.mousePosition);

        /// <summary>Every corner icon is 20x20 px (owner, 2026-12-12: "they can be 20x20").</summary>
        internal const float IconSize = 20f;

        // Left to right: players, cog, chat. The chat icon sits right in the corner (owner, 2026-12-12, MOD7-T54: "the Chat
        // icon was supposed to be on the far right").

        /// <summary>The chat icon, in the upper-right corner.</summary>
        internal static Rect Chat(Texture2D chat, Texture2D players, Texture2D cog) { Rect a = Area; return new Rect(a.xMax - chat.width, a.y, chat.width, chat.height); }

        /// <summary>The cog, 2 px left of the chat icon.</summary>
        internal static Rect Cog(Texture2D cog) { Rect a = Area; return new Rect(a.xMax - IconSize - Gap - cog.width, a.y, cog.width, cog.height); }

        /// <summary>The players icon, 2 px left of the cog.</summary>
        internal static Rect Players(Texture2D players, Texture2D cog) =>
            new Rect(Area.xMax - IconSize - Gap - cog.width - Gap - players.width, Area.y, players.width, players.height);

        /// <summary>A uGUI element's rectangle on screen, in GUI coordinates (y down).</summary>
        internal static Rect ScreenRect(RectTransform rt)
        {
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (Vector3 c in corners)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, c);
                float gy = Screen.height - sp.y; // GUI y runs down
                x0 = Mathf.Min(x0, sp.x); x1 = Mathf.Max(x1, sp.x); y0 = Mathf.Min(y0, gy); y1 = Mathf.Max(y1, gy);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>The chat icon's click: the LOG (and its chat) on or off (owner, 2026-12-12: "the chat button turns the log
        /// on and off"; the LOG WINDOW switch in CO-OP SETTINGS is gone).</summary>
        internal static void ToggleLog() => BattleLog.LogPanel.Shown = !BattleLog.LogPanel.Shown;

        /// <summary>Draws the bare icon at r, a little dimmer unless pointed at; true when it is clicked.</summary>
        internal static bool Draw(Rect r, Texture2D icon)
        {
            Event e = Event.current;
            bool over = r.Contains(e.mousePosition);
            Color was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, over ? 1f : 0.9f);
            GUI.DrawTexture(r, icon, ScaleMode.StretchToFill, true);
            GUI.color = was;
            if (e.type == EventType.MouseDown && e.button == 0 && over) { e.Use(); return true; }
            return false;
        }
    }
}
