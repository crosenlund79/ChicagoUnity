using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The street map in the corner: since U005 the pocket edition of the printed atlas (Tools/map/atlas.py), with the same badges.</summary>
    public class Minimap
    {
        const float Size = 200f, Border = 8f, ZoomFoot = 8f, ZoomFast = 11.5f;
        public const float Icon = 29f, GoalIcon = 32f, PlayerIcon = 25f;

        class Place { public MapPlace Of; public Vector2 Pos, At; public Image Image; public bool On; }
        class Street { public StreetData Data; public Text Label; public bool Flat; }

        readonly City city;
        readonly DistrictData data;
        readonly RawImage map;
        readonly RectTransform player;
        readonly List<Place> places = new();
        readonly List<Street> streets = new();
        float zoom = ZoomFoot;

        /// <summary>U010.5: the player's own zoom of it: from half as wide to two and a half times, each notch a fifth.</summary>
        public const float Closest = .5f, Widest = 2.5f;
        public float Wide { get; private set; } = 1f;
        readonly Text scale;
        float scaleLeft;

        public float Zoom(float from, int notches)
        {
            float to = Mathf.Clamp(from * Mathf.Pow(1.2f, -notches), Closest, Widest);
            if (Mathf.Abs(to - 1f) < .08f) to = 1f;
            if (notches != 0) { scaleLeft = 1.4f; scale.text = to >= Widest ? "widest" : to <= Closest ? "closest" : to == 1f ? "as usual" : to > 1f ? $"{to:0.0} x wider" : $"{1f / to:0.0} x closer"; }
            return Wide = to;
        }
        Vector2 centre;

        public Minimap(Transform parent, City city)
        {
            this.city = city;
            data = city.All;
            var box = UiKit.Box(parent, UiKit.Hex("17130f")).At(Vector2.zero, new Vector2(18, -18), Vector2.one * Size);
            box.gameObject.AddComponent<RectMask2D>().padding = Vector4.one * 5f;   // the rim's line stands this far in
            map = UiKit.Node(box.transform, "Map").gameObject.AddComponent<RawImage>().Fill();
            map.raycastTarget = false;
            map.texture = Art.Texture("map/pocket");
            map.color = new Color(.91f, .88f, .81f);   // paper by a street lamp
            foreach (var s in data.streets)
            {
                string name = CityView.Short(s.name).ToUpperInvariant();
                var l = UiKit.Label(box.transform, name, 11, UiKit.Hex("3a2a1a"), UiKit.SerifBold).At(new Vector2(0, 1), Vector2.zero);
                l.rectTransform.pivot = new Vector2(0, .5f);
                bool flat = s.rect.width > s.rect.height;
                if (!flat) l.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                streets.Add(new Street { Data = s, Label = l, Flat = flat });
            }
            foreach (var p in MapPlaces.Of(city)) if (p.Listed) { var made = Add(p.Icon, Icon, p.Pos); made.Of = p; places.Add(made); }
            goal = Add("flag", GoalIcon, Vector2.zero);
            goal.Image.rectTransform.pivot = new Vector2(.4f, .3f);
            chosen = Add("goal", GoalIcon, Vector2.zero);
            player = Add("danny", PlayerIcon, Vector2.zero).Image.rectTransform;
            player.GetComponent<Image>().enabled = true;

            Place Add(string icon, float size, Vector2 at)
            {
                var image = UiKit.Picture(box.transform, MapPlaces.Icon(icon), Vector2.one * size);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 1);
                image.enabled = false;
                return new Place { Pos = at, Image = image };
            }
            UiKit.Rim(box.transform).Fill();
            var north = UiKit.Box(box.transform, UiKit.Hex("17130f")).At(new Vector2(.5f, 1), new Vector2(0, 4), new Vector2(14, 14));
            var n = UiKit.Label(north.transform, "N", 11, UiKit.Hex("d9a050"));
            n.alignment = TextAnchor.MiddleCenter;
            n.rectTransform.Fill();
            scale = UiKit.Label(box.transform, "", 13, UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -12), new Vector2(150, 20));
            UiKit.Outline(scale);
            scale.enabled = false;
        }

        Vector2 ToMap(Vector2 p) => Vector2.one * Size * .5f + (p - centre) / zoom;
        static void Put(RectTransform r, Vector2 at) => r.anchoredPosition = new Vector2(at.x, -at.y);

        /// <summary>U003: the casebook's followed objective; U005: the place picked on the map. Both always show (at the rim when they are off the little map).</summary>
        Place goal, chosen;
        Vector2? tracked;
        public void Track(Vector2? at) => tracked = at;

        public void Update(Vector2 at, float heading, float speed, Guide.Target target, float dt)
        {
            centre = at;
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(ZoomFoot, ZoomFast, Mathf.Clamp01(speed)) * Wide, 1f - Mathf.Exp(-dt * (scaleLeft > 0 ? 9f : 2f)));
            scaleLeft -= dt;
            if (scale.enabled != scaleLeft > 0) scale.enabled = scaleLeft > 0;
            // wider, the badges shrink a little and only the avenues keep their names, so it still reads
            badge = Mathf.Lerp(1f, .68f, Mathf.InverseLerp(1.15f, Widest, Wide));
            Rect b = data.bounds;
            Vector2 span = Vector2.one * Size * zoom, corner = centre - span * .5f;
            map.uvRect = new Rect((corner.x - b.xMin) / b.width, 1f - (corner.y + span.y - b.yMin) / b.height, span.x / b.width, span.y / b.height);
            Put(player, Vector2.one * Size * .5f);
            player.localRotation = Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg - 90f);
            foreach (var p in places) { p.At = ToMap(p.Pos); p.On = Within(p.At, 2f) && MapPlaces.Knows(p.Of) && (p.Of.Found == null || Wide < 1.6f); }   // U011: what he knows of; drawn wide, the older places only
            Spread();
            foreach (var p in places)
            {
                if (p.Image.enabled != p.On) p.Image.enabled = p.On;
                if (!p.On) continue;
                p.Image.rectTransform.sizeDelta = Vector2.one * Icon * badge;
                Put(p.Image.rectTransform, Keep(p.At, Icon * badge));
            }
            Always(goal, tracked);
            Always(chosen, target == null ? null : new Vector2(target.X, target.Y));
            foreach (var s in streets) Name(s, corner, span);
        }

        float badge = 1f;

        static bool Within(Vector2 at, float margin) => at.x > Border - margin && at.y > Border - margin && at.x < Size - Border + margin && at.y < Size - Border + margin;
        /// <summary>The whole badge inside the rim, never half under it.</summary>
        static Vector2 Keep(Vector2 at, float size)
        {
            float from = Border + size * .5f, to = Size - from;
            return new Vector2(Mathf.Clamp(at.x, from, to), Mathf.Clamp(at.y, from, to));
        }

        void Always(Place p, Vector2? pos)
        {
            if (p.Image.enabled != (pos != null)) p.Image.enabled = pos != null;
            if (pos == null) return;
            Vector2 mid = Vector2.one * Size * .5f, d = ToMap(pos.Value) - mid;
            float half = mid.x - Border - GoalIcon * .5f, far = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
            Put(p.Image.rectTransform, mid + (far > half ? d * (half / far) : d));
        }

        /// <summary>Two doors side by side: their badges lie beside one another, not on top.</summary>
        void Spread()
        {
            float apart = Icon * badge - 1f;
            for (int turn = 0; turn < 6; turn++)
                for (int i = 0; i < places.Count; i++)
                {
                    var a = places[i];
                    if (!a.On) continue;
                    for (int j = i + 1; j < places.Count; j++)
                    {
                        var b = places[j];
                        if (!b.On) continue;
                        Vector2 d = b.At - a.At;
                        float m = d.magnitude;
                        if (m >= apart) continue;
                        Vector2 push = (m < .5f ? Vector2.right : d / m) * (apart - m) * .5f;
                        a.At -= push;
                        b.At += push;
                    }
                }
        }

        void Name(Street s, Vector2 corner, Vector2 span)
        {
            Rect r = s.Data.rect;
            bool seen = r.Overlaps(new Rect(corner, span)) && (Wide < 1.4f || s.Data.avenue);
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
