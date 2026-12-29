using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Chicago.Simulation;

namespace Chicago
{
    /// <summary>
    /// U009, the part one sees of the harbor: the ships and the tug where the clock has them, the cranes at work, freight on
    /// the dock as much as has been landed, the gangs carrying it in, the trucks that take it away; crates in Danny's arms,
    /// on the ground and in cars; company ground and those who watch it. Harbor (the rules) moves everything; this shows it
    /// near Danny and passes on what he does.
    /// </summary>
    public partial class Game
    {
        internal Harbor Docks => Rackets.Harbor;
        static readonly string[] HarborFloors = { Harbor.Union, Harbor.Customs, Harbor.Keeler, Harbor.Solberg, Harbor.Office };

        DynamicQuads shipQuads, coasterQuads, tugQuads, lighterQuads, netQuads, stackQuads, tarpQuads, looseCrates, cageQuads;
        BoxCollider2D cageBox;
        YardTrain yardTrain;
        readonly Dictionary<string, BoxCollider2D[]> slotBoxes = new();
        Transform harborRoot;
        float harborDue, harborTalk = 5f, harborNoise = 3f, trespass, trespassSaid = -99f, watchSeen = -99f;
        string lastMove = "";
        bool cageOpen, carriedShown;
        int cageNight = -1;

        /// <summary>A crate in a car: which car, while the game runs (a save writes down its number, or where it stood).</summary>
        readonly Dictionary<int, Car> crateCar = new();

        class Hand
        {
            public Person Body;
            public string Kind = "docker", Berth = "", Name = "";
            public Vector2[] Round;
            public int At, Way = 1;
            public float Wait, Stuck;
            public bool Leaving, Loaded;
        }
        readonly List<Hand> hands = new();

        class Freighter { public Car Truck; public Harbor.Trip Trip; public TrafficDriver Route; public string Phase = "in"; public float T, Stuck, Plan; public Vector2 Last; public int End; }
        readonly List<Freighter> freight = new();
        readonly List<Simulation.Obstacle> truckAhead = new();

        static Vector2 StoreKerb(string store) => store switch
        {
            Harbor.Customs => new Vector2(3990, 5860), Harbor.Keeler => new Vector2(3327, 5420), Harbor.Solberg => new Vector2(2458, 5420), Harbor.Coal => new Vector2(3990, 4096), _ => new Vector2(3990, 4700)
        };

        void MakeHarbor(Transform actors)
        {
            harborRoot = new GameObject("Harbor").transform;
            harborRoot.SetParent(actors, false);
            if (!HarborMap.On) return;
            DynamicQuads Q(string name, string kind, int order) => new(harborRoot, name, Art.World(new Look(kind, Lit.Street)), order);
            int hull = Z.Order(Z.Prop, -4);
            shipQuads = Q("Freighters", "props/freighter", hull); coasterQuads = Q("Coasters", "props/coaster", hull); lighterQuads = Q("Barges", "props/lighter", hull); tugQuads = Q("The tug", "props/tug", hull + 1);
            netQuads = Q("Cargo nets", "props/cargo_net", Z.Order(Z.Raised, 3));
            stackQuads = Q("Freight on the dock", "props/cargo_stack", Z.Order(Z.Prop, 4)); tarpQuads = Q("Freight under canvas", "props/cargo_tarp", Z.Order(Z.Prop, 4));
            looseCrates = Q("Crates set down", "props/crate", Z.Order(Z.Actor, -4)); cageQuads = Q("The cage", "interiors/cage_door", Z.Order(Z.Actor, -3));
            foreach (var (berth, list) in HarborMap.Slots) slotBoxes[berth] = list.Select(p => { var b = CityView.Box(harborRoot, p, new Vector2(54, 38)); b.enabled = false; return b; }).ToArray();
            yardTrain = new YardTrain(harborRoot, sounds);
            cageBox = CityView.Box(harborRoot, CageAt, new Vector2(46, 8)); cageBox.enabled = false;
            gunfire.Shot += (at, _) => { if (Rackets != null && Rackets.Harbor.Started && at.x > 3700 && at.y is > 3500 and < 6900) Docks.Disturb(NowAbs, 24, "shooting"); };
            Conversations.Absent = who => Rackets?.Mercer.Of(who) is { } a && (a.State is "hurt" or "jailed" or "gone" || Rackets.Mercer.DutyOf(who) != null);
        }

        static readonly Vector2 CageAt = new(4400, 6047);

        void BeginHarbor()
        {
            foreach (var h in hands) Gone(h);
            hands.Clear();
            foreach (var f in freight.ToList()) Remove(f);
            crateCar.Clear();
            cageOpen = false; cageNight = -1; trespass = 0; lastMove = "";
            if (!HarborMap.On) return;
            Docks.Begin(NowAbs);
            Rackets.Orgs.Begin(Rackets.Night);
            Rackets.Mercer.Begin();
            if (Rackets.Mercer.Leads.Count == 0) Rackets.Mercer.NewLeads(Rackets, Rackets.Night);
            int put = Docks.Mend() + Rackets.Orgs.Mend() + Rackets.Mercer.Mend(Rackets);
            if (put > 0) Debug.Log($"[harbor] {put} loose ends put right on loading");
            // crates that were in a car: the car by its number, or they lie where it stood
            foreach (var c in Docks.Crates.Where(c => c.State == "car"))
            {
                if (c.Car.StartsWith("parked:") && int.TryParse(c.Car[7..], out int i) && i < Parked.Count && Parked[i].Active) crateCar[c.Id] = Parked[i];
                else { c.State = "ground"; c.Room = ""; c.Car = ""; }
            }
            yardTrain.Settle(Clock.Hour);
            carriedShown = Docks.Carried() != null;
            if (carriedShown) Player.Danny.Carry(true);
            HarborHours();
            BeginTurf();
        }

