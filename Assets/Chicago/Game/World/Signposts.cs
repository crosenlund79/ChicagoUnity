using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// What shows the way: a plate before every street door (brass when it opens to Danny, grey when it is shut), a pin
    /// over the places with a name, and a ring where Danny can do something.
    /// </summary>
    public class Signposts
    {
        class Pin { public Rooms.Place Place; public Vector2 Door, Size; public SpriteRenderer Icon; public float Phase; }
        class Plate { public Vector2 Pos; public SpriteRenderer Sprite; public Rooms.Place Place; public Color Color; }

        const float Reach = 750f;
        static readonly Color Open = new(.86f, .68f, .38f), Shut = new(.5f, .55f, .62f), Bell = new(.9f, .52f, .24f), Staff = new(.72f, .46f, .34f);
        readonly List<Pin> pins = new();
        readonly List<Plate> plates = new();
        readonly DynamicQuads glow;
        readonly SpriteRenderer ring;
        readonly SpriteRenderer[] faint = new SpriteRenderer[10];
        readonly SpriteRenderer[] stairs = new SpriteRenderer[4];
        float time;

        public Signposts(Rooms rooms, DistrictData data, Transform parent)
        {
            var root = new GameObject("Signposts").transform;
            root.SetParent(parent, false);
            glow = new DynamicQuads(root, "Pin glow", Art.World("fx/glow", Lit.Unlit, additive: true), Z.Order(Z.Mist + 3));
            foreach (var r in rooms.Places)
            {
                if (!r.OnStreet) continue;
                var plan = r.Plan;
                if (!string.IsNullOrEmpty(plan.marker))
                {
                    Vector2 size = Art.Size(plan.marker);
                    pins.Add(new Pin { Place = r, Door = Room.Outside(plan, plan.doors[0], 14f), Size = size, Phase = pins.Count * 1.7f, Icon = Art.MakeSprite(root, "Pin " + plan.id, Art.Whole(plan.marker), size, Z.Order(Z.Mist + 3, 2), false) });
                }
                foreach (var d in plan.doors)
                    if (!d.inner) Lay(Room.Outside(plan, d, 0), d.side, d.width, r, r.Record?.access == "restricted" ? Staff : Open);
            }
            foreach (var r in data.rooms)
            {
                if (!string.IsNullOrEmpty(r.template) && r.plan != null) continue;
                Rect b = data.buildings[r.index].rect;
                Vector2 out_ = r.entrance - b.center, side = Mathf.Abs(out_.x) / b.width > Mathf.Abs(out_.y) / b.height ? new Vector2(Mathf.Sign(out_.x), 0) : new Vector2(0, Mathf.Sign(out_.y));
                Vector2 edge = side.x != 0 ? new Vector2(side.x > 0 ? b.xMax : b.xMin, r.entrance.y) : new Vector2(r.entrance.x, side.y > 0 ? b.yMax : b.yMin);
                Lay(edge, side, 28f, null, Shut);
            }
            foreach (var d in data.locked_doors) Lay(d.pos, Vector2.zero, 28f, null, string.IsNullOrEmpty(d.talk) ? Shut : Bell);

            void Lay(Vector2 door, Vector2 side, float width, Rooms.Place place, Color color)
            {
                float beyond = 10f;   // under an awning it would not be seen: it lies just past the edge
                foreach (var p in data.props)
                    if ((p.pos - door - side * 18f).sqrMagnitude < 80f * 80f)
                        beyond = p.kind.StartsWith("props/marquee") ? 56f : p.kind.StartsWith("props/canopy") ? 32f : p.kind.StartsWith("props/awning") ? 46f : beyond;
                var s = Art.MakeSprite(root, "Plate", Art.Whole("ui/door_plate"), new Vector2(Mathf.Max(width, 24f) + 10f, 11f), Z.Order(Z.Decal + 1), false);
                Vector2 at = door + side * beyond;
                s.transform.localPosition = Map.ToUnity(at, 0);
                s.transform.localRotation = Map.Rotation(side == Vector2.zero ? 0 : Simulation.MapMath.Angle(Simulation.MapMath.Orthogonal(side)));
                s.enabled = false;
                plates.Add(new Plate { Pos = at, Sprite = s, Place = place, Color = color });
            }
            ring = Art.MakeSprite(root, "Ring", Art.Whole("ring", Ring()), new Vector2(62, 46), Z.Order(Z.Decal + 4), false);
            ring.enabled = false;
            for (int i = 0; i < faint.Length; i++)
            {
                faint[i] = Art.MakeSprite(root, "Faint ring", Art.Whole("ring", Ring()), new Vector2(46, 34), Z.Order(Z.Decal + 4), false);
                faint[i].enabled = false;
            }
            for (int i = 0; i < stairs.Length; i++)
            {
                stairs[i] = Art.MakeSprite(root, "Stairs", Art.Whole(MapPlaces.Icon("stairs_up")), Vector2.one * 30f, Z.Order(Z.Mist + 3, 2), false);
                stairs[i].enabled = false;
            }
        }

        static Texture2D Ring()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Ring" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Abs(new Vector2(x - 63.5f, y - 63.5f).magnitude - 58f);
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(2.6f - d));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        public void Update(CityCamera camera, LightField light, Vector2 danny, Room inside, Room atDoor, Vector2? spot, List<(Vector2 at, bool inReach)> others, Vector2? pointed, float minute, float dt)
        {
            time += dt;
            Stairs(inside, danny, light);
            for (int i = 0; i < faint.Length; i++)
            {
                bool on = i < others.Count;
                if (faint[i].enabled != on) faint[i].enabled = on;
                if (!on) continue;
                faint[i].transform.localPosition = Map.ToUnity(others[i].at, 0);
                bool bright = pointed == others[i].at;
                faint[i].color = new Color(1, .92f, .7f, bright ? .95f : others[i].inReach ? .6f : .34f * Mathf.Clamp01(1.6f - (others[i].at - danny).magnitude / 110f));
            }
            foreach (var p in pins)
            {
                float s = inside != null && (inside.Data.level != 0 || p.Place.Plan.building == inside.Data.building) ? 0 : 1f - Simulation.MapMath.Smooth(260f, 950f, (danny - p.Door).magnitude);
                p.Icon.enabled = s > .01f;
                if (s <= .01f) continue;
                bool here = atDoor != null && p.Place.Room == atDoor;
                Vector2 at = camera.Project(p.Door, 58f) + new Vector2(0, Mathf.Sin(time * 2.2f + p.Phase) * 2.5f * s);
                float grow = Mathf.Lerp(.75f, 1.05f, s) * (here ? 1.12f * (1f + .08f * Mathf.Sin(time * 6f)) : 1f);
                Vector2 centre = at - new Vector2(0, p.Size.y * .5f * grow);
                p.Icon.transform.localPosition = Map.ToUnity(centre, 0);
                Art.Scale(p.Icon, p.Size * grow);
                p.Icon.color = new Color(1, 1, 1, s);
                glow.Add(centre, Vector2.one * 64f * grow, 0, p.Place.Plan.marker == "ui/marker_home" ? new Color(.6f, .95f, .9f, (here ? .55f : .3f) * s) : new Color(1, .75f, .45f, (here ? .55f : .3f) * s));
                light.Keep(centre, p.Size * grow, 0, .8f * s);
            }
            glow.Flush();
            foreach (var p in plates)
            {
                float far = (danny - p.Pos).sqrMagnitude;
                bool near = far < Reach * Reach;
                if (p.Sprite.enabled != near) p.Sprite.enabled = near;
                if (!near) continue;
                Color c = p.Place == null || p.Place.Opens(minute) ? p.Color : Shut;
                c.a = Mathf.Lerp(1f, .5f, Mathf.Clamp01(Mathf.Sqrt(far) / 180f));
                p.Sprite.color = c;
            }
            ring.enabled = spot != null;
            if (spot == null) return;
            ring.transform.localPosition = Map.ToUnity(spot.Value, 0);
            ring.color = new Color(1, .95f, .74f, pointed == spot ? 1f : .86f + .12f * Mathf.Sin(time * 3f));
        }

        /// <summary>U005: stairs he can take have a sign over them, seen from anywhere in the room. U006: one at the open end of each flight, up or down.</summary>
        void Stairs(Room inside, Vector2 danny, LightField light)
        {
            int n = 0;
            if (inside != null)
                foreach (var f in inside.Data.flights)
                {
                    if (n == stairs.Length) break;
                    bool up = f.lower == inside.Data.id;
                    Vector2 end = up ? f.Foot : f.Head, into = up ? f.rise : -f.rise;
                    float far = (end - danny).magnitude;
                    // on the flight itself, and well away from it, the sign steps back
                    float a = Map.Grow(f.rect, 2f).Contains(danny) ? 0 : Mathf.Lerp(1f, .55f, Mathf.Clamp01((far - 60f) / 200f));
                    var s = stairs[n++];
                    if (s.enabled != a > 0) s.enabled = a > 0;
                    if (a <= 0) continue;
                    s.sprite = Art.Whole(MapPlaces.Icon(up ? "stairs_up" : "stairs_down"));
                    Vector2 at = end + into * 16f + new Vector2(0, Mathf.Sin(time * 2.2f + n) * 2f);
                    s.transform.localPosition = Map.ToUnity(at, 0);
                    s.color = new Color(1, 1, 1, a);
                    Art.Scale(s, Vector2.one * (far < 34f ? 33f : 28f));
                    glow.Add(at, Vector2.one * 64f, 0, new Color(.6f, .95f, .75f, (far < 34f ? .5f : .26f) * a));
                    light.Keep(at, Vector2.one * 30f, 0, .85f * a);
                }
            for (; n < stairs.Length; n++) if (stairs[n].enabled) stairs[n].enabled = false;
        }
    }
}
