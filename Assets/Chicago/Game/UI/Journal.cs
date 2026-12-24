using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U003: Danny's journal (the original's Journal and Notebook over the Casebook's sheets). U013: an open notebook. Left, the
    /// work by storyline (what is open, what is settled, what went wrong); right, the sheet of the one picked: how it came to
    /// him, what is done and what is to do, whom, where, what for. It holds what Danny knows, and says nothing of the rest.
    /// Behind it the people he knows, the notebook and the organization. Built when it opens, from a few dozen lines.
    /// </summary>
    public class Journal
    {
        public enum Pages { Cases, People, Notebook, Organization }
        public enum Views { Active, Completed, Failed }

        static readonly Color Ink = UiKit.Hex("2e2013"), Paper = UiKit.Hex("efe5cb"), Red = UiKit.Hex("a5301f"), Faded = UiKit.Hex("6b5638"), Rust = UiKit.Hex("8a5a22"), Cover = UiKit.Hex("3b2415");
        static readonly string[] Titles = { "1  Work", "2  People", "3  Notebook", "4  Organization" };

        readonly RectTransform root, list, sheet, views;
        readonly Image rule;
        readonly ScrollRect listRoll, sheetRoll;
        readonly Text keys;
        readonly List<Text> tabs = new(), viewTabs = new();
        readonly List<GameObject> made = new();
        List<CaseEntry> cases = new(), shown = new();
        Func<List<string>> people = () => new(), notebook = () => new(), organization = () => new();
        Pages page;
        Views view;
        Views was;
        bool shownOnce;
        int selected;
        RectTransform picked;
        public string Followed = "";
        public bool Open => root.gameObject.activeSelf;
        public event Action<string> Follow;
        /// <summary>The sheet's place, on the atlas.</summary>
        public event Action<CaseEntry> Map;
        /// <summary>U014: how to get to where a sheet points.</summary>
        public Func<CaseEntry, List<CaseEntry.Way>> Ways = _ => new();

        public Journal(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Journal", 40, true);
            root = UiKit.Node(canvas.transform, "Journal").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("120e0b"), .9f)).Fill();

            // the book: its cover, two pages, the fold between them
            var book = UiKit.Box(root, Cover).At(new Vector2(.5f, .5f), new Vector2(0, 8), new Vector2(1180, 612));
            var left = UiKit.Box(book.transform, Paper).rectTransform;
            left.anchorMin = Vector2.zero; left.anchorMax = new Vector2(.4f, 1);
            left.offsetMin = new Vector2(10, 10); left.offsetMax = new Vector2(0, -10);
            var right = UiKit.Box(book.transform, Paper).rectTransform;
            right.anchorMin = new Vector2(.4f, 0); right.anchorMax = Vector2.one;
            right.offsetMin = new Vector2(0, 10); right.offsetMax = new Vector2(-10, -10);
            foreach (var leaf in new[] { left, right }) Grain(leaf);
            for (int i = 0; i < 6; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    var shade = UiKit.Box(book.transform, UiKit.Fade(Cover, .16f - i * .025f)).rectTransform;
                    shade.anchorMin = new Vector2(.4f, 0); shade.anchorMax = new Vector2(.4f, 1);
                    shade.pivot = new Vector2(side < 0 ? 1 : 0, .5f);
                    shade.sizeDelta = new Vector2(5, -20);
                    shade.anchoredPosition = new Vector2(side * i * 5, 0);
                }

            // its tabs stand out over the cover
            var row = UiKit.Row(root, 6).At(new Vector2(.5f, .5f), new Vector2(0, -318), new Vector2(1160, 34));
            for (int i = 0; i < Titles.Length; i++) { int n = i; tabs.Add(UiKit.Button(row, Titles[i], 17, () => Show((Pages)n)).GetComponentInChildren<Text>()); }

            views = UiKit.Row(left, 2).At(new Vector2(0, 1), new Vector2(16, 12), new Vector2(430, 30));
            foreach (var v in new[] { Views.Active, Views.Completed, Views.Failed })
            {
                var b = UiKit.Button(views, v.ToString(), 16, () => { view = v; selected = 0; Show(Pages.Cases); }, UiKit.SerifBold, Faded);
                b.colors = Wash();
                viewTabs.Add(b.GetComponentInChildren<Text>());
            }
            rule = UiKit.Box(left, UiKit.Fade(Ink, .45f)).At(new Vector2(0, 1), new Vector2(24, 46), new Vector2(414, 1.5f));
            (listRoll, list) = Roll(left, new Vector2(18, 14), new Vector2(-24, -54), 1);
            (sheetRoll, sheet) = Roll(right, new Vector2(34, 14), new Vector2(-22, -18), 5);
            keys = UiKit.Label(root, "", 14, UiKit.Dim, null, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(1200, 26));
            root.gameObject.SetActive(false);
        }

        static void Grain(RectTransform leaf)
        {
            var r = UiKit.Node(leaf, "Grain").gameObject.AddComponent<RawImage>().Fill();
            r.texture = Art.Texture("map/paper");
            r.raycastTarget = false;
            r.color = new Color(1, 1, 1, .35f);
            r.uvRect = new Rect(0, 0, .8f, .8f);
        }

        static ColorBlock Wash() => new()
        {
            normalColor = UiKit.Fade(Red, 0), highlightedColor = UiKit.Fade(Red, .12f), pressedColor = UiKit.Fade(Red, .24f), selectedColor = UiKit.Fade(Red, 0),
            disabledColor = UiKit.Fade(Red, 0), colorMultiplier = 1f, fadeDuration = .05f
        };

        /// <summary>A page that rolls under the wheel when there is more on it than it holds.</summary>
        static (ScrollRect, RectTransform) Roll(RectTransform leaf, Vector2 min, Vector2 max, float spacing)
        {
            var window = UiKit.Node(leaf, "Window").Fill();
            window.offsetMin = min; window.offsetMax = max;
            window.gameObject.AddComponent<RectMask2D>();
            var hit = window.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var inner = UiKit.Node(window, "Page");
            inner.anchorMin = new Vector2(0, 1); inner.anchorMax = Vector2.one; inner.pivot = new Vector2(.5f, 1);
            inner.sizeDelta = Vector2.zero;
            var v = UiKit.Stack(inner, spacing, 0);
            v.childForceExpandWidth = true;
            inner.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            var roll = window.gameObject.AddComponent<ScrollRect>();
            roll.viewport = window; roll.content = inner;
            roll.horizontal = false;
            roll.movementType = ScrollRect.MovementType.Clamped;
            roll.scrollSensitivity = 32f;
            return (roll, inner);
        }

        public void Show(List<CaseEntry> all, Func<List<string>> people, Func<List<string>> notebook, Func<List<string>> organization = null)
        {
            if (organization != null) this.organization = organization;
            cases = all;
            this.people = people;
            this.notebook = notebook;
            root.gameObject.SetActive(true);
            shownOnce = false;
            view = was = Views.Active;
            selected = Mathf.Max(0, In(view).FindIndex(c => c.Id == Followed));
            Show(Pages.Cases);
        }

        public void Hide() => root.gameObject.SetActive(false);

        // ------------------------------------------------------------------ for the smoke run

        internal CaseEntry Picked => page == Pages.Cases && selected < shown.Count ? shown[selected] : null;
        internal string Written => string.Join("\n", root.GetComponentsInChildren<Text>().Select(t => t.text));
        internal bool Pick(string id)
        {
            foreach (Views v in Enum.GetValues(typeof(Views)))
            {
                int at = In(v).FindIndex(c => c.Id == id);
                if (at < 0) continue;
                view = v; selected = at;
                Show(Pages.Cases);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the keys

        List<CaseEntry> In(Views v) => cases.Where(c => (c.Open ? Views.Active : c.State == CaseEntry.States.Done ? Views.Completed : Views.Failed) == v)
            .OrderBy(c => c.Main ? 0 : 1).ThenBy(c => c.StoryOrder).ThenBy(c => c.State == CaseEntry.States.Active ? 0 : 1).ToList();   // keeps the order they came in

        /// <summary>Keys while it is open: the arrows, F, the page numbers; side: another view; roll: the sheet up or down.</summary>
        public void Keys(bool up, bool down, bool follow, int number, int side = 0, int roll = 0)
        {
            if (number is >= 1 and <= 4) Show((Pages)(number - 1));
            if (roll != 0) sheetRoll.verticalNormalizedPosition = Mathf.Clamp01(sheetRoll.verticalNormalizedPosition - roll * .8f * sheetRoll.viewport.rect.height / Mathf.Max(1f, sheet.rect.height - sheetRoll.viewport.rect.height));
            if (page != Pages.Cases) return;
            if (side != 0) { view = (Views)(((int)view + side + 3) % 3); selected = 0; Show(Pages.Cases); return; }
            if (shown.Count == 0) return;
            if (up) { selected = (selected + shown.Count - 1) % shown.Count; Show(Pages.Cases); }
            if (down) { selected = (selected + 1) % shown.Count; Show(Pages.Cases); }
            if (follow) Track(shown[selected]);
        }

        public void ToMap() { if (Picked is { Open: true, Where: not null } c) Map?.Invoke(c); else UiKit.Tap("denied"); }

        void Track(CaseEntry c)
        {
            if (!c.Open) { UiKit.Tap("denied"); return; }
            UiKit.Tap("pin", -8f);
            Followed = Followed == c.Id ? "" : c.Id;
            Follow?.Invoke(Followed);
            Show(Pages.Cases);
        }

        // ------------------------------------------------------------------ what is written

        void Clear()
        {
            foreach (var g in made) { g.SetActive(false); UnityEngine.Object.Destroy(g); }
            made.Clear();
            picked = null;
        }

        Text Line(RectTransform under, string text, int size, Color color, Font font = null, FontStyle style = FontStyle.Normal)
        {
            var t = UiKit.Label(under, text, size, color, font != null ? font : UiKit.Serif, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.fontStyle = style;
            if (under == list || under == sheet) made.Add(t.gameObject);
            return t;
        }

        void Gap(RectTransform under, float high) { var g = UiKit.Node(under, "Gap"); UiKit.Width(g, 10, high); made.Add(g.gameObject); }

        void Show(Pages p)
        {
            bool turned = p != page;
            if (shownOnce) UiKit.Tap(turned || view != was ? "page" : "move", turned || view != was ? -8f : -15f);
            shownOnce = true;
            was = view;
            page = p;
            Clear();
            for (int i = 0; i < tabs.Count; i++) tabs[i].color = i == (int)p ? UiKit.Cream : UiKit.GiltDim;
            views.gameObject.SetActive(p == Pages.Cases);
            rule.gameObject.SetActive(p == Pages.Cases);
            keys.text = p == Pages.Cases ? $"Up / Down   choose      Left / Right   active, completed, failed      F   track      {Bindings.Name(Act.Map)}   on the map      1 2 3 4   pages      {Bindings.Name(Act.Journal)} or Esc   close"
                : $"Page Up / Page Down or the wheel   turn      1 2 3 4   pages      {Bindings.Name(Act.Journal)} or Esc   close";
            switch (p)
            {
                case Pages.Cases: Work(); break;
                case Pages.People:
                    Line(list, "People", 28, Ink, UiKit.SerifBold);
                    Line(list, "Whom you've met, and what they think of you.", 16, Faded);
                    foreach (var l in people()) Line(sheet, l, 16, l.StartsWith("  ") ? Faded : Ink, l.StartsWith("  ") ? null : UiKit.SerifBold);
                    break;
                case Pages.Notebook:
                    Line(list, "Notebook", 28, Ink, UiKit.SerifBold);
                    Line(list, "The police, the street, the talk, and where you've been.", 16, Faded);
                    foreach (var l in notebook()) if (l == "") Gap(sheet, 6); else Line(sheet, l, 16, l.StartsWith("  ") ? Ink : Rust, l.StartsWith("  ") ? null : UiKit.SerifBold);
                    break;
                case Pages.Organization:
                    // U009: two columns, so that it all stands on one page
                    bool right = false;
                    foreach (var l in organization())
                    {
                        bool head = l.StartsWith("# ");
                        if (l is "# Pending" or "# The others") right = true;
                        Line(right ? sheet : list, head ? l[2..].ToUpperInvariant() : l, head ? 15 : 14, head ? Rust : Ink, head ? UiKit.SerifBold : null);
                    }
                    break;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            LayoutRebuilder.ForceRebuildLayoutImmediate(sheet);
            sheetRoll.verticalNormalizedPosition = 1;
            sheetRoll.velocity = listRoll.velocity = Vector2.zero;
            if (turned || picked == null) list.anchoredPosition = Vector2.zero;
            if (picked == null) return;
            // the one picked stays in sight
            float top = -picked.anchoredPosition.y - picked.rect.height * (1 - picked.pivot.y), high = listRoll.viewport.rect.height, at = list.anchoredPosition.y;
            at = Mathf.Clamp(at, top + picked.rect.height + 12 - high, Mathf.Max(0, top - 44));
            list.anchoredPosition = new Vector2(0, Mathf.Clamp(at, 0, Mathf.Max(0, list.rect.height - high)));
        }

        void Work()
        {
            for (int i = 0; i < viewTabs.Count; i++)
            {
                int n = In((Views)i).Count;
                viewTabs[i].text = $"{(Views)i}{(n > 0 ? $"  {n}" : "")}";
                viewTabs[i].color = i == (int)view ? Red : Faded;
            }
            shown = In(view);
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, shown.Count - 1));
            string story = null;
            for (int i = 0; i < shown.Count; i++)
            {
                var c = shown[i];
                if (c.Story != story)
                {
                    if (story != null) Gap(list, 7);
                    story = c.Story;
                    Line(list, story.ToUpperInvariant() + (c.Main ? "   ·   main story" : ""), 13, Rust, UiKit.SerifBold);
                }
                Entry(c, i);
            }
            if (shown.Count == 0)
            {
                Gap(list, 6);
                Line(list, view switch { Views.Active => "Nothing on the books. Somebody will have work for you: ask around.", Views.Completed => "Nothing settled yet.", _ => "Nothing has gone wrong yet." }, 17, Faded, null, FontStyle.Italic);
            }
            else Sheet(shown[selected]);
        }

        void Entry(CaseEntry c, int n)
        {
            var b = UiKit.Button(list, c.Title, 18, () => { if (selected == n) Track(c); else { selected = n; Show(Pages.Cases); } }, n == selected ? UiKit.SerifBold : UiKit.Serif, Ink);
            var wash = Wash();
            if (n == selected) wash.normalColor = wash.selectedColor = UiKit.Fade(Rust, .2f);
            b.colors = wash;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var h = b.GetComponent<HorizontalLayoutGroup>();
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            h.spacing = 8;
            h.padding = new RectOffset(8, 8, 3, 3);
            // before it: followed, or not; after it: how it stands
            var dot = UiKit.Box(b.transform, c.Id == Followed ? Red : UiKit.Fade(Ink, 0));
            UiKit.Width(dot, 9, 9);
            dot.transform.SetAsFirstSibling();
            dot.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var title = b.GetComponentInChildren<Text>();
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string stands = c.Id == Followed ? "tracked" : c.State switch { CaseEntry.States.Available => "to begin", CaseEntry.States.Hunch => "a hunch", _ => "" };
            if (stands != "") UiKit.Label(b.transform, stands, 13, c.Id == Followed ? Red : Faded, UiKit.Serif, TextAnchor.MiddleRight).fontStyle = FontStyle.Italic;
            made.Add(b.gameObject);
            if (n == selected) picked = (RectTransform)b.transform;
        }

        // ------------------------------------------------------------------ the sheet

        void Sheet(CaseEntry c)
        {
            Line(sheet, c.Title, 29, Ink, UiKit.SerifBold);
            string stands = c.State switch { CaseEntry.States.Active => "in hand", CaseEntry.States.Available => "offered", CaseEntry.States.Hunch => "a hunch", CaseEntry.States.Done => "settled", _ => "it went wrong" };
            Line(sheet, $"{c.Story}   ·   {(string.IsNullOrEmpty(c.Giver) || c.Giver == "Your own" ? "your own business" : "from " + (c.Giver.StartsWith("A ") || c.Giver.StartsWith("The ") ? char.ToLowerInvariant(c.Giver[0]) + c.Giver[1..] : c.Giver))}   ·   {stands}", 15, c.State == CaseEntry.States.Failed ? Red : Faded, null, FontStyle.Italic);
            if (c.Chain.Count > 0) Chapters(c);
            Rule();
            if (c.Ending != "") Line(sheet, c.Ending, 19, c.State == CaseEntry.States.Failed ? Red : Ink);
            if (c.About != "") Line(sheet, c.About, c.Ending != "" ? 16 : 18, c.Ending != "" ? Faded : Ink);
            if (c.Steps.Count > 0)
            {
                Head(c.Open ? "TO DO" : "WHAT YOU DID");
                foreach (var t in c.Steps.OrderBy(t => t.Done ? 0 : t.Optional ? 2 : 1)) Tick(t);
            }
            else if (c.Standing != "") Line(sheet, c.Standing, 18, Ink);
            else if (c.Objective != "") Line(sheet, c.Objective, 18, Ink);
            if (c.Urgent != "") Line(sheet, c.Urgent, 16, Red, null, FontStyle.Italic);
            Directions(c);
            Block("WHAT", c.Things);
            // a quest's steps say already whom and where: here only the names, on a line
            if (c.About != "") { Names("WHO", c.Persons); Names("WHERE", c.Places); }
            else { Block("WHO", c.Persons); Block("WHERE", c.Places); }
            if (c.Reward != "" && c.Open) Block("WHAT'S IN IT", new List<string> { c.Reward });
            Block("WHAT YOU KNOW", c.Known.Concat(c.Notes).ToList());
            Block("WHAT YOU DON'T", c.Unknown);
            Block("LEADS", c.Leads);
            Block("IT CAME OF", c.CameOf);
        }

        /// <summary>U014: a slip on the sheet: where this begins (an offer), or where it goes on (work in hand), and how to get there.</summary>
        void Directions(CaseEntry c)
        {
            var ways = Ways(c);
            if (ways.Count == 0) return;
            Gap(sheet, 3);
            var tone = c.Begins ? Rust : Red;
            var slip = UiKit.Box(sheet, UiKit.Fade(tone, .1f)).rectTransform;
            made.Add(slip.gameObject);
            UiKit.Stack(slip, 2, 10).childForceExpandWidth = true;
            slip.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            Line(slip, c.Begins ? "WHERE IT BEGINS" : "WHERE TO GO NEXT", 14, tone, UiKit.SerifBold);
            foreach (var w in ways)
            {
                var row = UiKit.Row(slip, 8);
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                UiKit.Width(Line(row, w.What, 15, Faded, null, FontStyle.Italic), 78);
                var words = Line(row, w.Words, 16, w.Warn ? Red : Ink, w.What is "Speak to" or "Look for" or "Building" ? UiKit.SerifBold : null);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            var press = UiKit.Row(slip, 8);
            Small(press, c.Id == Followed ? "F   stop tracking" : "F   track this", () => Track(c));
            Small(press, $"{Bindings.Name(Act.Map)}   show on the map", ToMap);
        }

        void Small(RectTransform row, string words, Action act)
        {
            var b = UiKit.Button(row, words, 15, act, UiKit.SerifBold, Red);
            var w = Wash();
            w.normalColor = w.selectedColor = UiKit.Fade(Red, .08f);
            b.colors = w;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        void Rule() { var r = UiKit.Box(sheet, UiKit.Fade(Ink, .4f)); UiKit.Width(r, 40, 1.5f); made.Add(r.gameObject); }
        void Head(string text) { Gap(sheet, 1); Line(sheet, text, 13, Rust, UiKit.SerifBold); }

        void Block(string title, List<string> lines)
        {
            if (lines.Count == 0) return;
            Head(title);
            foreach (var l in lines) Line(sheet, "–  " + l, 16, Ink);
        }

        void Names(string title, List<string> names) { if (names.Count > 0) { Head(title); Line(sheet, string.Join("   ·   ", names), 16, Ink); } }

        /// <summary>The chapters of the storyline he knows of, in order; open-ended while there may be more.</summary>
        void Chapters(CaseEntry c)
        {
            var row = UiKit.Row(sheet, 7);
            made.Add(row.gameObject);
            for (int i = 0; i < c.Chain.Count; i++)
            {
                var (title, state, here) = c.Chain[i];
                if (i > 0) UiKit.Width(UiKit.Box(row, UiKit.Fade(Ink, .5f)), 16, 1.5f);
                Mark(row, state is CaseEntry.States.Done, state is CaseEntry.States.Failed, 11);
                Line(row, title, 14, here ? Ink : Faded, here ? UiKit.SerifBold : null).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            if (c.ChainOpen) { UiKit.Width(UiKit.Box(row, UiKit.Fade(Ink, .3f)), 16, 1.5f); Line(row, "...", 14, Faded).horizontalOverflow = HorizontalWrapMode.Overflow; }
        }

        /// <summary>A box drawn with the pen: empty, filled (done) or struck through in red (it went wrong).</summary>
        static void Mark(RectTransform row, bool done, bool wrong, float size)
        {
            var box = UiKit.Box(row, wrong ? Red : Ink);
            UiKit.Width(box, size, size);
            var inner = UiKit.Box(box.transform, Paper).Fill(1.5f);
            if (done) UiKit.Box(inner.transform, Ink).Fill(1.8f);
            if (wrong) { var s = UiKit.Box(inner.transform, Red).At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, 1.8f)); s.transform.localRotation = Quaternion.Euler(0, 0, 45); }
        }

        void Tick(CaseEntry.Step t)
        {
            var row = UiKit.Row(sheet, 10);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            made.Add(row.gameObject);
            var hold = UiKit.Row(row, 0);
            hold.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 5, 0);
            Mark(hold, t.Done, false, 13);
            var words = Line(row, t.Text + (t.Optional && !t.Done ? "   <i>(if you like)</i>" : ""), 17, t.Done ? Faded : Ink);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }
    }
}
