using System;
using System.Collections.Generic;
using BattleTech;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

using Mods.BattletechUCU.Coop.Patches;
using Mods.BattletechUCU.Shared;

using Look = Mods.BattletechUCU.Shared.GameLook;

namespace Mods.BattletechUCU.Coop.BattleLog
{
    /// <summary>Whether the battle log runs, and the one place that creates the mod's on-screen pieces (CornerMenu: the
    /// corner icons and their window; LogPanel: the log).</summary>
    internal static class LogWindow
    {
        static bool? _oldModLoaded;
        internal static bool Failed;

        /// <summary>The log runs: ShowBattleLog is on and the old separate BattleLog mod isn't loaded too (it would draw a
        /// second log; the player is told to remove it).</summary>
        internal static bool Allowed
        {
            get
            {
                if (!CoopCore.Settings.ShowBattleLog || Failed) return false;
                if (_oldModLoaded == null)
                {
                    _oldModLoaded = false;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                        if (a.GetType("Mods.BattletechUCU.BattleLog.BattleLogApi", false) != null) { _oldModLoaded = true; break; }
                    if (_oldModLoaded.Value)
                        Log.Error("the old Mods.BattletechUCU.BattleLog mod is installed too: SeamlessCoop's battle log is off. Remove that mod's folder from the Mods folder (the battle log is part of SeamlessCoop now).", null);
                }
                return !_oldModLoaded.Value;
            }
        }

        /// <summary>The mod's chat is the one chat: the log runs and is on. With the log off (its default) the game's own chat
        /// stays, so a party always has a chat (HideUcuChatPatch, CombatChatOffPatch, CombatChatMessagesOffPatch).</summary>
        internal static bool ChatIsOurs => Allowed && LogPanel.Shown;

        /// <summary>Creates the corner icons (CornerMenu) and the log window (LogPanel) once; called every frame.</summary>
        internal static void Ensure() { Patches.CornerMenu.Ensure(); LogPanel.Ensure(); }
    }

    /// <summary>
    /// The battle log's own window (owner, 2026-12-12): no icon and no title bar ("no log icon or titlebar; sizing is
    /// controlled by drag handles"; owner, 2026-12-12: "the chat button turns the log on and off"). The chat icon (upper right) turns it on and off
    /// (PlayerPrefs; off until turned on there). While on it is always there, lower left to start, on the ship and in
    /// missions. See-through; only while the mouse is on it does it show a background 50% dark and its edges as handles
    /// ("only show handles and darker background 50% opacity when you are hovering over it"): drag any edge or corner to
    /// size it (the left and top edges move it too). Its place and size are kept (PlayerPrefs). Lines fade out at the top
    /// and the mouse wheel scrolls back while pointed at (LogView). ENTER opens the chat line at its foot.
    /// </summary>
    internal sealed class LogPanel : MonoBehaviour
    {
        static LogPanel _instance;
        static bool _failed;
        // Off until the chat icon turns it on (MOD7-T44; first: owner, 2026-12-12: "make Log disabled by default and needs to be turned on via
        // Seamless Coop Settings"). A new key, so a log saved as on before that starts off too.
        const string ShownPref = "Mods.BattletechUCU.Coop.LogPanel.On";
        const string FramePref = "Mods.BattletechUCU.Coop.LogPanel.Frame";

        internal static void Ensure()
        {
            if (_instance != null || _failed || !LogWindow.Allowed) return;
            try
            {
                var go = new GameObject("Mods.BattletechUCU.SeamlessCoop.LogPanel");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<LogPanel>();
                Log.Info("log window ready, lower left" + (Shown ? "" : " (off: the chat icon, upper right, turns it on)"));
            }
            catch (Exception e) { _failed = true; Log.Error("could not create the log window", e); }
        }

        static bool? _shown;

        /// <summary>The log window is on (the chat icon, upper right). Read from PlayerPrefs once, then kept.</summary>
        internal static bool Shown
        {
            get
            {
                if (_shown == null) { try { _shown = PlayerPrefs.GetInt(ShownPref, 0) != 0; } catch { _shown = false; } }
                return _shown.Value;
            }
            set
            {
                _shown = value;
                try { PlayerPrefs.SetInt(ShownPref, value ? 1 : 0); PlayerPrefs.Save(); } catch { }
                Log.Info(value ? "log window on" : "log window off (the chat icon, upper right, turns it on)");
            }
        }

