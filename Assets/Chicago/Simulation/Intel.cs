using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U007: what the police know, kept from night to night - and only what they could know. A place gets a name at the
    /// precinct when things keep happening there (a shooting, a crate carried in at midnight, a man seen going down a
    /// manhole); a car when it is seen where it should not be; Danny's looks when witnesses describe him. Enough of it
    /// at one place opens a case, and a case with men to spare gets an operation: a plainclothesman across the street, a
    /// checkpoint, a stakeout of a way underground, a raid. The precinct has three such men a night, and the city's other
    /// crooks keep them busy too - and a case can be pinned on the wrong people.
    /// </summary>
    public class Intel
    {
        public class Place
        {
            public string Id, Name, District;
            public float Suspicion, Danny;
            public int Seen, LastNight;
            /// <summary>Whose the precinct thinks it is, from what they know of it (may be wrong).</summary>
            public string Owner = "";
            public List<string> Notes = new();
        }

        public class Vehicle { public string Desc, District; public float Suspicion; public int LastNight; }

        public class Case
        {
            public int Id, Opened, Updated;
            public string Place, Name, District, Suspect, Stage = "open", Outcome = "";
            public float Evidence;
            /// <summary>The man they are after is not the one who did it.</summary>
            public bool Wrong;
            public List<string> Notes = new();
            public bool Open => Stage != "closed";
        }

        public class Operation
        {
            public string Kind, Place, Name, District, Target, Reason, Outcome = "";
            public int Night, Case;
            /// <summary>Danny has seen it with his own eyes (a watcher, a checkpoint), or read of it.</summary>
            public bool Known;
        }

        public Dictionary<string, Place> Places = new();
        public List<Vehicle> Vehicles = new();
        public List<Case> Cases = new();
        public List<Operation> Tonight = new();
        public List<Operation> Past = new();
        /// <summary>How well the precinct could pick Danny out: 0 nobody has described him, 1 they have his picture.</summary>
        public float Description;
        public int NextCase = 1, Planned = -1;

        public const int Men = 3;
        public const float Opens = 1.6f, Watch = .6f, Search = 1.6f, Raid = 2.6f;

        /// <summary>Who the precinct puts down for a place before they know better.</summary>
        static readonly Dictionary<string, string> Usual = new()
        {
            ["copper_owl"] = "Rourke's people", ["golden_lantern"] = "Kaz Wrobel's people", ["bohemia"] = "Madame Lavigne's house",
            ["pawnshop"] = "Abe Feld", ["hatch/garrity"] = "Kaz Wrobel's people", ["hatch/outfall"] = "the river boats",
            ["hatch/alley"] = "the Marlowe Avenue crowd", ["station_marlowe"] = "pickpockets", ["station_halloran"] = "pickpockets",
            ["station_market"] = "the market's sneak thieves", ["ledger"] = "the pressroom's bootleggers",
            [Harbor.Solberg] = "the Solberg firm", [Harbor.Keeler] = "Keeler, or somebody who pays him", [Harbor.Union] = "thieves among the dockers", [Harbor.Customs] = "persons unknown", ["market/26"] = "Kaz Wrobel's people"
        };

        /// <summary>Somebody saw something at a place: weight is how much it would worry a desk sergeant; danny, if it was him.</summary>
        public void Observe(string id, string name, string district, string what, float weight, bool danny, int night)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!Places.TryGetValue(id, out var p)) Places[id] = p = new Place { Id = id, Name = name, District = district, Owner = Usual.TryGetValue(id, out var o) ? o : "" };
            p.Suspicion = Mathf.Min(6f, p.Suspicion + weight);
            if (danny) p.Danny += weight;
            p.Seen++;
            p.LastNight = night;
            if (p.Notes.Count < 12) p.Notes.Add($"Night {night}: {what}");
            foreach (var c in Cases) if (c.Open && c.Place == id) { c.Evidence += weight * .5f; c.Updated = night; if (c.Notes.Count < 12) c.Notes.Add($"Night {night}: {what}"); }
        }

        /// <summary>A car seen at a crime, or running from a checkpoint.</summary>
        public void SeeVehicle(string desc, string district, float weight, int night)
        {
            if (string.IsNullOrEmpty(desc)) return;
            var v = Vehicles.FirstOrDefault(x => x.Desc == desc);
            if (v == null) Vehicles.Add(v = new Vehicle { Desc = desc, District = district });
            v.Suspicion = Mathf.Min(5f, v.Suspicion + weight);
            v.District = district;
            v.LastNight = night;
        }

        public bool Flagged(string desc) => Vehicles.Any(v => v.Desc == desc && v.Suspicion >= 1f);

        /// <summary>Witnesses gave a description of Danny.</summary>
        public void Described(float how) => Description = Mathf.Clamp01(Description + how);

        public Case CaseAt(string place) => Cases.FirstOrDefault(c => c.Open && c.Place == place);
        public Operation OpAt(string place) => Tonight.FirstOrDefault(o => o.Place == place);
        public float Pressure(string place) => (Places.TryGetValue(place, out var p) ? p.Suspicion : 0) + (CaseAt(place)?.Evidence ?? 0);

        /// <summary>Found on him at a search or an arrest: whose goods, from where. It goes on the case against them.</summary>
        public void Evidence(string place, string name, string district, string what, float weight, int night)
        {
            Observe(place, name, district, what, weight, false, night);
            var c = CaseAt(place) ?? OpenCase(place, night);
            if (c != null) c.Evidence += weight;
        }

        Case OpenCase(string place, int night)
        {
            if (!Places.TryGetValue(place, out var p)) return null;
            // the man in the description if they have one worth the name, else whoever the place belongs to
            bool his = p.Danny > p.Suspicion * .5f;
            string suspect = his && Description >= .45f ? "a man answering Danny's description" : p.Owner != "" ? p.Owner : his ? "persons unknown" : "persons unknown";
            var c = new Case
            {
                Id = NextCase++, Place = place, Name = p.Name, District = p.District, Suspect = suspect, Opened = night, Updated = night,
                Evidence = p.Suspicion * .5f, Wrong = his && !suspect.Contains("Danny")
            };
            c.Notes.AddRange(p.Notes.Skip(System.Math.Max(0, p.Notes.Count - 4)));
            Cases.Add(c);
            return c;
        }

        // ------------------------------------------------------------------ nightly

        /// <summary>The city's other crooks at their own business, which the police notice as they notice Danny's.</summary>
        void Others(int night)
        {
            int h = Draw.Hash("others", night);
            if ((h & 3) != 0) Observe("golden_lantern", "the Golden Lantern", "Market Street", "Kaz Wrobel's trucks unloading at two in the morning", .5f, false, night);
            if ((h >> 2 & 3) == 0) Observe("hatch/garrity", "the old freight shaft on Garrity Street", "Halloran Square", "men with a lantern going down the freight shaft", .45f, false, night);
            if ((h >> 4 & 3) == 0) Observe("bohemia", "the Hotel Bohemia", "Market Street", "a wagon of 'ice' that clinked", .4f, false, night);
            if ((h >> 6 & 7) == 0) Observe("station_market", "Market Street Station", "Market Street", "a pickpocket working the platform", .35f, false, night);
        }

        /// <summary>The night is over: what they learned settles, cases open and move, and tomorrow's men are told off.</summary>
        public List<string> EndNight(int night)
        {
            var news = new List<string>();
            Others(night);
            foreach (var p in Places.Values)
            {
                if (p.Suspicion >= Opens && CaseAt(p.Id) == null) { var c = OpenCase(p.Id, night); if (c != null) news.Add($"case:{c.Id}"); }
                p.Suspicion *= .78f;
                p.Danny *= .78f;
            }
            foreach (var v in Vehicles) v.Suspicion *= .8f;
            Vehicles.RemoveAll(v => v.Suspicion < .15f);
            foreach (var c in Cases.Where(c => c.Open))
            {
                if (night - c.Updated >= 4) { c.Stage = "closed"; c.Outcome = "dropped for want of anything new"; continue; }
                c.Stage = c.Evidence >= Raid ? "raid" : c.Evidence >= Search ? "stakeout" : "watch";
            }
            Description = Mathf.Max(0, Description - .04f);
            foreach (var o in Tonight) { if (Past.Count > 20) Past.RemoveAt(0); Past.Add(o); }
            Tonight.Clear();
            return news;
        }

        /// <summary>
        /// Tomorrow's operations, from what the precinct has and the men it has: the strongest cases first; a raid when a case
        /// is strong enough and the place is premises; otherwise a man watching. Sometimes a routine checkpoint. Never more men
        /// than the precinct has.
        /// </summary>
        public void Plan(int night, bool wanted)
        {
            if (Planned == night) return;
            Planned = night;
            Tonight.Clear();
            int men = Men;
            foreach (var c in Cases.Where(c => c.Open).OrderByDescending(c => c.Evidence))
            {
                if (men <= 0) break;
                bool entrance = c.Place.StartsWith("hatch/") || c.Place.StartsWith("station_");
                string kind = c.Stage == "raid" && !entrance ? "raid" : c.Stage is "raid" or "stakeout" ? "stakeout" : "watch";
                if (kind == "stakeout" && !entrance && (Draw.Hash(c.Place, night) & 1) == 0) kind = "checkpoint";
                Tonight.Add(new Operation { Kind = kind, Place = c.Place, Name = c.Name, District = c.District, Target = c.Suspect, Night = night, Case = c.Id,
                    Reason = kind == "raid" ? $"enough on {c.Suspect} to go in" : $"case {c.Id}: {c.Suspect}" });
                men -= kind == "raid" ? 2 : 1;
            }
            // a car the precinct is looking for, or the word that Danny is running: a roadblock where it was seen
            var car = Vehicles.OrderByDescending(v => v.Suspicion).FirstOrDefault();
            if (men > 0 && car != null && car.Suspicion >= 1f)
            {
                Tonight.Add(new Operation { Kind = "roadblock", District = car.District, Target = car.Desc, Night = night, Reason = $"looking for {car.Desc}" });
                men--;
            }
            if (men > 0 && (Draw.Hash("routine", night) % 3 == 0 || wanted))
                Tonight.Add(new Operation { Kind = "checkpoint", District = "", Target = "", Night = night, Reason = "a routine check of cars" });
        }

        /// <summary>A raid went in: what came of it goes on the case, and the case is done with.</summary>
        public void Raided(Operation o, bool found, string what)
        {
            o.Outcome = found ? what : "nothing";
            var c = Cases.FirstOrDefault(x => x.Id == o.Case);
            if (c == null) return;
            c.Stage = "closed";
            c.Outcome = found ? $"raided: {what}" : "raided, and nothing found";
            if (Places.TryGetValue(c.Place, out var p)) p.Suspicion = found ? 0 : p.Suspicion * .5f;
        }
    }
}
