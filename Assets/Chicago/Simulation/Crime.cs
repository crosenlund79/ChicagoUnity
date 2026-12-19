using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U008: what the underworld thinks of Danny, apart from what the police know (heat, Intel) and what any one person
    /// thinks of him (Memories, the Bohemia's bonds). Only what somebody saw or heard about counts: an unseen job changes
    /// nothing. The same deed reads differently by who he already is: a nobody lifting a wallet is a nobody; a man people
    /// respect caught at small change is laughed at; a hard job done clean is admired; leaning on the weak earns fear and
    /// costs respect. Three measures, so that later work can tell feared from respected from liked.
    /// </summary>
    public class Reputation
    {
        public class Deed { public int Night; public string Kind = "", Note = ""; public float Respect, Fear, Liking; }

        public float Respect, Fear, Liking;
        public List<Deed> Deeds = new();

        public string Standing()
        {
            if (Respect >= 6f && Fear >= 4f) return "a man people step around";
            if (Respect >= 6f) return "a man with a name";
            if (Fear >= 4f && Respect < 1f) return "a bully people keep clear of";
            if (Respect >= 2.5f) return "somebody, in a small way";
            if (Respect <= -2f) return "a joke in the back rooms";
            return "nobody in particular";
        }

        /// <summary>
        /// Something Danny did that others know of. kind: "petty" (a cheap theft), "car" (a car taken), "burglary",
        /// "hard_burglary" (a guarded or well-off house), "chop" (a car delivered), "extortion" (leaning on somebody weak),
        /// "fence", "kindness". Unseen deeds are not counted at all.
        /// </summary>
        public Deed Did(string kind, bool seen, int night, string note = "")
        {
            if (!seen) return null;
            float r = 0, f = 0, l = 0;
            bool known = Respect >= 2.5f;
            switch (kind)
            {
                case "petty": if (known) { r = -.6f; note = "a man of his standing, caught at small change"; } else r = .1f; break;
                case "car": r = known ? .05f : .3f; break;
                case "burglary": r = .3f; break;
                case "hard_burglary": r = 1f; f = .2f; break;
                case "chop": r = .35f; break;
                case "extortion": r = -.8f; f = .7f; l = -.6f; break;
                case "fence": r = .1f; break;
                case "kindness": l = .5f; break;
            }
            // the same thing again and again is worth less each time it is told
            int same = Deeds.Count(d => d.Kind == kind && night - d.Night < 3);
            float k = 1f / (1 + same * .5f);
            var deed = new Deed { Night = night, Kind = kind, Note = note, Respect = r * k, Fear = f * k, Liking = l * k };
            Respect = Mathf.Clamp(Respect + deed.Respect, -5f, 10f);
            Fear = Mathf.Clamp(Fear + deed.Fear, 0, 10f);
            Liking = Mathf.Clamp(Liking + deed.Liking, -5f, 10f);
            Deeds.Add(deed);
            if (Deeds.Count > 40) Deeds.RemoveAt(0);
            return deed;
        }
    }

    /// <summary>Things Danny has taken and not yet sold: a watch, the silver, a brooch. Each is worth so much, and some are hot.</summary>
    public class Goods
    {
        public class Item
        {
            public int Id;
            public string Name = "", Kind = "", From = "", FromName = "";
            /// <summary>What an honest dealer would give for it, in cents.</summary>
            public int Value;
            public int Night;
            /// <summary>Its loss is known to the police (the burglary was reported), so an honest man won't touch it.</summary>
            public bool Hot;
        }

        public const int Most = 12;
        public List<Item> Carried = new();
        public int Next = 1, SoldTo, SoldFor;
        /// <summary>Sold items' ids, so the same thing is never sold twice.</summary>
        public List<int> Sold = new();

        public Item Add(string name, string kind, int value, string from, string fromName, int night)
        {
            if (Carried.Count >= Most) return null;
            var i = new Item { Id = Next++, Name = name, Kind = kind, Value = value, From = from, FromName = fromName, Night = night };
            Carried.Add(i);
            return i;
        }

        public int Worth => Carried.Sum(i => i.Value);

        /// <summary>A buyer takes what he will: an honest pawnbroker only what is not hot, at a fair price; a fence anything, for less.</summary>
        public (int cents, int count) Sell(bool honest, Func<Item, bool> which = null)
        {
            int cents = 0, n = 0;
            foreach (var i in Carried.ToList())
            {
                if (which != null && !which(i)) continue;
                if (honest && i.Hot) continue;
                int pay = Mathf.RoundToInt(i.Value * (honest ? .55f : .35f));
                cents += pay;
                n++;
                Sold.Add(i.Id);
                Carried.Remove(i);
            }
            if (Sold.Count > 200) Sold.RemoveRange(0, Sold.Count - 200);
            SoldFor += cents;
            SoldTo += n;
            return (cents, n);
        }
    }

    /// <summary>
    /// U008: the homes Danny has broken into: when, what he found, whether it was reported, and which drawers he has had
    /// out already (one house gives up its things once). Kept a while so the same flat is not robbed twice in a week.
    /// </summary>
    public class Burglaries
    {
        public class Break
        {
            public string Place = "", Name = "", District = "";
            public int Night, Taken;
            public bool Reported, Seen, Occupied, Counted;
            public List<string> Searched = new();
        }

        public Dictionary<string, Break> Homes = new();
        public int Done, Caught;

        public Break Of(string place) => Homes.TryGetValue(place, out var b) ? b : null;

        /// <summary>A home robbed in the last week is still bare (and its people have bought a better lock).</summary>
        public bool Fresh(string place, int night) => Homes.TryGetValue(place, out var b) && night - b.Night < 7;

        public Break Start(string place, string name, string district, int night, bool occupied)
        {
            if (!Homes.TryGetValue(place, out var b) || night - b.Night >= 7) Homes[place] = b = new Break { Place = place, Name = name, District = district, Night = night };
            b.Occupied |= occupied;
            if (!b.Counted) { b.Counted = true; Done++; }   // once a break-in, however often it is noticed
            return b;
        }

        /// <summary>Whether the family is out tonight: about one home in three, more on a Saturday, fewer late.</summary>
        public static bool Out(string place, int night, float hour)
        {
            int h = (place.GetHashCode() & 0x7fffffff) ^ (night * 7919);
            float chance = .34f + (night % 7 == 6 ? .2f : 0) - (hour is >= 1f and < 6f ? .22f : 0);
            return (h % 1000) / 1000f < chance;
        }

        /// <summary>
        /// What one piece of furniture in one home has in it: often nothing; in a poor home small things; in a good one
        /// better. Always the same for the same drawer.
        /// </summary>
        public static (string name, string kind, int cents)? Find(string place, string furniture, int index, bool wealthy, int seed)
        {
            var rng = new System.Random(seed ^ index * 131 ^ furniture.GetHashCode());
            double roll = rng.NextDouble();
            var table = furniture switch
            {
                "interiors/wardrobe" or "interiors/dresser" or "interiors/chest" => wealthy ? Dressers.Concat(Fine) : Dressers,
                "interiors/flat_table" or "interiors/desk" or "interiors/sideboard" or "interiors/table" => wealthy ? Sideboard.Concat(Fine) : Sideboard,
                "interiors/bed" => Mattress,
                "interiors/radio" => Radio,
                _ => null
            };
            if (table == null) return null;
            var list = table.ToArray();
            if (roll < (wealthy ? .25 : .45)) return null;   // nothing there worth carrying
            var pick = list[rng.Next(list.Length)];
            int cents = Mathf.RoundToInt(pick.cents * (wealthy ? 1.6f : 1f) * (.75f + (float)rng.NextDouble() * .5f) / 5f) * 5;
            return (pick.name, pick.kind, cents);
        }

        static readonly (string name, string kind, int cents)[] Dressers =
        {
            ("a pocket watch on a chain", "watch", 600), ("a wristwatch with a cracked glass", "watch", 300), ("a garnet brooch", "jewellery", 450),
            ("a pair of gold cuff links", "jewellery", 500), ("a string of glass beads", "jewellery", 60), ("a wedding band in a twist of paper", "jewellery", 700),
            ("eight dollars in a sock", "cash", 800), ("a silver cigarette case", "silver", 550)
        };
        static readonly (string name, string kind, int cents)[] Sideboard =
        {
            ("six silver spoons", "silver", 400), ("a silver sugar bowl", "silver", 650), ("a carriage clock", "antique", 900),
            ("a pair of brass candlesticks", "antique", 250), ("three dollars in the tea caddy", "cash", 300), ("a fountain pen", "small", 200), ("a box camera", "small", 700)
        };
        static readonly (string name, string kind, int cents)[] Mattress = { ("twelve dollars under the mattress", "cash", 1200), ("a savings book (no use to you) and a dollar", "cash", 100) };
        static readonly (string name, string kind, int cents)[] Radio = { ("a small table radio", "small", 1000) };
        static readonly (string name, string kind, int cents)[] Fine =
        {
            ("a lady's gold watch", "watch", 1800), ("a pearl necklace", "jewellery", 2500), ("a silver tea service, the small pieces", "silver", 1600), ("a Dresden figurine", "antique", 1200)
        };
    }

    /// <summary>
    /// U008: the cars the chop shops want. Kaz Wrobel's men at the Market Street Garage take ordinary cars apart for the
    /// parts; Leon Sobczak puts the better ones in boxcars for out of state. Each asks for one car at a time - a make, a
    /// colour, sometimes a condition, now and then something rare - from what is actually on the streets. Delivered and
    /// paid, it is gone for good; another order comes the next night.
    /// </summary>
    public class ChopShop
    {
        public class Order
        {
            public int Id;
            public string Buyer = "", Garage = "", Type = "", Words = "";
            /// <summary>The picture of the car wanted (its colour), or "" for any colour.</summary>
            public string Look = "";
            /// <summary>"any" (it runs), "clean" (barely a scratch).</summary>
            public string Condition = "any";
            public bool Rare;
            public int Pay, Night, Expires;
            public string Outcome = "";
            public bool Open => Outcome == "";
        }

        public List<Order> Orders = new();
        public List<Order> Past = new();
        public int Next = 1, Delivered, Rejected, Paid;
        /// <summary>The parked cars (by index) taken apart: they never come back to their kerb.</summary>
        public List<int> Gone = new();
        /// <summary>When each buyer next has work (a night).</summary>
        public Dictionary<string, int> NextNight = new();
        /// <summary>Deliveries to each garage the police could know of (a stolen car seen, or flagged).</summary>
        public Dictionary<string, int> Noticed = new();

        public Order Open(string buyer) => Orders.FirstOrDefault(o => o.Buyer == buyer && o.Open);

        public static int Value(string type) => type switch
        {
            "coupe" => 9000, "cabriolet" => 14000, "sedan" => 7000, "taxi" => 4500, "bakery_van" => 5500, "dump_truck" or "freight_truck" => 8000, _ => 5000
        };

        /// <summary>What a car brings, by what it is and how it has been treated: a dent costs, a wreck is worth nothing to them.</summary>
        public static int Price(Order o, float[] damage)
        {
            float worst = damage.Max(), sum = damage.Sum();
            float k = Mathf.Clamp01(1f - sum * .45f - Mathf.Max(0, worst - .2f) * .6f);
            return Mathf.RoundToInt(o.Pay * Mathf.Lerp(.45f, 1f, k) / 100f) * 100;
        }

        /// <summary>Is this car what was ordered? Null if so, else why not.</summary>
        public static string Wrong(Order o, string type, string look, float[] damage, int stage)
        {
            if (type != o.Type) return "type";
            if (o.Look != "" && look != o.Look) return "paint";
            if (stage >= 2) return "wreck";
            if (o.Condition == "clean" && damage.Max() >= .2f) return "dented";
            return null;
        }

        public void Close(Order o, string outcome, int night)
        {
            o.Outcome = outcome;
            Orders.Remove(o);
            Past.Add(o);
            if (Past.Count > 20) Past.RemoveAt(0);
            NextNight[o.Buyer] = night + 1;
        }
    }

    /// <summary>
    /// U008: the Hotel Bohemia, between Danny and each of the women who work there, and between him and Madame Lavigne.
    /// Warmth is earned slowly and lost fast; what he did to one of them is not undone by having been pleasant before.
    /// Madame's house has rules: the guest settles with her first, the girl may still say no, nobody is hurt under her roof.
    /// A man who leans on her girls hears from her, then from Gus, then is not let upstairs, then not let in.
    /// </summary>
    public class Bohemia
    {
        public class Bond
        {
            public float Warmth, Trust = .5f, Fear, Resent;
            public int Visits, Talks, Leaned, Refused, LastVisit = -99, LastLeaned = -99;
            public List<string> Memory = new();
            public void Remember(string what) { if (!Memory.Contains(what)) Memory.Add(what); if (Memory.Count > 12) Memory.RemoveAt(0); }
        }

        public Dictionary<string, Bond> Bonds = new();
        /// <summary>Madame's view of him: her trust, her anger, and until which night he is kept from upstairs (or from the house).</summary>
        public float MadameTrust = .5f, MadameAnger;
        public int UpstairsBarred = -1, HouseBarred = -1, Confronted = -99, Warnings;
        /// <summary>Who he has settled for tonight with Madame (a name and the night), and what he paid.</summary>
        public string Settled = "";
        public int SettledNight = -1, SettledPaid;
        public int Spent, Extorted;

        public const int Price = 1500;

        public Bond Of(string who) { if (!Bonds.TryGetValue(who, out var b)) Bonds[who] = b = new Bond(); return b; }

        public bool Upstairs(int night) => night > UpstairsBarred && night > HouseBarred;
        public bool Welcome(int night) => night > HouseBarred;

        /// <summary>Would she, tonight? Null if yes, else why not (she says so in her own way).</summary>
        public string Willing(string who, int night)
        {
            var b = Of(who);
            if (b.Resent >= 1f || night - b.LastLeaned < 10) return "resent";
            if (b.Fear >= 1.2f) return "afraid";
            if (b.LastVisit == night) return "again";
            if (who == "mae" && b.Talks < 1 && b.Visits == 0) return "stranger";
            return null;
        }

        /// <summary>Danny leans on her for money. Every time it is worse: what she gives, and what follows.</summary>
        public (int cents, int level) Lean(string who, int night)
        {
            var b = Of(who);
            b.Leaned++;
            b.LastLeaned = night;
            b.Trust = Mathf.Min(b.Trust, 0) - .4f;
            b.Warmth = Mathf.Min(b.Warmth * .3f, b.Warmth - 1.5f);   // whatever there was, it is spoiled
            b.Fear += .6f;
            b.Resent += 1.2f;
            b.Remember("leaned");
            Extorted++;
            MadameAnger += 1f;
            MadameTrust = Mathf.Max(-1f, MadameTrust - .5f);
            int level = Mathf.Min(3, Extorted);
            // the first time she has a little put by; after that little or nothing
            int cents = b.Leaned == 1 ? (who == "clara" ? 1500 : 800) : b.Leaned == 2 ? 300 : 0;
            if (level >= 2) UpstairsBarred = night + 7;
            if (level >= 3) HouseBarred = night + 5;
            return (cents, level);
        }

        /// <summary>A visit upstairs, settled with Madame and agreed by her.</summary>
        public void Visit(string who, int night)
        {
            var b = Of(who);
            b.Visits++;
            b.LastVisit = night;
            b.Warmth = Mathf.Min(5f, b.Warmth + .6f);
            b.Trust = Mathf.Min(1.5f, b.Trust + .15f);
            b.Remember("visited");
            Settled = "";
            MadameTrust = Mathf.Min(1.5f, MadameTrust + .05f);
        }

        public void Talked(string who)
        {
            var b = Of(who);
            b.Talks++;
            b.Warmth = Mathf.Min(5f, b.Warmth + .15f);
            b.Fear = Mathf.Max(0, b.Fear - .05f);
        }

        /// <summary>A new night: fear and anger cool a little, resentment hardly.</summary>
        public void EndNight()
        {
            foreach (var b in Bonds.Values) { b.Fear = Mathf.Max(0, b.Fear - .12f); b.Resent = Mathf.Max(0, b.Resent - .04f); }
            MadameAnger = Mathf.Max(0, MadameAnger - .1f);
            Settled = "";
        }
    }
}
