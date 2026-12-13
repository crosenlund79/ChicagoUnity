using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The painted street map in the corner, drawn once from the ward's own layout.</summary>
    public class Minimap
    {
        const float Size = 200f, Border = 10f, Scale = 4f, ZoomFoot = 8f, ZoomFast = 11.5f, Icon = 20f;

        class Place { public Vector2 Pos; public Image Image; }
        class Street { public StreetData Data; public Text Label; public bool Flat; }

        readonly DistrictData data;
        readonly RawImage map;
        readonly RectTransform player;
        readonly List<Place> places = new();
        readonly List<Street> streets = new();
        float zoom = ZoomFoot;
        Vector2 centre;

        public Minimap(Transform parent, DistrictData data)
        {
            this.data = data;
            var box = UiKit.Box(parent, UiKit.Hex("17130f")).At(Vector2.zero, new Vector2(18, -18), Vector2.one * Size);
            box.gameObject.AddComponent<RectMask2D>();
            map = UiKit.Node(box.transform, "Map").gameObject.AddComponent<RawImage>().Fill();
            map.raycastTarget = false;
            map.texture = Paint();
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
                var d = r.doors[0];
                Vector2 at = d.side.x == 0 ? new Vector2(d.at, d.side.y > 0 ? r.room.yMax : r.room.yMin) : new Vector2(d.side.x > 0 ? r.room.xMax : r.room.xMin, d.at);
                places.Add(new Place { Pos = at, Image = image });
            }
            player = UiKit.Picture(box.transform, "ui/map_player", Vector2.one * 15f).rectTransform;
            player.anchorMin = player.anchorMax = new Vector2(0, 1);
            UiKit.Rim(box.transform).Fill();
            var north = UiKit.Box(box.transform, UiKit.Hex("17130f")).At(new Vector2(.5f, 1), new Vector2(0, -1), new Vector2(14, 14));
            var n = UiKit.Label(north.transform, "N", 11, UiKit.Hex("d9a050"));
            n.alignment = TextAnchor.MiddleCenter;
            n.rectTransform.Fill();
        }

        Texture2D Paint()
        {
            Rect b = data.bounds;
            int w = Mathf.CeilToInt(b.width / Scale), h = Mathf.CeilToInt(b.height / Scale);
            var px = new Color32[w * h];
            void Fill(Rect r, Color32 c, int inset = 0)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - b.xMin) / Scale) + inset), x1 = Mathf.Min(w, Mathf.CeilToInt((r.xMax - b.xMin) / Scale) - inset);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - b.yMin) / Scale) + inset), y1 = Mathf.Min(h, Mathf.CeilToInt((r.yMax - b.yMin) / Scale) - inset);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) px[(h - 1 - y) * w + x] = c;
            }
            Fill(b, UiKit.Hex("17130f"));
            foreach (var r in data.water) Fill(r, UiKit.Hex("26404e"));
            foreach (var r in data.blocks) Fill(r, UiKit.Hex("6a5b45"));
            foreach (var l in data.lots) Fill(Map.Grow(l.rect, -1f), UiKit.Hex("594c3a"));
            foreach (var s in data.streets) Fill(s.rect, UiKit.Hex("cdbb92"));
            foreach (var a in data.alleys) Fill(a.rect, UiKit.Hex("a08a62"));
            var marked = new HashSet<int>();
            foreach (var r in data.interiors) if (!string.IsNullOrEmpty(r.marker)) marked.Add(r.building);
            for (int i = 0; i < data.buildings.Length; i++)
            {
                var house = data.buildings[i];
                Fill(house.rect, UiKit.Hex("1d1712"));
                Fill(house.rect, UiKit.Hex(house.facade == "steel" ? "6b6e74" : marked.Contains(i) ? "6a3a24" : "33291f"), 1);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ward map" };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        Vector2 ToMap(Vector2 p) => Vector2.one * Size * .5f + (p - centre) / zoom;
        static void Put(RectTransform r, Vector2 at) => r.anchoredPosition = new Vector2(at.x, -at.y);

        public void Update(Vector2 at, float heading, float speed, float dt)
        {
            centre = at;
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(ZoomFoot, ZoomFast, Mathf.Clamp01(speed)), 1f - Mathf.Exp(-dt * 2f));
            Rect b = data.bounds;
            Vector2 span = Vector2.one * Size * zoom, corner = centre - span * .5f;
            map.uvRect = new Rect((corner.x - b.xMin) / b.width, 1f - (corner.y + span.y - b.yMin) / b.height, span.x / b.width, span.y / b.height);
            Put(player, Vector2.one * Size * .5f);
            player.localRotation = Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg);
            foreach (var p in places) Pin(p);
            foreach (var s in streets) Name(s, corner, span);
        }

        void Pin(Place p)
        {
            Vector2 at = ToMap(p.Pos), mid = Vector2.one * Size * .5f, half = mid - new Vector2(Border + Icon * .5f, Border + Icon * .5f), d = at - mid;
            bool on = Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y;
            if (!on) at = mid + d * Mathf.Min(1f, Mathf.Min(Mathf.Abs(d.x) > .001f ? half.x / Mathf.Abs(d.x) : 1f, Mathf.Abs(d.y) > .001f ? half.y / Mathf.Abs(d.y) : 1f));
            Put(p.Image.rectTransform, at);
            p.Image.rectTransform.localScale = Vector3.one * (on ? 1f : .8f);
            p.Image.color = new Color(1, 1, 1, on ? 1f : .7f);
        }

        void Name(Street s, Vector2 corner, Vector2 span)
        {
            Rect r = s.Data.rect;
            bool seen = r.Overlaps(new Rect(corner, span));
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
