using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The whole city on one sheet (M): drag to look round, the wheel to come closer. Time stands still meanwhile.</summary>
    public class CityMap
    {
        const float Margin = 34f, KeyWidth = 236f, Closest = 2.4f, Step = 1.2f;

        /// <summary>Flat shapes in map space, laid on the sheet at the scale of the moment.</summary>
        class Sheet : MaskableGraphic
        {
            public Action<Sheet> Paint;
            public Func<Vector2, Vector2> Place;
            VertexHelper mesh;

            protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); mesh = vh; Paint?.Invoke(this); }

            public void Fill(Rect map, Color32 c, float inset = 0)
            {
                Vector2 a = Place(map.min) + new Vector2(inset, -inset), b = Place(map.max) + new Vector2(-inset, inset);
                Rect r = rectTransform.rect;
                a = new Vector2(Mathf.Max(a.x, r.xMin), Mathf.Min(a.y, r.yMax));
                b = new Vector2(Mathf.Min(b.x, r.xMax), Mathf.Max(b.y, r.yMin));
                if (b.x > a.x && a.y > b.y) Quad(a, new Vector2(b.x, a.y), b, new Vector2(a.x, b.y), c);
            }

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
            {
                int n = mesh.currentVertCount;
                mesh.AddVert(a, color, Vector4.zero);
                mesh.AddVert(b, color, Vector4.zero);
                mesh.AddVert(c, color, Vector4.zero);
                mesh.AddVert(d, color, Vector4.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
                mesh.AddTriangle(n, n + 2, n + 3);
            }

            public void Line(Vector2 from, Vector2 to, float width, Color32 c, bool dashed = false)
            {
                Vector2 a = Place(from), b = Place(to), along = (b - a).normalized, side = new Vector2(-along.y, along.x) * width * .5f;
                float length = (b - a).magnitude;
                Rect r = Map.Grow(rectTransform.rect, 20f);
                for (float t = 0; t < length; t += dashed ? 15f : length)
                {
                    Vector2 p = a + along * t, q = a + along * Mathf.Min(length, t + (dashed ? 9f : length));
                    if (!dashed || r.Contains(p)) Quad(p - side, q - side, q + side, p + side, c);
                }
            }

            public void Dot(Vector2 at, float radius, Color32 c)
            {
                Vector2 p = Place(at);
                if (!rectTransform.rect.Contains(p)) return;
                int n = mesh.currentVertCount;
                for (int k = 0; k < 8; k++) mesh.AddVert(p + radius * new Vector2(Mathf.Cos(k * Mathf.PI / 4), Mathf.Sin(k * Mathf.PI / 4)), c, Vector4.zero);
                for (int k = 1; k < 7; k++) mesh.AddTriangle(n, n + k, n + k + 1);
            }
        }

        class Badge { public Vector2 Pos; public RectTransform Icon; public Text Name; public int Building; }

        static readonly Color Landmark = UiKit.Hex("e8d6b0"), Street = UiKit.Hex("3a2a1a");
        static readonly HashSet<string> Unnamed = new() { "Railroad embankment", "Bridge tender", "Tannery stack", "St. Brendan's tower" };

        readonly City city;
        readonly DistrictData data;
        readonly Rooms rooms;
        readonly RectTransform root, frame, danny, car;
        readonly Sheet sheet;
        readonly List<Badge> badges = new();
        readonly HashSet<int> marked = new();
        readonly List<Text> labels = new();
        int used;
        Vector2 centre, home, held;
        float scale = 6f, minute;
        bool dragging;
        public bool Open => root.gameObject.activeSelf;
        /// <summary>U003: the casebook's followed objective, marked on the sheet.</summary>
        RectTransform goal;
        Text goalName;
        Vector2? goalAt;
        public void Track(Vector2? at, string name) { goalAt = at; goalName.text = name ?? ""; }
        public float Scale => scale;

        public CityMap(Transform parent, City city, Rooms rooms)
        {
            this.city = city;
            this.rooms = rooms;
            data = city.All;
            var canvas = UiKit.Canvas(parent, "City map", 50, false);
            root = UiKit.Node(canvas.transform, "Map").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("1b1611"), .96f)).Fill();
            frame = UiKit.Box(root, UiKit.Hex("17130f")).rectTransform;
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = new Vector2(Margin, Margin);
            frame.offsetMax = new Vector2(-2 * Margin - KeyWidth, -Margin);
            frame.gameObject.AddComponent<RectMask2D>().padding = Vector4.one * 5f;   // the rim's line stands this far in
            sheet = UiKit.Node(frame, "Streets").gameObject.AddComponent<Sheet>().Fill();
            sheet.raycastTarget = false;
            sheet.Place = Place;
            sheet.Paint = Paint;
            foreach (var r in data.interiors)
            {
                if (string.IsNullOrEmpty(r.marker) || r.doors.Length == 0) continue;
                marked.Add(r.building);
                var icon = UiKit.Picture(frame, r.marker, new Vector2(19.4f, 24f)).rectTransform;
                icon.pivot = new Vector2(.5f, 0);
                var name = UiKit.Label(frame, r.is_home ? "Your flat" : r.name, 12, Landmark, null, TextAnchor.UpperCenter);
                UiKit.Outline(name);
                badges.Add(new Badge { Pos = Room.Outside(r, r.doors[0], 0), Icon = icon, Name = name, Building = r.building });
            }
            goal = UiKit.Picture(frame, "ui/work_tracked", new Vector2(26f, 26f)).rectTransform;
            goalName = UiKit.Label(frame, "", 13, UiKit.Hex("ffd98a"), null, TextAnchor.UpperCenter);
            UiKit.Outline(goalName);
            car = UiKit.Box(frame, UiKit.Copper).rectTransform;
            car.sizeDelta = new Vector2(14, 7);
            danny = UiKit.Picture(frame, "ui/map_player", Vector2.one * 22f).rectTransform;
            UiKit.Rim(frame).Fill();
            Key();
            root.gameObject.SetActive(false);
        }

        void Key()
        {
            var key = UiKit.Node(root, "Key").At(new Vector2(1, 1), new Vector2(-Margin, Margin), new Vector2(KeyWidth, 650));
            UiKit.Label(key, "THE CITY", 18, UiKit.Copper).At(new Vector2(0, 1), new Vector2(0, 2), new Vector2(KeyWidth, 24));
            float row = Mathf.Clamp(440f / Mathf.Max(1, badges.Count), 19f, 27f), y = 34f;
            foreach (var b in badges)
            {
                var r = data.interiors[Array.FindIndex(data.interiors, i => !string.IsNullOrEmpty(i.marker) && i.building == b.Building && i.doors.Length > 0)];
                UiKit.Picture(key, r.marker, new Vector2(row * .75f, row * .93f)).At(new Vector2(0, 1), new Vector2(2, y));
                UiKit.Label(key, b.Name.text, 14, UiKit.Cream).At(new Vector2(0, 1), new Vector2(32, y), new Vector2(200, row));
                y += row;
            }
            y += 8f;
            UiKit.Picture(key, "ui/map_player", Vector2.one * 18f).At(new Vector2(0, 1), new Vector2(3, y + 1));
            Line("You");
            UiKit.Box(key, UiKit.Copper).At(new Vector2(0, 1), new Vector2(5, y + 7), new Vector2(14, 7));
            Line("Your car");
            UiKit.Box(key, UiKit.Copper).At(new Vector2(0, 1), new Vector2(1, y + 9), new Vector2(9, 2));
            UiKit.Box(key, UiKit.Copper).At(new Vector2(0, 1), new Vector2(15, y + 9), new Vector2(9, 2));
            Line("District border");
            UiKit.Box(key, UiKit.Hex("ffd98a")).At(new Vector2(0, 1), new Vector2(9, y + 8), new Vector2(6, 6));
            Line("A door open now");
            y += 10f;
            foreach (var hint in new[] { "Drag   look round", "Wheel   closer / farther", "R   back to you", "M or Esc   close" })
            {
                UiKit.Label(key, hint, 13, UiKit.Dim).At(new Vector2(0, 1), new Vector2(0, y), new Vector2(KeyWidth, 20));
                y += 19f;
            }

            void Line(string words)
            {
                UiKit.Label(key, words, 14, UiKit.Cream).At(new Vector2(0, 1), new Vector2(32, y), new Vector2(200, 20));
                y += 22f;
            }
        }

        // ------------------------------------------------------------------ open, moved and shut

        public void Show(Vector2 at, float heading, Car mine, float minute)
        {
            this.minute = minute;
            root.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            centre = home = at;
            var d = city.At(at).play_area;
            scale = Mathf.Clamp(Mathf.Max(d.width / frame.rect.width, d.height / frame.rect.height) * .8f, Closest, Farthest);
            danny.localRotation = Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg);
            car.gameObject.SetActive(mine != null);
            if (mine != null)
            {
                car.localRotation = Quaternion.Euler(0, 0, -mine.Heading * Mathf.Rad2Deg);
                carAt = mine.Pos;
            }
            dragging = false;
            Refresh();
        }

        Vector2 carAt;

        public void Hide() => root.gameObject.SetActive(false);

        float Farthest => Mathf.Max(data.bounds.width / Mathf.Max(1, frame.rect.width), data.bounds.height / Mathf.Max(1, frame.rect.height)) * 1.05f;

        /// <param name="mouse">Where it points, in screen pixels.</param>
        public void Update(Vector2 mouse, bool down, float wheel, bool back)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, mouse, null, out var at);
            at -= frame.rect.center;
            bool over = Mathf.Abs(at.x) < frame.rect.width * .5f && Mathf.Abs(at.y) < frame.rect.height * .5f;
            if (back) { centre = home; Refresh(); }
            if (wheel != 0 && over) Zoom(wheel > 0 ? 1f / Step : Step, at);
            if (down && (dragging || over))
            {
                if (dragging && at != held) Pan(at - held);
                dragging = true;
            }
            else dragging = false;
            held = at;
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

        // ------------------------------------------------------------------ the sheet

        Vector2 Place(Vector2 p) => new Vector2((p.x - centre.x) / scale, (centre.y - p.y) / scale) + frame.rect.center - frame.rect.min + sheet.rectTransform.rect.min;
        /// <summary>The same for a shape pinned to the middle of the sheet.</summary>
        Vector2 Pin(Vector2 p) => new((p.x - centre.x) / scale, (centre.y - p.y) / scale);
        bool Seen(Vector2 pin, float margin = 0) => Mathf.Abs(pin.x) < frame.rect.width * .5f + margin && Mathf.Abs(pin.y) < frame.rect.height * .5f + margin;

        static readonly Color32 Water = UiKit.Hex("26404e"), Block = UiKit.Hex("6a5b45"), Lot = UiKit.Hex("594c3a"), Park = UiKit.Hex("4f5a3c"), Road = UiKit.Hex("cdbb92"),
            Alley = UiKit.Hex("a08a62"), Edge = UiKit.Hex("1d1712"), House = UiKit.Hex("33291f"), Steel = UiKit.Hex("6b6e74"), Marked = UiKit.Hex("6a3a24"),
            Border = UiKit.Fade(UiKit.Copper, .55f), Door = UiKit.Hex("ffd98a"), El = UiKit.Fade(UiKit.Hex("17130f"), .75f);

        void Paint(Sheet s)
        {
            foreach (var r in data.water) s.Fill(r, Water);
            foreach (var r in data.blocks) s.Fill(r, Block);
            foreach (var l in data.lots) s.Fill(l.rect, l.kind == "grass" ? Park : Lot);
            foreach (var r in data.streets) s.Fill(r.rect, Road);
            foreach (var a in data.alleys) s.Fill(a.rect, Alley);
            for (int i = 0; i < data.buildings.Length; i++)
            {
                var b = data.buildings[i];
                s.Fill(b.rect, Edge);
                s.Fill(b.rect, b.facade == "steel" ? Steel : marked.Contains(i) ? Marked : House, .8f);
            }
            if (data.el_line is { Length: 2 }) s.Line(data.el_line[0], data.el_line[1], Mathf.Max(2f, 60f / scale), El);
            foreach (var d in city.Districts)
            {
                Rect r = d.play_area;
                s.Line(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), 2f, Border, true);
                s.Line(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), 2f, Border, true);
                s.Line(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), 2f, Border, true);
                s.Line(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), 2f, Border, true);
            }
            if (scale >= 9f) return;
            foreach (var r in rooms.Places) if (r.Record != null && r.Opens(minute)) s.Dot(r.Record.entrance, 2.6f, Door);
        }

        Text Word(string text, int size, Color color, Vector2 at, bool outlined, float turn = 0)
        {
            if (used == labels.Count)
            {
                var made = UiKit.Label(frame, "", size, color, null, TextAnchor.MiddleCenter);
                made.gameObject.AddComponent<Outline>().effectColor = new Color(.06f, .05f, .04f, .9f);
                made.rectTransform.SetSiblingIndex(1);
                made.rectTransform.sizeDelta = new Vector2(10, 10);
                labels.Add(made);
            }
            var t = labels[used++];
            t.gameObject.SetActive(true);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.GetComponent<Outline>().enabled = outlined;
            t.rectTransform.anchoredPosition = at;
            t.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
            return t;
        }

        /// <summary>The sheet shows no more emptiness than it must.</summary>
        float Keep(float at, float from, float to, float length)
        {
            float half = length * scale * .5f - 60f * scale;
            return to - from <= 2 * half ? (from + to) * .5f : Mathf.Clamp(at, from + half, to - half);
        }

        void Refresh()
        {
            centre.x = Keep(centre.x, data.bounds.xMin, data.bounds.xMax, frame.rect.width);
            centre.y = Keep(centre.y, data.bounds.yMin, data.bounds.yMax, frame.rect.height);
            sheet.SetVerticesDirty();
            used = 0;
            float w = frame.rect.width * .5f, h = frame.rect.height * .5f;
            if (scale < 9f)
                foreach (var s in data.streets)
                {
                    bool flat = s.rect.width > s.rect.height;
                    string name = CityView.Short(s.name).ToUpperInvariant();
                    Vector2 a = Pin(s.rect.min), b = Pin(s.rect.max);
                    if (b.x < -w || a.x > w || a.y < -h || b.y > h) continue;
                    float half = name.Length * 3.6f + 8f;
                    Vector2 at = flat ? new Vector2((Mathf.Max(a.x, -w) + Mathf.Min(b.x, w)) * .5f, (a.y + b.y) * .5f) : new Vector2((a.x + b.x) * .5f, (Mathf.Min(a.y, h) + Mathf.Max(b.y, -h)) * .5f);
                    float room = flat ? Mathf.Min(b.x, w) - Mathf.Max(a.x, -w) : Mathf.Min(a.y, h) - Mathf.Max(b.y, -h);
                    if (room > half * 2f && Seen(at)) Word(name, 11, Street, at, false, flat ? 0 : -90);
                }
            if (scale < 4.2f)
                for (int i = 0; i < data.buildings.Length; i++)
                {
                    var b = data.buildings[i];
                    string words = !string.IsNullOrEmpty(b.label) ? b.label : b.name;
                    if (string.IsNullOrEmpty(words) || marked.Contains(i) || b.rect.width > 2500f || b.rect.width / scale < words.Length * 5.4f) continue;
                    Vector2 at = Pin(b.rect.center);
                    if (Seen(at)) Word(words, 10, UiKit.Fade(UiKit.Cream, .7f), at, false);
                }
            else if (scale < 12f)
                foreach (var l in data.landmarks)
                {
                    Vector2 at = Pin(l.pos);
                    if (!Unnamed.Contains(l.label) && Seen(at) && !badges.Exists(b => (b.Pos - l.pos).magnitude < 420f)) Word(l.label, 11, Landmark, at, true);
                }
            foreach (var d in city.Districts)
            {
                Vector2 at = Pin(new Vector2(d.play_area.center.x, d.play_area.yMin)) - new Vector2(0, 14);
                if (Seen(at)) Word(d.name.ToUpperInvariant(), scale < 10f ? 18 : 15, UiKit.Copper, at, true);
            }
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
            foreach (var b in badges)
            {
                Vector2 at = Pin(b.Pos);
                bool seen = Seen(at, 20f);
                b.Icon.gameObject.SetActive(seen);
                b.Icon.anchoredPosition = at;
                b.Name.gameObject.SetActive(seen && scale < 12f);
                b.Name.rectTransform.anchoredPosition = at - new Vector2(0, 52);
            }
            danny.anchoredPosition = Pin(home);
            car.anchoredPosition = Pin(carAt);
            goal.gameObject.SetActive(goalAt != null);
            goalName.gameObject.SetActive(goalAt != null);
            if (goalAt is { } g)
            {
                // off the sheet's edge it waits at the rim, pointing the way
                Vector2 at = Pin(g);
                at = new Vector2(Mathf.Clamp(at.x, -w + 16f, w - 16f), Mathf.Clamp(at.y, -h + 16f, h - 16f));
                goal.anchoredPosition = at;
                goalName.rectTransform.anchoredPosition = at - new Vector2(0, 30);
                goal.SetAsLastSibling();
            }
        }
    }
}