        void SaveHarbor()
        {
            if (!HarborMap.On) return;
            foreach (var c in Docks.Crates.Where(c => c.State == "car"))
            {
                if (!crateCar.TryGetValue(c.Id, out var car)) continue;
                int i = Parked.IndexOf(car);
                c.Car = i >= 0 && i < data.cars.Length ? "parked:" + i : "lost";
                (c.X, c.Y) = (car.Pos.x + 46, car.Pos.y); c.Room = "";
            }
            if (Docks.Carried() is { } held) { (held.X, held.Y) = (Player.Pos.x, Player.Pos.y); held.Room = Rooms.Current?.Data.id ?? ""; }
        }

        void SleptHarbor()
        {
            if (!HarborMap.On) return;
            foreach (var h in hands) Gone(h);
            hands.Clear();
            foreach (var f in freight.ToList()) Remove(f);
            Docks.Advance(NowAbs);
            if (Rackets.Mercer.Advance(Rackets, NowAbs) is { } news) Tell(news);
            HarborHours();
            yardTrain.Settle(Clock.Hour);
        }

        void NewNightHarbor() { if (HarborMap.On && Rackets.Orgs.Events.LastOrDefault(e => e.Night >= Rackets.Night - 1 && e.Public && !e.Told) is { } e) { e.Told = true; hud.Notice(e.Text + "."); } }

        /// <summary>The sheds and offices keep hours; forced doors stay open till morning.</summary>
        void HarborHours()
        {
            float h = Clock.Hour;
            bool In(float from, float to) => from < to ? h >= from && h < to : h >= from || h < to;
            foreach (var id in HarborFloors)
                if (Rooms.PlaceOf(id) is { } p)
                {
                    p.Locked = !(id switch { Harbor.Union => In(6, 22), Harbor.Customs => In(7, 20), Harbor.Keeler => In(7, 23), Harbor.Solberg => In(8, 1), _ => In(6.5f, 1) });
                    if (h is >= 6 and < 6.1f) p.Forced = false;
                }
            if (cageNight != Rackets.Night) { cageNight = Rackets.Night; cageOpen = false; }
        }

        // ------------------------------------------------------------------ every step

        void TickHarbor(float dt, bool playing)
        {
            if (!HarborMap.On || Rackets == null) return;
            if ((harborDue -= dt) <= 0)
            {
                harborDue = .5f;
                Docks.Advance(NowAbs);
                if (Rackets.Mercer.Advance(Rackets, NowAbs) is { } news && playing) Tell(news);
                HarborHours();
                Slots();
                string move = Docks.Now == null ? "" : Docks.Now.Ship + Docks.Now.In;
                if (move != lastMove && move != "" && playing) Horn(Docks.Now.In ? new Vector2(Harbor.Channel, 6900) : new Vector2(4744, Harbor.At(Docks.Now.Berth)?.Y ?? 5000));
                lastMove = move;
            }
            bool outside = Rooms.Current == null;
            var room = Rooms.Current?.Data;
            cageBox.enabled = !cageOpen && room?.id == Harbor.Customs;
            bool near = playing && Player.Pos.x > 200 && Player.Pos.y is > 3400 and < 7100;
            Gangs(dt, near);
            TickFreight(dt, playing && outside);
            if (playing) yardTrain.Tick(dt, Clock.Hour, View.View, Player.Pos, outside);
            Guards(dt, playing);
            TickTurf(dt, playing);
            // his arms
            var held = Docks.Carried();
            if (held != null && playing)
            {
                if (Player.Car != null) { if (Held(Player.Car) < Capacity(Player.Car)) Stow(held, Player.Car); else SetDown(held); }
                else if (Player.Danny.Down) SetDown(held);
                else (held.X, held.Y) = (Player.Pos.x, Player.Pos.y);
            }
            held = Docks.Carried();
            if (held != null != carriedShown) { carriedShown = held != null; Player.Danny.Carry(carriedShown); }
            // crates go where their car goes; a car that is gone leaves them in the road
            foreach (var c in Docks.Crates)
                if (c.State == "car" && crateCar.TryGetValue(c.Id, out var car))
                { if (car == null || !car.Active) { c.State = "ground"; c.Room = ""; crateCar.Remove(c.Id); } else (c.X, c.Y) = (car.Pos.x, car.Pos.y); }
            scape.DockWork = near && outside && NowAbs >= Docks.Quiet && Docks.Ships.Any(s => s.Stage == "alongside") ? Mathf.Clamp01(1.1f - Mathf.Max(0, 4400 - Player.Pos.x) / 900f) * (Clock.Hour is >= 6.5f and < 18.5f ? 1 : .45f) : 0;
            if (near && Player.Pos.x > 3000 && outside) HarborSounds(dt);
        }

        void Tell(List<Mercer.Report> news)
        {
            var r = news[^1];
            string who = Rackets.Mercer.Of(r.Who)?.Name ?? "Your people";
            hud.Notice($"Word from {who}: \"{r.Text}\"");
        }

        void Horn(Vector2 at) => sounds.PlayAt("harbor/ship_horn", at, -2f, 1f, 4200f, Bus.Street);

        void HarborSounds(float dt)
        {
            bool work = Docks.Ships.Any(s => s.Stage == "alongside") && NowAbs >= Docks.Quiet;
            if ((harborNoise -= dt) > 0) return;
            bool day = Clock.Hour is >= 6.5f and < 18.5f;
            harborNoise = (day ? 5f : 11f) + (float)crimeRng.NextDouble() * 6f;
            if (work)
            {
                var (at, berth) = HarborMap.Cranes[crimeRng.Next(HarborMap.Cranes.Length)];
                if (Docks.Alongside(berth) != null) sounds.PlayAt(crimeRng.Next(3) switch { 0 => "harbor/winch", 1 => "zone/industrial_clank", _ => "places/crate_down" }, at, day ? -6f : -10f, .9f + (float)crimeRng.NextDouble() * .2f, 1300f);
            }
            else sounds.PlayAt(day ? "zone/waterfront_splash" : "harbor/buoy_bell", new Vector2(4820, Player.Pos.y + 300), -10f, 1f, 1500f);
        }

