using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: what the developer tools do, done with the game's own parts: the same cars, crews, coppers, jobs and saves.
    /// Nothing here runs unless the window (Testing/DevWindow, opened with F10 or from the options) asks for it. Each returns what came of it
    /// in words; words that begin with "!" say why it could not be done. The work in hand, the people and the saves are in
    /// Game.DevStory.
    /// </summary>
    public partial class Game
    {
        /// <summary>The developer window, if there is one: true while it holds the keys.</summary>
        internal System.Func<bool> DevKeys;
        /// <summary>U014: opens that window; it is always there (CLAUDE.md: permanent), in an ordinary start too.</summary>
        internal System.Action DevShow;

        /// <summary>From the options: the menu shuts, the tools open.</summary>
        public bool DeveloperTools()
        {
            if (DevShow == null || Mode != Modes.Paused) return false;
            Resume();
            DevShow();
            return true;
        }
        /// <summary>The developer tools have changed this game (kept in its saves; such a game leaves the player's own autosave alone).</summary>
        internal bool DevTouched;
        /// <summary>How fast the world goes (1: as it should).</summary>
        internal float Pace = 1f;
        internal const int DevSave = 9, DevAuto = 8;

        internal void DevOpen(bool on)
        {
            if (on) { if (Talk.Going) Talk.End(); Mode = Modes.Paused; Pause(true); }
            else Resume();
        }

        void DevBegin(SaveGame from)
        {
            DevTouched = from?.Dev ?? false;
            Pace = 1f;
            Player.Danny.Condition.Safe = false;
            DevClearExtras();
        }

        Person D => Player.Danny;
        static string Metres(float px) => $"{px / 22f:0} m";

        // ------------------------------------------------------------------ the player

        internal string DevHeal()
        {
            if (D.Down) { D.Revive(); downFor = 0; }
            D.Condition.Treat();
            D.Knocked = 0;
            return "Healed. No wounds left.";
        }

        internal string DevRested()
        {
            Clock.Awake = 0;
            CourageNight = drinksNight = -1;
            drinksHad = 0;
            D.Knocked = 0;
            return "Rested and sober.";
        }

        internal string DevSafe()
        {
            D.Condition.Safe = !D.Condition.Safe;
            return D.Condition.Safe ? "Danny can't be hurt, until this is switched off or a game is loaded." : "Danny can be hurt again.";
        }

        internal string DevMoney(int cents, bool set)
        {
            Rackets.Money = Mathf.Clamp(set ? cents : Rackets.Money + cents, 0, 100000000);
            return set ? $"Money set to {Rackets.Dollars(Rackets.Money)}." : $"{Rackets.Dollars(cents)} added: {Rackets.Dollars(Rackets.Money)}.";
        }

        internal string DevAmmo()
        {
            foreach (var g in new[] { Player.Pistol, Player.Thompson })
                if (g != null) { g.Ammo = g.Rules.magazine; g.Spare = Mathf.Max(g.Spare, g == Player.Thompson ? GunLoan.SpareRounds : Rackets.SpareLimit); }
            return Player.Thompson != null ? "Both guns loaded, pockets full." : "The .45 loaded, pockets full.";
        }

        internal string DevThompson()
        {
            if (Player.Thompson != null) return "!He already has the Thompson.";
            Rackets.Money += GunLoan.Deposit + GunLoan.Fee;   // what Eddie asks, so that nothing is won when it goes back
            if (!Rackets.BorrowThompson()) { Rackets.Money -= GunLoan.Deposit + GunLoan.Fee; return "!Eddie's loan would not start."; }
            Player.Carry(new Gun(GunLoan.Rules()) { Ammo = GunLoan.Loaded, Spare = GunLoan.SpareRounds });
            return "The Thompson, as if Eddie had lent it tonight. He will want it back.";
        }

        // ------------------------------------------------------------------ cars

        /// <summary>The car he is in, or the nearest that stands within reach.</summary>
        internal Car DevCar() => Player.Car ?? DevNear(1).FirstOrDefault();
        internal List<Car> DevNear(int most) => Parked.Concat(Life.Cars()).Distinct().Where(c => !Gone(c) && (c.Pos - Player.Pos).magnitude < 900f).OrderBy(c => c == Player.Car ? -1f : c.DistanceTo(Player.Pos)).Take(most).ToList();

        internal string DevNameOf(Car c) => $"{c.Type.id.Replace('_', ' ')}{(c.Owner == "danny" ? " (Danny's)" : string.IsNullOrEmpty(c.Owner) ? "" : $" ({c.Owner})")}";

        internal string DevCarWords(Car c)
        {
            var d = c.Damage;
            var j = JobOf(c);
            return $"{CarDamage.StageNames[d.Stage]}{(c.Burning ? ", burning" : "")}; front {d.Amount[0]:0.00}, rear {d.Amount[1]:0.00}, left {d.Amount[2]:0.00}, right {d.Amount[3]:0.00}; "
                + $"{Metres((c.Pos - Player.Pos).magnitude)} off{(c == Player.Car ? ", he is in it" : c.Driven ? ", driven" : ", standing")}{(j != null ? $"; {j.Service}: {j.Stage}" : "")}"
                + (c == MyCar && Doyle.Stage != "" ? $"; Doyle's: {Doyle.Stage}" : "");
        }

        internal string DevRepair(Car c)
        {
            if (Gone(c)) return "!No vehicle near.";
            if (streetWorks.Hauling(c)) return "!It is on a tow truck's hook. Let the truck go first.";
            foreach (var j in CityWorks.Jobs.Where(j => streetWorks.Cars.TryGetValue(j.Id, out var of) && of == c).ToList())
            {
                if (c == MyCar && j.Id == Doyle.Job) { CallOff(); continue; }
                streetWorks.Cars.Remove(j.Id);
                CityWorks.Close(j, NowAbs, "called off");
            }
            c.Repair();
            return $"Vehicle repaired: {DevNameOf(c)}.";
        }

        internal string DevDouse(Car c)
        {
            if (Gone(c)) return "!No vehicle near.";
            if (!c.Burning) return "!It isn't burning.";
            c.Damage.Doused = 1f;
            if (!c.Damage.EngineDead) { var now = (float[])c.Damage.Amount.Clone(); now[0] = Mathf.Min(now[0], .3f); c.SetDamage(now); }
            return $"The fire is out: {DevNameOf(c)}.";
        }

        internal string DevDamage(Car c, int zone, float amount)
        {
            if (Gone(c)) return "!No vehicle near.";
            c.Damage.Hit(zone, amount);
            return $"{DevNameOf(c)}: {CarDamage.ZoneNames[zone]} hit, {CarDamage.StageNames[c.Damage.Stage]}.";
        }

        internal string DevTotal(Car c)
        {
            if (Gone(c)) return "!No vehicle near.";
            if (c.Damage.EngineDead) return "!It is a wreck already.";
            c.Damage.Hit(CarDamage.Front, 2f);
            return $"Vehicle totalled: {DevNameOf(c)}.";
        }

        /// <summary>There is room for this car here: open ground under both its ends, and nobody's car.</summary>
        bool RoomFor(Vector2 at, float heading, Vector2 half, Car but)
        {
            Vector2 d = MapMath.FromAngle(heading);
            for (int k = -1; k <= 1; k++) if (!city.IsOpenGround(at + d * half.x * .8f * k, half.y + 4f)) return false;
            foreach (var c in Parked.Concat(Life.Cars())) if (c != but && !Gone(c) && (c.Pos - at).magnitude < c.Reach + half.magnitude + 8f) return false;
            return !D.Active || (at - D.Pos).magnitude > half.magnitude + 20f;
        }

        internal string DevSpawn(string type, int paint)
        {
            if (Deep || Rooms.Current != null) return "!Only in the street. Go outside first.";
            if (!vehicles.TryGetValue(type, out var t)) return "!There is no such vehicle.";
            for (int ring = 4; ring < 30; ring++)
                for (int k = 0; k < 16; k++)
                    foreach (float heading in new[] { 0f, Mathf.PI * .5f })
                    {
                        Vector2 at = Player.Pos + MapMath.FromAngle(k * Mathf.PI / 8f) * ring * 22f;
                        if (!RoomFor(at, heading, t.size * .5f, null)) continue;
                        var car = new Car(worksParent, t, paint < 0 ? worksRng.Next(t.paints.Length) : paint % t.paints.Length, at, heading, "a spare car");
                        Life.Flow.Made(car);
                        Life.Extra.Add(car);
                        if (!Player.Cars.Contains(car)) Player.Cars.Add(car);
                        jacked.Add(car);   // as a car taken in the street: his to drive, gone when a game begins
                        Life.Flow.Changed = true;
                        return $"A {type.Replace('_', ' ')} stands {Metres((at - Player.Pos).magnitude)} off. It is not kept in a save.";
                    }
            return "!No room for it here. Try a wider street.";
        }

        internal string DevMoveCar()
        {
            var c = Player.Car ?? MyCar;
            if (Gone(c)) return Doyle.Stage is "shop" or "towing" ? "!Danny's car is at Doyle's." : "!There is no car to move.";
            if (streetWorks.Hauling(c)) return "!It is on a tow truck's hook.";
            var roads = Crews.Roads;
            Vector2 from = Below.Up(Player.Pos), best = default;
            float turn = 0, near = float.MaxValue;
            for (int n = 0; n < roads.Nodes.Length; n++)
            {
                if ((roads.Nodes[n] - from).magnitude > 4000f) continue;
                for (int k = 0; k < roads.Links(n); k++)
                {
                    int m = roads.Neighbour(n, k);
                    Vector2 way = roads.Nodes[m] - roads.Nodes[n], d = way.normalized;
                    for (float along = 160f; along < way.magnitude - 160f; along += 80f)
                    {
                        Vector2 at = roads.Nodes[n] + d * along + RoadGraph.Right(d) * roads.LaneOf(n, m);
                        float off = (at - from).sqrMagnitude;
                        if (off >= near || !RoomFor(at, MapMath.Angle(d), c.Type.size * .5f, c)) continue;
                        near = off; best = at; turn = MapMath.Angle(d);
                    }
                }
            }
            if (near == float.MaxValue) return "!No clear stretch of road found.";
            c.Place(best, turn);
            if (c == Player.Car) { D.Place(best, turn); Rooms.Follow(best, false, true); View.Snap(best); }
            return $"Moved to a clear lane on {city.PlaceName(best)}, {Metres(Mathf.Sqrt(near))} off: {DevNameOf(c)}.";
        }

        internal string DevBringCar()
        {
            var c = MyCar;
            if (c == null) return "!There is no such car.";
            if (Deep || Rooms.Current != null) return "!Only in the street. Go outside first.";
            if (c == Player.Car) return "!He is in it.";
            if (Player.Car != null) return "!He is driving another. Get out first.";
            if (streetWorks.Hauling(c) || Doyle.Stage == "towing") return "!It is on the tow truck's hook.";
            if (Doyle.Stage == "called") CallOff();
            if (Doyle.Stage is "shop" or "ready") { Doyle.Stage = ""; Doyle.Job = 0; c.Repair(); }
            c.Active = true;
            parkedAway.Remove(Parked.IndexOf(c));
            return DevMoveCar();
        }

        internal string DevMechanic(bool tow)
        {
            var c = MyCar;
            if (c == null || !c.Active) return $"!Danny's car isn't in the street (Doyle's: {(Doyle.Stage == "" ? "nothing in hand" : Doyle.Stage)}).";
            if (Doyle.Stage != "") return $"!Doyle's already has it in hand: {Doyle.Stage}.";
            if (!tow && c.Damage.EngineDead) return "!She's a wreck: that is a job for the tow truck.";
            if (!tow && !c.Damage.Any) return "!Nothing is wrong with it. Damage it first.";
            if (!(tow ? CallTow() : CallMechanic())) return "!Doyle's would not take it.";
            return $"Doyle's {(tow ? "tow truck" : "mechanic")} is called to {city.PlaceName(c.Pos)}.";
        }

        internal string DevTowNear()
        {
            var c = DevNear(12).FirstOrDefault(x => x != MyCar && x.Damage.EngineDead && !x.Driven);
            if (c == null) return "!No wreck near but Danny's own. Total one first.";
            if (JobOf(c) is { } had) return $"!It is reported already: {had.Service}, {had.Stage}.";
            return $"The city's tow truck is asked for: {Report(c, "wreck", 1f).Place}.";
        }

        // ------------------------------------------------------------------ the world

        internal string DevTime(float hour)
        {
            // forward only, as the clock goes: the crews, the trade and the night's end go by with it
            float by = Mathf.Repeat(hour * 60f - Clock.Minute, 1440f);
            return by < 1f ? $"!It is {Clock.Text} already." : DevAdvance(by);
        }

        internal string DevAdvance(float minutes)
        {
            int night = Rackets.Night;
            for (float left = minutes; left > 0; left -= 720f) PassHours(Mathf.Min(left, 720f));
            Life.View = Below.Up(View.View);
            Life.Reset(Clock.Minute, Weather.Rain);
            return $"Time advanced to {Clock.Text}{(Rackets.Night != night ? $", night {Rackets.Night}" : "")}.";
        }

        internal string DevWeather(string state)
        {
            Weather.Force(state);
            Weather.Snap();
            return state switch { "" => "The weather goes its own way again.", "rain_fog" => "Weather set: rain and fog.", _ => $"Weather set: {state}." };
        }

        internal string DevPace(float k) { Pace = k; return k == 1f ? "The world goes at its own speed." : $"The world goes at x{k:0.##} once the window is closed."; }

        internal string DevIncident(string what)
        {
            int jobs = CityWorks.Jobs.Count;
            switch (what)
            {
                case "breakdown": Breakdown(false); break;
                case "fire": Breakdown(true); break;
                case "smash": Smash(); break;
                case "lamp": LampFails(); break;
                case "hydrant":
                {
                    if (Deep) return "!Not under the street.";
                    int best = -1;
                    float near = 2600f;
                    for (int i = 0; i < data.props.Length; i++)
                    {
                        if (data.props[i].kind != "props/hydrant") continue;
                        float d = (data.props[i].pos - Player.Pos).magnitude;
                        if (d < near && !CityWorks.Jobs.Any(j => j.Kind == "hydrant" && j.Prop == i)) { near = d; best = i; }
                    }
                    if (best < 0) return "!No whole hydrant within reach.";
                    BreakHydrant(best, false);
                    return $"A hydrant is gushing {Metres(near)} off.";
                }
            }
            if (CityWorks.Jobs.Count == jobs) return "!No quiet stretch of street found for it. Try again, or move on a little.";
            var made = CityWorks.Jobs[^1];
            return $"{Organizations.Capital(made.Words())}: {made.Place}, {Metres((made.At() - Player.Pos).magnitude)} off.";
        }

        internal string DevScene(string id) => Rooms.Current != null || Deep ? "!Only in the street." : PlayScene(id) ? $"The scene \"{id}\" is playing near Danny." : "!No room for that scene here.";
        internal string DevJoyride() { if (Rooms.Current != null || Deep) return "!Only in the street."; StartJoyride(); return "A joyrider is on the road."; }

        internal string DevCrowd(int people, int cars)
        {
            Stress.People = people;
            Stress.Cars = cars;
            Life.Reset(Clock.Minute, Weather.Rain);
            return people == 0 && cars == 0 ? "As many people and cars as the hour calls for." : $"Streets filled: {(people == 0 ? "the ordinary crowd" : people + " people round the view")}, {(cars == 0 ? "ordinary traffic" : cars + " cars in the ward")}.";
        }

        internal List<string> DevWorks() => CityWorks.Crews.Select(c => { var j = CityWorks.Jobs.Find(x => CityWorks.CrewOf(x) == c); return $"{c.Name}: {(j == null ? "free" : $"{j.Words()}, {j.Place}, {j.Stage}")}{(streetWorks.Of(c) is { } u ? $"; in the street, {streetWorks.Held(u)}" : "")}"; })
            .Concat(CityWorks.Jobs.Where(j => CityWorks.CrewOf(j) == null).Select(j => $"Waiting: {j.Words()}, {j.Place}")).ToList();

        internal string DevOrdinary()
        {
            Weather.Force("");
            Stress.People = Stress.Cars = Stress.Ward = 0;
            Pace = 1f;
            D.Condition.Safe = false;
            DevClearExtras();
            Life.Reset(Clock.Minute, Weather.Rain);
            return "Weather, speed, crowds, test people and Danny's hide are as they should be.";
        }

        // ------------------------------------------------------------------ getting about

        internal class DevPlace { public string Name, Group, Room; public Vector2 At; }

        internal List<DevPlace> DevPlaces()
        {
            var all = new List<DevPlace>();
            void Street(string group, string name, Vector2 at) => all.Add(new DevPlace { Group = group, Name = name, At = at });
            void In(string group, string name, string room) { if (Rooms.PlaceOf(room) != null) all.Add(new DevPlace { Group = group, Name = name, Room = room }); }
            foreach (var d in whole.Districts) Street("Districts", d.name, d.spawn);
            if (HarborMap.On) { Street("Districts", "The harbor, Water Street", new Vector2(3900, 5060)); Street("Districts", "The harbor, Foundry Street", new Vector2(1420, 5560)); }
            foreach (var p in MapPlaces.Of(whole).Where(p => p.Listed && !p.Close && p.Found == null)) Street("At the door", p.Name, p.Pos);
            Street("At the door", "Doyle's Garage", DoyleDoor);
            if (MyCar is { Active: true } c) Street("At the door", "Danny's car", c.Pos + new Vector2(0, c.Reach + 10f));
            foreach (var v in Venues.All) { string q = "New places, " + whole.Districts.First(d => d.id == v.Quarter).name; In(q, v.Name, v.Id); }   // U011
            foreach (var r in data.interiors.Where(r => Venues.Of(r.id) == null && !Below.Deep(r.room.center) && Speakeasies.Of(r.id) == null && !string.IsNullOrEmpty(r.name))) In("Inside", r.level == 0 ? r.name : $"{r.name} ({Rooms.NameOf(r.level).ToLowerInvariant()})", r.id);
            foreach (var h in Speakeasies.All) { In("Speakeasies", h.Name, h.Hall); if (Rooms.PlaceOf(h.Hall) != null) Street("Speakeasies", h.Name + ": the door outside", h.Entrance + h.Out * 24f); }
            foreach (var n in Below.Networks)
            {
                foreach (var r in n.rooms) In("Under the street", r.name, r.id);
                foreach (var h in n.hatches) Street("Under the street", $"{(n.kind == "sewer" ? "Manhole, sewers" : n.kind == "freight" ? "Manhole, freight tunnel" : "Way down")}: {city.PlaceName(h.pos)}", h.pos + new Vector2(0, 34));
            }
            for (int i = 0; i < Phones.Booths.Count; i++) Street("Telephone booths", $"{city.PlaceName(Phones.Booths[i].pos)} ({i + 1})", Phones.Booths[i].pos + new Vector2(0, 30));
            return all.GroupBy(p => (p.Group, p.Name)).Select(g => g.First()).ToList();
        }

        internal string DevGo(DevPlace p) => DevGo(p.At, p.Room, p.Name);

        internal string DevGo(Vector2 at, string room, string name)
        {
            Vector2 from = Player.Pos;
            string was = Rooms.Current?.Data.id;
            if (!GoTo(at, Mathf.PI * .5f, room)) { if (was != null) { Put(from, 0); Standable(was); } return $"!No standing room at {name}."; }
            return $"Danny is {(room != null ? "in" : "at")}: {name}.";
        }

        // ------------------------------------------------------------------ the law, the gangs

        internal string DevClearPolice()
        {
            Rackets.Underworld.Heat = 0;
            Rackets.Intel.Description = 0;
            collaring = null;
            Police.StandDown();
            Calm();
            return "Police heat cleared. Nobody is after Danny.";
        }

        internal string DevWanted(int level)
        {
            if (level == 0) return DevClearPolice();
            if (level == 1) { Rackets.Underworld.Heat = Mathf.Max(Rackets.Underworld.Heat, 4f); return "Wanted 1 of 3: the precinct has his name."; }
            if (Deep || Rooms.Current != null) return "!Only in the street: a copper has to see him.";
            Officer near = null;
            foreach (var o in Police.Officers) if (!o.Down && o.Body.Active && (near == null || (o.Body.Pos - Player.Pos).sqrMagnitude < (near.Body.Pos - Player.Pos).sqrMagnitude)) near = o;
            if (near == null) return "!No copper is on his feet tonight.";
            if ((near.Body.Pos - Player.Pos).magnitude > 380f || !Police.Clear(near.Body.Pos, Player.Pos))
                for (int k = 0; k < 32; k++)
                {
                    Vector2 at = Player.Pos + MapMath.FromAngle(k * Mathf.PI / 8f) * (k < 16 ? 300f : 190f);
                    if (!city.IsOpenGround(at, 14f) || !Police.Clear(at, Player.Pos)) continue;
                    near.Body.Place(at, MapMath.Angle(Player.Pos - at));
                    break;
                }
            if (level >= 3) { near.Brain.WitnessViolence(Player.Pos); Rackets.Underworld.AddHeat(2f); Police.Dispatch(Player.Pos, "the developer tools"); }
            else near.Brain.WitnessTheft(Player.Pos);
            return level >= 3 ? "Wanted 3 of 3: armed police are after Danny." : "Wanted 2 of 3: a copper is after Danny.";
        }

        internal string DevSquad()
        {
            if (Deep || Rooms.Current != null) return "!Only in the street.";
            if (Police.Car != null) return "!The precinct's one car is out already.";
            Police.Dispatch(Player.Pos, "the developer tools");
            return Police.Car != null ? "The squad car is on its way." : "!The precinct won't send it again so soon (two minutes).";
        }

        internal string DevHeat(float to) { Rackets.Underworld.Heat = Mathf.Clamp(to, 0, 10); return $"Heat set to {Rackets.Underworld.Heat:0.#} of 10."; }

        internal float DevStanding(string what) => what switch { "respect" => Rackets.Name.Respect, "fear" => Rackets.Name.Fear, "liking" => Rackets.Name.Liking, "influence" => Rackets.Mercer.Influence, _ => Rackets.Boss.Trust };

        internal string DevName(string what, float by)
        {
            float to = DevStanding(what) + by;
            switch (what)
            {
                case "respect": Rackets.Name.Respect = Mathf.Clamp(to, -10, 10); break;
                case "fear": Rackets.Name.Fear = Mathf.Clamp(to, -10, 10); break;
                case "liking": Rackets.Name.Liking = Mathf.Clamp(to, -10, 10); break;
                case "influence": Rackets.Mercer.Influence = Mathf.Clamp(to, 0, 100); break;
                default: Rackets.Boss.Trust = (int)Mathf.Clamp(to, 0, 100); break;
            }
            return $"{(what == "trust" ? "Rourke's trust" : Organizations.Capital(what))}: {DevStanding(what):0.#}.";
        }

        internal string DevClash()
        {
            if (Deep || Rooms.Current != null) return "!Only in the street.";
            if (!Turf.Started) return "!The gangs have not begun in this game.";
            var z = Turf.Zones.OrderBy(x => (x.Middle() - Player.Pos).sqrMagnitude).First();
            string a = z.Holder is "" or Organizations.Danny ? "wrobel" : z.Holder, b = Turf.Orgs.First(o => o.Id != a).Id;
            if (!Standing(Player.Pos + new Vector2(150, 0), out var at) && !Standing(Player.Pos + new Vector2(-150, 0), out at)) return "!No room for it here.";
            Clash(new Organizations.Quarrel { A = a, B = b, Zone = z.Id, Night = Rackets.Night, Stage = "fists" }, at);
            return $"{Turf.NameOf(a)}'s men and {Turf.NameOf(b)}'s are at each other.";
        }

        internal string DevDriveBy(int which)
        {
            if (Deep || Rooms.Current != null) return "!Only in the street.";
            int had = Crews.Crews.Count;
            DevPanel.Scenario(this, which);
            return Crews.Crews.Count > had ? which switch { 1 => "A crew is coming for Danny.", 2 => "A crew is coming for somebody on the pavement.", _ => "Two crews are out." } : "!No crew could be sent: nobody to send it after, or no road out of sight.";
        }

        internal string DevWarm(string org, float by) { Turf.Warm(Organizations.Danny, org, by); return $"With {Turf.NameOf(org)}: {Turf.Relation(Organizations.Danny, org, Rackets.Night)} ({Turf.Feels(Organizations.Danny, org):0.00})."; }
        internal string DevOrgWords(string org) => $"{Turf.Relation(Organizations.Danny, org, Rackets.Night)} ({Turf.Feels(Organizations.Danny, org):0.00}); {Turf.Get(org).Men} men, holds {string.Join(", ", Turf.Zones.Where(z => z.Holder == org).Select(z => z.Name).DefaultIfEmpty("nothing"))}";

        internal IEnumerable<string> DevCases() => Rackets.Intel.Cases.TakeLast(8).Select(c => $"{c.Name} ({c.District}): {c.Stage}, evidence {c.Evidence:0.0}{(string.IsNullOrEmpty(c.Suspect) ? "" : $", they suspect {c.Suspect}")}{(c.Outcome != "" ? $" - {c.Outcome}" : "")}");
        internal IEnumerable<string> DevOfficers() => Police.Everyone().Where(o => o.Body.Active).OrderBy(o => (o.Body.Pos - Player.Pos).sqrMagnitude).Take(6)
            .Select(o => $"{o.District}: {(o.Down ? "down" : o.Brain.State.ToString().ToLowerInvariant())}{(o.Brain.KnowsHim ? ", knows Danny" : "")}{(o.Brain.Armed ? ", armed" : "")}, {Metres((o.Body.Pos - Player.Pos).magnitude)}{(Police.Sees(o, Player.Pos) ? ", can see him" : "")}");
    }
}