        readonly LogView _log = new LogView();
        // The frame as fractions of the screen: x, y, width, height. Lower left, 30% wide and 28% tall to start.
        Rect _frame = new Rect(0f, 0.72f, 0.30f, 0.28f);
        bool _frameLoaded, _resizing, _moving;
        Vector2 _grab;
        int _edges;
        Rect _startRect;
        Vector2 _startMouse;
        GameObject _catcher;
        RectTransform _catchArea;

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

        void OnGUI()
        {
            try
            {
                GameInstance game = UnityGameInstance.BattleTechGame;
                // On the ship and in missions only (owner, 2026-12-12: "chat and players only ever appears in the ship or on mission").
                if (game == null || (game.Simulation == null && game.Combat == null) || Patches.Unity.LoadingCurtainUp() || SeamlessCoopScreen.IsOpen || !LogWindow.Allowed || !Shown) { Away(); return; }
                int font = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 68, 12, 24) * PanelOptions.TextScale);
                _log.Styles(font);
                Event e = Event.current;
                GameLook.Begin();
                GUI.depth = -40;
                if (!_frameLoaded) LoadFrame();

                float sw = Screen.width, sh = Screen.height;
                var r = new Rect(PanelRules.Place(_frame.x, sw, _frame.width * sw), PanelRules.Place(_frame.y, sh, _frame.height * sh), _frame.width * sw, _frame.height * sh);
                float band = Mathf.Max(6f, font * 0.5f);
                // Pointed at: a drag handle in the top-left corner (move it) and a close X in the top-right (owner, 2026-12-12:
                // "add a drag handle to the top left of the log, and a close x to the top right that are invisible until you
                // mouse over the window"). The X turns the log off; the chat icon brings it back.
                float knob = Mathf.Max(16f, font * 1.2f);
                var handle = new Rect(r.x + 2, r.y + 2, knob, knob);
                var closeX = new Rect(r.xMax - knob - 2, r.y + 2, knob, knob);
                bool onKnob = handle.Contains(e.mousePosition) || closeX.Contains(e.mousePosition);
                int edgesHere = _resizing ? _edges : onKnob || _moving ? 0 : PanelRules.EdgesAt(r.x, r.y, r.width, r.height, e.mousePosition.x, e.mousePosition.y, band);
                bool hover = r.Contains(e.mousePosition) || _resizing || _moving;
                if (e.type == EventType.Repaint) Catch(r, hover);

                if (e.type == EventType.MouseDown && e.button == 0 && closeX.Contains(e.mousePosition)) { e.Use(); Shown = false; Away(); return; }
                if (e.type == EventType.MouseDown && e.button == 0 && handle.Contains(e.mousePosition)) { _moving = true; _grab = e.mousePosition - r.position; e.Use(); }
                else if (e.type == EventType.MouseDrag && _moving)
                {
                    Vector2 to = e.mousePosition - _grab;
                    _frame = new Rect(Mathf.Clamp01(to.x / sw), Mathf.Clamp01(to.y / sh), _frame.width, _frame.height);
                    e.Use();
                }
                else if (e.rawType == EventType.MouseUp && _moving) { _moving = false; SaveFrame(); e.Use(); }
                // Size it by its edges and corners.
                else if (e.type == EventType.MouseDown && e.button == 0 && edgesHere != 0 && r.Contains(e.mousePosition))
                { _resizing = true; _edges = edgesHere; _startRect = r; _startMouse = e.mousePosition; e.Use(); }
                else if (e.type == EventType.MouseDrag && _resizing)
                {
                    Vector2 d = e.mousePosition - _startMouse;
                    var n = PanelRules.Resize(_startRect.x, _startRect.y, _startRect.width, _startRect.height, _edges, d.x, d.y, 180, 80);
                    _frame = new Rect(n.x / sw, n.y / sh, n.w / sw, n.h / sh);
                    e.Use();
                }
                else if (e.rawType == EventType.MouseUp && _resizing) { _resizing = false; SaveFrame(); e.Use(); }

