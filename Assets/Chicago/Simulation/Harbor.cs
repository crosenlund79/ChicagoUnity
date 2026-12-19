using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U009: the Riverfront Yards as a working harbor. A handful of ships come in on a schedule behind one tug, wait for a
    /// berth, are unloaded by the gangs, take on what is waiting and leave again; what they carry goes from the ship to the
    /// dock, to a warehouse, to a truck or the railroad, and on into the city. Everything here is moved by the clock in
    /// steps of a few minutes, whether Danny is there or not; the game only draws it. Every unit of every lot is always in
    /// exactly one place (<see cref="Lot.Sum"/>), and a ship's place on the water follows from its move and the time alone.
    /// </summary>
    public class Harbor
    {
        // --- the place (map px, after the streets were widened) ------------------------------------------------------
        public const float Quay = 4645, Channel = 5026, South = 7094;
        public const string Union = "union_floor", Customs = "bonded_floor", Keeler = "keeler_floor", Solberg = "solberg_floor", Office = "anchor_canteen", Coal = "yards/14";

        public class Berth { public string Id, Name; public float Y, Length; public string[] Takes; public string Store; }
        public static readonly Berth[] Berths =
        {
            new() { Id = "coal", Name = "the coal dock", Y = 4096, Length = 500, Takes = new[] { "coaster", "barge" }, Store = Coal },
            new() { Id = "union", Name = "Union Transit's dock", Y = 4790, Length = 880, Takes = new[] { "freighter", "coaster" }, Store = Union },
            new() { Id = "customs", Name = "the customs dock", Y = 5900, Length = 880, Takes = new[] { "freighter", "coaster" }, Store = Customs },
            new() { Id = "basin", Name = "the south landing", Y = 6590, Length = 400, Takes = new[] { "barge" }, Store = Union }
        };
        public static readonly Vector2 TugHome = new(4700, 5345);

        public static Vector2 Size(string kind) => kind switch { "freighter" => new(168, 860), "coaster" => new(124, 470), "barge" => new(112, 350), _ => new(70, 190) };
        static readonly Dictionary<string, string> Stores = new()
        { [Union] = "Union Transit", [Customs] = "the bonded warehouse", [Keeler] = "Keeler Cold Storage", [Solberg] = "Solberg Storage", [Coal] = "Brennan Coal & Ice" };
        public static string StoreName(string id) => Stores.TryGetValue(id ?? "", out var n) ? n : "the dock";

        // --- what moves ----------------------------------------------------------------------------------------------
        public class Ship
        {
            public string Id = "", Name = "", Kind = "coaster", Master = "", Line = "";
            /// <summary>"away" (Due: when it is off the harbor), "waiting" for a berth, "in", "alongside" (Due: when it may go), "out".</summary>
            public string Stage = "away", Berth = "";
            public double Due, Since;
            public int Voyage;
        }

        public class Lot
        {
            public int Id, Voyage, Units;
            public string Ship = "", Berth = "", Store = "", Kind = "", Name = "", Owner = "", Dest = "", By = "truck";
            public int OnShip, OnDock, InStore, Moving, Out, Taken;
            /// <summary>What one unit is worth (cents).</summary>
            public int Value;
            public bool Export, Valuable, Illicit;
            public double Landed;
            /// <summary>Danny has been told of it, or read it: it can stand in his notebook.</summary>
            public bool Known;
            /// <summary>0..1: how hard the papers and the police are looking for what went missing from it.</summary>
            public float Hot;
            public int Sum() => OnShip + OnDock + InStore + Moving + Out + Taken;
            public bool Done() => OnShip + OnDock + InStore + Moving == 0;
            public string Where() => OnDock > 0 ? $"on the dock at {BerthName(Berth)}" : InStore > 0 ? $"in {StoreName(Store)}" : OnShip > 0 ? "still aboard" : Moving > 0 ? "on a truck" : "gone to its buyer";
        }

        /// <summary>One truck with part of a lot on it.</summary>
        public class Trip { public int Id, Lot, Units; public string Store = "", Dest = ""; public double Start, End; public bool Seen; public string Guard = ""; }

        /// <summary>One crate (or barrel, or sack) in Danny's world: in his arms, set down, in a car, with an associate or put by.</summary>
        public class Crate
        {
            public int Id, Lot, Value, Night;
            public string Name = "", Kind = "", Owner = "", State = "carried", Room = "", Car = "";
            public float X, Y;
            public bool Valuable, Illicit;
            /// <summary>Not his to have: taken, and not bought or handed over.</summary>
            public bool Hot = true;
        }

        public class Move { public string Ship = "", Berth = ""; public bool In; public double Start; }

        public List<Ship> Ships = new();
        public List<Lot> Lots = new(), Past = new();
        public List<Trip> Trips = new();
        public List<Crate> Crates = new();
        public Move Now;
        public double Last;
        public int NextLot = 1, NextTrip = 1, NextCrate = 1, Landings, Sailings, Trucked, Railed, Stolen;
        /// <summary>Until when the gangs have downed tools (shooting, a fire, a strike), and why.</summary>
        public double Quiet; public string QuietWhy = "";
        /// <summary>The pay dispute: 0 grumbling .. 1 a strike. Slows the work as it grows.</summary>
        public float Dispute = .35f;
        /// <summary>When the watch was last doubled because of thefts.</summary>
        public int GuardedUntil;
        public List<string> Log = new();

        const double Step = 6;
        public const double PilotOut = 14, RunIn = 46, Slide = 14, TugBack = 14;
        public static double MoveLength => PilotOut + RunIn + Slide + TugBack;

        static readonly (string id, string name, string kind, string master, string line, double first)[] Fleet =
        {
            ("harlan", "Thomas J. Harlan", "freighter", "Captain Harker", "the Great Lakes Transit line", 0),
            ("marquette", "Marquette Star", "freighter", "Captain Leduc", "the Superior line", 1260),
            ("elsa", "Elsa Lund", "coaster", "Captain Dahl", "the Solberg house", 620),
            ("keweenaw", "Keweenaw Queen", "coaster", "Captain Pruett", "a Houghton lumber firm", 240),
            ("prairie", "Prairie Belle", "coaster", "Captain Ames", "the Elevator Company", 1700),
            ("barge14", "Barge No. 14", "barge", "", "Brennan Coal & Ice", 420),
            ("barge22", "Barge No. 22", "barge", "", "Calumet Towing", 900)
        };

        public bool Started => Ships.Count > 0;
        public Ship Get(string id) => Ships.Find(s => s.Id == id);
        public Lot Cargo(int id) => Lots.Find(l => l.Id == id) ?? Past.Find(l => l.Id == id);
        public static Berth At(string id) => Array.Find(Berths, b => b.Id == id);
        public static string BerthName(string id) => At(id)?.Name ?? "the quay";
        public Ship Alongside(string berth) => Ships.Find(s => s.Berth == berth && s.Stage == "alongside");
        public IEnumerable<Lot> Stored(string store) => Lots.Where(l => l.Store == store && l.InStore > 0);
        public IEnumerable<Lot> Docked(string berth) => Lots.Where(l => l.Berth == berth && l.OnDock > 0);
        public Lot Prize() => Lots.Where(l => l.Valuable && l.OnShip + l.OnDock + l.InStore > 0).OrderBy(l => l.Id).FirstOrDefault();

        /// <summary>The harbor as it stands when a game first has one: it ran two days before anybody looked.</summary>
        public void Begin(double now)
        {
            if (Started) return;
            double from = Math.Floor(now / Step) * Step - 2 * 1440;
            foreach (var f in Fleet)
            {
                var s = new Ship { Id = f.id, Name = f.name, Kind = f.kind, Master = f.master, Line = f.line, Due = from + f.first, Since = from };
                Ships.Add(s);
                Manifest(s);
            }
            Last = from;
            Advance(now);
        }

        /// <summary>The clock's part. True when something a man on the quay would notice has changed.</summary>
        public bool Advance(double now)
        {
            if (!Started) { Begin(now); return true; }
            if (now < Last) { if (now < Last - 1440) Last = Math.Floor(now / Step) * Step; return false; }
            // a very long gap (a save put by for months of nights) is not walked through step by step
            if (now - Last > 20 * 1440) Last = now - 20 * 1440;
            bool any = false;
            while (Last + Step <= now) { Last += Step; Tick(Last); any = true; }
            return any;
        }

        void Tick(double t)
        {
            float hour = (float)(t / 60.0 % 24);
            // --- ships
            if (Now != null)
            {
                var s = Get(Now.Ship);
                if (s == null) Now = null;
                else if (t >= Now.Start + MoveLength) { Now = null; }
                else if (Now.In && s.Stage == "in" && t >= Now.Start + PilotOut + RunIn + Slide) Arrive(s, t);
                else if (!Now.In && s.Stage == "out" && t >= Now.Start + PilotOut + Slide + RunIn) Gone(s, t);
            }
            foreach (var s in Ships)
            {
                if (s.Stage == "away" && t >= s.Due) { s.Stage = "waiting"; s.Since = t; }
                if (s.Stage == "alongside" && t >= s.Due && Now == null && Aboard(s) == 0 && Loaded(s))
                {
                    Now = new Move { Ship = s.Id, Berth = s.Berth, In = false, Start = t };
                    s.Stage = "out"; s.Since = t;
                }
            }
            if (Now == null)
                foreach (var s in Ships.Where(s => s.Stage == "waiting").OrderBy(s => s.Since))
                {
                    var b = Free(s);
                    if (b == null) continue;
                    s.Stage = "in"; s.Berth = b.Id; s.Since = t;
                    foreach (var l in Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage)) l.Berth = b.Id;
                    Now = new Move { Ship = s.Id, Berth = b.Id, In = true, Start = t };
                    break;
                }
            if (t >= Quiet) Gangs(t, hour);
            Haulage(t, hour);
            foreach (var l in Lots) l.Hot = Mathf.Max(0, l.Hot - .0004f);
            for (int i = Lots.Count - 1; i >= 0; i--)
            {
                var l = Lots[i];
                if (!l.Done() || Crates.Any(c => c.Lot == l.Id)) continue;
                var ship = Get(l.Ship);
                if (ship != null && ship.Voyage == l.Voyage && ship.Stage != "away") continue;
                Lots.RemoveAt(i); Past.Add(l);
                if (Past.Count > 24) Past.RemoveAt(0);
            }
        }

        Berth Free(Ship s)
        {
            // its cargo says where it would rather lie; it takes what there is
            string want = Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && !l.Export).Select(l => l.Store).FirstOrDefault();
            return Berths.Where(b => b.Takes.Contains(s.Kind) && Ships.All(o => o == s || o.Berth != b.Id || o.Stage is "away" or "waiting"))
                .OrderBy(b => b.Store == want ? 0 : b.Id == "coal" ? 2 : 1).FirstOrDefault();
        }

        int Aboard(Ship s) => Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && !l.Export).Sum(l => l.OnShip);
        bool Loaded(Ship s) => Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && l.Export).All(l => l.InStore + l.OnDock == 0);

        void Arrive(Ship s, double t)
        {
            s.Stage = "alongside"; s.Since = t; Landings++;
            s.Due = t + (s.Kind == "freighter" ? 420 : s.Kind == "coaster" ? 300 : 240);
            foreach (var l in Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage)) l.Landed = t;
            Note($"{s.Name} made fast at {BerthName(s.Berth)}");
        }

        void Gone(Ship s, double t)
        {
            foreach (var l in Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && l.OnShip > 0)) { l.Out += l.OnShip; l.OnShip = 0; }
            Note($"{s.Name} cleared the harbor");
            s.Stage = "away"; s.Berth = ""; s.Since = t; s.Voyage++; Sailings++;
            int h = Draw.Hash(s.Id, s.Voyage);
            s.Due = t + (s.Kind == "freighter" ? 2100 : 1400) + h % 900;
            Manifest(s);
        }

        /// <summary>The gangs: a couple of units a step off the ship, from the dock into the sheds, and the outward cargo the other way.</summary>
        void Gangs(double t, float hour)
        {
            bool day = hour >= 6.5f && hour < 18.5f;
            int tick = (int)(t / Step);
            float pace = (day ? 2f : 1f) * (1 - .6f * Mathf.Clamp01(Dispute - .4f));
            int n = Mathf.FloorToInt(pace) + (Draw.Hash("gang", tick) % 100 < (pace % 1f) * 100 ? 1 : 0);
            foreach (var s in Ships.Where(s => s.Stage == "alongside"))
            {
                int left = n;
                foreach (var l in Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && !l.Export && l.OnShip > 0))
                { int k = Math.Min(left, l.OnShip); l.OnShip -= k; l.OnDock += k; left -= k; if (left == 0) break; }
                if (left == 0) continue;
                // outward cargo goes aboard once the holds are clear
                foreach (var l in Lots.Where(l => l.Ship == s.Id && l.Voyage == s.Voyage && l.Export))
                {
                    int k = Math.Min(left, l.OnDock); l.OnDock -= k; l.OnShip += k; left -= k;
                    int m = Math.Min(n + 1, l.InStore); l.InStore -= m; l.OnDock += m;
                    if (left == 0) break;
                }
            }
            // into the warehouses: a little stays on the dock while a ship works, so that a dock looks like one
            foreach (var l in Lots.Where(l => !l.Export && l.OnDock > 0))
            {
                int keep = l.OnShip > 0 ? 4 : 0;
                int k = Math.Min(n, l.OnDock - keep);
                if (k > 0) { l.OnDock -= k; l.InStore += k; }
            }
        }

        /// <summary>Trucks by day (by night only for those with a reason), the railroad once before morning.</summary>
        void Haulage(double t, float hour)
        {
            for (int i = Trips.Count - 1; i >= 0; i--)
            {
                var p = Trips[i];
                if (t < p.End) continue;
                var l = Lots.Find(o => o.Id == p.Lot);
                if (l != null) { int k = Math.Min(p.Units, l.Moving); l.Moving -= k; l.Out += k; Trucked += k; }
                Trips.RemoveAt(i);
            }
            int tick = (int)(t / Step);
            if (tick % 6 == 0 && Trips.Count < 3)
            {
                var l = Lots.Where(l => l.By == "truck" && !l.Export && l.InStore > 0 && t - l.Landed > (l.Valuable ? 900 : 180)
                        && (l.Illicit ? hour < 5 || hour >= 22 : hour >= 7 && hour < 19))
                    .OrderBy(l => Draw.Hash("truck", tick, l.Id)).FirstOrDefault();
                if (l != null) Truck(l, Math.Min(l.InStore, 10), t);
            }
            if (hour >= 5 && hour < 5.1f)
                foreach (var l in Lots.Where(l => l.By == "rail" && !l.Export && l.InStore > 0 && t - l.Landed > 120))
                { Railed += l.InStore; l.Out += l.InStore; l.InStore = 0; }
        }

        public Trip Truck(Lot l, int units, double t)
        {
            var p = new Trip { Id = NextTrip++, Lot = l.Id, Units = units, Store = l.Store, Dest = l.Dest, Start = t, End = t + 48,
                Guard = l.Valuable ? "guard" : l.Illicit ? l.Owner : "" };
            l.InStore -= units; l.Moving += units;
            Trips.Add(p);
            return p;
        }

        // --- what they carry -------------------------------------------------------------------------------------------
        static readonly (string ship, string kind, string name, int units, int value, string store, string by, string owner, string dest, string flag)[] Holds =
        {
            ("harlan", "machinery", "lathes and drill presses", 18, 900, Union, "rail", "Midland Tool Works", "Cicero", ""),
            ("harlan", "goods", "radio sets", 20, 700, Union, "truck", "Brandt's department store", "the Market District", ""),
            ("harlan", "valuable", "furs", 10, 2600, Customs, "truck", "Halvorsen Furriers", "Lincoln Boulevard", "valuable"),
            ("harlan", "valuable", "watch movements", 8, 3200, Customs, "truck", "the Elgin Watch agents", "Halloran Square", "valuable"),
            ("marquette", "imports", "crated china and linens", 24, 600, Customs, "truck", "Brandt's department store", "the Market District", ""),
            ("marquette", "equipment", "pumps and valves", 16, 1000, Union, "rail", "the Sanitary District", "the works yard", ""),
            ("marquette", "valuable", "camera lenses", 8, 2800, Customs, "truck", "Burke & James", "Halloran Square", "valuable"),
            ("marquette", "barrels", "lake trout in ice", 18, 350, Keeler, "truck", "Canal Market Hall", "Canal Street", ""),
            ("elsa", "barrels", "salt herring", 22, 300, Solberg, "truck", "Solberg & Son", "Canal Street", ""),
            ("elsa", "illicit", "whisky packed as salt herring", 12, 1500, Solberg, "truck", "solberg", "wherever it is wanted", "illicit"),
            ("elsa", "barrels", "butter and cheese", 14, 420, Keeler, "truck", "Novak's and the grocers", "Riverside", ""),
            ("keweenaw", "timber", "sawn pine", 30, 180, Union, "rail", "a Houghton lumber firm", "the lumber yards", ""),
            ("keweenaw", "goods", "copper sheet", 10, 950, Union, "truck", "Hradek Cooperage", "Canal Street", ""),
            ("prairie", "grain", "flour in sacks", 34, 160, Union, "truck", "Kowalski and the bakers", "Garrity Street", ""),
            ("prairie", "goods", "canned goods", 18, 320, Keeler, "truck", "Novak's and the grocers", "Riverside", ""),
            ("barge14", "coal", "steam coal", 40, 60, Coal, "truck", "Brennan Coal & Ice", "half the cellars in town", ""),
            ("barge22", "equipment", "boiler plate", 14, 500, Union, "rail", "the Pullman shops", "Pullman", "")
        };
        static readonly (string ship, string name, int units, int value, string store)[] Outward =
        {
            ("harlan", "farm implements", 12, 600, Union), ("marquette", "soap and tallow", 14, 250, Union), ("elsa", "empty barrels", 10, 60, Solberg),
            ("keweenaw", "flour and tinned meat", 12, 300, Union), ("prairie", "hardware", 10, 400, Union)
        };

        /// <summary>What a ship will bring, settled when it is first heard of: so an agent can know it before it docks.</summary>
        void Manifest(Ship s)
        {
            int at = -1;
            foreach (var h in Holds)
            {
                at++;
                if (h.ship != s.Id) continue;
                bool valuable = h.flag == "valuable", illicit = h.flag == "illicit";
                // a valuable kind not every voyage: the Harlan brings furs or watches in turn, the Marquette lenses every other time
                if (valuable && (s.Id == "harlan" ? (s.Voyage % 2 == 0) != (h.name == "furs") : s.Voyage % 2 == 1)) continue;
                int n = Mathf.Max(4, h.units - 3 + Draw.Hash(s.Id, s.Voyage, at) % 7);
                Lots.Add(new Lot { Id = NextLot++, Ship = s.Id, Voyage = s.Voyage, Units = n, OnShip = n, Store = h.store, Kind = h.kind, Name = h.name, Value = h.value,
                    By = h.by, Owner = h.owner, Dest = h.dest, Valuable = valuable, Illicit = illicit });
            }
            foreach (var o in Outward)
                if (o.ship == s.Id)
                    Lots.Add(new Lot { Id = NextLot++, Ship = s.Id, Voyage = s.Voyage, Units = o.units, InStore = o.units, Store = o.store, Kind = "goods", Name = o.name,
                        Value = o.value, Owner = s.Line, Dest = "up the lakes", Export = true });
        }

        void Note(string what) { Log.Add(what); if (Log.Count > 10) Log.RemoveAt(0); }

        // --- where the ships are ------------------------------------------------------------------------------------------
        static float Ease(double t) { float x = Mathf.Clamp01((float)t); return x * x * (3 - 2 * x); }
        public static float Beside(string kind) => Quay + 12 + Size(kind).x / 2;

        /// <summary>Where a ship lies at a moment (its middle, map px); null when it is out on the lake.</summary>
        public Vector2? Where(Ship s, double now)
        {
            if (s.Stage is "away" or "waiting" || At(s.Berth) is not { } b) return null;
            var lie = new Vector2(Beside(s.Kind), b.Y);
            if (s.Stage == "alongside" || Now == null || Now.Ship != s.Id) return s.Stage is "out" ? null : lie;
            var sea = new Vector2(Channel, South + Size(s.Kind).y / 2 + 420);
            var off = new Vector2(Channel, b.Y + 30);
            double t = now - Now.Start;
            if (Now.In)
                return t < PilotOut ? sea : t < PilotOut + RunIn ? Vector2.Lerp(sea, off, Ease((t - PilotOut) / RunIn)) : Vector2.Lerp(off, lie, Ease((t - PilotOut - RunIn) / Slide));
            return t < PilotOut ? lie : t < PilotOut + Slide ? Vector2.Lerp(lie, off, Ease((t - PilotOut) / Slide)) : Vector2.Lerp(off, sea, Ease((t - PilotOut - Slide) / RunIn));
        }

        /// <summary>The tug "Nora": with the ship that is moving, or on its way to or from it, or at its landing. Heading: 0 is up the river, clockwise.</summary>
        public (Vector2 at, float heading) Tug(double now)
        {
            if (Now == null || Get(Now.Ship) is not { } s || At(Now.Berth) is not { } b) return (TugHome, 0);
            double t = now - Now.Start;
            var size = Size(s.Kind);
            var lie = new Vector2(Beside(s.Kind), b.Y);
            // it works on the river side of the ship, a little abaft the middle
            Vector2 By(Vector2 ship) => ship + new Vector2(size.x / 2 + Size("tug").x / 2 + 4, size.y * .22f);
            var off = new Vector2(Channel, b.Y + 30);
            var sea = new Vector2(Channel, South + size.y / 2 + 420);
            var mid = new Vector2(Channel + 40, TugHome.y);
            (Vector2, float) Run(Vector2 from, Vector2 to, double k)
            {
                float u = Ease(k);
                var p = u < .25f ? Vector2.Lerp(from, mid, u / .25f) : Vector2.Lerp(mid, to, (u - .25f) / .75f);
                return (p, to.y > from.y ? 180 : 0);
            }
            var ship = Where(s, now);
            if (t < PilotOut) return Run(TugHome, By(Now.In ? sea : lie), t / PilotOut);
            if (t < PilotOut + RunIn + Slide) return (By(ship ?? (Now.In ? lie : sea)), 0);
            var start = By(Now.In ? lie : sea);
            float r = Ease((t - PilotOut - RunIn - Slide) / TugBack);
            return (r < .75f ? Vector2.Lerp(start, mid, r / .75f) : Vector2.Lerp(mid, TugHome, (r - .75f) / .25f), start.y > TugHome.y ? 0 : 180);
        }

        /// <summary>What a board in the shipping office would say of a ship.</summary>
        public string Board(Ship s, double now)
        {
            string In(double at) { double h = (at - now) / 60; return h < 1 ? "within the hour" : h < 24 ? $"in {Mathf.RoundToInt((float)h)} hours" : h < 48 ? "tomorrow" : $"in {Mathf.RoundToInt((float)(h / 24))} days"; }
            return s.Stage switch
            {
                "away" => $"due {In(s.Due)}",
                "waiting" => "off the harbor, waiting for a berth",
                "in" => $"coming up to {BerthName(s.Berth)}",
                "out" => "sailing",
                _ => Aboard(s) > 0 ? $"at {BerthName(s.Berth)}, unloading" : Loaded(s) ? $"at {BerthName(s.Berth)}, ready to sail" : $"at {BerthName(s.Berth)}, loading"
            };
        }

        // --- Danny's hands ------------------------------------------------------------------------------------------------
        public const int MostCrates = 24;
        /// <summary>Those lying about the city; what is put away at a place of his is not counted.</summary>
        int Out() => Crates.Count(c => c.State != "stored");
        public Crate Carried() => Crates.Find(c => c.State == "carried");
        public IEnumerable<Crate> In(string car) => Crates.Where(c => c.State == "car" && c.Car == car);

        public Crate Take(Lot l, string from, int night)
        {
            if (Carried() != null || Out() >= MostCrates) return null;
            if (from == "dock" && l.OnDock > 0) l.OnDock--;
            else if (from == "store" && l.InStore > 0) l.InStore--;
            else if (from == "truck" && l.Moving > 0)
            {
                var p = Trips.Find(p => p.Lot == l.Id && p.Units > 0);
                if (p == null) return null;
                p.Units--; l.Moving--;
            }
            else return null;
            l.Taken++; Stolen++;
            var c = new Crate { Id = NextCrate++, Lot = l.Id, Name = l.Name, Kind = l.Kind, Value = l.Value, Owner = l.Owner, Valuable = l.Valuable, Illicit = l.Illicit, Night = night };
            Crates.Add(c);
            return c;
        }

        /// <summary>A truck taken with what is on it: as much as anybody will miss, in the back; the rest found by the road.</summary>
        public List<Crate> Seize(Trip p, string car, int most, int night)
        {
            var got = new List<Crate>();
            var l = Lots.Find(o => o.Id == p.Lot);
            if (l == null) { Trips.Remove(p); return got; }
            while (p.Units > 0 && l.Moving > 0 && got.Count < most && Out() < MostCrates)
            {
                p.Units--; l.Moving--; l.Taken++; Stolen++;
                var c = new Crate { Id = NextCrate++, Lot = l.Id, Name = l.Name, Kind = l.Kind, Value = l.Value, Owner = l.Owner, Valuable = l.Valuable, Illicit = l.Illicit, Night = night, State = "car", Car = car };
                Crates.Add(c); got.Add(c);
            }
            l.Moving -= p.Units; l.Out += p.Units;
            Trips.Remove(p);
            return got;
        }

        /// <summary>Handed back where it belongs: it is in the store again, and nobody's loss.</summary>
        public void Return(Crate c)
        {
            Crates.Remove(c);
            var l = Lots.Find(o => o.Id == c.Lot);
            if (l == null || l.Taken <= 0) return;
            l.Taken--; l.InStore++; l.Hot = Mathf.Max(0, l.Hot - .15f);
        }

        /// <summary>Out of the game for good (sold, seized, burnt with a car).</summary>
        public void Lose(Crate c) => Crates.Remove(c);

        /// <summary>What a buyer gives: less for what everybody is looking for, next to nothing for what nobody resells.</summary>
        public int Price(Crate c, float share)
        {
            float hot = Cargo(c.Lot)?.Hot ?? 0;
            float bulk = c.Kind is "coal" or "timber" or "grain" ? .6f : 1;
            return Mathf.Max(5, Mathf.RoundToInt(c.Value * share * bulk * (1 - .5f * hot) / 5f) * 5);
        }

        /// <summary>Somebody else helped himself to it (a rival, a docker with a family): the lot is shorter.</summary>
        public int Pilfer(Lot l, int units)
        {
            int k = Math.Min(units, l.InStore); l.InStore -= k; l.Taken += k;
            return k;
        }

        /// <summary>Shooting, an ambulance, a raid: the men stand off a while.</summary>
        public void Disturb(double now, float minutes, string why) { if (now + minutes > Quiet) { Quiet = now + minutes; QuietWhy = why; } }

        /// <summary>The books kept straight after a load: counts that agree, one ship to a berth, no crate without a place.</summary>
        public int Mend()
        {
            int put = 0;
            foreach (var l in Lots)
            {
                int trucks = Trips.Where(p => p.Lot == l.Id).Sum(p => p.Units);
                if (l.Moving != trucks) { l.Out += Math.Max(0, l.Moving - trucks); l.Moving = trucks; put++; }
                int gap = l.Units - l.Sum();
                if (gap != 0) { l.Out = Math.Max(0, l.Out + gap); put++; }
            }
            Trips.RemoveAll(p => Lots.All(l => l.Id != p.Lot));
            foreach (var g in Ships.Where(s => s.Berth != "" && s.Stage is not ("away" or "waiting")).GroupBy(s => s.Berth))
                foreach (var s in g.Skip(1)) { s.Stage = "waiting"; s.Berth = ""; put++; }
            if (Now != null && Get(Now.Ship) is null or { Stage: "away" or "waiting" }) { Now = null; put++; }
            // a ship neither moving nor made fast: it arrives, or it is gone
            foreach (var s in Ships.Where(s => s.Stage is "in" or "out" && Now?.Ship != s.Id))
            { if (s.Stage == "in") { s.Stage = "alongside"; s.Due = Last + 240; } else { s.Stage = "alongside"; s.Due = Last; } put++; }
            foreach (var c in Crates.GroupBy(c => c.Id).SelectMany(g => g.Skip(1)).ToList()) { Crates.Remove(c); put++; }
            foreach (var c in Crates.Where(c => c.State == "carried").Skip(1).ToList()) { c.State = "ground"; put++; }
            NextCrate = Math.Max(NextCrate, Crates.Count > 0 ? Crates.Max(c => c.Id) + 1 : 1);
            return put;
        }
    }
}
