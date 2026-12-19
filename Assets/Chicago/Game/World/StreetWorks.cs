using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: the city's crews in the street, where Danny can see them. A crew the clock has sent (Works) is put into the
    /// street when its job is near him: the tow truck, the fire engine or the repair gang's truck comes round a corner
    /// out of sight, finds its way along the streets, stops by the job and its men get down and work - the tow man hooks
    /// the wreck and winches it up behind, the firemen run out their hoses until the fire is out, the repair gang shuts the
    /// water off or climbs to the lamp. Then they pack up and drive off. When Danny leaves, a crew he cannot see is handed
    /// back to the clock where it stands. A truck that cannot get through is moved on where nobody sees it.
    /// </summary>
    public class StreetWorks
    {
        public class Unit
        {
            public Works.Crew Crew;
            /// <summary>The job it is on; null on the way home.</summary>
            public Works.Job Job;
            public Car Truck;
            /// <summary>The wreck it has in tow.</summary>
            public Car Load;
            public readonly List<Person> Men = new();
            public readonly List<Vector2> Posts = new();
            public TrafficDriver Route;
            public int End;
            /// <summary>"out", "work", "home".</summary>
            public string Phase = "out";
            /// <summary>The step of the work (each kind has its own), and how long it has gone on.</summary>
            public int Step;
            public float Time, Stuck, Plan, Bell, Lift;
            /// <summary>U010.5: standing in traffic, backing up, going round something; and how often it had to try.</summary>
            public float Waited, Back, Over;
            public int Tries;
            public Car Passing;
            /// <summary>U010.5: the men wait about this much longer before they go (Danny may ride along).</summary>
            public float Linger;
            /// <summary>U010.5: how long it has been about one spot, and where that is.</summary>
            public float Hemmed, Jam, Squeeze;
            public bool Creep;
            public Vector2 Spot;
            public Vector2 Goal, Last, Hook, LoadFrom;
            public float GoalHeading, LoadHeading;
        }

        const float Sight = 160f, Active = 750f, Keep = 1500f, Arrive = 48f;

        public readonly List<Unit> Units = new();
        /// <summary>The car standing in each job that has one (wrecks, breakdowns, smashes, cars left standing), by job id.</summary>
        public readonly Dictionary<int, Car> Cars = new();
        /// <summary>How hard the water still comes out of each broken hydrant, by job id (1 full, 0 shut off).</summary>
        public readonly Dictionary<int, float> Flow = new();
        /// <summary>For the record and the tests: a crew came, arrived, finished, went home.</summary>
        public event Action<Unit, string> Did;
        /// <summary>A car has been towed off the street: the game lets go of it (it is destroyed after).</summary>
        public Action<Car, Works.Job> Towed = (_, _) => { };
        /// <summary>The car Danny is in: never hooked, and let go if he gets into it on the hook.</summary>
        public Func<Car, bool> Taken = _ => false;
        /// <summary>A lamp or a hydrant is mended (the job, now closed).</summary>
        public Action<Works.Job> Mended = _ => { };
        public Func<Works> Works = () => null;
        public Func<double> Now = () => 0;
        public Func<Rect> View = () => default;

        readonly RoadGraph roads;
        readonly StreetLife life;
        readonly Transform parent;
        readonly Dictionary<string, VehicleData> vehicles;
        readonly Sounds sounds;
        readonly List<Obstacle> ahead = new();
        readonly System.Random rng = new(1908);
        int made;

        public StreetWorks(RoadGraph roads, StreetLife life, Transform parent, Dictionary<string, VehicleData> vehicles, Sounds sounds)
        {
            this.roads = roads;
            this.life = life;
            this.parent = parent;
            this.vehicles = vehicles;
            this.sounds = sounds;
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public static string TruckOf(string service) => service switch { Simulation.Works.Fire => "fire_engine", Simulation.Works.Repair or Simulation.Works.Mechanic => "works_truck", _ => "tow_truck" };

        public Unit Of(Works.Crew c) => Units.Find(u => u.Crew == c);

        /// <summary>Is this car on a tow truck's hook.</summary>
        public bool Hauling(Car c) => Units.Exists(u => u.Load == c);

        /// <summary>Everything off the street (a night begins, a game is loaded): the clock has every crew again.</summary>
        public void Clear()
        {
            Recall();
            Cars.Clear();
            Flow.Clear();
        }

        /// <summary>Every crew in the street handed back to the clock where it is (Danny sleeps).</summary>
        public void Recall()
        {
            foreach (var u in Units.ToArray()) Leave(u);
            Units.Clear();
        }

        // ------------------------------------------------------------------ into the street and out of it

        /// <summary>Every second or so: crews near Danny come into the street, those he has left go back to the clock.</summary>
        public void Attend()
        {
            var works = Works();
            if (works == null) return;
            Rect view = View(), near = Map.Grow(view, Active), keep = Map.Grow(view, Keep), seen = Map.Grow(view, Sight);
            foreach (var c in works.Crews)
            {
                if (c.Here || c.Job < 0) continue;
                var j = works.Get(c.Job);
                if (j == null) continue;
                bool there = c.Stage == Simulation.Works.Working, coming = c.Stage == Simulation.Works.Out;
                if (!(there || coming) || !near.Contains(j.At())) continue;
                if (there && seen.Contains(Stand(j, vehicles[TruckOf(c.Service)]).at)) continue;   // never put down where Danny would see it appear
                Bring(c, j, there, seen);
            }
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                var u = Units[i];
                Vector2 at = u.Truck.Pos;
                bool wanted = u.Job != null && u.Job.IsOpen() && keep.Contains(u.Job.At());
                // U010.5: on its way home it is the clock's as soon as all of it (and what it tows) has left the picture: with
                // the wide margin one held up just past the edge of the screen stood there for good
                Rect sight = u.Phase == "home" && (u.Truck.Speed < 12f || u.Stuck > 4f) ? Map.Grow(view, u.Truck.Reach + 30f) : seen;
                if (wanted || sight.Contains(at) || (u.Load != null && sight.Contains(u.Load.Pos)) || u.Men.Exists(m => !m.Down && seen.Contains(m.Pos))) continue;
                Leave(u);
                Units.RemoveAt(i);
            }
        }

        void Bring(Works.Crew c, Works.Job j, bool there, Rect seen)
        {
            var type = vehicles[TruckOf(c.Service)];
            Vector2 at;
            float heading;
            var (stand, standHeading) = Stand(j, type);
            if (there) { at = stand; heading = standHeading; }
            else if (!Start(c.At(), j.At(), seen, out at, out heading)) return;
            int paint = 0;
            foreach (var o in Works().Crews) { if (o == c) break; if (o.Service == c.Service) paint++; }
            if (c.Service == Simulation.Works.Recover) paint = 1;   // Doyle's own colours
            var truck = new Car(parent, type, paint, at, heading, "works") { Driven = true };
            truck.Model.Velocity = there ? Vector2.zero : MapMath.FromAngle(heading) * 80f;
            life.Flow.Made(truck);
            life.Extra.Add(truck);
            life.Flow.Changed = true;
            var u = new Unit { Crew = c, Job = j, Truck = truck, Goal = stand, GoalHeading = standHeading, Last = at, Phase = there ? "work" : "out" };
            c.Here = true;
            made++;
            Units.Add(u);
            if (there) Begin(u, true);
            else { Plan(u, stand); if (c.Service == Simulation.Works.Fire) sounds.PlayAt("emergency/siren", at, -8f, 1f, 2600f); }
            Did?.Invoke(u, there ? "at work when Danny came" : "on the way");
        }

        /// <summary>Where a crew coming from far off enters the street: a crossing out of sight on its way, nearest where the clock had it.</summary>
        bool Start(Vector2 from, Vector2 to, Rect seen, out Vector2 at, out float heading)
        {
            at = default;
            heading = 0;
            int best = -1;
            float bestCost = float.MaxValue;
            for (int i = 0; i < roads.Nodes.Length; i++)
            {
                if (roads.Links(i) == 0 || seen.Contains(roads.Nodes[i])) continue;
                float d = (roads.Nodes[i] - to).magnitude;
                if (d < 500f) continue;   // not round the corner from the job, unless nothing else will do
                float cost = (roads.Nodes[i] - from).magnitude * .6f + d;
                foreach (var u in Units) if ((u.Truck.Pos - roads.Nodes[i]).sqrMagnitude < 200f * 200f) cost += 3000f;
                if (cost < bestCost) { bestCost = cost; best = i; }
            }
            if (best < 0) return false;
            var path = roads.Path(best, roads.Nearest(to));
            int next = path != null && path.Count > 1 ? path[1] : roads.Onward(best, best, rng);
            Vector2 d0 = (roads.Nodes[next] - roads.Nodes[best]).normalized;
            at = roads.Nodes[best] + d0 * 70f + RoadGraph.Right(d0) * roads.LaneOf(best, next);
            heading = MapMath.Angle(d0);
            return true;
        }

        /// <summary>
        /// Where the truck stops for a job: in the right-hand lane of the nearest stretch of street. A tow truck pulls up
        /// ahead of the wreck so its tail is at the wreck's nose; a fire engine stops short of the fire; the repair gang
        /// pulls in beside the lamp or the hydrant.
        /// </summary>
        public (Vector2 at, float heading) Stand(Works.Job j, VehicleData type)
        {
            Vector2 p = j.At(), q = p;
            int a = -1, b = -1;
            float best = float.MaxValue;
            for (int i = 0; i < roads.Nodes.Length; i++)
                for (int k = 0; k < roads.Links(i); k++)
                {
                    int n = roads.Neighbour(i, k);
                    Vector2 dir = (roads.Nodes[n] - roads.Nodes[i]).normalized, lane = RoadGraph.Right(dir) * roads.LaneOf(i, n);
                    Vector2 c = MapMath.ClosestOnSegment(p, roads.Nodes[i] + lane, roads.Nodes[n] + lane);
                    float d = (c - p).magnitude;
                    if (d < best) { best = d; q = c; a = i; b = n; }
                }
            if (a < 0) return (p, 0);
            Vector2 f = (roads.Nodes[b] - roads.Nodes[a]).normalized;
            float half = type.size.x * .5f, room = Cars.TryGetValue(j.Id, out var car) && car != null ? car.Type.size.x * .5f : 40f;
            Vector2 at = j.Service switch
            {
                Simulation.Works.Tow or Simulation.Works.Recover => q + f * (room + half + 50f),   // U010.5: far enough on to be back in its lane
                Simulation.Works.Mechanic => q - f * (room + half + 34f),
                Simulation.Works.Fire => q - f * (half + 72f),
                _ => q - f * (half * .3f) + RoadGraph.Right(f) * 8f
            };
            // never across the far crossing: back along the street if it would stand in one
            float along = Vector2.Dot(at - roads.Nodes[a], f), length = (roads.Nodes[b] - roads.Nodes[a]).magnitude;
            if (along > length - 70f - half) at -= f * (along - (length - 70f - half));
            if (along < 70f + half) at += f * (70f + half - along);
            return (at, MapMath.Angle(f));
        }

        void Plan(Unit u, Vector2 to)
        {
            u.Plan = 4f;
            int from = roads.EndOfStreet(u.Truck.Pos, u.Truck.Heading), end = roads.Nearest(to);
            var path = from == end ? new List<int> { end } : roads.Path(from, end);
            if (path == null) { u.Route = null; return; }
            // the last crossing before the place, so the truck comes down the street the right way
            Vector2 f = MapMath.FromAngle(u.GoalHeading);
            if (u.Phase != "home")
            {
                int behind = -1;
                float bestD = float.MaxValue;
                for (int k = 0; k < roads.Links(end); k++)
                {
                    int n = roads.Neighbour(end, k);
                    float d = Vector2.Dot(roads.Nodes[n] - to, f);
                    if (d < 0 && -d < bestD) { bestD = -d; behind = n; }
                }
                if (behind >= 0 && Vector2.Dot(roads.Nodes[end] - to, f) > 0)
                {
                    path = from == behind ? new List<int> { behind } : roads.Path(from, behind);
                    if (path == null) return;
                }
            }
            var points = new List<Vector2>(roads.Lanes(u.Truck.Pos, path, true));
            if (u.Phase != "home") points.Add(to);
            u.Route = new TrafficDriver(points.ToArray(), 0);
            u.End = points.Count - 1;
        }

        void Leave(Unit u)
        {
            var c = u.Crew;
            double now = Now();
            c.Put(u.Truck.Pos);
            (c.FromX, c.FromY) = (c.X, c.Y);
            if (u.Job != null && u.Job.IsOpen())
            {
                if (u.Phase == "out") { c.Stage = Simulation.Works.Out; c.Since = now; c.Due = now + Simulation.Works.Travel(u.Truck.Pos, u.Job.At()); }
                else c.Stage = Simulation.Works.Working;   // its time to finish stands
            }
            else if (c.Stage != Simulation.Works.Idle) { c.Stage = Simulation.Works.Back; c.Since = now; c.Due = now + Simulation.Works.Travel(u.Truck.Pos, c.Home()); }
            c.Here = false;
            if (u.Load != null) { Towed(u.Load, u.Job); u.Load = null; }
            Remove(u, false);
            Did?.Invoke(u, "back to the clock");
        }

        void Remove(Unit u, bool all)
        {
            life.Extra.Remove(u.Truck);
            life.Flow.Changed = true;
            u.Truck.Active = false;
            u.Truck.Destroy();
            foreach (var m in u.Men) { life.Others.Remove(m); m.Destroy(); }
            u.Men.Clear();
            if (all && u.Load != null) { Towed(u.Load, u.Job); u.Load = null; }
        }

        // ------------------------------------------------------------------ every step

        public void Tick(float dt)
        {
            Rect seen = Map.Grow(View(), Sight);
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                var u = Units[i];
                u.Time += dt;
                switch (u.Phase)
                {
                    case "out": Drive(u, dt, seen); break;
                    case "work": Work(u, dt); break;
                    case "home": Drive(u, dt, seen); break;
                }
                Tow(u);
                foreach (var m in u.Men) m.Tick(dt);
            }
        }

        void Drive(Unit u, float dt, Rect seen)
        {
            var car = u.Truck;
            bool home = u.Phase == "home";
            Vector2 goal = home ? u.Crew.Home() : u.Goal;
            u.Plan -= dt;
            if (u.Route == null && u.Plan <= 0) { if (home) Away(u, seen); else Plan(u, goal); }
            if (u.Route == null)
            {
                car.Hold();
                u.Stuck += dt;
                if (!home && Reached(u, car, float.MaxValue)) Begin(u, false);
                return;
            }
            // the bell all the way out, for the fire engine
            if (!home && u.Crew.Service == Simulation.Works.Fire && (u.Bell -= dt) <= 0) { u.Bell = 2.4f; sounds.PlayAt("emergency/bell", car.Pos, -4f, 1f, 2400f); Clear(car); }
            life.Obstacles(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead);
            if (u.Load != null) ahead.RemoveAll(o => o.Owner == u.Load);
            // the car it has come for is where it means to stop, not something in its way (the fire engine draws up close behind it)
            bool tows = u.Crew.Service is Simulation.Works.Tow or Simulation.Works.Recover;
            if (!home && u.Job != null && Cars.TryGetValue(u.Job.Id, out var wanted) && wanted != null)
            {
                if (tows) Round(u, wanted);
                else if ((car.Pos - goal).sqrMagnitude < 260f * 260f) ahead.RemoveAll(o => o.Owner == wanted);
            }
            GetBy(u, dt, home || (car.Pos - goal).sqrMagnitude > 420f * 420f);
            if (u.Passing != null) ahead.RemoveAll(o => o.Owner == u.Passing);
            Squeeze(u, dt);
            u.Route.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead, car, false, out car.Steer, out car.Throttle, out car.Brake);
            if ((u.Passing != null || car.Through.Count > 0 || u.Creep) && car.Speed > (u.Creep ? 22f : car.Through.Count > 0 ? 45f : 80f) * TrafficDriver.Pace) car.Throttle = false;
            if (u.Back > 0) { car.Throttle = false; car.Brake = true; car.Steer = -car.Steer; }
            bool last = u.Route.Next >= u.End || u.Route.Next == 0;
            float left = (car.Pos - goal).magnitude;
            if (!home && last && left < 160f && car.Speed > 70f) { car.Throttle = false; car.Brake = true; }
            // stuck: it has not got on for a while
            if ((car.Pos - u.Last).sqrMagnitude > 30f * 30f) { u.Last = car.Pos; u.Stuck = 0; }
            else u.Stuck += dt;
            if (!home)
            {
                // U010.5: past the end of its way. Near enough is there; further off it comes round again by the streets. Its route used
                // to begin afresh, and the truck turned in over the pavement toward where it had come from until something held it
                bool over = u.Route.Next == 0;
                bool there = (last && left < Arrive) || (over && left < 130f) || Reached(u, car, left);
                if (over && !there) { Plan(u, goal); return; }
                if (there) { car.Hold(); Begin(u, false); return; }
                // a truck that cannot get through goes on where nobody is looking
                if (u.Stuck > 14f && !seen.Contains(car.Pos))
                {
                    if (!seen.Contains(u.Goal)) { car.Place(u.Goal, u.GoalHeading); Begin(u, false); }
                    else { var (at, h) = Nearer(car.Pos, u.Goal, seen); car.Place(at, h); Plan(u, goal); }
                    u.Stuck = 0;
                    Did?.Invoke(u, "moved on out of sight");
                    return;
                }
                if (last && left < 60f) return;
            }
            // U010.5: and one that cannot get on going home tries another way (handed to the clock once it is out of the picture: Attend)
            if (home && u.Stuck > 16f) { u.Stuck = 0; u.Tries++; u.Passing = null; Away(u, seen); return; }
            if (home && (u.Route.Next == 0 || (u.Route.Next >= u.End && (car.Pos - u.Route.Route[u.End]).magnitude < 80f))) Away(u, seen);
        }

        /// <summary>U010.5: a tow truck goes round the wreck it has come for and stops ahead of it, once the other lane is clear.</summary>
        void Round(Unit u, Car wreck)
        {
            var c = u.Truck;
            Vector2 f = MapMath.FromAngle(c.Heading), left = new(f.y, -f.x), rel = wreck.Pos - c.Pos;
            float along = Vector2.Dot(rel, f), half = c.Type.size.x * .5f;
            if (u.Passing != null || u.Back > 0 || along < 0 || along > 330f || Mathf.Abs(Vector2.Dot(rel, left)) > 44f) return;
            if (!Room(c, c.Pos + left * TrafficDriver.Overtake - f * 30f, f, along + wreck.Type.size.x + half + 60f, wreck)) return;
            if (along < half + wreck.Type.size.x * .5f + 40f) { if (u.Stuck > 2f && Room(c, c.Pos - f * half, -f, 90f, null)) u.Back = 1.2f; return; }   // too close to swing out
            u.Passing = wreck;
            u.Over = 14f;
        }

        /// <summary>
        /// U010.5: the last resort. A truck that has been about one spot for most of a minute, whatever it tried, and whoever was
        /// asked to make room, creeps past the cars before it without touching it. It is never left standing in the street for good.
        /// </summary>
        void Squeeze(Unit u, float dt)
        {
            var c = u.Truck;
            if ((c.Pos - u.Spot).sqrMagnitude > 130f * 130f) { u.Spot = c.Pos; u.Hemmed = 0; }
            else u.Hemmed += dt;
            Vector2 f = MapMath.FromAngle(c.Heading), s = MapMath.Orthogonal(f);
            // Danny before its nose, watching: it turns out round him at a walk, and stops if there is no room for that
            u.Creep = false;
            if (u.Hemmed > 10f)
                foreach (var o in ahead)
                    if (o.Owner is Person { Id: "danny" } && InWay(o))
                    {
                        if (Vector2.Dot(o.Pos - c.Pos, f) > c.Type.size.x * .5f + 26f) u.Creep = true;
                        else if (u.Back <= 0 && u.Waited > 2f && Room(c, c.Pos - f * c.Type.size.x * .5f, -f, 70f, null)) { u.Passing = null; u.Waited = 0; u.Back = 1.8f; }   // right at its bumper: back a little first
                    }
            if (u.Creep) ahead.RemoveAll(o => o.Owner is Person { Id: "danny" });
            u.Squeeze -= dt;
            u.Jam -= dt;
            if (c.Through.Count > 0)
            {
                // let go only once it is clear of them, or they would be pushed apart
                c.Through.RemoveWhere(k => k.Destroyed || !k.Active || (u.Squeeze <= 0 && (k.Pos - c.Pos).sqrMagnitude > 150f * 150f) || (k.Pos - c.Pos).sqrMagnitude > 240f * 240f);
                if (u.Squeeze > 0) Within();
                ahead.RemoveAll(o => o.Owner is Car k && c.Through.Contains(k));
            }
            // two crews nose to nose (the engine going home, the tow truck coming) would wait for each other: they give way in a few
            // seconds; and one that has just got out of a jam does not begin its wait afresh behind the next car of it
            if (u.Squeeze > 0 || u.Hemmed < 7f || u.Stuck < 2f) return;
            if (u.Hemmed < (u.Jam > 0 ? 12f : 30f) && !ahead.Exists(o => o.Owner is Car k && k != c && InWay(o) && Units.Exists(x => x.Truck == k && x.Phase != "work"))) return;
            Within();
            if (c.Through.Count == 0) return;
            u.Squeeze = 9f;
            u.Jam = 45f;
            u.Back = 0;
            ahead.RemoveAll(o => o.Owner is Car k && c.Through.Contains(k));
            Did?.Invoke(u, "squeezing past");

            bool InWay(Obstacle o)
            {
                float along = Vector2.Dot(o.Pos - c.Pos, f);
                return along > 0 && along < 230f && Mathf.Abs(Vector2.Dot(o.Pos - c.Pos, s)) < o.Radius + TrafficDriver.Clearance;
            }

            // all of the jam before it, not only the first car: the second stopped it again on the spot. Never Danny's, nor one he is in
            void Within()
            {
                foreach (var o in ahead)
                    if (o.Owner is Car k && k != c && k != u.Load && k.Owner != "danny" && k.Occupant?.Id != "danny" && InWay(o)) c.Through.Add(k);
                // and what it stands flank to flank with: that holds it as surely as a car in front
                foreach (var k in life.Cars())
                    if (k != c && k != u.Load && k.Active && k.Owner != "danny" && k.Occupant?.Id != "danny" && (k.Pos - c.Pos).sqrMagnitude < 150f * 150f) c.Through.Add(k);
            }
        }

        /// <summary>
        /// U010.5: held up by something that will not go (the burnt-out car it came for, a car left standing): backs off if it has
        /// its nose against it, and goes round by the other lane once that is clear. Traffic that only waits is waited for.
        /// </summary>
        void GetBy(Unit u, float dt, bool may)
        {
            var c = u.Truck;
            Vector2 f = MapMath.FromAngle(c.Heading), left = new(f.y, -f.x);
            float half = c.Type.size.x * .5f;
            if (u.Back > 0) { u.Back -= dt; if (!Room(c, c.Pos - f * half, -f, 70f, null)) u.Back = 0; return; }
            if (u.Passing != null)
            {
                u.Over -= dt;
                var o = u.Passing;
                if (o.Destroyed || !o.Active || u.Over <= 0 || Vector2.Dot(o.Pos - c.Pos, f) < -(o.Type.size.x * .5f + half + 12f)) u.Passing = null;
                else { u.Route.Shift = Mathf.MoveTowards(u.Route.Shift, TrafficDriver.Overtake, 90f * dt); return; }
            }
            u.Route.Shift = Mathf.MoveTowards(u.Route.Shift, 0, 45f * dt);
            u.Waited = Mathf.Abs(c.Model.ForwardSpeed) < 6f ? u.Waited + dt : 0;
            if (!may || u.Waited < 2f) return;
            Car blocker = null;
            float near = half + 230f;
            foreach (var o in ahead)
            {
                if (o.Owner is not Car k || k == c || k == u.Load) continue;
                Vector2 rel = o.Pos - c.Pos;
                float along = Vector2.Dot(rel, f);
                if (along > 0 && along < near && Mathf.Abs(Vector2.Dot(rel, left)) < o.Radius + TrafficDriver.Clearance) { near = along; blocker = k; }
            }
            Aside(c, f, half);
            if (blocker == null || blocker.Speed > 4f) { if (u.Waited > 9f) { u.Waited = 0; u.Back = 1.6f; } return; }
            // a driver waiting in a queue goes on in a moment; after a good while they are gone round too
            if (blocker.Driven && !blocker.Damage.EngineDead && u.Waited < 9f) return;
            if (near - blocker.Type.size.y * .5f - half < 95f && u.Tries % 6 < 4 && Room(c, c.Pos - f * half, -f, 110f, null)) { u.Tries++; u.Waited = 1f; u.Back = 1.5f; return; }
            float reach = near + blocker.Type.size.x + 120f;
            if (!Room(c, c.Pos + left * TrafficDriver.Overtake - f * 30f, f, reach, blocker)) return;
            u.Passing = blocker;
            u.Over = 12f;
            u.Waited = 0;
            u.Tries = 0;
        }

        /// <summary>For the developer tools and the smoke run: how a truck is getting on, and what stands in its way.</summary>
        public string Held(Unit u)
        {
            var c = u.Truck;
            life.Obstacles(c.Pos, c.Heading, 0, ahead);
            Vector2 f = MapMath.FromAngle(c.Heading), s = MapMath.Orthogonal(f);
            var by = ahead.Where(o => o.Owner != c && Vector2.Dot(o.Pos - c.Pos, f) > 0 && Mathf.Abs(Vector2.Dot(o.Pos - c.Pos, s)) < o.Radius + TrafficDriver.Clearance).OrderBy(o => (o.Pos - c.Pos).sqrMagnitude)
                .Select(o => $"{(o.Owner is Car k ? $"{k.Type.id} ({k.Owner}{(k.Driven ? ", driven" : "")}{(k == u.Load ? ", its load" : "")})" : o.Owner is Person p ? "somebody on foot, " + p.Id : "something")} {(o.Pos - c.Pos).magnitude:0}").Distinct().Take(3);
            return $"{u.Phase}/{u.Step} at ({c.Pos.x:0}, {c.Pos.y:0}) facing {c.Heading:0.0}, speed {c.Speed:0}, still {u.Stuck:0} s, tries {u.Tries}, back {u.Back:0.0}, passing {(u.Passing != null ? u.Passing.Type.id : "nothing")}, {(u.Route == null ? "no way" : $"way {u.Route.Next}/{u.End} to {u.Route.Route[u.Route.Next]}")}, goal {(u.Phase == "home" ? "home" : $"{(u.Goal - c.Pos).magnitude:0} px")}; ahead: {string.Join(", ", by.DefaultIfEmpty("nothing"))}";
        }

        /// <summary>U010.5: people standing before a truck that wants to be off (they came to look) step out of its way.</summary>
        void Aside(Car c, Vector2 f, float half)
        {
            Vector2 s = MapMath.Orthogonal(f);
            bool any = false;
            foreach (var o in ahead)
            {
                if (o.Owner is not Person who) continue;
                Vector2 rel = o.Pos - c.Pos;
                float along = Vector2.Dot(rel, f), off = Vector2.Dot(rel, s);
                if (along < 0 || along > half + 120f || Mathf.Abs(off) > o.Radius + TrafficDriver.Clearance) continue;
                foreach (var p in life.Everyone()) if (p.Body == who) { p.Brain.Aside(s * (off < 0 ? -1f : 1f), c.Pos); any = true; break; }
            }
            if (any) sounds.PlayAt("emergency/bell", c.Pos, -12f, 1f, 900f);
        }

        /// <summary>No car in a strip of street as wide as a lane, from a place this far one way.</summary>
        bool Room(Car c, Vector2 from, Vector2 way, float reach, Car but)
        {
            Vector2 side = MapMath.Orthogonal(way);
            foreach (var o in life.Cars())
            {
                if (o == c || o == but || !o.Active || Units.Exists(u => u.Truck == c && u.Load == o)) continue;
                Vector2 rel = o.Pos - from;
                float along = Vector2.Dot(rel, way), coming = Vector2.Dot(o.Model.Velocity, way) < -20f ? 220f : 0;
                if (along > -o.Type.size.y * .5f && along < reach + o.Type.size.x * .5f + coming && Mathf.Abs(Vector2.Dot(rel, side)) < 24f + o.Type.size.y * .5f) return false;
            }
            return true;
        }

        /// <summary>
        /// Stopped near enough to work from: a tow truck or the repair gang by the job; the fire engine within its hoses'
        /// reach (cars stopped behind a burning one can keep it back from its place, and the men run the hoses out on foot; held up for long, they run them further).
        /// </summary>
        static bool Reached(Unit u, Car car, float left)
        {
            if (u.Job == null || car.Speed >= 6f) return false;
            float d = (car.Pos - u.Job.At()).magnitude;
            return u.Crew.Service == Simulation.Works.Fire ? u.Stuck > 3f && d < 340f + Mathf.Clamp((u.Stuck - 8f) * 40f, 0f, 260f) : d < 170f + car.Type.size.x * .5f && u.Stuck > (u.Crew.Service is Simulation.Works.Tow or Simulation.Works.Recover && left > 120f ? 9f : 1.5f) && left < 360f;
        }

        /// <summary>Home, or near it: on to a crossing well out of sight, where the clock takes it again.</summary>
        void Away(Unit u, Rect seen)
        {
            int from = roads.EndOfStreet(u.Truck.Pos, u.Truck.Heading), best = -1;
            Vector2 f = MapMath.FromAngle(u.Truck.Heading);
            float bestScore = float.MinValue;
            for (int i = 0; i < roads.Nodes.Length; i++)
            {
                if (roads.Links(i) == 0 || seen.Contains(roads.Nodes[i])) continue;
                // the way it faces rather than behind it: it does not turn round in the street to leave
                Vector2 to = roads.Nodes[i] - u.Truck.Pos;
                float d = to.magnitude, score = -Mathf.Abs(d - 1300f) + R(0, 300f) + 500f * Vector2.Dot(to / Mathf.Max(d, 1f), f);
                if (score > bestScore) { bestScore = score; best = i; }
            }
            var path = best < 0 ? null : from == best ? new List<int> { best } : roads.Path(from, best, u.Tries < 3 ? Behind(from, u.Truck.Pos) : -1) ?? roads.Path(from, best);
            if (path == null) { u.Route = null; u.Plan = 3f; return; }
            u.Route = new TrafficDriver(roads.Lanes(u.Truck.Pos, path, true), 0);
            u.End = u.Route.Route.Length - 1;
        }

        /// <summary>The crossing at the other end of the street it stands in.</summary>
        int Behind(int from, Vector2 at)
        {
            int best = -1;
            float most = .6f;
            Vector2 d = (at - roads.Nodes[from]).normalized;
            for (int k = 0; k < roads.Links(from); k++)
            {
                int n = roads.Neighbour(from, k);
                float dot = Vector2.Dot((roads.Nodes[n] - roads.Nodes[from]).normalized, d);
                if (dot > most) { most = dot; best = n; }
            }
            return best;
        }

        /// <summary>The crossing out of sight nearest the goal, facing on toward it.</summary>
        (Vector2, float) Nearer(Vector2 from, Vector2 goal, Rect seen)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < roads.Nodes.Length; i++)
            {
                if (roads.Links(i) == 0 || seen.Contains(roads.Nodes[i])) continue;
                float d = (roads.Nodes[i] - goal).magnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return (from, 0);
            var path = roads.Path(best, roads.Nearest(goal));
            int next = path != null && path.Count > 1 ? path[1] : roads.Onward(best, best, rng);
            Vector2 d0 = (roads.Nodes[next] - roads.Nodes[best]).normalized;
            return (roads.Nodes[best] + d0 * 60f + RoadGraph.Right(d0) * roads.LaneOf(best, next), MapMath.Angle(d0));
        }

        /// <summary>Drivers ahead of an engine with its bell going pull over and wait.</summary>
        void Clear(Car engine)
        {
            Vector2 f = MapMath.FromAngle(engine.Heading);
            foreach (var m in life.Flow.Motors)
            {
                if (m.Car == null) continue;
                Vector2 rel = m.Car.Pos - engine.Pos;
                float along = Vector2.Dot(rel, f);
                if (along > -60f && along < 420f && Mathf.Abs(Vector2.Dot(rel, MapMath.Orthogonal(f))) < 120f) m.Yield = 3f;
            }
        }

        // ------------------------------------------------------------------ at work

        Person Man(Unit u, Vector2 at, float facing, int k)
        {
            string look = u.Crew.Service == Simulation.Works.Fire ? "characters/fireman" : "characters/worker";
            int seed = 8100 + made * 17 + k;
            var p = new Person(parent, "works:" + u.Crew.Name, look, Appearances.Pick(look, null, seed), seed) { Active = true };
            p.Place(at, facing);
            u.Men.Add(p);
            life.Others.Add(p);
            return p;
        }

        /// <summary>The truck has stopped by the job: the men get down. Straight to their places if the work was under way already.</summary>
        void Begin(Unit u, bool already)
        {
            var c = u.Crew;
            var j = u.Job;
            u.Phase = "work";
            u.Step = 0;
            u.Time = 0;
            u.Truck.Hold();
            u.Truck.Model.Velocity = Vector2.zero;
            double now = Now();
            if (j == null || !j.IsOpen()) { GoHome(u); return; }
            if (!already) Works().Start(c, j, now);
            Vector2 f = MapMath.FromAngle(u.Truck.Heading), side = -RoadGraph.Right(f), back = u.Truck.Pos - f * (u.Truck.Type.size.x * .5f + 10f);
            Vector2 door = u.Truck.Pos + side * (u.Truck.Type.size.y * .5f + 14f) + f * (u.Truck.Type.size.x * .2f);
            u.Posts.Clear();
            Cars.TryGetValue(j.Id, out var car);
            float done = already ? Mathf.Clamp01(1f - (float)((c.Due - now) / Simulation.Works.WorkTime(j))) : 0;
            switch (c.Service)
            {
                case Simulation.Works.Mechanic:
                    if (car == null || car.Root == null) { Works().Close(j, now, "the car was gone"); u.Job = null; GoHome(u); return; }
                    // round it first on the side he comes from, then in under the hood
                    Vector2 nose = MapMath.FromAngle(car.Heading), flank = MapMath.Orthogonal(nose);
                    if (Vector2.Dot(flank, u.Truck.Pos + side * 60f - car.Pos) < 0) flank = -flank;
                    u.Posts.Add(car.Pos + flank * (car.Type.size.y * .5f + 14f) - nose * 12f);
                    u.Posts.Add(car.Pos + nose * (car.Type.size.x * .5f + 13f) + flank * 5f);
                    Man(u, already ? u.Posts[1] : door, u.Truck.Heading, 0);
                    if (already) { u.Step = 2; u.Time = done * Simulation.Works.WorkTime(j); u.Men[0].Act("work", 60f); }
                    break;
                case Simulation.Works.Tow:
                case Simulation.Works.Recover:
                    if (car == null || car.Root == null) { Works().Close(j, now, "the car was gone"); u.Job = null; GoHome(u); return; }
                    // the end of the wreck nearest the truck's tail is where the chain goes
                    Vector2 cf = MapMath.FromAngle(car.Heading) * (car.Type.size.x * .5f + 6f);
                    u.Hook = (car.Pos + cf - back).sqrMagnitude < (car.Pos - cf - back).sqrMagnitude ? car.Pos + cf : car.Pos - cf;
                    u.Posts.Add(u.Hook + (u.Hook - car.Pos).normalized * 6f);
                    u.Posts.Add(back + side * 16f);
                    Man(u, already ? (done > .5f ? u.Posts[1] : u.Posts[0]) : door, u.Truck.Heading, 0);
                    if (done > .5f) { u.Step = 2; Hitch(u, car, 1f); }
                    break;
                case Simulation.Works.Fire:
                    Vector2 fire = car != null ? car.Pos : j.At(), toward = (u.Truck.Pos - fire).normalized;
                    for (int k = 0; k < 2; k++) u.Posts.Add(fire + MapMath.Rotate(toward, (k == 0 ? -.7f : .7f)) * 62f);
                    u.Posts.Add(u.Truck.Pos + side * (u.Truck.Type.size.y * .5f + 12f) - f * 20f);
                    for (int k = 0; k < 3; k++) Man(u, already ? u.Posts[k] : door + f * (k * 14f - 14f), u.Truck.Heading, k);
                    if (done > 0 && car != null) car.Damage.Doused = Mathf.Max(car.Damage.Doused, done);
                    break;
                default:
                    Vector2 what = j.At(), across = (what - u.Truck.Pos).normalized;
                    Vector2 along = new(-across.y, across.x);
                    u.Posts.Add(what - across * 13f + along * 9f);
                    u.Posts.Add(what - across * 13f - along * 11f);
                    for (int k = 0; k < 2; k++) Man(u, already ? u.Posts[k] : door + f * (k * 16f - 8f), u.Truck.Heading, k);
                    if (j.Kind == "hydrant") Flow[j.Id] = already ? Mathf.Clamp01(1f - done * 3f) : 1f;
                    break;
            }
            Did?.Invoke(u, already ? "at work" : "arrived");
        }

        /// <summary>Walks a man toward a place; true once he is there.</summary>
        static bool Walk(Person p, Vector2 to, bool run = false)
        {
            Vector2 d = to - p.Pos;
            if (d.magnitude < 5f) { p.Move = Vector2.zero; p.Running = false; return true; }
            p.Move = d.normalized;
            p.Running = run;
            p.AimPoint = to;
            return false;
        }

        void Work(Unit u, float dt)
        {
            var j = u.Job;
            var now = Now();
            u.Truck.Hold();
            if (j == null || !j.IsOpen()) { Pack(u, dt); return; }
            // a man of theirs shot or knocked down: they get out of there and leave it for another day
            if (u.Men.Exists(m => m.Down)) { Works().Recall(u.Crew, now); j.Stage = Simulation.Works.Queued; j.Crew = -1; j.Note = "the crew was attacked"; Finished(u); return; }
            Cars.TryGetValue(j.Id, out var car);
            if (car == null && u.Load != null) car = u.Load;   // on the hook already: no longer the street's
            switch (u.Crew.Service)
            {
                case Simulation.Works.Tow:
                case Simulation.Works.Recover: TowWork(u, car, dt, now); break;
                case Simulation.Works.Mechanic: MendWork(u, car, dt, now); break;
                case Simulation.Works.Fire: FireWork(u, car, dt, now); break;
                default: RepairWork(u, dt, now); break;
            }
        }

        void TowWork(Unit u, Car car, float dt, double now)
        {
            var man = u.Men[0];
            if (car == null || car.Root == null || !car.Active) { Works().Close(u.Job, now, "the car was gone"); Finished(u); return; }
            if (Taken(car))
            {
                // Danny got in and drove it off: the job is over, and the hook lets go
                if (u.Load == car) { u.Load = null; Solid(car, true); }
                Cars.Remove(u.Job.Id);
                Works().Close(u.Job, now, "driven off");
                Finished(u);
                return;
            }
            switch (u.Step)
            {
                case 0:   // down from the cab and round to the wreck
                    if (Walk(man, u.Posts[0]) || u.Time > 15f) { u.Step = 1; u.Time = 0; man.AimPoint = car.Pos; man.Act("work", 5f); sounds.PlayAt("works/chain", car.Pos, -6f, 1f, 900f); }
                    break;
                case 1:   // the chain on
                    man.AimPoint = car.Pos;
                    if (u.Time > 5f && (Walk(man, u.Posts[1]) || u.Time > 15f)) { u.Step = 2; u.Time = 0; Hitch(u, car, 0); man.Act("work", 6f); sounds.PlayAt("works/winch", u.Truck.Pos, -4f, 1f, 1000f); }
                    break;
                case 2:   // the winch: the wreck comes up behind the truck
                    man.AimPoint = car.Pos;
                    u.Lift = Mathf.MoveTowards(u.Lift, 1f, dt / 6f);
                    if (u.Lift >= 1f && u.Time > 6f)
                    {
                        Works().Close(u.Job, now, "towed away");
                        Did?.Invoke(u, "hooked up");
                        Finished(u);
                        if (u.Crew.Service == Simulation.Works.Recover) u.Linger = 10f;
                    }
                    break;
            }
        }

        /// <summary>
        /// U010.5: Doyle's man and Danny's car: once round it to see what it wants, then under the hood with his wrenches as long
        /// as the job takes. One he finds past mending at the kerb he says so and leaves for the tow.
        /// </summary>
        void MendWork(Unit u, Car car, float dt, double now)
        {
            var man = u.Men[0];
            if (car == null || car.Root == null || !car.Active || (Taken(car) && car.Speed > 45f) || (car.Pos - u.Truck.Pos).magnitude > 420f)
            {
                Cars.Remove(u.Job.Id);
                Works().Close(u.Job, now, "driven off");
                Did?.Invoke(u, "nothing to mend");
                Finished(u);
                return;
            }
            switch (u.Step)
            {
                case 0:
                    if (Walk(man, u.Posts[0]) || u.Time > 14f) { u.Step = 1; u.Time = 0; man.AimPoint = car.Pos; man.Act("lean", 3f); Did?.Invoke(u, "looking it over"); }
                    break;
                case 1:
                    man.AimPoint = car.Pos;
                    if (u.Time < 3.2f) break;
                    if (car.Damage.EngineDead)
                    {
                        Cars.Remove(u.Job.Id);
                        Works().Close(u.Job, now, "past mending there");
                        Did?.Invoke(u, "past mending");
                        Finished(u);
                        break;
                    }
                    if (Walk(man, u.Posts[1]) || u.Time > 12f) { u.Step = 2; u.Time = 0; man.Act("work", 90f); }
                    break;
                case 2:
                    man.AimPoint = car.Pos;
                    if (man.Gesture == "") man.Act("work", 30f);
                    if (Mathf.Abs(u.Time % 3.7f) < dt) sounds.PlayAt("works/wrench", car.Pos, -9f, R(.9f, 1.12f), 700f);
                    if (u.Time < Simulation.Works.WorkTime(u.Job)) break;
                    Cars.Remove(u.Job.Id);
                    Works().Close(u.Job, now, "mended");
                    Did?.Invoke(u, "serviced");
                    Finished(u);
                    break;
            }
        }

        /// <summary>U010.5: this one is out of the street now, wherever it is, and the clock has its crew (Danny rode off with it).</summary>
        public void HandOver(Unit u) { if (Units.Remove(u)) Leave(u); }

        /// <summary>The wreck is the truck's now: no longer in the street's way, and it comes along behind.</summary>
        void Hitch(Unit u, Car car, float lift)
        {
            u.Load = car;
            u.Lift = lift;
            u.LoadFrom = car.Pos;
            u.LoadHeading = car.Heading;
            Cars.Remove(u.Job.Id);
            if (life.Wrecks.Remove(car)) life.Extra.Add(car);   // still drawn, and still in the traffic's way, on the hook
            life.Flow.Changed = true;
            Solid(car, false);
        }

        /// <summary>A car's colliders off while it hangs on the hook, on again once it is let go or home.</summary>
        public static void Solid(Car car, bool on)
        {
            if (car?.Root == null) return;
            foreach (var col in car.Root.GetComponents<Collider2D>()) col.enabled = on;
        }

        /// <summary>Where a towed car is: drawn up from where it stood behind the truck, then trailing it like a cart.</summary>
        void Tow(Unit u)
        {
            var car = u.Load;
            if (car == null) return;
            var t = u.Truck;
            Vector2 f = MapMath.FromAngle(t.Heading), hitch = t.Pos - f * (t.Type.size.x * .5f + 2f);
            float length = car.Type.size.x * .5f + 4f;
            Vector2 behind;
            float heading;
            if (u.Lift < 1f)
            {
                // the nose turns toward the truck as the chain takes it, and the whole car slides up
                float k = Mathf.SmoothStep(0, 1, u.Lift);
                Vector2 end = hitch - f * length;
                behind = Vector2.Lerp(u.LoadFrom, end, k);
                float toward = MapMath.Angle(hitch - behind);
                float start = Mathf.Abs(MapMath.AngleDifference(u.LoadHeading, toward)) < Mathf.PI * .5f ? u.LoadHeading : u.LoadHeading + Mathf.PI;
                heading = MapMath.LerpAngle(start, t.Heading, k);
            }
            else
            {
                Vector2 d = hitch - car.Pos;
                if (d.sqrMagnitude < 1f) d = f;
                heading = MapMath.Angle(d);
                behind = hitch - d.normalized * length;
            }
            car.Place(behind, heading);
        }

        void FireWork(Unit u, Car car, float dt, double now)
        {
            bool out_ = car == null || car.Root == null || !car.Active || !Burning(car);
            int at = 0;
            for (int k = 0; k < u.Men.Count; k++)
            {
                var m = u.Men[k];
                if (Walk(m, u.Posts[k], u.Step == 0)) { at++; if (car != null) m.AimPoint = k < 2 ? car.Pos : car.Pos; }
            }
            // the hoses reach from where the men are if they cannot get round
            if (u.Step == 0 && (at >= 2 || u.Time > 18f)) { u.Step = 1; u.Time = 0; }
            if (u.Step == 1 && car != null)
            {
                // two hoses on it: the flames go down, steam goes up
                car.Damage.Doused = Mathf.MoveTowards(car.Damage.Doused, 1f, dt / 22f);
                if (car.Damage.Doused >= 1f) out_ = true;
            }
            if (out_ && u.Step >= 1)
            {
                if (car != null) car.Damage.Doused = 1f;
                Works().Close(u.Job, now, "put out");
                Did?.Invoke(u, "fire out");
                Finished(u);
            }
            else if (out_ && u.Time > 4f) { Works().Close(u.Job, now, "burnt out before the engine came"); Finished(u); }
        }

        public static bool Burning(Car c)
        {
            var d = c.Damage;
            if (d.Doused >= 1f) return false;
            bool frontFire = d.Level[CarDamage.Front] >= 2;
            return d.Stage == CarDamage.Totalled ? d.DeadTime < 150f : frontFire;
        }

        /// <summary>Is a hose man playing water on the fire just now (for the spray).</summary>
        public bool Hosing(Unit u, int k) => u.Phase == "work" && u.Crew.Service == Simulation.Works.Fire && u.Step == 1 && k < 2 && k < u.Men.Count && u.Job != null && !u.Men[k].Down && (u.Men[k].Pos - u.Posts[k]).magnitude < 30f;

        void RepairWork(Unit u, float dt, double now)
        {
            var j = u.Job;
            int at = 0;
            for (int k = 0; k < u.Men.Count; k++) if (Walk(u.Men[k], u.Posts[k])) { at++; u.Men[k].AimPoint = j.At(); }
            if (u.Step == 0 && (at == u.Men.Count || u.Time > 20f)) { u.Step = 1; u.Time = 0; foreach (var m in u.Men) m.Act("work", 40f); }
            if (u.Step != 1) return;
            if (j.Kind == "hydrant" && Flow.TryGetValue(j.Id, out float flow))
            {
                // the valve first: the water dies away, then the new hydrant goes on
                Flow[j.Id] = Mathf.MoveTowards(flow, 0, dt / 7f);
                if (Mathf.Abs(u.Time % 3.4f) < dt) sounds.PlayAt("works/wrench", j.At(), -9f, R(.9f, 1.1f), 700f);
            }
            else if (Mathf.Abs(u.Time % 4.1f) < dt) sounds.PlayAt("works/wrench", j.At(), -10f, R(.95f, 1.15f), 700f);
            if (u.Time < Simulation.Works.WorkTime(j)) return;
            foreach (var m in u.Men) m.Act("", 0);
            Works().Close(j, now, j.Kind == "hydrant" ? "a new hydrant put on" : "the glass and the mantle replaced");
            Flow.Remove(j.Id);
            Mended(j);
            Did?.Invoke(u, "mended");
            Finished(u);
        }

        /// <summary>The job is over (done, or given up): the men pack up.</summary>
        static void Finished(Unit u)
        {
            u.Job = null;
            u.Step = 0;
            u.Time = 0;
            foreach (var m in u.Men) m.Act("", 0);
        }

        /// <summary>The work is done: the men climb back up, and off they go.</summary>
        void Pack(Unit u, float dt)
        {
            if (u.Linger > 0) { u.Linger -= dt; u.Time = 0; return; }
            Vector2 f = MapMath.FromAngle(u.Truck.Heading), side = -RoadGraph.Right(f);
            Vector2 door = u.Truck.Pos + side * (u.Truck.Type.size.y * .5f + 12f);
            for (int k = u.Men.Count - 1; k >= 0; k--)
            {
                var m = u.Men[k];
                if (m.Down) continue;
                if (!Walk(m, door + f * (k * 12f - 12f))) continue;
                life.Others.Remove(m);
                m.Destroy();
                u.Men.RemoveAt(k);
            }
            if (u.Men.TrueForAll(m => m.Down) || u.Time > 25f) GoHome(u);
        }

        void GoHome(Unit u)
        {
            foreach (var m in u.Men) if (!m.Down) { life.Others.Remove(m); m.Destroy(); }
            u.Men.RemoveAll(m => !m.Down);
            u.Phase = "home";
            u.Job = null;
            u.Route = null;
            u.Plan = 0;
            u.Stuck = u.Waited = u.Back = 0;
            u.Tries = 0;
            u.Passing = null;
            Did?.Invoke(u, "going home");
        }

        // ------------------------------------------------------------------ pictures

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var u in Units)
                foreach (var m in u.Men) m.Draw(city, camera, light);
        }
    }
}
