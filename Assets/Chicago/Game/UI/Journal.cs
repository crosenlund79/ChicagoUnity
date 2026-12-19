using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U003: Danny's journal (the original's Journal and Notebook over the Casebook's sheets). Three pages: the cases (active,
    /// available, completed; one followed, shown on the HUD and both maps), the people he knows and what they think of him,
    /// and the notebook (the police, what he has paid and to whom). Built when it opens, from a few dozen lines: it opens at once.
    /// </summary>
    public class Journal
    {
        public enum Pages { Cases, People, Notebook, Organization }
        readonly RectTransform root, list, sheet;
        readonly Text heading;
        readonly List<GameObject> made = new();
        List<CaseEntry> cases = new();
        Func<List<string>> people = () => new(), notebook = () => new(), organization = () => new();
        Pages page;
        int selected;
        public string Followed = "";
        public bool Open => root.gameObject.activeSelf;
        public event Action<string> Follow;

        public Journal(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Journal", 40, true);
            root = UiKit.Node(canvas.transform, "Journal").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("120e0b"), .94f)).Fill();
            heading = UiKit.Label(root, "", 26, UiKit.Copper, UiKit.SerifBold, TextAnchor.MiddleLeft).At(new Vector2(0, 1), new Vector2(60, 30), new Vector2(900, 40));
            var tabs = UiKit.Row(root, 4).At(new Vector2(1, 1), new Vector2(-60, 30), new Vector2(740, 40));
            tabs.pivot = new Vector2(1, 1);
            UiKit.Button(tabs, "1  Cases", 17, () => Show(Pages.Cases));
            UiKit.Button(tabs, "2  People", 17, () => Show(Pages.People));
            UiKit.Button(tabs, "3  Notebook", 17, () => Show(Pages.Notebook));
            UiKit.Button(tabs, "4  Organization", 17, () => Show(Pages.Organization));
            list = UiKit.Node(root, "List");
            list.anchorMin = new Vector2(0, 0); list.anchorMax = new Vector2(.36f, 1);
            list.offsetMin = new Vector2(60, 70); list.offsetMax = new Vector2(-10, -86);
            var lv = UiKit.Stack(list, 2, 0); lv.childForceExpandWidth = true; lv.GetComponent<ContentSizeFitter>().enabled = false;
            sheet = UiKit.Node(root, "Sheet");
            sheet.anchorMin = new Vector2(.36f, 0); sheet.anchorMax = new Vector2(1, 1);
            sheet.offsetMin = new Vector2(20, 70); sheet.offsetMax = new Vector2(-60, -86);
            var sv = UiKit.Stack(sheet, 6, 0); sv.childForceExpandWidth = true; sv.GetComponent<ContentSizeFitter>().enabled = false;
            UiKit.Label(root, "Up / Down   choose      F   follow      1 2 3 4   pages      J or Esc   close", 14, UiKit.Dim, null, TextAnchor.MiddleCenter)
                .At(new Vector2(.5f, 0), new Vector2(0, -30), new Vector2(1200, 30));
            root.gameObject.SetActive(false);
        }

        public void Show(List<CaseEntry> all, Func<List<string>> people, Func<List<string>> notebook, Func<List<string>> organization = null)
        {
            if (organization != null) this.organization = organization;
            cases = Order(all);
            this.people = people;
            this.notebook = notebook;
            root.gameObject.SetActive(true);
            selected = Mathf.Max(0, cases.FindIndex(c => c.Id == Followed));
            Show(Pages.Cases);
        }

        public void Hide() => root.gameObject.SetActive(false);

        static List<CaseEntry> Order(List<CaseEntry> all)
        {
            var o = new List<CaseEntry>();
            o.AddRange(all.FindAll(c => c.State == CaseEntry.States.Active));
            o.AddRange(all.FindAll(c => c.State is CaseEntry.States.Available or CaseEntry.States.Hunch));
            o.AddRange(all.FindAll(c => !c.Open));
            return o;
        }

        static string Section(CaseEntry c) => c.State == CaseEntry.States.Active ? "ACTIVE" : c.Open ? "AVAILABLE" : "COMPLETED";

        /// <summary>Keys while it is open: the arrows, F, the page numbers.</summary>
        public void Keys(bool up, bool down, bool follow, int number)
        {
            if (number is >= 1 and <= 4) Show((Pages)(number - 1));
            if (page != Pages.Cases || cases.Count == 0) return;
            if (up) { selected = (selected + cases.Count - 1) % cases.Count; Show(Pages.Cases); }
            if (down) { selected = (selected + 1) % cases.Count; Show(Pages.Cases); }
            if (follow) Track(cases[selected]);
        }

        void Track(CaseEntry c)
        {
            Followed = Followed == c.Id || !c.Open ? "" : c.Id;
            Follow?.Invoke(Followed);
            Show(Pages.Cases);
        }

        void Clear()
        {
            foreach (var g in made) UnityEngine.Object.Destroy(g);
            made.Clear();
        }

        Text Line(RectTransform under, string text, int size, Color color, Font font = null)
        {
            var t = UiKit.Label(under, text, size, color, font);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            made.Add(t.gameObject);
            return t;
        }

        void Show(Pages p)
        {
            page = p;
            Clear();
            switch (p)
            {
                case Pages.Cases:
                    heading.text = "CASEBOOK";
                    string section = "";
                    for (int i = 0; i < cases.Count; i++)
                    {
                        var c = cases[i];
                        if (Section(c) != section) { section = Section(c); Line(list, section, 14, UiKit.Copper); }
                        int n = i;
                        string mark = c.Id == Followed ? "»  " : "    ";
                        var b = UiKit.Button(list, mark + c.Title, 17, () => { selected = n; Show(Pages.Cases); }, null, i == selected ? UiKit.Cream : c.Open ? UiKit.Gilt : UiKit.Dim);
                        made.Add(b.gameObject);
                    }
                    if (cases.Count == 0) Line(list, "Nothing on the books. Rourke will have work for you.", 17, UiKit.Dim);
                    else Sheet(cases[Mathf.Clamp(selected, 0, cases.Count - 1)]);
                    break;
                case Pages.People:
                    heading.text = "PEOPLE";
                    foreach (var l in people()) Line(sheet, l, 16, l.StartsWith("  ") ? UiKit.Dim : UiKit.Cream);
                    break;
                case Pages.Notebook:
                    heading.text = "NOTEBOOK";
                    foreach (var l in notebook()) Line(sheet, l, 16, l.StartsWith("  ") ? UiKit.Dim : UiKit.Cream);
                    break;
                case Pages.Organization:
                    // U009: two columns, so that it all stands on one page
                    heading.text = "ORGANIZATION";
                    bool right = false;
                    foreach (var l in organization())
                    {
                        bool head = l.StartsWith("# ");
                        if (l is "# Pending" or "# The others") right = true;
                        Line(right ? sheet : list, head ? l[2..].ToUpperInvariant() : l, head ? 15 : 14, head ? UiKit.Copper : UiKit.Cream);
                    }
                    break;
            }
        }

        void Sheet(CaseEntry c)
        {
            Line(sheet, c.Title.ToUpperInvariant(), 22, UiKit.Copper, UiKit.SerifBold);
            Line(sheet, $"{(c.Giver ?? "Your own")}'s business   ·   {Section(c).ToLowerInvariant()}{(c.State == CaseEntry.States.Hunch ? " (a hunch)" : "")}", 14, UiKit.Dim);
            if (c.Standing != "") Line(sheet, c.Standing, 18, UiKit.Cream, UiKit.Serif);
            else if (c.Objective != "") Line(sheet, c.Objective, 18, UiKit.Cream, UiKit.Serif);
            Block("WHAT", c.Things);
            Block("WHO", c.Persons);
            Block("WHERE", c.Places);
            var known = new List<string>(c.Known);
            known.AddRange(c.Notes);
            Block("WHAT YOU KNOW", known);
            Block("WHAT YOU DON'T", c.Unknown);
            Block("LEADS", c.Leads);
            if (c.Open && c.Where != null)
                Line(sheet, c.Id == Followed ? "F   stop following (marked on the map)" : "F   follow (mark it on the map)", 14, UiKit.Gilt);
        }

        void Block(string title, List<string> lines)
        {
            if (lines.Count == 0) return;
            Line(sheet, title, 13, UiKit.Copper);
            foreach (var l in lines) Line(sheet, "–  " + l, 16, UiKit.Cream);
        }
    }
}
