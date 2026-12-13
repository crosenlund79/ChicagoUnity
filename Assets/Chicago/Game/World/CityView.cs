using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>A light that stays where it is. Night: goes out by day.</summary>
    public class LightSource
    {
        public Vector2 Pos;
        public Color Color;
        public float Radius, Energy;
        public bool Night = true;
    }

    /// <summary>
    /// Riverside Ward as drawn and as solid: ground, buildings leaning away from the camera, street furniture,
    /// lamps and shadows, built once from the district's data. Holds no rules.
    /// </summary>
    public class CityView
    {
        public const float LampHeight = 72f;

        public readonly DistrictData Data;
        public readonly List<LightSource> Lights = new();
        /// <summary>The pieces of the buildings that have a room inside, to take off when Danny is in it.</summary>
        public readonly Dictionary<int, List<MeshRenderer>> Hosts = new();
        public readonly List<(Vector2 pos, float height)> Chimneys = new();
        public MeshRenderer[] Fog, FogFeet, Shadows;
        readonly Transform root, solids;
        public Transform Root => root;
        readonly Dictionary<int, Transform> hostRoots = new();
        StreetData cornerOne, cornerTwo;
        string corner;

        public CityView(DistrictData data, Transform parent)
        {
            Data = data;
            root = new GameObject("City").transform;
            root.SetParent(parent, false);
            solids = new GameObject("Solids").transform;
            solids.SetParent(root, false);
            solids.gameObject.layer = PhysicsLayers.World;
            foreach (var room in data.interiors)
            {
                if (hostRoots.ContainsKey(room.building)) continue;
                var t = new GameObject("Building " + room.building).transform;
                t.SetParent(root, false);
                hostRoots[room.building] = t;
            }
            var batch = new MeshBatch();
            Ground(batch);
            for (int i = 0; i < data.buildings.Length; i++) Building(batch, i);
            Props(batch);
            Lamps(batch);
            var made = batch.Build();
            foreach (var h in hostRoots)
                Hosts[h.Key] = made.FindAll(r => r.transform.parent == h.Value);
            Solids();
            BuildShadows();
            BuildFog();
        }

        // ------------------------------------------------------------------ ground

        static readonly Color White = Color.white;

        void Ground(MeshBatch batch)
        {
            for (int k = 0; k < Data.ground.Length; k++)
            {
                var g = Data.ground[k];
                batch.Triangles(Art.World(g.tex, Lit.Street), Z.Order(g.z, k), root, g.v, g.uv, g.i, g.color);
            }
            foreach (var d in Data.decals)
            {
                Color c = d.kind == "decals/puddle" ? new Color(1, 1, 1, .85f) : White;
                batch.Sprite(Art.World(d.kind, Lit.Street), Z.Order(Z.Decal), root, d.pos, Art.Size(d.kind) * d.scale, d.rot, 0, c);
            }
            var grime = Art.World("decals/grime", Lit.Street);
            foreach (var g in Data.grime)
                batch.Sprite(grime, Z.Order(Z.Decal + 1), root, g.pos, Vector2.one * 26f * g.scale, g.rot, 0, new Color(.95f, .93f, .9f), 0,
                    new Rect(g.frame / 12f, 0, 1 / 12f, 1));
        }

        // ------------------------------------------------------------------ buildings

        void Building(MeshBatch batch, int index)
        {
            var b = Data.buildings[index];
            Transform parent = hostRoots.TryGetValue(index, out var own) ? own : root;
            float height = b.storeys * Map.Storey;
            int wall = Z.Order(Z.Wall, b.storeys), wallGlow = Z.Order(Z.WallGlow, b.storeys), roof = Z.Order(Z.Roof + b.storeys);
            foreach (var f in b.faces)
            {
                float u1 = f.u0 + (f.b - f.a).magnitude / 256f, tone = f.n.y < -.5f ? .78f : Mathf.Abs(f.n.x) > .5f ? .88f : 1f;
                for (int k = 0; k < b.storeys; k++)
                {
                    float h0 = k * Map.Storey, h1 = h0 + Map.Storey, v = k == 0 ? 1f : .5f;
                    float t0 = tone * Mathf.Lerp(.62f, 1f, Mathf.Min(1f, h0 / (Map.Storey * 1.5f))), t1 = tone * Mathf.Lerp(.62f, 1f, Mathf.Min(1f, h1 / (Map.Storey * 1.5f)));
                    Vector2[] p = { f.a, f.b, f.b, f.a }, uv = { new(f.u0, v), new(u1, v), new(u1, v - .5f), new(f.u0, v - .5f) };
                    float[] h = { h0, h0, h1, h1 };
                    Color lo = new(t0, t0, t0), hi = new(t1, t1, t1);
                    batch.Quad(Art.World(f.tex, Lit.Street, cull: true), wall, parent, p, h, uv, new[] { lo, lo, hi, hi });
                    if (!string.IsNullOrEmpty(f.lit))
                        batch.Quad(Art.World(f.lit, Lit.Unlit, Glow.Windows, true, true), wallGlow, parent, p, h, uv, new[] { White }, b.window_t);
                }
                foreach (float t in f.escapes)
                {
                    Vector2 size = Art.Size("props/fire_escape"), at = Vector2.Lerp(f.a, f.b, t) + f.n * size.y * .5f;
                    for (int k = 1; k < b.storeys; k++)
                        batch.Sprite(Art.World("props/fire_escape", Lit.Roof), roof, parent, at, size, MapMath.Angle(-f.n) + Mathf.PI * .5f, k * Map.Storey + 2f, White);
                }
            }
            foreach (var d in b.doorways) Doorway(batch, parent, wall + 8, wallGlow + 8, d, b.window_t);

            // the roof, the parapet's shadow on it, the parapet and what stands on top
            Rect r = b.rect;
            Color tint = b.tint * new Color(.95f, .95f, 1f);
            Color edge = new(.95f, .95f, 1f), dark = new(0, 0, .03f, .5f), clear = new(0, 0, .03f, 0);
            float[] top = { height, height, height, height };
            var c = Points(r);
            batch.Quad(Art.World(b.roof, Lit.Roof), roof + 1, parent, c, top, System.Array.ConvertAll(c, p => p / 256f), new[] { tint });
            if (b.parapet)
            {
                var s = Points(Map.Grow(r, -16f));
                var inner = Points(Map.Grow(r, -9f));
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    float u = (c[i] - c[j]).magnitude / 64f;
                    batch.Quad(Art.World(null, Lit.Roof), roof + 2, parent, new[] { c[i], c[j], s[j], s[i] }, top, null, new[] { dark, dark, clear, clear });
                    batch.Quad(Art.World("roofs/parapet", Lit.Roof), roof + 3, parent, new[] { c[i], c[j], inner[j], inner[i] }, top,
                        new[] { new Vector2(0, 0), new Vector2(u, 0), new Vector2(u, 1), new Vector2(0, 1) }, new[] { edge });
                }
            }
            foreach (var item in b.items)
            {
                batch.Sprite(Art.World(item.tex, Lit.Roof), roof + 4, parent, item.pos, item.size, item.rot, height + item.lift, edge);
                if (!string.IsNullOrEmpty(item.lit))
                    batch.Sprite(Art.World(item.lit, Lit.Unlit, Glow.Windows, true), roof + 5, parent, item.pos, item.size, item.rot, height + item.lift, White, b.window_t);
                if (item.tex == "roof/chimney" && Chimneys.Count < 14 && (int)(item.pos.x * 7f + item.pos.y) % 4 == 0) Chimneys.Add((item.pos, height + 22f));
            }
        }

        static void Doorway(MeshBatch batch, Transform parent, int order, int glow, DoorwayData d, float moment)
        {
            const float tall = 31f;
            var wall = Art.World(null, Lit.Street, cull: true);
            Vector2 wide = (d.b - d.a).normalized * 3f, a = d.a, b = d.b;
            Vector2[] P(Vector2 p, Vector2 q) => new[] { p, q, q, p };
            float[] H(float h) => new[] { 0, 0, h, h };
            batch.Quad(wall, order, parent, P(a - wide, b + wide), H(tall + 3f), null, new[] { new Color(.3f, .2f, .13f) });
            batch.Quad(wall, order + 1, parent, P(a, b), H(tall), null, new[] { d.lit ? new Color(.16f, .1f, .06f) : new Color(.34f, .22f, .13f) });
            if (!d.lit) return;
            Color warm = new(1, .72f, .4f, .75f), dim = new(1, .6f, .3f, .25f);
            batch.Quad(Art.World(null, Lit.Unlit, Glow.Windows, true, true), glow, parent, P(a, b), H(tall), null, new[] { warm, warm, dim, dim }, moment);
        }

        static Vector2[] Points(Rect r) => new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };

        // ------------------------------------------------------------------ street furniture and lamps

        static readonly HashSet<string> Shopfronts = new() { "brick_brown", "club", "garage" };

        void Props(MeshBatch batch)
        {
            var halo = Art.World("fx/glow", Lit.Unlit, Glow.Lamps, true);
            foreach (var p in Data.props)
            {
                bool raised = p.height > 0;
                batch.Sprite(Art.World(p.kind, Lit.Street), Z.Order(raised ? Z.Raised : Z.Prop), root, p.pos, Art.Size(p.kind), p.rot, p.height, White);
                if (raised && Art.Has(p.kind + "_lit"))
                    batch.Sprite(Art.World(p.kind + "_lit", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.RaisedGlow), root, p.pos, Art.Size(p.kind), p.rot, p.height, White);
                if (p.light == null) continue;
                batch.Sprite(halo, Z.Order(Z.RaisedGlow), root, p.pos, Vector2.one * 46f, 0, 0, p.light.Value);
                Lights.Add(new LightSource { Pos = p.pos, Color = p.light.Value, Energy = .9f, Radius = 110f });
            }
            foreach (var b in Data.buildings)
            {
                if (!Shopfronts.Contains(b.facade) || b.front == Vector2.zero) continue;
                Vector2 along = MapMath.Orthogonal(b.front), size = b.rect.size;
                float length = Mathf.Abs(Vector2.Dot(along, size));
                Vector2 mid = b.rect.center + b.front * Mathf.Abs(Vector2.Dot(b.front, size)) * .5f;
                int n = Mathf.Max(1, (int)(length / 110f));
                for (int k = 0; k < n; k++)
                    batch.Sprite(halo, Z.Order(Z.LightPool), root, mid + along * (((k + .5f) / n - .5f) * length) + b.front * 15f,
                        new Vector2(length / n * 1.15f, 50f), MapMath.Angle(along), 0, new Color(1, .75f, .45f, b.facade == "club" ? .55f : .36f));
            }
        }

        void Lamps(MeshBatch batch)
        {
            var glow = Art.World("fx/glow", Lit.Unlit, Glow.Lamps, true);
            foreach (var p in Data.lamps)
            {
                batch.Sprite(Art.World("props/lamp_base", Lit.Street), Z.Order(Z.Prop), root, p, Art.Size("props/lamp_base"), 0, 0, White);
                batch.Sprite(Art.World("props/lamp_head", Lit.Street), Z.Order(Z.Raised), root, p, Art.Size("props/lamp_head"), 0, LampHeight, White);
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), root, p, Vector2.one * 84f, 0, LampHeight + 1f, new Color(1, .85f, .6f, .6f));
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), root, p, Vector2.one * 26f, 0, LampHeight + 2f, new Color(1, .95f, .8f));
                Lights.Add(new LightSource { Pos = p, Color = new Color(1, .79f, .5f), Energy = Data.lamp_energy, Radius = 215f });
            }
            foreach (var p in Data.alley_lamps)
            {
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), root, p, Vector2.one * 34f, 0, 46f, new Color(1, .92f, .75f, .9f));
                Lights.Add(new LightSource { Pos = p, Color = new Color(1, .88f, .68f), Energy = 1f, Radius = 150f });
            }
        }

        // ------------------------------------------------------------------ solid things

        public static BoxCollider2D Box(Transform parent, Vector2 pos, Vector2 size, float rot = 0)
        {
            var go = new GameObject("Box") { layer = PhysicsLayers.World };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Map.ToUnity(pos, 0), Map.Rotation(rot));
            var c = go.AddComponent<BoxCollider2D>();
            c.size = size * Map.Unit;
            return c;
        }

        public static CircleCollider2D Circle(Transform parent, Vector2 pos, float radius)
        {
            var go = new GameObject("Circle") { layer = PhysicsLayers.World };
            go.transform.SetParent(parent, false);
            go.transform.position = Map.ToUnity(pos, 0);
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = radius * Map.Unit;
            return c;
        }

        void Solids()
        {
            for (int i = 0; i < Data.buildings.Length; i++)
                if (!hostRoots.ContainsKey(i)) Box(solids, Data.buildings[i].rect.center, Data.buildings[i].rect.size);
            foreach (var p in Data.props)
                if (p.box != null) Box(solids, p.pos, p.box.Value, p.rot);
                else if (p.radius > 0) Circle(solids, p.pos, p.radius.Value);
            foreach (var p in Data.lamps) Circle(solids, p, 5f);
            foreach (var q in Data.quays) Box(solids, (q[0] + q[1]) * .5f, new Vector2((q[1] - q[0]).magnitude, 6f), MapMath.Angle(q[1] - q[0]));
            // the ward ends here for now: the roads out are closed at the edge of the map
            Rect r = Data.play_area;
            Box(solids, new Vector2(r.center.x, r.yMin - 20f), new Vector2(r.width + 80f, 40f));
            Box(solids, new Vector2(r.center.x, r.yMax + 20f), new Vector2(r.width + 80f, 40f));
            Box(solids, new Vector2(r.xMin - 20f, r.center.y), new Vector2(40f, r.height + 80f));
            Box(solids, new Vector2(r.xMax + 20f, r.center.y), new Vector2(40f, r.height + 80f));
        }

        // ------------------------------------------------------------------ shadows and fog

        static readonly Vector2 ShadowDir = new(.55f, .835f);
        public static Vector2 ShadowDirection => ShadowDir;

        /// <summary>Shadows weaken close under a lamp.</summary>
        float UnderLamp(Vector2 p)
        {
            float near = float.MaxValue;
            foreach (var l in Data.lamps) near = Mathf.Min(near, (l - p).sqrMagnitude);
            foreach (var l in Data.alley_lamps) near = Mathf.Min(near, (l - p).sqrMagnitude);
            return Mathf.Lerp(.45f, 1f, Mathf.Sqrt(near) / 190f);
        }

        void BuildShadows()
        {
            var batch = new MeshBatch();
            var plain = Art.World("building_shadow", Texture2D.whiteTexture, Lit.Unlit, own: "shadow");
            var blob = Art.World("prop_shadow", Art.SoftShadow, Lit.Unlit, own: "shadow");
            batch.Triangles(plain, Z.Order(Z.Shadow), root, Data.shadow_mesh.v, null, null, new Color(0, 0, .02f), Data.shadow_mesh.a);
            foreach (var p in Data.props)
            {
                Vector2 size = p.box ?? Vector2.one * ((p.radius ?? 0) * 2f);
                if (size == Vector2.zero || p.height > 0) continue;
                batch.Sprite(blob, Z.Order(Z.Shadow, 1), root, p.pos + ShadowDir * (Mathf.Min(size.x, size.y) * .3f + 3f), size * 1.2f + new Vector2(6, 6),
                    p.rot, 0, new Color(1, 1, 1, .75f * UnderLamp(p.pos)));
            }
            Shadows = batch.Build().ToArray();
        }

        void BuildFog()
        {
            var shader = Shader.Find("Chicago/Fog");
            var banks = new Material(shader) { mainTexture = Art.Texture("fx/fog") };
            var feet = new Material(shader) { mainTexture = Art.Texture("fx/fog") };
            feet.SetFloat("_Feet", 1);
            var batch = new MeshBatch();
            batch.Triangles(feet, Z.Order(Z.Steam + 1), root, Data.fog_feet.v, null, null, White, Data.fog_feet.a);
            FogFeet = batch.Build().ToArray();
            batch.Triangles(banks, Z.Order(Z.Steam + 1, 1), root, Data.fog_cover, null, null, White);
            Fog = batch.Build().ToArray();
        }

        // ------------------------------------------------------------------ places

        public bool IsOpenGround(Vector2 p, float radius)
        {
            if (!Data.play_area.Contains(p)) return false;
            foreach (var w in Data.water) if (Map.Grow(w, radius).Contains(p)) return false;
            foreach (var b in Data.buildings) if (Map.Grow(b.rect, radius).Contains(p)) return false;
            return true;
        }

        public static string Short(string street) => street.Replace(" Street", " St").Replace(" Avenue", " Ave");

        /// <summary>The street, avenue or alley a point is on, for the HUD.</summary>
        public string PlaceName(Vector2 p)
        {
            foreach (var a in Data.alleys) if (a.rect.Contains(p)) return a.name;
            StreetData one = null, two = null;
            int across = 0;
            foreach (var s in Data.streets)
            {
                if (!s.rect.Contains(p)) continue;
                if (across++ == 0) one = s;
                else two = s;
            }
            if (across == 2)
            {
                if (one == cornerOne && two == cornerTwo) return corner;
                cornerOne = one;
                cornerTwo = two;
                var (first, second) = one.rect.width < one.rect.height ? (one, two) : (two, one);
                return corner = Short(first.name) + " & " + Short(second.name);
            }
            StreetData best = null;
            float bestD = float.MaxValue;
            foreach (var s in Data.streets)
            {
                float d = MapMath.Distance(s.rect, p);
                if (d >= bestD) continue;
                bestD = d;
                best = s;
            }
            return best?.name ?? Data.name;
        }
    }
}
