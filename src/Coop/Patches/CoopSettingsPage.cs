using System;
using System.Linq;
using BattleTech;
using BattleTech.Network;
using BattleTech.Network.Server;
using UnityEngine;

using Mods.BattletechUCU.Coop.BattleLog;
using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The mod's settings, the SEAMLESS COOP screen's page (owner, 2026-12-12: "all settings properly organized in one
    /// simple screen"): OPEN MANUAL; LOG WINDOW (the log on or off); TEXT SIZE; SKIP INTROS; and for the host the CHEATS,
    /// three a row, one click each: REPAIR ALL on the ship; KILL ON HIT (a switch), WIN MISSION and RESTOCK ALL AMMO in
    /// battle. Kept in PlayerPrefs at once (no SAVE needed). Drawn by SeamlessCoopScreen.
    /// To add a switch: a Check("NAME", value, toggle) row under its Title. To add a cheat: an entry in the `cheats` list
    /// (see the README's "Extending the mod").
    /// </summary>
    internal static class CoopSettingsPage
    {
        static float _setScroll, _setTotal;
        static GUIStyle _infoTitle, _infoText;
        static int _infoFont;

        /// <summary>Draws the page into area (screen pixels), at font size font.</summary>
        internal static void Draw(Rect area, int font, Event e)
        {
            if (_infoText == null || _infoFont != font) { _infoFont = font; _infoText = null; }
            if (_infoText == null)
            {
                _infoText = new GUIStyle { font = GameLook.Font, fontSize = Mathf.RoundToInt(font * 0.9f), wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft, normal = { textColor = GameLook.Text } };
                _infoTitle = new GUIStyle(_infoText) { fontStyle = FontStyle.Bold, normal = { textColor = CoopLook.Amber } };
            }
            var chip = new GUIStyle(_infoText) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            var label = new GUIStyle(_infoText) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            if (e.type == EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                _setScroll = Mathf.Clamp(_setScroll + e.delta.y * font * 1.2f, 0, Mathf.Max(0, _setTotal - area.height));
                e.Use();
            }
            var inner = new Rect(area.x + 10, area.y + 6, area.width - 20, area.height - 10);
            if (inner.width < 60 || inner.height <= 0) return;
            float rowH = Mathf.Ceil(font * 1.7f), labelW = Mathf.Min(inner.width * 0.42f, font * 12f);
            GUI.BeginGroup(inner);
            float y = -_setScroll;

            void Title(string t) { GUI.Label(new Rect(0, y, inner.width, rowH), t, _infoTitle); y += rowH; }
            // One row: a label, then chips side by side; the chosen one lit. Click a chip to choose it.
            void Chips(string name, string[] options, int chosen, Action<int> pick)
            {
                GUI.Label(new Rect(0, y, labelW, rowH), name, label);
                float x = labelW, w = Mathf.Max(font * 2.6f, (inner.width - labelW) / Mathf.Max(1, options.Length) - 4);
                for (int i = 0; i < options.Length; i++)
                {
                    var r = new Rect(x, y + 2, w, rowH - 4);
                    bool on = i == chosen;
                    GameLook.Box(r, on ? new Color(CoopLook.Amber.r, CoopLook.Amber.g, CoopLook.Amber.b, 0.9f) : new Color(0, 0, 0, 0.3f));
                    GameLook.Outline(r, on ? Color.white : GameLook.Line, 1);
                    chip.normal.textColor = on ? Color.black : GameLook.Text;
                    GUI.Label(r, options[i], chip);
                    if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { int k = i; pick(k); e.Use(); }
                    x += w + 4;
                }
                y += rowH;
            }
            void Check(string name, bool on, Action flip)
            {
                var box = new Rect(labelW, y + rowH * 0.2f, rowH * 0.6f, rowH * 0.6f);
                GUI.Label(new Rect(0, y, labelW, rowH), name, label);
                GameLook.Box(box, on ? CoopLook.Amber : new Color(0, 0, 0, 0.3f));
                GameLook.Outline(box, on ? Color.white : GameLook.Line, 1);
                if (e.type == EventType.MouseDown && e.button == 0 && new Rect(0, y, labelW + box.width + 8, rowH).Contains(e.mousePosition)) { flip(); e.Use(); }
                y += rowH;
            }

            Title("MANUAL");
            {
                var r = new Rect(labelW, y + 2, Mathf.Max(font * 9f, inner.width - labelW), rowH - 4);
                GUI.Label(new Rect(0, y, labelW, rowH), "HOW CO-OP WORKS", label);
                GameLook.Box(r, new Color(0, 0, 0, 0.3f));
                GameLook.Outline(r, GameLook.Line, 1);
                chip.normal.textColor = GameLook.Text;
                GUI.Label(r, "OPEN MANUAL", chip);
                if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); SeamlessCoopScreen.Close(); CoopManual.Show(); } // the MANUAL is a game popup: under this window it was hidden
                y += rowH * 1.4f;
            }
            Title("WINDOWS");
            var sizes = CoopRules.TextSizeSteps;
            Chips("TEXT SIZE", sizes.Select(p => p + "%").ToArray(), CoopRules.NearestTextSizeStep(PanelOptions.TextSize), i => PanelOptions.TextSize = sizes[i]);
            y += rowH * 0.4f;
            Title("LOG");
            if (LogWindow.Allowed) Check("LOG WINDOW", LogPanel.Shown, () => LogPanel.Shown = !LogPanel.Shown);
            y += rowH * 0.4f;
            Title("GAME");
            Check("SKIP INTROS", SkipIntros.On, () => SkipIntros.On = !SkipIntros.On);

            // The host's escape hatches (moved here from the COOP window, owner 2026-12-12). One click runs each.
            GameInstance game = UnityGameInstance.BattleTechGame;
            bool host = CampaignSessionHost.Active != null || !CampaignPermissions.IsClient;
            if (host && (game?.Combat != null || game?.Simulation != null))
            {
                y += rowH * 0.4f;
                Title("CHEATS (HOST)");
                // Three a row, a gap between, one click runs it (owner, 2026-12-12: "fixed to 3 per row with buffer between,
                // and single click is enough"). The window closes first, so the result shows on the game's screen.
                var cheats = new System.Collections.Generic.List<(string name, Action run)>();
                if (game.Combat != null)
                {
                    cheats.Add(("KILL ON HIT", () => KillOnHit.Toggle(game.Combat)));
                    cheats.Add(("WIN MISSION", () => WinMission.Win(game.Combat, "SEAMLESS COOP")));
                    cheats.Add(("RESTOCK ALL AMMO", () => RestockAmmo.Run(game.Combat)));
                }
                else cheats.Add(("REPAIR ALL", RepairAll.Run));
                float gap = font * 0.8f, bw = (inner.width - 2 * gap) / 3f, bh = rowH - 4;
                for (int i = 0; i < cheats.Count; i++)
                {
                    var (name, run) = cheats[i];
                    var r = new Rect((i % 3) * (bw + gap), y + 2 + (i / 3) * (rowH + gap * 0.5f), bw, bh);
                    bool armed = name == "KILL ON HIT" && KillOnHit.On; // a switch: amber and ON while on
                    bool over = r.Contains(e.mousePosition);
                    GameLook.Box(r, new Color(0, 0, 0, over ? 0.5f : 0.3f));
                    GameLook.Outline(r, armed ? CoopLook.Amber : over ? Color.white : GameLook.Line, 1);
                    chip.normal.textColor = armed ? CoopLook.Amber : GameLook.Text;
                    GUI.Label(r, name == "KILL ON HIT" ? name + (armed ? ": ON" : ": OFF") : name, chip);
                    if (e.type == EventType.MouseDown && e.button == 0 && over) { e.Use(); if (name != "KILL ON HIT") SeamlessCoopScreen.Close(); run(); }
                }
                y += ((cheats.Count + 2) / 3) * (rowH + gap * 0.5f);
            }
            GUI.EndGroup();
            _setTotal = y + _setScroll + 6;

        }

    }
}
