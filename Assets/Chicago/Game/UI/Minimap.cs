using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The painted street map in the corner, painted once, on another thread, from the city's own layout.</summary>
    public class Minimap
    {
        const float Size = 200f, Border = 10f, Scale = 4f, ZoomFoot = 8f, ZoomFast = 11.5f, Icon = 20f;

        class Place { public Vector2 Pos; public Image Image; public DistrictData District; }
        class Street { public StreetData Data; public Text Label; public bool Flat; }

        readonly City city;
        readonly DistrictData data;
        Task<Color32[]> painting;
        readonly RawImage map;
        readonly RectTransform player;
        readonly List<Place> places = new();
        readonly List<Street> streets = new();
        float zoom = ZoomFoot;
        Vector2 centre;
        DistrictData here;

        public Minimap(Transform parent, City city)
        {
            this.city = city;
            data = city.All;
            var box = UiKit.Box(parent, UiKit.Hex("17130f")).At(Vector2.zero, new Vector2(18, -18), Vector2.one * Size);
            box.gameObject.AddComponent<RectMask2D>();
            map = UiKit.Node(box.transform, "Map").gameObject.AddComponent<RawImage>().Fill();
            map.raycastTarget = false;
            map.enabled = false;
            painting = Task.Run(Paint);
            foreach (var s in data.streets)
            {
                string name = CityView.Short(s.name).ToUpperInvariant();
                var l = UiKit.Label(box.transform, name, 10, UiKit.Hex("3a2a1a")).At(new Vector2(0, 1), Vector2.zero);
                l.rectTransform.pivot = new Vector2(0, .5f);
                bool flat = s.rect.width > s.rect.height;
                if (!flat) l.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                streets.Add(new Street { Data = s, Label = l, Flat = flat });
            }
            foreach (var r in data.interiors)
            {
                if (string.IsNullOrEmpty(r.marker) || r.doors.Length == 0) continue;
                var image = UiKit.Picture(box.transform, r.marker, new Vector2(Icon * .81f, Icon));
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 1);
                image.rectTransform.pivot = new Vector2(.5f, 0);
                Vector2 at = Room.Outside(r, r.doors[0], 0);
                places.Add(new Place { Pos = at, Image = image, District = city.At(r.building_rect.center) });
            }
            var mark = UiKit.Picture(box.transform, "ui/work_tracked", new Vector2(Icon, Icon));
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0, 1);
            mark.enabled = false;
            goal = new Place { Image = mark };
            player = UiKit.Picture(box.transform, "ui/map_player", Vector2.one * 15f).rectTransform;
            player.anchorMin = player.anchorMax = new Vector2(0, 1);
            UiKit.Rim(box.transform).Fill();
            var north = UiKit.Box(box.transform, UiKit.Hex("17130f")).At(new Vector2(.5f, 1), new Vector2(0, -1), new Vector2(14, 14));
            var n = UiKit.Label(north.transform, "N", 11, UiKit.Hex("d9a050"));
            n.alignment = TextAnchor.MiddleCenter;
            n.rectTransform.Fill();
        }

        int Wide => Mathf.CeilToInt(data.bounds.width / Scale);
        int High => Mathf.CeilToInt(data.bounds.height / Scale);

        static readonly Color32 Void = UiKit.Hex("17130f"), Water = UiKit.Hex("26404e"), Block = UiKit.Hex("6a5b45"), Lot = UiKit.Hex("594c3a"), Road = UiKit.Hex("cdbb92"),
            Alley = UiKit.Hex("a08a62"), Edge = UiKit.Hex("1d1712"), House = UiKit.Hex("33291f"), Steel = UiKit.Hex("6b6e74"), Marked = UiKit.Hex("6a3a24");

        Color32[] Paint()
        {
            Rect b = data.bounds;
            int w = Wide, h = High;
            var px = new Color32[w * h];
            void Fill(Rect r, Color32 c, int inset = 0)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - b.xMin) / Scale) + inset), x1 = Mathf.Min(w, Mathf.CeilToInt((r.xMax - b.xMin) / Scale) - inset);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - b.yMin) / Scale) + inset), y1 = Mathf.Min(h, Mathf.CeilToInt((r.yMax - b.yMin) / Scale) - inset);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) px[(h - 1 - y) * w + x] = c;
            }
            Fill(b, Void);
            foreach (var r in data.water) Fill(r, Water);
            foreach (var r in data.blocks) Fill(r, Block);
            foreach (var l in data.lots) Fill(Map.Grow(l.rect, -1f), Lot);
            foreach (var s in data.streets) Fill(s.rect, Road);
            foreach (var a in data.alleys) Fill(a.rect, Alley);
            var marked = new HashSet<int>();
            foreach (var r in data.interiors) if (!string.IsNullOrEmpty(r.marker)) marked.Add(r.building);
            for (int i = 0; i < data.buildings.Length; i++)
            {
                var house = data.buildings[i];
                Fill(house.rect, Edge);
                Fill(house.rect, house.facade == "steel" ? Steel : marked.Contains(i) ? Marked : House, 1);
            }
            return px;
        }

        void Hang()
        {
            var t = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "City map" };
            t.SetPixels32(painting.Result);
            t.Apply(false, true);
            map.texture = t;
            map.enabled = true;
            painting = null;
        }

        Vector2 ToMap(Vector2 p) => Vector2.one * Size * .5f + (p - centre) / zoom;
        static void Put(RectTransform r, Vector2 at) => r.anchoredPosition = new Vector2(at.x, -at.y);

        /// <summary>U003: the casebook's followed objective, always shown (at the rim when it is off the little map).</summary>
        Place goal;
        bool tracked;
        public void Track(Vector2? at) { tracked = at != null; if (at is { } a) goal.Pos = a; }

        public void Update(Vector2 at, float heading, float speed, float dt)
        {
            if (painting is { IsCompleted: true }) Hang();
            centre = at;
            here = city.At(at);
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(ZoomFoot, ZoomFast, Mathf.Clamp01(speed)), 1f - Mathf.Exp(-dt * 2f));
            Rect b = data.bounds;
            Vector2 span = Vector2.one * Size * zoom, corner = centre - span * .5f;
            map.uvRect = new Rect((corner.x - b.xMin) / b.width, 1f - (corner.y + span.y - b.yMin) / b.height, span.x / b.width, span.y / b.height);
            Put(player, Vector2.one * Size * .5f);
            player.localRotation = Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg);
            foreach (var p in places) Pin(p);
            if (tracked) Pin(goal); else if (goal.Image.enabled) goal.Image.enabled = false;
            foreach (var s in streets) Name(s, corner, span);
        }

        void Pin(Place p)
        {
            Vector2 at = ToMap(p.Pos), mid = Vector2.one * Size * .5f, half = mid - new Vector2(Border + Icon * .5f, Border + Icon * .5f), d = at - mid;
            bool on = Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y, show = on || p.District == here || p == goal;   // the rim points only to this quarter's places
            if (p.Image.enabled != show) p.Image.enabled = show;
            if (!show) return;
            if (!on) at = mid + d * Mathf.Min(1f, Mathf.Min(Mathf.Abs(d.x) > .001f ? half.x / Mathf.Abs(d.x) : 1f, Mathf.Abs(d.y) > .001f ? half.y / Mathf.Abs(d.y) : 1f));
            Put(p.Image.rectTransform, at);
            p.Image.rectTransform.localScale = Vector3.one * (on ? 1f : .8f);
            p.Image.color = new Color(1, 1, 1, on ? 1f : .7f);
        }

        void Name(Street s, Vector2 corner, Vector2 span)
        {
            Rect r = s.Data.rect;
            bool seen = r.Overlaps(new Rect(corner, span));
            if (!seen) { if (s.Label.enabled) s.Label.enabled = false; return; }
            Vector2 at;
            if (s.Flat)
            {
                at = new Vector2(Mathf.Clamp(ToMap(new Vector2(Mathf.Max(r.xMin, corner.x), 0)).x + 16f, Border + 6f, Size - 90f), ToMap(new Vector2(0, r.center.y)).y);
                seen &= at.y > Border + 6f && at.y < Size - Border;
            }
            else
            {
                at = new Vector2(ToMap(new Vector2(r.center.x, 0)).x, Mathf.Clamp(ToMap(new Vector2(0, Mathf.Max(r.yMin, corner.y))).y + 16f, Border + 16f, Size - 90f));
                seen &= at.x > Border && at.x < Size - Border - 6f;
            }
            s.Label.enabled = seen;
            Put(s.Label.rectTransform, at);
        }
    }
}
