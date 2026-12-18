using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>One of the ward's drivers, and the car while it is near enough to have a body.</summary>
    public class Motor
    {
        public Car Car;                 // null out of Danny's reach: then Roads drives it
        public TrafficDriver Driver;
        public TrafficData Spec;
        public VehicleData Type;
        public Vector2 Start;
        public float Panic;
        /// <summary>U008: seconds still to give way to an engine with its bell going, and to go slow past something in the road.</summary>
        public float Yield, Slow;
        /// <summary>Seconds it has stood still, and the seconds left of backing up.</summary>
        public float Waited, Back;
        /// <summary>Going round a car that stands in the lane: which, and for how long more at most.</summary>
        public Car Passing;
        public float Over;
        public bool Extra;
        public bool Runs(float minute) => Spec.hours == null || (minute >= Spec.hours[0] && minute < Spec.hours[1]);
    }

    /// <summary>
    /// The ward's traffic. Near Danny a car is a solid thing with a driver who looks ahead; further off it is a
    /// distance and a speed on its loop. It changes from one to the other out of sight, at the place and speed it had.
    /// </summary>
    public sealed class TrafficFlow : IDisposable
    {
        const float Near = 480f, Gone = 700f, Margin = 140f, Teleport = 600f;
        const int Pace = 4;

        public readonly List<Motor> Motors = new();
        /// <summary>A car was built: somebody must hear its knocks.</summary>
        public Action<Car> Made = _ => { };
        /// <summary>Cars came or went since this was last looked at.</summary>
        public bool Changed = true;

        readonly Roads roads;
        readonly DistrictData data;
        readonly int home;
        readonly Transform parent;
        readonly Dictionary<string, VehicleData> vehicles;
        readonly Dictionary<(string, int), Stack<Car>> garage = new();
        readonly Collider2D[] found = new Collider2D[1];
        Vector2 seenFrom;
        int step;
        bool closed;

        /// <param name="home">The first so many loops are the ward's own: the development figures count cars there.</param>
        public TrafficFlow(DistrictData data, int home, Transform parent, Dictionary<string, VehicleData> vehicles)
        {
            this.data = data;
            this.home = home;
            this.parent = parent;
            this.vehicles = vehicles;
            roads = new Roads(data.drive_loops);
            foreach (var set in new[] { data.traffic, data.day_traffic, data.extra_traffic }) foreach (var t in set) Add(t, false);
        }

        void Add(TrafficData t, bool extra)
        {
            var loop = data.drive_loops[t.loop];
            Motors.Add(new Motor
            {
                Extra = extra, Spec = t, Type = vehicles[t.type], Driver = new TrafficDriver(loop, t.segment) { Reach = Widening.On ? vehicles[t.type].@params.min_turn_radius * .85f : 0 },
                Start = Vector2.Lerp(loop[t.segment], loop[(t.segment + 1) % loop.Length], t.at)
            });
        }

        public int Running { get { int n = 0; foreach (var v in roads.All) if (v.On) n++; return n; } }

        /// <summary>More traffic than the ward has, spread over its loops (development only).</summary>
        void Flood()
        {
            Motors.RemoveAll(m => m.Extra);
            string[] types = { "sedan", "coupe", "taxi", "sedan", "bakery_van", "coupe" };
            int more = Stress.Cars - Motors.FindAll(m => m.Spec.loop < home).Count, loops = home;
            for (int i = 0; i < more; i++)
            {
                int loop = i % loops;
                float s = roads.Loops.Length(loop) * ((i / loops + .5f) / Mathf.CeilToInt(more / (float)loops));
                int k = roads.Piece(loop, s), from = roads.Loops.Start[loop] + k;
                float at = (s - roads.Loops.Along[from]) / Mathf.Max(1f, roads.Loops.Along[from + 1] - roads.Loops.Along[from]);
                Add(new TrafficData { type = types[i % types.Length], paint = i, loop = loop, segment = k, at = at }, true);
            }
        }

        // ------------------------------------------------------------------ who is out

        public void Reset(Rect view, float minute)
        {
            foreach (var m in Motors) PutAway(m);
            if (Stress.Cars > 0 || Motors.Exists(m => m.Extra)) Flood();
            closed = false;
            roads.Resize(Motors.Count);
            var all = roads.All;
            for (int i = 0; i < Motors.Count; i++)
            {
                var m = Motors[i];
                m.Panic = 0;
                all[i] = new Vehicle { Loop = m.Spec.loop, S = roads.Distance(m.Spec.loop, m.Spec.segment, m.Start), Pos = m.Start, On = m.Runs(minute) };
            }
            roads.Order();
            Exchange(view, true);
        }

        /// <summary>As many cars out as the hour calls for; they come and go out of sight.</summary>
        public void Count(Rect view, float minute, float activity)
        {
            if (closed) return;
            Rect sight = Map.Grow(view, Margin);
            var all = roads.All;
            int running = 0, have = 0;
            foreach (var m in Motors) if (m.Runs(minute)) running++;
            int want = Mathf.Clamp(Mathf.RoundToInt(running * (Stress.Cars > 0 ? 1f : activity)), Mathf.Min(1, running), running);
            for (int i = 0; i < Motors.Count; i++)
            {
                var v = all[i];
                if (v.On && !Motors[i].Runs(minute) && !sight.Contains(v.Pos)) { v.On = false; all[i] = v; }
                if (v.On) have++;
            }
            for (int i = 0; i < Motors.Count; i++)
            {
                var v = all[i];
                if (sight.Contains(v.Pos)) continue;
                if (have > want && v.On) { v.On = false; have--; }
                else if (have < want && !v.On && Motors[i].Runs(minute) && HasRoom(i)) { v.On = true; v.Speed = 0; have++; }
                all[i] = v;
            }
        }

        bool HasRoom(int i)
        {
            Vector2 p = roads.All[i].Pos;
            for (int k = 0; k < Motors.Count; k++) if (k != i && roads.All[k].On && (roads.All[k].Pos - p).sqrMagnitude < 110f * 110f * TrafficDriver.Size * TrafficDriver.Size) return false;
            return true;
        }

        // ------------------------------------------------------------------ near and far

        public void Tick(Rect view, float dt)
        {
            if (++step % Pace != 0) return;
            Exchange(view, (view.center - seenFrom).magnitude > Teleport);
            roads.Step(dt * Pace);
        }

        void Exchange(Rect view, bool anywhere)
        {
            seenFrom = view.center;
            Rect keep = Map.Grow(view, Gone), near = Map.Grow(view, Near), sight = Map.Grow(view, Margin);
            var all = roads.All;
            for (int i = 0; i < Motors.Count; i++)
            {
                var m = Motors[i];
                var v = all[i];
                if (m.Car != null)
                {
                    int route = m.Driver.Route.Length;
                    v.Pos = m.Car.Pos;
                    v.Heading = m.Car.Heading;
                    v.Speed = Mathf.Max(0, m.Car.Model.ForwardSpeed);
                    v.S = roads.Distance(v.Loop, (m.Driver.Next - 1 + route) % route, v.Pos);
                    if (!v.On || !keep.Contains(v.Pos)) { PutAway(m); v.Near = false; }
                }
                else if (v.On)
                {
                    bool here = near.Contains(v.Pos), hidden = anywhere || !sight.Contains(v.Pos);
                    v.Held = false;
                    if (here && hidden)
                    {
                        if (Build(m, v)) v.Near = true;
                        else v.Held = true;   // no room for it just now: it waits where nobody sees
                    }
                }
                all[i] = v;
            }
        }

        bool Build(Motor m, Vehicle v)
        {
            int piece = roads.Piece(v.Loop, v.S), k = roads.Loops.Start[v.Loop] + piece;
            float heading = MapMath.Angle(roads.Loops.Points[k + 1] - roads.Loops.Points[k]);
            float ahead = 20f + v.Speed * v.Speed / (2f * TrafficDriver.PlanBrake);
            Vector2 size = m.Type.size + new Vector2(ahead, 4f), centre = v.Pos + MapMath.FromAngle(heading) * ahead * .5f;
            if (Physics2D.OverlapBox(Map.ToUnity(centre), size * Map.Unit, -heading * Mathf.Rad2Deg, Motion.Filter(PhysicsLayers.CarsMask | PhysicsLayers.PeopleMask), found) > 0) return false;
            var key = (m.Spec.type, m.Spec.paint % m.Type.paints.Length);
            if (garage.TryGetValue(key, out var spare) && spare.Count > 0)
            {
                m.Car = spare.Pop();
                m.Car.Active = true;
                m.Car.Repair();   // another car out of the same garage
                m.Car.Place(v.Pos, heading);
            }
            else
            {
                m.Car = new Car(parent, m.Type, m.Spec.paint, v.Pos, heading, "traffic");
                Made(m.Car);
            }
            m.Car.Driven = true;
            m.Car.Model.Velocity = MapMath.FromAngle(heading) * v.Speed;
            m.Driver.Next = (piece + 1) % m.Driver.Route.Length;
            m.Panic = m.Waited = m.Back = m.Over = 0;
            m.Passing = null;
            m.Driver.Shift = 0;
            Changed = true;
            return true;
        }

        /// <summary>Its car is left where it stands (a wreck); the motor is off the roads until it comes back out of sight.</summary>
        public void Abandon(Motor m)
        {
            int i = Motors.IndexOf(m);
            var v = roads.All[i];
            v.On = v.Near = false;
            roads.All[i] = v;
            m.Car = null;
            Changed = true;
        }

        void PutAway(Motor m)
        {
            if (m.Car == null) return;
            var key = (m.Spec.type, m.Car.Paint);
            if (!garage.TryGetValue(key, out var spare)) garage[key] = spare = new Stack<Car>();
            m.Car.Active = false;
            spare.Push(m.Car);
            m.Car = null;
            Changed = true;
        }

        /// <summary>Takes everything off the roads until the next night (for tests).</summary>
        public void Clear()
        {
            closed = true;
            foreach (var m in Motors) PutAway(m);
            var all = roads.All;
            for (int i = 0; i < all.Length; i++) { var v = all[i]; v.On = v.Near = false; all[i] = v; }
        }

        /// <summary>Every engine running within reach of an ear, whoever drives it.</summary>
        public void Engines(Vector2 ear, float reach, List<Engine> into)
        {
            var all = roads.All;
            for (int i = 0; i < Motors.Count; i++)
            {
                var m = Motors[i];
                if (!all[i].On && m.Car == null) continue;
                Vector2 at = m.Car?.Pos ?? all[i].Pos;
                if ((at - ear).sqrMagnitude < reach * reach) into.Add(new Engine { Key = m, Pos = at, Speed = m.Car?.Speed ?? all[i].Speed, Type = m.Type });
            }
        }

        public void Dispose() => roads.Dispose();
    }

    /// <summary>A running engine, for the ear.</summary>
    public struct Engine { public object Key; public Vector2 Pos; public float Speed; public VehicleData Type; }

    /// <summary>What stands in the way of the traffic, sorted by place so that a driver looks only at what is near.</summary>
    public class ObstacleMap
    {
        const float Cell = 128f;
        readonly List<Obstacle> all = new();
        readonly List<int> next = new();
        readonly int[] first;
        readonly Rect area;
        readonly int w, h;

        public ObstacleMap(Rect bounds)
        {
            area = bounds;
            w = Mathf.CeilToInt(bounds.width / Cell);
            h = Mathf.CeilToInt(bounds.height / Cell);
            first = new int[w * h];
        }

        int X(float x) => Mathf.Clamp((int)((x - area.xMin) / Cell), 0, w - 1);
        int Y(float y) => Mathf.Clamp((int)((y - area.yMin) / Cell), 0, h - 1);

        public void Clear() { all.Clear(); next.Clear(); Array.Fill(first, -1); }

        public void Add(Vector2 pos, float radius, object owner)
        {
            int c = Y(pos.y) * w + X(pos.x);
            next.Add(first[c]);
            first[c] = all.Count;
            all.Add(new Obstacle { Pos = pos, Radius = radius, Owner = owner });
        }

        /// <summary>Everything a driver here could have to stop for at this speed.</summary>
        public void Ahead(Vector2 p, float heading, float speed, List<Obstacle> into)
        {
            into.Clear();
            Vector2 to = p + MapMath.FromAngle(heading) * (TrafficDriver.Look + speed * speed / (2f * TrafficDriver.PlanBrake));
            float wide = 64f * TrafficDriver.Size;   // the widest obstacle and the driver's own clearance
            int x0 = X(Mathf.Min(p.x, to.x) - wide), x1 = X(Mathf.Max(p.x, to.x) + wide), y0 = Y(Mathf.Min(p.y, to.y) - wide), y1 = Y(Mathf.Max(p.y, to.y) + wide);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    for (int i = first[y * w + x]; i >= 0; i = next[i]) into.Add(all[i]);
        }
    }
}
