using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U010.5: the developer tools' window: sections at the left, the actions of one at the right, the everyday ones along the
    /// top, a search over all of them, and at the bottom what the last one did. F10 opens and closes it; the world stands still
    /// while it is open. It is made the first time it is opened, and only in a game started with -dev; what the actions do is
    /// DevDesk's and Game.Dev's.
    /// </summary>
    public class DevWindow
    {
        static readonly Color Good = UiKit.Hex("a8d08c"), Bad = UiKit.Hex("e08a6a"), Danger = UiKit.Hex("e0785a"), Paper = new(.075f, .062f, .055f, .985f), Field = new(0, 0, 0, .45f);

        readonly Game game;
        readonly DevDesk desk;
        readonly Transform parent;
        GameObject root;
        Text status, shown;
        InputField search;
        ScrollRect scroll;
        RectTransform list, quick;
        readonly List<(Text text, Func<string> now)> live = new();
        readonly List<Button> tabs = new();
        string section, asking;
        float askedAt, refresh, width;
        (int w, int h) screen;
        GameObject seen;

        public bool Open { get; private set; }
        public string Section => section;
        public string Status => status != null ? status.text : "";
        public DevDesk Desk => desk;

        public DevWindow(Game game, Transform parent) { this.game = game; this.parent = parent; desk = new DevDesk(game); section = DevDesk.Sections[0]; }

        // ------------------------------------------------------------------ opening, closing, keys

        public void Show()
        {
            if (Open || game.Mode != Game.Modes.Playing) return;
            if (root == null) Build();
            Open = true;
            root.SetActive(true);
            game.DevOpen(true);
            Say("", true);
            Fill(true);
        }

        public void Hide()
        {
            if (!Open) return;
            Open = false;
            root.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            if (game.Mode == Game.Modes.Paused) game.DevOpen(false);
        }

        /// <summary>The window's keys, asked first each frame. True while it is open (the game then leaves them alone).</summary>
        public bool Keys()
        {
            if (!Open)
            {
                if (GameInput.Pressed(Key.F10) && game.Mode == Game.Modes.Playing) { Show(); return true; }
                return false;
            }
            if (GameInput.Pressed(Key.F10)) { Hide(); return true; }
            if (GameInput.Pressed(Key.Escape))
            {
                if (search.text != "") search.text = ""; else Hide();
                return true;
            }
            bool typing = EventSystem.current?.currentSelectedGameObject is { } s && s.GetComponent<InputField>() != null;
            if (GameInput.Pressed(Key.Tab))
            {
                int i = Array.IndexOf(DevDesk.Sections, section), n = DevDesk.Sections.Length;
                bool back = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                Turn(DevDesk.Sections[(i + (back ? n - 1 : 1)) % n]);
            }
            if (!typing && GameInput.Pressed(Key.Slash)) { search.Select(); search.ActivateInputField(); }
            Follow();
            if (screen != (Screen.width, Screen.height)) Fill(false);
            if ((refresh -= Time.unscaledDeltaTime) <= 0) { refresh = .4f; foreach (var (text, now) in live) if (text != null) text.text = now(); }
            return true;
        }

        /// <summary>What the arrow keys have come to is kept in sight.</summary>
        void Follow()
        {
            var now = EventSystem.current?.currentSelectedGameObject;
            if (now == null || now == seen) return;
            seen = now;
            if (!now.transform.IsChildOf(list)) return;
            float view = scroll.viewport.rect.height, all = list.rect.height;
            if (all <= view) return;
            float y = -list.InverseTransformPoint(now.transform.position).y, top = list.anchoredPosition.y;
            if (y - 30f < top) list.anchoredPosition = new Vector2(0, Mathf.Max(0, y - 40f));
            else if (y + 30f > top + view) list.anchoredPosition = new Vector2(0, Mathf.Min(all - view, y + 40f - view));
        }

        public void Turn(string to)
        {
            section = to;
            asking = null;
            if (search.text != "") search.SetTextWithoutNotify("");
            Fill(true);
            int at = Array.IndexOf(DevDesk.Sections, to);
            if (at >= 0 && at < tabs.Count) EventSystem.current?.SetSelectedGameObject(tabs[at].gameObject);   // not the one he came from
        }

        public void Find(string words) => search.text = words;

        // ------------------------------------------------------------------ doing

        /// <summary>One press: a dangerous one asks first, and is done on the second press within a few seconds.</summary>
        public void Press(DevDesk.Row row, DevDesk.Act act)
        {
            string id = row.Title + "/" + act.Label;
            if (act.Danger && (asking != id || Time.unscaledTime - askedAt > 6f))
            {
                asking = id;
                askedAt = Time.unscaledTime;
                Say($"!{act.Warning ?? $"\"{act.Label}\" cannot be undone."} Press it again to go on.", false);
                return;
            }
            asking = null;
            Say(desk.Do(row, act), false);
            if (game.Mode != Game.Modes.Paused) game.DevOpen(true);   // whatever it did, the window holds the world still
            Fill(false);
        }

        void Say(string words, bool quiet)
        {
            bool bad = words.StartsWith("!");
            status.text = quiet && words == "" ? "The world stands still while this window is open. Arrows and Enter, or the mouse; Tab turns the page; / searches; F10 or Esc goes back to the game." : bad ? words[1..] : words;
            status.color = quiet ? UiKit.Dim : bad ? Bad : Good;
        }

        // ------------------------------------------------------------------ the window

        void Build()
        {
            var canvas = UiKit.Canvas(parent, "Developer tools", 900, true);
            root = canvas.gameObject;
            var shade = UiKit.Box(canvas.transform, new Color(0, 0, 0, .35f)).Fill();
            shade.raycastTarget = true;
            var page = UiKit.Box(canvas.transform, Paper).Fill(24f);
            page.raycastTarget = true;
            var rim = UiKit.Rim(page.transform).Fill();
            rim.raycastTarget = false;

            UiKit.Label(page.transform, "Developer Tools", 26, UiKit.Copper, UiKit.SerifBold).At(new Vector2(0, 1), new Vector2(22, 12), new Vector2(260, 34));
            shown = UiKit.Label(page.transform, "", 14, UiKit.Dim, null, TextAnchor.MiddleRight);
            Stretch(shown.rectTransform, 300, 470, 16, 28);
            live.Add((shown, desk.Headline));
            search = Input(page.transform, "Search every action");
            search.GetComponent<RectTransform>().At(new Vector2(1, 1), new Vector2(-92, 15), new Vector2(210, 30));
            search.onValueChanged.AddListener(_ => { asking = null; Fill(true); });
            Small(page.transform, "Close", Hide, UiKit.Gilt).At(new Vector2(1, 1), new Vector2(-20, 15), new Vector2(64, 30));

            quick = UiKit.Node(page.transform, "Quick");
            Stretch(quick, 20, 20, 54, 34);
            var h = quick.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8; h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;

            var side = UiKit.Node(page.transform, "Sections");
            side.anchorMin = new Vector2(0, 0); side.anchorMax = new Vector2(0, 1); side.pivot = new Vector2(0, 1);
            side.offsetMin = new Vector2(18, 48); side.offsetMax = new Vector2(196, -100);
            var v = side.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 3; v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            foreach (var s in DevDesk.Sections) { string to = s; tabs.Add(UiKit.Button(side, s, 16, () => Turn(to), UiKit.Serif)); }

            var view = UiKit.Box(page.transform, new Color(0, 0, 0, .22f));
            view.raycastTarget = true;
            var r = view.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(206, 48); r.offsetMax = new Vector2(-34, -100);
            view.gameObject.AddComponent<RectMask2D>();
            list = UiKit.Node(view.transform, "Rows");
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(.5f, 1);
            list.sizeDelta = Vector2.zero;
            var rows = list.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.padding = new RectOffset(14, 14, 10, 14); rows.spacing = 4; rows.childControlWidth = rows.childControlHeight = true; rows.childForceExpandWidth = true; rows.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list; scroll.viewport = r; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 34f; scroll.inertia = false;
            scroll.verticalScrollbar = Bar(page.transform);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            status = UiKit.Label(page.transform, "", 15, UiKit.Dim);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = status.rectTransform;
            b.anchorMin = Vector2.zero; b.anchorMax = new Vector2(1, 0); b.pivot = Vector2.zero;
            b.offsetMin = new Vector2(22, 8); b.offsetMax = new Vector2(-22, 44);
            Canvas.ForceUpdateCanvases();
        }

        static void Stretch(RectTransform r, float left, float right, float top, float height)
        {
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(.5f, 1);
            r.offsetMin = new Vector2(left, -top - height); r.offsetMax = new Vector2(-right, -top);
        }

        static Scrollbar Bar(Transform parent)
        {
            var back = UiKit.Box(parent, new Color(0, 0, 0, .4f));
            back.raycastTarget = true;
            var r = back.rectTransform;
            r.anchorMin = new Vector2(1, 0); r.anchorMax = Vector2.one; r.pivot = new Vector2(1, .5f);
            r.offsetMin = new Vector2(-30, 48); r.offsetMax = new Vector2(-18, -100);
            var area = UiKit.Node(back.transform, "Area").Fill();
            var handle = UiKit.Box(area, UiKit.Fade(UiKit.Gilt, .55f));
            handle.raycastTarget = true;
            handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
            var bar = back.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            return bar;
        }

        static InputField Input(Transform parent, string hint)
        {
            var back = UiKit.Box(parent, Field);
            back.raycastTarget = true;
            var f = back.gameObject.AddComponent<InputField>();
            var text = UiKit.Label(back.transform, "", 15, UiKit.Cream);
            Inside(text);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var place = UiKit.Label(back.transform, hint, 14, UiKit.Fade(UiKit.Cream, .4f));
            Inside(place);
            f.textComponent = text;
            f.placeholder = place;
            f.targetGraphic = back;
            f.caretColor = UiKit.Gilt;
            f.customCaretColor = true;
            f.selectionColor = UiKit.Fade(UiKit.Gilt, .35f);
            return f;
            static void Inside(Text t) { t.Fill(); t.rectTransform.offsetMin = new Vector2(9, 0); t.rectTransform.offsetMax = new Vector2(-9, 0); }
        }

        /// <summary>A button with a body, so that a row of them reads as buttons.</summary>
        static Button Small(Transform parent, string text, Action pressed, Color color)
        {
            var back = UiKit.Box(parent, Color.white);
            back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            b.colors = new ColorBlock
            {
                normalColor = UiKit.Fade(color, .13f), highlightedColor = UiKit.Fade(color, .3f), selectedColor = UiKit.Fade(color, .36f), pressedColor = UiKit.Fade(color, .55f),
                disabledColor = UiKit.Fade(color, .05f), colorMultiplier = 1, fadeDuration = .05f
            };
            b.onClick.AddListener(() => pressed());
            UiKit.Label(back.transform, text, 15, Color.Lerp(color, UiKit.Cream, .45f), null, TextAnchor.MiddleCenter).Fill();
            return b;
        }

        // ------------------------------------------------------------------ what is on the page

        void Fill(bool top)
        {
            screen = (Screen.width, Screen.height);
            Canvas.ForceUpdateCanvases();
            width = Mathf.Max(300f, scroll.viewport.rect.width - 28f);
            float at = list.anchoredPosition.y;
            var had = EventSystem.current?.currentSelectedGameObject;
            string name = had != null && had.transform.IsChildOf(list) ? had.name : null;
            Clear(list);
            Clear(quick);
            live.RemoveRange(1, live.Count - 1);
            for (int i = 0; i < tabs.Count; i++)
            {
                bool on = search.text == "" && DevDesk.Sections[i] == section;
                var label = tabs[i].GetComponentInChildren<Text>();
                label.color = on ? UiKit.Cream : UiKit.Gilt;
                tabs[i].targetGraphic.color = Color.white;
                var c = tabs[i].colors; c.normalColor = UiKit.Fade(UiKit.Gilt, on ? .2f : 0); tabs[i].colors = c;
            }
            foreach (var (label, row, act) in desk.Quick()) { var (r, a) = (row, act); Small(quick, label, () => Press(r, a), UiKit.Copper); }

            string group = null;
            int count = 0;
            foreach (var row in search.text == "" ? desk.Rows(section) : desk.Found(search.text))
            {
                string head = search.text == "" ? row.Group : row.Section + (string.IsNullOrEmpty(row.Group) ? "" : ", " + row.Group);
                if (head != group && !string.IsNullOrEmpty(head)) Heading(head, group != null);
                group = head;
                Put(row);
                count++;
            }
            if (count == 0) Line(list, search.text == "" ? "Nothing here just now." : $"Nothing is called \"{search.text}\".", 15, UiKit.Dim);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            list.anchoredPosition = new Vector2(0, top ? 0 : Mathf.Clamp(at, 0, Mathf.Max(0, list.rect.height - scroll.viewport.rect.height)));
            if (shown != null) shown.text = desk.Headline();
            Selectable pick = null;
            if (name != null) foreach (var b in list.GetComponentsInChildren<Button>()) if (b.name == name) { pick = b; break; }
            if (pick != null) { seen = pick.gameObject; EventSystem.current?.SetSelectedGameObject(pick.gameObject); }
            else if (EventSystem.current is { } es && es.currentSelectedGameObject == null && tabs.Count > 0) es.SetSelectedGameObject(tabs[Mathf.Max(0, Array.IndexOf(DevDesk.Sections, section))].gameObject);
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); c.transform.SetParent(null, false); UnityEngine.Object.Destroy(c); }
        }

        void Heading(string text, bool space)
        {
            var t = Line(list, text, 18, UiKit.Copper, UiKit.SerifBold);
            UiKit.Width(t, width, space ? 38 : 26);
            t.alignment = TextAnchor.LowerLeft;
        }

        Text Line(Transform to, string text, int size, Color color, Font font = null)
        {
            var t = UiKit.Label(to, text, size, color, font, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        /// <summary>A row: its name, how things stand, and its buttons, as many lines of them as they need.</summary>
        void Put(DevDesk.Row row)
        {
            if (!string.IsNullOrEmpty(row.Title)) Line(list, row.Title, 16, UiKit.Cream);
            if (row.Now != null) { var t = Line(list, row.Now(), 14, UiKit.Dim); live.Add((t, row.Now)); }
            if (!string.IsNullOrEmpty(row.Hint)) Line(list, row.Hint, 14, UiKit.Fade(UiKit.Cream, .62f));
            RectTransform line = null;
            float used = 0;
            void Room(float w)
            {
                if (line != null && used + w <= width) { used += w + 6; return; }
                line = UiKit.Row(list, 6f);
                used = w + 6;
            }
            foreach (var act in row.Acts)
            {
                var (r, a) = (row, act);
                var b = Small(list, act.Label, () => Press(r, a), act.Danger ? Danger : UiKit.Gilt);
                b.name = row.Title + "/" + act.Label;
                float w = Mathf.Ceil(b.GetComponentInChildren<Text>().preferredWidth) + 22f;
                Room(w);
                b.transform.SetParent(line, false);
                UiKit.Width(b, w, 27);
            }
            if (row.Custom != null)
            {
                Room(230);
                var f = Input(line, row.Custom.Hint);
                f.name = row.Title + "/custom";
                UiKit.Width(f, 150, 27);
                var act = row.Custom;
                void Go() { var typed = f.text; Press(row, new DevDesk.Act { Label = act.Label, Do = () => act.Do(typed) }); }
                f.onSubmit.AddListener(_ => Go());
                var b = Small(line, act.Label, Go, UiKit.Gilt);
                b.name = row.Title + "/" + act.Label;
                UiKit.Width(b, 70, 27);
            }
            UiKit.Width(UiKit.Node(list, "Gap"), width, 5);
        }
    }
}
