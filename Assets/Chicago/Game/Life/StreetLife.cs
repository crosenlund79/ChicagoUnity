using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Everything that lives on the street without Danny: passers-by on their routes, the corner regulars, deliveries
    /// and the traffic. Who is about follows the clock; changes happen out of sight.
    /// </summary>
    public class StreetLife
    {
        public class Motor
        {
            public Car Car;
            public TrafficDriver Driver;
            public TrafficData Spec;
            public Vector2 Start;
            public float StartHeading, Panic;
            public bool Extra;
            public bool Runs(float minute) => Spec.hours == null || (minute >= Spec.hours[0] && minute < Spec.hours[1]);
        }

        class Delivery { public Car Car; public float[] Hours; public bool Out(float minute) => minute >= Hours[0] && minute < Hours[1]; }

        const float Recount = 2f, Margin = 140f;

        public readonly List<Motor> Traffic = new();
        public readonly List<Pedestrian> Walkers = new(), Locals = new();
        public readonly Crowd Crowd;
        /// <summary>Somebody says something worth overhearing.</summary>
        public event Action<Person, string> Said;
        public event Action<Vector2> Delivered;

        readonly DistrictData data;
        readonly Transform parent;
        readonly Dictionary<string, VehicleData> vehicles;
        readonly List<Car> parked;
        readonly Person danny;
        readonly List<Delivery> deliveries = new();
        readonly List<MovingCar> movers = new();
        readonly List<Obstacle> obstacles = new();
        readonly System.Random rng = new(1932);
        float recount, chat = 6f;
        public Rect View;

        public StreetLife(DistrictData data, Transform parent, Dictionary<string, VehicleData> vehicles, List<Car> parked, Person danny)
        {
            this.data = data;
            this.parent = parent;
            this.vehicles = vehicles;
            this.parked = parked;
            this.danny = danny;
            Crowd = new Crowd(data, parent);
            int seed = 101;
            foreach (var w in data.walkers)
                Walkers.Add(new Pedestrian(parent, w, data.walk_routes[w.route ?? 0], Along(data.walk_routes[w.route ?? 0], w.at), seed++));
            seed = 501;
            foreach (var set in new[] { data.locals, data.day_locals })
            {
                int first = Locals.Count;
                foreach (var l in set)
                {
                    Vector2[] route = l.route != null ? data.walk_routes[l.route.Value] : new[] { l.pos ?? Vector2.zero };
                    Locals.Add(new Pedestrian(parent, l, route, l.route != null ? Along(route, l.at) : route[0], seed++));
                }
                for (int k = 0; k < set.Length; k++) if (set[k].with != null) Locals[first + k].Companion = Locals[first + set[k].with.Value];
            }
            foreach (var set in new[] { data.deliveries, data.day_deliveries }) foreach (var d in set) AddDelivery(d, parent, vehicles);
            foreach (var set in new[] { data.traffic, data.day_traffic, data.extra_traffic })
                foreach (var t in set)
                {
                    var loop = data.drive_loops[t.loop];
                    Vector2 a = loop[t.segment], b = loop[(t.segment + 1) % loop.Length];
                    var m = new Motor { Spec = t, Start = Vector2.Lerp(a, b, t.at), StartHeading = MapMath.Angle(b - a), Driver = new TrafficDriver(loop, t.segment) };
                    m.Car = new Car(parent, vehicles[t.type], t.paint, m.Start, m.StartHeading, "traffic") { Driven = true };
                    Traffic.Add(m);
                }
        }

        void AddDelivery(DeliveryData d, Transform parent, Dictionary<string, VehicleData> vehicles)
        {
            var type = vehicles[d.vehicle];
            deliveries.Add(new Delivery { Car = new Car(parent, type, d.paint, d.pos, d.rot, "delivery"), Hours = d.hours });
            Vector2 back = d.pos - MapMath.FromAngle(d.rot) * (type.size.x * .5f + 12f);
            for (int j = 0; j < d.looks.Length; j++)
            {
                var spec = new WalkerData { look = d.looks[j], kind = "carry", hours = d.hours, lines = d.lines };
                var p = new Pedestrian(parent, spec, new[] { back, d.door }, Vector2.Lerp(back, d.door, .35f + .4f * j), 601 + deliveries.Count * 10 + j);
                p.Brain.Dir = j == 0 ? 1 : -1;
                p.Brain.Index = j == 0 ? 1 : 0;
                p.Brain.Carrying = j == 0;
                Locals.Add(p);
            }
        }

        static Vector2 Along(Vector2[] route, float t)
        {
            float total = 0;
            for (int k = 0; k < route.Length - 1; k++) total += (route[k + 1] - route[k]).magnitude;
            float left = total * Mathf.Clamp01(t);
            for (int k = 0; k < route.Length - 1; k++)
            {
                float d = (route[k + 1] - route[k]).magnitude;
                if (left <= d) return Vector2.Lerp(route[k], route[k + 1], left / Mathf.Max(d, .001f));
                left -= d;
            }
            return route[^1];
        }

        public IEnumerable<Pedestrian> Everyone()
        {
            foreach (var p in Walkers) yield return p;
            foreach (var p in Locals) yield return p;
            foreach (var p in Crowd.People) yield return p;
        }

        public IEnumerable<Car> Cars()
        {
            foreach (var m in Traffic) yield return m.Car;
            foreach (var d in deliveries) yield return d.Car;
        }

        public int PeopleNear { get { int n = 0; foreach (var p in Everyone()) if (p.Body.Active) n++; return n; } }
        public int CarsNear { get { int n = 0; foreach (var c in Cars()) if (c.Active) n++; return n; } }
        public int Background => 0;

        /// <summary>More traffic than the ward has, spread over its loops (development only).</summary>
        void StressTraffic()
        {
            Traffic.RemoveAll(m => { if (!m.Extra) return false; m.Car.Destroy(); return true; });
            string[] types = { "sedan", "coupe", "taxi", "sedan", "bakery_van", "coupe" };
            int more = Stress.Cars - Traffic.Count, loops = data.drive_loops.Length;
            for (int i = 0; i < more; i++)
            {
                var route = data.drive_loops[i % loops];
                float Side(int k) => (route[(k + 1) % route.Length] - route[k]).magnitude;
                float total = 0;
                for (int k = 0; k < route.Length; k++) total += Side(k);
                float left = total * ((i / loops + .5f) / Mathf.CeilToInt(more / (float)loops));
                int seg = 0;
                while (left > Side(seg) && seg < route.Length - 1) left -= Side(seg++);
                Vector2 a = route[seg], b = route[(seg + 1) % route.Length];
                var spec = new TrafficData { type = types[i % types.Length], paint = i, loop = i % loops, segment = seg, at = left / Side(seg) };
                var m = new Motor { Extra = true, Spec = spec, Start = Vector2.Lerp(a, b, spec.at), StartHeading = MapMath.Angle(b - a), Driver = new TrafficDriver(route, seg) };
                m.Car = new Car(parent, vehicles[spec.type], spec.paint, m.Start, m.StartHeading, "traffic") { Driven = true };
                Traffic.Add(m);
            }
        }

        /// <summary>A night begins (or a game is loaded): everyone in their place for the hour.</summary>
        public void Reset(float minute)
        {
            Crowd.Release();
            if (Stress.Cars > 0 || Traffic.Exists(m => m.Extra)) StressTraffic();
            foreach (var p in Walkers) p.Reset();
            foreach (var p in Locals) { p.Reset(); p.Body.Active = p.OutAt(minute); }
            foreach (var d in deliveries) d.Car.Active = d.Out(minute);
            foreach (var m in Traffic)
            {
                m.Car.Active = true;
                m.Car.Place(m.Start, m.StartHeading);
                m.Car.Driven = true;
                m.Driver.Next = (m.Spec.segment + 1) % m.Driver.Route.Length;
                m.Panic = 0;
                m.Car.Active = m.Runs(minute);
            }
            recount = 0;
        }

        bool OutOfSight(Vector2 p) => !Map.Grow(View, Margin).Contains(p);

        void Count(GameClock clock, float rain)
        {
            float activity = Stress.Cars > 0 ? 1f : clock.Activity;
            int want = Mathf.Clamp(Mathf.RoundToInt(Walkers.Count * activity), 1, Walkers.Count), have = 0;
            foreach (var p in Walkers) if (p.Body.Active) have++;
            foreach (var p in Walkers)
                if (OutOfSight(p.Body.Pos))
                {
                    if (have > want && p.Body.Active) { p.Body.Active = false; have--; }
                    else if (have < want && !p.Body.Active) { p.Reset(); p.Body.Active = true; have++; }
                }
            int running = 0;
            foreach (var m in Traffic) if (m.Runs(clock.Minute)) running++;
            want = Mathf.Clamp(Mathf.RoundToInt(running * activity), Mathf.Min(1, running), running);
            foreach (var m in Traffic) if (m.Car.Active && !m.Runs(clock.Minute) && OutOfSight(m.Car.Pos)) m.Car.Active = false;
            have = 0;
            foreach (var m in Traffic) if (m.Car.Active) have++;
            foreach (var m in Traffic)
                if (OutOfSight(m.Car.Pos))
                {
                    if (have > want && m.Car.Active) { m.Car.Active = false; have--; }
                    else if (have < want && !m.Car.Active && m.Runs(clock.Minute)) { m.Car.Active = true; have++; }
                }
            foreach (var p in Locals) if (p.OutAt(clock.Minute) != p.Body.Active && OutOfSight(p.Body.Pos)) p.Body.Active = p.OutAt(clock.Minute);
            foreach (var d in deliveries) if (d.Out(clock.Minute) != d.Car.Active && OutOfSight(d.Car.Pos)) d.Car.Active = d.Out(clock.Minute);
            Crowd.Update(View, clock.Minute, rain, danny.Pos);
        }

        public void Tick(float dt, GameClock clock, float rain, bool gunOut, Car dannysCar)
        {
            recount -= dt;
            if (recount <= 0) { recount = Recount; Count(clock, rain); }
            movers.Clear();
            foreach (var c in parked) Move(c);
            foreach (var c in Cars()) Move(c);
            Vector2 at = dannysCar?.Pos ?? danny.Pos;
            foreach (var p in Everyone())
            {
                bool carried = p.Brain.Carrying;
                p.Tick(dt, movers, at, gunOut);
                if (carried && !p.Brain.Carrying && p.Body.Active && !p.Brain.Alarmed) Delivered?.Invoke(p.Body.Pos);
                p.Body.Tick(dt);
            }
            Crowd.Tick();
            Drive(dt);
            Chatter(dt);

            void Move(Car c) { if (c.Active && c.Speed > 1f) movers.Add(new MovingCar { Pos = c.Pos, Vel = c.Model.Velocity }); }
        }

        void Drive(float dt)
        {
            obstacles.Clear();
            foreach (var c in parked) Block(c);
            foreach (var c in Cars()) Block(c);
            if (danny.Active) obstacles.Add(new Obstacle { Pos = danny.Pos, Radius = 12f, Owner = danny });
            foreach (var p in Everyone()) if (p.Body.Active) obstacles.Add(new Obstacle { Pos = p.Body.Pos, Radius = 12f, Owner = p.Body });
            foreach (var m in Traffic)
            {
                var c = m.Car;
                if (!c.Active) continue;
                bool scared = m.Panic > 0;
                if (scared) m.Panic -= dt;
                m.Driver.Decide(c.Pos, c.Heading, c.Model.ForwardSpeed, scared ? none : obstacles, c, !scared && CrossingBusy(c), out c.Steer, out c.Throttle, out c.Brake);
                if (scared) { c.Throttle = true; c.Brake = false; }
            }
            foreach (var c in Cars()) c.Tick(dt);
        }

        static readonly List<Obstacle> none = new();

        void Block(Car c)
        {
            if (!c.Active) return;
            float reach = Mathf.Max(26f, c.Type.size.x * .5f - 14f), radius = Mathf.Max(17f, c.Type.size.y * .5f - 1f);
            int n = Mathf.CeilToInt(reach / 26f - .001f);
            Vector2 f = MapMath.FromAngle(c.Heading) * (reach / n);
            for (int k = -n; k <= n; k++) obstacles.Add(new Obstacle { Pos = c.Pos + f * k, Radius = radius, Owner = c });
        }

        bool CrossingBusy(Car c)
        {
            Vector2 probe = c.Pos + MapMath.FromAngle(c.Heading) * 70f;
            foreach (var box in data.junctions)
            {
                if (box.Contains(c.Pos) || !box.Contains(probe)) continue;
                Rect b = Map.Grow(box, 6f);
                foreach (var m in movers) if (m.Vel.sqrMagnitude > 64f && b.Contains(m.Pos) && (m.Pos - c.Pos).sqrMagnitude > 1f) return true;
            }
            return false;
        }

        void Chatter(float dt)
        {
            chat -= dt;
            if (chat > 0) return;
            chat = Mathf.Lerp(4f, 8f, (float)rng.NextDouble());
            Rect near = Map.Grow(View, -60f);
            Pedestrian who = null;
            int n = 0;
            foreach (var p in Everyone()) if (p.CanTalk && near.Contains(p.Body.Pos) && rng.Next(++n) == 0) who = p;
            if (who != null) Said?.Invoke(who.Body, who.Lines[rng.Next(who.Lines.Length)]);
        }

        /// <summary>A shot: people near run, and drivers close by step on it.</summary>
        public void HearGunshot(Vector2 at)
        {
            foreach (var p in Everyone()) if (p.Body.Active && !p.Body.Down) p.Brain.Scare(p.Body.Pos, at);
            foreach (var m in Traffic) if (m.Car.Active && (m.Car.Pos - at).magnitude < 320f) m.Panic = 3f;
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var p in Everyone()) p.Body.Draw(city, camera, light);
        }
    }
}
