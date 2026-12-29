using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008, the new trades: cars stolen to order for Kaz Wrobel's garage and Leon Sobczak's boxcars, looked over and paid
    /// for or turned away; a driver hauled from his car who gets out on the side he can, runs, and shouts for the police;
    /// homes broken into, searched drawer by drawer, sometimes with their people in or coming home; what was taken sold
    /// to a careful pawnbroker or a fence who asks nothing; and at the Hotel Bohemia, what Madame's rules allow and what
    /// follows a man who breaks them. Each feeds what the police already do with witnesses, reports and their case files.
    /// </summary>
    public partial class Game
    {
        /// <summary>Something Danny can do that is a crime (or near one), as a target for E.</summary>
        public sealed class CrimeAct
        { public string What;   /* U009: a place, a berth or a person by name */
            public string Kind;
            public Rooms.Place Place;
            public FurnitureData Furniture;
            public int Index;
            public override bool Equals(object o) => o is CrimeAct c && c.Kind == Kind && c.Place == Place && c.Index == Index && c.What == What;
            public override int GetHashCode() => (Kind?.GetHashCode() ?? 0) ^ (Place?.GetHashCode() ?? 0) ^ Index * 31;
        }

        internal class Inspection
        {
            public ChopShop.Order Order;
            public Car Car;
            public Person Man;
            public Vector2 Door;
            public int Step;
            public float T;
            public string Wrong;
        }

        internal class Flight
        {
            public Person Who;
            public Car Car;
            public Vector2 Side;
            public float T;
            public bool Out, Said, Entered, Thrown;
            public string Line;
            public Vector2 From;
        }

        class Busy { public CrimeAct Act; public Vector2 At; public float T, Takes; }

        internal Inspection inspection;
        float throwOutAt = -1f;
        readonly HashSet<(Car, int)> inspected = new();
        internal readonly List<Flight> flights = new();
        Busy busy;
        Car lastDriven;
        float crimeDue, homecomingDue = -1f;
        Person homecomer;
        Rooms.Place homecomingAt;
        readonly System.Random crimeRng = new(1929);

        static readonly Dictionary<string, string> Looks = new()
        {
            ["cars/sedan"] = "a green sedan", ["cars/sedan_b"] = "a maroon sedan", ["cars/sedan_black"] = "a black sedan", ["cars/coupe"] = "a cream roadster", ["cars/coupe_b"] = "a green roadster",
            ["cars/taxi"] = "a yellow cab", ["cars/bakery_van"] = "Kowalski's bakery van", ["cars/van_plain"] = "a brown panel van", ["cars/dump_truck"] = "one of Brennan's dump trucks", ["cars/freight_truck"] = "one of Union Transit's trucks", ["cars/freight_truck_b"] = "a blue freight truck",
            ["cars/cabriolet"] = "a cream touring cabriolet", ["cars/cabriolet_b"] = "a green touring cabriolet"
        };

        /// <summary>How a car looks: the picture it is drawn with (the detailed sedans have their own).</summary>
        string LookOf(Car c)
        {
            int i = Parked.IndexOf(c);
            if (i >= 0 && i < data.cars.Length && DetailedSedan(data.cars[i]) is { } body) return body;
            return c.Type.paints[c.Paint % c.Type.paints.Length];
        }

        void MakeCrime()
        {
            // what a buyer could ask for: the cars parked about the city, and what drives its streets
            var counts = new Dictionary<(string, string), int>();
            foreach (var c in data.cars)
            {
                if (c.owner is "danny" or "lefty" || c.type == "police" || !vehicles.ContainsKey(c.type)) continue;
                var t = vehicles[c.type];
                string look = DetailedSedan(c) ?? t.paints[c.paint % t.paints.Length];
                counts[(c.type, look)] = counts.TryGetValue((c.type, look), out int n) ? n + 1 : 1;
            }
            foreach (var type in new[] { "sedan", "coupe", "taxi", "bakery_van" })
                foreach (var look in vehicles[type].paints) counts[(type, look)] = (counts.TryGetValue((type, look), out int n) ? n : 0) + 2;
            Conversations.Market = counts.Where(k => Looks.ContainsKey(k.Key.Item2)).Select(k => (k.Key.Item1, k.Key.Item2, Looks[k.Key.Item2], k.Value)).ToList();
            Talk.Did += CrimeEffects;
        }

        /// <summary>A night begins or a game is loaded: what was broken into tonight stays open; the cars taken apart stay gone.</summary>
        void BeginCrime()
        {
            foreach (var f in flights) { Life.Others.Remove(f.Who); f.Who.Destroy(); }
            flights.Clear();
            if (inspection != null) { Life.Others.Remove(inspection.Man); inspection.Man.Destroy(); inspection = null; }
            inspected.Clear();
            busy = null;
            throwOutAt = -1f;
            if (homecomer != null) { homecomer.Destroy(); homecomer = null; }
            homecomingDue = -1f;
            lastDriven = null;
            foreach (int i in Rackets.Chop.Gone) if (i < Parked.Count && i < data.cars.Length) Parked[i].Active = false;
            foreach (var b in Rackets.Burglary.Homes.Values)
                if (b.Night == Rackets.Night && Rooms.PlaceOf(b.Place) is { } pl) pl.Forced = true;
        }

        // ------------------------------------------------------------------ what the talk did

        void CrimeEffects(string who, Page page)
        {
            foreach (var e in page.Effects)
            {
                string[] v = e.Value.Split(':');
                switch (e.Key)
                {
                    case "chop":
                        var o = Rackets.Chop.Orders.FirstOrDefault(x => "ordered:" + x.Id == e.Value);
                        if (o != null) hud.Notice($"Wanted: {o.Words}. Deliver to {(o.Garage == "market" ? "the Market Street Garage" : "the North Branch Freight shed")}.");
                        break;
                    case "sold":
                        sounds.Play("places/register", -8f);
                        hud.Notice(v[0] == "1" ? $"Sold, for {Rackets.Dollars(int.Parse(v[1]))}." : $"Sold {v[0]} things for {Rackets.Dollars(int.Parse(v[1]))}.");
                        // a hard job's goods, sold through Kaz's man: the back rooms hear who did it
                        if (who == "stosh") foreach (var b in Rackets.Burglary.Homes.Values.Where(b => b.Night >= Rackets.Night - 2 && !b.Seen && b.Taken >= 1500)) { b.Seen = true; Rackets.Name.Did("hard_burglary", true, Rackets.Night, "the " + b.Name + " job, word got round"); }
                        break;
                    case "bohemia": Bohemia(v); break;
                }
            }
        }

        internal void Bohemia(string[] v)
        {
            var h = Rackets.House;
            switch (v[0])
            {
                case "settled": sounds.Play("places/register", -14f); break;
                case "refund":
                    if (h.SettledNight == Rackets.Night && h.Settled == v[1] && h.SettledPaid > 0)
                    {
                        Rackets.Money += h.SettledPaid;
                        h.Spent -= h.SettledPaid;
                        hud.Notice($"Madame gives you back your {Rackets.Dollars(h.SettledPaid)} without a word.");
                    }
                    h.Settled = "";
                    h.SettledPaid = 0;
                    break;
                case "visit":
                    string her = v[1] == "lottie" ? "Lottie" : "Mae";
                    PassMinutes(50f);
                    hud.BlackCard($"Upstairs, with {her}.\n\n{Clock.Text}", 4f);
                    break;
                case "leaned":
                    int level = int.Parse(v[2]), cents = int.Parse(v[3]);
                    var at = StreetDoorOf("bohemia") ?? Player.Pos;
                    if (cents > 0) hud.Notice($"{Rackets.Dollars(cents)}. Everybody in the room saw you take it.");
                    Rackets.Intel.Observe("bohemia", "the Hotel Bohemia", whole.At(at).name, "a man leaning on Madame Lavigne's girls for money", .3f * level, true, Rackets.Night);
                    if (level >= 2) Police.Report(at, whole.At(at).id, 40f, "a man shaking down the girls at the Bohemia", .4f);   // Madame has friends at the precinct
                    if (level >= 2) throwOutAt = Time.unscaledTime + 3.5f;
                    break;
                case "thrown_out": throwOutAt = Time.unscaledTime + 4f; break;
            }
        }

        /// <summary>Gus walks Danny to the street door and stands in it.</summary>
        void ThrownOut()
        {
            if (StreetDoorOf("bohemia") is not { } door) return;
            var pl = Rooms.PlaceOf("bohemia");
            Vector2 outside = door;
            if (pl != null) foreach (var d in pl.Plan.doors) if (!d.inner) { outside = Room.Outside(pl.Plan, d, 26f); break; }
            Player.Danny.Place(outside, 0);
            Rooms.Follow(outside, true, true);
            sounds.Play("places/door", -2f);
            hud.Notice("Gus walks you to the door by the back of your coat, and shuts it on you.");
        }

        /// <summary>Time passes all at once (upstairs at the Bohemia): the night goes on without Danny.</summary>
        void PassMinutes(float minutes)
        {
            PassTime(minutes);
        }

        // ------------------------------------------------------------------ every step

        void TickCrime(float dt, bool playing)
        {
            if (Rackets == null || Mode is Modes.Title or Modes.Opening) return;
            Jacking(dt);
            Inspect(dt);
            if (throwOutAt > 0 && Time.unscaledTime > throwOutAt) { throwOutAt = -1f; Talk.End(); ThrownOut(); }
            Working(dt);
            Homecoming(dt);
            if (!playing) return;
            if (Player.Car != null && Player.Car.Owner != "danny") lastDriven = Player.Car;
            if ((crimeDue -= dt) > 0) return;
            crimeDue = .5f;
            Deliveries();
            foreach (var o in Rackets.Chop.Orders.ToList()) if (o.Expires < Rackets.Night) Rackets.Chop.Close(o, "lapsed", Rackets.Night);
        }

        void DrawCrime()
        {
            foreach (var f in flights) f.Who.Draw(city, View, light);
            inspection?.Man.Draw(city, View, light);
            homecomer?.Draw(city, View, light);
        }

        /// <summary>The journal's word on Danny's other trades: his name in the street, cars wanted, what is in his pockets, the Bohemia.</summary>
        List<string> StreetLines()
        {
            var r = Rackets;
            var lines = new List<string> { "THE STREET", "  " + r.Name.Standing() };
            foreach (var o in r.Chop.Orders.Where(o => o.Open))
                lines.Add($"  Wanted by {(o.Buyer == "kaz" ? "Kaz" : "Leon")}: {o.Words}, to {(o.Garage == "market" ? "the Market Street Garage" : "the freight shed")} by night {o.Expires}. {Rackets.Dollars(o.Pay)}.");
            if (r.Chop.Delivered > 0 || r.Chop.Rejected > 0) lines.Add($"  Cars delivered: {r.Chop.Delivered} ({Rackets.Dollars(r.Chop.Paid)}); turned away: {r.Chop.Rejected}.");
            lines.AddRange(LivingLines());   // U015
            if (r.Goods.Carried.Count > 0)
                lines.Add("  In your pockets: " + string.Join("; ", r.Goods.Carried.Select(i => i.Name + (i.Hot ? " (on the police list)" : ""))) + ".");
            if (r.Burglary.Done > 0) lines.Add($"  Homes broken into: {r.Burglary.Done}; reported: {r.Burglary.Caught}.");
            var h = r.House;
            if (!h.Welcome(r.Night)) lines.Add($"  Madame Lavigne's doorman won't let you in until night {h.HouseBarred + 1}.");
            else if (!h.Upstairs(r.Night)) lines.Add($"  The Bohemia serves you a drink, and nothing more, until night {h.UpstairsBarred + 1}.");
            // U008: what the city's crews have been at, and what is still waiting for them, and how long
            var w = CityWorks;
            if (w != null)
            {
                double now = NowAbs;
                int seen = w.Done.Count(j => now - j.Closed < 24 * 60);
                if (seen > 0) lines.Add($"  The city's crews have seen to {seen} thing{(seen == 1 ? "" : "s")} in the streets since this time yesterday.");
                foreach (var j in w.Jobs.Where(j => j.Service != Works.Fire).OrderBy(j => j.Found).Take(3))
                {
                    double ago = now - j.Found;
                    string since = ago < 60 ? "less than an hour" : ago < 120 ? "over an hour" : $"{(int)(ago / 60)} hours now";
                    lines.Add($"  Still waiting for the city: {j.Words()}{(string.IsNullOrEmpty(j.Place) ? "" : " at " + j.Place)} ({since}).");
                }
            }
            return lines;
        }

        // ------------------------------------------------------------------ the chop shops

        /// <summary>The street in front of a buyer's door, where a car is left to be looked over.</summary>
        internal Vector2? Yard(string garage)
        {
            var pl = Rooms.PlaceOf(garage == "market" ? "market/26" : "freight_shed");
            if (pl == null) return null;
            foreach (var d in pl.Plan.doors) if (!d.inner) return Room.Outside(pl.Plan, d, 70f);
            return null;
        }

        string GaragePlace(string garage) => garage == "market" ? "market/26" : "freight_shed";

        /// <summary>A car left standing at a buyer's door with its engine running, Danny out of it and near: a man comes out to look.</summary>
        void Deliveries()
        {
            if (inspection != null || lastDriven == null || Player.Car != null || Gone(lastDriven)) return;
            var c = lastDriven;
            if (c.Speed > 8f || (c.Pos - Player.Pos).magnitude > 220f) return;
            foreach (var garage in new[] { "market", "freight" })
            {
                if (Yard(garage) is not { } yard || (c.Pos - yard).magnitude > 130f) continue;
                var o = Rackets.Chop.Orders.FirstOrDefault(x => x.Garage == garage && x.Open);
                if (o == null) { if (inspected.Add((c, -1))) hud.Notice(garage == "market" ? "Nobody at the garage is expecting a car tonight. Talk to Kaz first." : "Nobody at the shed is expecting a car. Leon decides what goes in the boxcars."); return; }
                if (!inspected.Add((c, o.Id))) return;
                var door = StreetDoorOf(GaragePlace(garage)) ?? yard;
                int seed = 9900 + o.Id;
                var man = new Person(worksParent, "chop", "characters/worker", Appearances.Pick("characters/worker", null, seed), seed) { Active = true };
                man.Place(door + (yard - door).normalized * 12f, MapMath.Angle(yard - door));
                Life.Others.Add(man);
                inspection = new Inspection { Order = o, Car = c, Man = man, Door = door };
                return;
            }
        }

        void Inspect(float dt)
        {
            var i = inspection;
            if (i == null) return;
            i.T += dt;
            var man = i.Man;
            var c = i.Car;
            man.Tick(dt);
            bool gone = Gone(c) || Player.Car == c;
            if (gone && i.Step < 3) { i.Step = 4; Say(man, "Changed your mind? Suit yourself."); }
            Vector2 f = gone ? Vector2.right : MapMath.FromAngle(c.Heading), side = RoadGraph.Right(f) * -1f;
            switch (i.Step)
            {
                case 0:   // out to the car's side
                    // a car left hard against the door: he looks it over from where he can get to
                    if (Toward(man, c.Pos + side * (c.Type.size.y * .5f + 14f)) || i.T > 6f) { i.Step = 1; i.T = 0; }
                    break;
                case 1:   // round the front, looking it over
                    man.AimPoint = c.Pos;
                    if (Toward(man, c.Pos + f * (c.Type.size.x * .5f + 14f)) || i.T > 6f) { i.Step = 2; i.T = 0; man.Move = Vector2.zero; man.Act("work", 2.5f); }
                    break;
                case 2:   // the verdict
                    man.AimPoint = c.Pos;
                    if (i.T < 2.5f) break;
                    var damage = c.Damage.Save() ?? new float[4];   // an unmarked car has no record of damage
                    i.Wrong = c.Type.id == "police" ? "police" : c.Owner is "danny" or "lefty" ? "known" : ChopShop.Wrong(i.Order, c.Type.id, LookOf(c), damage, c.Damage.Stage);
                    if (i.Wrong == null) Accept(i, damage);
                    else Reject(i);
                    i.Step = i.Wrong == null ? 3 : 4;
                    i.T = 0;
                    break;
                case 3:   // in it goes, and the big door comes down
                    if (i.T < 1.2f) { Toward(man, c.Pos + side * (c.Type.size.y * .5f + 6f)); break; }
                    if (man.Active) { man.Active = false; sounds.PlayAt("places/door_heavy", c.Pos, -4f, 1f, 900f); }
                    if (i.T < 2.2f) break;
                    if (Player.Car == c) Player.StepOut(c.Pos + side * (c.Type.size.y * .5f + 16f), MapMath.Angle(side));   // paid for: it is theirs now
                    Swallow(c);
                    Done();
                    break;
                case 4:   // back inside
                    if (Toward(man, i.Door) || i.T > 8f) Done();
                    break;
            }

            void Done()
            {
                Life.Others.Remove(man);
                man.Destroy();
                inspection = null;
            }
        }

        static bool Toward(Person p, Vector2 to)
        {
            Vector2 d = to - p.Pos;
            if (d.magnitude < 6f) { p.Move = Vector2.zero; return true; }
            p.Move = d.normalized;
            p.AimPoint = to;
            p.Running = false;
            return false;
        }

        void Say(Person who, string text) => hud.Say(who, text);

        void Accept(Inspection i, float[] damage)
        {
            var o = i.Order;
            var chop = Rackets.Chop;
            int pay = ChopShop.Price(o, damage);
            Rackets.Money += pay;
            chop.Delivered++;
            chop.Paid += pay;
            chop.Close(o, "delivered", Rackets.Night);
            Say(i.Man, damage.Max() < .1f ? "That's the one. Nice work." : "That's the one. Somebody's been leaning on that fender - it comes off your end.");
            sounds.Play("places/register", -8f);
            hud.Notice($"{Rackets.Dollars(pay)}, counted into your hand." + (pay < o.Pay ? $" ({Rackets.Dollars(o.Pay - pay)} off for the damage.)" : ""));
            Rackets.Name.Did("chop", true, Rackets.Night);
            // the police only know what they know: a car reported stolen, or seen at a crime, going in at this door
            string desc = Incidents.CarName(i.Car);
            int parked = Parked.IndexOf(i.Car);
            bool known = Rackets.Intel.Flagged(desc) || (parked >= 0 && parked < data.cars.Length && Rackets.Thefts.IsStolen(parked) && Rackets.Thefts.Witnessed > 0) || jacked.Contains(i.Car);
            bool watched = Police.Officers.Any(p => Police.Sees(p, i.Car.Pos));
            if (known || watched)
            {
                chop.Noticed[o.Garage] = (chop.Noticed.TryGetValue(o.Garage, out int n) ? n : 0) + 1;
                var pl = Rooms.PlaceOf(GaragePlace(o.Garage));
                Rackets.Intel.Observe(GaragePlace(o.Garage), pl?.Plan.name ?? "a garage", whole.At(i.Car.Pos).name, $"a stolen car ({desc}) going in at the door", watched ? .9f : .4f, watched, Rackets.Night);
                if (chop.Noticed[o.Garage] >= 3) chop.NextNight[o.Buyer + ":cool"] = Rackets.Night + 5;
            }
        }

        void Reject(Inspection i)
        {
            Rackets.Chop.Rejected++;
            string line = i.Wrong switch
            {
                "police" => "A squad car? Are you out of your mind? Get it away from my door!",
                "known" => "Everybody in the city knows whose car that is. No.",
                "type" => i.Order.Buyer == "kaz" ? "That's not what Kaz asked for. Read the menu again." : "Leon said what he wanted. That isn't it.",
                "paint" => "Right car, wrong colour. They want it the way they said.",
                "wreck" => "We take cars here, not scrap.",
                "dented" => "Clean, he said. Look at this fender. No.",
                _ => "No."
            };
            Say(i.Man, line);
            if (i.Wrong == "police") Rackets.Chop.Noticed[i.Order.Garage] = (Rackets.Chop.Noticed.TryGetValue(i.Order.Garage, out int n) ? n : 0) + 1;
        }

        /// <summary>The car is the garage's: off the streets for good.</summary>
        void Swallow(Car c)
        {
            int parked = Parked.IndexOf(c);
            if (parked >= 0 && parked < data.cars.Length)
            {
                c.Active = false;
                if (!Rackets.Chop.Gone.Contains(parked)) Rackets.Chop.Gone.Add(parked);
            }
            else
            {
                jacked.Remove(c);
                Parked.Remove(c);
                Life.Extra.Remove(c);
                Life.Wrecks.Remove(c);
                Life.Flow.Changed = true;
                c.Active = false;
                c.Destroy();
            }
            lastHad.Remove(c);
            if (lastDriven == c) lastDriven = null;
        }

        // ------------------------------------------------------------------ the driver who gets out

        /// <summary>
        /// Danny has pulled a car's door open. U012: the door on his side if it is clear, else the other; he steps to it, hauls
        /// the driver out by the collar and throws him down backwards: the man falls, rolls over once, gets up and runs.
        /// </summary>
        void Jacked(Car car)
        {
            Vector2 f = MapMath.FromAngle(car.Heading), left = -RoadGraph.Right(f);
            float half = car.Type.size.y * .5f;
            Vector2 Door(Vector2 side) => car.Pos + side * (half + 11f) + f * (car.Type.size.x * .12f);
            bool Clear(Vector2 at) => !Blocked(at, car) && !Blocked(at + (at - car.Pos).normalized * 30f, car);
            Vector2 near = Vector2.Dot(Player.Danny.Pos - car.Pos, left) >= 0 ? left : -left;
            Vector2 sideOut = Clear(Door(near)) ? near : Clear(Door(-near)) ? -near : near;
            string type = car.Type.id;
            string look = type is "bakery_van" or "dump_truck" or "freight_truck" ? "characters/worker" : (crimeRng.Next(4) == 0 ? "characters/lady" : "characters/patron_man");
            int seed = 9500 + crimeRng.Next(1000);
            var who = new Person(worksParent, "jacked", look, Appearances.Pick(look, null, seed), seed) { Active = false, OnPavement = false };
            string line = type switch
            {
                "taxi" => "Hey! That's my cab! Police!",
                "bakery_van" => "The bread! You can't take the bread! Police!",
                "freight_truck" => "The load! They'll dock me for the load! Police!",
                "dump_truck" => "Brennan'll kill me! Police! Somebody!",
                _ => crimeRng.Next(2) == 0 ? "Help! He took my car! Police!" : "Thief! Stop him, somebody!"
            };
            var flight = new Flight { Who = who, Car = car, Side = sideOut, Line = line, From = Player.Danny.Pos };
            flights.Add(flight);
            who.Place(car.Pos + sideOut * 2f, MapMath.Angle(sideOut));
        }

        bool Blocked(Vector2 at, Car except)
        {
            var hits = Physics2D.OverlapCircleAll(Map.ToUnity(at), 8f * Map.Unit, PhysicsLayers.WorldMask | PhysicsLayers.CarsMask);
            foreach (var h in hits) if (except.Root == null || h.gameObject != except.Root && !h.transform.IsChildOf(except.Root.transform)) return true;
            return false;
        }

        /// <summary>
        /// U012, the carjacking as it is seen: 0 to .4 s Danny steps to the door; .4 the door opens and the driver is in it;
        /// .4 to .65 he is hauled out toward Danny; .65 to 1.7 he goes over backwards and rolls; then he lies a moment, gets up
        /// and runs. Danny gets in once the man is down and clear of the door.
        /// </summary>
        void Jacking(float dt)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                var p = f.Who;
                f.T += dt;
                var car = f.Car;
                Vector2 fwd = MapMath.FromAngle(car.Heading);
                Vector2 door = car.Pos + f.Side * (car.Type.size.y * .5f + 4f) + fwd * (car.Type.size.x * .12f);
                Vector2 grip = door + f.Side * 18f + fwd * 12f;   // where Danny stands to pull: beside the door, by its hinge
                if (f.T < .4f && !Gone(car) && Player.OnFoot)
                {
                    // Danny steps to the door
                    var d = Player.Danny;
                    Vector2 to = grip - d.Pos;
                    if (to.magnitude > 1.5f) d.Place(d.Pos + Vector2.ClampMagnitude(to, 260f * dt), MapMath.Angle(door - d.Pos));
                }
                if (!f.Out && f.T >= .4f)
                {
                    f.Out = true;
                    p.Place(door, MapMath.Angle(f.Side));
                    p.Active = true;
                    p.Solid = false;
                    p.AimPoint = Player.Danny.Pos;
                    p.Act("flinch", .4f);
                    Life.Others.Add(p);
                    sounds.PlayAt("vehicles/door", door, -4f, 1.05f, 800f);
                    if (Player.OnFoot) Player.Danny.AimPoint = door;
                }
                if (!f.Out) continue;
                if (!f.Thrown && f.T < .65f)
                {
                    // hauled out by the collar: toward Danny and clear of the door
                    Vector2 pull = door + f.Side * 14f * ((f.T - .4f) / .25f);
                    p.Place(pull, MapMath.Angle(car.Pos - pull));
                }
                else if (!f.Thrown)
                {
                    // thrown down: backwards, away from the car and from Danny, and rolled over once
                    f.Thrown = true;
                    p.Solid = true;
                    Vector2 away = (f.Side * 1.4f + (p.Pos - Player.Danny.Pos).normalized * .6f - fwd * .3f).normalized;
                    p.Tumble(away, 38f, 1.05f);
                }
                if (!f.Entered && f.T >= 1.15f && !Gone(car) && Player.OnFoot)
                {
                    // the man is down and clear: Danny gets in (back to the door first, if the scuffle took him from it)
                    float reach = car.Type.size.x * .5f + 40f;
                    if ((Player.Danny.Pos - car.Pos).magnitude < reach || f.T > 2.6f) { f.Entered = true; Player.Enter(car); }
                    else
                    {
                        var d = Player.Danny;
                        Vector2 to = grip - d.Pos;
                        d.Place(d.Pos + Vector2.ClampMagnitude(to, 200f * dt), MapMath.Angle(door - d.Pos));
                    }
                }
                bool up = f.Thrown && !p.Tumbling && p.Knocked <= 0;
                if (up)
                {
                    // on his feet again: clear of the car first, then away from Danny, the way the pavement lets him
                    Vector2 from = Player.Pos, away = p.Pos - from;
                    if (away.sqrMagnitude < 1f) away = f.Side;
                    Vector2 go = (away.normalized + f.Side * .4f).normalized;
                    p.Move = go;
                    p.Running = true;
                    p.AimPoint = p.Pos + go * 40f;
                }
                else p.Move = Vector2.zero;
                if (f.Thrown) p.Tick(dt);
                if (!f.Said && up)
                {
                    f.Said = true;
                    hud.Say(p, f.Line);
                    Police.Shout(p.Pos);
                    foreach (var w in Life.Everyone())
                        if (w.Body.Active && !w.Body.Down && (w.Body.Pos - p.Pos).magnitude < 320f) { w.Body.Glance(p.Pos, 3f); if (w.Body.Seed() % 3 == 0) w.Brain.PauseFor(p.Pos, 2.5f); }
                }
                bool far = !Map.Grow(View.View, 80f).Contains(p.Pos) && f.T > 4f;
                if (f.T > 16f || far || p.Down)
                {
                    // U012: dead, he is the city's record's now (Bodies); his figure can go
                    Life.Others.Remove(p);
                    p.Destroy();
                    flights.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------------ homes

        static bool Home(Rooms.Place p) => p?.Record != null && p.Record.template == "flat" && p.Record.kind is "flats" or "townhouse" or "flat";
        static bool Wealthy(Rooms.Place p) => p.Record.kind == "townhouse" || p.Record.District?.id == "terrace";

        string HomeName(Rooms.Place p) => p.Plan.name is { Length: > 0 } n ? n : (p.Record.kind == "townhouse" ? "a house on " : "a flat on ") + city.PlaceName(p.Record.entrance);

        Rooms.Place PlaceOfDoor(DoorData d)
        {
            if (d == null) return null;
            foreach (var p in Rooms.Places) if (p.Plan.doors.Contains(d)) return p;
            return null;
        }

        /// <summary>A room put together: if the family is out tonight, nobody is in it.</summary>
        void Household(Room r)
        {
            if (Rackets == null) return;
            var pl = Rooms.PlaceOf(r.Record?.id ?? r.Data.id);
            if (!Home(pl)) return;
            bool out_ = Burglaries.Out(pl.Record.id, Rackets.Night, Clock.Hour) || Rackets.Burglary.Fresh(pl.Record.id, Rackets.Night) && Rackets.Burglary.Of(pl.Record.id).Night < Rackets.Night;
            if (out_) foreach (var p in r.People.Values) if (p.Id.StartsWith("occ/")) p.Active = false;
        }

        /// <summary>Outside a locked home's door: Danny may force it.</summary>
        void ForceTarget(Rooms.Door door, Vector2 me)
        {
            if (door.Room != null || door.Data == null) return;
            var pl = PlaceOfDoor(door.Data);
            if (!Home(pl) || pl.Open || pl.Shut || pl.Forced || pl.Boarded != null) return;
            Vector2 at = Room.Outside(pl.Plan, door.Data, 8f);
            targets.Add(new Target { Kind = TargetKind.Crime, What = new CrimeAct { Kind = "force", Place = pl }, At = at, InReach = true, Score = .5f + (at - me).magnitude / 24f, Prompt = Rackets.Burglary.Fresh(pl.Record.id, Rackets.Night) ? "Force the door (new lock)" : "Force the door" });
        }

        /// <summary>Inside a home he broke into: the furniture that might have something in it.</summary>
        void LootTargets(Room room, Vector2 me)
        {
            var pl = Rooms.PlaceOf(room.Record?.id ?? "");
            if (!Home(pl) || !pl.Forced) return;
            var b = Rackets.Burglary.Of(pl.Record.id);
            for (int i = 0; i < room.Data.furniture.Length; i++)
            {
                var f = room.Data.furniture[i];
                string k = KindOf(f);
                if (k is not ("wardrobe" or "dresser" or "chest" or "flat_table" or "desk" or "sideboard" or "bed" or "radio" or "table")) continue;
                string key = f.kind + "#" + i;
                if (b != null && b.Searched.Contains(key)) continue;
                float d = (f.pos - me).magnitude;
                if (d > 40f + Around || Walled(room, me, f.pos)) continue;
                Add(TargetKind.Crime, new CrimeAct { Kind = "search", Place = pl, Furniture = f, Index = i }, f.pos, d, 40f, .15f, k switch
                {
                    "wardrobe" => "Go through the wardrobe", "bed" => "Look under the mattress", "radio" => "Take the radio", "dresser" or "chest" => "Go through the drawers",
                    _ => "Go through the table drawer"
                });
            }
        }

        bool Crime(CrimeAct a)
        {
            if (a.Kind is "epitaph" or "mourner") return Graves(a);   // U008: Greenlawn
            if (a.Kind.StartsWith("u9_")) return HarborAct(a);   // U009
            if (busy != null) return true;
            switch (a.Kind)
            {
                case "force":
                    busy = new Busy { Act = a, At = Player.Danny.Pos, Takes = Rackets.Burglary.Fresh(a.Place.Record.id, Rackets.Night) ? 6f : 3.5f };
                    sounds.PlayAt("crime/pry", Player.Pos, -2f, 1f, 700f);
                    hud.Notice("You work the jemmy in by the lock and lean on it...");
                    Noise(Player.Pos, 260f, "a door being forced", a.Place);
                    return true;
                case "search":
                    busy = new Busy { Act = a, At = Player.Danny.Pos, Takes = KindOf(a.Furniture) == "radio" ? 1f : 2.2f };
                    sounds.PlayAt("crime/drawer", Player.Pos, -6f, .95f + (float)crimeRng.NextDouble() * .1f, 500f);
                    return true;
            }
            return false;
        }

        /// <summary>A job takes a moment, Danny standing to it; he can walk away from it.</summary>
        void Working(float dt)
        {
            if (busy == null) return;
            if ((Player.Danny.Pos - busy.At).magnitude > 18f || Player.Car != null || Player.Danny.Down) { busy = null; return; }
            if ((busy.T += dt) < busy.Takes) return;
            var a = busy.Act;
            busy = null;
            if (HarborDone(a)) return;   // U009
            if (a.Kind == "force") Forced(a.Place);
            else Searched(a);
        }

        void Forced(Rooms.Place pl)
        {
            var rec = pl.Record;
            bool home = PeopleIn(pl);
            pl.Forced = true;
            pl.Open = true;
            var b = Rackets.Burglary.Start(rec.id, HomeName(pl), whole.At(Player.Pos).name, Rackets.Night, home);
            sounds.PlayAt("crime/pry", Player.Pos, 0f, 1f, 900f);
            hud.Notice(home ? "The frame gives with a crack. A light comes on inside." : "The frame gives with a crack. Dark inside, and quiet.");
            if (!home && crimeRng.NextDouble() < .45) { homecomingDue = 35f + (float)crimeRng.NextDouble() * 70f; homecomingAt = pl; }
        }

        /// <summary>Somebody is home in that flat tonight (its people are there).</summary>
        bool PeopleIn(Rooms.Place pl) => pl.Room != null ? pl.Room.People.Values.Any(p => p.Id.StartsWith("occ/") && p.Active && !p.Down) : !Burglaries.Out(pl.Record.id, Rackets.Night, Clock.Hour);

        void Searched(CrimeAct a)
        {
            var pl = a.Place;
            var b = Rackets.Burglary.Start(pl.Record.id, HomeName(pl), whole.At(Player.Pos).name, Rackets.Night, false);
            string key = a.Furniture.kind + "#" + a.Index;
            if (b.Searched.Contains(key)) return;
            b.Searched.Add(key);
            var found = Burglaries.Find(pl.Record.id, a.Furniture.kind, a.Index, Wealthy(pl), pl.Record.seed);
            if (found is not { } f) { hud.Notice(KindOf(a.Furniture) == "bed" ? "Nothing under the mattress but the springs." : "Nothing worth carrying."); return; }
            if (f.kind == "cash") { Rackets.Money += f.cents; b.Taken += f.cents; hud.Notice($"You pocket {f.name}."); }
            else
            {
                var item = Rackets.Goods.Add(f.name, f.kind, f.cents, pl.Record.id, pl.Plan.name, Rackets.Night);
                if (item == null) { hud.Notice("Your pockets are full. You leave it."); b.Searched.Remove(key); return; }
                item.Hot = b.Reported;
                b.Taken += f.cents;
                hud.Notice($"You take {f.name}.");
            }
            // a resident at home sees all of this
            if (pl.Room != null && pl.Room.People.Values.FirstOrDefault(p => p.Id.StartsWith("occ/") && p.Active && !p.Down) is { } resident && !b.Reported)
            {
                hud.Say(resident, crimeRng.Next(2) == 0 ? "Get out! Help! Police!" : "Take it and go - please, just go!");
                Reported(b, Player.Pos, resident.Pos, .9f);
            }
        }

        /// <summary>The noise of it: those who hear and can see go for the police; the rest look.</summary>
        void Noise(Vector2 at, float reach, string what, Rooms.Place pl)
        {
            foreach (var w in Life.Everyone())
            {
                var body = w.Body;
                if (!body.Active || body.Down || (body.Pos - at).magnitude > reach || !Police.Clear(body.Pos, at)) continue;
                body.Glance(at, 4f);
                if (w.Brain.Alarmed) continue;
                hud.Say(body, "Hey! What're you doing to that door?");
                var b = Rackets.Burglary.Start(pl.Record.id, HomeName(pl), whole.At(at).name, Rackets.Night, false);
                Reported(b, at, body.Pos, .6f);
                w.Brain.Scare(body.Pos, at, 200f, 2f, 3f);
                break;
            }
            foreach (var o in Police.Officers)
                if (Police.Sees(o, at)) { o.Brain.WitnessTheft(at); Police.Report(at, whole.At(at).id, 0f, "a break-in", 1f); break; }
        }

        /// <summary>Somebody saw: the break-in is reported, its goods are on the police list, and they have a description.</summary>
        void Reported(Burglaries.Break b, Vector2 at, Vector2 witness, float heat)
        {
            if (!b.Reported)
            {
                b.Reported = true;
                Police.Report(at, whole.At(at).id, 15f, "a break-in", heat);
                Rackets.Intel.Described(.08f);
                Rackets.Burglary.Caught++;
            }
            if (!b.Seen)
            {
                b.Seen = true;
                bool hard = b.Occupied || Wealthy(Rooms.PlaceOf(b.Place) ?? homecomingAt);
                Rackets.Name.Did(b.Taken < 300 && !hard ? "petty" : hard ? "hard_burglary" : "burglary", true, Rackets.Night, "the " + b.Name + " break-in");
            }
            foreach (var i in Rackets.Goods.Carried) if (i.From == b.Place) i.Hot = true;
        }

        /// <summary>A family out for the evening comes home while Danny is in their flat.</summary>
        void Homecoming(float dt)
        {
            if (homecomer != null)
            {
                homecomer.Tick(dt);
                if (Rooms.Current == null || homecomingAt == null || Rooms.Current != homecomingAt.Room) { homecomer.Destroy(); homecomer = null; }
                return;
            }
            if (homecomingDue < 0 || homecomingAt?.Room == null) return;
            if (Rooms.Current != homecomingAt.Room) { if ((homecomingDue -= dt * .2f) < 0) homecomingDue = -1f; return; }
            if ((homecomingDue -= dt) > 0) return;
            homecomingDue = -1f;
            var room = homecomingAt.Room;
            var door = room.Data.doors.FirstOrDefault(d => !d.inner);
            if (door == null) return;
            Vector2 at = room.InsideOf(door, 10f);
            int seed = homecomingAt.Record.seed;
            homecomer = new Person(worksParent, "homecomer", "characters/patron_man", Appearances.Pick("characters/patron_man", null, seed), seed) { Active = true };
            homecomer.Place(at, MapMath.Angle(-door.side));
            homecomer.AimPoint = Player.Danny.Pos;
            homecomer.Act("flinch", 1f);
            sounds.PlayAt("places/door", at, -2f, 1f, 600f);
            hud.Say(homecomer, "Who's there? Martha, stay back - THIEF! POLICE!");
            var b = Rackets.Burglary.Start(homecomingAt.Record.id, HomeName(homecomingAt), whole.At(at).name, Rackets.Night, false);
            Reported(b, at, at, .8f);
            homecomer.Move = door.side;
            homecomer.Running = true;
        }
    }
}