                // See-through; pointed at: 50% dark and the edges as handles, the one under the mouse lit.
                // Not pointed at, nothing but the text: the frame is fully transparent (owner, 2026-12-12, MOD7-T54: "the border
                // around the chat window is supposed to be transparent"). Pointed at: the background, the border and its corner
                // marks, the lit edge, the grip and the X. The text stays put either way (Draw leaves the same foot).
                if (hover && e.type == EventType.Repaint)
                {
                    if (hover) GameLook.Box(r, new Color(0f, 0f, 0f, 0.5f));
                    GameLook.Outline(r, new Color(1f, 1f, 1f, 0.35f), 1);
                    float g = band * 1.6f; // corner marks: where to grab
                    foreach (var c in new[] { new Vector2(r.x, r.y), new Vector2(r.xMax - g, r.y), new Vector2(r.x, r.yMax - 2), new Vector2(r.xMax - g, r.yMax - 2) })
                        GameLook.Box(new Rect(c.x, c.y, g, 2), new Color(1f, 1f, 1f, 0.8f));
                    foreach (var c in new[] { new Vector2(r.x, r.y), new Vector2(r.xMax - 2, r.y), new Vector2(r.x, r.yMax - g), new Vector2(r.xMax - 2, r.yMax - g) })
                        GameLook.Box(new Rect(c.x, c.y, 2, g), new Color(1f, 1f, 1f, 0.8f));
                }
                if (hover && e.type == EventType.Repaint)
                {
                    Color lit = Color.white;
                    if ((edgesHere & 1) != 0) GameLook.Box(new Rect(r.x, r.y, 2, r.height), lit);
                    if ((edgesHere & 2) != 0) GameLook.Box(new Rect(r.xMax - 2, r.y, 2, r.height), lit);
                    if ((edgesHere & 4) != 0) GameLook.Box(new Rect(r.x, r.y, r.width, 2), lit);
                    if ((edgesHere & 8) != 0) GameLook.Box(new Rect(r.x, r.yMax - 2, r.width, 2), lit);
                    // The drag handle: a grip of dots; the close X.
                    bool onHandle = handle.Contains(e.mousePosition) || _moving, onClose = closeX.Contains(e.mousePosition);
                    GameLook.Box(handle, new Color(0f, 0f, 0f, onHandle ? 0.8f : 0.5f));
                    float dot = Mathf.Max(2f, knob / 8f);
                    for (int gy = 0; gy < 3; gy++)
                        for (int gx = 0; gx < 2; gx++)
                            GameLook.Box(new Rect(handle.x + knob * (0.3f + gx * 0.3f) - dot / 2, handle.y + knob * (0.25f + gy * 0.25f) - dot / 2, dot, dot), onHandle ? Color.white : new Color(1f, 1f, 1f, 0.75f));
                    GameLook.Box(closeX, new Color(onClose ? 0.6f : 0f, 0f, 0f, onClose ? 0.85f : 0.5f));
                    var xs = new GUIStyle(CoopLook.Label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(knob * 0.8f), fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                    GUI.Label(closeX, "×", xs);
                }
                _log.TakeEnter(e); // ENTER: the chat line at the log's foot
                _log.Draw(r, hover && !_resizing && !_moving, 0f);
            }
            catch (Exception ex)
            {
                _failed = true;
                enabled = false;
                _log.StopTyping();
                if (_catcher != null) _catcher.SetActive(false);
                Log.Error("the log window failed and is off for this session", ex);
            }
        }