        /// <summary>Freight stands on the dock in as many places as there is freight landed; nothing appears under Danny's feet.</summary>
        void Slots()
        {
            foreach (var (berth, list) in HarborMap.Slots)
            {
                int n = Mathf.Min(list.Length, Mathf.CeilToInt(Docks.Docked(berth).Sum(l => l.OnDock) / 4f));
                for (int i = 0; i < list.Length; i++)
                {
                    bool on = i < n;
                    if (on == slotBoxes[berth][i].enabled) continue;
                    if (on && ((Player.Pos - list[i]).magnitude < 60 || Parked.Any(c => (c.Pos - list[i]).magnitude < 110))) continue;
                    slotBoxes[berth][i].enabled = on;
                }
            }
        }

        // ------------------------------------------------------------------ the gangs, and those who keep an eye on things

        static readonly (string berth, Vector2 hook, Vector2 dock, Vector2 door)[] Rounds =
        {
            ("union", new(4612, 4710), new(4566, 4730), new(4506, 4722)), ("union", new(4612, 4870), new(4566, 4890), new(4506, 4930)), ("union", new(4616, 4830), new(4566, 4760), new(4512, 4732)),
            ("customs", new(4612, 5870), new(4566, 5890), new(4502, 5926)), ("customs", new(4612, 5980), new(4566, 5950), new(4502, 5930)),
            ("coal", new(4612, 4070), new(4570, 4160), new(4522, 4180)), ("basin", new(4612, 6500), new(4530, 6512), new(4500, 6424))
        };

        Hand Put(string kind, string name, string look, int seed, Vector2 at, float facing, params Vector2[] round)
        {
            // U012: a dock hand may be a citizen of the player's who works the docks; a named man of the docks is only himself
            var body = new Person(harborRoot, name, look, Appearances.Pick(kind == "docker" ? "characters/docker" : look, kind == "named" ? "harbor:" + name : null, seed), seed) { Active = true };
            body.Place(at, facing);
            Life.Others.Add(body);
            var h = new Hand { Body = body, Kind = kind, Name = name, Round = round.Length > 0 ? round : new[] { at } };
            hands.Add(h);
            return h;
        }

        void Gone(Hand h) { Life.Others.Remove(h.Body); h.Body.Destroy(); }

        void Gangs(float dt, bool near)
        {
            for (int i = hands.Count - 1; i >= 0; i--)
            {
                var h = hands[i];
                if (h.Kind is "post" or "helper") continue;   // TickTurf's
                bool far = (h.Body.Pos - Player.Pos).magnitude > 1700;
                if (!near || far || h.Leaving && !View.View.Contains(h.Body.Pos)) { Gone(h); hands.RemoveAt(i); continue; }
                StepHand(h, dt);
            }
            if (!near || hands.Count > 14) return;
            float hour = Clock.Hour;
            bool day = hour is >= 6.5f and < 18.5f, quiet = NowAbs < Docks.Quiet;
            if (!quiet)
                for (int k = 0; k < Rounds.Length; k++)
                {
                    var (berth, hook, dock, door) = Rounds[k];
                    if (Docks.Alongside(berth) == null && Docks.Docked(berth).Sum(l => l.OnDock) < 3 || !day && k % 2 == 1) continue;
                    string id = "docker/" + k;
                    if ((dock - Player.Pos).magnitude > 1500 || hands.Any(h => h.Name == id) || Hidden(dock)) continue;
                    var h = Put("docker", id, "characters/worker", 8100 + k * 13, dock, 0, hook, dock, door, dock);
                    h.Berth = berth;
                }
            void Named(string id, string look, int seed, Vector2 at, float facing, float from, float to, params Vector2[] round)
            {
                bool on = from < to ? hour >= from && hour < to : hour >= from || hour < to;
                if (on && Rackets.Mercer.Of(id) is { } a && (a.State is not ("known" or "with") || Rackets.Mercer.DutyOf(id) != null)) on = false;
                var h = hands.Find(h => h.Name == id);
                if (h != null) { if (!on) h.Leaving = true; return; }
                if (on && (at - Player.Pos).magnitude < 1500 && !Hidden(at)) Put("named", id, look, seed, at, facing, round);
            }
            Named("u_brody", "characters/foreman", 901, BrodyAt, 0, 7, 2);
            Named("u_oakes", "characters/police", 902, new(4200, 5540), 0, 18, 6, new(4200, 5540), new(4590, 5540), new(4590, 5170), new(4200, 5170), new(4590, 5170), new(4590, 5540));
            Named("u_pinky", "characters/rival", 903, new(4216, 5140), 1.2f, 16, 3);
            Named("u_polk", "characters/worker", 904, new(1420, 5560), -1.5f, 7, 23);
            // the sheds' own watch, at night; doubled after a theft
            if (!day) Named("watch/union", "characters/worker", 905, new(4570, 4470), 0, 18.5f, 6.5f, new(4570, 4470), new(4570, 5036), new(4570, 4470));
            if (!day) Named("watch/customs", "characters/police", 906, new(4566, 6190), 0, 18.5f, 6.5f, new(4566, 6190), new(4566, 5670), new(4566, 6190));
            if (!day && Docks.GuardedUntil >= Rackets.Night) Named("watch/second", "characters/worker", 907, new(4516, 5840), 0, 18.5f, 6.5f, new(4516, 5840), new(4516, 6100), new(4516, 5840));
        }

        /// <summary>Where Brody stands on the north docks: he keeps no room.</summary>
        static readonly Vector2 BrodyAt = new(4560, 4690);

        /// <summary>Somebody appearing there would be seen to appear (the first moments after arriving excepted: the place was busy already).</summary>
        bool Hidden(Vector2 at) => View.View.Contains(at) && Time.time - arrivedAt > 1.5f;
        float arrivedAt = -99f;

