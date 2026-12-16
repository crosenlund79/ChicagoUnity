using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U003: the work that is not Rourke's first job (the original's M009-M012): Rourke's job at Rosie's Cafe, Leon's held
    /// freight, Dutch's crate and the Bijou's reel, and what Danny told the Bird after her last song. Pure; saved inside
    /// Rackets (public fields with defaults, so older saves load with nothing begun). Every reward is paid once: each job
    /// records that it paid, and nothing pays again from a load or a repeated answer.
    /// </summary>
    public class Missions
    {
        public CafeJob Cafe = new();
        public FreightJob Freight = new();
        public Opportunities Opportunities = new();
        /// <summary>Eddie's parcel for the cafe job: carried (0 or 1), and whether Eddie will sell one.</summary>
        public int Parcels;
        public bool ParcelWanted;
        public const int ParcelPrice = 600;
        /// <summary>"After the Last Song": what Danny told the Bird ("" not yet; truth, kind, guard, silent) and the night.</summary>
        public string BirdScene = "";
        public int BirdSceneNight = -1;
        /// <summary>The car (an index into the parked cars) with Dutch's crate in its boot, or -1.</summary>
        public int CrateCar = -1;
        /// <summary>Set by the game each step: the crate's car stands at Novak's door; the Bird has just asked Danny to stay.</summary>
        public bool CrateOutside, BirdAsking;

        /// <summary>The errands' night is the city's night: what was left undone on an earlier night resolves, a new one begins.</summary>
        public List<(string what, string outcome)> Ensure(Rackets r)
        {
            var over = new List<(string, string)>();
            if (Opportunities.Night == r.Night) return over;
            if (Opportunities.Night > 0 && Opportunities.Night < r.Night)
                foreach (var e in Opportunities.Advance(float.PositiveInfinity)) { Over(r, e.what, e.outcome); over.Add(e); }
            Opportunities.BeginNight(r.Night);
            CrateCar = -1;
            return over;
        }

        // ------------------------------------------------------------------ Rosie's Cafe

        public bool TakeCafeJob()
        {
            if (!Cafe.Accept()) return false;
            ParcelWanted = true;
            return true;
        }

        public bool BuyParcel(Rackets r)
        {
            if (!ParcelWanted || Parcels > 0 || r.Money < ParcelPrice) return false;
            r.Money -= ParcelPrice;
            r.Get("eddie").Cash += ParcelPrice;
            Parcels = 1;
            return true;
        }

        public bool PlantParcel(Rackets r, float minute, bool witnessed)
        {
            if (Parcels <= 0 || !Cafe.Plant(r.Night, minute, witnessed)) return false;
            Parcels = 0;
            ParcelWanted = false;
            return true;
        }

        /// <summary>It went off: the square talks (Mr. Feeney saw the flash); if a copper saw Danny at the car, so does that.</summary>
        public bool CafeBlasted(Rackets r, float minute)
        {
            if (!Cafe.Blast(r.Night, minute)) return false;
            r.Rumours.Start("cafe_blast", "feeney", r.Night, "outside Rosie's Cafe");
            if (Cafe.Seen)
            {
                r.Rumours.Start("cafe_seen", "feeney", r.Night);
                r.Boss.Hear("Dimes was seen by Duggan's car before it went up", r.Night);
            }
            return true;
        }

        public int ReportCafe(Rackets r)
        {
            int pay = Cafe.Report();
            if (pay > 0)
            {
                r.Money += pay;
                r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + 5);
                r.Memory.Remember("rourke", "cafe_done", r.Night);
            }
            return pay;
        }

        // ------------------------------------------------------------------ Dutch's crate and the Bijou's reel

        /// <summary>Novak pays from his till (as far as it goes) and has a few more tins; Dutch hears it went well.</summary>
        public int DeliverCrate(Rackets r)
        {
            if (!Opportunities.DeliverCrate()) return 0;
            var g = r.Get("grocery");
            int pay = Mathf.Min(Opportunities.CratePay, Mathf.Max(0, g.Cash));
            g.Cash -= pay;
            r.Money += pay;
            g.Stock = g.Capacity > 0 ? Mathf.Min(g.Capacity, g.Stock + Opportunities.CrateStock) : g.Stock + Opportunities.CrateStock;
            r.Memory.Remember("dutch", "kept_promise", r.Night, "the crate");
            r.Memory.Remember("novak", "deal", r.Night, "Dutch's crate");
            r.Rumours.Start("crate_run", "novak", r.Night, "for Dutch");
            CrateCar = -1;
            return pay;
        }

        public int ReturnReel(Rackets r)
        {
            if (!Opportunities.ReturnReel()) return 0;
            r.Money += Opportunities.ReelPay;
            r.Memory.Remember("feeney", "favour", r.Night, "the reel");
            if (Opportunities.ReelPromised) r.Memory.Remember("feeney", "kept_promise", r.Night, "the reel");
            r.Rumours.Start("reel_returned", "feeney", r.Night);
            return Opportunities.ReelPay;
        }

        /// <summary>An errand ran out on its own (too late): who remembers it, what is said.</summary>
        public void Over(Rackets r, string what, string outcome)
        {
            if (what == "crate" && outcome == "dropped")
            {
                r.Memory.Remember("dutch", "broken_promise", r.Night, "the crate");
                r.Rumours.Start("crate_dropped", "dutch", r.Night);
                CrateCar = -1;
            }
            else if (what == "reel" && outcome == "cancelled")
            {
                if (Opportunities.ReelPromised) r.Memory.Remember("feeney", "broken_promise", r.Night, "the reel");
                r.Rumours.Start("reel_cancelled", "feeney", r.Night);
            }
        }

        // ------------------------------------------------------------------ after the last song

        /// <summary>What he told her (once ever): remembered by her, and by the save.</summary>
        public void Said(Rackets r, string what)
        {
            if (BirdScene != "") return;
            BirdScene = what;
            BirdSceneNight = r.Night;
            string kind = what switch { "truth" => "told_truth", "kind" => "kept_quiet", "guard" => "held_back", _ => "" };
            if (kind != "") r.Memory.Remember("bird", kind, r.Night);
        }

        /// <summary>The clock word for a game minute ("two o'clock").</summary>
        public static string Clock(float minute)
        {
            string[] hours = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
            return hours[(int)(minute / 60f) % 12] + " o'clock";
        }
    }

    /// <summary>
    /// Rourke's job at Rosie's Cafe (the original's CafeJob, M010). Vince Duggan sells beer off Rourke's trucks; every night
    /// from ten his green Packard stands outside Rosie's. Rourke wants a message, not a killing: the car gone while Duggan is
    /// inside. Eddie's parcel goes under it and goes off a quarter of an hour later, once. Paid once, when Danny reports it.
    /// </summary>
    public class CafeJob
    {
        public enum Stages { NotOffered, Offered, Accepted, Planted, Done, Reported }
        public const float CarFrom = 22 * 60, CarUntil = 24 * 60 + 2 * 60, Fuse = 15f, Danger = 110f, Watch = 700f;
        public const int Reward = 1000, WreckNights = 2;

        public Stages Stage;
        public int BlastNight = -1;
        public float BlastMinute = -1f;
        public bool Seen, CaughtInIt, Paid;

        public bool Offerable => Stage is Stages.NotOffered or Stages.Offered;
        public void Offer() { if (Stage == Stages.NotOffered) Stage = Stages.Offered; }

        public bool Accept()
        {
            if (!Offerable) return false;
            Stage = Stages.Accepted;
            return true;
        }

        public bool CarThere(int night, float minute)
        {
            if (Stage is Stages.Done or Stages.Reported) return false;
            if (Stage == Stages.Planted) return true;
            return minute >= CarFrom && minute < CarUntil;
        }

        public bool Plant(int night, float minute, bool witnessed)
        {
            if (Stage != Stages.Accepted || !CarThere(night, minute)) return false;
            Stage = Stages.Planted;
            BlastNight = night;
            BlastMinute = minute + Fuse;
            Seen = witnessed;
            return true;
        }

        public float Due(int night) => Stage == Stages.Planted && night == BlastNight ? BlastMinute : float.PositiveInfinity;

        public bool Blast(int night, float minute)
        {
            if (minute < Due(night)) return false;
            Stage = Stages.Done;
            return true;
        }

        public bool WreckThere(int night) => Stage is Stages.Done or Stages.Reported && night >= BlastNight && night < BlastNight + WreckNights;
        public bool Scorched => Stage is Stages.Done or Stages.Reported;

        public int Report()
        {
            if (Stage != Stages.Done || Paid) return 0;
            Stage = Stages.Reported;
            Paid = true;
            return Reward;
        }

        /// <summary>A game saved with the parcel under the car: it went off that night (the original's from_dict).</summary>
        public void Loaded() { if (Stage == Stages.Planted) Stage = Stages.Done; }
    }

    /// <summary>
    /// "Freight Doesn't Walk" (the original's FreightJob, M012): Leon Sobczak's twelve crates for Hartmann's must go out on
    /// the two o'clock truck; Walt Haney's shed gang won't load them until the six dollars the company docked them is put
    /// right. Talk Leon round, pay the six, show Walt a gun, or beat him in a fight. Leon pays ten dollars once.
    /// </summary>
    public class FreightJob
    {
        public enum Stages { NotOffered, Offered, Accepted, Declined, Settled, Paid, Lapsed }
        public const int Fee = 1000, Docked = 600;
        public const float Truck = 26 * 60f, LateTruck = 29 * 60f;
        public const string Consignee = "Hartmann's";

        public Stages Stage;
        public int Night = -1, FightLostNight = -1, ThreatFailedNight = -1;
        public float Deadline = Truck;
        public List<string> Learned = new();
        public bool LeonAgreed, FeePaid, CratesOut;
        public string How = "", WaltPaidBy = "";

        public bool IsOpen => Stage is Stages.Offered or Stages.Accepted;
        public bool Knows(string fact) => Learned.Contains(fact);

        public void Offer(int night, float minute)
        {
            if (Stage != Stages.NotOffered) return;
            Stage = Stages.Offered;
            Night = night;
            Deadline = minute < 25 * 60f ? Truck : LateTruck;
        }

        public bool Accept()
        {
            if (Stage != Stages.Offered) return false;
            Stage = Stages.Accepted;
            return true;
        }

        public void Decline() { if (Stage == Stages.Offered) Stage = Stages.Declined; }
        public void Learn(string fact) { if (IsOpen && !Learned.Contains(fact)) Learned.Add(fact); }

        public bool TalkLeonRound()
        {
            if (Stage != Stages.Accepted || !Knows("docked")) return false;
            LeonAgreed = true;
            return true;
        }

        public bool Settle(Rackets r, string how)
        {
            if (Stage != Stages.Accepted || CratesOut) return false;
            switch (how)
            {
                case "paid":
                    if (r.Money < Docked) return false;
                    r.Money -= Docked;
                    WaltPaidBy = "danny";
                    r.Memory.Remember("walt", "favour", r.Night, "paid the gang's six");
                    r.Memory.Remember("leon", "deal", r.Night, "the Hartmann's freight");
                    break;
                case "squared":
                    if (!LeonAgreed) return false;
                    WaltPaidBy = "leon";
                    r.Memory.Remember("walt", "deal", r.Night, "the six put back");
                    r.Memory.Remember("leon", "kept_promise", r.Night, "the Hartmann's freight");
                    break;
                case "leaned":
                    r.Memory.Remember("walt", "threat", r.Night, "a gun in the shed");
                    r.Memory.Remember("leon", "deal", r.Night, "the Hartmann's freight");
                    break;
                case "beaten":
                    r.Memory.Remember("walt", "threat", r.Night, "a beating in the shed");
                    r.Memory.Remember("leon", "deal", r.Night, "the Hartmann's freight");
                    break;
                default: return false;
            }
            How = how;
            Stage = Stages.Settled;
            CratesOut = true;
            r.Rumours.Start("freight_" + how, how != "squared" ? "walt" : "leon", r.Night);
            return true;
        }

        public bool Threaten(Rackets r, bool gunDrawn)
        {
            if (Stage != Stages.Accepted) return false;
            if (gunDrawn) return Settle(r, "leaned");
            ThreatFailedNight = r.Night;
            return false;
        }

        public bool CanFight(int night) => Stage == Stages.Accepted && FightLostNight != night;

        public void Fought(Rackets r, bool won)
        {
            if (won) Settle(r, "beaten");
            else
            {
                FightLostNight = r.Night;
                r.Memory.Remember("walt", "dispute", r.Night, "a fight in the shed");
            }
        }

        public int CollectFee(Rackets r)
        {
            if (Stage != Stages.Settled || FeePaid) return 0;
            FeePaid = true;
            Stage = Stages.Paid;
            r.Money += Fee;
            return Fee;
        }

        /// <summary>Past the truck (or a later night) with it still open, Leon sorts it out himself: "lapsed", else "".</summary>
        public string Advance(Rackets r, float minute)
        {
            if (!IsOpen || (r.Night == Night && minute < Deadline)) return "";
            bool promised = Stage == Stages.Accepted;
            Stage = Stages.Lapsed;
            CratesOut = true;
            WaltPaidBy = "leon";
            if (promised)
            {
                r.Memory.Remember("leon", "broken_promise", r.Night, "the Hartmann's freight");
                r.Rumours.Start("freight_lapsed", "leon", r.Night);
            }
            return "lapsed";
        }

        public string Objective() => Stage switch
        {
            Stages.Offered => $"Leon Sobczak at North Branch Freight wants twelve crates on the truck by {Missions.Clock(Deadline)}. His shed won't load them. He's waiting on an answer.",
            Stages.Accepted when LeonAgreed => $"Leon will put the shed gang's six dollars back. Tell Walt Haney in the freight shed - the truck comes at {Missions.Clock(Deadline)}.",
            Stages.Accepted when Knows("docked") => $"Walt Haney's shed gang were docked six dollars for a dropped crate. Square it - or settle it with Walt some other way - before {Missions.Clock(Deadline)}.",
            Stages.Accepted => $"Find out why the freight shed won't load the {Consignee} crates. Walt Haney runs the shed; Dutch hears the yards' talk. The truck comes at {Missions.Clock(Deadline)}.",
            Stages.Settled => $"The {Consignee} freight is loaded. Leon owes you ten dollars.",
            _ => ""
        };
    }

    /// <summary>
    /// Two small pieces of work from people who are not Rourke (the original's Opportunities, M009). Dutch's crate: two
    /// nights in three, for Novak's, in a car's boot, before two (nobody takes it by half past eleven, his nephew does).
    /// The Bijou's reel: one night in four, lost behind St. Brendan's, wanted before eleven. Each resolves the same night.
    /// </summary>
    public class Opportunities
    {
        public const float CrateUntil = 23 * 60 + 30f, CrateDeliverBy = 26 * 60f, ReelShow = 23 * 60f;
        public const int CratePay = 400, CrateStock = 4, ReelPay = 300;

        public class Past { public int Night; public string What, Outcome; }

        /// <summary>none, waiting, taken, loaded, delivered, gone, dropped.</summary>
        public string Crate = "none";
        /// <summary>none, lost, looking, found, returned, cancelled.</summary>
        public string Reel = "none";
        public bool ReelPromised;
        public int Night;
        public List<Past> History = new();

        public static bool CrateTonight(int n) => n % 3 != 0;
        public static bool ReelLostTonight(int n) => n % 4 == 1;

        public void BeginNight(int n)
        {
            Night = n;
            Crate = CrateTonight(n) ? "waiting" : "none";
            Reel = ReelLostTonight(n) ? "lost" : "none";
            ReelPromised = false;
        }

        public List<(string what, string outcome)> Advance(float minute)
        {
            var o = new List<(string, string)>();
            if (Crate == "waiting" && minute >= CrateUntil) { Crate = "gone"; o.Add(Done("crate", "gone")); }
            else if (Crate is "taken" or "loaded" && minute >= CrateDeliverBy) { Crate = "dropped"; o.Add(Done("crate", "dropped")); }
            if (Reel is "lost" or "looking" or "found" && minute >= ReelShow) { Reel = "cancelled"; o.Add(Done("reel", "cancelled")); }
            return o;
        }

        (string, string) Done(string what, string outcome)
        {
            History.Add(new Past { Night = Night, What = what, Outcome = outcome });
            if (History.Count > 12) History.RemoveAt(0);
            return (what, outcome);
        }

        public bool TakeCrate() { if (Crate != "waiting") return false; Crate = "taken"; return true; }
        public bool LoadCrate() { if (Crate != "taken") return false; Crate = "loaded"; return true; }
        public bool DeliverCrate() { if (Crate != "loaded") return false; Crate = "delivered"; Done("crate", "delivered"); return true; }
        public bool TakeReel() { if (Reel != "lost") return false; Reel = "looking"; ReelPromised = true; return true; }
        public bool FindReel() { if (Reel is not ("lost" or "looking")) return false; Reel = "found"; return true; }
        public bool ReturnReel() { if (Reel != "found") return false; Reel = "returned"; Done("reel", "returned"); return true; }
    }
}