        void LoadFrame()
        {
            _frameLoaded = true;
            try
            {
                string[] p = PlayerPrefs.GetString(FramePref, "").Split(',');
                if (p.Length == 4 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)
                    && float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float w)
                    && float.TryParse(p[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)
                    && w > 0.05f && h > 0.05f && w <= 1f && h <= 1f)
                    _frame = new Rect(x, y, w, h);
            }
            catch (Exception e) { Log.Error("log window: could not read its place; lower left", e); }
        }

        void SaveFrame()
        {
            try
            {
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                PlayerPrefs.SetString(FramePref, string.Join(",", new[] { _frame.x, _frame.y, _frame.width, _frame.height }.Select(f => f.ToString("0.####", ci)).ToArray()));
                PlayerPrefs.Save();
            }
            catch (Exception e) { Log.Error("log window: could not save its place", e); }
        }

        /// <summary>
        /// An invisible uGUI image over the log while the mouse is on it: IMGUI can't stop clicks reaching the game's own
        /// buttons, so without it a click in the log (scrolling, the chat line, an edge) also pressed what is under it.
        /// </summary>
        void Catch(Rect r, bool on)
        {
            if (_catcher == null)
            {
                _catcher = new GameObject("Mods.BattletechUCU.SeamlessCoop.LogPanel.ClickCatcher");
                DontDestroyOnLoad(_catcher);
                Canvas canvas = _catcher.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31997;
                _catcher.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                var area = new GameObject("Area");
                area.transform.SetParent(_catcher.transform, false);
                var image = area.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(0, 0, 0, 0);
                image.raycastTarget = true;
                _catchArea = image.rectTransform;
                _catchArea.anchorMin = _catchArea.anchorMax = _catchArea.pivot = Vector2.zero;
            }
            _catchArea.anchoredPosition = new Vector2(r.x, Screen.height - r.yMax); // uGUI counts up from the bottom
            _catchArea.sizeDelta = r.size;
            if (_catcher.activeSelf != on) _catcher.SetActive(on);
        }

        void Away()
        {
            _log.StopTyping(); _log.LetGo(); _resizing = _moving = false;
            if (_catcher != null && _catcher.activeSelf) _catcher.SetActive(false);
        }
    }

    /// <summary>
    /// What the LOG window draws inside its frame (owner's design, 2026-12-10; part of SeamlessCoop since 2026-12-12; LogPanel
    /// is the frame). A message log
    /// (owner, 2026-12-12): the newest line is added at the bottom and pushes older ones up, which fade out as they reach
    /// the top edge; hover and use the mouse wheel or the scroll bar to scroll back, NEWEST jumps back. ENTER opens the chat
    /// line at its foot (Chat.cs); ENTER sends, ESC closes. It shows every kind of line (LogOptions.Shows). Lines come from
    /// LogRules.Book: CombatFeed adds the battle's, BattleLog.Feed.Post a co-op event, Chat the party's messages.
    /// </summary>
    internal sealed class LogView
    {
        float _scroll;           // px scrolled back from the newest line
        float _total;            // height of every line at the last layout
        int _seenVersion = -1, _seenOptions = -1;
        List<Entry> _lines = new List<Entry>();
        GUIStyle _text, _title, _button, _field;
        int _fontSize;
        bool _typing, _focusField;
        string _typed = "";

        const string FieldName = "Mods.BattletechUCU.SeamlessCoop.Chat";

        internal void Styles(int size)
        {
            if (_text != null && size == _fontSize && _text.font == Look.Font) return;
            _fontSize = size;
            _text = new GUIStyle { font = Look.Font, fontSize = size, wordWrap = true, richText = false, alignment = TextAnchor.UpperLeft, normal = { textColor = Look.Text } };
            _title = new GUIStyle(_text) { wordWrap = false, alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(size * 0.9f), normal = { textColor = Look.Grey } };
            _button = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Look.Text } };
            _field = new GUIStyle(_text) { wordWrap = false, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, padding = new RectOffset(6, 6, 0, 0) };
            _field.focused.textColor = _field.hover.textColor = _field.active.textColor = Look.Text;
        }

        /// <summary>ENTER (owner, 2026-12-12) opens the chat line, unless a text field (the game's or the mod's)
        /// has the keys. True when it was taken.</summary>
        internal bool TakeEnter(Event e)
        {
            if (_typing || e.type != EventType.KeyDown || !IsEnter(e) || OtherFieldHasKeys()) return false;
            _typing = true; _focusField = true; _typed = "";
            Chat.BlockGameKeys(true);
            e.Use();
            return true;
        }

        static bool IsEnter(Event e) => e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;

        /// <summary>Another text field has the keyboard: one of the game's input fields (callsign, save name, ...) or an
        /// IMGUI field of the mod's own windows.</summary>
        static bool OtherFieldHasKeys()
        {
            if (GUIUtility.keyboardControl != 0) return true;
            GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            if (selected == null) return false;
            foreach (Component c in selected.GetComponents<Component>())
                if (c != null && c.GetType().Name.IndexOf("InputField", StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        internal void StopTyping()
        {
            if (!_typing) return;
            _typing = false;
            _typed = "";
            if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0;
            Chat.BlockGameKeys(false);
        }

        internal void LetGo() => _barDrag = false;

        /// <summary>Draws the log into its frame (LogPanel). hover: the mouse is on the frame; grip: room to leave at
        /// the foot for the panel's resize grip.</summary>
        internal void Draw(Rect content, bool hover, float grip)
        {
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && hover && content.Contains(e.mousePosition))
            {
                _scroll = Mathf.Max(0, _scroll - e.delta.y * _fontSize * 0.8f); // wheel up: older lines (they are above)
                e.Use();
            }

            // The chat line at the foot while typing.
            float chatH = _typing ? Mathf.Ceil(_fontSize * 1.7f) : 0;
            // A few pixels of margin all round, so the chat box sits inside the log (owner, 2026-12-12).
            const float margin = 8;
            if (chatH > 0) ChatLine(new Rect(content.x + margin, content.yMax - chatH - margin, content.width - 2 * margin, chatH), e);

            // The same foot whether pointed at or not, so the text never shifts when the mouse comes over (MOD7-T54).
            float bottom = chatH > 0 ? chatH + 2 * margin : Mathf.Max(grip, 4);
            var area = new Rect(content.x + 8, content.y, content.width - 16, content.height - bottom);
            Lines(area, hover || _barDrag);
        }

        void ChatLine(Rect r, Event e)
        {
            Look.Box(r, new Color(Look.Panel.r, Look.Panel.g, Look.Panel.b, 0.92f));
            Look.Outline(r, Color.white, 1);
            // ENTER sends, ESC closes: taken before the field sees them.
            if (e.type == EventType.KeyDown && (IsEnter(e) || e.keyCode == KeyCode.Escape))
            {
                if (IsEnter(e)) Chat.Send(_typed);
                StopTyping();
                e.Use();
                return;
            }
            GUI.SetNextControlName(FieldName);
            _typed = GUI.TextField(new Rect(r.x + 2, r.y, r.width - 4, r.height), _typed ?? "", LogRules.ChatMax, _field);
            if (_focusField && e.type == EventType.Repaint) { GUI.FocusControl(FieldName); _focusField = false; }
            if (string.IsNullOrEmpty(_typed) && e.type == EventType.Repaint)
                GUI.Label(new Rect(r.x + 8, r.y, r.width - 16, r.height), "Say to the party; ENTER sends, ESC closes", _title);
        }

        // Line heights, cached: only lines added since the last layout are measured, unless the width, font or filter changed.
        float[] _heights = new float[0];
        int _measured;           // how many of _lines have a height in _heights
        Entry _firstMeasured;    // _lines[0] when measured: if it changed, the book dropped old lines and all are measured again
        float _measuredWidth;
        int _measuredFont;
        bool _refilter;
        bool _barDrag;
        float _barGrab;

        void Measure(float width)
        {
            bool fresh = _refilter || width != _measuredWidth || _fontSize != _measuredFont || _measured > _lines.Count ||
                         (_lines.Count > 0 && !ReferenceEquals(_lines[0], _firstMeasured));
            _refilter = false;
            if (fresh) { _measured = 0; _total = 0; }
            if (_heights.Length < _lines.Count) Array.Resize(ref _heights, Mathf.Max(_lines.Count, _heights.Length * 2));
            var content = new GUIContent();
            float added = 0;
            for (int i = _measured; i < _lines.Count; i++)
            {
                content.text = _lines[i].Text;
                _heights[i] = _text.CalcHeight(content, width);
                added += _heights[i];
            }
            // While scrolled back, new lines don't move the view.
            if (!fresh && _scroll > 0) _scroll += added;
            _total += added;
            _measured = _lines.Count;
            _firstMeasured = _lines.Count > 0 ? _lines[0] : null;
            _measuredWidth = width;
            _measuredFont = _fontSize;
        }

        void Lines(Rect area, bool hover)
        {
            if (LogRules.Book.Version != _seenVersion || LogOptions.Version != _seenOptions)
            {
                if (LogOptions.Version != _seenOptions) _refilter = true;
                _seenVersion = LogRules.Book.Version;
                _seenOptions = LogOptions.Version;
                _lines = LogRules.Book.Snapshot(LogOptions.Shows);
            }
            if (area.height <= 0 || area.width <= 40) return;

            // The scroll bar (owner, 2026-12-10): always room for it, so the text doesn't re-wrap when you point at the log;
            // drawn while you point at it, or while scrolled back. Drag the thumb, or click the track to page.
            float barW = Mathf.Max(8f, _fontSize * 0.6f);
            var track = new Rect(area.xMax - barW, area.y, barW, area.height);
            var text = new Rect(area.x, area.y, area.width - barW - 6, area.height);
            Measure(text.width);
            _scroll = Mathf.Clamp(_scroll, 0, Mathf.Max(0, _total - text.height));

            var thumbAt = LogRules.Thumb(track.height, text.height, _total, _scroll, _fontSize * 1.5f);
            var thumb = new Rect(track.x, track.y + thumbAt.top, track.width, thumbAt.height);
            Event e = Event.current;
            bool scrollable = _total > text.height;
            if (scrollable && e.type == EventType.MouseDown && e.button == 0 && track.Contains(e.mousePosition))
            {
                if (thumb.Contains(e.mousePosition)) { _barDrag = true; _barGrab = e.mousePosition.y - thumb.y; }
                else _scroll = Mathf.Clamp(_scroll + (e.mousePosition.y < thumb.y ? text.height : -text.height), 0, _total - text.height); // above the thumb: older
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _barDrag)
            {
                _scroll = LogRules.ScrollFor(e.mousePosition.y - _barGrab - track.y, track.height, thumb.height, text.height, _total);
                e.Use();
            }
            else if (e.rawType == EventType.MouseUp && _barDrag) { _barDrag = false; e.Use(); }

            if (_lines.Count > 0 && e.type == EventType.Repaint)
            {
                // A message log (owner, 2026-12-12): the newest line at the bottom, older ones above it, scrolled back by
                // _scroll; a line is solid until it nears the top, fades over a zone sized from the window height and is
                // transparent at the top edge (LogRules.Fade); nothing is drawn above it.
                var content = new GUIContent();
                float y = text.height + _scroll;
                GUI.BeginGroup(text);
                for (int i = _lines.Count - 1; i >= 0; i--)
                {
                    float h = _heights[i];
                    y -= h;
                    float top = y;
                    if (top >= text.height) continue;     // below the view (scrolled back past it)
                    if (top + h <= 0) break;              // above the top: trimmed
                    float alpha = LogRules.Fade(top, h, text.height);
                    if (alpha <= 0.01f) continue;
                    content.text = _lines[i].Text;
                    Color colour = Look.Hex(_lines[i].Colour, Look.Text);
                    var at = new Rect(0, top, text.width, h);
                    // A dark shadow keeps the text readable over the battlefield with no background.
                    _text.normal.textColor = new Color(0, 0, 0, 0.85f * alpha);
                    GUI.Label(new Rect(at.x + 1, at.y + 1, at.width, at.height), content, _text);
                    _text.normal.textColor = new Color(colour.r, colour.g, colour.b, alpha);
                    GUI.Label(at, content, _text);
                }
                GUI.EndGroup();
            }

            if (scrollable && (hover || _scroll > 0 || _barDrag))
            {
                Look.Box(track, new Color(Look.Band.r, Look.Band.g, Look.Band.b, 0.6f));
                Look.Box(thumb, _barDrag ? Look.Text : Look.Frame);
            }
            if (hover && _scroll > 0 && GUI.Button(new Rect(text.xMax - 90, text.yMax - _fontSize * 1.4f, 90, _fontSize * 1.4f), "NEWEST ▼", _button)) _scroll = 0;
        }
    }
}
