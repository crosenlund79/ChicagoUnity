using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008, the city moves on: what goes wrong in the street is found, telephoned in and worked off by the city's crews,
    /// whether Danny is there or not. Wrecks wait for a tow truck (a fire for the engine first), a hydrant knocked over
    /// sprays till the repair gang shuts it off, a lamp put out stays dark till they come with the ladder; cars Danny took
    /// and left are hauled off in time. Now and then the city makes trouble of its own: a car breaks down, two drivers
    /// meet at a crossing, a lamp fails, an engine catches fire. Passers-by look, step back, say so; drivers slow down
    /// past it and pull over for the engine. None of it touches what the police know.
    /// </summary>
    public partial class Game
    {
        StreetWorks streetWorks;
        Breakage breakage;
        Transform worksParent;
        internal int[] hydrants;
        float worksDue, autonomyDue = 45f, reactDue;
        readonly System.Random worksRng = new(1933);
        /// <summary>When Danny last had each car he took that is not his (to know when it has been left standing).</summary>
        readonly Dictionary<Car, double> lastHad = new();
        /// <summary>Cars towed off by the clock while somebody could see them: they go when nobody is looking.</summary>
        readonly List<Car> towLater = new();
        /// <summary>The parked cars a tow truck took tonight; their owners have them back in the morning.</summary>
        readonly HashSet<int> parkedAway = new();
        /// <summary>The drivers standing by a smash or a breakdown until the tow truck comes, by job.</summary>
        readonly Dictionary<int, List<Person>> standing = new();
        readonly HashSet<int> shouted = new();

        public Works CityWorks => Rackets?.Works;
        public StreetWorks StreetCrews => streetWorks;
        public CityView Scenery => city;
        internal City Whole => whole;   // for the smoke runs
        internal int ThreatsShown => hud.ThreatsShown;
        double NowAbs => Works.Now(Rackets.Night, Clock.Minute);

        void MakeWorks(Transform actors)
        {
            worksParent = actors;
            streetWorks = new StreetWorks(Crews.Roads, Life, actors, vehicles, sounds) { Works = () => Rackets?.Works, Now = () => Rackets == null ? 0 : NowAbs, View = () => Life.View };
            breakage = new Breakage(actors, sounds);
            var list = new List<int>();
            for (int i = 0; i < data.props.Length; i++) if (data.props[i].kind == "props/hydrant") list.Add(i);
            hydrants = list.ToArray();
            streetWorks.Towed = (car, _) => TowedAway(car);
            streetWorks.Taken = car => car != null && car == Player.Car;
            streetWorks.Mended = Mended;
            streetWorks.Did += (u, what) =>
            {
                Debug.Log($"[works] {u.Crew.Name} ({u.Crew.Service}): {what}");
                bool seen = Map.Grow(Life.View, -40f).Contains(u.Truck.Pos);
                if (!seen) return;
                if (what == "arrived" && u.Crew.Service == Works.Fire) Onlookers(u.Truck.Pos, "engine");
                if (what == "hooked up") Onlookers(u.Truck.Pos, "tow");
            };
            Life.Wrecked += c => { if (Rackets != null) Wrecked(c); };
            gunfire.Struck += (shooter, what, at) => { if (what == null && Rackets != null) ShotAt(at, shooter); };
        }

        /// <summary>A night begins or a game is loaded: the crews and the broken things as the record has them.</summary>
        void BeginWorks()
        {
            streetWorks.Clear();
            breakage.Clear();
            towLater.Clear();
            lastHad.Clear();
            shouted.Clear();
            Unstand();
            foreach (int i in parkedAway) if (i < Parked.Count) Parked[i].Active = true;
            parkedAway.Clear();
            CityWorks.Staff(Depots());
            GarageWork();
            // the lamps and hydrants still broken, as drawn
            var dark = new bool[city.Dark.Length];
            var gone = new bool[city.Gone.Length];
            foreach (var j in CityWorks.Jobs)
            {
                if (j.Kind == "lamp" && j.Lamp >= 0 && j.Lamp < dark.Length) dark[j.Lamp] = true;
                if (j.Kind == "hydrant" && j.Prop >= 0 && j.Prop < gone.Length) gone[j.Prop] = true;
            }
            for (int i = 0; i < dark.Length; i++) if (dark[i] != city.Dark[i]) { city.Dark[i] = dark[i]; city.Refresh(data.lamps[i]); }
            for (int i = 0; i < gone.Length; i++) if (gone[i] != city.Gone[i]) { city.Gone[i] = gone[i]; city.Refresh(data.props[i].pos); }
            worksDue = 0;
            autonomyDue = 40f + (float)worksRng.NextDouble() * 40f;
        }

        /// <summary>Where the city keeps its trucks: Engine Company 12 by City Hall, Brennan's and the Terrace Motor Livery for towing, the Bureau of Streets' yard on Wharf Street.</summary>
        IEnumerable<(string, string, string, Vector2)> Depots()
        {
            Vector2 At(float x, float y) => Crews.Roads.Nodes[Crews.Roads.Nearest(Widening.Point(x, y))];
            yield return (Works.Tow, "Brennan's tow truck", "Brennan Coal, Ice & Towing", At(3300, 3236));
            yield return (Works.Tow, "the Livery's tow truck", "Terrace Motor Livery", At(2081, -1440));
            yield return (Works.Fire, "Engine 12", "Engine Company 12", At(-2650, 1500));
            yield return (Works.Fire, "Engine 12's second rig", "Engine Company 12", At(-2650, 1500));
            yield return (Works.Repair, "the Bureau of Streets' first gang", "Bureau of Streets yard", At(3300, 1230));
            yield return (Works.Repair, "the Bureau of Streets' second gang", "Bureau of Streets yard", At(3300, 1230));
            yield return (Works.Mechanic, "Doyle's service truck", "Doyle's Garage", At(1308, 1490));   // U010.5
            yield return (Works.Recover, "Doyle's tow truck", "Doyle's Garage", At(1308, 1490));
        }

        // ------------------------------------------------------------------ what goes wrong

        Works.Job JobOf(Car c)
        {
            foreach (var (id, car) in streetWorks.Cars) if (car == c && CityWorks.Get(id) is { } j && j.Service is Works.Tow or Works.Recover or Works.Mechanic) return j;
            return null;
        }

        bool FireFor(Car c)
        {
            foreach (var (id, car) in streetWorks.Cars) if (car == c && CityWorks.Get(id) is { Service: Works.Fire }) return true;
            return false;
        }

        /// <summary>How much a thing in the street is in the way: a crossing shut, a lane, or off to the side.</summary>
        int Severity(Vector2 p, bool fire)
        {
            if (fire) return 3;
            foreach (var j in data.junctions) if (j.Contains(p)) return 3;
            foreach (var s in data.streets) if (Map.Grow(s.rect, -20f).Contains(p)) return 2;
            return 1;
        }

        bool InCrossing(Vector2 p) { foreach (var j in data.junctions) if (Map.Grow(j, 10f).Contains(p)) return true; return false; }

        /// <summary>A car standing in the street that the tow truck must take; if it burns, the engine first.</summary>
        internal Works.Job Report(Car c, string kind, float delay, bool danny = false, bool own = false)
        {
            if (JobOf(c) is { } had) return had;
            bool fire = StreetWorks.Burning(c);
            string district = whole.At(c.Pos).name;
            var j = CityWorks.Report(kind, c.Pos, district, NowAbs, delay, Severity(c.Pos, false), Works.Tow);
            j.Vehicle = c.Type.id; j.Paint = c.Paint; j.Heading = c.Heading; j.Owner = c.Owner; j.Police = c.Type.id == "police";
            j.Blocking = InCrossing(c.Pos); j.Danny = danny; j.Own = own; j.Damage = c.Damage.Save();
            j.Place = city.PlaceName(c.Pos);
            var last = Incidents.Log.Count > 0 ? Incidents.Log[^1] : null;
            if (last != null && (new Vector2(last.X, last.Y) - c.Pos).magnitude < 400f && Clock.Minute - last.Last < 5f) { j.Incident = last.Id; j.Danny |= last.Attacker == "Danny" || last.Attacker.StartsWith("the driver of Danny"); }
            streetWorks.Cars[j.Id] = c;
            if (fire) Burning(c, j, delay);
            return j;
        }

        void Burning(Car c, Works.Job tow, float delay)
        {
            if (FireFor(c)) return;
            var f = CityWorks.Report("burning", c.Pos, whole.At(c.Pos).name, NowAbs, Mathf.Max(2f, delay * .5f), 3, Works.Fire);
            f.Vehicle = c.Type.id; f.Paint = c.Paint; f.Heading = c.Heading; f.Own = tow?.Own ?? false; f.Place = city.PlaceName(c.Pos); f.Incident = tow?.Incident ?? 0;
            streetWorks.Cars[f.Id] = c;
            if (tow != null) tow.After = f.Id;
        }

        /// <summary>The street's own car (traffic, a crew's, a squad car) has stopped wrecked.</summary>
        void Wrecked(Car c)
        {
            float delay = c.Type.id == "police" ? 2f + R(0, 3f) : 4f + R(0, 9f);
            Report(c, "wreck", delay);
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)worksRng.NextDouble());

        /// <summary>The lamps are lit (a dark lamp is missed sooner).</summary>
        bool Dark => Clock.Hour >= 19f || Clock.Hour < 6.5f;

        static bool Gone(Car c) => c == null || c.Destroyed || c.Root == null || !c.Active;

        /// <summary>U014: an iron post, not masonry: a lamp or a hydrant that still stands.</summary>
        bool IsPost(Vector2 at)
        {
            foreach (int i in hydrants) if (!city.Gone[i] && (data.props[i].pos - at).sqrMagnitude < 18f * 18f) return true;
            foreach (var l in data.lamps) if ((l - at).sqrMagnitude < 15f * 15f) return true;
            return false;
        }

        /// <summary>Something fixed struck by a car: a hydrant goes over at a good knock, a lamp's glass at a harder one.</summary>
        void Bumped(Car c, Vector2 at, float impact)
        {
            if (Rackets == null || impact < 85f || Rooms.Level < 0) return;
            bool danny = c == Player.Car;
            foreach (int i in hydrants)
                if (!city.Gone[i] && (data.props[i].pos - at).sqrMagnitude < 18f * 18f) { BreakHydrant(i, danny); return; }
            if (impact < 120f) return;
            for (int i = 0; i < data.lamps.Length; i++)
                if (!city.Dark[i] && (data.lamps[i] - at).sqrMagnitude < 15f * 15f) { BreakLamp(i, danny, "knocked"); return; }
        }

        /// <summary>A round that hit nothing alive: if it found a lamp, the glass goes.</summary>
        void ShotAt(Vector2 at, Person shooter)
        {
            for (int i = 0; i < data.lamps.Length; i++)
                if (!city.Dark[i] && (data.lamps[i] - at).sqrMagnitude < 11f * 11f) { BreakLamp(i, shooter == Player.Danny, "shot out"); return; }
        }

        internal void BreakHydrant(int i, bool danny)
        {
            Vector2 at = data.props[i].pos;
            city.Gone[i] = true;
            city.Refresh(at);
            breakage.Burst(at);
            var j = CityWorks.Report("hydrant", at, whole.At(at).name, NowAbs, 3f + R(0, 6f), 2, Works.Repair);
            j.Prop = i; j.Danny = danny; j.Place = city.PlaceName(at);
            Onlookers(at, "hydrant");
        }

        internal void BreakLamp(int i, bool danny, string how)
        {
            Vector2 at = data.lamps[i];
            city.Dark[i] = true;
            city.Refresh(at);
            if (how != "went out") breakage.Smash(i, at);
            // a dark lamp is noticed slower than water in the street; at night sooner than by day
            var j = CityWorks.Report("lamp", at, whole.At(at).name, NowAbs, (Dark ? 12f : 30f) + R(0, 25f), 1, Works.Repair);
            j.Lamp = i; j.Danny = danny; j.Note = how; j.Place = city.PlaceName(at);
            if (how != "went out") Onlookers(at, "lamp");
        }

        void Mended(Works.Job j)
        {
            if (j.Kind == "lamp" && j.Lamp >= 0 && city.Dark[j.Lamp]) { city.Dark[j.Lamp] = false; city.Refresh(data.lamps[j.Lamp]); breakage.Relit(j.Lamp); }
            if (j.Kind == "hydrant" && j.Prop >= 0 && city.Gone[j.Prop]) { city.Gone[j.Prop] = false; city.Refresh(data.props[j.Prop].pos); breakage.Dry(data.props[j.Prop].pos); }
        }

        public float LampOn(int lamp) => breakage.LampOn(lamp, city.Dark[lamp]);

        /// <summary>A car the tow truck has taken: off the street for good (a parked one is back where it lives in the morning).</summary>
        void TowedAway(Car c)
        {
            if (c == null || c == Player.Car) return;
            lastHad.Remove(c);
            if (c.Owner == "danny") { ToShop(c); return; }   // U010.5: whoever hauled it, it goes to Doyle's
            int parked = Parked.IndexOf(c);
            if (parked >= 0 && parked < data.cars.Length)
            {
                // to the pound: its owner has it back in the morning, solid again
                StreetWorks.Solid(c, true);
                c.Active = false;
                parkedAway.Add(parked);
                return;
            }
            Life.Wrecks.Remove(c);
            Life.Extra.Remove(c);
            if (jacked.Remove(c)) Parked.Remove(c);   // a car hauled from its driver was among the ones he can get into
            Life.Flow.Changed = true;
            if (c.Root != null) { c.Active = false; c.Destroy(); }
        }

        /// <summary>A job the clock closed: a fire out, a car taken, a lamp or hydrant mended, out of Danny's sight.</summary>
        void ClosedByClock(Works.Job j)
        {
            if (j.Kind is "lamp" or "hydrant") { Mended(j); return; }
            if (!streetWorks.Cars.TryGetValue(j.Id, out var c)) return;
            streetWorks.Cars.Remove(j.Id);
            if (Gone(c)) return;
            if (j.Service == Works.Fire) { c.Damage.Doused = 1f; return; }
            if (j.Service == Works.Mechanic)   // U010.5: out of his sight; one past mending waits for the tow
            {
                if (c.Damage.EngineDead) Doyle.Stage = ""; else Served(c);
                return;
            }
            if (j.Service == Works.Recover) Doyle.Stage = "towing";
            if (Map.Grow(Life.View, 160f).Contains(c.Pos)) towLater.Add(c);
            else TowedAway(c);
            if (standing.TryGetValue(j.Id, out var men)) foreach (var m in men) m.Act("", 0);
        }

        // ------------------------------------------------------------------ every step

        void TickWorks(float dt, bool playing)
        {
            if (Rackets == null || Mode is Modes.Title or Modes.Opening) return;
            streetWorks.Tick(dt);
            Bystanders(dt);
            if (!playing) return;
            worksDue -= dt;
            if (worksDue > 0) return;
            worksDue = 1f;
            double now = NowAbs;
            Watch(now);
            foreach (var j in CityWorks.Advance(now)) ClosedByClock(j);
            foreach (var j in CityWorks.Dropped) ClosedByClock(j);
            CityWorks.Dropped.Clear();
            streetWorks.Attend();
            Rect seen = Map.Grow(Life.View, 160f);
            for (int i = towLater.Count - 1; i >= 0; i--) if (!seen.Contains(towLater[i].Pos)) { TowedAway(towLater[i]); towLater.RemoveAt(i); }
            Autonomy(1f);
            React();
        }

        /// <summary>
        /// What the street notices by itself: cars standing burnt or wrecked that nobody has called in (a parked car Danny
        /// rammed, his own on fire), and cars Danny took and left standing a good while, out of his sight.
        /// </summary>
        void Watch(double now)
        {
            foreach (var (id, c) in streetWorks.Cars)
                if (CityWorks.Get(id) is { } j && c != null && c.Root != null && (j.At() - c.Pos).sqrMagnitude > 4f) { j.X = c.Pos.x; j.Y = c.Pos.y; j.Heading = c.Heading; }
            if (Player.Car != null && Player.Car.Owner is not ("danny" or "lefty")) lastHad[Player.Car] = now;
            foreach (var c in Parked.Take(data.cars.Length).Concat(Life.Wrecks).ToList())
            {
                if (Gone(c) || c == Player.Car || streetWorks.Hauling(c) || towLater.Contains(c)) continue;
                bool fire = StreetWorks.Burning(c);
                if (fire && !FireFor(c)) { var tow = JobOf(c) ?? (c.Damage.EngineDead && c.Owner != "danny" ? Report(c, "wreck", 6f + R(0, 8f), Player.Car == null) : null); Burning(c, tow, 4f); }
                else if (c.Damage.EngineDead && c.Owner is not ("danny" or "lefty") && JobOf(c) == null) Report(c, "wreck", 8f + R(0, 10f), Parked.Contains(c));
            }
            foreach (var (c, had) in lastHad.ToList())
            {
                if (c == Player.Car || Gone(c)) { if (c != Player.Car) lastHad.Remove(c); continue; }
                if (now - had < 50 || (c.Pos - Player.Pos).magnitude < 500f || JobOf(c) != null) continue;
                int i = Parked.IndexOf(c);
                if (i >= 0 && i < data.cars.Length && (c.Pos - data.cars[i].pos).magnitude < 200f) { lastHad.Remove(c); continue; }   // put back where it lives
                Report(c, "abandoned", 10f + R(0, 20f), true).Severity = Severity(c.Pos, false);
                lastHad.Remove(c);
            }
        }

        // ------------------------------------------------------------------ the city's own trouble

        /// <summary>
        /// Now and then, out of Danny's sight: a car breaks down in its lane, two cars meet at a crossing, a lamp fails, an
        /// engine catches fire. Never more than three at once of the city's own, and less often in the small hours.
        /// </summary>
        void Autonomy(float dt)
        {
            autonomyDue -= dt;
            if (autonomyDue > 0) return;
            autonomyDue = R(45f, 100f) / Mathf.Max(.4f, Clock.Activity + Weather.Rain * .5f);
            if (CityWorks.Jobs.Count(j => j.Own) >= 3 || Rooms.Level < 0 && R(0, 1) < .5f) return;
            float roll = R(0, 1);
            if (roll < .4f) Breakdown(false);
            else if (roll < .65f) Smash();
            else if (roll < .9f) LampFails();
            else Breakdown(true);
            CityWorks.Last = NowAbs;
            CityWorks.Tonight++;
        }

        /// <summary>A stretch of street out of sight, mostly within a few streets of Danny so that he may come on it.</summary>
        internal bool Somewhere(out int a, out int b, out float along)
        {
            var roads = Crews.Roads;
            Rect seen = Map.Grow(Life.View, 260f);
            bool close = R(0, 1) < .65f;
            for (int tries = 0; tries < 40; tries++)
            {
                a = worksRng.Next(roads.Nodes.Length);
                if (roads.Links(a) == 0) continue;
                b = roads.Neighbour(a, worksRng.Next(roads.Links(a)));
                float length = (roads.Nodes[b] - roads.Nodes[a]).magnitude;
                along = R(.3f, .7f);
                Vector2 p = Vector2.Lerp(roads.Nodes[a], roads.Nodes[b], along);
                if (length < 320f || seen.Contains(p) || (close && (p - Player.Pos).magnitude > 2600f) || CityWorks.Jobs.Any(j => (j.At() - p).sqrMagnitude < 300f * 300f)) continue;
                return true;
            }
            a = b = -1;
            along = 0;
            return false;
        }

        static readonly string[] Ordinary = { "sedan", "coupe", "taxi", "bakery_van", "dump_truck", "sedan" };

        /// <summary>U008.5: every kind of vehicle there is (the smoke run lines them up).</summary>
        internal IReadOnlyDictionary<string, VehicleData> Vehicles => vehicles;

        internal Car Strand(Vector2 at, float heading, string type, float[] damage, string owner, int paint = -1)
        {
            var t = vehicles[type];
            var c = new Car(worksParent, t, paint >= 0 ? paint : worksRng.Next(t.paints.Length), at, heading, owner);
            c.SetDamage(damage);
            Life.Flow.Made(c);
            Life.Strand(c);
            return c;
        }

        void Breakdown(bool fire)
        {
            if (!Somewhere(out int a, out int b, out float along)) return;
            var roads = Crews.Roads;
            Vector2 d = (roads.Nodes[b] - roads.Nodes[a]).normalized, at = Vector2.Lerp(roads.Nodes[a], roads.Nodes[b], along) + RoadGraph.Right(d) * (roads.LaneOf(a, b) + 6f);
            string type = Ordinary[worksRng.Next(Ordinary.Length)];
            var c = Strand(at, MapMath.Angle(d) + R(-.08f, .08f), type, new[] { fire ? .62f : .3f, 0, 0, 0 }, "a stranded motorist");
            var j = Report(c, "breakdown", 8f + R(0, 14f), false, true);
            j.Note = fire ? "caught fire" : "broke down";
            Debug.Log($"[works] the city's own: a {type} {j.Note} at {j.Place}");
        }

        void Smash()
        {
            var roads = Crews.Roads;
            Rect seen = Map.Grow(Life.View, 300f);
            for (int tries = 0; tries < 30; tries++)
            {
                int n = worksRng.Next(roads.Nodes.Length);
                if (roads.Links(n) < 3) continue;
                Vector2 node = roads.Nodes[n];
                if (seen.Contains(node) || (node - Player.Pos).magnitude > 3000f || CityWorks.Jobs.Any(j => (j.At() - node).sqrMagnitude < 350f * 350f)) continue;
                int x = roads.Neighbour(n, 0), y = roads.Neighbour(n, 1);
                Vector2 dx = (roads.Nodes[x] - node).normalized, dy = (roads.Nodes[y] - node).normalized;
                if (Mathf.Abs(Vector2.Dot(dx, dy)) > .5f) { y = roads.Neighbour(n, 2); dy = (roads.Nodes[y] - node).normalized; }
                // one came in from x and stopped in the crossing, the other from y into its side
                var one = Strand(node + dx * 20f + RoadGraph.Right(-dx) * 26f, MapMath.Angle(-dx) + R(-.3f, .3f), Ordinary[worksRng.Next(Ordinary.Length)], new[] { .1f, 0, R(.35f, .6f), .1f }, "a driver in a smash");
                var two = Strand(node + dy * 70f + RoadGraph.Right(-dy) * 22f, MapMath.Angle(-dy) + R(-.25f, .25f), Ordinary[worksRng.Next(Ordinary.Length)], new[] { R(.3f, .48f), 0, 0, 0 }, "a driver in a smash");
                foreach (var c in new[] { one, two })
                {
                    var j = Report(c, "accident", 10f + R(0, 15f), false, true);
                    j.Note = "two cars at the crossing";
                }
                Debug.Log($"[works] the city's own: a smash at {city.PlaceName(node)}");
                return;
            }
        }

        void LampFails()
        {
            Rect seen = Map.Grow(Life.View, 200f);
            for (int tries = 0; tries < 20; tries++)
            {
                int i = worksRng.Next(data.lamps.Length);
                if (city.Dark[i] || seen.Contains(data.lamps[i]) || (data.lamps[i] - Player.Pos).magnitude > 3500f) continue;
                BreakLamp(i, false, "went out");
                CityWorks.Jobs[^1].Own = true;
                return;
            }
        }

        // ------------------------------------------------------------------ the street looks on

        /// <summary>The drivers of a smash or a breakdown stand by their cars, arguing or waiting, until the tow truck has the car.</summary>
        void Bystanders(float dt)
        {
            Rect near = Map.Grow(Life.View, 500f), seen = Map.Grow(Life.View, 140f);
            foreach (var j in CityWorks.Jobs)
            {
                if (j.Kind is not ("accident" or "breakdown") || standing.ContainsKey(j.Id) || !near.Contains(j.At()) || seen.Contains(j.At())) continue;
                if (j.Stage == Works.Responding || !streetWorks.Cars.TryGetValue(j.Id, out var car) || Gone(car)) continue;
                Vector2 side = MapMath.Rotate(new Vector2(0, -(car.Type.size.y * .5f + 18f)), car.Heading);
                string look = worksRng.NextDouble() < .7 ? "characters/patron_man" : "characters/worker";
                int seed = 9300 + j.Id * 7;
                var p = new Person(worksParent, "motorist:" + j.Id, look, Appearances.Pick(look, null, seed), seed) { Active = true };
                p.Place(car.Pos + side, car.Heading + Mathf.PI * .5f);
                p.Act(j.Kind == "accident" ? "talk" : "lean", 999f);
                Life.Others.Add(p);
                standing[j.Id] = new List<Person> { p };
            }
            foreach (var (id, men) in standing.ToList())
            {
                var j = CityWorks.Get(id);
                bool done = j == null || j.Stage == Works.Responding;
                foreach (var p in men)
                {
                    if (done && !p.Down)
                    {
                        // the truck has it: they walk off up the street
                        p.Act("", 0);
                        Vector2 away = (p.Pos - (j?.At() ?? p.Pos)).normalized;
                        if (away.sqrMagnitude < .5f) away = MapMath.FromAngle(p.Facing);
                        p.Move = away;
                        p.AimPoint = p.Pos + away * 50f;
                    }
                    else if (!p.Down)
                    {
                        // the other driver, if there is one, is who they are shouting at
                        var other = CityWorks.Jobs.FirstOrDefault(o => o.Id != id && o.Note == "two cars at the crossing" && (o.At() - p.Pos).sqrMagnitude < 200f * 200f);
                        p.AimPoint = other != null ? other.At() : (j.At());
                    }
                    p.Tick(dt);
                }
                if (done && men.TrueForAll(p => !seen.Contains(p.Pos)) || men.TrueForAll(p => !near.Contains(p.Pos) && !seen.Contains(p.Pos)))
                {
                    foreach (var p in men) { Life.Others.Remove(p); p.Destroy(); }
                    standing.Remove(id);
                }
            }
        }

        /// <summary>Every second or so: people near a fire or a spraying hydrant step back, some stop to watch; drivers slow down going past.</summary>
        void React()
        {
            Rect view = Life.View;
            foreach (var j in CityWorks.Jobs)
            {
                Vector2 at = j.At();
                if (!view.Contains(at)) continue;
                bool fire = j.Service == Works.Fire, water = j.Kind == "hydrant";
                float back = fire ? 130f : water ? 70f : 0;
                foreach (var p in Life.Everyone())
                {
                    var b = p.Body;
                    if (!b.Active || b.Down || p.Brain.Alarmed) continue;
                    float d = (b.Pos - at).magnitude;
                    if (d < back) p.Brain.Scare(b.Pos, at, back + 40f, 1.2f, 2f);
                    else if (d < 330f && (b.Seed() + j.Id + (int)Time.time) % 9 == 0) { p.Brain.PauseFor(at, R(2f, 4f)); b.Glance(at, 4f); }
                }
                if (j.Service == Works.Tow && j.Kind != "abandoned" || fire)
                    foreach (var m in Life.Flow.Motors)
                        if (m.Car != null && (m.Car.Pos - at).sqrMagnitude < 240f * 240f) m.Slow = 2.5f;
                if (shouted.Add(j.Id)) Onlookers(at, fire ? "fire" : water ? "hydrant" : j.Kind == "accident" ? "smash" : "crash");
            }
        }

        void DrawWorks(float dt)
        {
            if (Rackets == null) return;
            streetWorks.Draw(city, View, light);
            foreach (var men in standing.Values) foreach (var p in men) p.Draw(city, View, light);
            if (Rooms.Level >= 0) breakage.Draw(CityWorks, streetWorks, city, light, Life.View, Player.DrawnPos, dt);
        }

        // ------------------------------------------------------------------ saved and loaded

        /// <summary>A wreck back from a save: the job it stood in, the fire out if it was.</summary>
        void Restored(Car c, SaveGame.WreckState w)
        {
            if (w.Out) c.Damage.Doused = 1f;
            var j = w.Job > 0 ? CityWorks.Get(w.Job) : null;
            if (j != null) streetWorks.Cars[j.Id] = c;
            else Report(c, "wreck", 5f + R(0, 10f));   // a save from before U008: somebody calls it in now
            foreach (var f in CityWorks.Jobs) if (f.Service == Works.Fire && f.Vehicle == c.Type.id && (f.At() - c.Pos).sqrMagnitude < 40f * 40f) streetWorks.Cars[f.Id] = c;
        }

        /// <summary>After a load: a job for a parked car finds it where it stands; one whose car did not come back with the save is closed.</summary>
        void Orphans()
        {
            foreach (var j in CityWorks.Jobs.ToList())
            {
                if (j.Vehicle == null || streetWorks.Cars.ContainsKey(j.Id)) continue;
                var c = Parked.FirstOrDefault(p => p.Active && p.Type.id == j.Vehicle && (p.Pos - j.At()).sqrMagnitude < 40f * 40f);
                if (j.Owner == "danny" && MyCar is { Active: true } mine) c = mine;
                if (c != null) streetWorks.Cars[j.Id] = c;
                else CityWorks.Close(j, NowAbs, "moved on");
            }
        }

        /// <summary>Danny slept: the crews worked through the hours, and what is still waiting stands where it was.</summary>
        void SleptWorks(double from, double to)
        {
            streetWorks.Recall();
            Unstand();
            towLater.Clear();
            foreach (var (id, c) in streetWorks.Cars.ToList()) if (Gone(c)) streetWorks.Cars.Remove(id);
            for (double t = from; t < to; t += 5) foreach (var j in CityWorks.Advance(t)) ClosedByClock(j);
            foreach (var j in CityWorks.Advance(to)) ClosedByClock(j);
            foreach (var j in CityWorks.Overnight(to)) ClosedByClock(j);
            foreach (var j in CityWorks.Jobs.ToList()) if (j.Service == Works.Fire) { CityWorks.Close(j, to, "burnt out"); ClosedByClock(j); }
            // what is still open waits in the street as it was left, its fire long out
            foreach (var j in CityWorks.Jobs.ToList())
            {
                if (j.Vehicle == null || j.Service != Works.Tow || j.Owner == "danny" || streetWorks.Cars.ContainsKey(j.Id)) continue;
                if (!vehicles.TryGetValue(j.Vehicle, out var type)) { CityWorks.Close(j, to, "moved on"); continue; }
                var c = Life.Restore(type, j.Paint, j.At(), j.Heading, j.Damage ?? new[] { .9f, 0, 0, 0 });
                c.Damage.Doused = 1f;
                streetWorks.Cars[j.Id] = c;
            }
            worksDue = 0;
        }

        /// <summary>A new night: what has stood since yesterday is cleared by the day shift; the parked cars taken to the pound are home.</summary>
        FurnitureData[] garageBase;

        /// <summary>
        /// U008: the cars the tow trucks brought in stand in Doyle's Garage the next day, in the bays either side of the door,
        /// being seen to; a day and a half later they have gone back to whoever owns them. Only the street's own cars (a parked
        /// car goes to the pound and comes home; a squad car goes to the police garage). Laid in the garage's plan, so they are
        /// there the next time it is put together.
        /// </summary>
        void GarageWork()
        {
            var pl = Rooms.PlaceOf("riverside/34");
            if (pl?.Plan?.furniture == null) return;
            garageBase ??= pl.Plan.furniture;
            var list = garageBase.ToList();
            Vector2 corner = pl.Plan.building_rect.position;
            var bays = new[] { new Vector2(303f, 164f), new Vector2(118f, 160f) };
            int n = 0;
            foreach (var j in CityWorks.Done.OrderByDescending(j => j.Closed))
            {
                if (n >= bays.Length) break;
                if (j.Service != Works.Tow || j.Note is not ("towed away" or "") || string.IsNullOrEmpty(j.Vehicle) || j.Police || !(j.Owner is null or "" or "crew" or "joyride")) continue;
                double age = NowAbs - j.Closed;
                if (age < 60 || age > 2000 || !vehicles.TryGetValue(j.Vehicle, out var t) || t.paints == null || t.paints.Length == 0) continue;
                string look = t.paints[j.Paint % t.paints.Length];
                list.Add(new FurnitureData { kind = look, pos = corner + bays[n], rot = 0, box = Art.Size(look) * Widening.Cars * .9f, scale = Widening.Cars });
                n++;
            }
            pl.Plan.furniture = list.ToArray();
        }

        void NewNightWorks()
        {
            foreach (var j in CityWorks.Overnight(NowAbs)) ClosedByClock(j);
            CityWorks.Tonight = 0;
            GarageWork();
            Rect seen = Map.Grow(Life.View, 200f);
            foreach (int i in parkedAway.ToList())
            {
                if (i >= Parked.Count || seen.Contains(data.cars[i].pos)) continue;
                Parked[i].Place(data.cars[i].pos, data.cars[i].rot);
                Parked[i].Repair();
                Parked[i].Active = true;
                parkedAway.Remove(i);
            }
        }

        void Unstand()
        {
            foreach (var l in standing.Values) foreach (var p in l) { Life.Others.Remove(p); p.Destroy(); }
            standing.Clear();
        }

        void SaveWorks(SaveGame s)
        {
            for (int i = Mathf.Min(Life.Wrecks.Count, s.Wrecks.Count) - 1; i >= 0; i--)
            {
                var c = Life.Wrecks[i];
                var j = JobOf(c);
                s.Wrecks[i].Job = j?.Id ?? 0;
                s.Wrecks[i].Out = c.Damage.Doused >= 1f || (c.Damage.Stage == CarDamage.Totalled && c.Damage.DeadTime > 150f);
                if (j != null) j.Damage = c.Damage.Save();
                if (towLater.Contains(c)) s.Wrecks.RemoveAt(i);   // the clock has towed it; it goes when nobody looks
            }
            foreach (var j in CityWorks.Jobs) if (streetWorks.Cars.TryGetValue(j.Id, out var car) && !Gone(car)) { j.X = car.Pos.x; j.Y = car.Pos.y; j.Heading = car.Heading; j.Damage = car.Damage.Save(); }
        }
    }
}
