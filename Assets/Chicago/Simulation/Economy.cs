using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>One of the ward's businesses: its till, its stock and what its day costs. All money is in cents.</summary>
    public class Business
    {
        public string Id, Keeper;
        public int Cash, Stock, Capacity, Price, Demand, FixedTakings, Expenses, Supply, SupplyCost, Protection, MissedDelivery, Takings;
        public bool NightTrade;
        public float Carry;
        public List<int> History = new();

        public bool IsShort() => Capacity > 0 && Stock * 4 <= Capacity;
        public int Trend() => History.Count == 0 ? 0 : History.Sum() / History.Count;
        /// <summary>What tomorrow's delivery would cost.</summary>
        public int TruckCost() => Mathf.Min(Supply, Mathf.Max(0, Capacity - Stock)) * SupplyCost;

        public void Trade(float share)
        {
            Carry += Demand * Mathf.Max(share, 0);
            int want = Mathf.FloorToInt(Carry);
            Carry -= want;
            int k = Mathf.Min(want, Stock);
            Stock -= k;
            Cash += k * Price;
            Takings += k * Price;
        }

        public void CloseDay()
        {
            int wanted = Mathf.Min(Supply, Mathf.Max(0, Capacity - Stock));
            int affordable = SupplyCost <= 0 ? wanted : Mathf.Min(wanted, Mathf.Max(0, Cash) / SupplyCost);
            MissedDelivery = wanted - affordable;
            Stock += affordable;
            Cash -= affordable * SupplyCost;
            if (!NightTrade) Trade(1);
            Cash += FixedTakings - Expenses;
            History.Add(Takings + FixedTakings - Expenses - affordable * SupplyCost);
            if (History.Count > 5) History.RemoveAt(0);
            Takings = 0;
        }

        public int ProtectionDue(bool leaned)
        {
            if (Protection <= 0) return 0;
            return Mathf.Clamp(Cash - (leaned ? 0 : Supply * SupplyCost), 0, leaned ? Protection * 3 / 2 : Protection);
        }
    }

    /// <summary>What Rourke expects, how patient he still is and what he thinks of Danny.</summary>
    public class Boss
    {
        public class Verdict { public bool Accepted, Caught; public int Owed, Cut, JobReward; }

        public int Trust = 60, Patience = 3, Arrears, Expected, Commission = 20, SeenRye, BanNights;
        public bool Ban, Settled;
        public Dictionary<string, string> Belief = new();
        public Dictionary<string, int> BeliefNight = new();
        public List<int> Recent = new();
        /// <summary>What Augie told him he paid tonight: a thin envelope is checked against it.</summary>
        public int KnownPaid;
        /// <summary>U003: what Danny has handed him and not been paid back (rewards come out of it, never from thin air), and times he caught Danny lying.</summary>
        public int Purse, Caught;
        public class Word { public int Night; public string Text; }
        /// <summary>What reaches him as talk (the newest eight).</summary>
        public List<Word> Heard = new();

        public void Hear(string text, int night)
        {
            Heard.Add(new Word { Night = night, Text = text });
            if (Heard.Count > 8) Heard.RemoveAt(0);
        }

        public int RyeEnd() => SeenRye / 10;
        public int Want() => Expected + RyeEnd();
        public string BeliefOf(string id) => Belief.TryGetValue(id, out var s) ? s : "good";

        public void Expect(List<Business> town)
        {
            int due = 0;
            foreach (var b in town)
                if (b.Protection > 0) due += BeliefOf(b.Id) == "broke" ? 0 : BeliefOf(b.Id) == "short" ? b.Protection / 2 : b.Protection;
            if (Recent.Count > 0) due = Mathf.Max(due, Recent.Sum() / Recent.Count * 9 / 10);
            if (Trust < 40) due += due / 10;
            Expected = due + Arrears;
        }

        public void ObserveClub(Business club, int night)
        {
            Belief[club.Id] = club.Cash < club.Protection ? "broke" : club.IsShort() ? "short" : "good";
            BeliefNight[club.Id] = night;
        }

        public Verdict Settle(int cents, int protectionPart, bool thinClaim, List<Business> town)
        {
            Settled = true;
            Recent.Add(cents);
            if (Recent.Count > 3) Recent.RemoveAt(0);
            int want = Want(), missing = Mathf.Max(0, want - cents);
            var o = new Verdict { Accepted = missing == 0 };
            if (missing == 0)
            {
                Arrears = 0;
                Patience = 3;
                Ban = false;
                BanNights = 0;
                Trust = Mathf.Min(100, Trust + (cents > want ? 5 : 3));
                if (Trust >= 50) Commission = 20;
            }
            else if (thinClaim && KnownPaid > cents)
            {
                o.Caught = true;
                Arrears = missing;
                Doubt(20);
            }
            else if (thinClaim)
            {
                bool backed = town.Any(b => b.Protection > 0 && BeliefOf(b.Id) != "good");
                if (backed || Trust >= 60) { o.Accepted = true; Arrears = 0; Trust = Mathf.Max(0, Trust - (backed ? 0 : 2)); }
                else { Arrears = missing; Doubt(5); }
            }
            else { Arrears = missing; Doubt(6); }
            o.Owed = Arrears;
            Pressure();
            o.Cut = Mathf.Min(cents, protectionPart) * Commission / 100;
            return o;
        }

        void Doubt(int trust) { Trust = Mathf.Max(0, Trust - trust); Patience = Mathf.Max(0, Patience - 1); }

        public void Pressure()
        {
            if (Patience <= 1) Commission = 10;
            if (Patience <= 0) Ban = true;
        }

        /// <summary>U010: Danny works for himself: nothing is owed at the end of a night, and nobody comes to collect it.</summary>
        public void Quits() { Arrears = 0; Patience = Mathf.Max(Patience, 3); Ban = false; BanNights = 0; Settled = true; }

        public void EndNight(List<Business> town, int night, bool his = true)
        {
            if (!his) Quits();
            if (!Settled) { Arrears = Want(); Doubt(8); Pressure(); }
            Settled = false;
            SeenRye = 0;
            KnownPaid = 0;
            ObserveClub(town.First(b => b.Id == "copper_owl"), night);
            foreach (var id in BeliefNight.Where(k => night - k.Value > 2).Select(k => k.Key).ToList()) { Belief.Remove(id); BeliefNight.Remove(id); }
            Expect(town);
        }

        public string Mood() => Ban || Patience <= 0 ? "angry" : Patience < 3 || Trust < 40 ? "cold" : Trust >= 75 ? "warm" : "cool";
    }

    public class Loan { public string Business; public int Owed, Due; }

    /// <summary>What people remember of Danny: deals, threats, favours and lies, each fading night by night.</summary>
    public class Memories
    {
        public class Entry { public int Night; public string Kind, Note; }

        static readonly Dictionary<string, Vector2> Weights = new()
        {
            ["threat"] = new(3, -2), ["favour"] = new(0, 3), ["deal"] = new(0, 1), ["dispute"] = new(0, -1),
            ["lie"] = new(0, -1), ["broken_promise"] = new(0, -1.5f), ["shot"] = new(5, -4),
            ["heard_threat"] = new(1, -.5f), ["heard_favour"] = new(0, .5f), ["arrested"] = new(0, 0), ["took_car"] = new(1, -2)
        };

        public Dictionary<string, List<Entry>> Entries = new();

        public void Remember(string who, string kind, int night, string note = null)
        {
            who = Conversations.Self(who);   // U011: wherever it was
            if (!Entries.TryGetValue(who, out var l)) Entries[who] = l = new List<Entry>();
            l.Add(new Entry { Night = night, Kind = kind, Note = note });
            if (l.Count > 20) l.RemoveAt(0);
        }

        public int Recent(string who, string kind, int night, int nights) =>
            Entries.TryGetValue(who, out var l) ? l.Count(e => e.Kind == kind && night - e.Night < nights) : 0;

        /// <summary>How afraid of Danny they are (x) and how much goodwill they bear him (y).</summary>
        public Vector2 Attitude(string who, int night)
        {
            Vector2 a = Vector2.zero;
            if (Entries.TryGetValue(who, out var l))
                foreach (var e in l)
                    if (Weights.TryGetValue(e.Kind, out var w)) a += w * Mathf.Pow(.75f, Mathf.Max(0, night - e.Night));
            return a;
        }
    }

    /// <summary>Danny's dealings: rye from Sal, the Copper Owl's cellar, protection, loans and Rourke's envelope.</summary>
    public class Rackets
    {
        public const int CarryLimit = 6, AmmoPrice = 250, AmmoBox = 14, SpareLimit = 42, OwlBasePrice = 300, SalBasePrice = 150;

        public int Money = 1200, Held, Bottles, Night = 1, SoldByBarber, BoughtByBar, Collected, PromiseDue = -1;
        public float NightDone;
        public List<Business> Town = new();
        public Boss Boss = new();
        public Memories Memory = new();
        public Dictionary<string, string> Paid = new();
        public Dictionary<string, Loan> Loans = new();
        // U003: the law, the job, the talk, the Thompson and the cars Danny took
        public Corruption Underworld = new();
        public RourkeJob Job = new();
        public Rumours Rumours = new();
        public GunLoan Loan = new();
        public CarThefts Thefts = new();
        /// <summary>U003: the cafe job, Leon's freight, Dutch's crate and the Bijou's reel, the Bird's last song.</summary>
        public Missions Missions = new();
        /// <summary>U007: the runs Danny carries for people, and what the police know.</summary>
        public Smuggling Smuggling = new();
        public Intel Intel = new();
        /// <summary>U008: what has gone wrong in the street and the city's crews sent to it (tow trucks, engines, the repair gangs).</summary>
        public Works Works = new();
        /// <summary>U010.5: Danny's car and Doyle's Garage.</summary>
        public Garage Garage = new();
        /// <summary>U010.5: the doors without signs that know Danny's face.</summary>
        public List<string> Doors = new();
        /// <summary>U008: the underworld's view of Danny, the cars the chop shops want, the homes he broke into and what he carries from them, the Bohemia.</summary>
        public Reputation Name = new();
        public ChopShop Chop = new();
        public Burglaries Burglary = new();
        public Goods Goods = new();
        public Bohemia House = new();
        /// <summary>U004: the card game, the wheel and the machines as the save keeps them.</summary>
        public Gambling Gambling = new();
        /// <summary>U009: the harbor, the organizations, and Danny's own.</summary>
        public Harbor Harbor = new();
        public Organizations Orgs = new();
        public Mercer Mercer = new();
        /// <summary>U011: the stories of the city's other people, and the places Danny knows.</summary>
        public Affairs Affairs = new();
        /// <summary>U013: the quests (none begun in older saves).</summary>
        public Quests Quests = new();
        /// <summary>U015: the houses that come and go; who owes whom; Danny's odd jobs; what he has come upon.</summary>
        public Properties Lots = new();
        public Debts Debts = new();
        public Livelihood Living = new();
        public Encounters Seen = new();
        /// <summary>U004: which pieces of talk (Rumours.Item.Id) each person has already passed on to Danny.</summary>
        public Dictionary<string, List<int>> GossipTold = new();
        /// <summary>U004: the night Danny last bought the paper (-1 never).</summary>
        public int PaperNight = -1;
        /// <summary>U004: what Lefty Moran knows about his speedster.</summary>
        public LeftysCar LeftyCar = new();
        /// <summary>U004: the street scenes Danny has been in, and how each came out (id -> night, outcome), so a reward is paid once and a scene keeps its distance.</summary>
        public Dictionary<string, SceneRecord> Scenes = new();
        public class SceneRecord { public int Night, Times; public string Outcome = ""; }
        public int DoctorFees, Fines, Skimmed, Arrests;
        public const int CollapseFee = 500, Fine = 1000;

        /// <summary>What can be had only so often in a night: cups of coffee, dances, a box from the pawnbroker.</summary>
        public Dictionary<string, int> Tonight = new();
        public int Had(string what) => Tonight.TryGetValue(what, out int n) ? n : 0;

        /// <summary>Pays for something that may be had so many times a night; false when the money or the night will not stretch.</summary>
        public bool Buy(string what, int cents, int most)
        {
            if (Had(what) >= most || Money < cents) return false;
            Money -= cents;
            Tonight[what] = Had(what) + 1;
            return true;
        }

        public static Rackets New()
        {
            var r = new Rackets();
            r.Town.Add(new Business { Id = "copper_owl", Keeper = "augie", Cash = 4000, Stock = 6, Capacity = 14, Price = 600, Demand = 8, FixedTakings = 800, Expenses = 1600, NightTrade = true, Protection = 1000 });
            r.Town.Add(new Business { Id = "barber_shop", Keeper = "sal", Cash = 2000, Stock = 6, Capacity = 10, Price = 200, Demand = 2, FixedTakings = 1200, Expenses = 800, Supply = 6, SupplyCost = 90 });
            r.Town.Add(new Business { Id = "grocery", Keeper = "novak", Cash = 2100, Stock = 2, Capacity = 12, Price = 250, Demand = 10, Expenses = 400, Supply = 10, SupplyCost = 150, Protection = 500 });
            r.Town.Add(new Business { Id = "eddie", Keeper = "eddie", Cash = 1000, Stock = 4, Capacity = 6, Supply = 1, SupplyCost = 120 });
            r.Boss.ObserveClub(r.Get("copper_owl"), 1);
            r.Boss.Expect(r.Town);
            return r;
        }

        public Business Get(string id) => Town.First(b => b.Id == id);

        public static string Dollars(int cents)
        {
            string sign = cents < 0 ? "-" : "";
            cents = Mathf.Abs(cents);
            return cents % 100 == 0 ? $"{sign}${cents / 100}" : $"{sign}${cents / 100}.{cents % 100:00}";
        }

        public bool IsRegular() => Memory.Recent("sal", "deal", Night, 3) >= 2;

        public int SalPrice()
        {
            var s = Get("barber_shop");
            int p = s.Stock <= 2 ? 200 : s.Stock >= s.Capacity - 2 ? 130 : SalBasePrice;
            return IsRegular() ? p - 10 : p;
        }

        public int OwlPrice()
        {
            var c = Get("copper_owl");
            int p = c.IsShort() ? 375 : c.Stock >= c.Capacity - 4 ? 250 : OwlBasePrice;
            return Paid.TryGetValue("copper_owl", out var how) && how == "leaned" ? p - 75 : p;
        }

        public int OwlDemand()
        {
            var c = Get("copper_owl");
            return Boss.Ban ? 0 : Mathf.Max(0, Mathf.Min(c.Capacity - c.Stock, c.Cash / OwlPrice()));
        }

        public int RoomToCarry() => Mathf.Max(0, CarryLimit - Bottles);

        public int BuyBottles(int n)
        {
            var sal = Get("barber_shop");
            int price = SalPrice(), k = Mathf.Min(n, sal.Stock, RoomToCarry(), Money / price);
            if (k <= 0) return 0;
            Money -= k * price;
            sal.Cash += k * price;
            sal.Stock -= k;
            Bottles += k;
            if (SoldByBarber == 0) Memory.Remember("sal", "deal", Night);
            SoldByBarber += k;
            return k;
        }

        public int SellBottles()
        {
            var club = Get("copper_owl");
            int price = OwlPrice(), k = Mathf.Min(Bottles, OwlDemand());
            if (k <= 0) return 0;
            Money += k * price;
            club.Cash -= k * price;
            club.Stock += k;
            Bottles -= k;
            Boss.SeenRye += k * price;
            if (BoughtByBar == 0) Memory.Remember("augie", "deal", Night);
            BoughtByBar += k;
            return k;
        }

        public bool HasPaid(string id) => Paid.ContainsKey(id);

        public int Collect(string id, bool leaned)
        {
            var b = Get(id);
            if (HasPaid(id) || b.Protection <= 0 || Mercer.Standing == "own") return 0;   // it was Rourke's to collect
            int amount = b.ProtectionDue(leaned);
            b.Cash -= amount;
            Money += amount;
            Held += amount;
            Paid[id] = leaned ? "leaned" : "asked";
            if (id == "copper_owl") Boss.KnownPaid += amount;
            if (leaned) Memory.Remember(b.Keeper, "threat", Night);
            else if (amount < b.Protection) Memory.Remember(b.Keeper, "dispute", Night);
            return amount;
        }

        /// <summary>What a business needs for tomorrow's truck, in whole dollars (as cents).</summary>
        public int LoanNeeded(Business b)
        {
            int need = Mathf.Max(0, b.TruckCost() - b.Cash);
            if (need == 0) need = b.MissedDelivery * b.SupplyCost;
            return (need + 99) / 100 * 100;
        }

        public bool Lend(string id, int cents)
        {
            var b = Get(id);
            if (Loans.ContainsKey(b.Keeper) || cents <= 0 || cents > Money) return false;
            Money -= cents;
            b.Cash += cents;
            Loans[b.Keeper] = new Loan { Business = id, Owed = cents * 5 / 4, Due = Night + 3 };
            Memory.Remember(b.Keeper, "favour", Night);
            return true;
        }

        public int CollectLoan(string keeper)
        {
            if (!Loans.TryGetValue(keeper, out var loan)) return 0;
            var b = Get(loan.Business);
            int pay = Mathf.Clamp(b.Cash - b.TruckCost(), 0, loan.Owed);
            b.Cash -= pay;
            Money += pay;
            loan.Owed -= pay;
            if (loan.Owed <= 0) { Loans.Remove(keeper); Memory.Remember(keeper, "deal", Night); }
            return pay;
        }

        public Boss.Verdict PayBoss(int cents, bool thinClaim = false)
        {
            cents = Mathf.Clamp(cents, 0, Money);
            int part = Mathf.Min(cents, Held);
            Money -= cents;
            Boss.Purse += cents;
            Skimmed += Mathf.Max(0, Held - cents);
            Held = 0;
            var v = Boss.Settle(cents, part, thinClaim, Town);
            if (v.Accepted && Mercer.Share > 0) v.Cut += part * Mercer.Share / 100;   // U009: what he promised Danny on top
            Money += v.Cut;
            Boss.Purse -= v.Cut;
            v.JobReward = Job.PayOwed(this);
            if (v.Caught) Rumours.Start("lie", "rourke", Night);
            Memory.Remember("rourke", v.Caught ? "lie" : v.Accepted ? "deal" : "dispute", Night);
            if (v.Accepted && Boss.Arrears == 0) PromiseDue = -1;
            return v;
        }

        /// <summary>Rounds bought: 0 when there is no money, no room or the crate is empty.</summary>
        public int BuyAmmo(int spare)
        {
            var eddie = Get("eddie");
            int k = Mathf.Min(AmmoBox, Mathf.Max(0, SpareLimit - spare));
            if (Money < AmmoPrice || eddie.Stock <= 0 || k == 0) return 0;
            Money -= AmmoPrice;
            eddie.Cash += AmmoPrice;
            eddie.Stock--;
            return k;
        }

        /// <summary>The club trades through the night's ten hours.</summary>
        public void Advance(float minutes)
        {
            float share = Mathf.Clamp(minutes / 600f, 0, 1 - NightDone);
            if (share <= 0) return;
            NightDone += share;
            foreach (var b in Town) if (b.NightTrade) b.Trade(share);
        }

        /// <summary>The rest of the night's trade, the day's business, and a fresh evening.</summary>
        public void EndNight()
        {
            Advance(600);
            Night++;
            SoldByBarber = BoughtByBar = 0;
            Paid.Clear();
            Tonight.Clear();
            foreach (var b in Town) b.CloseDay();
            NightDone = 0;
            Boss.EndNight(Town, Night, Mercer.Standing != "own");
            Job.EndNight(this);
            Smuggling.EndNight(this);
            House.EndNight();
            // U009: what the organizations did tonight, and Danny's people; before the precinct clears its table
            Harbor.Advance(Works.Now(Night, GameClock.StartMinute));
            Orgs.EndNight(this, Night - 1);
            Mercer.EndNight(this, Night - 1);
            Intel.EndNight(Night - 1);
            Affairs.EndNight(this);   // U011
            Debts.EndNight(this);   // U015
            Living.EndNight(this);
            foreach (var (to, rumour) in Rumours.Spread()) Hear(to, rumour);
            Rumours.Forget(Night);
            if (PromiseDue >= 0 && Night > PromiseDue)
            {
                PromiseDue = -1;
                Boss.Trust = Mathf.Max(0, Boss.Trust - 5);
                Memory.Remember("rourke", "broken_promise", Night);
            }
            // two nights cut off and still owing: Rourke's collectors take it
            Collected = 0;
            if (!Boss.Ban) Boss.BanNights = 0;
            else if (++Boss.BanNights >= 2 && Boss.Arrears > 0 && Money > 0)
            {
                Collected = Mathf.Min(Money, Boss.Arrears);
                Money -= Collected;
                Boss.Arrears -= Collected;
            }
            Boss.Expect(Town);
        }
    
        /// <summary>U003: what Danny has paid the Doc, and fines: they leave his pocket for good.</summary>
        public int PayDoctor(int cents) { int now = Mathf.Clamp(cents, 0, Mathf.Max(Money, 0)); Money -= now; DoctorFees += now; return now; }

        /// <summary>Eddie lends the Thompson for a deposit (false: no money, or it is out already).</summary>
        public bool BorrowThompson()
        {
            if (Loan.Out || Money < GunLoan.Deposit) return false;
            Money -= GunLoan.Deposit;
            Get("eddie").Cash += GunLoan.Deposit;
            Loan.Lend(Night);
            Memory.Remember("eddie", "deal", Night, "lent the Thompson");
            return true;
        }

        public int ReturnThompson()
        {
            int back = Loan.GiveBack();
            Money += back;
            Get("eddie").Cash -= back;
            Memory.Remember("eddie", "deal", Night, "brought the Thompson back");
            return back;
        }

        static readonly string[] RourkesOwn = { "augie", "bird" };

        /// <summary>Danny shot one of the city's named people: they remember, the talk goes round, Rourke takes it badly.</summary>
        public void ShotPerson(string who)
        {
            Memory.Remember(who, "shot", Night);
            Rumours.Start("shot", who, Night, who);
            if (who == "rourke") { Boss.Trust = 0; Boss.Patience = 0; }
            else if (System.Array.IndexOf(RourkesOwn, who) >= 0) { Boss.Trust = Mathf.Max(0, Boss.Trust - 20); Boss.Patience = Mathf.Max(0, Boss.Patience - 1); }
            else Boss.Trust = Mathf.Max(0, Boss.Trust - 8);
            Boss.Hear($"Dimes shot {Title(who)}", Night);
            Boss.Pressure();
        }

        /// <summary>U003: Danny was taken in. The talk goes round from the precinct; Rourke hears his boy got pinched.</summary>
        public void Arrested(string district)
        {
            Arrests++;
            Memory.Remember("rourke", "arrested", Night);
            Rumours.Start("arrested", "police", Night, district);
            Boss.Hear("Dimes got himself pinched", Night);
            Boss.Trust = Mathf.Max(0, Boss.Trust - 3);
        }

        static string Title(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>A piece of talk reaches somebody (the original's _hear): Rourke judges by it, the others remember.</summary>
        void Hear(string person, Rumours.Item r)
        {
            if (person == "rourke")
            {
                if (r.Kind.StartsWith("job_")) { Job.RourkeHears(r.Kind, this); return; }
                switch (r.Kind)
                {
                    case "shot": Boss.Hear($"Dimes shot {Title(r.Text)}", Night); break;
                    case "ran_down": Boss.Hear($"Dimes ran {Title(r.Text)} down in the street", Night); break;
                    case "crate_run": Boss.Hear("Dimes is hauling crates up from the yards for some lunch-counter Dutchman", Night); break;
                    case "reel_returned": Boss.Hear("Dimes is running errands for a picture house in Halloran Square", Night); break;
                    case "squared": Boss.Hear("Dimes squared a copper " + r.Text, Night); break;
                }
                return;
            }
            if (r.Origin == person) return;
            switch (r.Kind)
            {
                case "threat": case "shot": case "job_backed_down": case "job_beaten": case "job_killed": case "ran_down": case "arrested":
                    Memory.Remember(person, "heard_threat", Night); break;
                case "job_deal": case "job_returned": case "favour":
                    Memory.Remember(person, "heard_favour", Night); break;
            }
        }

        /// <summary>The newest talk a person can pass on to Danny about himself, or null.</summary>
        public Rumours.Item Gossip(string person)
        {
            foreach (var r in Rumours.KnownTo(person)) if (r.Origin != person) return r;
            return null;
        }
    }
}
