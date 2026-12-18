using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: Greenlawn Cemetery, a city block at the Terrace's western edge between Lincoln Boulevard and Lake Street, laid
    /// out here on the original's plan as the city loads (before Widening moves the streets, like Refit and Storeys). The
    /// block was the back of a long row of townhouses beyond the edge of the city Danny can walk; the row now stops at the
    /// edge, and inside it are the graves: rows of headstones and crosses, a few ledgers flat in the grass, obelisks, a family
    /// vault, an angel where the paths cross, trees, benches and lamps along the walks, iron railings with three gates (the
    /// main one on Dearing Street under an iron arch), and at the end of the avenue a small stone chapel that is open at
    /// every hour. Everything is added at the end of the Terrace's lists, the last quarter loaded, so no index the city
    /// already had moves. Nothing is random from one run to the next.
    /// </summary>
    public static class Cemetery
    {
        // the grounds inside the pavement, on the original's plan
        const float X0 = -800f, X1 = -131f, Y0 = -2339f, Y1 = -1571f;
        const float Avenue = -1955f, Cross = -465f, NorthWalk = -2160f, SouthWalk = -1750f;
        static readonly Rect Chapel = new(-775f, -2050f, 150f, 190f);
        public const string Name = "Greenlawn Cemetery", ChapelName = "Greenlawn Chapel";

        /// <summary>The grounds as they stand once widened (for the sound of the place, the map, its people).</summary>
        public static Rect Grounds { get; private set; }
        /// <summary>Where the paths cross, the gates (east, north, south) and the chapel's door, widened.</summary>
        public static Vector2 Centre, EastGate, NorthGate, SouthGate, ChapelDoor;
        /// <summary>Graves somebody might stand at, widened: the spots in front of them on the walk side.</summary>
        public static Vector2[] Graves = new Vector2[0];
        public static string ChapelId = "";
        static readonly List<Vector2> graves = new();

        public static void Apply(DistrictData[] districts)
        {
            var d = districts.FirstOrDefault(x => x.id == "terrace");
            if (d == null) return;
            graves.Clear();
            var row = d.buildings.FirstOrDefault(b => Mathf.Approximately(b.rect.x, -1700f) && Mathf.Approximately(b.rect.y, Y0));
            if (row == null) return;   // not the plan this was laid out on
            Shorten(row);
            Shade(d, row.rect);
            Ground(d);
            Railings(d);
            Things(d);
            Build(d);
            foreach (var x in districts)   // the parish churches sound like churches too
                if (x.rooms != null) foreach (var r in x.rooms) if (r.template == "chapel" && r.plan != null && r.plan.sound == "") r.plan.sound = "chapel";
        }

        /// <summary>After Widening: where things ended up.</summary>
        public static void Placed()
        {
            Grounds = Rect.MinMaxRect(Widening.Point(X0, Y0).x, Widening.Point(X0, Y0).y, Widening.Point(X1, Y1).x, Widening.Point(X1, Y1).y);
            Centre = Widening.Point(Cross, Avenue);
            EastGate = Widening.Point(X1 + 30f, Avenue);
            NorthGate = Widening.Point(Cross, Y0 - 30f);
            SouthGate = Widening.Point(Cross, Y1 + 30f);
            ChapelDoor = Widening.Point(Chapel.xMax + 24f, Avenue);
            Graves = graves.Select(g => Widening.Point(g.x, g.y)).ToArray();
        }

        /// <summary>The townhouse row ends at the edge of the city: a blank end wall faces the graves.</summary>
        static void Shorten(BuildingData b)
        {
            float x1 = X0;
            b.rect = Rect.MinMaxRect(b.rect.xMin, b.rect.yMin, x1, b.rect.yMax);
            var faces = new List<FaceData>();
            foreach (var f in b.faces)
            {
                if (f.n.x > .5f)
                {
                    faces.Add(new FaceData { a = new Vector2(x1, f.a.y), b = new Vector2(x1, f.b.y), n = f.n, tex = "facades/rear", lit = "facades/rear_lit", u0 = f.u0, escapes = new float[0] });
                    continue;
                }
                if (Mathf.Abs(f.n.y) > .5f)
                {
                    f.a = new Vector2(Mathf.Min(f.a.x, x1), f.a.y);
                    f.b = new Vector2(Mathf.Min(f.b.x, x1), f.b.y);
                }
                faces.Add(f);
            }
            b.faces = faces.ToArray();
            b.items = b.items.Where(i => i.pos.x < x1 - 30f).ToArray();
            b.doorways = b.doorways.Where(w => w.a.x < x1 - 10f && w.b.x < x1 - 10f).ToArray();
        }

        // ------------------------------------------------------------------ shadows

        /// <summary>
        /// The original's shadows are drawn once for the whole city: those of the part of the row that is gone come out, and
        /// the row's new end wall and the chapel cast their own (the same soft skirt at the foot, the same long shadow
        /// toward the south-east, about seventeen pixels a storey).
        /// </summary>
        static void Shade(DistrictData d, Rect row)
        {
            bool Gone(float x, float y) => x >= X0 - 1f && x <= X1 + 60f && y >= Y0 - 40f && y <= Y1 + 70f;
            foreach (var m in new[] { d.shadow_mesh, d.fog_feet })
            {
                if (m?.v == null || m.a == null) continue;
                var v = new List<float>();
                var a = new List<float>();
                for (int t = 0; t + 2 < m.v.Length / 2; t += 3)
                {
                    bool any = false, all = true;
                    float minX = float.MaxValue;
                    for (int k = 0; k < 3; k++) { bool g = Gone(m.v[2 * (t + k)], m.v[2 * (t + k) + 1]); any |= g; all &= g; minX = Mathf.Min(minX, m.v[2 * (t + k)]); }
                    // the skirt round the whole row straddles the cut: it is drawn again below
                    if (all || (any && minX < X0 - 200f && m == d.shadow_mesh && Mathf.Abs(m.v[2 * t + 1] - row.yMin) < 30f + row.height)) continue;
                    for (int k = 0; k < 3; k++) { v.Add(m.v[2 * (t + k)]); v.Add(m.v[2 * (t + k) + 1]); a.Add(m.a[t + k]); }
                }
                m.v = v.ToArray();
                m.a = a.ToArray();
            }
            if (d.shadow_mesh?.v == null) return;
            var sv = d.shadow_mesh.v.ToList();
            var sa = d.shadow_mesh.a.ToList();
            void Tri(Vector2 p, float pa, Vector2 q, float qa, Vector2 r, float ra) { sv.AddRange(new[] { p.x, p.y, q.x, q.y, r.x, r.y }); sa.AddRange(new[] { pa, qa, ra }); }
            void Skirt(Rect b)
            {
                var c = new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMax), new Vector2(b.xMin, b.yMax) };
                var o = new[] { new Vector2(-18, -18), new Vector2(18, -18), new Vector2(18, 18), new Vector2(-18, 18) };
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Tri(c[i], .55f, c[j], .55f, c[j] + o[j], 0);
                    Tri(c[i], .55f, c[j] + o[j], 0, c[i] + o[i], 0);
                }
            }
            void Cast(Vector2 p, Vector2 q, float storeys)
            {
                Vector2 off = new Vector2(.55f, .835f) * (16.8f * storeys);
                Tri(p, .42f, q, .42f, q + off, 0);
                Tri(p, .42f, q + off, 0, p + off, 0);
            }
            Skirt(Rect.MinMaxRect(row.xMin, row.yMin, X0, row.yMax));
            Cast(new Vector2(X0, row.yMin), new Vector2(X0, row.yMax), 4);
            Skirt(Chapel);
            Cast(new Vector2(Chapel.xMax, Chapel.yMin), new Vector2(Chapel.xMax, Chapel.yMax), 2.4f);
            Cast(new Vector2(Chapel.xMax, Chapel.yMax), new Vector2(Chapel.xMin, Chapel.yMax), 2.4f);
            d.shadow_mesh.v = sv.ToArray();
            d.shadow_mesh.a = sa.ToArray();
        }

        /// <summary>U009: a building put up later casts as the others do: a skirt at its foot, a long shadow to the south-east.</summary>
        internal static void Shadow(DistrictData d, Rect b, float storeys)
        {
            if (d.shadow_mesh?.v == null) return;
            var sv = new List<float>();
            var sa = new List<float>();
            void Tri(Vector2 p, float pa, Vector2 q, float qa, Vector2 r, float ra) { sv.AddRange(new[] { p.x, p.y, q.x, q.y, r.x, r.y }); sa.AddRange(new[] { pa, qa, ra }); }
            var c = new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMax), new Vector2(b.xMin, b.yMax) };
            var o = new[] { new Vector2(-18, -18), new Vector2(18, -18), new Vector2(18, 18), new Vector2(-18, 18) };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Tri(c[i], .55f, c[j], .55f, c[j] + o[j], 0);
                Tri(c[i], .55f, c[j] + o[j], 0, c[i] + o[i], 0);
            }
            Vector2 off = new Vector2(.55f, .835f) * (16.8f * storeys);
            foreach (var (p, q) in new[] { (c[1], c[2]), (c[2], c[3]) })
            {
                Tri(p, .42f, q, .42f, q + off, 0);
                Tri(p, .42f, q + off, 0, p + off, 0);
            }
            d.shadow_mesh.v = d.shadow_mesh.v.Concat(sv).ToArray();
            d.shadow_mesh.a = d.shadow_mesh.a.Concat(sa).ToArray();
        }

        // ------------------------------------------------------------------ the ground

        static void Ground(DistrictData d)
        {
            var grass = new List<Rect> { Rect.MinMaxRect(X0, Y0, X1, Y1) };
            var gravel = new List<Rect>
            {
                Rect.MinMaxRect(Chapel.xMax, Avenue - 20f, X1, Avenue + 20f),             // the avenue from the gate to the chapel's door
                Rect.MinMaxRect(Cross - 20f, Y0, Cross + 20f, Y1),                       // the walk from the north gate to the south
                Rect.MinMaxRect(X0 + 24f, NorthWalk - 12f, X1 - 24f, NorthWalk + 12f),
                Rect.MinMaxRect(X0 + 24f, SouthWalk - 12f, X1 - 24f, SouthWalk + 12f),
                Rect.MinMaxRect(Cross - 48f, Avenue - 48f, Cross + 48f, Avenue + 48f),   // round the angel
                Rect.MinMaxRect(Chapel.xMax, Avenue - 44f, Chapel.xMax + 40f, Avenue + 44f)
            };
            var list = d.ground.ToList();
            list.Add(Mesh("city/grass", -96, grass));
            list.Add(Mesh("city/lot", -95, gravel));
            d.ground = list.ToArray();
            d.lots = d.lots.Append(new LotData { rect = Rect.MinMaxRect(X0, Y0, X1, Y1), kind = "grass" }).ToArray();
            d.landmarks = d.landmarks.Append(new LandmarkData { pos = new Vector2(Cross + 150f, Avenue - 80f), label = Name }).ToArray();
        }

        internal static GroundData Mesh(string tex, int z, List<Rect> rects)
        {
            var v = new List<float>();
            var uv = new List<float>();
            var i = new List<int>();
            foreach (var r in rects)
            {
                int k = v.Count / 2;
                foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) })
                {
                    v.Add(p.x); v.Add(p.y);
                    uv.Add(p.x / 256f); uv.Add(p.y / 256f);
                }
                i.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            return new GroundData { tex = tex, z = z, mask = 1, color = Color.white, v = v.ToArray(), uv = uv.ToArray(), i = i.ToArray() };
        }

        // ------------------------------------------------------------------ the railings and gates

        static void Railings(DistrictData d)
        {
            var f = d.fences.ToList();
            void Rail(float ax, float ay, float bx, float by) => f.Add(new FenceData { A = new Vector2(ax, ay), B = new Vector2(bx, by), Kind = "iron" });
            Rail(X1, Y0, X1, Avenue - 30f); Rail(X1, Avenue + 30f, X1, Y1);                 // on Dearing Street, the main gate between
            Rail(X0, Y0, Cross - 30f, Y0); Rail(Cross + 30f, Y0, X1, Y0);                   // on Lincoln Boulevard
            Rail(X0, Y1, Cross - 30f, Y1); Rail(Cross + 30f, Y1, X1, Y1);                   // on Lake Street
            d.fences = f.ToArray();
        }

        // ------------------------------------------------------------------ graves, monuments, trees

        static void Things(DistrictData d)
        {
            var props = d.props.ToList();
            var taken = new List<(Vector2 at, float r)>();
            void Put(string kind, float x, float y, float rot = 0, float height = 0, Vector2? box = null, float? radius = null, float clear = 0)
            {
                props.Add(new PropData { kind = kind, pos = new Vector2(x, y), rot = rot, height = height, box = box, radius = radius });
                if (clear > 0) taken.Add((new Vector2(x, y), clear));
            }
            // the gates: stone piers, the arch over the main one
            foreach (float y in new[] { Avenue - 30f, Avenue + 30f }) Put("props/gate_post", X1, y, 0, 0, null, 7f);
            foreach (float x in new[] { Cross - 30f, Cross + 30f }) { Put("props/gate_post", x, Y0, 0, 0, null, 7f); Put("props/gate_post", x, Y1, 0, 0, null, 7f); }
            Put("props/cemetery_arch", X1, Avenue, Mathf.PI * .5f, 46f);
            // the monuments
            Put("props/angel", Cross, Avenue, 0, 0, null, 12f, 52f);
            Put("props/mausoleum", -300f, -1800f, 0, 0, new Vector2(58f, 42f), null, 46f);
            foreach (var (x, y) in new[] { (-250f, -2255f), (-650f, -2255f), (-650f, -1655f) }) Put("props/obelisk", x, y, 0, 0, null, 6f, 22f);
            // benches and lamps along the avenue and walks
            Put("interiors/bench", -300f, Avenue - 38f, 0, 0, new Vector2(66f, 14f), null, 40f);
            Put("interiors/bench", -300f, Avenue + 38f, Mathf.PI, 0, new Vector2(66f, 14f), null, 40f);
            Put("interiors/bench", -560f, NorthWalk + 30f, Mathf.PI, 0, new Vector2(66f, 14f), null, 40f);
            Put("interiors/bench", -230f, SouthWalk - 30f, 0, 0, new Vector2(66f, 14f), null, 40f);
            var lamps = d.lamps.ToList();
            foreach (var (x, y) in new[] { (-560f, Avenue - 32f), (-390f, Avenue + 32f), (-215f, Avenue - 32f), (Cross + 32f, -2205f), (Cross - 32f, -1700f) })
            {
                lamps.Add(new Vector2(x, y));
                taken.Add((new Vector2(x, y), 16f));
            }
            d.lamps = lamps.ToArray();
            // trees: their crowns over the graves (raised, so they thin where Danny walks under them)
            var rng = new System.Random(1908);
            foreach (var (x, y) in new[] { (-705f, -2290f), (-560f, -2075f), (-360f, -2075f), (-200f, -2290f), (-200f, -1625f), (-380f, -1835f),
                                            (-705f, -1625f), (-300f, -2010f), (-560f, -1905f), (-172f, -2100f), (-172f, -1830f), (-610f, -2200f) })
                Put("props/tree", x, y, (float)(rng.NextDouble() * 6.28), 64f);
            // the graves, in rows facing the walks
            taken.Add((Chapel.center, 0));
            bool Clear(Vector2 p)
            {
                if (p.x < X0 + 22f || p.x > X1 - 20f || p.y < Y0 + 22f || p.y > Y1 - 16f) return false;
                if (Mathf.Abs(p.y - Avenue) < 36f && p.x > Chapel.xMax - 4f) return false;
                if (Mathf.Abs(p.x - Cross) < 36f) return false;
                if (Mathf.Abs(p.y - NorthWalk) < 26f || Mathf.Abs(p.y - SouthWalk) < 26f) return false;
                var c = Chapel; c.xMin -= 26f; c.yMin -= 26f; c.xMax += 50f; c.yMax += 26f;
                if (c.Contains(p)) return false;
                foreach (var (at, r) in taken) if (r > 0 && (at - p).sqrMagnitude < r * r) return false;
                return true;
            }
            for (float y = Y0 + 34f; y < Y1 - 14f; y += 36f)
                for (float x = X0 + 32f; x < X1 - 20f; x += 30f)
                {
                    var p = new Vector2(x + (float)(rng.NextDouble() - .5) * 6f, y + (float)(rng.NextDouble() - .5) * 3f);
                    if (!Clear(p) || rng.NextDouble() < .2) continue;
                    double k = rng.NextDouble();
                    float rot = (float)(rng.NextDouble() - .5) * .1f;
                    if (k < .36) Put("props/headstone", p.x, p.y, rot, 0, new Vector2(16f, 6f));
                    else if (k < .6) Put("props/headstone_b", p.x, p.y, rot, 0, new Vector2(14f, 6f));
                    else if (k < .74) Put("props/headstone_c", p.x, p.y, rot, 0, new Vector2(18f, 5f));
                    else if (k < .88) Put("props/grave_cross", p.x, p.y, rot, 0, new Vector2(10f, 6f));
                    else if (k < .96) { Put("props/ledger", p.x, p.y + 8f, rot); continue; }
                    else Put("props/obelisk", p.x, p.y - 6f, 0, 0, null, 5f);
                    if (rng.NextDouble() < .09) Put("props/wreath", p.x + (float)(rng.NextDouble() - .5) * 6f, p.y + 12f, (float)(rng.NextDouble() * 6.28));
                    graves.Add(new Vector2(p.x, p.y + 18f));   // where a visitor would stand, on the turf in front of it
                }
            d.props = props.ToArray();
        }

        // ------------------------------------------------------------------ the chapel

        static void Build(DistrictData d)
        {
            int k = d.buildings.Length;
            var r = Chapel;
            var b = new BuildingData
            {
                rect = r, storeys = 2, facade = "chapel", name = ChapelName, label = ChapelName, roof = "roofs/slate", front = Vector2.right, parapet = false,
                tint = Color.white, window_t = .35f, items = new RoofItemData[0],
                faces = new[]
                {
                    Face(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), Vector2.down),
                    Face(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), Vector2.right),
                    Face(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), Vector2.up),
                    Face(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), Vector2.left)
                },
                doorways = new[] { new DoorwayData { a = new Vector2(r.xMax, Avenue + 18f), b = new Vector2(r.xMax, Avenue - 18f), n = Vector2.right, lit = true } }
            };
            d.buildings = d.buildings.Append(b).ToArray();
            string id = "terrace/" + k;
            ChapelId = id;
            Vector2 At(float x, float y) => new(x, y);
            float pewRot = -Mathf.PI * .5f;
            var furniture = new List<FurnitureData> { new() { kind = "interiors/altar", pos = At(r.xMin + 22f, Avenue), rot = pewRot, box = new Vector2(74f, 28f) } };
            foreach (float x in new[] { r.xMin + 70f, r.xMin + 95f, r.xMin + 120f })
                foreach (float s in new[] { -1f, 1f })
                    furniture.Add(new FurnitureData { kind = "interiors/pew", pos = At(x, Avenue + s * 50f), rot = pewRot, box = new Vector2(64f, 14f), scale = .64f });
            furniture.Add(new FurnitureData { kind = "interiors/candles", pos = At(r.xMin + 40f, r.yMin + 20f), box = new Vector2(30f, 12f) });
            furniture.Add(new FurnitureData { kind = "interiors/flag_stand", pos = At(r.xMin + 18f, r.yMax - 22f), radius = 6f });
            var plan = new InteriorData
            {
                id = "bld/" + id, name = ChapelName, building = k, building_rect = r, room = r, marker = "", is_home = false, floor = "interiors/floor_marble", level = 0, stacked = false,
                doors = new[] { new DoorData { side = Vector2.right, at = Avenue, width = 34f } },
                partitions = new PartitionData[0],
                furniture = furniture.ToArray(),
                lamps = new[]
                {
                    new RoomLampData { pos = At(r.xMin + 26f, Avenue), color = new Color(1f, .8f, .5f), energy = .9f, radius = 120f },
                    new RoomLampData { pos = At(r.xMin + 40f, r.yMin + 24f), color = new Color(1f, .68f, .38f), energy = .65f, radius = 80f },
                    new RoomLampData { pos = At(r.xMax - 40f, Avenue), color = new Color(.9f, .75f, .55f), energy = .45f, radius = 160f }
                },
                people = new[]
                {
                    new OccupantData { id = "occ/" + id + "/0", name = "Ambrose Kell", look = "characters/worker", pos = At(r.xMin + 44f, r.yMax - 40f), facing = -Mathf.PI * .5f },
                    new OccupantData { id = "occ/" + id + "/1", name = "Ida Fahey", look = "characters/lady", pos = At(r.xMin + 82f, Avenue + 40f), facing = Mathf.PI }
                },
                spots = new[]
                {
                    new SpotData { id = "occ/" + id + "/0", pos = At(r.xMin + 44f, r.yMax - 64f), radius = 20f, prompt = "Talk to the sexton" },
                    new SpotData { id = "occ/" + id + "/1", pos = At(r.xMin + 82f, Avenue + 14f), radius = 18f, prompt = "Talk to the woman in black" },
                    new SpotData { id = "read/" + id, pos = At(r.xMax - 26f, r.yMin + 22f), radius = 16f, prompt = "Read the burial register" }
                },
                sound = "chapel"
            };
            var record = new RoomRecord
            {
                id = id, index = k, name = ChapelName, kind = "church", template = "chapel", access = "open", day_access = "open", closed = "", hours = new float[0], day = new float[0],
                seed = 1908, entrance = new Vector2(r.xMax + 24f, Avenue),
                occupants = new[]
                {
                    new PersonRecord { name = "Ambrose Kell", role = "sexton", hello = "\"We don't lock it. Nobody steals from the dead, mister - they've got nothing left anybody wants.\" He goes back to trimming the wicks." },
                    new PersonRecord { name = "Ida Fahey", role = "mourner", hello = "A woman in black, her gloves folded in her lap. \"He'd have hated all this quiet. He liked a band.\" She doesn't look round." }
                },
                read = "The burial register, open on its stand. A clerk's hand, column after column: names, ages, the plot. This week: a child of four, a man of eighty-one, and Thomas J. Fahey, 52, 'beloved husband', Section C.",
                read_name = "The burial register",
                place = "Greenlawn's chapel. It's quiet, and it's always open.",
                plan = plan
            };
            d.rooms = (d.rooms ?? new RoomRecord[0]).Append(record).ToArray();
        }

        static FaceData Face(Vector2 a, Vector2 b, Vector2 n) => new() { a = a, b = b, n = n, tex = "facades/chapel", lit = "facades/chapel_lit", u0 = 0, escapes = new float[0] };
    }
}
