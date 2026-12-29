using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U015: a lot whose house has changed (Properties): boarded up, a field of rubble behind a hoarding, a building site,
    /// or the new house. Worked out once from the lot's rectangle; drawn with the rest of its street on any thread, so it is
    /// never altered afterwards: the next stage is another LotView.
    /// </summary>
    public class LotView
    {
        public struct Piece { public string Kind; public Vector2 At; public float Rot; public Vector2 Solid; public bool Light; }

        public string Stage;
        public Rect Rect;
        /// <summary>The house that stands there now, or none.</summary>
        public BuildingData House;
        /// <summary>One can walk in off the street.</summary>
        public bool Open;
        public bool Unlit;
        public readonly List<Piece> Pieces = new();
        public readonly List<(Vector2 a, Vector2 b)> Hoarding = new();
        /// <summary>The part of the new house that is up.</summary>
        public BuildingData Shell;
        /// <summary>In the street before the gate; just inside it; the footing; the mixer; the middle of the yard; a corner to stand in.</summary>
        public Vector2 Outside, Gate, Pit, Mixer, Yard, Corner;
        /// <summary>Into the lot, from the street.</summary>
        public Vector2 In;

        public static LotView Make(Properties.Plot plot, BuildingData b, string stage, float progress)
        {
            if (stage == Properties.Standing) return null;
            var v = new LotView { Stage = stage, Rect = b.rect, In = -b.front };
            Rect r = b.rect;
            bool south = b.front.y > 0;
            float w = r.width, deep = r.height, door = b.doorways.Length > 0 ? (b.doorways[0].a.x + b.doorways[0].b.x) * .5f - r.x : w * .5f;
            Vector2 At(float u, float d) => new(r.x + u, south ? r.yMax - d : r.yMin + d);
            v.Outside = At(door, -22f);
            switch (stage)
            {
                case Properties.Closed:
                    v.Unlit = true;
                    v.House = Copy(b, b.storeys, b.roof, b.tint * new Color(.8f, .8f, .82f), f => (Art.Has(f.tex + "_boarded") ? f.tex + "_boarded" : f.tex, ""), false, b.items.Select(i => { var n = Same(i); n.lit = ""; return n; }).ToArray());
                    return v;
                case Properties.New:
                {
                    string old = "facades/" + b.facade, lit = Art.Has(plot.Facade + "_lit") ? plot.Facade + "_lit" : "";
                    var items = b.items.Where(i => i.tex is "roof/vent" or "roof/skylight" or "roof/stair_hut").Take(4).ToList();
                    string sign = SignOf(plot.Id);
                    if (Art.Has(sign))
                    {
                        Vector2 size = Art.Size(sign), over = At(Mathf.Clamp(door, Mathf.Min(w * .5f, size.x * .5f + 10f), Mathf.Max(w * .5f, w - size.x * .5f - 10f)), Mathf.Min(40f, deep * .45f));
                        if (size.x < w - 8f)
                        {
                            var lie = Map.Grow(new Rect(over - size * .5f, size), 3f);
                            items.RemoveAll(i => lie.Overlaps(new Rect(i.pos - i.size * .5f, i.size)));
                            items.Add(new RoofItemData { tex = sign, lit = "", pos = over, size = size });
                        }
                    }
                    v.House = Copy(b, plot.Storeys, plot.Roof, new Color(1, .98f, .94f), f => f.tex == old ? (plot.Facade, lit) : (f.tex, f.lit), true, items.ToArray());
                    v.House.facade = plot.Facade.Substring(8);
                    v.House.name = v.House.label = plot.Becomes;
                    return v;
                }
            }

            // an open lot: a hoarding all round, a gap in it at the old door
            v.Open = true;
            const float gap = 30f, e = 4f;
            float gate = Mathf.Clamp(door, gap + 24f, w - gap - 24f);
            v.Outside = At(gate, -22f);
            v.Gate = At(gate, 26f);
            v.Hoarding.Add((At(e, e), At(gate - gap, e)));
            v.Hoarding.Add((At(gate + gap, e), At(w - e, e)));
            v.Hoarding.Add((At(e, e), At(e, deep - e)));
            v.Hoarding.Add((At(w - e, e), At(w - e, deep - e)));
            v.Hoarding.Add((At(e, deep - e), At(w - e, deep - e)));
            // the yard is the side of the gate with more room to it
            bool right = gate < w * .5f;
            float U(float t) => right ? Mathf.Lerp(gate + 8f, w - 46f, t) : Mathf.Lerp(gate - 8f, 46f, t);
            float turn = south ? 0 : Mathf.PI;
            void Put(string kind, float u, float d, float rot = 0, float sx = 0, float sy = 0, bool light = false) =>
                v.Pieces.Add(new Piece { Kind = "props/" + kind, At = At(u, d), Rot = rot + turn, Solid = new Vector2(sx, sy), Light = light });
            bool shallow = deep < 130f;
            if (stage == Properties.Rubble)
            {
                float k = shallow ? .56f : .62f;
                Put("rubble", U(.55f), deep * k, .1f, shallow ? 84 : 94, shallow ? 40 : 62);
                if (!shallow)
                {
                    Put("rubble", Mathf.Clamp(gate + (right ? -20f : 20f), 66f, w - 66f), deep - 56f, 2.9f, 92, 58);
                    Put("rubble_small", U(.95f), deep * .32f, .7f, 44, 32);
                    Put("rubble_small", U(.2f), deep * .44f, 1.9f);
                    Put("timber_pile", U(.75f), deep - 34f, 0, 98, 36);
                }
                else Put("rubble_small", w - U(.9f), deep * .5f, 1.2f, 40, 30);
                Put("wheelbarrow", U(.28f), 40f, .5f);
                Put("brazier", U(.02f) + (right ? 34f : -34f), 34f, 0, 14, 14, true);
                v.Yard = At(U(.3f), Mathf.Min(62f, deep * .5f));
                v.Pit = v.Mixer = v.Yard;
                v.Corner = At(gate, Mathf.Min(70f, deep * .55f));
                return v;
            }
            float bottom = deep;
            if (!shallow)
            {
                bottom = Mathf.Max(128f, deep * .56f);
                var up = new Rect(r.x + 12f, south ? r.yMin + 10f : r.yMin + bottom, w - 24f, deep - bottom - 10f);
                int storeys = progress < .45f ? 1 : progress < .8f || plot.Storeys < 3 ? Mathf.Min(2, plot.Storeys) : 3;
                Vector2 a = new(up.xMin, up.yMin), c = new(up.xMax, up.yMax), q = new(up.xMax, up.yMin), z = new(up.xMin, up.yMax);
                FaceData Face(Vector2 p1, Vector2 p2, Vector2 n) => new() { a = p1, b = p2, n = n, tex = "facades/unfinished", lit = "", escapes = Array.Empty<float>() };
                // wound the way the city's own faces are (left to right as one looks at them)
                v.Shell = new BuildingData
                {
                    rect = up, storeys = storeys, facade = "unfinished", roof = "roofs/joists", tint = Color.white, front = b.front, items = Array.Empty<RoofItemData>(), doorways = Array.Empty<DoorwayData>(),
                    faces = new[] { Face(c, z, Vector2.up), Face(a, q, Vector2.down), Face(q, c, Vector2.right), Face(z, a, Vector2.left) }
                };
                Put("scaffold", Mathf.Clamp(gate, 80f, w - 80f), bottom - 14f, 0, 120, 14);
            }
            float mid = shallow ? deep * .5f : bottom * .5f;
            v.Pit = At(U(.42f), shallow ? deep * .56f : bottom * .58f);
            v.Mixer = At(U(.98f), shallow ? deep * .5f : bottom * .5f);
            v.Pieces.Add(new Piece { Kind = "props/cement_form", At = v.Pit, Rot = 0, Solid = new Vector2(74, 40) });
            v.Pieces.Add(new Piece { Kind = "props/cement_mixer", At = v.Mixer, Rot = right ? 0 : Mathf.PI, Solid = new Vector2(48, 30) });
            Put("brazier", U(.12f) + (right ? 26f : -26f), 30f, 0, 14, 14, true);
            if (!shallow)
            {
                Put("sand_pile", U(1f), 36f, 0, 44, 34);
                Put("brick_stack", U(.5f), 30f, 0, 42, 24);
                Put("wheelbarrow", U(.72f), mid + 14f, 2.3f);
                float other = right ? gate - 66f : gate + 66f;
                if (other > 56f && other < w - 56f) { Put("steel_beams", other, 44f, Mathf.PI * .5f, 24, 100); }
                else Put("lantern", right ? 16f : w - 16f, 20f);
            }
            v.Yard = At(U(.2f), mid);
            v.Corner = At(U(.72f), shallow ? deep * .82f : bottom * .82f);
            return v;
        }

        /// <summary>The place nearest to this one where a man can stand: clear of the walls, of what lies about, and of whoever has a place already; null on a lot with no room left.</summary>
        public Vector2? Stand(Vector2 want, IEnumerable<Vector2> taken = null)
        {
            bool Free(Vector2 q, float room)
            {
                if (!Map.Grow(Rect, -12f - room * .5f).Contains(q) || Shell != null && Map.Grow(Shell.rect, 4f + room).Contains(q)) return false;
                foreach (var p in Pieces)
                {
                    Vector2 half = (p.Solid != Vector2.zero ? Vector2.Max(p.Solid, Art.Size(p.Kind)) : Art.Size(p.Kind) * .6f) * .5f, d = q - p.At;
                    float c = Mathf.Cos(p.Rot), s = Mathf.Sin(p.Rot);
                    if (Mathf.Abs(d.x * c + d.y * s) < half.x + room && Mathf.Abs(d.y * c - d.x * s) < half.y + room) return false;
                }
                return taken == null || taken.All(t => (t - q).sqrMagnitude > 22f * 22f);
            }
            // with elbow room, or on a small lot with less
            foreach (float room in new[] { 8f, 3f })
                for (float far = 0; far < 180f; far += 5f)
                    for (int k = 0; k < (far == 0 ? 1 : 24); k++)
                    {
                        Vector2 q = want + MapMath.FromAngle(k * Mathf.PI / 12f) * far;
                        if (Free(q, room)) return q;
                    }
            return null;
        }

        static string SignOf(string id) => id switch
        {
            "riverside/32" => "signs/pruitt_arms", "halloran/24" => "signs/halloran_billiards", "yards/13" => "signs/foundry_garage", "market/31" => "signs/canal_cold", "terrace/8" => "signs/oak_apartments", "riverside/37" => "signs/pruitt_motors", _ => ""
        };

        static RoofItemData Same(RoofItemData i) => new() { tex = i.tex, lit = i.lit, pos = i.pos, size = i.size, rot = i.rot, lift = i.lift };

        static BuildingData Copy(BuildingData b, int storeys, string roof, Color tint, Func<FaceData, (string tex, string lit)> face, bool lit, RoofItemData[] items) => new()
        {
            rect = b.rect, storeys = storeys, facade = b.facade, name = b.name, label = b.label, roof = roof, tint = tint, front = b.front, parapet = b.parapet, window_t = b.window_t, items = items,
            faces = b.faces.Select(f => { var (t, l) = face(f); return new FaceData { a = f.a, b = f.b, n = f.n, u0 = f.u0, tex = t, lit = l, escapes = lit ? Array.Empty<float>() : f.escapes }; }).ToArray(),
            doorways = b.doorways.Select(d => new DoorwayData { a = d.a, b = d.b, n = d.n, lit = lit }).ToArray()
        };

        /// <summary>What this adds to the street's drawing; a whole house on it is drawn by the CityView like any other.</summary>
        internal void Draw(MeshBatch batch)
        {
            if (House != null) { CityView.Shade(batch, House.rect, House.storeys); return; }
            var c = new[] { new Vector2(Rect.xMin, Rect.yMin), new Vector2(Rect.xMax, Rect.yMin), new Vector2(Rect.xMax, Rect.yMax), new Vector2(Rect.xMin, Rect.yMax) };
            batch.Quad(new Look("city/lot", Lit.Street), Z.Order(Z.Detail, 5), c, new float[4], Array.ConvertAll(c, q => q / 256f), new[] { new Color(.92f, .88f, .84f) });
            if (Shell != null) { CityView.Shade(batch, Shell.rect, Shell.storeys); CityView.Block(batch, Shell); }
            foreach (var (a, b) in Hoarding) CityView.Fence(batch, new CityView.FencePiece { A = a, B = b, Kind = "boards" });
            foreach (var p in Pieces)
            {
                Vector2 size = Art.Size(p.Kind);
                if (p.Solid != Vector2.zero) CityView.Blot(batch, p.At, p.Solid, p.Rot);
                batch.Sprite(new Look(p.Kind, Lit.Street), Z.Order(Z.Prop), p.At, size, p.Rot, 0, Color.white);
                if (p.Light) batch.Sprite(new Look("fx/glow", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.Raised, -1), p.At, Vector2.one * 40f, 0, 0, new Color(1, .55f, .22f, .8f));
            }
        }

        /// <summary>What one walks into there.</summary>
        internal Transform Solids(Transform parent)
        {
            var t = new GameObject("Lot").transform;
            t.SetParent(parent, false);
            if (!Open) return t;
            foreach (var (a, b) in Hoarding) CityView.Box(t, (a + b) * .5f, new Vector2((b - a).magnitude, 8f), MapMath.Angle(b - a));
            if (Shell != null) CityView.Box(t, Shell.rect.center, Shell.rect.size);
            foreach (var p in Pieces) if (p.Solid != Vector2.zero) CityView.Box(t, p.At, p.Solid, p.Rot);
            return t;
        }
    }
}