        void StepHand(Hand h, float dt)
        {
            var p = h.Body;
            p.Tick(dt);
            if (p.Down) { h.Leaving = false; return; }
            bool scared = NowAbs < Docks.Quiet && Docks.QuietWhy == "shooting" && h.Kind == "docker";
            if (scared) { p.Running = true; p.Move = (new Vector2(4200, 5100) - p.Pos).normalized * ((p.Pos - new Vector2(4200, 5100)).magnitude > 40 ? 1 : 0); return; }
            p.Running = false;
            if (Talk.Going && Talk.Who == h.Name) { p.Move = Vector2.zero; p.Glance(Player.Pos, 1); return; }
            if (h.Round.Length < 2) { p.Move = Vector2.zero; if ((h.Wait -= dt) <= 0) { h.Wait = 7 + h.Body.Pos.x % 5; if (h.Name == "u_brody" || h.Name == "u_polk") p.Act(h.Name == "u_brody" ? "point" : "work", 2f); } return; }
            if (h.Wait > 0) { h.Wait -= dt; p.Move = Vector2.zero; return; }
            Vector2 to = h.Round[h.At], d = to - p.Pos;
            if (d.magnitude < 12 || h.Stuck > 4)
            {
                h.Stuck = 0;
                if (h.Kind == "docker")
                {
                    // lifts at the hook, sets down at the door; a smoke now and then
                    if (h.At == 0) { h.Loaded = true; p.Carry(true); h.Wait = 2.5f; }
                    else if (h.At == 2) { h.Loaded = false; p.Carry(false); h.Wait = 1.5f; if ((p.Pos - Player.Pos).magnitude < 600) sounds.PlayAt("places/crate_down", p.Pos, -12f, 1f, 500f); if (crimeRng.Next(5) == 0) { h.Wait = 14f; p.Act("smoke", 12f); } }
                }
                else h.Wait = h.Name.StartsWith("watch/") ? 5f : 8f;
                h.At = (h.At + 1) % h.Round.Length;
                return;
            }
            p.Move = d.normalized; p.AimPoint = to;
            h.Stuck = p.Speed < 6 ? h.Stuck + dt : 0;
        }

        static readonly string[] DockLines =
        {
            "Mind your back!", "Lower away - lower - hold it!", "That's the last of the flour.", "My old man did this till he was sixty. I won't.", "You got a light?", "Two cents. They found two cents.",
            "Friday. Friday I'm taking her to the Bijou.", "Hook! Where's my hook?", "It's machine parts. It's always machine parts.", "The stew's better Tuesdays.", "Who signed for this?", "I can smell snow."
        };

        // ------------------------------------------------------------------ company ground

        string OnCompanyGround(Vector2 p) => Rooms.Current != null ? Rooms.Current.Data.id is Harbor.Union or Harbor.Customs or "union_loft" or "bonded_offices" && Rooms.PlaceOf(Rooms.Current.Data.id) is { } pl && (Locked(pl) || InCage(p)) ? "in there" : ""
            : HarborMap.Yards[0].Contains(p) || HarborMap.Yards[1].Contains(p) ? "on the dock" : "";
        bool InCage(Vector2 p) => Rooms.Current?.Data.id == Harbor.Customs && p.y > 6052;
        bool Locked(Rooms.Place p) => p.Locked || Rooms.PlaceOf(p.Plan.id switch { "union_loft" => Harbor.Union, "bonded_offices" => Harbor.Customs, _ => p.Plan.id })?.Locked == true;

        /// <summary>Somebody there on purpose can see him: near, in front of them, nothing between.</summary>
        Hand Watcher(float reach)
        {
            foreach (var h in hands)
            {
                if (h.Kind is "post" or "helper" || h.Name is "u_pinky" or "u_polk" || h.Body.Down || !h.Body.Active) continue;
                bool guard = h.Name.StartsWith("watch/") || h.Name is "u_oakes" or "cage";
                var d = Player.Pos - h.Body.Pos;
                if (d.magnitude > (guard ? reach : reach * .6f) || d.magnitude > 60 && Vector2.Dot(d.normalized, MapMath.FromAngle(h.Body.Facing)) < .35f) continue;
                if (Police.Clear(h.Body.Pos, Player.Pos)) return h;
            }
            return null;
        }

        void Guards(float dt, bool playing)
        {
            // the man at the cage: round it at the full hours, on the bench in the hall at the halves
            bool inside = Rooms.Current?.Data.id == Harbor.Customs && Rooms.PlaceOf(Harbor.Customs)?.Locked == true;
            var cage = hands.Find(h => h.Name == "cage");
            if (inside && cage == null) { cage = Put("cage", "cage", "characters/police", 911, new Vector2(4346, 5980), 1.5f, new(4346, 5990), new(4420, 6010), new(4340, 5850), new(4420, 5840)); }
            if (cage != null)
            {
                if (!inside) { Gone(cage); hands.Remove(cage); }
                else if (Clock.Minute % 60 >= 30 && !cage.Body.Down)
                {
                    cage.Round = new[] { new Vector2(4340, 5836), new Vector2(4340, 5770), new Vector2(4230, 5770) };
                    if (cage.At >= 2 || (cage.Body.Pos - cage.Round[2]).magnitude < 30) { cage.At = 2; cage.Wait = 1; cage.Body.AimPoint = cage.Body.Pos + Vector2.left * 60; }
                }
                else if (cage.Round.Length == 3) { cage.Round = new Vector2[] { new(4340, 5770), new(4340, 5850), new(4346, 5990), new(4420, 6010) }; cage.At = 0; cage.Wait = 0; }
            }
            string where = playing && !Player.Danny.Down && Player.Car == null ? OnCompanyGround(Player.Pos) : "";
            if (where == "" || Rackets.Orgs.Area("northdock").Holder == Organizations.Danny && Player.Pos.y < 5200) { trespass = Mathf.Max(0, trespass - dt * .5f); return; }
            var by = Watcher(Rooms.Current != null ? 210 : 240);
            if (by == null) { trespass = Mathf.Max(0, trespass - dt * .3f); return; }
            bool hands_ = Docks.Carried() is { Hot: true };
            // by day a man walking across is only asked his business; at night, or with a crate, he is a thief
            trespass += dt * (hands_ ? 3f : Rooms.Current != null ? 1.6f : Clock.Hour is >= 6.5f and < 18.5f ? .5f : 1f);
            by.Body.Glance(Player.Pos, 1.5f);
            if (Time.time - trespassSaid > 5f)
            {
                trespassSaid = Time.time;
                hud.Say(by.Body, hands_ ? "Hey! Put that down!" : where == "in there" ? "Who's there? We're shut!" : trespass < 3 ? "Company ground, mister. You lost?" : "I said off the dock!");
            }
            if (trespass < 7 || Time.time - watchSeen < 40) return;
            watchSeen = Time.time; trespass = 2;
            sounds.PlayAt("police/whistle", by.Body.Pos, -2f, 1f, 1200f);
            string store = Rooms.Current?.Data.id is { } id ? id.StartsWith("bonded") ? Harbor.Customs : Harbor.Union : Player.Pos.y > 5500 ? Harbor.Customs : Harbor.Union;
            Rackets.Intel.Observe(store, Harbor.StoreName(store), "yards", hands_ ? "a man seen carrying freight off" : "a man found where he had no business", hands_ ? .6f : .25f, true, Rackets.Night);
            Police.Report(Player.Pos, "yards", hands_ ? 6f : 14f, hands_ ? "cargo theft" : "a prowler at the sheds", hands_ ? .6f : .2f);
            if (hands_) { Rackets.Intel.Described(.12f); Docks.GuardedUntil = Rackets.Night + 3; }
        }

