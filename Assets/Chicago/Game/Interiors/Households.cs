using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U006: the people of the buildings with floors, on their rounds: from a flat to the landing, down to the mail, out at
    /// the street door, home again. Each has a list of stops for the hour; where they are in it follows from the clock, so
    /// the house goes on without Danny and is found as it would be. While he is about they walk it out, floor by floor, and
    /// come and go only through a door, by the stairs or where he cannot see. Who is on another floor is not drawn or solid.
    /// </summary>
    public class Households
    {
        internal class Node { public int Level; public Vector2 At; public bool Hidden; public readonly List<int> Next = new(); }

        public class Tenant
        {
            public TenantData Data;
            public Person Body;
            public int Building, Level;
            /// <summary>How much of them Danny sees, 0 to 1.</summary>
            public float Shown;
            /// <summary>Behind a door, or out.</summary>
            public bool Hidden => Waiting && House.nodes[At].Hidden;
            internal House House;
            internal Vector2 Pos;
            internal int Mode = -1, Stop, At, To;
            internal readonly List<int> Path = new();
            internal float Along, Wait, Fade, Aside, Facing, Greet, Fright;
            internal bool Waiting, Flee;
            internal Room SeenIn;
            internal string Does = "";
        }

        internal class House
        {
            public int Building;
            public Rect Rect;
            public Node[] nodes;
            public readonly Dictionary<string, int> Names = new();
            public readonly List<Tenant> Folk = new();
            public bool Awake;
        }

        const float FadeTime = .35f, Hello = 70f;
        readonly List<House> houses = new();
        readonly Rooms rooms;
        readonly Transform parent;
        readonly List<int> found = new();
        float dt;

        /// <summary>Somebody has been made: the game looks after what happens to them.</summary>
        public Action<Person> Made = _ => { };
        public Action<Person, string> Say = (_, _) => { };
        /// <summary>Feet on the stairs, a door on another floor: what, where, how loud.</summary>
        public Action<string, Vector2, float> Heard = (_, _, _) => { };

        public Households(Rooms rooms, HouseholdData[] data, Transform parent)
        {
            this.rooms = rooms;
            this.parent = new GameObject("Households").transform;
            this.parent.SetParent(parent, false);
            foreach (var d in data)
            {
                var hall = rooms.PlaceOf(d.hall).Plan;
                var h = new House { Building = hall.building, Rect = hall.building_rect, nodes = new Node[d.nodes.Count] };
                foreach (var n in d.nodes)
                {
                    h.nodes[h.Names.Count] = new Node { Level = n.Value.level, At = hall.building_rect.position + new Vector2(n.Value.x, n.Value.y), Hidden = n.Key[0] == '@' };
                    h.Names[n.Key] = h.Names.Count;
                }
                foreach (var w in d.ways)
                {
                    int a = h.Names[w[0]], b = h.Names[w[1]];
                    h.nodes[a].Next.Add(b);
                    h.nodes[b].Next.Add(a);
                }
                foreach (var t in d.folk) h.Folk.Add(new Tenant { Data = t, House = h, Building = h.Building });
                houses.Add(h);
            }
        }

        /// <summary>Everybody who has a body now.</summary>
        public IEnumerable<Tenant> All { get { foreach (var h in houses) foreach (var t in h.Folk) if (t.Body != null) yield return t; } }

        public Tenant Of(string id) { foreach (var h in houses) foreach (var t in h.Folk) if (t.Data.id == id) return t; return null; }

        /// <summary>A night begins, a game is loaded, Danny has slept: they are where the clock says.</summary>
        public void Reset()
        {
            foreach (var h in houses)
            {
                h.Awake = false;
                foreach (var t in h.Folk) if (t.Body != null) { t.Body.Revive(); t.Body.Active = false; t.Shown = t.Fade = t.Fright = 0; t.Flee = false; t.SeenIn = null; }
            }
        }

        // ------------------------------------------------------------------ their hours

        static int ModeAt(Tenant t, float minute, out float since)
        {
            for (int i = 0; i < t.Data.modes.Length; i++)
            {
                var m = t.Data.modes[i];
                for (int day = -1; day <= 1; day++)
                {
                    float at = minute + day * 1440f;
                    if (at < m.hours[0] || at >= m.hours[1]) continue;
                    since = at - m.hours[0];
                    return i;
                }
            }
            since = 0;
            return t.Data.modes.Length - 1;
        }

        /// <summary>The way from one node to another (breadth first: these are small houses).</summary>
        void Way(House h, int from, int to, List<int> path)
        {
            path.Clear();
            if (from == to) return;
            var before = new int[h.nodes.Length];
            Array.Fill(before, -1);
            before[from] = from;
            found.Clear();
            found.Add(from);
            for (int i = 0; i < found.Count && before[to] < 0; i++)
                foreach (int n in h.nodes[found[i]].Next)
                    if (before[n] < 0) { before[n] = found[i]; found.Add(n); }
            if (before[to] < 0) return;
            for (int n = to; n != from; n = before[n]) path.Add(n);
            path.Reverse();
        }

        float Length(House h, int from, List<int> path)
        {
            float l = 0;
            foreach (int n in path) { l += (h.nodes[n].At - h.nodes[from].At).magnitude; from = n; }
            return l;
        }

        int StopAt(Tenant t, int stop) => t.House.Names[t.Data.modes[t.Mode].stops[stop].node];

        /// <summary>Puts somebody where they would be at this minute, as if they had been at it all along.</summary>
        void Settle(Tenant t, float minute)
        {
            t.Mode = ModeAt(t, minute, out float since);
            var m = t.Data.modes[t.Mode];
            int n = m.stops.Length;
            float total = 0;
            for (int i = 0; i < n; i++)
            {
                Way(t.House, StopAt(t, i), StopAt(t, (i + 1) % n), t.Path);
                total += m.stops[i].wait + Length(t.House, StopAt(t, i), t.Path) / t.Data.pace;
            }
            if (m.hours[1] - m.hours[0] >= 1440f) since += (Simulation.Draw.Hash(t.Data.id, 7) & 0xffff) % total;
            float left = since % total;
            for (int i = 0; ; i = (i + 1) % n)
            {
                t.Stop = i;
                t.At = StopAt(t, i);
                t.Path.Clear();
                t.Along = 0;
                if (left < m.stops[i].wait) { Arrive(t); t.Wait = m.stops[i].wait - left; break; }
                left -= m.stops[i].wait;
                Way(t.House, t.At, StopAt(t, (i + 1) % n), t.Path);
                float walk = Length(t.House, t.At, t.Path) / t.Data.pace;
                if (left < walk) { t.Stop = (i + 1) % n; t.Waiting = false; Advance(t, left * t.Data.pace); break; }
                left -= walk;
            }
            t.Body.Place(t.Pos, t.Facing);
        }

        void Arrive(Tenant t)
        {
            var node = t.House.nodes[t.At];
            var stop = t.Data.modes[t.Mode].stops[t.Stop];
            t.Waiting = true;
            t.Wait = stop.wait;
            t.Does = stop.does ?? "";
            t.Level = node.Level;
            t.Pos = node.At;
            if (t.Flee) { t.Flee = false; t.Wait = 35f; t.Does = ""; }
            // to what they are here for: the stove, the mailboxes, the window
            var room = rooms.On(t.Building, node.Level, node.At);
            if (room == null) return;
            float best = 44f;
            foreach (var f in room.Data.furniture)
            {
                if (f.box == null && f.radius == null) continue;
                Vector2 q = MapMath.Rotate(node.At - f.pos, -f.rot), half = (f.box ?? Vector2.one * f.radius.Value * 2f) * .5f;
                Vector2 near = f.pos + MapMath.Rotate(new Vector2(Mathf.Clamp(q.x, -half.x, half.x), Mathf.Clamp(q.y, -half.y, half.y)), f.rot);
                float d = (near - node.At).magnitude;
                if (d < best && d > 1f) { best = d; t.Facing = MapMath.Angle(near - node.At); }
            }
        }

        /// <summary>On along the way by so much; arrives at its end.</summary>
        void Advance(Tenant t, float by)
        {
            var nodes = t.House.nodes;
            t.Along += by;
            while (t.Path.Count > 0)
            {
                var a = nodes[t.At];
                var b = nodes[t.Path[0]];
                Vector2 way = b.At - a.At;
                float l = way.magnitude;
                if (t.Along >= l)
                {
                    t.Along -= l;
                    t.At = t.Path[0];
                    t.Path.RemoveAt(0);
                    if (t.Flee) Hide(t);
                    continue;
                }
                t.Facing = MapMath.Angle(way);
                t.Pos = a.At + way * (t.Along / l);
                t.Level = t.Along < l * .5f ? a.Level : b.Level;
                return;
            }
            t.Along = 0;
            Arrive(t);
        }

        void Leave(Tenant t, int to)
        {
            Way(t.House, t.At, to, t.Path);
            t.Along = 0;
            t.Waiting = false;
            t.Does = "";
            if (t.Body.Gesture != "") t.Body.Gesture = "";
            if (t.Path.Count == 0) { Arrive(t); return; }
            var a = t.House.nodes[t.At];
            if (a.Hidden && a.Level != rooms.Level && rooms.Current?.Data.building == t.Building) Heard("house/door_upstairs", a.At, -14f);
        }

        // ------------------------------------------------------------------ every step

        public void Tick(float dt, float minute, Player player, string talking, bool playing)
        {
            this.dt = dt;
            rooms.Walkers.Clear();
            var danny = player.Danny;
            int inside = rooms.Current?.Data.building ?? -1, level = rooms.Level;
            foreach (var h in houses)
            {
                bool stands = rooms.Stands(h.Building);
                if (!stands)
                {
                    if (!h.Awake) continue;
                    h.Awake = false;
                    foreach (var t in h.Folk) if (t.Body != null) { t.Body.Active = false; t.Shown = t.Fade = 0; t.SeenIn = null; }
                    continue;
                }
                bool fresh = !h.Awake;
                h.Awake = true;
                foreach (var t in h.Folk)
                {
                    if (t.Body == null)
                    {
                        int seed = Simulation.Draw.Hash(t.Data.id, 1932);
                        t.Body = new Person(parent, t.Data.id, t.Data.look, Appearances.Pick(t.Data.look, t.Data.id, seed), seed) { Indoors = true };
                        Made(t.Body);
                    }
                    var p = t.Body;
                    if (fresh) Settle(t, minute);
                    bool about = !rooms.Away.Contains(t.Data.id);
                    if (p.Active != about) { p.Active = about; if (about) Settle(t, minute); }
                    if (!about) continue;
                    if (p.Down || p.Knocked > 0) p.Tick(dt);
                    else Step(t, minute, inside == h.Building, level, danny, player.GunOut, talking, playing);
                    p.Solid = inside == h.Building && t.Level == level && !t.Hidden;
                    if (!t.Waiting && !p.Down) rooms.Walkers.Add(new Rooms.Walker { Building = h.Building, Level = t.Level, At = t.Pos });
                }
            }
        }

        void Step(Tenant t, float minute, bool here, int level, Person danny, bool armed, string talking, bool playing)
        {
            var p = t.Body;
            bool same = here && t.Level == level && t.Shown > .5f && !t.Hidden;
            Vector2 d = danny.Pos - p.Pos;
            if (talking == t.Data.id)
            {
                if (p.Gesture != "talk") p.Act("talk", -1f);
                p.Guide(p.Pos, MapMath.Angle(d), dt);
                return;
            }
            if (p.Gesture == "talk" && p.GestureFor < 0) p.Gesture = "";
            int was = t.Level, mode = ModeAt(t, minute, out _);
            t.Fright = Mathf.Max(0, t.Fright - dt);
            if (t.Waiting)
            {
                t.Wait -= dt;
                if (mode != t.Mode && t.Fright <= 0)
                {
                    // the hour has come for something else
                    t.Mode = mode;
                    t.Stop = 0;
                    Leave(t, StopAt(t, 0));
                }
                else if (t.Wait <= 0)
                {
                    t.Stop = (t.Stop + 1) % t.Data.modes[t.Mode].stops.Length;
                    Leave(t, StopAt(t, t.Stop));
                }
                else if (t.Does != "" && p.Gesture == "") p.Act(t.Does, 3f + (Simulation.Draw.Hash(t.Data.id, (int)(t.Wait / 5f)) & 3));
            }
            // Danny in the way: they go round him, to their own right if there is room there, else to the left; else they wait
            bool blocked = same && !t.Waiting && d.magnitude < 34f && Vector2.Dot(d.normalized, MapMath.FromAngle(t.Facing)) > .2f;
            float aside = 0;
            if (blocked)
            {
                Vector2 right = MapMath.FromAngle(t.Facing + Mathf.PI * .5f);
                aside = Clear(t.Pos + right * 9f) ? 9f : Clear(t.Pos - right * 9f) ? -9f : 0;
            }
            t.Aside = Mathf.MoveTowards(t.Aside, aside, dt * 40f);
            if (!t.Waiting && !(blocked && aside == 0 && d.magnitude < 24f && t.Fright <= 0))
            {
                Advance(t, t.Data.pace * (t.Fright > 0 ? 2.4f : 1f) * dt);
                if (was != t.Level && here && was != level) Heard("house/footsteps", t.Pos, -16f);
            }
            Vector2 at = t.Pos + MapMath.FromAngle(t.Facing + Mathf.PI * .5f) * t.Aside;
            bool notice = same && t.Waiting && d.magnitude < 60f && t.Does == "";
            p.Running = t.Fright > 0;
            p.Guide(at, notice ? MapMath.Angle(d) : t.Facing, dt);
            // a word in passing, once in a while
            t.Greet -= dt;
            if (!playing || !same || armed || t.Greet > 0 || t.Fright > 0 || talking != null || d.magnitude > Hello) return;
            t.Greet = 75f;
            string line = Conversations.Passing(t.Data.id, minute);
            if (line != null) Say(p, line);
        }

        static bool Clear(Vector2 at) => Physics2D.OverlapCircle(Map.ToUnity(at), (Person.Radius - 1f) * Map.Unit, PhysicsLayers.WorldMask) == null;

        /// <summary>A shot in the house: they get behind the nearest door (whoever is between two places, from the next one on).</summary>
        public void Startle(Vector2 at)
        {
            foreach (var h in houses)
            {
                if (!h.Awake || !h.Rect.Contains(at)) continue;
                foreach (var t in h.Folk)
                {
                    if (t.Body == null || t.Body.Down || t.Hidden || !t.Body.Active) continue;
                    t.Fright = 30f;
                    t.Flee = true;
                    if (!t.Waiting) continue;
                    t.Waiting = false;
                    t.Does = t.Body.Gesture = "";
                    t.Along = 0;
                    Hide(t);
                }
            }
        }

        void Hide(Tenant t)
        {
            int best = t.At;
            float near = float.MaxValue;
            for (int n = 0; n < t.House.nodes.Length; n++)
            {
                if (!t.House.nodes[n].Hidden) continue;
                Way(t.House, t.At, n, t.Path);
                if (t.Path.Count == 0 && n != t.At) continue;
                float l = Length(t.House, t.At, t.Path);
                if (l < near) { near = l; best = n; }
            }
            Way(t.House, t.At, best, t.Path);
        }

        // ------------------------------------------------------------------ pictures

        public void Draw(CityView city, CityCamera camera, LightField light, float dt)
        {
            foreach (var h in houses)
                foreach (var t in h.Folk)
                {
                    var p = t.Body;
                    if (p == null || !p.Active) continue;
                    // a room that shows, with them in it; stepping out of it they fade as it stood
                    var room = h.Awake ? rooms.On(t.Building, t.Level, t.Pos) : null;
                    bool seen = room != null && room.Alpha > 0;
                    if (seen) t.SeenIn = room;
                    t.Fade = Mathf.MoveTowards(t.Fade, seen ? 1f : 0f, dt / FadeTime);
                    t.Shown = t.SeenIn == null ? 0 : t.Fade * t.SeenIn.Alpha;
                    if (t.Shown <= 0) { p.Show(false); t.SeenIn = seen ? t.SeenIn : null; continue; }
                    p.Alpha = t.Shown;
                    p.Rise = 0;
                    p.Show(true);
                    p.Draw(city, camera, light);
                }
        }
    }
}
