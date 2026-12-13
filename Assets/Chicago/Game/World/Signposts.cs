using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>What shows the way: a brass plate before every open door, a pin over it, and a ring where Danny can do something.</summary>
    public class Signposts
    {
        class Pin { public Room Room; public Vector2 Door, Size; public SpriteRenderer Icon; public float Phase; }
        class Plate { public Vector2 Pos; public SpriteRenderer Sprite; }

        static readonly Color Brass = new(.86f, .68f, .38f);
        readonly List<Pin> pins = new();
        readonly List<Plate> plates = new();
        readonly DynamicQuads glow;
        readonly SpriteRenderer ring;
        float time;

        public Signposts(Rooms rooms, DistrictData data, Transform parent)
        {
            var root = new GameObject("Signposts").transform;
            root.SetParent(parent, false);
            glow = new DynamicQuads(root, "Pin glow", Art.World("fx/glow", Lit.Unlit, additive: true), Z.Order(Z.Mist + 3));
            foreach (var r in rooms.All)
            {
                if (!string.IsNullOrEmpty(r.Data.marker))
                {
                    Vector2 size = Art.Size(r.Data.marker);
                    pins.Add(new Pin { Room = r, Door = r.Outside(r.Data.doors[0], 14f), Size = size, Phase = pins.Count * 1.7f, Icon = Art.MakeSprite(root, "Pin " + r.Data.id, Art.Whole(r.Data.marker), size, Z.Order(Z.Mist + 3, 2), false) });
                }
                foreach (var d in r.Data.doors)
                {
                    if (d.inner) continue;
                    float beyond = 10f;   // under an awning it would not be seen: it lies just past the edge
                    foreach (var p in data.props)
                        if ((p.pos - r.Outside(d, 18f)).magnitude < 80f)
                            beyond = p.kind.StartsWith("props/marquee") ? 56f : p.kind.StartsWith("props/canopy") ? 32f : p.kind.StartsWith("props/awning") ? 46f : beyond;
                    var s = Art.MakeSprite(root, "Plate", Art.Whole("ui/door_plate"), new Vector2(Mathf.Max(d.width, 24f) + 10f, 11f), Z.Order(Z.Decal + 1), false);
                    Vector2 at = r.Outside(d, beyond);
                    s.transform.localPosition = Map.ToUnity(at, 0);
                    s.transform.localRotation = Map.Rotation(Simulation.MapMath.Angle(Simulation.MapMath.Orthogonal(d.side)));
                    plates.Add(new Plate { Pos = at, Sprite = s });
                }
            }
            ring = Art.MakeSprite(root, "Ring", Art.Whole("ring", Ring()), new Vector2(62, 46), Z.Order(Z.Decal + 4), false);
            ring.enabled = false;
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

        public void Update(CityCamera camera, LightField light, Vector2 danny, Room inside, Room atDoor, Vector2? spot, float dt)
        {
            time += dt;
            foreach (var p in pins)
            {
                float s = p.Room == inside ? 0 : 1f - Simulation.MapMath.Smooth(260f, 950f, (danny - p.Door).magnitude);
                p.Icon.enabled = s > .01f;
                if (s <= .01f) continue;
                bool here = p.Room == atDoor;
                Vector2 at = camera.Project(p.Door, 58f) + new Vector2(0, Mathf.Sin(time * 2.2f + p.Phase) * 2.5f * s);
                float grow = Mathf.Lerp(.75f, 1.05f, s) * (here ? 1.12f * (1f + .08f * Mathf.Sin(time * 6f)) : 1f);
                Vector2 centre = at - new Vector2(0, p.Size.y * .5f * grow);
                p.Icon.transform.localPosition = Map.ToUnity(centre, 0);
                Art.Scale(p.Icon, p.Size * grow);
                p.Icon.color = new Color(1, 1, 1, s);
                glow.Add(centre, Vector2.one * 64f * grow, 0, p.Room.Data.is_home ? new Color(.6f, .95f, .9f, (here ? .55f : .3f) * s) : new Color(1, .75f, .45f, (here ? .55f : .3f) * s));
                light.Keep(centre, p.Size * grow, 0, .8f * s);
            }
            glow.Flush();
            foreach (var p in plates)
            {
                float a = Mathf.Lerp(1f, .5f, Mathf.Clamp01((danny - p.Pos).magnitude / 180f));
                p.Sprite.color = new Color(Brass.r, Brass.g, Brass.b, a);
            }
            ring.enabled = spot != null;
            if (spot == null) return;
            ring.transform.localPosition = Map.ToUnity(spot.Value, 0);
            ring.color = new Color(1, .8f, .45f, .6f + .2f * Mathf.Sin(time * 3f));
        }
    }
}
