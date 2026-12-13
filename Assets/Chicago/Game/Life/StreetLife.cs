using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Everything that lives on the street without Danny: passers-by on their routes, the corner regulars, deliveries
    /// and the traffic. Who is about follows the clock; changes happen out of sight. What Danny can see lives in full,
    /// what is round the corner thinks less often, and the rest of the ward is numbers (Residents, TrafficFlow).
    /// </summary>
    public class StreetLife : IDisposable
    {
        class Delivery { public Car Car; public float[] Hours; public bool Out(float minute) => minute >= Hours[0] && minute < Hours[1]; }

        const float Recount = 2f, Margin = 140f;
        /// <summary>People out of sight live in steps of this many.</summary>
        const int Slow = 4;

        public readonly List<Pedestrian> Walkers = new(), Locals = new();
        public readonly Crowd Crowd;
        public readonly TrafficFlow Flow;
        /// <summary>Somebody says something worth overhearing.</summary>
        public event Action<Person, string> Said;
        public event Action<Vector2> Delivered;

        readonly DistrictData data;
        readonly Transform parent;
        readonly List<Car> parked;
        readonly Person danny;
        readonly List<Delivery> deliveries = new();
        readonly List<MovingCar> movers = new();
        readonly ObstacleMap blocked;
        readonly List<Obstacle> ahead = new();
        readonly List<Pedestrian> everyone = new();
        readonly List<Car> cars = new();
        readonly System.Random rng = new(1932);
        float recount, chat = 6f;
        int step;
        public Rect View;

        public StreetLife(DistrictData data, Transform parent, Dictionary<string, VehicleData> vehicles, List<Car> parked, Person danny)
        {
            this.data = data;
            this.parent = parent;
            this.parked = parked;
            this.danny = danny;
            blocked = new ObstacleMap(data.bounds);
            Crowd = new Crowd(data, parent);
            Flow = new TrafficFlow(data, parent, vehicles);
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
            foreach (var set in new[] { data.deliveries, data.day_deliveries }) foreach (var d in set) AddDelivery(d, vehicles);
        }

        void AddDelivery(DeliveryData d, Dictionary<string, VehicleData> vehicles)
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

        public List<Motor> Traffic => Flow.Motors;

        /// <summary>Everyone with a body.</summary>
        public List<Pedestrian> Everyone()
        {
            if (!Crowd.Changed) return everyone;
            Crowd.Changed = false;
            everyone.Clear();
            everyone.AddRange(Walkers);
            everyone.AddRange(Locals);
            everyone.AddRange(Crowd.People);
            return everyone;
        }

        /// <summary>Every car with a body, but those that are parked.</summary>
        public List<Car> Cars()
        {
            if (!Flow.Changed) return cars;
            Flow.Changed = false;
            cars.Clear();
            foreach (var m in Flow.Motors) if (m.Car != null) cars.Add(m.Car);
            foreach (var d in deliveries) cars.Add(d.Car);
            return cars;
        }

        public int PeopleNear { get { int n = 0; foreach (var p in Everyone()) if (p.Body.Active) n++; return n; } }
        public int CarsNear { get { int n = 0; foreach (var c in Cars()) if (c.Active) n++; return n; } }
        /// <summary>People who are out on the ward's streets but not near enough to have a body.</summary>
        public int Background => Mathf.Max(0, Crowd.Residents.OnStreet - Crowd.People.Count);

        /// <summary>A night begins (or a game is loaded): everyone in their place for the hour.</summary>
        public void Reset(float minute, float rain)
        {
            foreach (var p in Walkers) p.Reset();
            foreach (var p in Locals) { p.Reset(); p.Body.Active = p.OutAt(minute); }
            foreach (var d in deliveries) d.Car.Active = d.Out(minute);
            Flow.Reset(View, minute);
            Crowd.Begin(View, minute, rain, danny.Pos);
            recount = 0;
        }

        void Count(GameClock clock, float rain)
        {
            Rect sight = Map.Grow(View, Margin);
            float activity = Stress.Cars > 0 ? 1f : clock.Activity;
            int want = Mathf.Clamp(Mathf.RoundToInt(Walkers.Count * activity), 1, Walkers.Count), have = 0;
            foreach (var p in Walkers) if (p.Body.Active) have++;
            foreach (var p in Walkers)
            {
                if (sight.Contains(p.Body.Pos)) continue;
                if (have > want && p.Body.Active) { p.Body.Active = false; have--; }
                else if (have < want && !p.Body.Active) { p.Reset(); p.Body.Active = true; have++; }
            }
            foreach (var p in Locals) if (p.OutAt(clock.Minute) != p.Body.Active && !sight.Contains(p.Body.Pos)) p.Body.Active = p.OutAt(clock.Minute);
            foreach (var d in deliveries) if (d.Out(clock.Minute) != d.Car.Active && !sight.Contains(d.Car.Pos)) d.Car.Active = d.Out(clock.Minute);
            Flow.Count(View, clock.Minute, clock.Activity);
            Crowd.Residents.Balance(View, clock.Minute, rain, danny.Pos);
        }

        public void Tick(float dt, GameClock clock, float rain, bool gunOut, Car dannysCar)
        {
            step++;
            recount -= dt;
            if (recount <= 0) { recount = Recount; Count(clock, rain); }
            Crowd.Residents.People.Step(dt);
            if (step % Population.Slices == 0) Crowd.Exchange(View, clock.Minute);
            Flow.Tick(View, dt);

            movers.Clear();
            Ground.ForgetCars();
            foreach (var c in parked) Move(c);
            foreach (var c in Cars()) Move(c);
            Vector2 at = dannysCar?.Pos ?? danny.Pos;
            Rect sight = Map.Grow(View, Residents.Hide);
            var people = Everyone();
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                if (!p.Body.Active) continue;
                float time = dt;
                if (!sight.Contains(p.Body.Pos))
                {
                    if ((i + step) % Slow != 0) continue;
                    time = dt * Slow;
                }
                bool carried = p.Brain.Carrying;
                p.Tick(time, movers, at, gunOut);
                if (carried && !p.Brain.Carrying && !p.Brain.Alarmed) Delivered?.Invoke(p.Body.Pos);
                p.Body.Tick(time);
            }
            Crowd.Tick();
            Drive(dt);
            Chatter(dt);

            void Move(Car c)
            {
                if (!c.Active) return;
                Ground.MarkCar(c.Pos, c.Reach);
                if (c.Speed > 1f) movers.Add(new MovingCar { Pos = c.Pos, Vel = c.Model.Velocity });
            }
        }

        void Drive(float dt)
        {
            blocked.Clear();
            foreach (var c in parked) Block(c);
            foreach (var c in Cars()) Block(c);
            if (danny.Active) blocked.Add(danny.Pos, 12f, danny);
            foreach (var p in Everyone()) if (p.Body.Active) blocked.Add(p.Body.Pos, 12f, p.Body);
            foreach (var m in Flow.Motors)
            {
                var c = m.Car;
                if (c == null) continue;
                bool scared = m.Panic > 0;
                if (scared) { m.Panic -= dt; ahead.Clear(); }
                else blocked.Ahead(c.Pos, c.Heading, c.Model.ForwardSpeed, ahead);
                m.Driver.Decide(c.Pos, c.Heading, c.Model.ForwardSpeed, ahead, c, !scared && CrossingBusy(c), out c.Steer, out c.Throttle, out c.Brake);
                if (scared) { c.Throttle = true; c.Brake = false; }
            }
            foreach (var c in Cars()) c.Tick(dt);
        }

        void Block(Car c)
        {
            if (!c.Active) return;
            float reach = Mathf.Max(26f, c.Type.size.x * .5f - 14f), radius = Mathf.Max(17f, c.Type.size.y * .5f - 1f);
            int n = Mathf.CeilToInt(reach / 26f - .001f);
            Vector2 f = MapMath.FromAngle(c.Heading) * (reach / n);
            for (int k = -n; k <= n; k++) blocked.Add(c.Pos + f * k, radius, c);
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
            foreach (var m in Flow.Motors) if (m.Car != null && (m.Car.Pos - at).magnitude < 320f) m.Panic = 3f;
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var p in Everyone()) p.Body.Draw(city, camera, light);
        }

        public void Dispose()
        {
            Crowd.Dispose();
            Flow.Dispose();
        }
    }
}
