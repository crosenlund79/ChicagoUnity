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
        const int Slow = 4, Slower = 8;

        public readonly List<Pedestrian> Walkers = new(), Locals = new();
        /// <summary>Cars that are not traffic and not parked: the crews' (U002.5).</summary>
        public readonly List<Car> Extra = new();
        /// <summary>U008: people of the city's own crews in the street (the tow man, firemen, the repair gang, a hauled-out driver): drivers wait for them.</summary>
        public readonly List<Person> Others = new();
        /// <summary>Cars wrecked or stranded on the street: they stay where they stopped until a tow truck takes them (U008), or the night ends.</summary>
        public readonly List<Car> Wrecks = new();
        /// <summary>A car came to a stop wrecked (traffic, a crew's): the incident record hears of it.</summary>
        public event Action<Car> Wrecked;
        const int MostWrecks = 16;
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

        public StreetLife(City city, Transform parent, Dictionary<string, VehicleData> vehicles, List<Car> parked, Person danny)
        {
            data = city.All;
            this.parent = parent;
            this.parked = parked;
            this.danny = danny;
            blocked = new ObstacleMap(data.bounds);
            Crowd = new Crowd(data, city.Riverside.bounds, parent);
            Flow = new TrafficFlow(data, city.Riverside.drive_loops.Length, parent, vehicles);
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
            cars.AddRange(Extra);
            cars.AddRange(Wrecks);
            return cars;
        }

        public int PeopleNear { get { int n = 0; foreach (var p in Everyone()) if (p.Body.Active) n++; return n; } }
        public int CarsNear { get { int n = 0; foreach (var c in Cars()) if (c.Active) n++; return n; } }
        /// <summary>People who are out on the ward's streets but not near enough to have a body.</summary>
        public int Background => Mathf.Max(0, Crowd.Residents.OnStreet - Crowd.People.Count);

        /// <summary>The city's own walkers and regulars who lie dead or were carried off tonight, by number.</summary>
        public IEnumerable<string> Fallen()
        {
            for (int i = 0; i < Walkers.Count; i++) if (Walkers[i].Body.Down) yield return "w" + i;
            for (int i = 0; i < Locals.Count; i++) if (Locals[i].Body.Down) yield return "l" + i;
        }

        /// <summary>Those who fell earlier tonight do not walk the streets again before the next evening.</summary>
        public void Lose(IEnumerable<string> fallen)
        {
            foreach (var f in fallen)
            {
                var list = f.StartsWith("w") ? Walkers : Locals;
                if (int.TryParse(f.Substring(1), out int i) && i < list.Count) { list[i].Lost = true; list[i].Body.Active = false; }
            }
        }

        /// <summary>A night begins (or a game is loaded): everyone in their place for the hour.</summary>
        public void Reset(float minute, float rain)
        {
            foreach (var p in Walkers) p.Reset();
            foreach (var p in Locals) { p.Reset(); p.Body.Active = p.OutAt(minute); }
            foreach (var d in deliveries) { d.Car.Active = d.Out(minute); d.Car.Repair(); }
            foreach (var w in Wrecks) w.Destroy();
            Wrecks.Clear();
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
                if (p.Lost || sight.Contains(p.Body.Pos)) continue;
                if (have > want && p.Body.Active) { p.Body.Active = false; have--; }
                else if (have < want && !p.Body.Active) { p.Reset(); p.Body.Active = true; have++; }
            }
            foreach (var p in Locals) if (!p.Lost && p.OutAt(clock.Minute) != p.Body.Active && !sight.Contains(p.Body.Pos)) p.Body.Active = p.OutAt(clock.Minute);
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
            Rect sight = Map.Grow(View, Residents.Hide), region = Map.Grow(View, 700f);
            var people = Everyone();
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                if (!p.Body.Active) continue;
                float time = dt;
                if (!sight.Contains(p.Body.Pos))
                {
                    int every = region.Contains(p.Body.Pos) ? Slow : Slower;
                    if ((i + step) % every != 0) continue;
                    time = dt * every;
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
            foreach (var p in Others) if (p.Active && !p.Down) blocked.Add(p.Pos, 12f, p);
            foreach (var m in Flow.Motors)
            {
                var c = m.Car;
                if (c == null) continue;
                if (c.Damage.EngineDead)
                {
                    // a traffic car that will not go any more: the driver leaves it where it is, a wreck for the night
                    Flow.Abandon(m);
                    c.Release();
                    c.Driven = false;
                    Wreck(c);
                    continue;
                }
                bool scared = m.Panic > 0;
                if (scared) { m.Panic -= dt; ahead.Clear(); }
                else blocked.Ahead(c.Pos, c.Heading, c.Model.ForwardSpeed, ahead);
                Overtake(m, dt);
                if (m.Passing != null) ahead.RemoveAll(o => o.Owner == m.Passing);
                m.Driver.Decide(c.Pos, c.Heading, c.Model.ForwardSpeed, ahead, c, !scared && m.Passing == null && CrossingBusy(m), out c.Steer, out c.Throttle, out c.Brake);
                if (m.Passing != null && c.Speed > 80f * TrafficDriver.Pace) c.Throttle = false;
                // U008: an engine's bell behind: pull up and let it by; something happening by the road: slow down and look
                if (m.Yield > 0) { m.Yield -= dt; c.Throttle = false; c.Brake = c.Speed > 18f; }
                else if (m.Slow > 0) { m.Slow -= dt; if (c.Speed > 85f * TrafficDriver.Pace) { c.Throttle = false; c.Brake = c.Speed > 110f * TrafficDriver.Pace; } }
                if (scared) { c.Throttle = true; c.Brake = false; }
                else if (BacksUp(m, dt)) { c.Throttle = false; c.Brake = true; c.Steer = -c.Steer; }
            }
            foreach (var c in Cars()) c.Tick(dt);
        }

        /// <summary>
        /// Two drivers at a crossing can each wait for the other for ever, or one can be shoved out of their lane and stand
        /// against a wall. Whoever loses patience first backs up a little and makes room; nobody in a queue does. U010.5: for the
        /// crews' trucks too: nobody made room for a fire engine turning for home, and the two stood nose to nose for good.
        /// </summary>
        bool BacksUp(Motor m, float dt)
        {
            var c = m.Car;
            m.Waited = Mathf.Abs(c.Model.ForwardSpeed) < 5f ? m.Waited + dt : 0;
            if (m.Back <= 0 && m.Waited > 6f + m.Spec.loop % 5 + m.Spec.paint % 3 * 1.5f)
            {
                m.Waited = 0;
                var other = InTheWay(c, 1f, 170f * TrafficDriver.Size);
                if (other == null || OffLane(m) || (other.Owner is "traffic" or "works" && other.Speed < 5f && Mathf.Abs(MapMath.AngleDifference(c.Heading, other.Heading)) > .5f)) m.Back = 1.6f;
            }
            if (m.Back <= 0) return false;
            m.Back -= dt;
            if (!Clear(c, -1f, 90f * TrafficDriver.Size)) m.Back = 0;
            return m.Back > 0;
        }

        /// <summary>
        /// U002.5: a car that stands in the lane and will not go (parked badly, wrecked, broken down, its driver gone) is
        /// gone round by the other lane once that is clear ahead, and the driver rejoins their own lane past it.
        /// Never at a crossing, and never round a car that waits in a queue.
        /// </summary>
        void Overtake(Motor m, float dt)
        {
            var c = m.Car;
            var d = m.Driver;
            Vector2 fwd = MapMath.FromAngle(c.Heading), left = new(fwd.y, -fwd.x);
            if (m.Passing != null)
            {
                m.Over -= dt;
                var o = m.Passing;
                bool past = Vector2.Dot(o.Pos - c.Pos, fwd) < -(o.Type.size.x * .5f + c.Type.size.x * .5f + 12f);
                if (past || m.Over <= 0 || !o.Active) { m.Passing = null; }
                else { d.Shift = Mathf.MoveTowards(d.Shift, TrafficDriver.Overtake, 70f * dt); return; }
            }
            d.Shift = Mathf.MoveTowards(d.Shift, 0, 45f * dt);   // back into the lane
            if (m.Waited < 2.5f || m.Back > 0 || d.Shift > 1f) return;
            var blocker = InTheWay(c, 1f, 200f * TrafficDriver.Size);
            if (blocker == null || blocker.Speed > 3f || (blocker.Owner == "traffic" && blocker.Driven && !blocker.Damage.EngineDead)) return;
            foreach (var box in data.junctions) if (Map.Grow(box, 60f).Contains(c.Pos) || Map.Grow(box, 20f).Contains(blocker.Pos)) return;
            // the other lane clear for a good way ahead: nothing coming, nothing standing
            Vector2 lane = c.Pos + left * TrafficDriver.Overtake;
            float reach = (blocker.Pos - c.Pos).magnitude + 260f * TrafficDriver.Size;
            foreach (var v in movers) { Vector2 rel = v.Pos - lane; float along = Vector2.Dot(rel, fwd); if (along > -40f && along < reach + 200f && Mathf.Abs(Vector2.Dot(rel, left)) < 45f * TrafficDriver.Size) return; }
            foreach (var o in Cars()) { if (o == c || o == blocker || !o.Active) continue; Vector2 rel = o.Pos - lane; float along = Vector2.Dot(rel, fwd); if (along > -30f && along < reach && Mathf.Abs(Vector2.Dot(rel, left)) < 40f * TrafficDriver.Size) return; }
            m.Passing = blocker;
            m.Over = 8f;
            m.Waited = 0;
        }

        static bool OffLane(Motor m)
        {
            var r = m.Driver.Route;
            Vector2 from = r[(m.Driver.Next - 1 + r.Length) % r.Length];
            return (MapMath.ClosestOnSegment(m.Car.Pos, from, r[m.Driver.Next]) - m.Car.Pos).sqrMagnitude > 8f * 8f;
        }

        static bool Crosses(Car c, Obstacle o, float way, float reach)
        {
            Vector2 f = MapMath.FromAngle(c.Heading) * way, rel = o.Pos - c.Pos;
            float along = Vector2.Dot(rel, f);
            return o.Owner != c && along > 0 && along < reach && Mathf.Abs(Vector2.Dot(rel, MapMath.Orthogonal(f))) < o.Radius + TrafficDriver.Clearance;
        }

        Car InTheWay(Car c, float way, float reach)
        {
            Car best = null;
            float bestD = float.MaxValue;
            foreach (var o in ahead)
            {
                float d = (o.Pos - c.Pos).sqrMagnitude;
                if (o.Owner is Car other && d < bestD && Crosses(c, o, way, reach)) { best = other; bestD = d; }
            }
            return best;
        }

        bool Clear(Car c, float way, float reach)
        {
            blocked.Ahead(c.Pos, way > 0 ? c.Heading : c.Heading + Mathf.PI, 0, ahead);
            foreach (var o in ahead) if (Crosses(c, o, way, reach)) return false;
            return true;
        }

        /// <summary>U008: a car left standing in the street that nobody has wrecked (broken down, abandoned): it waits for the tow truck, and the record hears nothing.</summary>
        public void Strand(Car c)
        {
            if (!Wrecks.Contains(c)) Wrecks.Add(c);
            Flow.Changed = true;
        }

        /// <summary>A wreck for the night; the oldest out of sight is towed when there are many.</summary>
        public void Wreck(Car c)
        {
            if (!Wrecks.Contains(c)) Wrecks.Add(c);
            Flow.Changed = true;
            Wrecked?.Invoke(c);
            if (Wrecks.Count <= MostWrecks) return;
            Rect sight = Map.Grow(View, Margin);
            int old = Wrecks.FindIndex(w => !sight.Contains(w.Pos));
            if (old < 0) return;
            Wrecks[old].Destroy();
            Wrecks.RemoveAt(old);
        }

        /// <summary>Every wreck towed away (tests that clear the roads).</summary>
        public void Tow()
        {
            foreach (var w in Wrecks) w.Destroy();
            Wrecks.Clear();
            Flow.Changed = true;
        }

        /// <summary>A wreck as saved: back where it stopped, as broken as it was.</summary>
        public Car Restore(VehicleData type, int paint, Vector2 pos, float heading, float[] damage)
        {
            var c = new Car(parent, type, paint, pos, heading, "wreck");
            c.SetDamage(damage);
            Wrecks.Add(c);
            Flow.Changed = true;
            return c;
        }

        /// <summary>What a driver with somewhere of their own to go must not run into (the crews).</summary>
        public void Obstacles(Vector2 pos, float heading, float speed, List<Obstacle> into) => blocked.Ahead(pos, heading, speed, into);

        void Block(Car c)
        {
            if (!c.Active) return;
            float reach = Mathf.Max(26f, c.Type.size.x * .5f - 14f), radius = Mathf.Max(17f, c.Type.size.y * .5f - 1f);
            int n = Mathf.CeilToInt(reach / 26f - .001f);
            Vector2 f = MapMath.FromAngle(c.Heading) * (reach / n);
            for (int k = -n; k <= n; k++) blocked.Add(c.Pos + f * k, radius, c);
        }

        /// <summary>
        /// Somebody is driving over the crossing ahead, or comes to it at the same moment and is nearer. A driver who stands
        /// is waited for a moment only: there may be a reason they cannot go.
        /// </summary>
        bool CrossingBusy(Motor m)
        {
            var c = m.Car;
            // U002.5: far enough ahead that a driver who must wait stops with the whole car short of the crossing, where a
            // long truck turning across it has room (a nose in the crossing stopped both for good at Front and Kessler)
            float going = Mathf.Max(0, c.Model.ForwardSpeed);
            Vector2 probe = c.Pos + MapMath.FromAngle(c.Heading) * Mathf.Max(70f * TrafficDriver.Size, c.Type.size.x * .5f + 16f * TrafficDriver.Size + going * going / (2f * TrafficDriver.PlanBrake));
            foreach (var box in data.junctions)
            {
                if (box.Contains(c.Pos) || !box.Contains(probe)) continue;
                Rect b = Map.Grow(box, 6f);
                foreach (var v in movers) if (v.Vel.sqrMagnitude > 64f && b.Contains(v.Pos) && (v.Pos - c.Pos).sqrMagnitude > 1f) return true;
                float mine = (c.Pos - box.center).sqrMagnitude;
                foreach (var o in Flow.Motors)
                    if (o != m && o.Car != null && o.Waited < 3f && !box.Contains(o.Car.Pos) && (o.Car.Pos - box.center).sqrMagnitude < mine
                        && box.Contains(o.Car.Pos + MapMath.FromAngle(o.Car.Heading) * 70f * TrafficDriver.Size) && Mathf.Abs(MapMath.AngleDifference(c.Heading, o.Car.Heading)) > .5f) return true;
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
            foreach (var p in Everyone())
                if (p.Body.Active && !p.Body.Down)
                {
                    p.Brain.Scare(p.Body.Pos, at);
                    // U004: a start at the sound, and a look toward it
                    if ((p.Body.Pos - at).sqrMagnitude < 360f * 360f) { p.Body.Act("flinch", .45f); p.Body.Glance(at, 2f); }
                }
            foreach (var m in Flow.Motors) if (m.Car != null && (m.Car.Pos - at).magnitude < 320f) m.Panic = 3f;
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var p in Everyone()) p.Body.Draw(city, camera, light);
            // a smoker in every few who stand about: the glow of the cigarette, a breath of smoke
            float t = Time.time;
            foreach (var p in Crowd.People)
            {
                if (!p.Body.Active || p.Body.Down || p.Brain.Kind != "stand" || p.Citizen % 3 != 0) continue;
                Vector2 hand = p.Body.Pos + MapMath.FromAngle(p.Body.Facing + .7f) * 9f;
                float draw = Mathf.Repeat(t * .25f + p.Citizen * .37f, 1f);
                light.Add(hand, 14f, new Color(1f, .45f, .15f), draw < .12f ? .9f : .3f);
                if (draw > .14f && draw < .14f + Time.deltaTime * .25f) Car.Fx?.Wisp(hand);
            }
        }

        public void Dispose()
        {
            Crowd.Dispose();
            Flow.Dispose();
        }
    }
}
