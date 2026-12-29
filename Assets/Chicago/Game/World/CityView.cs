using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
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
        /// <summary>U008: which street lamp this is (-1 for any other light): a broken one gives none.</summary>
        public int Lamp = -1;
    }

    /// <summary>
    /// The city as drawn and as solid: ground, buildings leaning away from the camera, street furniture, lamps and
    /// shadows. What is solid is all there, all the time. What is drawn stands in cells of 1024 px which are put together
    /// on other threads before Danny gets near, uploaded a little every frame, and dropped when he has left them behind.
    /// Holds no rules.
    /// </summary>
    public class CityView
    {
        public const float LampHeight = 72f, FenceHeight = 32f;
        const float CellSize = 1024f, Big = 1400f, Behind = 1500f;
        /// <summary>How far ahead the street is made, and how many seconds of driving more: further on the wide streets, where cars go faster.</summary>
        const float Ahead = 750f;
        static float Lead => Widening.On ? 2.3f : 1.7f;
        const int AtOnce = 3;

        internal struct Corner3 { public int Layer, A, B, C; }
        internal struct FencePiece { public Vector2 A, B; public string Kind; public float U; }
        public struct Stack { public Vector2 Pos; public float Height, Size, Rate; }

        /// <summary>One piece of the city's scenery: what belongs to it, and the objects while it stands.</summary>
        public class Cell
        {
            public Rect Reach;
            internal bool Any;
            internal readonly List<int> Buildings = new(), Props = new(), LampPosts = new(), AlleyLamps = new(), Decals = new(), Grime = new(), Shadow = new(), Feet = new(), Cover = new();
            internal readonly List<Corner3> Ground = new();
            internal readonly List<FencePiece> Fences = new();
            internal readonly List<Vector2> Corners = new();
            internal Task<MeshBatch> Work;
            internal Transform Root;
            internal readonly List<MeshRenderer> Fog = new();
            /// <summary>Standing, every piece of it.</summary>
            public bool Ready { get; internal set; }
            public readonly List<LightSource> Lights = new();
            public readonly List<Vector2> Lamps = new(), Vents = new();
            public readonly List<Stack> Smoke = new();
            internal bool Started => Work != null || Ready;

            internal void Holds(Rect r)
            {
                Reach = Any ? Rect.MinMaxRect(Mathf.Min(Reach.xMin, r.xMin), Mathf.Min(Reach.yMin, r.yMin), Mathf.Max(Reach.xMax, r.xMax), Mathf.Max(Reach.yMax, r.yMax)) : r;
                Any = true;
            }
        }

        public readonly City City;
        public readonly DistrictData Data;
        /// <summary>The scenery that stands now.</summary>
        public readonly List<Cell> Standing = new();
        /// <summary>The solid block of every building; a room one can walk into takes its place.</summary>
        public readonly Collider2D[] Footprints;
        /// <summary>U008: street lamps put out (their glass gone) and props taken off the street (a hydrant knocked off its stand), by index, until mended.</summary>
        public readonly bool[] Dark, Gone;
        /// <summary>U015: what stands on a lot in place of the house the data has there, by building; null while nothing has changed.</summary>
        public readonly LotView[] Lots;
        readonly Dictionary<int, int> lotShadow = new();   // the shadows (by first corner) that go with a house that may go
        readonly Dictionary<int, List<Stack>> lotSmoke = new();
        readonly List<(Cell cell, Task<MeshBatch> work, Transform staging)> redo = new();
        readonly Transform root, solids;
        public Transform Root => root;
        readonly Cell[] cells;
        readonly int cols;
        readonly Cell always = new();   // the few pieces too large for a cell
        readonly Stopwatch watch = new();
        bool foggy;
        Vector2? seenLast;
        /// <summary>The view has leapt across the city since somebody last asked.</summary>
        public bool Jumped;
        StreetData cornerOne, cornerTwo;
        string corner;

        /// <summary>How the streaming does, for the benchmark: cells built, cells that came into sight unfinished, and the dearest frame.</summary>
        public int Made, Late;
        public double WorstMs, TotalMs;

        public CityView(City city, Transform parent)
        {
            City = city;
            var data = Data = city.All;
            root = new GameObject("City").transform;
            root.SetParent(parent, false);
            solids = new GameObject("Solids").transform;
            solids.SetParent(root, false);
            solids.gameObject.layer = PhysicsLayers.World;
            cols = Mathf.CeilToInt(data.bounds.width / CellSize);
            cells = new Cell[cols * Mathf.CeilToInt(data.bounds.height / CellSize)];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Cell();
            Sort();
            Footprints = new Collider2D[data.buildings.Length];
            Lots = new LotView[data.buildings.Length];
            Dark = new bool[data.lamps.Length];
            Gone = new bool[data.props.Length];
            Solids();
            Stand(always);
        }

        // ------------------------------------------------------------------ cells

        Cell At(Vector2 p)
        {
            int x = Mathf.Clamp((int)((p.x - Data.bounds.xMin) / CellSize), 0, cols - 1), y = Mathf.Clamp((int)((p.y - Data.bounds.yMin) / CellSize), 0, cells.Length / cols - 1);
            return cells[y * cols + x];
        }

        static Rect Round(Vector2 p, float r) => new(p.x - r, p.y - r, 2 * r, 2 * r);

        Cell Put(Rect r, Vector2 at)
        {
            var c = Mathf.Max(r.width, r.height) > Big ? always : At(at);
            c.Holds(r);
            return c;
        }

        /// <summary>Every piece of scenery to the cell it stands in.</summary>
        void Sort()
        {
            for (int k = 0; k < Data.ground.Length; k++)
            {
                var g = Data.ground[k];
                int n = g.i?.Length ?? g.v.Length / 2;
                for (int t = 0; t < n; t += 3)
                {
                    int a = g.i?[t] ?? t, b = g.i?[t + 1] ?? t + 1, c = g.i?[t + 2] ?? t + 2;
                    Put(Box(g.v, a, b, c), new Vector2(g.v[a * 2], g.v[a * 2 + 1])).Ground.Add(new Corner3 { Layer = k, A = a, B = b, C = c });
                }
            }
            Mesh(Data.shadow_mesh.v, c => c.Shadow);
            Mesh(Data.fog_feet.v, c => c.Feet);
            Mesh(Data.fog_cover, c => c.Cover);
            void Mesh(float[] v, System.Func<Cell, List<int>> list)
            {
                for (int t = 0; t < v.Length / 2; t += 3) list(Put(Box(v, t, t + 1, t + 2), new Vector2(v[t * 2], v[t * 2 + 1]))).Add(t);
            }
            for (int i = 0; i < Data.buildings.Length; i++) Put(Map.Grow(Data.buildings[i].rect, 30f), Data.buildings[i].rect.center).Buildings.Add(i);
            for (int i = 0; i < Data.props.Length; i++) Put(Round(Data.props[i].pos, Data.props[i].Size.magnitude * .5f + 24f), Data.props[i].pos).Props.Add(i);
            for (int i = 0; i < Data.decals.Length; i++) Put(Round(Data.decals[i].pos, Art.Size(Data.decals[i].kind).magnitude * .5f * Data.decals[i].scale), Data.decals[i].pos).Decals.Add(i);
            for (int i = 0; i < Data.grime.Length; i++) Put(Round(Data.grime[i].pos, 20f), Data.grime[i].pos).Grime.Add(i);
            for (int i = 0; i < Data.lamps.Length; i++)
            {
                Vector2 p = Data.lamps[i];
                var c = Put(Round(p, 230f), p);
                c.LampPosts.Add(i);
                c.Lamps.Add(p);
                c.Lights.Add(new LightSource { Pos = p, Color = new Color(1, .79f, .5f), Energy = City.Districts[City.LampOf[i]].lamp_energy, Radius = 215f, Lamp = i });
            }
            for (int i = 0; i < Data.alley_lamps.Length; i++)
            {
                Vector2 p = Data.alley_lamps[i];
                var c = Put(Round(p, 160f), p);
                c.AlleyLamps.Add(i);
                c.Lights.Add(new LightSource { Pos = p, Color = new Color(1, .88f, .68f), Energy = 1f, Radius = 150f });
            }
            foreach (var p in Data.props)
                if (p.light != null) At(p.pos).Lights.Add(new LightSource { Pos = p.pos, Color = p.light.Value, Energy = .9f, Radius = 110f });
            foreach (var p in Data.steam_vents) At(p).Vents.Add(p);
            foreach (var s in Data.smoke) At(s.pos).Smoke.Add(new Stack { Pos = s.pos, Height = s.height, Size = 1.5f, Rate = 2f });
            var smoking = new int[City.Districts.Length];
            for (int i = 0; i < Data.buildings.Length; i++)
                foreach (var item in Data.buildings[i].items)
                    if (item.tex == "roof/chimney" && smoking[City.BuildingOf[i]] < 14 && (int)(item.pos.x * 7f + item.pos.y) % 4 == 0)
                    {
                        smoking[City.BuildingOf[i]]++;
                        At(Data.buildings[i].rect.center).Smoke.Add(new Stack { Pos = item.pos, Height = Data.buildings[i].storeys * Map.Storey + 22f, Size = 1f, Rate = 1.17f });
                    }
            foreach (var b in Data.blocks) foreach (var p in Points(b)) if (InPlay(p)) At(p).Corners.Add(p);
            foreach (var f in Data.fences)
            {
                float length = (f.B - f.A).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(length / 512f));
                for (int k = 0; k < n; k++)
                {
                    Vector2 a = Vector2.Lerp(f.A, f.B, k / (float)n), b = Vector2.Lerp(f.A, f.B, (k + 1f) / n);
                    Put(Map.Grow(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)), 10f), (a + b) * .5f)
                        .Fences.Add(new FencePiece { A = a, B = b, Kind = f.Kind, U = length * k / n });
                }
            }
        }

        static Rect Box(float[] v, int a, int b, int c) => Rect.MinMaxRect(
            Mathf.Min(v[a * 2], Mathf.Min(v[b * 2], v[c * 2])), Mathf.Min(v[a * 2 + 1], Mathf.Min(v[b * 2 + 1], v[c * 2 + 1])),
            Mathf.Max(v[a * 2], Mathf.Max(v[b * 2], v[c * 2])), Mathf.Max(v[a * 2 + 1], Mathf.Max(v[b * 2 + 1], v[c * 2 + 1])));

        /// <summary>A cell's whole scenery as numbers. Runs on any thread.</summary>
        MeshBatch Describe(Cell c)
        {
            var batch = new MeshBatch();
            Ground(batch, c);
            foreach (int i in c.Buildings)
            {
                var lot = Lots[i];
                batch.Host = lot is { Open: true } ? 0 : i + 1;
                if (lot != null) lot.Draw(batch);
                if (lot == null || lot.House != null) Building(batch, lot?.House ?? Data.buildings[i]);
            }
            batch.Host = 0;
            Props(batch, c);
            Lamps(batch, c);
            Fences(batch, c);
            Shadows(batch, c);
            foreach (int t in c.Feet) batch.Triangle(new Look(null, Lit.Unlit, own: "feet"), Z.Order(Z.Steam + 1), Data.fog_feet.v, null, t, t + 1, t + 2, White, Data.fog_feet.a);
            foreach (int t in c.Cover) batch.Triangle(new Look(null, Lit.Unlit, own: "fog"), Z.Order(Z.Steam + 1, 1), Data.fog_cover, null, t, t + 1, t + 2, White);
            return batch;
        }

        void Upload(Cell c)
        {
            if (c.Root == null)
            {
                c.Root = new GameObject("Streets").transform;
                c.Root.SetParent(root, false);
            }
            var r = c.Work.Result.UploadOne(c.Root);
            if (r.sharedMaterial.name is not ("fog" or "feet")) return;
            c.Fog.Add(r);
            r.enabled = foggy;
        }

        void Finish(Cell c)
        {
            while (!c.Work.Result.Done) Upload(c);
            c.Work = null;
            c.Ready = true;
            Standing.Add(c);
            Made++;
        }

        void Stand(Cell c)
        {
            if (c.Ready) return;
            c.Work ??= Task.Run(() => Describe(c));
            Finish(c);
        }

        void Drop(Cell c)
        {
            MeshBatch.Destroy(c.Root);
            c.Root = null;
            c.Fog.Clear();
            c.Ready = false;
            Standing.Remove(c);
        }

        /// <summary>Danny is suddenly somewhere else: everything round him, now.</summary>
        public void Show(Rect view)
        {
            Rect near = Map.Grow(view, Ahead);
            foreach (var c in cells) if (c.Any && !c.Started && c.Reach.Overlaps(near)) { var cell = c; c.Work = Task.Run(() => Describe(cell)); }
            foreach (var c in cells) if (c.Any && c.Reach.Overlaps(near)) Stand(c);
        }

        /// <summary>Every frame: the streets ahead are got ready, those left behind are cleared away.</summary>
        public void Stream(Rect view, Vector2 velocity)
        {
            if (seenLast == null || (view.center - seenLast.Value).magnitude > 600f) { Show(view); Jumped = true; }
            seenLast = view.center;
            watch.Restart();
            Vector2 lead = velocity * Lead;
            Rect near = Map.Grow(view, Ahead), keep = Map.Grow(view, Behind);
            near = Rect.MinMaxRect(near.xMin + Mathf.Min(0, lead.x), near.yMin + Mathf.Min(0, lead.y), near.xMax + Mathf.Max(0, lead.x), near.yMax + Mathf.Max(0, lead.y));
            int working = 0;
            Cell next = null, finish = null, drop = null;
            float nextD = float.MaxValue, finishD = float.MaxValue;
            foreach (var c in cells)
            {
                if (!c.Any) continue;
                if (c.Ready)
                {
                    if (!c.Reach.Overlaps(keep) && !c.Reach.Overlaps(near)) drop = c;
                    continue;
                }
                if (c.Work != null && !c.Work.IsCompleted) working++;
                bool seen = c.Reach.Overlaps(view);
                if (seen) { Late++; Stand(c); continue; }   // never a hole in the street, whatever it costs
                if (c.Work == null && !c.Reach.Overlaps(near)) continue;
                float d = MapMath.Distance(c.Reach, view.center + lead * .5f);   // U002.5: what lies ahead of a moving car first
                if (c.Work == null) { if (d < nextD) { nextD = d; next = c; } }
                else if (c.Work.IsCompleted && d < finishD) { finishD = d; finish = c; }
            }
            if (next != null && working < AtOnce) next.Work = Task.Run(() => Describe(next));
            if (finish != null)
            {
                while (!finish.Work.Result.Done && watch.Elapsed.TotalMilliseconds < Budget) Upload(finish);
                if (finish.Work.Result.Done) Finish(finish);
            }
            else if (drop != null) Drop(drop);
            Redo();
            double ms = watch.Elapsed.TotalMilliseconds;
            WorstMs = System.Math.Max(WorstMs, ms);
            TotalMs += ms;
        }

        /// <summary>
        /// U008: something in the street has changed (a lamp put out or mended, a hydrant gone or back): the piece of the
        /// city it stands in is drawn again out of sight of the player, and swapped in whole when it is ready.
        /// </summary>
        public void Refresh(Vector2 at)
        {
            var c = At(at);
            if (!c.Ready) return;   // it will be drawn as it is when it next comes into sight
            int k = redo.FindIndex(r => r.cell == c);
            if (k >= 0) { if (redo[k].staging != null) MeshBatch.Destroy(redo[k].staging); redo.RemoveAt(k); }
            redo.Add((c, Task.Run(() => Describe(c)), null));
        }

        void Redo()
        {
            for (int i = redo.Count - 1; i >= 0; i--)
            {
                var (c, work, staging) = redo[i];
                if (!c.Ready) { if (staging != null) MeshBatch.Destroy(staging); redo.RemoveAt(i); continue; }
                if (!work.IsCompleted) continue;
                if (staging == null)
                {
                    staging = new GameObject("Streets").transform;
                    staging.SetParent(root, false);
                    staging.gameObject.SetActive(false);
                }
                var batch = work.Result;
                while (!batch.Done && watch.Elapsed.TotalMilliseconds < Budget * 2) batch.UploadOne(staging);
                if (!batch.Done) { redo[i] = (c, work, staging); continue; }
                MeshBatch.Destroy(c.Root);
                c.Root = staging;
                staging.gameObject.SetActive(true);
                c.Fog.Clear();
                foreach (var r in staging.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.sharedMaterial.name is "fog" or "feet") { c.Fog.Add(r); r.enabled = foggy; }
                redo.RemoveAt(i);
            }
        }

        /// <summary>The most of a frame that goes into new streets, in milliseconds.</summary>
        const double Budget = .7;

        public void SetFog(bool on)
        {
            if (on == foggy) return;
            foggy = on;
            foreach (var c in Standing) foreach (var r in c.Fog) r.enabled = on;
            foreach (var c in cells) if (c.Root != null && !c.Ready) foreach (var r in c.Fog) r.enabled = on;
        }

        // ------------------------------------------------------------------ ground

        static readonly Color White = Color.white;

        void Ground(MeshBatch batch, Cell cell)
        {
            foreach (var t in cell.Ground)
            {
                var g = Data.ground[t.Layer];
                batch.Triangle(new Look(g.tex, Lit.Street), Z.Order(g.z, g.sub), g.v, g.uv, t.A, t.B, t.C, g.color);
            }
            // the kerb is round, the road's layout is square: asphalt goes under the corners
            foreach (var p in cell.Corners)
            {
                var c = Points(Round(p, 20f));
                batch.Quad(new Look("city/asphalt", Lit.Street), Z.Order(Z.Ground - 1), c, new float[4], System.Array.ConvertAll(c, q => q / 256f), new[] { White });
            }
            foreach (int i in cell.Decals)
            {
                var d = Data.decals[i];
                Color c = d.kind == "decals/puddle" ? new Color(1, 1, 1, .85f) : White;
                batch.Sprite(new Look(d.kind, Lit.Street), Z.Order(Z.Decal), d.pos, Art.Size(d.kind) * d.scale, d.rot, 0, c);
            }
            var grime = new Look("decals/grime", Lit.Street);
            foreach (int i in cell.Grime)
            {
                var g = Data.grime[i];
                batch.Sprite(grime, Z.Order(Z.Decal + 1), g.pos, Vector2.one * 26f * g.scale, g.rot, 0, new Color(.95f, .93f, .9f), 0, new Rect(g.frame / 12f, 0, 1 / 12f, 1));
            }
        }

        // ------------------------------------------------------------------ buildings

        static void Building(MeshBatch batch, BuildingData b)
        {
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
                    batch.Quad(new Look(f.tex, Lit.Street, cull: true), wall, p, h, uv, new[] { lo, lo, hi, hi });
                    if (!string.IsNullOrEmpty(f.lit))
                        batch.Quad(new Look(f.lit, Lit.Unlit, Glow.Windows, true, true), wallGlow, p, h, uv, new[] { White }, b.window_t);
                }
                foreach (float t in f.escapes)
                {
                    Vector2 size = Art.Size("props/fire_escape"), at = Vector2.Lerp(f.a, f.b, t) + f.n * size.y * .5f;
                    for (int k = 1; k < b.storeys; k++)
                        batch.Sprite(new Look("props/fire_escape", Lit.Roof), roof, at, size, MapMath.Angle(-f.n) + Mathf.PI * .5f, k * Map.Storey + 2f, White);
                }
            }
            foreach (var d in b.doorways) Doorway(batch, wall + 8, wallGlow + 8, d, b.window_t);

            // the roof, the parapet's shadow on it, the parapet and what stands on top
            Rect r = b.rect;
            Color tint = b.tint * new Color(.95f, .95f, 1f);
            Color edge = new(.95f, .95f, 1f), dark = new(0, 0, .03f, .5f), clear = new(0, 0, .03f, 0);
            float[] top = { height, height, height, height };
            var c = Points(r);
            batch.Quad(new Look(b.roof, Lit.Roof), roof + 1, c, top, System.Array.ConvertAll(c, p => p / 256f), new[] { tint });
            if (b.parapet)
            {
                var s = Points(Map.Grow(r, -16f));
                var inner = Points(Map.Grow(r, -9f));
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    float u = (c[i] - c[j]).magnitude / 64f;
                    batch.Quad(new Look(null, Lit.Roof), roof + 2, new[] { c[i], c[j], s[j], s[i] }, top, null, new[] { dark, dark, clear, clear });
                    batch.Quad(new Look("roofs/parapet", Lit.Roof), roof + 3, new[] { c[i], c[j], inner[j], inner[i] }, top,
                        new[] { new Vector2(0, 0), new Vector2(u, 0), new Vector2(u, 1), new Vector2(0, 1) }, new[] { edge });
                }
            }
            foreach (var item in b.items)
            {
                batch.Sprite(new Look(item.tex, Lit.Roof), roof + 4, item.pos, item.size, item.rot, height + item.lift, edge);
                if (!string.IsNullOrEmpty(item.lit))
                    batch.Sprite(new Look(item.lit, Lit.Unlit, Glow.Windows, true), roof + 5, item.pos, item.size, item.rot, height + item.lift, White, b.window_t);
            }
        }

        static void Doorway(MeshBatch batch, int order, int glow, DoorwayData d, float moment)
        {
            const float tall = 31f;
            var wall = new Look(null, Lit.Street, cull: true);
            Vector2 wide = (d.b - d.a).normalized * 3f, a = d.a, b = d.b;
            Vector2[] P(Vector2 p, Vector2 q) => new[] { p, q, q, p };
            float[] H(float h) => new[] { 0, 0, h, h };
            batch.Quad(wall, order, P(a - wide, b + wide), H(tall + 3f), null, new[] { new Color(.3f, .2f, .13f) });
            batch.Quad(wall, order + 1, P(a, b), H(tall), null, new[] { d.lit ? new Color(.16f, .1f, .06f) : new Color(.34f, .22f, .13f) });
            if (!d.lit) return;
            Color warm = new(1, .72f, .4f, .75f), dim = new(1, .6f, .3f, .25f);
            batch.Quad(new Look(null, Lit.Unlit, Glow.Windows, true, true), glow, P(a, b), H(tall), null, new[] { warm, warm, dim, dim }, moment);
        }

        static Vector2[] Points(Rect r) => new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };

        // ------------------------------------------------------------------ street furniture and lamps

        static readonly HashSet<string> Shopfronts = new() { "brick_brown", "club", "garage" };

        void Props(MeshBatch batch, Cell cell)
        {
            var halo = new Look("fx/glow", Lit.Unlit, Glow.Lamps, true);
            foreach (int i in cell.Props)
            {
                if (Gone[i]) continue;   // U008: drawn by the street works while it is away
                var p = Data.props[i];
                bool raised = p.height > 0;
                batch.Host = raised ? Overhead : 0;
                if (p.kind == "props/rail_bridge" && p.size != null) { Bridge(batch, p); batch.Host = 0; continue; }
                if (p.kind == "props/el_deck")   // what it keeps from the sky
                    batch.Sprite(new Look(null, Lit.Unlit, own: "shadow"), Z.Order(Z.Shadow, 2), p.pos + ShadowDir * 12f, p.Size, 0, 0, new Color(0, 0, .02f, .42f));
                if (p.kind == "props/el_column") Column(batch, p);
                batch.Sprite(new Look(p.kind, p.kind is "props/el_deck" or "props/rail_bridge" ? Lit.Roof : Lit.Street), Z.Order(raised ? Z.Raised : Z.Prop), p.pos, p.Size, p.rot, p.height, White);
                if (raised && Art.Has(p.kind + "_lit"))
                    batch.Sprite(new Look(p.kind + "_lit", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.RaisedGlow), p.pos, p.Size, p.rot, p.height, White);
                batch.Host = 0;
                if (p.light == null) continue;
                batch.Sprite(halo, Z.Order(raised ? Z.RaisedGlow : Z.Raised, raised ? 0 : -1), p.pos, Vector2.one * 46f, 0, 0, p.light.Value);
            }
            foreach (int i in cell.Buildings)
            {
                var b = Lots[i] == null ? Data.buildings[i] : Lots[i].Open || Lots[i].Unlit ? null : Lots[i].House;
                if (b == null || !Shopfronts.Contains(b.facade) || b.front == Vector2.zero) continue;
                Vector2 along = MapMath.Orthogonal(b.front), size = b.rect.size;
                float length = Mathf.Abs(Vector2.Dot(along, size));
                Vector2 mid = b.rect.center + b.front * Mathf.Abs(Vector2.Dot(b.front, size)) * .5f;
                int n = Mathf.Max(1, (int)(length / 110f));
                for (int k = 0; k < n; k++)
                    batch.Sprite(halo, Z.Order(Z.LightPool), mid + along * (((k + .5f) / n - .5f) * length) + b.front * 15f,
                        new Vector2(length / n * 1.15f, 50f), MapMath.Angle(along), 0, new Color(1, .75f, .45f, b.facade == "club" ? .55f : .36f));
            }
        }

        /// <summary>Marks a piece that hangs over the street: the shader thins it where Danny is under it (LightField.Under).</summary>
        public const int Overhead = -1;

        /// <summary>An iron column from the street to the elevated's girder.</summary>
        void Column(MeshBatch batch, PropData p)
        {
            float top = 56f, r = p.Size.x * .2f;
            Color foot = new(.10f, .13f, .12f), head = new(.17f, .22f, .20f);
            var look = new Look(null, Lit.Street);
            foreach (var side in new[] { new Vector2(r, 0), new Vector2(0, r) })
                batch.Quad(look, Z.Order(Z.Wall), new[] { p.pos - side, p.pos + side, p.pos + side, p.pos - side }, new[] { 0, 0, top, top }, null, new[] { foot, foot, head, head });
        }

        /// <summary>The railway over Wharf Street: the embankment's own ballast and rails go on across it, between two plate girders.</summary>
        void Bridge(MeshBatch batch, PropData p)
        {
            Vector2 s = p.Size;
            var r = new Rect(p.pos - s * .5f, s);
            const float deep = 26f, girder = 13f;
            float h = p.height;
            var c = Points(r);
            int order = Z.Order(Z.Raised);
            batch.Quad(new Look("roofs/ballast", Lit.Roof), order, c, new[] { h, h, h, h }, System.Array.ConvertAll(c, q => q / 256f), new[] { new Color(.95f, .935f, .97f) });
            var steel = new Look("props/rail_bridge", Lit.Roof);
            Color light = new(1.05f, 1.1f, 1.08f), dark = new(.5f, .54f, .53f);
            float tiles = s.x / 272f;
            foreach (bool south in new[] { false, true })
            {
                float y = south ? r.yMax : r.yMin, inner = south ? y - girder : y + girder;
                // the girder's face, then its top flange
                Vector2[] uv = { new(0, 20 / 352f), new(tiles, 20 / 352f), new(tiles, 2 / 352f), new(0, 2 / 352f) };
                Strip(new Vector2(r.xMin, y), new Vector2(r.xMax, y), new Vector2(r.xMax, y), new Vector2(r.xMin, y), h - deep, h + 4f, dark, 1);
                Strip(new Vector2(r.xMin, inner), new Vector2(r.xMax, inner), new Vector2(r.xMax, y), new Vector2(r.xMin, y), h + 4f, h + 4f, light, 2);
                void Strip(Vector2 a, Vector2 b, Vector2 d, Vector2 e, float h0, float h1, Color tone, int sub)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(tiles));   // (the picture does not repeat: piece by piece)
                    for (int k = 0; k < n; k++)
                    {
                        float t0 = k / (float)n, t1 = (k + 1f) / n;
                        batch.Quad(steel, order + sub, new[] { Vector2.Lerp(a, b, t0), Vector2.Lerp(a, b, t1), Vector2.Lerp(e, d, t1), Vector2.Lerp(e, d, t0) },
                            new[] { h0, h0, h1, h1 }, new[] { new Vector2(0, uv[0].y), new Vector2(1, uv[0].y), new Vector2(1, uv[2].y), new Vector2(0, uv[2].y) }, new[] { tone });
                    }
                }
            }
            batch.Host = 0;
            batch.Sprite(new Look(null, Lit.Unlit, own: "shadow"), Z.Order(Z.Shadow, 2), p.pos, s, 0, 0, new Color(0, 0, .02f, .42f));
        }

        void Lamps(MeshBatch batch, Cell cell)
        {
            var glow = new Look("fx/glow", Lit.Unlit, Glow.Lamps, true);
            foreach (int i in cell.LampPosts)
            {
                Vector2 p = Data.lamps[i];
                batch.Sprite(new Look("props/lamp_base", Lit.Street), Z.Order(Z.Prop), p, Art.Size("props/lamp_base"), 0, 0, White);
                if (Dark[i])
                {
                    // U008: the glass smashed, the lamp dark until the repair crew comes
                    bool broken = Art.Has("props/lamp_head_broken");
                    batch.Sprite(new Look(broken ? "props/lamp_head_broken" : "props/lamp_head", Lit.Street), Z.Order(Z.Raised), p, Art.Size("props/lamp_head"), 0, LampHeight, broken ? White : new Color(.45f, .43f, .42f));
                    continue;
                }
                batch.Sprite(new Look("props/lamp_head", Lit.Street), Z.Order(Z.Raised), p, Art.Size("props/lamp_head"), 0, LampHeight, White);
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), p, Vector2.one * 84f, 0, LampHeight + 1f, new Color(1, .85f, .6f, .6f));
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), p, Vector2.one * 26f, 0, LampHeight + 2f, new Color(1, .95f, .8f));
            }
            foreach (int i in cell.AlleyLamps)
                batch.Sprite(glow, Z.Order(Z.RaisedGlow), Data.alley_lamps[i], Vector2.one * 34f, 0, 46f, new Color(1, .92f, .75f, .9f));
        }

        // ------------------------------------------------------------------ fences

        /// <summary>Boards, chain-link or iron railings: the upright faces lean like the walls, the rail and the posts lie on top.</summary>
        void Fences(MeshBatch batch, Cell cell)
        {
            foreach (var f in cell.Fences) Fence(batch, f);
        }

        internal static void Fence(MeshBatch batch, FencePiece f)
        {
            {
                Vector2 a = f.A, b = f.B, along = (b - a).normalized, side = MapMath.Orthogonal(along);
                float length = (b - a).magnitude, u0 = f.U / 64f, u1 = (f.U + length) / 64f;
                Color foot = new(.78f, .78f, .8f), top = new(1.12f, 1.1f, 1.08f);
                batch.Quad(new Look("fences/" + f.Kind, Lit.Street), Z.Order(Z.Wall), new[] { a, b, b, a }, new[] { 0, 0, FenceHeight, FenceHeight },
                    new Vector2[] { new(u0, 1), new(u1, 1), new(u1, 0), new(u0, 0) }, new[] { foot, foot, top, top });
                int order = Z.Order(Z.Prop + 1);
                void Line(float width, Color c, int sub, float off = 0) =>
                    batch.Sprite(new Look(null, Lit.Street), order + sub, (a + b) * .5f + side * off, new Vector2(length, width), MapMath.Angle(along), 0, c);
                void Posts(float every, float half, Color c, bool edged)
                {
                    for (float t = Mathf.Ceil(f.U / every) * every - f.U; t <= length + .5f; t += every)
                    {
                        if (edged) batch.Sprite(new Look(null, Lit.Street), order + 3, a + along * t, Vector2.one * (half * 2f + 1f), 0, 0, new Color(.08f, .06f, .05f));
                        batch.Sprite(new Look(null, Lit.Street), order + 4, a + along * t, Vector2.one * (half * 2f - (edged ? 1f : 0)), 0, 0, c);
                    }
                }
                switch (f.Kind)
                {
                    case "chain":
                        Line(9f, new Color(.05f, .05f, .06f, .8f), 0);
                        Line(5f, new Color(.62f, .66f, .68f, .6f), 1);
                        Line(2f, new Color(.86f, .89f, .9f), 2);
                        Posts(48f, 3.4f, new Color(.9f, .92f, .94f), false);
                        break;
                    case "iron":
                        Line(6f, new Color(.04f, .04f, .05f, .85f), 0);
                        Line(2.2f, new Color(.32f, .34f, .38f), 1);
                        Posts(64f, 4f, new Color(.66f, .64f, .6f), true);
                        break;
                    default:
                        Line(14f, new Color(.05f, .035f, .025f, .9f), 0);
                        Line(7f, new Color(.42f, .32f, .22f), 1);
                        Line(1.8f, new Color(.86f, .72f, .52f), 2, -3f);
                        Posts(32f, 5f, new Color(.6f, .47f, .33f), true);
                        break;
                }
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
            for (int i = 0; i < Data.buildings.Length; i++) Footprints[i] = Box(solids, Data.buildings[i].rect.center, Data.buildings[i].rect.size);
            foreach (var p in Data.props)
                if (p.box != null) Box(solids, p.pos, p.box.Value, p.rot);
                else if (p.radius > 0) Circle(solids, p.pos, p.radius.Value);
            foreach (var p in Data.lamps) Circle(solids, p, 5f);
            foreach (var q in Data.quays) Box(solids, (q[0] + q[1]) * .5f, new Vector2((q[1] - q[0]).magnitude, 6f), MapMath.Angle(q[1] - q[0]));
            foreach (var f in Data.fences) Box(solids, (f.A + f.B) * .5f, new Vector2((f.B - f.A).magnitude, 8f), MapMath.Angle(f.B - f.A));
            foreach (var d in City.Districts)
            {
                Rect r = d.play_area;
                Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(0, -1));
                Edge(new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(0, 1));
                Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(-1, 0));
                Edge(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(1, 0));
            }
        }

        /// <summary>The end of the city: a wall along the edge of a district, open wherever another district goes on.</summary>
        void Edge(Vector2 a, Vector2 b, Vector2 away)
        {
            float length = (b - a).magnitude, from = -1;
            Vector2 along = (b - a) / length;
            const float step = 10f;
            for (float t = 0; t <= length + step; t += step)
            {
                bool open = t > length || InPlay(a + along * t + away * 20f);
                if (!open && from < 0) from = t;
                if (!open || from < 0) continue;
                float to = Mathf.Min(t, length);
                Vector2 mid = a + along * ((from + to) * .5f) + away * 20f;
                Box(solids, mid, new Vector2(Mathf.Abs(along.x) * (to - from) + Mathf.Abs(away.x) * 40f, Mathf.Abs(along.y) * (to - from) + Mathf.Abs(away.y) * 40f));
                from = -1;
            }
        }

        bool InPlay(Vector2 p)
        {
            foreach (var d in City.Districts) if (d.play_area.Contains(p)) return true;
            return false;
        }

        // ------------------------------------------------------------------ shadows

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

        static readonly Look Plain = new(null, Lit.Unlit, own: "shadow"), Blob = new("soft_shadow", Lit.Unlit, own: "shadow");

        /// <summary>How dark everything's shadow is now.</summary>
        public static void SetShade(float alpha)
        {
            Art.World(Plain).SetColor(ColorId, new Color(1, 1, 1, alpha));
            Art.World(Blob).SetColor(ColorId, new Color(1, 1, 1, alpha));
        }
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Shadows(MeshBatch batch, Cell cell)
        {
            foreach (int t in cell.Shadow) if (!lotShadow.TryGetValue(t, out int lot) || Lots[lot] == null) batch.Triangle(Plain, Z.Order(Z.Shadow), Data.shadow_mesh.v, null, t, t + 1, t + 2, new Color(0, 0, .02f), Data.shadow_mesh.a);
            foreach (int i in cell.Props)
            {
                var p = Data.props[i];
                Vector2 size = p.box ?? Vector2.one * ((p.radius ?? 0) * 2f);
                if (size == Vector2.zero || p.height > 0) continue;
                batch.Sprite(Blob, Z.Order(Z.Shadow, 1), p.pos + ShadowDir * (Mathf.Min(size.x, size.y) * .3f + 3f), size * 1.2f + new Vector2(6, 6),
                    p.rot, 0, new Color(1, 1, 1, .75f * UnderLamp(p.pos)));
            }
        }

        // ------------------------------------------------------------------ U015: lots whose house comes and goes

        /// <summary>Before the first street is drawn: these houses may change, so their shadows and chimneys are kept apart from the rest.</summary>
        public void Reserve(IEnumerable<int> buildings)
        {
            var v = Data.shadow_mesh.v;
            foreach (int i in buildings)
            {
                Rect r = Data.buildings[i].rect;
                bool On(int k, out int side)
                {
                    float x = v[k * 2], y = v[k * 2 + 1];
                    side = (Mathf.Abs(x - r.xMin) < .8f ? 1 : 0) | (Mathf.Abs(x - r.xMax) < .8f ? 2 : 0) | (Mathf.Abs(y - r.yMin) < .8f ? 4 : 0) | (Mathf.Abs(y - r.yMax) < .8f ? 8 : 0);
                    return side != 0 && x > r.xMin - .8f && x < r.xMax + .8f && y > r.yMin - .8f && y < r.yMax + .8f;
                }
                for (int t = 0; t + 5 < v.Length / 2; t += 3)
                {
                    // each edge of a house throws pieces of four corners: two triangles, the first beginning along the wall
                    if (!On(t, out int a) || !On(t + 1, out int b) || (a & b) == 0) continue;
                    var mid = new Vector2((v[t * 2] + v[t * 2 + 2] + v[t * 2 + 4]) / 3f, (v[t * 2 + 1] + v[t * 2 + 3] + v[t * 2 + 5]) / 3f);
                    if (r.Contains(mid)) continue;   // a neighbour's, falling on this lot
                    lotShadow[t] = i;
                    if (Mathf.Abs(v[t * 2] - v[t * 2 + 6]) < .1f && Mathf.Abs(v[t * 2 + 1] - v[t * 2 + 7]) < .1f) lotShadow[t + 3] = i;
                }
                var c = At(r.center);
                lotSmoke[i] = c.Smoke.FindAll(s => r.Contains(s.Pos));
            }
        }

        /// <summary>Something else stands on a lot from now on (null: its house again). Out of the player's sight, please.</summary>
        public void Change(int building, LotView view)
        {
            Lots[building] = view;
            Rect r = Data.buildings[building].rect;
            if (lotSmoke.TryGetValue(building, out var smoke) && smoke.Count > 0)
            {
                var c = At(r.center);
                c.Smoke.RemoveAll(smoke.Contains);
                if (view == null) c.Smoke.AddRange(smoke);
            }
            var done = new HashSet<Cell>();
            foreach (var p in new[] { r.center, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) })
                if (done.Add(At(p)))
                {
                    var c = At(p);
                    // what is being drawn now, or lies drawn and unshown, is of the old house
                    if (!c.Ready && c.Work != null) { c.Work = null; if (c.Root != null) { MeshBatch.Destroy(c.Root); c.Root = null; } c.Fog.Clear(); }
                    Refresh(p);
                }
        }

        /// <summary>The ground shadow of a block of so many storeys: a dark hem all round it, and the long side away from the moon.</summary>
        internal static void Shade(MeshBatch batch, Rect r, float storeys)
        {
            int order = Z.Order(Z.Shadow);
            Color near = new(0, 0, .02f, .55f), cast = new(0, 0, .02f, .42f), none = new(0, 0, .02f, 0);
            Vector2[] c = Points(r), o = Points(Map.Grow(r, 18f));
            var flat = new float[4];
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; batch.Quad(Plain, order, new[] { c[i], c[j], o[j], o[i] }, flat, null, new[] { near, near, none, none }); }
            Vector2 off = ShadowDir * (16.8f * storeys);
            batch.Quad(Plain, order, new[] { c[1], c[2], c[2] + off, c[1] + off }, flat, null, new[] { cast, cast, none, none });
            batch.Quad(Plain, order, new[] { c[2], c[3], c[3] + off, c[2] + off }, flat, null, new[] { cast, cast, none, none });
        }

        internal static void Block(MeshBatch batch, BuildingData b) => Building(batch, b);
        internal static void Blot(MeshBatch batch, Vector2 at, Vector2 size, float rot) =>
            batch.Sprite(Blob, Z.Order(Z.Shadow, 1), at + ShadowDir * (Mathf.Min(size.x, size.y) * .3f + 3f), size * 1.2f + new Vector2(6, 6), rot, 0, new Color(1, 1, 1, .7f));

        // ------------------------------------------------------------------ places

        public bool IsOpenGround(Vector2 p, float radius)
        {
            if (!InPlay(p)) return false;
            foreach (var w in Data.water) if (Map.Grow(w, radius).Contains(p)) return false;
            foreach (var b in Data.buildings) if (Map.Grow(b.rect, radius).Contains(p)) return false;
            return true;
        }

        /// <summary>Does something that hangs over the street hide this point, as the camera sees it now?</summary>
        public bool Covered(Vector2 p, CityCamera camera, float margin)
        {
            overhead ??= System.Array.FindAll(Data.props, x => x.Overhead);
            foreach (var x in overhead)
            {
                Vector2 d = x.pos - p, size = x.Size;
                float reach = size.x + size.y + 60f;
                if (Mathf.Abs(d.x) > reach || Mathf.Abs(d.y) > reach) continue;
                Vector2 q = MapMath.Rotate(p - camera.Project(x.pos, x.height), -x.rot);
                if (Mathf.Abs(q.x) < size.x * .5f + margin && Mathf.Abs(q.y) < size.y * .5f + margin) return true;
            }
            return false;
        }
        PropData[] overhead;

        public static string Short(string street) => street.Replace(" Street", " St").Replace(" Avenue", " Ave");

        /// <summary>The street, avenue or alley a point is on, for the HUD.</summary>
        public string PlaceName(Vector2 p)
        {
            foreach (var a in Data.alleys) if (a.rect.Contains(p)) return a.name;
            StreetData one = null, two = null;
            int across = 0;
            foreach (var s in Data.streets)
            {
                if (!s.rect.Contains(p) || (one != null && s.name == one.name)) continue;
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
            return best?.name ?? City.At(p).name;
        }
    }
}
