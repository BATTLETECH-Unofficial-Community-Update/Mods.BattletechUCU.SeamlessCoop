using UnityEngine;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The two icons in the upper-right corner, side by side, drawn bare (no box or border): the cog (SEAMLESS COOP) in the
    /// corner and the players icon (PLAYERS) just left of it (owner, 2026-12-12: "put Party and Settings in the upper right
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

        /// <summary>The 64x20 px area in the upper-right corner the three icons live in: three 20 px icons and two 2 px gaps
        /// (owner, 2026-12-12).</summary>
        internal static Rect Area => new Rect(Screen.width - 64, 0, 64, 20);

        /// <summary>The mouse is in that area: show the icons.</summary>
        internal static bool Pointed => Area.Contains(Event.current.mousePosition);

        /// <summary>The cog, in the upper-right corner.</summary>
        internal static Rect Cog(Texture2D cog) => new Rect(Screen.width - cog.width, 0, cog.width, cog.height);

        /// <summary>The players icon, 2 px left of the cog.</summary>
        internal static Rect Players(Texture2D players, Texture2D cog) =>
            new Rect(Screen.width - cog.width - Gap - players.width, 0, players.width, players.height);

        /// <summary>The chat icon, 2 px left of the players icon.</summary>
        internal static Rect Chat(Texture2D chat, Texture2D players, Texture2D cog) =>
            new Rect(Screen.width - cog.width - Gap - players.width - Gap - chat.width, 0, chat.width, chat.height);

        /// <summary>The chat icon's click: the LOG (and its chat) on or off (owner, 2026-12-12: "the chat button turns the log
        /// on and off"; the LOG WINDOW switch in SEAMLESS COOP is gone).</summary>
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
