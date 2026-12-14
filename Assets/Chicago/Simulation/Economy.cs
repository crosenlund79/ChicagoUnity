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
        public class Verdict { public bool Accepted, Caught; public int Owed, Cut; }

        public int Trust = 60, Patience = 3, Arrears, Expected, Commission = 20, SeenRye, BanNights;
        public bool Ban, Settled;
        public Dictionary<string, string> Belief = new();
        public Dictionary<string, int> BeliefNight = new();
        public List<int> Recent = new();
        /// <summary>What Augie told him he paid tonight: a thin envelope is checked against it.</summary>
        public int KnownPaid;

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

        void Pressure()
        {
            if (Patience <= 1) Commission = 10;
            if (Patience <= 0) Ban = true;
        }

        public void EndNight(List<Business> town, int night)
        {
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
        public class Entry { public int Night; public string Kind; }

        static readonly Dictionary<string, Vector2> Weights = new()
        {
            ["threat"] = new(3, -2), ["favour"] = new(0, 3), ["deal"] = new(0, 1), ["dispute"] = new(0, -1),
            ["lie"] = new(0, -1), ["broken_promise"] = new(0, -1.5f), ["shot"] = new(5, -4)
        };

        public Dictionary<string, List<Entry>> Entries = new();

        public void Remember(string who, string kind, int night)
        {
            if (!Entries.TryGetValue(who, out var l)) Entries[who] = l = new List<Entry>();
            l.Add(new Entry { Night = night, Kind = kind });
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
            if (HasPaid(id) || b.Protection <= 0) return 0;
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
            Held = 0;
            var v = Boss.Settle(cents, part, thinClaim, Town);
            Money += v.Cut;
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
            Boss.EndNight(Town, Night);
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
    }
}
