using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// The whole city on one sheet (M), since U005 a printed street atlas (Tools/map/atlas.py draws it from the city's own
    /// layout). Drag to look round, the wheel to come closer, a click on a badge or in the index to be shown the way there.
    /// Time stands still meanwhile. Nothing is laid out again unless the sheet is moved or something is picked.
    /// </summary>
    public partial class CityMap
    {
        public const float SheetMargin = 300f, PlaceSize = 42f, JobSize = 46f, DannySize = 44f, CarSize = 52f;
        const float Margin = 22f, KeyWidth = 292f, Closest = 2f, Step = 1.2f, ClickSlack = 5f;

        class Badge
        {
            public MapPlace Place;
            public RectTransform Pin;
            public Text Name;
            public Vector2 Aside, At;   // moved aside from its neighbours; where it was last put
            public bool Job, Seen;
        }

        static readonly Color InkBrown = UiKit.Hex("3b2a19"), Paper = UiKit.Hex("efe5cb"), Red = UiKit.Hex("a5301f"), Faded = UiKit.Hex("6b5638"), DoorOpen = UiKit.Hex("e0a02c");
        static readonly HashSet<string> Unnamed = new() { "Railroad embankment", "Bridge tender", "Tannery stack", "St. Brendan's tower" };

        readonly City city;
        readonly DistrictData data;
        readonly Rooms rooms;
        readonly Guide guide;
        readonly Rect whole;
        readonly RectTransform root, frame, sheet, names, pins, danny, car, flag, goal, halo, tag;
        readonly MapInk ink;
        readonly Text tagText;
        Text going, goingFar;
        Button clear;
        readonly List<Badge> badges = new();
        readonly List<Text> labels = new();
        readonly HashSet<int> marked = new();
        readonly List<(Vector2 at, Vector2 across)> deadEnds;
        readonly Dictionary<string, Text> index = new();
        // U011: the index in drawers, and the sheet with what Danny knows of
        readonly List<(Badge badge, RectTransform row)> rows = new();
        readonly Dictionary<string, Text> tabs = new();
        string drawer = "Night";
        bool pulled;
        int spreadSet;
        Text folio;
        int used;
        Vector2 centre, home, held, pressed, carAt;
        float scale = 6f, minute, spreadFor = -1f;
        bool dragging, moved, wasRight;
        Badge hover;
        Vector2? goalAt;

        public bool Open => root.gameObject.activeSelf;
        public float Scale => scale;
        public Vector2 Centre => centre;
        public int Badges => badges.Count;
        /// <summary>The scale at which the whole sheet is seen.</summary>
        public float Farthest => Mathf.Max(whole.width / Mathf.Max(1, frame.rect.width - 10f), whole.height / Mathf.Max(1, frame.rect.height - 10f));

        public CityMap(Transform parent, City city, Rooms rooms, Guide guide)
        {
            this.city = city;
            this.rooms = rooms;
            this.guide = guide;
            data = city.All;
            whole = Map.Grow(data.bounds, SheetMargin);
            deadEnds = DeadEnds(data);
            var canvas = UiKit.Canvas(parent, "City map", 50, true);
            root = UiKit.Node(canvas.transform, "Map").Fill();
            UiKit.Box(root, UiKit.Hex("1d140d")).Fill();
            frame = UiKit.Box(root, UiKit.Hex("2a1c11")).rectTransform;
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = new Vector2(Margin, Margin);
            frame.offsetMax = new Vector2(-2 * Margin - KeyWidth, -Margin);
            frame.gameObject.AddComponent<RectMask2D>().padding = Vector4.one * 5f;   // the rim's line stands this far in

            sheet = UiKit.Node(frame, "Atlas");
            sheet.sizeDelta = whole.size;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    Lay("map/atlas_" + j + i, new Rect(i / 3f, (2 - j) / 3f, 1 / 3f, 1 / 3f), new Rect(0, 0, 1, 1));
            Lay("map/paper", new Rect(0, 0, 1, 1), new Rect(0, 0, whole.width / 3400f, whole.height / 3400f));
            Lay("map/creases", new Rect(0, 0, 1, 1), new Rect(0, 0, 1, 1));

            names = UiKit.Node(frame, "Names").Fill();
            ink = UiKit.Node(frame, "Ink").gameObject.AddComponent<MapInk>().Fill();
            ink.raycastTarget = false;
            ink.Paint = Paint;
            pins = UiKit.Node(frame, "Badges").Fill();
            halo = UiKit.Picture(pins, MapPlaces.Icon("chosen"), Vector2.one * (PlaceSize + 18f)).rectTransform;
            foreach (var p in MapPlaces.Of(city))
            {
                Add(p, PlaceSize, false);
                if (p.Building >= 0 && p.Found is null or "map") marked.Add(p.Building);
            }
            car = UiKit.Picture(pins, MapPlaces.Icon("motor"), Vector2.one * CarSize).rectTransform;
            goal = UiKit.Picture(pins, MapPlaces.Icon("goal"), Vector2.one * PlaceSize).rectTransform;
            flag = UiKit.Picture(pins, MapPlaces.Icon("flag"), Vector2.one * JobSize).rectTransform;
            flag.pivot = new Vector2(.297f, .05f);   // the foot of its staff
            danny = UiKit.Picture(pins, MapPlaces.Icon("danny"), Vector2.one * DannySize).rectTransform;
            var back = UiKit.Box(frame, Paper);
            back.gameObject.AddComponent<Outline>().effectColor = InkBrown;
            tag = back.rectTransform;
            tagText = UiKit.Label(tag, "", 16, InkBrown, UiKit.SerifBold, TextAnchor.MiddleCenter).Fill();
            UiKit.Rim(frame).Fill();
            Key();
            MakeTurf();
            root.gameObject.SetActive(false);
        }

        void Lay(string name, Rect part, Rect uv)
        {
            var r = UiKit.Node(sheet, name).gameObject.AddComponent<RawImage>();
            r.texture = Art.Texture(name);
            r.raycastTarget = false;
            r.uvRect = uv;
            r.rectTransform.anchorMin = part.min;
            r.rectTransform.anchorMax = part.max;
            r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero;
        }

        Badge Add(MapPlace p, float size, bool job)
        {
            var pin = UiKit.Picture(pins, MapPlaces.Icon(p.Icon), Vector2.one * (p.Close ? size * .66f : p.Found != null ? size * .84f : size)).rectTransform;
            var name = UiKit.Label(names, p.Name, 14, InkBrown, UiKit.SerifBold, TextAnchor.MiddleCenter);
            Halo(name);
            name.rectTransform.sizeDelta = new Vector2(10, 10);
            var b = new Badge { Place = p, Pin = pin, Name = name, Job = job };
            badges.Add(b);
            return b;
        }

        static void Halo(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = UiKit.Fade(Paper, .92f);
            o.effectDistance = new Vector2(1.6f, 1.6f);
        }

        /// <summary>A1 to H8, the squares printed along the edge.</summary>
        public string Square(Vector2 p) =>
            $"{"ABCDEFGH"[Mathf.Clamp((int)((p.x - data.bounds.xMin) / data.bounds.width * 8f), 0, 7)]}{Mathf.Clamp((int)((p.y - data.bounds.yMin) / data.bounds.height * 8f), 0, 7) + 1}";

        // ------------------------------------------------------------------ the index beside the sheet

        static ColorBlock Wash(float normal, float over, float down) => new()
        {
            normalColor = UiKit.Fade(Red, normal), highlightedColor = UiKit.Fade(Red, over), pressedColor = UiKit.Fade(Red, down), selectedColor = UiKit.Fade(Red, normal),
            disabledColor = UiKit.Fade(Red, normal * .3f), colorMultiplier = 1, fadeDuration = .05f
        };

        void Key()
        {
            var key = UiKit.Box(root, Paper).rectTransform;
            key.anchorMin = new Vector2(1, 0);
            key.anchorMax = Vector2.one;
            key.offsetMin = new Vector2(-Margin - KeyWidth, Margin);
            key.offsetMax = new Vector2(-Margin, -Margin);
            UiKit.Box(UiKit.Box(key, UiKit.Fade(InkBrown, .75f)).Fill(5f).transform, Paper).Fill(1.5f);

            const float left = 16f, wide = KeyWidth - 2 * left;
            UiKit.Label(key, "INDEX OF PLACES", 18, Red, UiKit.SerifBold, TextAnchor.MiddleCenter).At(new Vector2(0, 1), new Vector2(left, 12), new Vector2(wide, 24));
            float tab = wide / MapPlaces.Drawers.Length;
            for (int i = 0; i < MapPlaces.Drawers.Length; i++)
            {
                string d = MapPlaces.Drawers[i];
                var b = UiKit.Button(key, d, 14, () => Pull(d), UiKit.SerifBold, InkBrown, TextAnchor.MiddleCenter).At(new Vector2(0, 1), new Vector2(left + i * tab, 38), new Vector2(tab - 3, 21));
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(1, 1, 1, 1);
                b.colors = Wash(.06f, .2f, .35f);
                tabs[d] = b.GetComponentInChildren<Text>();
            }
            float y = RowsFrom + RowsMost * RowHigh;
            foreach (var b in badges.Where(b => b.Place.Listed).OrderBy(b => Order(b.Place.Icon)).ThenBy(b => b.Place.Name))
            {
                var place = b.Place;
                var row = UiKit.Node(key, place.Id).At(new Vector2(0, 1), new Vector2(left - 4, RowsFrom), new Vector2(wide + 8, RowHigh)).gameObject.AddComponent<Image>();
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.colors = Wash(0, .16f, .3f);
                button.onClick.AddListener(() => { Pick(b); if (guide.Chosen != null) { centre = place.Pos; Refresh(); } });
                UiKit.Picture(row.transform, MapPlaces.Icon(place.Icon), Vector2.one * 19f).At(new Vector2(0, .5f), new Vector2(4, 0));
                index[place.Id] = UiKit.Label(row.transform, place.Name, 15, InkBrown, UiKit.Serif).At(new Vector2(0, .5f), new Vector2(32, 0), new Vector2(wide - 70, 20));
                UiKit.Label(row.transform, Square(place.Pos), 14, Faded, UiKit.SerifBold, TextAnchor.MiddleRight).At(new Vector2(1, .5f), new Vector2(-5, 0), new Vector2(30, 20));
                rows.Add((b, row.rectTransform));
            }
            folio = UiKit.Label(key, "", 13, Faded, UiKit.Serif, TextAnchor.MiddleCenter).At(new Vector2(0, 1), new Vector2(left, y - 2), new Vector2(wide, 18));
            y += 14f;
            y += 5f;
            UiKit.Box(key, UiKit.Fade(InkBrown, .6f)).At(new Vector2(0, 1), new Vector2(left, y), new Vector2(wide, 1.5f));
            y += 5f;
            var signs = new[] { ("danny", "You"), ("goal", "Where you're going"), ("motor", "Your car"), ("flag", "Case you follow"), ("job", "Next in a job"), ("offer", "A job begins"), ("police", "Police post") };
            float second = left + wide * .44f;
            for (int i = 0; i < signs.Length; i++)
            {
                float x = i % 2 == 0 ? left : second, at = y + i / 2 * 19f;
                UiKit.Picture(key, MapPlaces.Icon(signs[i].Item1), Vector2.one * 19f).At(new Vector2(0, 1), new Vector2(x, at));
                UiKit.Label(key, signs[i].Item2, 14, InkBrown, UiKit.Serif).At(new Vector2(0, 1), new Vector2(x + 27, at), new Vector2(120, 22));
            }
            y += 3 * 19f;
            UiKit.Box(key, InkBrown).At(new Vector2(0, 1), new Vector2(second + 5, y + 5), new Vector2(12, 12));
            UiKit.Box(key, DoorOpen).At(new Vector2(0, 1), new Vector2(second + 7, y + 7), new Vector2(8, 8));
            UiKit.Label(key, "Door open now", 14, InkBrown, UiKit.Serif).At(new Vector2(0, 1), new Vector2(second + 27, y), new Vector2(120, 22));
            y += 19f;
            UiKit.Box(key, InkBrown).At(new Vector2(0, 1), new Vector2(left + 3, y + 8), new Vector2(18, 7));
            UiKit.Box(key, Red).At(new Vector2(0, 1), new Vector2(left + 5, y + 10), new Vector2(14, 3));
            UiKit.Label(key, "Dead end", 14, InkBrown, UiKit.Serif).At(new Vector2(0, 1), new Vector2(left + 27, y), new Vector2(120, 22));

            // from the bottom up: the keys, the buttons, where he is going
            UiKit.Label(key, "Drag  look round     Wheel  closer, farther\nClick  go to a place     Right click  to a spot", 12, Faded, UiKit.Serif, TextAnchor.MiddleCenter).At(Vector2.zero, new Vector2(left, -9), new Vector2(wide, 30));
            float third = wide / 4f;
            Small("R  You", 0, Recentre);
            Small("C  City", 1, ShowCity);
            clear = Small("X  Clear", 2, ClearGoal);
            Small("T  Turf", 3, ToggleTurf);
            goingFar = UiKit.Label(key, "", 14, Faded, UiKit.Serif, TextAnchor.MiddleCenter).At(Vector2.zero, new Vector2(left, -68), new Vector2(wide, 18));
            going = UiKit.Label(key, "", 17, Red, UiKit.SerifBold, TextAnchor.MiddleCenter).At(Vector2.zero, new Vector2(left, -86), new Vector2(wide, 20));

            Button Small(string words, int n, Action act)
            {
                var b = UiKit.Button(key, words, 15, act, UiKit.SerifBold, Red, TextAnchor.MiddleCenter).At(Vector2.zero, new Vector2(left + n * third, -41), new Vector2(third - 4, 24));
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(2, 2, 1, 1);
                b.colors = Wash(.10f, .24f, .4f);
                return b;
            }
        }

        const float RowsFrom = 62f, RowHigh = 17.6f;
        const int RowsMost = 22;

        /// <summary>U011: a drawer of the index pulled out: its places in the list, and all of them on the sheet at any distance.</summary>
        public void Pull(string d) { pulled = d != drawer || !pulled; drawer = d; File(); Refresh(); }

        /// <summary>The rows of the drawer that is out, only what Danny knows of.</summary>
        void File()
        {
            int n = 0, known = 0;
            foreach (var (b, row) in rows)
            {
                bool his = MapPlaces.Knows(b.Place), here = his && MapPlaces.Drawer(b.Place.Icon) == drawer && n < RowsMost;
                if (his) known++;
                if (row.gameObject.activeSelf != here) row.gameObject.SetActive(here);
                if (here) row.anchoredPosition = new Vector2(row.anchoredPosition.x, -(RowsFrom + RowHigh * n++));
            }
            foreach (var t in tabs) t.Value.color = t.Key == drawer ? Red : InkBrown;
            folio.text = $"{known} places known";
        }

        /// <summary>For the smoke run: how many rows each drawer holds now.</summary>
        internal int RowsIn(string d) => rows.Count(r => MapPlaces.Knows(r.badge.Place) && MapPlaces.Drawer(r.badge.Place.Icon) == d);
        internal bool Shows(string id) => badges.Find(b => b.Place.Id == id) is { } b && Showing(b);

        /// <summary>U011: is it on the sheet at this distance? The new places from the streets' names on; what is hidden stays so.</summary>
        bool Showing(Badge b) => b.Job || MapPlaces.Knows(b.Place) && (b.Place.Id == guide.Chosen?.Id || (!b.Place.Close || scale < 4.5f) && (b.Place.Found == null || scale < 6.5f || pulled && MapPlaces.Drawer(b.Place.Icon) == drawer));

        static int Order(string icon) => icon switch { "home" => 0, "bar" => 1, "doctor" => 2, "contact" => 4, "civic" => 5, "press" => 5, "union" => 5, "freight" => 5, "chapel" => 5, _ => 3 };

        // ------------------------------------------------------------------ open, moved and shut

        /// <param name="jobs">The cases; those with somewhere to go are marked.</param>
        public void Show(Vector2 at, float heading, Car mine, float minute, IReadOnlyList<CaseEntry> jobs, string followed, Chicago.Simulation.Organizations orgs = null, int night = 1)
        {
            turf = orgs; turfNight = night;
            this.minute = minute;
            root.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            centre = home = at;
            var d = city.At(at).play_area;
            scale = Mathf.Clamp(Mathf.Max(d.width / frame.rect.width, d.height / frame.rect.height) * .8f, Closest, Farthest);
            danny.localRotation = Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg - 90f);
            car.gameObject.SetActive(mine != null);
            if (mine != null)
            {
                car.localRotation = Quaternion.Euler(0, 0, -mine.Heading * Mathf.Rad2Deg);
                carAt = mine.Pos;
            }
            foreach (var b in badges)
                if (b.Job) { UnityEngine.Object.Destroy(b.Pin.gameObject); UnityEngine.Object.Destroy(b.Name.gameObject); }
            badges.RemoveAll(b => b.Job);
            goalAt = null;
            foreach (var c in jobs)
            {
                if (!c.Open || c.Where == null) continue;
                // U013: the other places where something of it can be done
                foreach (var (name, spot) in c.Marks)
                    if ((spot - c.Where.Value).sqrMagnitude > 1f) Add(new MapPlace { Id = $"case:{c.Id}:{name}", Name = $"{c.Title}: {name}", Icon = "job", Pos = spot }, JobSize * .8f, true).Pin.SetSiblingIndex(car.GetSiblingIndex());
                if (c.Id == followed) { goalAt = c.Where; continue; }
                var b = Add(new MapPlace { Id = "case:" + c.Id, Name = c.Begins ? $"Begins here: {c.Title}" : $"{c.Title}{(c.WhereName != "" ? $": {c.WhereName}" : "")}", Icon = c.State == CaseEntry.States.Active && c.Sure ? "job" : "offer", Pos = c.Where.Value }, JobSize, true);
                b.Pin.SetSiblingIndex(car.GetSiblingIndex());
            }
            dragging = moved = false;
            hover = null;
            spreadFor = -1f;
            pulled = false;
            File();
            guide.Plan(home);
            Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        /// <param name="mouse">Where it points, in screen pixels.</param>
        public void Update(Vector2 mouse, bool down, bool right, float wheel)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, mouse, null, out var at);
            at -= frame.rect.center;
            bool over = Mathf.Abs(at.x) < frame.rect.width * .5f && Mathf.Abs(at.y) < frame.rect.height * .5f;
            if (wheel != 0 && over) Zoom(wheel > 0 ? 1f / Step : Step, at);
            if (down && (dragging || over))
            {
                if (!dragging) { pressed = at; moved = false; }
                else if (moved || (at - pressed).magnitude > ClickSlack)
                {
                    // a hand that shakes is still a click; a drag moves the sheet from where it was taken hold of
                    Pan(at - (moved ? held : pressed));
                    moved = true;
                }
                dragging = true;
            }
            else
            {
                if (dragging && !moved && over && Under(at) is { } b) Pick(b);
                dragging = false;
            }
            if (right && !wasRight && over) Mark(centre + new Vector2(at.x, -at.y) * scale);
            wasRight = right;
            held = at;
            var now = over && !(dragging && moved) ? Under(at) : null;
            if (now != hover) { hover = now; Refresh(); }
        }

        /// <summary>Closer (below 1) or farther, keeping what lies under this point of the sheet where it is.</summary>
        public void Zoom(float by, Vector2 at)
        {
            float was = scale;
            scale = Mathf.Clamp(scale * by, Closest, Farthest);
            centre += new Vector2(at.x, -at.y) * (was - scale);
            Refresh();
        }

        public void Pan(Vector2 by) { centre -= new Vector2(by.x, -by.y) * scale; Refresh(); }
        /// <summary>U013: opened at a place (from the journal).</summary>
        public void LookAt(Vector2 at) { centre = at; Refresh(); }
        /// <summary>U014: somewhere the journal points to: in the middle, and near enough to read the streets round it.</summary>
        public void LookClose(Vector2 at) { centre = at; scale = Mathf.Clamp(Mathf.Min(scale, 6f), Closest, Farthest); Refresh(); }
        public void Recentre() { centre = home; scale = Mathf.Min(scale, 9f); Refresh(); }
        public void ShowCity() { scale = Farthest; Refresh(); }
        public void ClearGoal() { guide.Clear(); guide.Plan(home); Refresh(); }

        // ------------------------------------------------------------------ picking where to go

        Badge Under(Vector2 at)
        {
            Badge best = null;
            float bestD = PlaceSize * .55f;
            foreach (var b in badges)
            {
                if (!b.Seen) continue;
                float d = (b.At - at).magnitude;
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        /// <summary>Where on the screen a place's badge lies (pixels), or null when it is off the sheet.</summary>
        public Vector2? OnScreen(string id)
        {
            var b = badges.Find(x => x.Place.Id == id);
            return b == null || !b.Seen ? null : RectTransformUtility.WorldToScreenPoint(null, b.Pin.position);
        }

        /// <summary>How near the two nearest badges lie, and whether every badge seen is wholly inside the frame (ui px).</summary>
        public (float nearest, bool inside) Crowding()
        {
            float nearest = float.MaxValue, w = frame.rect.width * .5f - PlaceSize * .5f, h = frame.rect.height * .5f - PlaceSize * .5f;
            bool inside = true;
            var seen = badges.Where(b => b.Seen).ToList();
            for (int i = 0; i < seen.Count; i++)
            {
                inside &= Mathf.Abs(seen[i].At.x) <= w && Mathf.Abs(seen[i].At.y) <= h;
                for (int j = i + 1; j < seen.Count; j++) nearest = Mathf.Min(nearest, (seen[i].At - seen[j].At).magnitude);
            }
            return (nearest, inside);
        }

        /// <summary>Picked, a place is where he is going; picked again, it is let go.</summary>
        void Pick(Badge b)
        {
            UiKit.Tap("pin", -8f);
            if (guide.Chosen?.Id == b.Place.Id) guide.Clear();
            else guide.Choose(b.Place.Id, b.Place.Name, b.Place.Pos);
            guide.Plan(home);
            Refresh();
        }

        /// <summary>A cross anywhere on the sheet: on the nearest street to it.</summary>
        public void Mark(Vector2 p)
        {
            StreetData best = null;
            float bestD = float.MaxValue;
            Vector2 at = p;
            foreach (var s in data.streets)
            {
                Rect r = Map.Grow(s.rect, -20f);
                Vector2 q = new(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
                float d = (q - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; at = q; }
            }
            if (best == null || bestD > 900f * 900f) return;
            UiKit.Tap("pin", -8f);
            guide.Choose("spot", best.name, at);
            guide.Plan(home);
            Refresh();
        }

        // ------------------------------------------------------------------ the sheet

        /// <summary>A place on the sheet, from the middle of the frame.</summary>
        Vector2 Pin(Vector2 p) => new((p.x - centre.x) / scale, (centre.y - p.y) / scale);
        bool Seen(Vector2 pin, float margin = 0) => Mathf.Abs(pin.x) < frame.rect.width * .5f + margin && Mathf.Abs(pin.y) < frame.rect.height * .5f + margin;
        Vector2 Inside(Vector2 pin, float by)
        {
            float w = frame.rect.width * .5f - by - 7f, h = frame.rect.height * .5f - by - 7f;
            return new Vector2(Mathf.Clamp(pin.x, -w, w), Mathf.Clamp(pin.y, -h, h));
        }

        static readonly Color32 Subway = new(46, 88, 104, 230), Sewer = new(112, 84, 52, 200), Freight = new(90, 90, 90, 200);

        /// <summary>U007: what lies under the streets, in its place: the subway's tracks and stations, the sewers dashed, the freight tunnel dotted, the manholes.</summary>
        void Underground(MapInk s)
        {
            foreach (var n in Below.Networks)
            {
                if (n.kind == "subway") continue;
                bool sewer = n.kind == "sewer";
                foreach (var r in n.rooms)
                {
                    Rect q = Below.Up(r.room);
                    bool along = q.width >= q.height;
                    Vector2 a = along ? new Vector2(q.xMin, q.center.y) : new Vector2(q.center.x, q.yMin), b = along ? new Vector2(q.xMax, q.center.y) : new Vector2(q.center.x, q.yMax);
                    s.Line(Pin(a), Pin(b), sewer ? 3f : 2.5f, sewer ? Sewer : Freight, sewer ? 9f : 3f, sewer ? 6f : 5f);
                }
                if (scale < 9f) foreach (var h in n.hatches) { s.Dot(Pin(h.pos), 3.4f, InkBrown); s.Dot(Pin(h.pos), 2f, sewer ? Sewer : Freight); }
            }
            foreach (var t in Below.Tracks)
                for (int i = 1; i < t.points.Length; i++) s.Line(Pin(Below.Up(t.points[i - 1])), Pin(Below.Up(t.points[i])), 3.5f, Subway);
            foreach (var st in Below.Stations)
            {
                Vector2 at = Pin(Below.Up((st.stops[0] + st.stops[1]) * .5f));
                s.Dot(at, 7.5f, InkBrown);
                s.Dot(at, 5.5f, Subway);
                s.Dot(at, 2.2f, Paper);
            }
        }

        void Paint(MapInk s)
        {
            if (TurfOn) PaintTurf(s);   // U009
            Underground(s);
            if (scale < 9f)
                foreach (var r in rooms.Places)
                {
                    if (r.Record == null || !r.Opens(minute)) continue;
                    Vector2 at = Pin(r.Record.entrance);
                    if (!Seen(at)) continue;
                    s.Dot(at, 4.6f, InkBrown);
                    s.Dot(at, 3.2f, DoorOpen);
                }
            foreach (var (at, across) in deadEnds)
            {
                Vector2 p = Pin(at);
                if (!Seen(p, 20f)) continue;
                Vector2 h = new Vector2(across.x, -across.y) / scale;
                if (h.magnitude < 5f) h = h.normalized * 5f;
                s.Line(p - h, p + h, 6f, InkBrown);
                s.Line(p - h * .85f, p + h * .85f, 3f, Red);
            }
            if (guide.Now != null && guide.Way.Count > 0)
                for (int pass = 0; pass < 2; pass++)
                {
                    Vector2 from = Pin(home);
                    foreach (var w in guide.Way)
                    {
                        Vector2 to = Pin(w);
                        if (pass == 0) s.Line(from, to, 8f, UiKit.Fade(Paper, .85f));
                        else s.Line(from, to, 4.5f, Red, 12f, 7f);
                        from = to;
                    }
                }
            foreach (var b in badges)
            {
                if (!b.Seen) continue;
                Vector2 at = Pin(b.Place.Pos);
                if ((b.At - at).magnitude < 12f) continue;
                s.Line(at, b.At, 2f, InkBrown);
                s.Dot(at, 3.5f, InkBrown);
            }
        }

        /// <summary>
        /// U008: the ends of streets that go nowhere: not into another street, not over a bridge, and not off the sheet. Each is
        /// a bar across the street's end, at every distance (the river, the canal and the railway's yards end some on purpose).
        /// </summary>
        static List<(Vector2 at, Vector2 across)> DeadEnds(DistrictData data)
        {
            var ends = new List<(Vector2, Vector2)>();
            var streets = data.streets ?? new StreetData[0];
            Rect edge = data.bounds;
            for (int i = 0; i < streets.Length; i++)
            {
                Rect r = streets[i].rect;
                bool along = r.width >= r.height;
                for (int k = -1; k <= 1; k += 2)
                {
                    Rect near = Beyond(r, along, k, 40f);
                    if (Hits(near, i)) continue;
                    if (data.water != null && data.water.Any(w => w.Overlaps(near)) && Hits(Beyond(r, along, k, 900f), i)) continue;   // a bridge
                    if (near.xMin <= edge.xMin + 1f || near.xMax >= edge.xMax - 1f || near.yMin <= edge.yMin + 1f || near.yMax >= edge.yMax - 1f) continue;
                    Vector2 at = along ? new Vector2(k < 0 ? r.xMin : r.xMax, r.center.y) : new Vector2(r.center.x, k < 0 ? r.yMin : r.yMax);
                    ends.Add((at, along ? new Vector2(0, r.height * .5f) : new Vector2(r.width * .5f, 0)));
                }
            }
            return ends;

            bool Hits(Rect probe, int self)
            {
                for (int j = 0; j < streets.Length; j++)
                    if (j != self && streets[j].rect.Overlaps(probe)) return true;
                return false;
            }
        }

        static Rect Beyond(Rect r, bool along, int k, float by) => along
            ? (k < 0 ? Rect.MinMaxRect(r.xMin - by, r.yMin + 20f, r.xMin + 1f, r.yMax - 20f) : Rect.MinMaxRect(r.xMax - 1f, r.yMin + 20f, r.xMax + by, r.yMax - 20f))
            : (k < 0 ? Rect.MinMaxRect(r.xMin + 20f, r.yMin - by, r.xMax - 20f, r.yMin + 1f) : Rect.MinMaxRect(r.xMin + 20f, r.yMax - 1f, r.xMax - 20f, r.yMax + by));

        void Word(string text, int size, Color color, Vector2 at, float turn = 0, Font font = null)
        {
            if (used == labels.Count)
            {
                var made = UiKit.Label(names, "", size, color, UiKit.SerifBold, TextAnchor.MiddleCenter);
                Halo(made);
                made.rectTransform.sizeDelta = new Vector2(10, 10);
                labels.Add(made);
            }
            var t = labels[used++];
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t.text = text;
            t.font = font != null ? font : UiKit.SerifBold;
            t.fontSize = size;
            t.color = color;
            t.rectTransform.anchoredPosition = at;
            t.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
        }

        /// <summary>The sheet shows no more of the table than it must.</summary>
        static float Keep(float at, float from, float to, float length) => to - from <= length ? (from + to) * .5f : Mathf.Clamp(at, from + length * .5f, to - length * .5f);

        /// <summary>Badges that would lie on one another move apart, each as little as it can; a thread leads back to the door.</summary>
        void Spread()
        {
            var badges = this.badges.Where(Showing).ToList();   // U011: only what is there to be in the way
            int set = badges.Count;
            foreach (var b in badges) set = set * 31 + b.Place.Id.GetHashCode();
            if (spreadFor == scale && spreadSet == set) return;
            spreadFor = scale;
            spreadSet = set;
            foreach (var b in badges) b.Aside = Vector2.zero;
            const float apart = PlaceSize + 2f;
            for (int turn = 0; turn < 120; turn++)
            {
                bool any = false;
                for (int i = 0; i < badges.Count; i++)
                    for (int j = i + 1; j < badges.Count; j++)
                    {
                        Badge a = badges[i], b = badges[j];
                        Vector2 d = new Vector2(b.Place.Pos.x - a.Place.Pos.x, a.Place.Pos.y - b.Place.Pos.y) / scale + b.Aside - a.Aside;
                        float m = d.magnitude;
                        if (m >= apart) continue;
                        any = true;
                        if (m < .5f) { float t = i * 2.4f + j; d = new Vector2(Mathf.Cos(t), Mathf.Sin(t)); m = 1f; }
                        Vector2 push = d / m * ((apart - m) * .5f + .2f);
                        a.Aside -= push;
                        b.Aside += push;
                    }
                if (!any) break;
            }
        }

        public void Refresh()
        {
            centre.x = Keep(centre.x, whole.xMin, whole.xMax, (frame.rect.width - 10f) * scale);
            centre.y = Keep(centre.y, whole.yMin, whole.yMax, (frame.rect.height - 10f) * scale);
            sheet.localScale = Vector3.one / scale;
            sheet.anchoredPosition = Pin(whole.center);
            Spread();
            float w = frame.rect.width * .5f, h = frame.rect.height * .5f;

            string chosen = guide.Chosen?.Id ?? "";
            Badge picked = null;
            foreach (var b in badges)
            {
                Vector2 at = Pin(b.Place.Pos);
                b.Seen = Seen(at) && Showing(b);
                if (b.Pin.gameObject.activeSelf != b.Seen) b.Pin.gameObject.SetActive(b.Seen);
                bool named = b.Seen && scale < 7.5f && b != hover && b.Place.Id != chosen && !b.Place.Close;
                if (b.Name.gameObject.activeSelf != named) b.Name.gameObject.SetActive(named);
                if (!b.Seen) continue;
                b.At = Inside(at + b.Aside, PlaceSize * .5f);
                b.Pin.anchoredPosition = b.At;
                b.Pin.localScale = Vector3.one * (b == hover || b.Place.Id == chosen ? 1.14f : 1f);
                b.Name.rectTransform.anchoredPosition = b.At - new Vector2(0, PlaceSize * .5f + 10f);
                if (b.Place.Id == chosen) picked = b;
            }
            Names();
            TurfNames();
            halo.gameObject.SetActive(picked != null);
            if (picked != null) halo.anchoredPosition = picked.At;
            danny.anchoredPosition = Inside(Pin(home), DannySize * .5f);
            car.anchoredPosition = Pin(carAt);
            var t = guide.Chosen;
            goal.gameObject.SetActive(t != null && picked == null);   // off the sheet's edge it waits at the rim, pointing the way
            if (t != null) goal.anchoredPosition = Inside(Pin(new Vector2(t.X, t.Y)), PlaceSize * .5f);
            flag.gameObject.SetActive(goalAt != null);
            if (goalAt is { } g) flag.anchoredPosition = Inside(Pin(g), JobSize);

            // one name on a paper tag: what the mouse is on, or else where he is going
            var told = hover ?? picked;
            string words = told != null ? told.Place.Name : t?.Name ?? "";
            tag.gameObject.SetActive(words != "");
            if (words != "")
            {
                Vector2 under = told?.At ?? goal.anchoredPosition;
                tagText.text = words;
                tagText.color = told != null && told.Place.Id != chosen ? InkBrown : Red;
                tag.sizeDelta = new Vector2(tagText.preferredWidth + 18f, 24f);
                float half = tag.sizeDelta.x * .5f + 8f;
                tag.anchoredPosition = new Vector2(Mathf.Clamp(under.x, -w + half, w - half), under.y + (under.y - 54f < -h ? 42f : -42f));
            }
            foreach (var entry in index)
            {
                bool on = entry.Key == chosen;
                entry.Value.color = on ? Red : InkBrown;
                entry.Value.font = on ? UiKit.SerifBold : UiKit.Serif;
            }
            var now = guide.Now;
            going.text = now == null ? "No destination" : now.Name == "" ? "The case you follow" : now.Name;
            goingFar.text = now == null ? "pick a badge, or a line above" : $"{(guide.Chosen == null ? "your case, " : "")}square {Square(new Vector2(now.X, now.Y))}, {Guide.Words(guide.Distance)}";
            UiKit.Enable(clear, guide.Chosen != null);
            ink.SetVerticesDirty();
        }

        /// <summary>Where a ward's name may stand: over its rows of blocks, the middle one first, and a little to either side.</summary>
        List<Vector2> WardRows(DistrictData d)
        {
            if (wardRows.TryGetValue(d.id, out var found)) return found;
            Rect a = d.play_area;
            var rows = data.streets.Where(s => s.rect.width > s.rect.height && s.rect.Overlaps(Map.Grow(a, 500f))).Select(s => s.rect).OrderBy(r => r.yMin).ToList();
            found = new List<Vector2>();
            for (int i = 0; i + 1 < rows.Count; i++)
            {
                float gap = rows[i + 1].yMin - rows[i].yMax, y = (rows[i + 1].yMin + rows[i].yMax) * .5f;
                if (gap < 250f || y < a.yMin || y > a.yMax) continue;
                foreach (float side in new[] { 0f, -.12f, .12f, -.22f, .22f, -.32f }) found.Add(new Vector2(a.center.x + side * a.width, y));
            }
            found = found.OrderBy(p => (p - a.center).sqrMagnitude).ToList();
            found.Add(new Vector2(a.center.x, a.yMax - 60f));
            return wardRows[d.id] = found;
        }

        readonly Dictionary<string, List<Vector2>> wardRows = new();
        readonly List<Rect> taken = new();
        static readonly float[] Along = { .5f, .3f, .7f, .15f, .85f };

        bool Free(Rect r)
        {
            foreach (var t in taken) if (t.Overlaps(r)) return false;
            return true;
        }

        static Rect Box(Vector2 at, float wide, float high) => new(at.x - wide * .5f, at.y - high * .5f, wide, high);

        /// <summary>What the printer left to the game, so that it is sharp at every distance: streets, houses, wards. No name lies on another or under a badge.</summary>
        void Names()
        {
            used = 0;
            taken.Clear();
            float w = frame.rect.width * .5f, h = frame.rect.height * .5f;
            foreach (var b in badges)
            {
                if (!b.Seen) continue;
                taken.Add(Box(b.At, PlaceSize, PlaceSize));
            }
            // U011: houses stand close: a name goes under its badge, or over it, or waits for a closer look; the older places first
            for (int pass = 0; pass < 2; pass++)
                foreach (var b in badges)
                {
                    if (!b.Name.gameObject.activeSelf || b.Place.Found != null != (pass == 1)) continue;
                    float wide = b.Place.Name.Length * 7.4f, off = PlaceSize * .5f + 10f;
                    Vector2 under = b.At - new Vector2(0, off), over = b.At + new Vector2(0, off);
                    bool low = Free(Box(under, wide, 13f)), fits = low || Free(Box(over, wide, 13f));
                    b.Name.enabled = fits;
                    if (!fits) continue;
                    b.Name.rectTransform.anchoredPosition = low ? under : over;
                    taken.Add(Box(low ? under : over, wide, 15f));
                }
            foreach (var d in city.Districts)
            {
                if (scale <= 5f) break;
                // over the row of blocks nearest the middle of its ward that has room for it
                string name = d.name.ToUpperInvariant();
                int size = scale > 12f ? 20 : 28;
                foreach (var ward in WardRows(d))
                {
                    Vector2 at = Pin(ward);
                    float half = name.Length * size * .33f, left = Pin(whole.min).x + half + 4f, right = Pin(whole.max).x - half - 4f;
                    if (left < right) at.x = Mathf.Clamp(at.x, left, right);   // printed on the sheet, not over its edge
                    Rect box = Box(at, half * 2f, size);
                    if (!Seen(at, -size) || !Free(box)) continue;
                    taken.Add(box);
                    Word(name, size, Red, at);
                    break;
                }
            }
            foreach (var s in data.streets)
            {
                bool flat = s.rect.width > s.rect.height;
                Vector2 a = Pin(s.rect.min), b = Pin(s.rect.max);
                if (b.x < -w || a.x > w || a.y < -h || b.y > h) continue;
                string name = (scale < 12f ? s.name : CityView.Short(s.name)).ToUpperInvariant();
                int size = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(s.rect.width, s.rect.height) / scale * .46f), 11, 20);
                float length = name.Length * size * .74f + 10f;
                float from = flat ? Mathf.Max(a.x, -w) : Mathf.Max(b.y, -h), to = flat ? Mathf.Min(b.x, w) : Mathf.Min(a.y, h);
                if (to - from < length) continue;
                foreach (float k in Along)
                {
                    float t = Mathf.Clamp(Mathf.Lerp(from, to, k), from + length * .5f, to - length * .5f);
                    Vector2 at = flat ? new Vector2(t, (a.y + b.y) * .5f) : new Vector2((a.x + b.x) * .5f, t);
                    Rect box = flat ? Box(at, length, size) : Box(at, size, length);
                    if (!Seen(at, -10f) || !Free(box)) continue;
                    taken.Add(box);
                    Word(name, size, InkBrown, at, flat ? 0 : -90);
                    break;
                }
            }
            if (scale < 4.2f)
                for (int i = 0; i < data.buildings.Length; i++)
                {
                    var b = data.buildings[i];
                    string words = !string.IsNullOrEmpty(b.label) ? b.label : b.name;
                    if (string.IsNullOrEmpty(words) || marked.Contains(i) || b.rect.width > 2500f || b.rect.width / scale < words.Length * 6.6f) continue;
                    Small(words, Pin(b.rect.center));
                }
            else if (scale < 11f)
                foreach (var l in data.landmarks)
                    if (!Unnamed.Contains(l.label) && !badges.Exists(b => (b.Place.Pos - l.pos).sqrMagnitude < 420f * 420f)) Small(l.label, Pin(l.pos));
            for (int i = used; i < labels.Count; i++) if (labels[i].gameObject.activeSelf) labels[i].gameObject.SetActive(false);

            void Small(string words, Vector2 at)
            {
                Rect box = Box(at, words.Length * 6.8f, 14f);
                if (!Seen(at) || !Free(box)) return;
                taken.Add(box);
                Word(words, 13, InkBrown, at, 0, UiKit.Serif);
            }
        }
    }
}
