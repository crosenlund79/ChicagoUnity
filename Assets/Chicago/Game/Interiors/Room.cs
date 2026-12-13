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
        public readonly Dictionary<string, Person> People = new();
        public bool Inside;
        public float Alpha { get; private set; } = -1f;
        readonly Transform root;
        readonly List<MeshRenderer> host, own;
        readonly List<SpriteRenderer> sprites = new();
        readonly List<Leaf> leaves = new();
        readonly MaterialPropertyBlock block = new();
        readonly MaterialPropertyBlock hostBlock = new();

        public Room(InteriorData data, CityView city, Transform parent)
        {
            Data = data;
            root = new GameObject("Room " + data.id).transform;
            root.SetParent(parent, false);
            host = city.Hosts[data.building];
            var solids = new GameObject("Solids").transform;
            solids.SetParent(parent, false);
            foreach (var b in SolidBoxes()) CityView.Box(solids, b.center, b.size);
            foreach (var f in data.furniture)
                if (f.box != null) CityView.Box(solids, f.pos, f.box.Value, f.rot);
                else if (f.radius > 0) CityView.Circle(solids, f.pos, f.radius.Value);
            own = Build(city.Data.buildings[data.building]);
            DoorLights(city, parent);
            foreach (var p in data.people)
            {
                int seed = (data.id + p.id).GetHashCode();
                var w = new Person(root, p.id, p.look, Appearances.Pick(p.look, p.id, seed), seed);
                foreach (var f in data.furniture)
                    if (Seats.Contains(f.kind.Substring(f.kind.LastIndexOf('/') + 1)) && (f.pos - p.pos).magnitude < 10f) w.Seated = true;
                w.Place(p.pos, p.facing);
                People[p.id] = w;
            }
            Fade(0);
        }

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
        List<Rect> SolidBoxes()
        {
            var list = WallBoxes();
            Rect b = Data.building_rect, r = Data.room;
            if (r.yMin > b.yMin) list.Add(Rect.MinMaxRect(b.xMin, b.yMin, b.xMax, r.yMin));
            if (r.yMax < b.yMax) list.Add(Rect.MinMaxRect(b.xMin, r.yMax, b.xMax, b.yMax));
            if (r.xMin > b.xMin) list.Add(Rect.MinMaxRect(b.xMin, r.yMin, r.xMin, r.yMax));
            if (r.xMax < b.xMax) list.Add(Rect.MinMaxRect(r.xMax, r.yMin, b.xMax, r.yMax));
            return list;
        }

        public Vector2 DoorCentre(DoorData d)
        {
            Rect r = Data.room;
            if (d.side.y < 0) return new Vector2(d.at, r.yMin + Wall * .5f);
            if (d.side.y > 0) return new Vector2(d.at, r.yMax - Wall * .5f);
            return new Vector2(d.side.x < 0 ? r.xMin + Wall * .5f : r.xMax - Wall * .5f, d.at);
        }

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

        List<MeshRenderer> Build(BuildingData building)
        {
            var batch = new MeshBatch();
            float[] flat = { 0, 0, 0, 0 };
            string own = Data.id;
            Material M(string tex, Lit lit = Lit.Street, bool add = false) => Art.World(tex ?? "", tex == null ? Texture2D.whiteTexture : Art.Texture(tex), lit, Glow.Always, add, false, own);
            void Fill(Rect r, int order, Color c) => batch.Quad(M(null), order, root, Corners(r), flat, null, new[] { c });

            // the building cut open: its roof's material, dark, with the room in it
            var c = Corners(building.rect);
            batch.Quad(M(building.roof), Z.Order(Z.Decal, 5), root, c, flat, System.Array.ConvertAll(c, p => p / 256f), new[] { building.tint * new Color(.62f, .62f, .7f) });
            Fill(Map.Grow(building.rect, 0), Z.Order(Z.Decal, 6), new Color(.085f, .07f, .065f, .35f));
            Rect inner = Map.Grow(Data.room, -Wall * .5f);
            float tile = Art.Spec(Data.floor)?.tile_world_size ?? 128f;
            var f = Corners(inner);
            batch.Quad(M(Data.floor), Z.Order(Z.Decal + 1, 10), root, f, flat, System.Array.ConvertAll(f, p => p / tile), new[] { Color.white });
            Color dark = new(0, 0, 0, .55f), clear = new(0, 0, 0, 0);
            foreach (var box in WallBoxes())
            {
                var a = Corners(box);
                var o = Corners(Map.Grow(box, 16f));
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    batch.Quad(M(null, Lit.Unlit), Z.Order(Z.Decal + 2, 10), root, new[] { a[i], a[j], o[j], o[i] }, flat, null, new[] { dark, dark, clear, clear });
                }
                Fill(box, Z.Order(Z.Prop + 4), new Color(.42f, .33f, .26f));
                Fill(Map.Grow(box, -1f), Z.Order(Z.Prop + 4, 1), new Color(.17f, .13f, .11f));
            }
            foreach (var l in Data.lamps)
                batch.Sprite(M("fx/glow", Lit.Unlit, true), Z.Order(Z.RaisedGlow), root, l.pos, Vector2.one * 70f, 0, 0, new Color(l.color.r, l.color.g, l.color.b, .35f));
            foreach (var item in Data.furniture)
                batch.Sprite(M(item.kind), Z.Order(Z.Prop + item.z), root, item.pos, Art.Size(item.kind), item.rot, 0, Color.white);

            foreach (var d in Data.doors) Door(DoorCentre(d), d.side, d.width, !d.inner);   // the rooms behind stay shut for now
            foreach (var p in Data.partitions)
            {
                bool across = Mathf.Abs(p.a.y - p.b.y) < .01f;
                Vector2 side = across ? new Vector2(0, 1) : new Vector2(1, 0);
                if (p.door_at != null) Door(across ? new Vector2(p.door_at.Value, p.a.y) : new Vector2(p.a.x, p.door_at.Value), side, p.door_width, true);
                if (p.shut_at != null) Door(across ? new Vector2(p.shut_at.Value, p.a.y) : new Vector2(p.a.x, p.shut_at.Value), side, p.door_width, false);
            }
            return batch.Build();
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

        /// <summary>Warm light on the pavement before every door one can walk through.</summary>
        void DoorLights(CityView city, Transform parent)
        {
            var batch = new MeshBatch();
            foreach (var d in Data.doors)
                if (!d.inner)
                    batch.Sprite(Art.World("fx/glow", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.LightPool, 1), parent, Outside(d, 16f), new Vector2(d.width * 3f, 64f),
                        MapMath.Angle(MapMath.Orthogonal(d.side)), 0, new Color(1, .72f, .42f, .6f));
            batch.Build();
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

        /// <summary>The roof over this building, taken off as far as its most open room.</summary>
        public void OpenHost(float open)
        {
            hostBlock.SetColor(ColorId, new Color(1, 1, 1, 1f - open));
            foreach (var r in host)
            {
                r.enabled = open < 1f;
                if (open > 0) r.SetPropertyBlock(hostBlock);
                else r.SetPropertyBlock(null);
            }
        }

        public void Draw(CityView city, CityCamera camera, LightField light, Person danny, float dt, bool atOnce)
        {
            float target = Inside ? 1f : 0f;
            Fade(atOnce ? target : Mathf.MoveTowards(Alpha, target, dt / FadeTime));
            if (Alpha <= 0)
            {
                foreach (var p in People.Values) p.Show(false);
                return;
            }
            foreach (var l in Data.lamps) light.Add(l.pos, l.radius, l.color, l.energy * Alpha);
            foreach (var p in People.Values) { p.Show(true); p.Draw(city, camera, light); }
            foreach (var d in leaves)
            {
                bool near = danny.Active && (danny.Pos - d.At).magnitude <= DoorReach;
                d.T = Mathf.MoveTowards(d.T, near ? 1f : 0f, dt * 4f);
                d.Node.localRotation = Map.Rotation(MapMath.LerpAngle(d.Closed, d.Open, MapMath.Smooth(0, 1, d.T)));
            }
        }

        public void Tick(float dt) { foreach (var p in People.Values) p.Tick(dt); }

        /// <summary>The one being talked to turns to Danny; everyone else minds their own business.</summary>
        public void Face(string id, Vector2? at)
        {
            foreach (var p in Data.people)
                People[p.id].AimPoint = p.id == id && at != null ? at.Value : p.pos + MapMath.FromAngle(p.facing) * 50f;
        }

        public void ResetPeople()
        {
            foreach (var p in Data.people) { People[p.id].Revive(); People[p.id].Place(p.pos, p.facing); }
        }
    }
}
