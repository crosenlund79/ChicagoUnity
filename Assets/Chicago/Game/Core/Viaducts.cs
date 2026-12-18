using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: the railway embankment along Riverside's northern edge let only Wharf Street through. Dorsey and Kessler Streets
    /// ran into its wall in sight of their own continuations, Dearing and Astor Streets, on the other side. Both go under the
    /// railway now, on plate-girder bridges like Wharf Street's. Runs on the original's coordinates, before Widening.
    /// The streets that end at the river, the canal or the city's edge stay as they are: those are real ends.
    /// </summary>
    public static class Viaducts
    {
        const float Walk = 46f;   // a pavement's width each side, as at Wharf Street
        static readonly string[] Through = { "Dorsey Street", "Kessler Street" };

        public static void Apply(DistrictData[] districts)
        {
            var d = districts.FirstOrDefault(x => x.id == "riverside");
            var north = districts.FirstOrDefault(x => x.id == "terrace");
            if (d == null || north == null) return;
            var bank = d.buildings.FirstOrDefault(b => b.roof == "roofs/ballast" && b.rect.width > 4000f);
            if (bank == null) return;   // not the plan this was laid out on
            Rect whole = bank.rect;
            var gaps = new List<Rect>();
            foreach (var name in Through)
            {
                var s = d.streets.FirstOrDefault(x => x.name == name && x.rect.height > x.rect.width && Mathf.Abs(x.rect.yMin - whole.yMax) < 1f);
                if (s == null || s.rect.xMin - Walk <= whole.xMin || s.rect.xMax + Walk >= whole.xMax) continue;
                gaps.Add(Rect.MinMaxRect(s.rect.xMin - Walk, whole.yMin, s.rect.xMax + Walk, whole.yMax));
                s.rect = Rect.MinMaxRect(s.rect.xMin, whole.yMin, s.rect.xMax, s.rect.yMax);   // the street runs on to the district's edge
            }
            if (gaps.Count == 0) return;
            gaps.Sort((a, b) => a.x.CompareTo(b.x));

            // the bank in pieces between the streets: the first keeps its place in the list, the rest come after
            var pieces = new List<Rect>();
            float from = whole.xMin;
            foreach (var g in gaps) { pieces.Add(Rect.MinMaxRect(from, whole.yMin, g.xMin, whole.yMax)); from = g.xMax; }
            pieces.Add(Rect.MinMaxRect(from, whole.yMin, whole.xMax, whole.yMax));
            var made = new List<BuildingData>();
            for (int k = 0; k < pieces.Count; k++)
            {
                var b = k == 0 ? bank : new BuildingData
                {
                    storeys = bank.storeys, facade = bank.facade, name = bank.name, roof = bank.roof, label = bank.label, front = bank.front,
                    parapet = bank.parapet, tint = bank.tint, window_t = bank.window_t, items = new RoofItemData[0], doorways = new DoorwayData[0]
                };
                Fit(b, bank.faces, pieces[k]);
                if (k > 0) made.Add(b);
            }
            Shade(d, whole, pieces, bank.storeys);
            d.buildings = d.buildings.Concat(made).ToArray();

            // under the bridges: the road and its two pavements, and the way on into the Terrace
            var road = gaps.Select(g => Rect.MinMaxRect(g.xMin + Walk, g.yMin, g.xMax - Walk, g.yMax)).ToList();
            var walks = gaps.SelectMany(g => new[] { Rect.MinMaxRect(g.xMin, g.yMin, g.xMin + Walk, g.yMax), Rect.MinMaxRect(g.xMax - Walk, g.yMin, g.xMax, g.yMax) }).ToList();
            d.ground = d.ground.Append(Cemetery.Mesh("city/asphalt", -100, road)).Append(Cemetery.Mesh("city/sidewalk", -96, walks)).ToArray();
            float height = d.props.FirstOrDefault(p => p.kind == "props/rail_bridge")?.height ?? 30f;
            d.props = d.props.Concat(gaps.Select(g => new PropData { kind = "props/rail_bridge", pos = g.center, height = height })).ToArray();
            d.exits = d.exits.Concat(gaps.Select(g => new ExitData { to = north.id, rect = new Rect(g.xMin, whole.yMin, g.width, 6f) })).ToArray();
            north.exits = north.exits.Concat(gaps.Select(g => new ExitData { to = d.id, rect = new Rect(g.xMin, whole.yMin - 6f, g.width, 6f) })).ToArray();
        }

        /// <summary>A piece of the bank, with its four walls in the stone of the old ones.</summary>
        static void Fit(BuildingData b, FaceData[] old, Rect r)
        {
            FaceData Like(Vector2 n, Vector2 a, Vector2 z)
            {
                var o = old.FirstOrDefault(f => Vector2.Dot(f.n, n) > .9f) ?? old[0];
                return new FaceData { a = a, b = z, n = n, tex = o.tex, lit = o.lit, u0 = o.u0, escapes = new float[0] };
            }
            b.rect = r;
            b.faces = new[]
            {
                Like(new Vector2(0, -1), new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin)),
                Like(new Vector2(1, 0), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax)),
                Like(new Vector2(0, 1), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax)),
                Like(new Vector2(-1, 0), new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin))
            };
        }

        /// <summary>
        /// The bank's own shadows come out (its skirt and the long shadow off its south and east walls); each piece casts
        /// its own again, the same way the cemetery's row does. The skirts of the houses that stand against the bank stay.
        /// </summary>
        static void Shade(DistrictData d, Rect whole, List<Rect> pieces, int storeys)
        {
            var m = d.shadow_mesh;
            if (m?.v == null || m.a == null) return;
            bool Near(float x, float y) => x >= whole.xMin - 20f && x <= whole.xMax + 20f && y >= whole.yMin - 20f && y <= whole.yMax + 30f;
            var v = new List<float>();
            var a = new List<float>();
            for (int t = 0; t + 2 < m.v.Length / 2; t += 3)
            {
                bool all = true;
                float y0 = float.MaxValue, y1 = float.MinValue;
                for (int k = 0; k < 3; k++)
                {
                    float x = m.v[2 * (t + k)], y = m.v[2 * (t + k) + 1];
                    all &= Near(x, y);
                    y0 = Mathf.Min(y0, y);
                    y1 = Mathf.Max(y1, y);
                }
                bool houses = y0 >= whole.yMax - 19f && y1 <= whole.yMax + .5f;   // a house's skirt, tucked under the bank
                if (all && !houses) continue;
                for (int k = 0; k < 3; k++) { v.Add(m.v[2 * (t + k)]); v.Add(m.v[2 * (t + k) + 1]); a.Add(m.a[t + k]); }
            }
            void Tri(Vector2 p, float pa, Vector2 q, float qa, Vector2 r, float ra) { v.AddRange(new[] { p.x, p.y, q.x, q.y, r.x, r.y }); a.AddRange(new[] { pa, qa, ra }); }
            Vector2 off = new Vector2(.55f, .835f) * (16.8f * storeys);
            foreach (var b in pieces)
            {
                var c = new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMax), new Vector2(b.xMin, b.yMax) };
                var o = new[] { new Vector2(-18, -18), new Vector2(18, -18), new Vector2(18, 18), new Vector2(-18, 18) };
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Tri(c[i], .55f, c[j], .55f, c[j] + o[j], 0);
                    Tri(c[i], .55f, c[j] + o[j], 0, c[i] + o[i], 0);
                }
                foreach (var (p, q) in new[] { (c[1], c[2]), (c[2], c[3]) })   // the east wall and the south one
                {
                    Tri(p, .42f, q, .42f, q + off, 0);
                    Tri(p, .42f, q + off, 0, p + off, 0);
                }
            }
            m.v = v.ToArray();
            m.a = a.ToArray();
        }
    }
}
