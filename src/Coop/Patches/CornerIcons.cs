using BattleTech;
using BattleTech.UI;
using UnityEngine;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The players icon in the upper-right corner, drawn bare (no box or border), invisible and taking no clicks until the
    /// mouse is in its 20x20 px area; while PLAYERS is open it stays drawn.
    /// </summary>
    internal static class CornerIcons
    {
        /// <summary>The 20x20 px area of the icon. In battle it sits just below the game's own top-right buttons (retreat
        /// and menu), right edges lined up, because a mouse in the screen's corner scrolls the battle camera. Elsewhere:
        /// the corner.</summary>
        internal static Rect Area
        {
            get
            {
                Rect? below = BelowGameButtons();
                return below ?? new Rect(Screen.width - IconSize, 0, IconSize, IconSize);
            }
        }

        static CombatHUDRetreatEscMenu _menu;
        static float _menuLookedAt = -10f;
        static Rect? _below;
        static int _belowFrame = -1;

        /// <summary>In battle: the icon's area under the game's retreat and menu buttons, right-aligned with them; else null.</summary>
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
                if (right == float.MinValue || right <= IconSize || bottom < 0 || bottom > Screen.height / 2f) return null;
                _below = new Rect(Mathf.Round(right) - IconSize, Mathf.Round(bottom) + 4, IconSize, IconSize);
            }
            catch (System.Exception e) { Log.ErrorOnce("could not place the players icon under the battle menu; it goes in the corner", e); _below = null; }
            return _below;
        }

        /// <summary>The mouse is in that area: show the icons.</summary>
        internal static bool Pointed => Area.Contains(Event.current.mousePosition);

        /// <summary>Every corner icon is 20x20 px (owner, 2026-12-12: "they can be 20x20").</summary>
        internal const float IconSize = 20f;

        /// <summary>The players icon.</summary>
        internal static Rect Players(Texture2D players) { Rect a = Area; return new Rect(a.xMax - players.width, a.y, players.width, players.height); }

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

        /// <summary>A texture from an icon of RRGGBBAA rows (CoopRules.HexIconPixel), point filtered: crisp at its own size.</summary>
        internal static Texture2D HexIcon(string[] icon)
        {
            int h = icon.Length, w = icon[0].Length / 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[(h - 1 - y) * w + x] = CoopRules.HexIconPixel(icon, x, y, out byte r, out byte g, out byte b, out byte al) ? new Color32(r, g, b, al) : new Color32(0, 0, 0, 0);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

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
