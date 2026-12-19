using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// The city's streets as a net of crossings for a driver with somewhere to be (U002.5): every junction a node, joined
    /// along the streets that run between them, with the right-hand lane of each. Built once from the city's data.
    /// </summary>
    public class RoadGraph
    {
        public readonly Vector2[] Nodes;
        readonly List<(int to, float lane)>[] links;

        public RoadGraph(DistrictData all)
        {
            var nodes = new List<Vector2>();
            foreach (var j in all.junctions) if (!nodes.Exists(n => (n - j.center).sqrMagnitude < 400f)) nodes.Add(j.center);
            Nodes = nodes.ToArray();
            links = new List<(int, float)>[Nodes.Length];
            for (int i = 0; i < links.Length; i++) links[i] = new List<(int, float)>();
            // one street runs on through the districts as several rectangles: those sharing its line are one street
            var lines = new Dictionary<(bool, int, int), List<Rect>>();
            foreach (var s in all.streets)
            {
                bool up = s.rect.height > s.rect.width;
                var key = up ? (true, Mathf.RoundToInt(s.rect.xMin), Mathf.RoundToInt(s.rect.xMax)) : (false, Mathf.RoundToInt(s.rect.yMin), Mathf.RoundToInt(s.rect.yMax));
                if (!lines.TryGetValue(key, out var list)) lines[key] = list = new List<Rect>();
                list.Add(s.rect);
            }
            foreach (var ((up, a, b), rects) in lines)
            {
                float lane = (b - a) * .5f * .36f;
                var on = new List<int>();
                for (int i = 0; i < Nodes.Length; i++)
                {
                    float cross = up ? Nodes[i].x : Nodes[i].y;
                    if (cross > a && cross < b && Covered(Nodes[i], rects)) on.Add(i);
                }
                on.Sort((p, q) => (up ? Nodes[p].y : Nodes[p].x).CompareTo(up ? Nodes[q].y : Nodes[q].x));
                for (int k = 0; k + 1 < on.Count; k++)
                {
                    int p = on[k], q = on[k + 1];
                    bool open = true;
                    float d = (Nodes[q] - Nodes[p]).magnitude;
                    for (float t = 30f; t < d && open; t += 30f) open = Covered(Vector2.Lerp(Nodes[p], Nodes[q], t / d), rects);
                    if (!open) continue;
                    links[p].Add((q, lane));
                    links[q].Add((p, lane));
                }
            }
        }

        static bool Covered(Vector2 p, List<Rect> rects)
        {
            foreach (var r in rects) if (Map.Grow(r, 4f).Contains(p)) return true;
            return false;
        }

        public int Links(int node) => links[node].Count;
        public int Neighbour(int node, int k) => links[node][k].to;

        /// <summary>
        /// The crossing ahead of somebody driving: the one at the end of the street they are in, the way they face. U010.5: by
        /// distance alone a long block gave a crossing of the next street, and trucks set off for it through the yards and stuck.
        /// Off the streets it is the nearest one ahead (one behind costs them a long way round).
        /// </summary>
        public int Ahead(Vector2 p, float heading)
        {
            int best = -1;
            float bestCost = float.MaxValue;
            Vector2 f = MapMath.FromAngle(heading);
            for (int i = 0; i < Nodes.Length; i++)
                foreach (var (m, lane) in links[i])
                {
                    Vector2 dir = (Nodes[m] - Nodes[i]).normalized, side = Right(dir) * lane;
                    float off = (MapMath.ClosestOnSegment(p, Nodes[i] + side, Nodes[m] + side) - p).magnitude, cost = off + (1f - Vector2.Dot(dir, f)) * 130f;
                    if (off > 130f || Vector2.Dot(Nodes[m] - p, dir) < 30f) continue;
                    if (cost < bestCost) { bestCost = cost; best = m; }
                }
            if (best >= 0) return best;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (links[i].Count == 0) continue;
                Vector2 d = Nodes[i] - p;
                float cost = d.magnitude + (Vector2.Dot(d, f) < 0 ? 900f : 0) + Mathf.Abs(Vector2.Dot(d, MapMath.Orthogonal(f))) * 2f;
                if (cost < bestCost) { bestCost = cost; best = i; }
            }
            return best;
        }

        public int Nearest(Vector2 p)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < Nodes.Length; i++)
            {
                float d = (Nodes[i] - p).sqrMagnitude;
                if (links[i].Count > 0 && d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>The cheapest way from one crossing to another, never turning straight back on the way it came.</summary>
        public List<int> Path(int from, int to, int cameFrom = -1)
        {
            var cost = new float[Nodes.Length];
            var back = new int[Nodes.Length];
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; back[i] = -1; }
            cost[from] = 0;
            var open = new List<int> { from };
            var done = new bool[Nodes.Length];
            while (open.Count > 0)
            {
                int best = 0;
                for (int k = 1; k < open.Count; k++) if (cost[open[k]] < cost[open[best]]) best = k;
                int n = open[best];
                open.RemoveAt(best);
                if (done[n]) continue;
                done[n] = true;
                if (n == to) break;
                foreach (var (m, _) in links[n])
                {
                    if (n == from && m == cameFrom) continue;
                    float c = cost[n] + (Nodes[m] - Nodes[n]).magnitude + 60f;   // every crossing slows a driver
                    if (c < cost[m]) { cost[m] = c; back[m] = n; open.Add(m); }
                }
            }
            if (cost[to] == float.MaxValue) return null;
            var path = new List<int>();
            for (int n = to; n != -1; n = back[n]) path.Add(n);
            path.Reverse();
            return path;
        }

        public float LaneOf(int a, int b)
        {
            foreach (var (m, lane) in links[a]) if (m == b) return lane;
            return 40f;
        }

        /// <summary>Somewhere on from b that is not back to a: straight on if the street goes on.</summary>
        public int Onward(int a, int b, System.Random rng)
        {
            Vector2 d = (Nodes[b] - Nodes[a]).normalized;
            int best = -1;
            float bestScore = float.MinValue;
            foreach (var (m, _) in links[b])
            {
                if (m == a) continue;
                float score = Vector2.Dot((Nodes[m] - Nodes[b]).normalized, d) + (float)rng.NextDouble() * .8f;
                if (score > bestScore) { bestScore = score; best = m; }
            }
            return best >= 0 ? best : a;
        }

        /// <summary>A crossing-to-crossing path as points a driver can follow, in the right-hand lane round every corner.</summary>
        public Vector2[] Lanes(Vector2 start, List<int> path)
        {
            var points = new List<Vector2> { start };
            // U010.5: from off the street into its lane first, not straight across whatever lies between
            if (path.Count > 0)
            {
                Vector2 nearest = start;
                float off = float.MaxValue, street = float.MaxValue;
                foreach (var (m, _) in links[path[0]])
                {
                    street = Mathf.Min(street, (MapMath.ClosestOnSegment(start, Nodes[m], Nodes[path[0]]) - start).magnitude);
                    Vector2 dir = (Nodes[path[0]] - Nodes[m]).normalized, side = Right(dir) * LaneOf(m, path[0]);
                    Vector2 c = MapMath.ClosestOnSegment(start, Nodes[m] + side, Nodes[path[0]] + side - dir * 60f);
                    float d = (c - start).magnitude;
                    if (d < off) { off = d; nearest = c + dir * Mathf.Min(d, 60f); }
                }
                if (street > 130f && off < 900f) points.Add(nearest);
            }
            for (int k = 0; k < path.Count; k++)
            {
                Vector2 node = Nodes[path[k]];
                Vector2 into = (node - (k == 0 ? points[^1] : Nodes[path[k - 1]])).normalized;
                float laneIn = k == 0 ? (path.Count > 1 ? LaneOf(path[0], path[1]) : 40f) : LaneOf(path[k - 1], path[k]);
                if (k == path.Count - 1) { points.Add(node + Right(into) * laneIn); break; }
                Vector2 outof = (Nodes[path[k + 1]] - node).normalized;
                float laneOut = LaneOf(path[k], path[k + 1]);
                if (Vector2.Dot(into, outof) > .7f) points.Add(node + Right(outof) * laneOut);
                else points.Add(node + Right(into) * laneOut + Right(outof) * laneIn);
            }
            return points.ToArray();
        }

        /// <summary>The right hand of somebody facing that way (map space: y runs south).</summary>
        public static Vector2 Right(Vector2 d) => new(-d.y, d.x);
    }

    /// <summary>
    /// U002.5: armed crews in cars, a driver and a gunner. They come out of sight, find their mark through the streets,
    /// slow as they pass and shoot from the window, go round for another pass, and get away. They give up when hurt,
    /// out of rounds or stopped, and bail out of a car that will not go. Nobody in ordinary traffic does this: a crew
    /// comes only when the game sends one (Danny has killed in the street; a dev scenario).
    /// </summary>
    public class DriveBys
    {
        public enum States { Hunting, Passing, Leaving, Escaping, OnFoot, Gone }

        public class Mark
        {
            public string Name;
            public Person Person;
            public Car Car;
            public Func<Vector2> Where;
            public Func<bool> Done;
            public Vector2 Pos => Where();
        }

        public class Crew
        {
            public Car Car;
            public Person Driver, Gunner;
            public Mark Target;
            public TrafficDriver Route;
            public States State;
            public int Passes, Wanted, Last = -1, End;
            public float Since, Plan, Burst, Life, Calm;
            /// <summary>Rounds fired on this pass: a gunner lets go of a few, not the whole magazine.</summary>
            public int Fired;
            public string Name;
            public bool Seen;
        }

        const float Range = 430f, Pass = 520f, Away = 1500f, Patience = 170f, PassSpeed = 125f;

        public readonly List<Crew> Crews = new();
        /// <summary>A crew came, opened fire, gave up: for the incident record, the HUD and the smoke tests.</summary>
        public event Action<Crew, string> Did;

        readonly RoadGraph roads;
        readonly Gunfire gunfire;
        readonly StreetLife life;
        readonly Transform parent;
        readonly VehicleData sedan;
        readonly System.Random rng = new(19320525);
        readonly List<Obstacle> ahead = new();
        readonly GunRules pistol = CityFiles.Load<GunRules>("pistol");
        readonly Func<Rect> view;
        int made;

        public DriveBys(DistrictData all, Transform parent, Dictionary<string, VehicleData> vehicles, Gunfire gunfire, StreetLife life, Func<Rect> view)
        {
            roads = new RoadGraph(all);
            this.parent = parent;
            this.gunfire = gunfire;
            this.life = life;
            this.view = view;
            sedan = vehicles["sedan"];
            gunfire.Struck += (shooter, what, at) =>
            {
                // shot at: a crew turns on whoever did it
                foreach (var c in Crews)
                    if (what == c.Car && shooter != null && shooter != c.Gunner && c.Target.Person != shooter && c.State is States.Hunting or States.Leaving && c.Passes < c.Wanted)
                    {
                        c.Target = Of(shooter, shooter.Id == "danny" ? "Danny" : "who shot at them");
                        Did?.Invoke(c, "turns on " + c.Target.Name);
                    }
            };
            gunfire.Occupant += (car, left, at, dir, shooter) =>
            {
                foreach (var c in Crews)
                    if (c.Car == car && c.State != States.OnFoot) (left ? c.Driver : c.Gunner).HitByBullet(at, dir);
            };
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public RoadGraph Roads => roads;

        public static Mark Of(Person p, string name) => new() { Name = name, Person = p, Where = () => p.Pos, Done = () => p.Down || !p.Active };
        public static Mark Of(Car c, string name) => new() { Name = name, Car = c, Where = () => c.Pos, Done = () => !c.Active || c.Damage.Stage >= CarDamage.Wrecked };

        public void Clear()
        {
            foreach (var c in Crews) Remove(c);
            Crews.Clear();
        }

        // ------------------------------------------------------------------ sending a crew

        /// <summary>A crew comes for a mark, from a crossing out of sight some way off (or from a given place).</summary>
        public Crew Send(Mark target, string name, int passes = 2, Vector2? from = null)
        {
            Rect seen = Map.Grow(view(), 120f);
            int start = -1;
            if (from is { } f) start = roads.Nearest(f);
            else
            {
                float best = float.MaxValue;
                for (int i = 0; i < roads.Nodes.Length; i++)
                {
                    if (roads.Links(i) == 0) continue;
                    float d = (roads.Nodes[i] - target.Pos).magnitude, cost = Mathf.Abs(d - 1100f) + (seen.Contains(roads.Nodes[i]) ? 5000f : 0) + R(0, 300f);
                    foreach (var other in Crews) if ((other.Car.Pos - roads.Nodes[i]).magnitude < 300f) cost += 3000f;
                    if (cost < best) { best = cost; start = i; }
                }
            }
            if (start < 0) return null;
            var path = roads.Path(start, roads.Nearest(target.Pos));
            int next = path != null && path.Count > 1 ? path[1] : roads.Onward(start, start, rng);
            Vector2 d0 = (roads.Nodes[next] - roads.Nodes[start]).normalized;
            Vector2 at = roads.Nodes[start] + d0 * 70f + RoadGraph.Right(d0) * roads.LaneOf(start, next);
            int seed = 7100 + made * 13;
            var c = new Crew
            {
                Car = new Car(parent, sedan, 1 + made % 4, at, MapMath.Angle(d0), "crew"),
                Driver = Seat("characters/gangster", seed),
                Gunner = Seat("characters/gangster_armed", seed + 1),
                Target = target, Wanted = passes, Name = name, Last = start
            };
            made++;
            life.Flow.Made(c.Car);
            c.Gunner.Gun = new Gun(pistol) { Spare = 21 };
            c.Gunner.Gun.Draw();
            c.Car.Driven = true;
            c.Car.Occupant = c.Driver;
            c.Car.Companion = c.Gunner;
            c.Car.Model.Velocity = d0 * 90f;
            Crews.Add(c);
            life.Extra.Add(c.Car);
            life.Flow.Changed = true;
            Plan(c);
            Did?.Invoke(c, $"sent after {target.Name}");
            return c;
        }

        Person Seat(string look, int seed)
        {
            var p = new Person(parent, "crew", look, Appearances.Pick(look, null, seed), seed);
            p.Active = false;   // in the car: no body in the street
            return p;
        }

        void Remove(Crew c)
        {
            life.Extra.Remove(c.Car);
            life.Flow.Changed = true;
            c.Car.Active = false;
            c.Car.Destroy();
            c.Driver.Destroy();
            c.Gunner.Destroy();
        }

        // ------------------------------------------------------------------ finding the way

        /// <summary>
        /// The pass: the street beside the mark, driven so the mark is on the gunner's side (the right), and on to the next
        /// crossing past it to get clear. Leaving: anywhere well away.
        /// </summary>
        void Plan(Crew c)
        {
            c.Plan = 2.5f;
            int from = roads.Ahead(c.Car.Pos, c.Car.Heading);
            List<int> path = null;
            if (c.State is States.Hunting or States.Passing)
            {
                Vector2 t = c.Target.Pos;
                // the street piece nearest the mark
                int a = -1, b = -1;
                float best = float.MaxValue;
                for (int i = 0; i < roads.Nodes.Length; i++)
                    for (int k = 0; k < roads.Links(i); k++)
                    {
                        int j = roads.Neighbour(i, k);
                        float d = (MapMath.ClosestOnSegment(t, roads.Nodes[i], roads.Nodes[j]) - t).magnitude;
                        // the mark on the right going i -> j
                        Vector2 dir = (roads.Nodes[j] - roads.Nodes[i]).normalized;
                        if (Vector2.Dot(t - roads.Nodes[i], RoadGraph.Right(dir)) < 0) d += 60f;
                        if (d < best) { best = d; a = i; b = j; }
                    }
                if (a < 0) return;
                // U010.5: in that street already, the right way and short of the mark: straight on past, not round the block to come again
                Vector2 on = (roads.Nodes[b] - roads.Nodes[a]).normalized, me = c.Car.Pos;
                bool along = from == b && Vector2.Dot(on, MapMath.FromAngle(c.Car.Heading)) > .7f && Vector2.Dot(t - me, on) > 0
                    && (MapMath.ClosestOnSegment(me, roads.Nodes[a], roads.Nodes[b]) - me).magnitude < 130f;
                if (along) path = new List<int> { b, roads.Onward(a, b, rng) };
                else path = from == a ? new List<int> { a } : roads.Path(from, a, c.Last);
                if (!along && (path == null || (path.Count > 1 && path[1] == b && from != a))) path = roads.Path(from, a);
                if (path == null) return;
                if (!along)
                {
                    if (path[^1] != a) path.Add(a);
                    path.Add(b);
                    path.Add(roads.Onward(a, b, rng));
                }
            }
            else
            {
                Vector2 t = c.Target.Pos;
                int far = -1;
                float best = float.MinValue;
                for (int i = 0; i < roads.Nodes.Length; i++)
                {
                    if (roads.Links(i) == 0) continue;
                    float d = (roads.Nodes[i] - t).magnitude, score = -Mathf.Abs(d - 2000f) + R(0, 400f);
                    if (score > best) { best = score; far = i; }
                }
                path = roads.Path(from, far, c.Last);
                if (path == null) return;
            }
            c.Route = new TrafficDriver(roads.Lanes(c.Car.Pos, path), 0);
            c.End = c.Route.Route.Length - 1;
        }


        // ------------------------------------------------------------------ every step

        /// <summary>Before the street moves: where each crew drives, and whether the gunner fires.</summary>
        public void Tick(float dt, Vector2 danny)
        {
            Rect sight = Map.Grow(view(), 200f);
            for (int i = Crews.Count - 1; i >= 0; i--)
            {
                var c = Crews[i];
                c.Since += dt;
                c.Seen |= sight.Contains(c.Car.Pos);
                if (c.State == States.OnFoot) { Walk(c, dt, sight); }
                else Drive(c, dt);
                bool gone = c.State == States.Gone || (c.State is States.Escaping or States.OnFoot && !sight.Contains(c.Car.Pos) && !Visible(c, sight) && c.Since > 6f
                    && ((c.Car.Pos - danny).magnitude > 1200f || c.State == States.OnFoot && (Where(c) - danny).magnitude > 900f));
                if (c.Since > Patience + 120f) gone = !sight.Contains(c.Car.Pos);
                if (gone)
                {
                    // a car left wrecked stays where it is for the night; the crew does not
                    if (c.Car.Damage.EngineDead) { life.Extra.Remove(c.Car); life.Wrecks.Add(c.Car); c.Car.Driven = false; c.Car.Occupant = null; c.Driver.Destroy(); c.Gunner.Destroy(); }
                    else Remove(c);
                    Crews.RemoveAt(i);
                    Did?.Invoke(c, "gone");
                }
            }
        }

        static Vector2 Where(Crew c) => c.Gunner.Active ? c.Gunner.Pos : c.Car.Pos;
        static bool Visible(Crew c, Rect sight) => (c.Gunner.Active && !c.Gunner.Down && sight.Contains(c.Gunner.Pos)) || (c.Driver.Active && !c.Driver.Down && sight.Contains(c.Driver.Pos));

        void Drive(Crew c, float dt)
        {
            var car = c.Car;
            bool driverOk = !c.Driver.Down, gunnerOk = !c.Gunner.Down;
            if (!driverOk) { car.Release(); car.Brake = car.Speed > 1f && c.Since % 2f < 1f; Escape(c, "driver shot"); return; }
            if (car.Damage.EngineDead && car.Speed < 25f) { BailOut(c); return; }
            Vector2 t = c.Target.Pos;
            float dist = (t - car.Pos).magnitude;
            if (c.State is States.Hunting or States.Passing or States.Leaving)
            {
                if (c.Target.Done()) Escape(c, c.Target.Name + " is down");
                else if (!gunnerOk) Escape(c, "gunner shot");
                else if (c.Gunner.Gun.Ammo == 0 && c.Gunner.Gun.Spare == 0) Escape(c, "out of rounds");
                else if (c.Since > Patience) Escape(c, "gives it up");
                else if (car.Damage.Stage >= CarDamage.Wrecked) Escape(c, "car shot up");
            }
            switch (c.State)
            {
                case States.Hunting:
                    if (dist < Pass) c.State = States.Passing;
                    break;
                case States.Passing:
                    // past the mark and clear: that was one pass
                    if (dist > Pass + 80f && Vector2.Dot(t - car.Pos, MapMath.FromAngle(car.Heading)) < 0)
                    {
                        c.Passes++;
                        c.Fired = 0;
                        c.State = c.Passes >= c.Wanted ? States.Escaping : States.Leaving;
                        c.Calm = 4f;
                        if (c.State == States.Escaping) { Did?.Invoke(c, "makes off"); Plan(c); }
                    }
                    break;
                case States.Leaving:
                    c.Calm -= dt;
                    if (c.Calm <= 0) { c.State = States.Hunting; Plan(c); }
                    break;
            }
            // on along the way; at the end of it a new one
            c.Plan -= dt;
            if (c.Route == null || c.Route.Next == 0 || (c.Route.Next >= c.End && (car.Pos - c.Route.Route[c.End]).magnitude < 60f)
                || (c.Plan <= 0 && c.State == States.Hunting))
            {
                if (c.Route != null && c.Route.Next >= c.End) c.Last = roads.Nearest(c.Route.Route[Mathf.Max(0, c.End - 1)]);
                if (c.State == States.Escaping && c.Route != null && c.Route.Next >= c.End) c.State = States.Gone;
                else Plan(c);
            }
            if (c.Route == null) { car.Hold(); return; }
            life.Obstacles(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead);
            if (c.State == States.Escaping) ahead.RemoveAll(o => o.Owner is Person);   // they do not stop for people now
            c.Route.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead, car, false, out car.Steer, out car.Throttle, out car.Brake);
            car.Steer *= car.Damage.FailureSteer;
            if (c.State == States.Passing && car.Speed > PassSpeed) { car.Throttle = false; car.Brake = car.Speed > PassSpeed + 30f; }
            if (c.State == States.Escaping && !car.Brake) car.Throttle = true;
            if (car.Damage.EngineDead) car.Throttle = false;
            Shoot(c, dt);
        }

        /// <summary>The gunner fires when the mark is in reach, on a side a window gives, and the street is open between.</summary>
        void Shoot(Crew c, float dt)
        {
            var g = c.Gunner;
            var gun = g.Gun;
            foreach (var e in gun.Step(dt)) if (e == GunEvent.Fired) Fire(c);
            if (gun.State == Gun.States.Ready && gun.Ammo == 0) gun.StartReload();
            if (c.State is not (States.Passing or States.Hunting or States.Leaving) || c.Target.Done()) return;
            Vector2 t = c.Target.Pos;
            if ((t - c.Car.Pos).magnitude > Range || !Arc(c.Car, t, out var window, out _) || Blocked(window, t)) { c.Burst = 0; return; }
            c.Burst += dt;
            if (c.Fired < 4 && c.Burst > R(.35f, .8f)) gun.Trigger();   // a moment to bring the gun round, and a few rounds a pass
        }

        void Fire(Crew c)
        {
            Vector2 t = c.Target.Pos;
            Arc(c.Car, t, out var window, out float penalty);
            float speed = c.Car.Speed / Mathf.Max(1f, c.Car.Type.@params.max_speed);
            // they lead a moving mark a little, and a moving car throws the shot as it does Danny's
            Vector2 lead = (c.Target.Car?.Model.Velocity ?? c.Target.Person?.Velocity ?? Vector2.zero) * .12f;
            // as wild as Danny's from the wheel, and wilder at first: the gunner leans out as the car comes up
            gunfire.FireFrom(c.Gunner, c.Car, window, t + lead, 7f + penalty + 14f * speed + (c.Fired == 0 ? 6f : 0) + R(0, 3f));
            c.Fired++;
            if (c.Gunner.Gun.Ammo == 6) Did?.Invoke(c, "opens fire on " + c.Target.Name);
        }

        /// <summary>The gunner rides on the right, behind the driver's line: out of that window to the right, out of the back across the seat.</summary>
        public static bool Arc(Car c, Vector2 aim, out Vector2 window, out float penalty)
        {
            Vector2 local = MapMath.Rotate(aim - c.Pos, -c.Heading), half = c.Type.size * .5f;
            float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            bool right = angle > 0;
            window = c.Pos + MapMath.Rotate(new Vector2(-half.x * .1f, (right ? 1 : -1) * (half.y + 3f)), c.Heading);
            penalty = right ? 0 : 6f;
            float a = Mathf.Abs(angle);
            return right ? a >= 15f && a <= 168f : a >= 35f && a <= 150f;
        }

        static bool Blocked(Vector2 from, Vector2 to) =>
            Physics2D.Linecast(Map.ToUnity(from, 0), Map.ToUnity(to, 0), PhysicsLayers.WorldMask).collider != null;

        void Escape(Crew c, string why)
        {
            if (c.State is States.Escaping or States.OnFoot or States.Gone) return;
            c.State = States.Escaping;
            Did?.Invoke(c, "breaks off: " + why);
            Plan(c);
        }

        // ------------------------------------------------------------------ on foot

        void BailOut(Crew c)
        {
            c.State = States.OnFoot;
            c.Car.Release();
            c.Car.Driven = false;
            c.Car.Occupant = c.Car.Companion = null;
            Vector2 side = MapMath.Rotate(new Vector2(0, c.Car.Type.size.y * .5f + 16f), c.Car.Heading);
            foreach (var (p, s) in new[] { (c.Driver, -1f), (c.Gunner, 1f) })
            {
                if (p.Down) continue;
                p.Active = true;
                p.Place(c.Car.Pos + side * s, c.Car.Heading);
            }
            Did?.Invoke(c, "bail out of the car");
        }

        void Walk(Crew c, float dt, Rect sight)
        {
            Vector2 t = c.Target.Pos;
            foreach (var p in new[] { c.Driver, c.Gunner })
            {
                if (!p.Active || p.Down) continue;
                Vector2 away = (p.Pos - t).normalized;
                if (away.sqrMagnitude < .5f) away = Vector2.right;
                p.Move = away;
                p.Running = true;
                p.AimPoint = p.Pos + away * 50f;
                p.Tick(dt);
            }
            // the gunner turns and fires back while they run, if the mark is close
            var g = c.Gunner;
            if (g.Active && !g.Down)
            {
                foreach (var e in g.Gun.Step(dt)) if (e == GunEvent.Fired) gunfire.Fire(g, t);
                if (g.Gun.Ammo == 0) g.Gun.StartReload();
                if ((t - g.Pos).magnitude < 300f && !c.Target.Done() && !Blocked(g.Pos, t) && rng.NextDouble() < dt * 1.5f) { g.AimPoint = t; g.Gun.Trigger(); }
            }
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var c in Crews)
                foreach (var p in new[] { c.Driver, c.Gunner })
                    if (p.Active) p.Draw(city, camera, light);
                    else p.Show(false);
        }
    }
}
