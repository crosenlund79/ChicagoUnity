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

        class Leaf { public Transform Node; public float Closed, Open, T; public Vector2 At; }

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
        readonly List<MeshRenderer> own = new();
        readonly List<SpriteRenderer> sprites = new();
        readonly List<Leaf> leaves = new();
        readonly MaterialPropertyBlock block = new();
        readonly BuildingData building;
        int step;

        /// <param name="others">Rooms that share the building: where they are it is not solid.</param>
        public Room(InteriorData data, RoomRecord record, BuildingData building, List<Rect> others, Transform parent)
        {
            Data = data;
            Record = record;
            this.building = building;
            root = new GameObject("Room " + data.id).transform;
            root.SetParent(parent, false);
            solids = new GameObject("Solids").transform;
            solids.SetParent(root, false);
            foreach (var b in SolidBoxes(others)) CityView.Box(solids, b.center, b.size);
            foreach (var f in data.furniture)
                if (f.box != null) CityView.Box(solids, f.pos, f.box.Value, f.rot);
                else if (f.radius > 0) CityView.Circle(solids, f.pos, f.radius.Value);
        }

        /// <summary>Another piece of it made ready: the walls and furniture first, then the people one by one.</summary>
        public void BuildOn()
        {
            if (Built) return;
            if (step == 0) { Furnish(); Fade(0); }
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

        public void Destroy() => MeshBatch.Destroy(root);

        // ------------------------------------------------------------------ shape

        public bool Contains(Vector2 p, float margin = 0) => Map.Grow(Data.room, margin).Contains(p);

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

        /// <summary>The walls, and whatever part of the building the room does not use.</summary>
        List<Rect> SolidBoxes(List<Rect> others)
        {
            var list = WallBoxes();
            if (others == null) return list;   // another room of the building has seen to it
            var left = new List<Rect> { Data.building_rect };
            foreach (var r in others)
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
            list.AddRange(left);
            return list;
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

            // the building cut open: its roof's material, dark, with the room in it
            var c = Corners(building.rect);
            batch.Quad(M(building.roof), Z.Order(Z.Decal, 5), c, flat, System.Array.ConvertAll(c, p => p / 256f), new[] { building.tint * new Color(.62f, .62f, .7f) });
            Fill(Map.Grow(building.rect, 0), Z.Order(Z.Decal, 6), new Color(.085f, .07f, .065f, .35f));
            Rect inner = Map.Grow(Data.room, -Wall * .5f);
            float tile = Art.Spec(Data.floor)?.tile_world_size ?? 128f;
            var f = Corners(inner);
            batch.Quad(M(Data.floor), Z.Order(Z.Decal + 1, 10), f, flat, System.Array.ConvertAll(f, p => p / tile), new[] { Color.white });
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
                batch.Sprite(M(item.kind), Z.Order(Z.Prop + item.z), item.pos, Art.Size(item.kind), item.rot, 0, Color.white);

            TableTops(batch);

            foreach (var d in Data.doors) Door(DoorCentre(d), d.side, d.width, true);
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
            own.AddRange(batch.Build(root));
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
                if (Tops.TryGetValue(item.kind.Substring(item.kind.LastIndexOf('/') + 1), out var t)) tables.Add((item, t.top, t.round, Art.Size(item.kind)));
            foreach (var (item, top, round, size) in tables)
            {
                var look = new Look(item.kind, Lit.Street);
                float[] flat = { 0, 0, 0, 0 };
                Vector2 At(Vector2 uv) => item.pos + MapMath.Rotate(Vector2.Scale(uv - Vector2.one * .5f, size), item.rot);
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
                    if (!t.top.Contains(new Vector2(q.x / t.size.x, q.y / t.size.y) + Vector2.one * .5f) || Art.Size(item.kind).x > t.size.x) continue;
                    batch.Sprite(new Look(item.kind, Lit.Street), Person.TableTop + 1, item.pos, Art.Size(item.kind), item.rot, 0, Color.white);
                    break;
                }
            }
        }

        /// <summary>A leaf hung at one end of the gap, swinging into the room.</summary>
        void Door(Vector2 centre, Vector2 side, float width, bool swings)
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
            if (swings) leaves.Add(new Leaf { Node = pivot, Closed = closed, Open = MapMath.Angle(-side), At = centre });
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

        public void Draw(CityView city, CityCamera camera, LightField light, Person danny, float dt, bool atOnce)
        {
            float target = Inside ? 1f : 0f;
            Fade(atOnce ? target : Mathf.MoveTowards(Alpha, target, dt / FadeTime));
            if (Alpha <= 0)
            {
                foreach (var p in People.Values) p.Show(false);
                if (lively) { Life.Empty(); lively = false; }
                return;
            }
            foreach (var l in Data.lamps) light.Add(l.pos, l.radius, l.color, l.energy * Alpha * (Dark ? .22f : 1f));
            foreach (var p in People.Values) { p.Show(true); p.Draw(city, camera, light); }
            if (lively) Life.Draw(city, camera, light);
            foreach (var d in leaves)
            {
                bool near = danny.Active && (danny.Pos - d.At).magnitude <= DoorReach;
                d.T = Mathf.MoveTowards(d.T, near ? 1f : 0f, dt * 4f);
                d.Node.localRotation = Map.Rotation(MapMath.LerpAngle(d.Closed, d.Open, MapMath.Smooth(0, 1, d.T)));
            }
        }

        public void Tick(float dt)
        {
            foreach (var p in People.Values) p.Tick(dt);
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
        bool lively;

        // ------------------------------------------------------------------ U004: idle life

        /// <summary>Who works behind a bar or a counter (they lean on it between customers, and never smoke on the job).</summary>
        static readonly HashSet<string> Staff = new() { "augie", "gus", "croupier", "pettibone", "sal", "novak", "hrabal", "lindqvist", "chu", "leon", "pratt", "dutch" };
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
                p.Smoker = !staff && p.MightSmoke && Data.id is "copper_owl" or "back_room" or "gaming_room" or "union_hall" or "pool_hall" or "poolroom" or "speakeasy";
                if (!idleNext.TryGetValue(p, out float next)) idleNext[p] = next = idleClock + 1f + (Simulation.Draw.Hash(kv.Key, Data.id) & 0xff) / 40f;
                if (idleClock < next || p.Gesture != "") continue;
                int roll = Simulation.Draw.Hash(kv.Key, (int)(idleClock / 7f)) & 0xffff;
                if (staff) p.Act(roll % 3 == 0 ? "lean" : "", 4f + roll % 5);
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
