using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: Danny's car and Doyle's Garage. A call sends a man with his tools, who mends it where it stands, or Doyle's
    /// tow truck, which takes it in; both are crews of the city's works like any other, so they drive there, can be watched at
    /// it, and go on by the clock out of sight. The car itself is the one Danny has always had: while it is in the shop it is
    /// out of the street, and it comes back to Doyle's kerb when nobody is looking. What he cannot pay goes on the tab.
    /// </summary>
    public partial class Game
    {
        internal Garage Doyle => Rackets.Garage;
        internal Car MyCar => Parked.Find(c => c.Owner == "danny");
        const string DoylePlace = "riverside/34";
        Vector2 DoyleDoor { get { var p = Rooms.PlaceOf(DoylePlace).Plan; return Room.Outside(p, p.doors[0], 22f); } }
        float shopDue;

        void MakeGarage()
        {
            Talk.Context += x => { x.Car = CarCaseNow(); Rings(x); };
            Talk.Did += (who, page) => { if (page.Effects.TryGetValue("garage", out var what)) GarageDoes(what); PhoneDoes(page); };
            Player.Entered += c => { if (c == MyCar && Doyle.Stage == "ready") Fetched(); };
            streetWorks.Did += GarageSees;
        }

        void BeginGarage() { shopDue = 0; handed = null; }

        /// <summary>A night begins or a save is loaded: the car is where the bargain says it is.</summary>
        void RestoreGarage()
        {
            var c = MyCar;
            if (c == null) return;
            if (Doyle.Stage == "called")
            {
                var j = CityWorks.Get(Doyle.Job);
                if (j == null) { Doyle.Stage = ""; return; }
                streetWorks.Cars[j.Id] = c;
            }
            // saved with it on the hook: it got there
            if (Doyle.Stage == "towing") ToShop(c, false);
            else if (Doyle.Stage == "shop") { c.Place(Kerb(c) ?? DoyleDoor, 0); c.Active = false; }
        }

        CarCase CarCaseNow()
        {
            var c = MyCar;
            var k = new CarCase { Stage = Doyle.Stage, Ready = GameClock.TextOf((float)((Doyle.Ready - 1) % 1440 + 1)) };
            if (c == null) return k;
            var d = c.Damage;
            int work = Doyle.Price(Garage.Work(d.Amount, d.Level, d.EngineDead), Rackets.Night);
            k.Where = city.PlaceName(c.Pos);
            k.Ails = Garage.Ails(d.Level, d.Amount, d.EngineDead);
            k.Hurt = d.Any;
            k.Dead = d.EngineDead;
            k.Driving = Player.Car == c;
            k.Near = (c.Pos - DoyleDoor).magnitude < 650f;
            k.Mend = work + Garage.Call(Clock.Hour);
            k.Tow = work + Garage.TowFee;
            k.Wait = work;
            k.Minutes = Mathf.RoundToInt(Garage.InShop(work, false) / 5f) * 5;
            return k;
        }

        void GarageDoes(string what)
        {
            switch (what)
            {
                case "mend": CallMechanic(); break;
                case "tow": CallTow(); break;
                case "off": CallOff(); break;
                case "wait": WaitForIt(); break;
            }
        }

        /// <summary>A man sent out to the car. False if there is nothing to send him to.</summary>
        internal bool CallMechanic() => Order("service", Works.Mechanic, Doyle.Price(Garage.Work(MyCar.Damage.Amount, MyCar.Damage.Level, false), Rackets.Night) + Garage.Call(Clock.Hour));
        internal bool CallTow() => Order("recover", Works.Recover, Doyle.Price(Garage.Work(MyCar.Damage.Amount, MyCar.Damage.Level, MyCar.Damage.EngineDead), Rackets.Night) + Garage.TowFee);

        bool Order(string kind, string service, int bill)
        {
            var c = MyCar;
            if (c == null || !c.Active || Doyle.Stage != "") return false;
            var j = CityWorks.Report(kind, c.Pos, whole.At(c.Pos).name, NowAbs, 1f, 2, service);
            j.Vehicle = c.Type.id; j.Paint = c.Paint; j.Heading = c.Heading; j.Owner = c.Owner; j.Danny = true; j.Damage = c.Damage.Save(); j.Place = city.PlaceName(c.Pos);
            j.Minutes = kind == "service" ? Garage.InStreet(Garage.Work(c.Damage.Amount, c.Damage.Level, false)) : 0;
            streetWorks.Cars[j.Id] = c;
            if (StreetWorks.Burning(c)) { if (FireFor(c)) j.After = CityWorks.Jobs.Find(f => f.Service == Works.Fire && streetWorks.Cars.TryGetValue(f.Id, out var b) && b == c)?.Id ?? 0; else Burning(c, j, 2f); }
            Doyle.Job = j.Id;
            Doyle.Bill = bill;
            Doyle.Stage = "called";
            return true;
        }

        void CallOff()
        {
            if (Doyle.Stage != "called") return;
            if (CityWorks.Get(Doyle.Job) is { } j) { streetWorks.Cars.Remove(j.Id); CityWorks.Close(j, NowAbs, "called off"); }
            Doyle.Stage = "";
            Doyle.Job = 0;
        }

        /// <summary>At Doyle's with the car at the kerb: he waits, the hour goes by, and it is done.</summary>
        void WaitForIt()
        {
            var c = MyCar;
            int bill = CarCaseNow().Wait, minutes = CarCaseNow().Minutes;
            Talk.End();
            PassHours(minutes);
            c.Repair();
            Doyle.Mended++;
            int owed = Doyle.Charge(Rackets, bill);
            hud.BlackCard($"You sit on an oil drum and read a calendar from 1929.\n\n{Clock.Text}\n\n\"She'll do,\" says Stan.", 3.2f);
            hud.Notice(Paid(bill, owed));
        }

        static string Paid(int bill, int owed) => owed == 0 ? $"Doyle's: {Rackets.Dollars(bill)}, paid." : owed == bill ? $"Doyle's: {Rackets.Dollars(bill)}, on the tab." : $"Doyle's: {Rackets.Dollars(bill)}. {Rackets.Dollars(owed)} of it goes on the tab.";

        /// <summary>Time goes by for everybody at once (he waits, or rides along): the trade, the night, the city's crews.</summary>
        internal void PassHours(float minutes)
        {
            double from = NowAbs;
            Rackets.Advance(minutes);
            if (Clock.Advance(minutes)) TurnOver();
            Weather.Advance(Clock.Minute);
            SleptWorks(from, NowAbs);
            SleptHarbor();
        }

        // ------------------------------------------------------------------ what becomes of it

        /// <summary>What the crews in the street do with his car, as it happens before him or by the clock.</summary>
        void GarageSees(StreetWorks.Unit u, string what)
        {
            if (u.Crew.Service is not (Works.Mechanic or Works.Recover)) return;
            var c = MyCar;
            bool seen = u.Men.Count > 0 && (u.Men[0].Pos - Player.Pos).magnitude < 480f && Rooms.Level == 0;
            switch (what)
            {
                case "arrived": if (seen) Aloud(u.Men[0], u.Crew.Service == Works.Mechanic ? "Doyle's. You rang about a car?" : "Doyle's. Stand back from it, will you."); break;
                case "looking it over": if (seen) Aloud(u.Men[0], Conversations_Capital(Garage.Ails(c.Damage.Level, c.Damage.Amount, c.Damage.EngineDead)) + (c.Damage.EngineDead ? "." : $". {Rackets.Dollars(Doyle.Bill)}.")); break;
                case "past mending":
                    if (seen) Aloud(u.Men[0], "Not here, mister. That wants the truck.");
                    Doyle.Stage = "";
                    int call = Garage.Call(Clock.Hour);
                    hud.Notice($"The mechanic can't mend it at the kerb ({Rackets.Dollars(call)} for coming out). Ring Doyle's for the tow truck.");
                    Doyle.Charge(Rackets, call);
                    break;
                case "nothing to mend": Doyle.Stage = ""; hud.Notice("Doyle's man found no car where you said it was."); break;
                case "serviced": Served(c); if (seen) Aloud(u.Men[0], "She'll run. Go easy on her."); break;
                case "hooked up": Doyle.Stage = "towing"; if (seen) hud.Notice("Your car's on the hook. You can ride along to Doyle's."); break;
            }
        }

        static string Conversations_Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        void Served(Car c)
        {
            c.Repair();
            Doyle.Stage = "";
            Doyle.Job = 0;
            Doyle.Mended++;
            hud.Notice("Your car's mended. " + Paid(Doyle.Bill, Doyle.Charge(Rackets, Doyle.Bill)));
        }

        /// <summary>Off the street and into the shop; the same car comes out again.</summary>
        void ToShop(Car c, bool said = true)
        {
            int work = Garage.Work(c.Damage.Amount, c.Damage.Level, c.Damage.EngineDead);
            if (Doyle.Stage is not ("called" or "towing")) Doyle.Bill = Doyle.Price(work, Rackets.Night) + Garage.TowFee;   // the city's truck cleared it from the street
            Life.Extra.Remove(c);
            StreetWorks.Solid(c, true);
            c.Place(Kerb(c) ?? DoyleDoor, 0);
            c.Active = false;
            Life.Flow.Changed = true;
            Doyle.Stage = "shop";
            Doyle.Job = 0;
            Doyle.Towed++;
            Doyle.Ready = NowAbs + Garage.InShop(work, c.Damage.EngineDead);
            if (said && Mode == Modes.Playing) hud.Notice($"Your car's at Doyle's. It'll be ready about {GameClock.TextOf((float)((Doyle.Ready - 1) % 1440 + 1))}.");
        }

        /// <summary>A free length of kerb outside Doyle's.</summary>
        Vector2? Kerb(Car c)
        {
            foreach (float x in new[] { 1390f, 1130f, 1470f, 1060f, 1560f, 960f })
            {
                Vector2 p = Widening.Point(x, 1432f);
                if (Parked.Concat(Life.Cars()).All(o => o == c || !o.Active || (o.Pos - p).magnitude > 135f)) return p;
            }
            return null;
        }

        void TickGarage(float dt)
        {
            if ((shopDue -= dt) > 0) return;
            shopDue = 1f;
            var c = MyCar;
            if (c == null) return;
            if (Doyle.Stage == "called" && CityWorks.Get(Doyle.Job) == null && !towLater.Contains(c)) Doyle.Stage = "";
            if (Doyle.Stage != "shop" || NowAbs < Doyle.Ready || Kerb(c) is not { } at || Map.Grow(Life.View, 120f).Contains(at)) return;
            c.Repair();
            c.Place(at, 0);
            c.Active = true;
            Doyle.Stage = "ready";
            hud.Notice($"Word from Doyle's: your car's out front, good as it'll ever be. {Rackets.Dollars(Doyle.Bill)} when you take it.");
        }

        void Fetched()
        {
            Doyle.Stage = "";
            Doyle.Mended++;
            hud.Notice(Paid(Doyle.Bill, Doyle.Charge(Rackets, Doyle.Bill)));
        }

        /// <summary>A new night: three nights on the board and Doyle lets it be known.</summary>
        void NewNightGarage()
        {
            if (!Doyle.Late(Rackets.Night)) return;
            Rackets.Memory.Remember("stan", "broken_promise", Rackets.Night);
            if ((Rackets.Night - Doyle.TabNight) % 3 == 0) hud.Notice($"Word from Doyle's: {Rackets.Dollars(Doyle.Tab)} on the board, and it isn't getting any prettier.");
        }

        // ------------------------------------------------------------------ in the street with them

        StreetWorks.Unit DoylesUnit(float reach) => streetWorks.Units.Find(u => u.Crew.Service is Works.Mechanic or Works.Recover && u.Truck.Speed < 25f
            && (u.Truck.DistanceTo(Player.Pos) < reach || u.Men.Exists(m => !m.Down && (m.Pos - Player.Pos).magnitude < reach)));

        void MechanicTargets(Vector2 me)
        {
            if (DoylesUnit(60f) is not { } u) return;
            bool ride = u.Load != null && u.Load == MyCar;
            Vector2 at = !ride && u.Men.Count > 0 ? u.Men[0].Pos : me + (u.Truck.Pos - me).normalized * Mathf.Min(u.Truck.DistanceTo(me) + 10f, 46f);
            if (ride || u.Men.Count > 0) Add(TargetKind.Mechanic, u, at, ride ? u.Truck.DistanceTo(me) : (at - me).magnitude, 60f, ride ? -.2f : 0, ride ? "Ride along to Doyle's" : "Talk to Doyle's man");
        }

        bool UseMechanic()
        {
            if (DoylesUnit(75f) is not { } u) return false;
            if (u.Load != null && u.Load == MyCar) { RideAlong(u); return true; }
            var m = u.Men.FirstOrDefault(x => !x.Down);
            if (m == null) return false;
            m.AimPoint = Player.Pos;
            int left = u.Job == null ? 0 : Mathf.Max(1, Mathf.CeilToInt(Works.WorkTime(u.Job) - u.Time));
            Aloud(m, u.Job == null ? "All done, mister. Mind the paint." : u.Step < 2 ? "Let me look at her first." : u.Crew.Service == Works.Mechanic ? $"{left} minutes. Less if you quit asking." : "Mind the chain.");
            return true;
        }

        void RideAlong(StreetWorks.Unit u)
        {
            float minutes = (float)Works.Travel(u.Truck.Pos, DoyleDoor);
            streetWorks.HandOver(u);   // the car goes to the shop with it
            PassHours(minutes);
            GoTo(DoyleDoor, Mathf.PI * .5f);
            hud.BlackCard($"You ride up front with your feet on the jack.\n\nPruitt Street, {Clock.Text}", 2.6f);
        }

        // ------------------------------------------------------------------ being somewhere else

        /// <summary>
        /// Danny is at a place in the street, or on the floor of a room, with everything round him standing as it should: the right
        /// storey, the crowd made up afresh, nobody's gun still out. Returns false, and leaves him be, if there is no standing there.
        /// </summary>
        internal bool GoTo(Vector2 at, float facing, string room = null)
        {
            if (Player.Car != null) Player.StepOut(Player.Pos, Player.Danny.Facing);
            if (Talk.Going) Talk.End();
            sitting = false;
            Player.Danny.Seated = false;
            Subway.StepOff(Player.Danny);
            if (room != null)
            {
                if (Rooms.PlaceOf(room) == null) return false;
                Rooms.Floor(room);
                at = Within(Rooms.Get(room));
                Keep(at);
            }
            else if (!Standing(at, out at)) return false;
            Put(at, facing);
            if (room != null) Standable(room);
            Life.View = Below.Up(View.View);
            Life.Reset(Clock.Minute, Weather.Rain);
            hud.Arrived();
            return true;
        }

        /// <summary>The nearest open ground to a place in the street, if there is any within a few steps.</summary>
        bool Standing(Vector2 at, out Vector2 found)
        {
            found = at;
            for (int ring = 0; ring < 12; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12); k++)
                {
                    Vector2 p = at + MapMath.FromAngle(k * Mathf.PI / 6f) * ring * 16f;
                    if (!city.IsOpenGround(p, Person.Radius)) continue;
                    if (Parked.Any(c => c.Active && c.DistanceTo(p) < 12f)) continue;
                    found = p;
                    return true;
                }
            return false;
        }
    }
}
