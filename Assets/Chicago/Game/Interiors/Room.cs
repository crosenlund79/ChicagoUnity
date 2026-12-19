using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// One room standing in its building on the street. Danny walks in through the door; the roof and walls above
    /// fade away and the room shows in its place. The walls, furniture and people are solid all the time.
    /// </summary>
    public class Room
    {
        public const float Wall = 8f;
        const float FadeTime = .3f, DoorReach = 40f;

        class Leaf { public Transform Node; public float Closed, Open, T; public Vector2 At; public bool Theirs; }

        /// <summary>U006: somebody on their rounds opened a door in sight or hearing.</summary>
        public static System.Action<Vector2> Opened = _ => { };

        static readonly HashSet<string> Seats = new() { "chair", "armchair", "barber_chair", "bench", "booth", "couch", "pew", "stool" };
        static readonly int ColorId = Shader.PropertyToID("_Color");

        public readonly InteriorData Data;
        /// <summary>The street door's record, for an ordinary building; null for the places with a name of their own.</summary>
        public readonly RoomRecord Record;
        public readonly Dictionary<string, Person> People = new();
        public bool Inside;
        /// <summary>Somebody has switched the lights off.</summary>
        public bool Dark;
        /// <summary>Solid and peopled: false for a storey Danny is not on.</summary>
        public bool Here { get; private set; } = true;
        public float Alpha { get; private set; } = -1f;
        public bool Built => step > Data.people.Length;
        readonly Transform root, solids;
        readonly List<MeshRenderer> own = new(), shell = new();
        readonly List<SpriteRenderer> sprites = new();
        readonly List<Leaf> leaves = new();
        readonly MaterialPropertyBlock block = new();
        readonly BuildingData building;
        readonly MaterialPropertyBlock shellBlock = new();
        float shellShown = -1f, time;
        int step;

        /// <param name="floor">Every room on this floor of the building: where they are it is not solid.</param>
        /// <param name="fills">The first of them: it sees to the rest of the floor.</param>
        public Room(InteriorData data, RoomRecord record, BuildingData building, List<Rect> floor, bool fills, Transform parent)
        {
            Data = data;
            Record = record;
            this.building = building;
            root = new GameObject("Room " + data.id).transform;
            root.SetParent(parent, false);
            solids = new GameObject("Solids").transform;
            solids.SetParent(root, false);
            foreach (var b in SolidBoxes(floor, fills)) CityView.Box(solids, b.center, b.size);
            foreach (var f in data.furniture)
                if (f.box != null) CityView.Box(solids, f.pos, f.box.Value, f.rot);
                else if (f.radius > 0) CityView.Circle(solids, f.pos, f.radius.Value);
        }

        /// <summary>Another piece of it made ready: the walls and furniture first, then the people one by one.</summary>
        public void BuildOn()
        {
            if (Built) return;
            if (step == 0) { Furnish(); Fade(0); Shell(0); }
            else if (step <= Data.people.Length)
            {
                var p = Data.people[step - 1];
                int seed = (Data.id + p.id).GetHashCode();
                var w = new Person(root, p.id, p.look, Appearances.Pick(p.look, p.id, seed), seed);
                foreach (var f in Data.furniture)
                    if (Seats.Contains(f.kind.Substring(f.kind.LastIndexOf('/') + 1)) && (f.pos - p.pos).magnitude < 10f) w.Seated = true;
                w.Indoors = true;
                w.Place(p.pos, p.facing);
                w.Alpha = Alpha;
                w.Solid = Here;
                w.Show(false);
                People[p.id] = w;
            }
            step++;
        }

        /// <summary>Danny is on this storey, or on another one of the same building.</summary>
        public void SetHere(bool on)
        {
            if (Here == on) return;
            Here = on;
            solids.gameObject.SetActive(on);
            foreach (var p in People.Values) p.Solid = on;
        }

        /// <summary>U010.5: its street doors are locked although the house stands (another business in it is open).</summary>
        public void Bar(bool on)
        {
            if (barred == on) return;
            barred = on;
            if (bars == null)
            {
                bars = new GameObject("Bars").transform;
                bars.SetParent(solids, false);
                foreach (var d in Data.doors)
                    if (!d.inner && !d.arch) CityView.Box(bars, DoorCentre(d), d.side.y != 0 ? new Vector2(d.width, Wall) : new Vector2(Wall, d.width));
            }
            bars.gameObject.SetActive(on);
        }
        Transform bars;
        bool barred;
        public bool Barred => barred;

        public void Destroy() => MeshBatch.Destroy(root);

        // ------------------------------------------------------------------ shape

        public bool Contains(Vector2 p, float margin = 0)
        {
            if (!Map.Grow(Data.room, margin).Contains(p)) return false;
            if (margin <= 0) foreach (var v in Data.voids) if (v.Contains(p)) return false;
            return true;
        }

        List<Rect> WallBoxes()
        {
            var list = new List<Rect>();
            Rect r = Data.room;
            void Edge(Vector2 side, Rect box)
            {
                var gaps = new List<Vector2>();
                foreach (var d in Data.doors) if (d.side == side) gaps.Add(new Vector2(d.at - d.width * .5f, d.at + d.width * .5f));
                Split(list, box, side.x == 0, gaps);
            }
            Edge(new Vector2(0, -1), new Rect(r.xMin, r.yMin, r.width, Wall));
            Edge(new Vector2(0, 1), new Rect(r.xMin, r.yMax - Wall, r.width, Wall));
            Edge(new Vector2(-1, 0), new Rect(r.xMin, r.yMin, Wall, r.height));
            Edge(new Vector2(1, 0), new Rect(r.xMax - Wall, r.yMin, Wall, r.height));
            foreach (var p in Data.partitions)
            {
                var gaps = new List<Vector2>();
                if (p.door_at != null) gaps.Add(new Vector2(p.door_at.Value - p.door_width * .5f, p.door_at.Value + p.door_width * .5f));
                Vector2 a = Vector2.Min(p.a, p.b) - Vector2.one * Wall * .5f, s = new Vector2(Mathf.Abs(p.b.x - p.a.x), Mathf.Abs(p.b.y - p.a.y)) + Vector2.one * Wall;
                Split(list, new Rect(a, s), Mathf.Abs(p.a.y - p.b.y) < .01f, gaps);
            }
            return list;
        }

        static void Split(List<Rect> into, Rect box, bool across, List<Vector2> gaps)
        {
            float start = across ? box.xMin : box.yMin, end = across ? box.xMax : box.yMax, cursor = start;
            gaps.Sort((a, b) => a.x.CompareTo(b.x));
            gaps.Add(new Vector2(end, end));
            foreach (var g in gaps)
            {
                float g0 = Mathf.Clamp(g.x, start, end);
                if (g0 > cursor + .01f) into.Add(across ? new Rect(cursor, box.yMin, g0 - cursor, box.height) : new Rect(box.xMin, cursor, box.width, g0 - cursor));
                cursor = Mathf.Max(cursor, Mathf.Clamp(g.y, start, end));
            }
        }

        /// <summary>The walls, the stairs' rails, and whatever part of the building no room uses.</summary>
        List<Rect> SolidBoxes(List<Rect> floor, bool fills)
        {
            var list = WallBoxes();
            foreach (var f in Data.flights) Rails(f, list);
            foreach (var v in Data.voids)
            {
                bool room = false;
                foreach (var o in floor) if (o != Data.room && o.Contains(v.center)) room = true;
                if (!room) list.Add(v);
            }
            if (fills) list.AddRange(Minus(Data.building_rect, floor));
            return list;
        }

        /// <summary>What is left of a rectangle without some others.</summary>
        static List<Rect> Minus(Rect whole, IEnumerable<Rect> without)
        {
            var left = new List<Rect> { whole };
            foreach (var r in without)
                for (int i = left.Count - 1; i >= 0; i--)
                {
                    Rect b = left[i];
                    if (!b.Overlaps(r)) continue;
                    left.RemoveAt(i);
                    float y0 = Mathf.Max(b.yMin, r.yMin), y1 = Mathf.Min(b.yMax, r.yMax);
                    if (r.yMin > b.yMin) left.Add(Rect.MinMaxRect(b.xMin, b.yMin, b.xMax, r.yMin));
                    if (r.yMax < b.yMax) left.Add(Rect.MinMaxRect(b.xMin, r.yMax, b.xMax, b.yMax));
                    if (r.xMin > b.xMin) left.Add(Rect.MinMaxRect(b.xMin, y0, r.xMin, y1));
                    if (r.xMax < b.xMax) left.Add(Rect.MinMaxRect(r.xMax, y0, b.xMax, y1));
                }
            return left;
        }

        /// <summary>U006: a flight is open at one end only: from below at its foot, from above at its head.</summary>
        void Rails(FlightData f, List<Rect> into)
        {
            Rect r = f.rect;
            Vector2 shut = f.lower == Data.id ? f.rise : -f.rise;   // the end one cannot walk in at from this floor
            if (Mathf.Abs(f.rise.y) > .5f)
            {
                into.Add(new Rect(r.xMin - 2f, r.yMin, 2f, r.height));
                into.Add(new Rect(r.xMax, r.yMin, 2f, r.height));
                into.Add(new Rect(r.xMin, shut.y < 0 ? r.yMin : r.yMax - 3f, r.width, 3f));
            }
            else
            {
                into.Add(new Rect(r.xMin, r.yMin - 2f, r.width, 2f));
                into.Add(new Rect(r.xMin, r.yMax, r.width, 2f));
                into.Add(new Rect(shut.x < 0 ? r.xMin : r.xMax - 3f, r.yMin, 3f, r.height));
            }
        }

        public static Vector2 DoorCentre(InteriorData data, DoorData d)
        {
            Rect r = data.room;
            if (d.side.y < 0) return new Vector2(d.at, r.yMin + Wall * .5f);
            if (d.side.y > 0) return new Vector2(d.at, r.yMax - Wall * .5f);
            return new Vector2(d.side.x < 0 ? r.xMin + Wall * .5f : r.xMax - Wall * .5f, d.at);
        }

        public static Vector2 Outside(InteriorData data, DoorData d, float by) => DoorCentre(data, d) + d.side * (Wall * .5f + by);

        public Vector2 DoorCentre(DoorData d) => DoorCentre(Data, d);
        public Vector2 Outside(DoorData d, float by) => DoorCentre(d) + d.side * (Wall * .5f + by);
        public Vector2 InsideOf(DoorData d, float by) => DoorCentre(d) - d.side * (Wall * .5f + by);

        public SpotData SpotAt(Vector2 p)
        {
            SpotData best = null;
            float bestD = float.MaxValue;
            foreach (var s in Data.spots)
            {
                float d = (p - s.pos).magnitude;
                if (d > s.radius || d >= bestD) continue;
                best = s;
                bestD = d;
            }
            return best;
        }

        // ------------------------------------------------------------------ looks

        static Vector2[] Corners(Rect r) => new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };

        void Furnish()
        {
            var batch = new MeshBatch();
            float[] flat = { 0, 0, 0, 0 };
            Look M(string tex, Lit lit = Lit.Street, bool add = false) => new(tex, lit, Glow.Always, add);
            void Fill(Rect r, int order, Color c) => batch.Quad(M(null), order, Corners(r), flat, null, new[] { c });

            // the building cut open: its roof's material, dark, with the room in it (under the street: earth)
            var under = new MeshBatch();
            var c = Corners(Below.Is(Data.building) ? Map.Grow(Data.room, 56f) : building.rect);   // U007: under the street, the rock round each tunnel
            if (Data.level < 0) under.Quad(M(building.roof), Z.Order(Z.Decal, 7), c, flat, System.Array.ConvertAll(c, p => p / 256f), new[] { new Color(.2f, .17f, .15f) });
            else
            {
                under.Quad(M(building.roof), Z.Order(Z.Decal, 5), c, flat, System.Array.ConvertAll(c, p => p / 256f), new[] { building.tint * new Color(.62f, .62f, .7f) });
                under.Quad(M(null), Z.Order(Z.Decal, 6), c, flat, null, new[] { new Color(.085f, .07f, .065f, .35f) });
            }
            shell.AddRange(under.Build(root));
            float tile = Art.Spec(Data.floor)?.tile_world_size ?? 128f;
            foreach (var piece in Minus(Map.Grow(Data.room, -Wall * .5f), Data.voids))
            {
                var f = Corners(piece);
                batch.Quad(M(Data.floor), Z.Order(Z.Decal + 1, 10), f, flat, System.Array.ConvertAll(f, p => p / tile), new[] { Color.white });
            }
            foreach (var ch in Data.channels) Channel(ch, batch);
            for (int i = 0; i + 1 < Data.rails.Length; i += 2) Track(Data.rails[i], Data.rails[i + 1], 22f, batch);
            foreach (var f in Data.flights) Stairs(f, batch);
            foreach (var w in Data.windows) Window(w, batch);
            foreach (var q in Data.quiet)
            {
                // a door in the wall, the lamp behind it showing at the sill
                Vector2 along = MapMath.Orthogonal(q.side), half = new(Mathf.Abs(along.x), Mathf.Abs(along.y)), thick = new(Mathf.Abs(q.side.x), Mathf.Abs(q.side.y));
                Vector2 size = half * (q.width + 6f) + thick * Wall, gap = half * q.width + thick * Wall;
                Fill(new Rect(q.pos - size * .5f, size), Z.Order(Z.Prop + 4, 2), new Color(.36f, .27f, .2f));
                Fill(new Rect(q.pos - gap * .5f, gap), Z.Order(Z.Prop + 4, 3), new Color(.07f, .055f, .05f));
                if (q.lit) batch.Sprite(M("fx/glow", Lit.Unlit, true), Z.Order(Z.Decal + 2, 12), q.pos - q.side * 7f, new Vector2(q.width + 16f, 22f), MapMath.Angle(along), 0, new Color(1f, .74f, .4f, .5f));
            }
            Color dark = new(0, 0, 0, .55f), clear = new(0, 0, 0, 0);
            foreach (var box in WallBoxes())
            {
                var a = Corners(box);
                var o = Corners(Map.Grow(box, 16f));
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    batch.Quad(M(null, Lit.Unlit), Z.Order(Z.Decal + 2, 10), new[] { a[i], a[j], o[j], o[i] }, flat, null, new[] { dark, dark, clear, clear });
                }
                Fill(box, Z.Order(Z.Prop + 4), new Color(.42f, .33f, .26f));
                Fill(Map.Grow(box, -1f), Z.Order(Z.Prop + 4, 1), new Color(.17f, .13f, .11f));
            }
            foreach (var l in Data.lamps)
                batch.Sprite(M("fx/glow", Lit.Unlit, true), Z.Order(Z.RaisedGlow), l.pos, Vector2.one * 70f, 0, 0, new Color(l.color.r, l.color.g, l.color.b, .35f));
            foreach (var item in Data.furniture)
                batch.Sprite(M(item.kind), Z.Order(Z.Prop + item.z), item.pos, item.Size, item.rot, 0, Color.white);

            TableTops(batch);

            foreach (var d in Data.doors) if (!d.arch) Door(DoorCentre(d), d.side, d.width, true);
            foreach (var p in Data.partitions)
            {
                bool across = Mathf.Abs(p.a.y - p.b.y) < .01f;
                Vector2 side = across ? new Vector2(0, 1) : new Vector2(1, 0);
                if (p.door_at != null) Door(across ? new Vector2(p.door_at.Value, p.a.y) : new Vector2(p.a.x, p.door_at.Value), side, p.door_width, true);
                if (p.shut_at == null) continue;
                // (the hotel's upper floor kept the numbers of another street in the original: those doors go in the middle)
                float from = across ? Mathf.Min(p.a.x, p.b.x) : Mathf.Min(p.a.y, p.b.y), to = across ? Mathf.Max(p.a.x, p.b.x) : Mathf.Max(p.a.y, p.b.y);
                float shut = p.shut_at.Value >= from && p.shut_at.Value <= to ? p.shut_at.Value : (from + to) * .5f;
                Door(across ? new Vector2(shut, p.a.y) : new Vector2(p.a.x, shut), side, p.door_width, false);
            }
            foreach (var q in Data.quiet) Door(q.pos, -q.side, q.width, true, true);
            own.AddRange(batch.Build(root));
        }

        // ------------------------------------------------------------------ U007: under the street

        /// <summary>One of the networks under the street, not a building's floor.</summary>
        public bool Network => Below.Is(Data.building);
        /// <summary>Danny is somewhere in its network, on its level: the whole of it there shows.</summary>
        public bool Shown;

        /// <summary>Water running in a sewer's channel, between its kerbs; or the island between two tracks, its edges painted.</summary>
        void Channel(ChannelData ch, MeshBatch batch)
        {
            float[] flat = { 0, 0, 0, 0 };
            Rect r = ch.rect;
            var look = new Look(null, Lit.Street);
            void Fill(Rect b, int sub, Color c) => batch.Quad(look, Z.Order(Z.Decal + 1, sub), Corners(b), flat, null, new[] { c });
            bool along = r.width > r.height;
            Rect Edge(float at, float thick) => along ? new Rect(r.xMin, at, r.width, thick) : new Rect(at, r.yMin, thick, r.height);
            float lo = along ? r.yMin : r.xMin, hi = along ? r.yMax : r.xMax;
            if (ch.kind == "water")
            {
                Fill(r, 12, new Color(.07f, .085f, .075f));
                Fill(Map.Grow(r, -3f), 13, new Color(.13f, .17f, .14f));
                // the scum on it, and the wet kerbs either side
                Fill(Edge(lo + (hi - lo) * .38f, 2f), 14, new Color(.26f, .3f, .22f, .55f));
                Fill(Edge(lo - 4f, 4f), 14, new Color(.2f, .19f, .17f));
                Fill(Edge(hi, 4f), 14, new Color(.2f, .19f, .17f));
                return;
            }
            Fill(r, 12, new Color(.47f, .45f, .41f));
            var tile = new Look(Data.floor == "interiors/floor_platform" ? Data.floor : "interiors/floor_platform", Lit.Street);
            var f = Corners(Map.Grow(r, -6f));
            batch.Quad(tile, Z.Order(Z.Decal + 1, 13), f, flat, System.Array.ConvertAll(f, p => p / 48f), new[] { Color.white });
            Fill(Edge(lo, 5f), 14, new Color(.86f, .8f, .55f));
            Fill(Edge(hi - 5f, 5f), 14, new Color(.86f, .8f, .55f));
        }

        /// <summary>A track: sleepers in the ballast, two rails on them.</summary>
        public static void Track(Vector2 a, Vector2 b, float gauge, MeshBatch batch)
        {
            float[] flat = { 0, 0, 0, 0 };
            var look = new Look(null, Lit.Street);
            Vector2 d = b - a, n = MapMath.Orthogonal(d.normalized);
            float length = d.magnitude;
            for (float t = 6f; t < length; t += 15f)
            {
                Vector2 p = a + d * (t / length), s = d.normalized * 3.5f, w = n * (gauge * .5f + 7f);
                batch.Quad(look, Z.Order(Z.Decal + 1, 15), new[] { p - s - w, p + s - w, p + s + w, p - s + w }, flat, null, new[] { new Color(.24f, .19f, .15f) });
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 o = n * (gauge * .5f * side), w = n * 1.6f;
                batch.Quad(look, Z.Order(Z.Decal + 1, 16), new[] { a + o - w, b + o - w, b + o + w, a + o + w }, flat, null, new[] { new Color(.46f, .47f, .5f) });
            }
        }

        // ------------------------------------------------------------------ U006: stairs, windows

        /// <summary>
        /// A flight seen from above. From below it climbs into the light; from above it goes down into the dark: which way is
        /// up can be told without the sign. The rails stand where one cannot step off.
        /// </summary>
        void Stairs(FlightData f, MeshBatch batch)
        {
            float[] flat = { 0, 0, 0, 0 };
            bool up = f.lower == Data.id;
            Rect r = f.rect;
            Color wood = f.style switch { "iron" => new Color(.5f, .52f, .55f), "carpet" => new Color(.5f, .36f, .25f), _ => new Color(.58f, .42f, .28f) };
            Vector2 across = MapMath.Orthogonal(f.rise) * ((Mathf.Abs(f.rise.x) > .5f ? r.height : r.width) * .5f);
            var look = new Look(null, Lit.Street);
            void Band(float from, float to, float side, int sub, Color a, Color b, float shift = 0)
            {
                Vector2 p = Vector2.LerpUnclamped(f.Foot, f.Head, from), q = Vector2.LerpUnclamped(f.Foot, f.Head, to), s = across * side, o = across * shift;
                batch.Quad(look, Z.Order(Z.Decal + 3, sub), new[] { p - s + o, p + s + o, q + s + o, q - s + o }, flat, null, new[] { a, a, b, b });
            }
            const int steps = 11;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps, next = (i + 1) / (float)steps;
                float light = up ? Mathf.Lerp(.62f, 1.3f, t) : Mathf.Lerp(.1f, .95f, t * t);
                Color tread = wood * light, edge = wood * (light * 1.35f), drop = wood * (light * .45f);
                tread.a = edge.a = drop.a = 1;
                Band(t, next, 1, 0, tread * new Color(.86f, .86f, .86f, 1), tread);
                // the nosing catches the light, the riser under it is dark
                Band(t, t + .022f, 1, 2, edge, edge);
                Band(t - .016f, t, 1, 2, drop, drop);
                if (f.style != "carpet") continue;
                Color runner = new Color(.55f, .13f, .12f) * light;
                runner.a = 1;
                Band(t + .022f, next - .016f, .62f, 3, runner, runner);
            }
            // the well's sides are in shadow; the far end goes under the ceiling, or into the dark
            Color dark = new(0, 0, 0, up ? .3f : .55f), clear = new(0, 0, 0, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 e = across * side, w = across * side * .55f;
                batch.Quad(look, Z.Order(Z.Decal + 3, 5), new[] { f.Foot + e, f.Head + e, f.Head + w, f.Foot + w }, flat, null, new[] { dark, dark, clear, clear });
            }
            if (up) Band(.86f, 1f, 1, 6, clear, new Color(0, 0, 0, .7f));
            else Band(0, .3f, 1, 6, new Color(0, 0, 0, .9f), clear);
            // rails and posts
            Color rail = f.style == "iron" ? new Color(.2f, .21f, .23f) : new Color(.26f, .16f, .1f), shine = f.style == "iron" ? new Color(.62f, .65f, .7f) : new Color(.68f, .47f, .29f);
            var bars = new List<Rect>();
            Rails(f, bars);
            foreach (var b in bars)
            {
                Rect fat = b.width < b.height ? new Rect(b.center.x - 2.5f, b.yMin, 5f, b.height) : new Rect(b.xMin, b.center.y - 2.5f, b.width, 5f);
                Rect thin = b.width < b.height ? new Rect(b.center.x - .9f, b.yMin, 1.4f, b.height) : new Rect(b.xMin, b.center.y - .9f, b.width, 1.4f);
                batch.Quad(look, Z.Order(Z.Prop + 4, 4), Corners(fat), flat, null, new[] { rail });
                batch.Quad(look, Z.Order(Z.Prop + 4, 5), Corners(thin), flat, null, new[] { shine });
            }
            Vector2 open = up ? f.Foot : f.Head;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 post = open + across * side * (1f + 1f / across.magnitude);
                batch.Quad(look, Z.Order(Z.Prop + 4, 6), Corners(new Rect(post - Vector2.one * 4f, Vector2.one * 8f)), flat, null, new[] { rail });
                batch.Quad(look, Z.Order(Z.Prop + 4, 7), Corners(new Rect(post - Vector2.one * 2f, Vector2.one * 4f)), flat, null, new[] { shine });
            }
        }

        /// <summary>A window in an outer wall: the sky in its glass, and by day its light on the floor.</summary>
        void Window(WindowData w, MeshBatch batch)
        {
            float[] flat = { 0, 0, 0, 0 };
            Vector2 at = DoorCentre(Data, new DoorData { side = w.side, at = w.at }), along = MapMath.Orthogonal(w.side) * (w.width * .5f), into = -w.side;
            void Box(float half, float thick, int sub, Color c, Lit lit) =>
                batch.Quad(new Look(null, lit), Z.Order(Z.Prop + 4, sub), new[] { at - along * half - into * thick, at + along * half - into * thick, at + along * half + into * thick, at - along * half + into * thick }, flat, null, new[] { c });
            Box(1.12f, 4f, 8, new Color(.5f, .4f, .3f), Lit.Street);
            Box(1f, 2.4f, 9, new Color(.7f, .82f, 1f), Lit.Roof);
            Box(.04f, 2.4f, 10, new Color(.4f, .32f, .24f), Lit.Street);
            Vector2 sill = at + into * 4f, far = at + into * 62f;
            Color glow = new(.8f, .88f, 1f, .2f), none = new(.8f, .88f, 1f, 0);
            batch.Quad(new Look(null, Lit.Roof, Glow.Always, true), Z.Order(Z.Decal + 2, 13), new[] { sill - along, sill + along, far + along * 1.5f, far - along * 1.5f }, flat, null, new[] { glow, glow, none, none });
        }

        /// <summary>
        /// U005: the part of a piece of furniture that stands at table height, in fractions of its picture (the rest is
        /// chairs, and the floor's shadow). It is drawn over people's legs and under their upper bodies.
        /// </summary>
        static readonly Dictionary<string, (Rect top, bool round)> Tops = new()
        {
            ["table_club"] = (new Rect(.25f, .25f, .5f, .5f), true), ["card_table"] = (new Rect(.23f, .23f, .54f, .54f), true),
            ["poker_table"] = (new Rect(.125f, .125f, .75f, .75f), true), ["side_table"] = (new Rect(.165f, .165f, .67f, .67f), true),
            ["flat_table"] = (new Rect(.245f, .275f, .515f, .44f), false), ["booth"] = (new Rect(.115f, .33f, .775f, .34f), false),
            ["desk"] = (new Rect(.04f, .1f, .925f, .8f), false), ["bar_counter"] = (new Rect(.01f, .1f, .98f, .8f), false),
            ["clerk_counter"] = (new Rect(.013f, .13f, .975f, .7f), false), ["shop_counter"] = (new Rect(.02f, .1f, .96f, .79f), false),
            ["barber_counter"] = (new Rect(.006f, .05f, .988f, .81f), false), ["workbench"] = (new Rect(.02f, .1f, .96f, .79f), false),
            ["roulette_table"] = (new Rect(.014f, .045f, .975f, .91f), false), ["billiard_table"] = (new Rect(.03f, .054f, .94f, .89f), false),
            ["exam_table"] = (new Rect(.047f, .094f, .906f, .81f), false), ["sideboard"] = (new Rect(.027f, .1f, .946f, .75f), false),
            ["altar"] = (new Rect(.04f, .1f, .92f, .73f), false)
        };

        void TableTops(MeshBatch batch)
        {
            var tables = new List<(FurnitureData item, Rect top, bool round, Vector2 size)>();
            foreach (var item in Data.furniture)
                if (Tops.TryGetValue(item.kind.Substring(item.kind.LastIndexOf('/') + 1), out var t)) tables.Add((item, t.top, t.round, item.Size));
            foreach (var (item, top, round, size) in tables)
            {
                var look = new Look(item.kind, Lit.Street);
                float[] flat = { 0, 0, 0, 0 };
                Vector2 drawn = Art.Drawn(item.kind, size);   // U008.5: the picture's own size, as the table is drawn
                Vector2 At(Vector2 uv) => item.pos + MapMath.Rotate(Vector2.Scale(uv - Vector2.one * .5f, drawn), item.rot);
                void Piece(Vector2 a, Vector2 b, Vector2 c, Vector2 d) =>
                    batch.Quad(look, Person.TableTop, new[] { At(a), At(b), At(c), At(d) }, flat, new[] { a, b, c, d }, new[] { Color.white });
                if (!round) { var c = Corners(top); Piece(c[0], c[1], c[2], c[3]); continue; }
                const int n = 12;
                Vector2 Rim(int k) => top.center + MapMath.FromAngle(k * Mathf.PI / n) * (top.width * .5f);
                for (int k = 0; k < 2 * n; k += 2) Piece(top.center, Rim(k), Rim(k + 1), Rim(k + 2));
            }
            // what stands on a table stands on it here too
            foreach (var item in Data.furniture)
            {
                if (Seats.Contains(item.kind.Substring(item.kind.LastIndexOf('/') + 1)) || item.z < 0) continue;
                foreach (var t in tables)
                {
                    if (t.item == item) continue;
                    Vector2 q = MapMath.Rotate(item.pos - t.item.pos, -t.item.rot);
                    if (!t.top.Contains(new Vector2(q.x / t.size.x, q.y / t.size.y) + Vector2.one * .5f) || item.Size.x > t.size.x) continue;
                    batch.Sprite(new Look(item.kind, Lit.Street), Person.TableTop + 1, item.pos, item.Size, item.rot, 0, Color.white);
                    break;
                }
            }
        }

        /// <summary>A leaf hung at one end of the gap, swinging into the room.</summary>
        /// <param name="theirs">U006: somebody's own door: it opens for them and not for Danny.</param>
        void Door(Vector2 centre, Vector2 side, float width, bool swings, bool theirs = false)
        {
            Vector2 along = MapMath.Orthogonal(side), hinge = centre - along * width * .5f;
            var pivot = new GameObject("Door").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = Map.ToUnity(hinge, 0);
            var s = Art.MakeSprite(pivot, "Leaf", Art.Whole("interiors/door"), new Vector2(width, 5f), Z.Order(Z.Prop + 5));
            s.transform.localPosition = Map.ToUnity(new Vector2(width * .5f, 0), 0);
            sprites.Add(s);
            float closed = MapMath.Angle(along);
            pivot.localRotation = Map.Rotation(closed);
            if (swings) leaves.Add(new Leaf { Node = pivot, Closed = closed, Open = MapMath.Angle(-side), At = centre, Theirs = theirs });
        }

        void Fade(float alpha)
        {
            if (Alpha == alpha) return;
            Alpha = alpha;
            bool show = alpha > 0;
            block.SetColor(ColorId, new Color(1, 1, 1, alpha));
            foreach (var r in own) { r.enabled = show; r.SetPropertyBlock(block); }
            foreach (var s in sprites) { s.enabled = show; s.color = new Color(1, 1, 1, alpha); }
            foreach (var p in People.Values) p.Alpha = alpha;
        }

        /// <summary>The building cut open behind the room. Two floors changing places share it, so that no roof shows between them.</summary>
        void Shell(float alpha)
        {
            if (shellShown == alpha) return;
            shellShown = alpha;
            shellBlock.SetColor(ColorId, new Color(1, 1, 1, alpha));
            foreach (var r in shell) { r.enabled = alpha > 0; r.SetPropertyBlock(shellBlock); }
        }

        /// <summary>Shows or hides a little more of it.</summary>
        public void Turn(float dt, bool atOnce)
        {
            // U007: in a tunnel the next one shows through the arch, and the one after it
            float target = Inside ? 1f : Here && Network && Shown ? .88f : 0f;
            Fade(atOnce ? target : Mathf.MoveTowards(Alpha, target, dt / FadeTime));
        }

        /// <param name="open">How far the building is open, all its rooms together.</param>
        /// <param name="walkers">U006: the people on their rounds, for whom doors open too.</param>
        public void Draw(CityView city, CityCamera camera, LightField light, Person danny, float dt, float open, List<Rooms.Walker> walkers)
        {
            time += dt;
            Shell(Alpha <= 0 ? 0 : Data.level < 0 ? Alpha : open);
            if (Alpha <= 0)
            {
                foreach (var p in People.Values) p.Show(false);
                if (lively) { Life.Empty(); lively = false; }
                return;
            }
            foreach (var l in Data.lamps) light.Add(l.pos, l.radius, l.color, l.energy * Alpha * (Dark ? .22f : 1f));
            foreach (var p in People.Values) { p.Show(true); p.Draw(city, camera, light); }
            if (lively) Life.Draw(city, camera, light);
            Band?.Draw();
            foreach (var q in Data.quiet)
            {
                if (!q.lit) continue;
                // now and then somebody behind the door walks past the lamp
                float past = Mathf.Repeat(time + (q.pos.x * 7f + q.pos.y * 3f), 13f), shade = past < .5f ? .25f : 1f;
                light.Add(q.pos - q.side * 12f, 44f, new Color(1f, .74f, .42f), .55f * Alpha * shade);
            }
            foreach (var d in leaves)
            {
                bool near = !d.Theirs && danny.Active && (danny.Pos - d.At).magnitude <= DoorReach;
                if (!near)
                    foreach (var w in walkers)
                        if (w.Building == Data.building && w.Level == Data.level && (w.At - d.At).sqrMagnitude < 22f * 22f)
                        {
                            near = true;
                            if (d.T <= 0 && Alpha > .5f) Opened(d.At);
                            break;
                        }
                d.T = Mathf.MoveTowards(d.T, near ? 1f : 0f, dt * 4f);
                d.Node.localRotation = Map.Rotation(MapMath.LerpAngle(d.Closed, d.Open, MapMath.Smooth(0, 1, d.T)));
            }
        }

        public void Tick(float dt)
        {
            foreach (var p in People.Values) p.Tick(dt);
            if (Built && Here && Band == null && Band.Has(Data.id)) Band = new Band(this);   // U010.5
            Band?.Tick(dt);
            Idle(dt);
            // U004: the public come and go (made the first time Danny looks in; filled to the hour each time he does)
            if (Built && Here && Life == null && Nightlife.Has(Data.id)) Life = new Nightlife(this, root);
            if (Life != null && Here)
            {
                if (!lively) { Life.Fill(); lively = true; }
                Life.Tick(dt);
            }
        }

        /// <summary>U004: the people who come and go here, if it is a place open to the public.</summary>
        public Nightlife Life { get; private set; }
        /// <summary>U010.5: who plays here, if anybody does.</summary>
        public Band Band { get; private set; }
        bool lively;

        // ------------------------------------------------------------------ U004: idle life

        /// <summary>Who works behind a bar or a counter (they lean on it between customers, and never smoke on the job).</summary>
        static readonly HashSet<string> Staff = new() { "augie", "gus", "croupier", "pettibone", "sal", "novak", "hrabal", "lindqvist", "chu", "leon", "pratt", "dutch" };
        /// <summary>U006: who is at work while Danny looks on, and at what.</summary>
        static readonly Dictionary<string, string> Busy = new()
        {
            ["nora"] = "type", ["ledger_typist"] = "type", ["marsh"] = "type", ["webb"] = "type", ["vance"] = "type",
            ["brandt"] = "work", ["ledger_stereo"] = "work", ["hanley"] = "work", ["abernathy"] = "work"
        };
        readonly Dictionary<Person, float> idleNext = new();
        float idleClock;

        /// <summary>
        /// People in a room are not statues: now and then a patron drinks, two at a table talk, the bartender leans on the bar,
        /// a smoker lights up. Seeded by who they are and the time, a few gestures at a time; never while Danny talks to them.
        /// </summary>
        void Idle(float dt)
        {
            if (Alpha <= 0) return;
            idleClock += dt;
            foreach (var kv in People)
            {
                var p = kv.Value;
                if (!p.Active || p.Down || p.Gesture != "" && p.GestureFor < 0) continue;
                bool staff = Staff.Contains(kv.Key);
                p.Smoker = !staff && p.MightSmoke && Data.id is "copper_owl" or "back_room" or "gaming_room" or "union_hall" or "pool_hall" or "poolroom" or "backnumber" or "starchroom" or "topcushion";
                if (!idleNext.TryGetValue(p, out float next)) idleNext[p] = next = idleClock + 1f + (Simulation.Draw.Hash(kv.Key, Data.id) & 0xff) / 40f;
                if (idleClock < next || p.Gesture != "") continue;
                int roll = Simulation.Draw.Hash(kv.Key, (int)(idleClock / 7f)) & 0xffff;
                if (Busy.TryGetValue(kv.Key, out var at)) p.Act(roll % 4 == 0 ? "" : at, 4f + roll % 5);
                else if (staff) p.Act(roll % 3 == 0 ? "lean" : "", 4f + roll % 5);
                else if (p.Seated) p.Act(roll % 3 == 0 ? "drink" : roll % 3 == 1 ? "talk" : "", 3f + roll % 4);
                else p.Act(roll % 4 == 0 ? "drink" : roll % 4 == 1 ? "talk" : "", 2.5f + roll % 3);
                idleNext[p] = idleClock + 5f + roll % 9;
            }
        }

        /// <summary>The one being talked to turns to Danny; everyone else minds their own business.</summary>
        public void Face(string id, Vector2? at)
        {
            foreach (var p in Data.people)
                if (People.TryGetValue(p.id, out var w))
                {
                    w.AimPoint = p.id == id && at != null ? at.Value : p.pos + MapMath.FromAngle(p.facing) * 50f;
                    // U004: whoever talks with Danny talks with their hands
                    if (p.id == id && at != null) w.Act("talk", -1f);
                    else if (w.Gesture == "talk" && w.GestureFor < 0) w.Gesture = "";
                }
        }

        public void ResetPeople()
        {
            foreach (var p in Data.people) if (People.TryGetValue(p.id, out var w)) { w.Revive(); w.Place(p.pos, p.facing); }
        }
    }
}