        // ------------------------------------------------------------------ trucks

        void TickFreight(float dt, bool playing)
        {
            foreach (var trip in Docks.Trips)
            {
                if (!playing || trip.Seen || freight.Count >= 2) break;
                var kerb = StoreKerb(trip.Store);
                if ((kerb - Player.Pos).magnitude > 1500 || NowAbs > trip.Start + 30) continue;
                var roads = Crews.Roads;
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < roads.Nodes.Length; i++)
                {
                    if (roads.Links(i) == 0 || Map.Grow(View.View, 160).Contains(roads.Nodes[i])) continue;
                    float d = (roads.Nodes[i] - kerb).magnitude;
                    if (d > 500 && d < bestD) { bestD = d; best = i; }
                }
                var path = best < 0 ? null : roads.Path(best, roads.Nearest(kerb));
                if (path == null || path.Count < 2) continue;
                Vector2 way = (roads.Nodes[path[1]] - roads.Nodes[best]).normalized;
                var at = roads.Nodes[best] + way * 60f + RoadGraph.Right(way) * roads.LaneOf(best, path[1]);
                if (Life.Cars().Concat(Parked).Any(c => c.Active && (c.Pos - at).magnitude < 280)) continue;   // another stands there: in a moment
                trip.Seen = true;
                var truck = new Car(harborRoot, vehicles["freight_truck"], trip.Store == Harbor.Union ? 0 : 1, at, MapMath.Angle(way), "freight") { Driven = true };
                truck.Model.Velocity = way * 80f;
                Life.Flow.Made(truck); Life.Extra.Add(truck); Life.Flow.Changed = true;
                var points = new List<Vector2>(roads.Lanes(at, path)) { kerb };
                freight.Add(new Freighter { Truck = truck, Trip = trip, Route = new TrafficDriver(points.ToArray(), 0), End = points.Count - 1, Last = at });
            }
            foreach (var f in freight.ToList())
            {
                var car = f.Truck;
                if (!Docks.Trips.Contains(f.Trip) && f.Phase != "out") f.Phase = "out";
                if (Docks.Trips.Contains(f.Trip)) f.Trip.End = System.Math.Max(f.Trip.End, NowAbs + 6);
                if ((car.Pos - Player.Pos).magnitude > 2000 || !playing && Mode == Modes.Title) { f.Trip.End = NowAbs + 20; Remove(f); continue; }
                if (f.Phase == "load")
                {
                    car.Hold();
                    if ((f.T += dt) > 22) { f.Phase = "out"; f.Route = null; f.Plan = 0; }
                    continue;
                }
                if (f.Route == null)
                {
                    car.Hold();
                    if ((f.Plan -= dt) > 0) continue;
                    f.Plan = 3;
                    var roads = Crews.Roads;
                    int from = roads.EndOfStreet(car.Pos, car.Heading), goal = -1; float score = float.MinValue;
                    for (int i = 0; i < roads.Nodes.Length; i++)
                    { if (roads.Links(i) == 0) continue; float s = -Mathf.Abs((roads.Nodes[i] - car.Pos).magnitude - 2300); if (s > score) { score = s; goal = i; } }
                    var path = goal < 0 || goal == from ? null : roads.Path(from, goal);
                    if (path == null) continue;
                    f.Route = new TrafficDriver(roads.Lanes(car.Pos, path, true), 0); f.End = f.Route.Route.Length - 1;
                }
                Life.Obstacles(car.Pos, car.Heading, car.Model.ForwardSpeed, truckAhead);
                f.Route.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, truckAhead, car, false, out car.Steer, out car.Throttle, out car.Brake);
                bool last = f.Route.Next >= f.End || f.Route.Next == 0;
                float left = (car.Pos - f.Route.Route[f.End]).magnitude;
                if ((car.Pos - f.Last).magnitude > 30) { f.Last = car.Pos; f.Stuck = 0; } else f.Stuck += dt;
                if (f.Phase == "in")
                {
                    if (last && left < 150 && car.Speed > 60) { car.Throttle = false; car.Brake = true; }
                    if (last && left < 70 || f.Stuck > 6 && left < 260) { f.Phase = "load"; f.T = 0; car.Hold(); }
                    else if (f.Stuck > 30 && !View.View.Contains(car.Pos)) Remove(f);
                }
                else if (last && left < 120 || f.Stuck > 40 && !View.View.Contains(car.Pos)) Remove(f);
            }
        }

        void Remove(Freighter f)
        {
            freight.Remove(f);
            Life.Extra.Remove(f.Truck); Life.Flow.Changed = true;
            f.Truck.Active = false; f.Truck.Destroy();
        }

        /// <summary>Danny takes a truck with its load: the guard, if it has one, has something to say first.</summary>
        void Hijack(Freighter f)
        {
            if (f.Trip.Guard != "" && !f.Trip.Guard.StartsWith("down"))
            {
                if (hands.Find(h => h.Name == "guard/" + f.Trip.Id) is { } old) { Gone(old); hands.Remove(old); }   // the same man again, not another
                var side = f.Truck.Pos + MapMath.FromAngle(f.Truck.Heading + Mathf.PI / 2) * 52;
                var man = Put("post", "guard/" + f.Trip.Id, f.Trip.Guard == "solberg" ? "characters/gangster" : "characters/worker", 930 + f.Trip.Id, side, 0);
                hud.Say(man.Body, f.Trip.Guard == "solberg" ? "Wrong truck." : "Get away from the truck!");
                f.Phase = "load"; f.T = -30;
                Fight(man.Body, "The guard", won => { if (!won) return; f.Trip.Guard = "down"; man.Body.Knocked = 6f; man.Leaving = true; Hijack(f); });
                return;
            }
            var car = f.Truck;
            freight.Remove(f);
            car.Release(); car.Driven = false; car.Brake = true;
            jacked.Add(car);
            Player.Cars.Add(car);
            RunsDown(car);
            Jacked(car);
            var lot = Docks.Cargo(f.Trip.Lot);
            var got = Docks.Seize(f.Trip, "truck", 8, Rackets.Night);
            foreach (var c in got) crateCar[c.Id] = car;
            Rackets.Thefts.Stolen++;
            hud.Notice(got.Count > 0 ? $"The driver runs for it. {got.Count} crates of {got[0].Name} in the back." : "The driver runs for it. Nothing in the back.");
            bool seen = Police.Theft(car.Pos, true, false);
            Police.Report(car.Pos, whole.At(car.Pos).id, 10f, "a freight truck taken", .8f);
            Stolen(lot, got.Count, true, "a truck hijacked with");
            Rackets.Name.Did("hard_burglary", true, Rackets.Night);
        }

        void Fight(Person man, string name, System.Action<bool> over)
        {
            if (fightDial.Going) return;
            float help = Rackets.Mercer.Duties.Any(d => d.Kind == "help" && d.Outcome == "") && hands.Any(h => h.Kind == "helper" && h.Body.Active) ? 26f : 0;
            fightDial.Start(Player.Danny, man, name, help + Courage, 1f, over);
        }

        // ------------------------------------------------------------------ what is missing, and who is told

        /// <summary>Freight gone from somebody: what the police make of it follows from what it was worth, whose it was and who saw.</summary>
        void Stolen(Harbor.Lot l, int units, bool seen, string how)
        {
            if (l == null || units <= 0) return;
            int worth = units * l.Value;
            l.Hot = Mathf.Min(1, l.Hot + (l.Valuable ? .22f : .08f) * units + (seen ? .15f : 0));
            if (Rackets.Orgs.Get(l.Owner) is { } org)
            {
                // an organization does not telephone the police
                Rackets.Orgs.Warm(Organizations.Danny, org.Id, seen ? -.3f : -.08f);
                if (seen) Rackets.Orgs.Tell($"{org.Short} is asking who took the {l.Name}", Rackets.Night, false, "", org.Id);
                return;
            }
            float weight = Mathf.Clamp(worth / 9000f, .06f, .8f) + (seen ? .25f : 0);
            Rackets.Intel.Observe(l.Store, Harbor.StoreName(l.Store), "yards", $"{how} {l.Name}", weight, seen, Rackets.Night);
            if (worth > 4000) Docks.GuardedUntil = Mathf.Max(Docks.GuardedUntil, Rackets.Night + 2);
        }

        static int Capacity(Car c) => c.Type.id switch { "freight_truck" or "dump_truck" or "tow_truck" => 8, "coupe" or "roadster" => 2, _ => 4 };
        int Held(Car c) => Docks.Crates.Count(k => k.State == "car" && crateCar.TryGetValue(k.Id, out var o) && o == c);
        void Stow(Harbor.Crate c, Car car) { c.State = "car"; c.Room = ""; c.Car = "car"; crateCar[c.Id] = car; sounds.PlayAt("places/crate_down", car.Pos, -6f); }

        void SetDown(Harbor.Crate c)
        {
            c.State = "ground"; c.Room = Rooms.Current?.Data.id ?? "";
            var at = Player.Pos + MapMath.FromAngle(Player.Danny.Facing) * 18f;
            if (!Police.Clear(Player.Pos, at)) at = Player.Pos;
            (c.X, c.Y) = (at.x, at.y);
            sounds.PlayAt("places/crate_down", at, -4f);
            // Keeler's two cases, brought through the tunnel
            if (Rackets.Mercer.Job("ice") is { Step: 1 } ice && c.Lot == IceLot && c.Room == "keeler_cellar")
            {
                c.State = "stored"; ice.Count++;
                if (ice.Count >= 2) { ice.Step = 2; hud.Notice("Both cases are in Keeler's cellar. He'll want to count them himself."); foreach (var k in Docks.Crates.Where(k => k.Lot == IceLot).ToList()) Docks.Lose(k); }
                else hud.Notice("One. There's another in Solberg's cellar.");
            }
        }

        /// <summary>The crates a buyer could be shown: in his arms, lying by, in his cars near the door.</summary>
        IEnumerable<Harbor.Crate> NearCrates() => Docks.Crates.Where(c => c.Lot != IceLot && (c.State == "carried" || c.State == "ground" && c.Room == (Rooms.Current?.Data.id ?? "") && (new Vector2(c.X, c.Y) - Player.Pos).magnitude < 160
            || c.State == "car" && Rooms.Level >= 0 && (new Vector2(c.X, c.Y) - Player.Pos).magnitude < 520));

        // ------------------------------------------------------------------ what E does

        void HarborTargets(Room room, Vector2 me)
        {
            if (!HarborMap.On || Rackets == null) return;
            void T(string kind, object what, Vector2 at, float reach, float lag, string prompt, int index = 0) =>
                Add(TargetKind.Crime, new CrimeAct { Kind = "u9_" + kind, Index = index, What = what as string }, at, (at - me).magnitude, reach, lag, prompt);
            string here = room?.Data.id ?? "";
            var held = Docks.Carried();
            foreach (var c in Docks.Crates)
                if (c.State == "ground" && c.Room == here && held == null) T("lift", null, new Vector2(c.X, c.Y), 40, .05f, Rooms.Say("Pick up the crate: ", c.Name), c.Id);
            if (held != null)
            {
                T("down", null, me, 30, .9f, "Set the crate down");
                if (room == null) foreach (var c in Player.Cars) if (c.Active && c.DistanceTo(me) < 42 && Held(c) < Capacity(c)) T("stow", null, me + (c.Pos - me).normalized * 12, 42, .1f, "Put it in the back", Player.Cars.IndexOf(c));
            }
            else if (room == null)
                foreach (var c in Player.Cars) if (c.Active && c != Player.Car && c.DistanceTo(me) < 42 && Held(c) > 0) T("unload", null, me + (c.Pos - me).normalized * 14, 42, .5f, $"Take a crate out ({Held(c)})", Player.Cars.IndexOf(c));
            if (room != null)
            {
                foreach (var s in room.Data.spots)
                {
                    if (s.id == "cage/lock" && !cageOpen) T("cage", s.id, CageAt + Vector2.down * 14, 34, .1f, "Work on the cage's lock");
                    if (!s.id.StartsWith("crates/") || held != null || (s.pos - me).magnitude > 60) continue;
                    if (Here(s.id) is { } lot) T("take", s.id, s.pos, s.radius + 22, .25f, Rooms.Say("Take a crate: ", lot.Illicit ? "herring" : lot.Name));
                }
            }
            else
            {
                if (held == null)
                    foreach (var (berth, list) in HarborMap.Slots)
                        for (int i = 0; i < list.Length; i++)
                            if (slotBoxes[berth][i].enabled && (list[i] - me).magnitude < 64 && Docks.Docked(berth).OrderByDescending(l => l.Value).FirstOrDefault() is { } l)
                            { T("dock", berth, list[i], 62, .25f, Rooms.Say("Take a crate: ", l.Name)); break; }
                foreach (var f in freight) if (f.Truck.Speed < 40 && f.Truck.DistanceTo(me) < 44) T("truck", null, me + (f.Truck.Pos - me).normalized * 12, 44, .15f, "Take the truck", f.Trip.Id);
                foreach (var h in hands)
                {
                    if (h.Body.Down || !h.Body.Active) continue;
                    if (h.Name.StartsWith("u_")) T("talk", h.Name, h.Body.Pos, 48, 0, Rooms.Say("Talk to ", Conversations.Names.TryGetValue(h.Name, out var n) ? n : "them"));
                    else if (h.Kind == "docker") T("word", h.Name, h.Body.Pos, 40, .3f, "A word with the docker");
                }
                TurfTargets(me);
                foreach (var id in HarborFloors)
                    if (Rooms.PlaceOf(id) is { } p && !p.Opens(Clock.Minute) && !p.Shut && Map.Grow(p.Plan.building_rect, 60).Contains(me))
                        foreach (var d in p.Plan.doors)
                        { var at = Room.Outside(p.Plan, d, 10f); if ((at - me).magnitude < 30) { T("force", id, at, 30, -.1f, "Force the door"); break; } }
            }
        }

        /// <summary>What is stacked at a place in a shed: the best of it first in the cage and the cellar, anything on the floor.</summary>
        Harbor.Lot Here(string spot)
        {
            string store = spot switch { "crates/customs" => Harbor.Customs, "crates/keeler" => Harbor.Keeler, "crates/solberg" or "crates/solberg_cellar" => Harbor.Solberg, _ => Harbor.Union };
            var lots = Docks.Stored(store);
            if (spot == "crates/solberg") lots = lots.Where(l => !l.Illicit);
            return lots.OrderByDescending(l => l.Known && l.Valuable).ThenByDescending(l => l.Value).FirstOrDefault();
        }

        /// <summary>E on one of those. True when it was this file's.</summary>
        bool HarborAct(CrimeAct a)
        {
            switch (a.Kind)
            {
                case "u9_lift": if (Docks.Crates.Find(c => c.Id == a.Index) is { State: "ground" } g && Docks.Carried() == null) { g.State = "carried"; g.Room = ""; Player.Holster(); } return true;
                case "u9_down": if (Docks.Carried() is { } held) SetDown(held); return true;
                case "u9_stow": if (Docks.Carried() is { } h && a.Index >= 0 && a.Index < Player.Cars.Count) Stow(h, Player.Cars[a.Index]); return true;
                case "u9_unload":
                    if (a.Index >= 0 && a.Index < Player.Cars.Count && Docks.Carried() == null)
                    { var car = Player.Cars[a.Index]; var c = Docks.Crates.Find(k => k.State == "car" && crateCar.TryGetValue(k.Id, out var o) && o == car); if (c != null) { c.State = "carried"; c.Car = ""; crateCar.Remove(c.Id); Player.Holster(); } }
                    return true;
                case "u9_truck": if (freight.Find(f => f.Trip.Id == a.Index) is { } t && !fightDial.Going) Hijack(t); return true;
                case "u9_talk": Talk.With(a.What, null); return true;
                case "u9_post": return PostAct(a);
                case "u9_word":
                    if (hands.Find(w => w.Name == a.What) is { } man) { man.Body.Glance(Player.Pos, 3); man.Wait = 3; hud.Say(man.Body, DockLines[crimeRng.Next(DockLines.Length)]); }
                    return true;
                case "u9_take": case "u9_dock": case "u9_cage": case "u9_force":
                    if (busy != null) return true;
                    busy = new Busy { Act = a, At = Player.Danny.Pos, Takes = a.Kind switch { "u9_cage" => 7f, "u9_force" => 5f, _ => 1.6f } };
                    if (a.Kind is "u9_cage" or "u9_force") { sounds.PlayAt("crime/pry", Player.Pos, -4f, 1f, 600f); hud.Notice(a.Kind == "u9_cage" ? "A good lock. You listen to it..." : "You work the jemmy in by the lock and lean on it..."); }
                    return true;
            }
            return false;
        }

        /// <summary>A job of hands finished (Working, in Game.Crime).</summary>
        bool HarborDone(CrimeAct a)
        {
            switch (a.Kind)
            {
                case "u9_cage": cageOpen = true; sounds.PlayAt("places/door", Player.Pos, -4f); hud.Notice("The cage swings open. It squeals about it."); if (Watcher(260) is { } w) trespass += 4; return true;
                case "u9_force":
                    if (Rooms.PlaceOf(a.What) is { } p)
                    {
                        p.Forced = p.Open = true;
                        sounds.PlayAt("crime/pry", Player.Pos, 0, 1f, 900f);
                        bool seen = Watcher(300) != null;
                        hud.Notice(seen ? "The frame cracks - and somebody heard it." : "The frame gives. Nobody shouts.");
                        Rackets.Intel.Observe(a.What, Harbor.StoreName(a.What) is var n && n != "the dock" ? n : p.Plan.name, "yards", "a door forced in the night", .35f, seen, Rackets.Night);
                        if (seen) { Police.Report(Player.Pos, "yards", 10f, "a break-in at the sheds", .5f); Rackets.Intel.Described(.08f); }
                    }
                    return true;
                case "u9_take": case "u9_dock":
                {
                    var l = a.Kind == "u9_take" ? Here(a.What) : Docks.Docked(a.What).OrderByDescending(l => l.Value).FirstOrDefault();
                    if (l == null || Docks.Take(l, a.Kind == "u9_take" ? "store" : "dock", Rackets.Night) == null) { hud.Notice("Nothing there worth the carrying."); return true; }
                    Player.Holster();
                    bool seen = Watcher(260) != null;
                    Stolen(l, 1, seen, "taken from the sheds:");
                    if (seen) trespass += 4;
                    if (seen) Rackets.Name.Did(l.Value < 500 ? "petty" : "burglary", true, Rackets.Night);
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ pictures

        void DrawHarbor(float dt)
        {
            if (!HarborMap.On || Rackets == null) return;
            var view = View.View;
            bool street = Rooms.Level >= 0;
            double now = NowAbs;
            if (street && view.xMax > 4500)
            {
                foreach (var s in Docks.Ships)
                {
                    if (Docks.Where(s, now) is not { } at) continue;
                    var size = Harbor.Size(s.Kind);
                    if (!view.Overlaps(new Rect(at - size / 2 - Vector2.one * 200, size + Vector2.one * 400))) continue;
                    // a little life in it: a ship is never quite still
                    at += new Vector2(Mathf.Sin(Time.time * .5f + s.Id.Length) * .8f, 0);
                    var (quads, kind) = s.Kind switch { "freighter" => (shipQuads, "props/freighter"), "coaster" => (coasterQuads, "props/coaster"), _ => (lighterQuads, "props/lighter") };
                    quads.Add(at, Art.Drawn(kind, size), 0, Color.white, 6);
                    float on = sky.Lamps;
                    if (on > .02f)
                    {
                        light.Add(at + new Vector2(0, size.y * .34f), 170, new Color(1f, .84f, .58f), .8f * on);
                        light.Add(at - new Vector2(0, size.y * .4f), 120, new Color(1f, .84f, .58f), .6f * on);
                        if (s.Stage == "alongside" && s.Kind != "barge") light.Add(at, 230, new Color(.9f, .92f, 1f), .7f * on);
                        light.Add(at + new Vector2(-size.x * .45f, -size.y * .28f), 46, new Color(1f, .2f, .15f), .7f * on); light.Add(at + new Vector2(size.x * .45f, -size.y * .28f), 46, new Color(.2f, 1f, .4f), .7f * on);
                    }
                    // the sling between the hold and the dock
                    if (s.Stage != "alongside" || now < Docks.Quiet) continue;
                    foreach (var (tip, berth) in HarborMap.Cranes)
                    {
                        if (berth != s.Berth || Mathf.Abs(tip.y - at.y) > size.y * .48f) continue;
                        float t = Mathf.PingPong(Time.time * .11f + tip.y * .013f, 1); t = t * t * (3 - 2 * t);
                        var net = Vector2.Lerp(new Vector2(at.x - size.x * .12f, tip.y), new Vector2(4580, tip.y + 26), t);
                        netQuads.Add(net, Art.Drawn("props/cargo_net", new Vector2(40, 40)), Mathf.Sin(Time.time * .7f) * .12f, Color.white, 26);
                        if (on > .02f) light.Add(tip + new Vector2(20, 0), 150, new Color(1f, .9f, .7f), .6f * on);
                    }
                }
                var (tug, heading) = Docks.Tug(now);
                tugQuads.Add(tug, Art.Drawn("props/tug", Harbor.Size("tug")), heading * Mathf.Deg2Rad, Color.white, 4);
                if (sky.Lamps > .02f) light.Add(tug, 110, new Color(1f, .8f, .5f), .7f * sky.Lamps);
                foreach (var (berth, list) in HarborMap.Slots)
                    for (int i = 0; i < list.Length; i++)
                        if (slotBoxes[berth][i].enabled) (i % 2 == 0 ? stackQuads : tarpQuads).Add(list[i], Art.Drawn(i % 2 == 0 ? "props/cargo_stack" : "props/cargo_tarp", i % 2 == 0 ? new Vector2(60, 44) : new Vector2(66, 48)), i * .05f, Color.white);
            }
            if (street) yardTrain.Draw(view, light, sky.Lamps);
            string here = Rooms.Current?.Data.id ?? "";
            foreach (var c in Docks.Crates) if (c.State is "ground" && c.Room == here) looseCrates.Add(new Vector2(c.X, c.Y), Art.Drawn("props/crate", new Vector2(24, 24)), c.Id * .4f, Color.white);
            if (cageBox.enabled) cageQuads.Add(CageAt, Art.Drawn("interiors/cage_door", new Vector2(46, 10)), 0, Color.white);
            foreach (var q in new[] { shipQuads, coasterQuads, lighterQuads, tugQuads, netQuads, stackQuads, tarpQuads, looseCrates, cageQuads }) q.Flush();
            foreach (var h in hands) if (h.Name == "cage" ? here == Harbor.Customs : street || h.Kind == "helper") h.Body.Draw(city, View, light);
        }
    }
}
