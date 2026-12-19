using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U009: who runs what. Four organizations with people, money and a way of doing things; the streets, docks and
    /// businesses they hold or want; what they think of each other and of Danny. Each makes one move a night from what it
    /// has and what it is after, and only one open fight goes on in the city at a time. Nothing changes hands by walking
    /// about: a street changes when somebody leans on it, pays for it, loses the men for it or signs it away.
    /// What Danny sees on his map is kept apart from what is so (<see cref="Zone.Known"/>, <see cref="Zone.Believed"/>).
    /// </summary>
    public class Organizations
    {
        public const string Danny = "danny";
        public class Org
        {
            public string Id = "", Name = "", Short = "", Leader = "", Who = "", Way = "", Wants = "", Priority = "hold", Last = "";
            /// <summary>Men fit to work, the most it keeps, money (cents), and how hard the police are on it (0..3).</summary>
            public int Men, Most, Cash, Hurt, Jailed;
            public float Police, Nerve = .5f;
        }

        public class Zone
        {
            public string Id = "", Name = "", District = "", Holder = "", Rival = "", Believed = "", Why = "", What = "";
            public float X, Y, W, H, Hold = .8f, Push;
            /// <summary>0 Danny knows nothing; 1 talk; 2 he has seen it or it is common knowledge.</summary>
            public int Known, Changed = -99, Seen = -1;
            public string State(int night) => Rival != "" && Push >= .3f ? "contested" : Holder == "" ? "neutral" : night - Changed <= 2 ? "changing hands" : "controlled";
            public bool Has(Vector2 p) => p.x >= X && p.y >= Y && p.x < X + W && p.y < Y + H;
            public Vector2 Middle() => new(X + W / 2, Y + H / 2);
        }

        /// <summary>A business somebody can have a hand in: who keeps it, who stands behind it, what it brings in.</summary>
        public class Front
        {
            public string Id = "", Name = "", Keeper = "", KeeperName = "", Place = "", Zone = "", Kind = "", District = "", Boss = "", Nature = "steady", Why = "";
            public float X, Y;
            public int Income, Cost, Price;
            /// <summary>1 sound .. 0 wrecked: what it earns goes with it.</summary>
            public float Condition = 1, Warmth, Resent;
            public int Shut = -1, Took = -99;
            /// <summary>Danny's takings, waiting at the place; at most three nights of them.</summary>
            public int Till;
            /// <summary>Who looks after it for Danny (an associate).</summary>
            public string Manager = "", Guard = "";
            /// <summary>Protection: who collects, how much a night, since when, and whether they refused the last time.</summary>
            public string Pays = "";
            public int Rate, Since = -1, Refused = -99, Helped = -99;
            public bool Open(int night) => night > Shut;
            public bool Illicit;
        }

        public class Deal { public string A = "", B = "", Kind = ""; public int Until; public string Words = ""; }

        /// <summary>The one quarrel that has gone past words.</summary>
        public class Quarrel
        {
            public string A = "", B = "", Zone = "", Stage = "words", Outcome = "";
            public int Night, Steps;
            /// <summary>Whose side Danny has taken, if any.</summary>
            public string Side = "";
            public bool Known;
        }

        public class Event { public int Night; public string Text = "", Zone = "", Org = ""; public bool Public, Told; }

        public List<Org> Orgs = new();
        public List<Zone> Zones = new();
        public List<Front> Fronts = new();
        public Dictionary<string, float> Feeling = new();
        public List<Deal> Deals = new();
        public Quarrel Fight;
        public List<Event> Events = new();
        public int LastQuarrel = 0, Turns;

        public bool Started => Orgs.Count > 0;
        public Org Get(string id) => Orgs.Find(o => o.Id == id);
        public Zone Area(string id) => Zones.Find(z => z.Id == id);
        public Front Business(string id) => Fronts.Find(f => f.Id == id);
        public Front Kept(string who) => Fronts.Find(f => f.Keeper == who);
        public IEnumerable<Front> Mine() => Fronts.Where(f => f.Boss == Danny);
        public string NameOf(string id) => id == Danny ? "Danny Mercer" : id == "" ? "nobody" : Get(id)?.Short ?? id;
        public Zone At(Vector2 p) => Zones.Find(z => z.Has(p)) ?? Zones.Where(z => p.x >= z.X - 170 && p.y >= z.Y - 170 && p.x < z.X + z.W + 170 && p.y < z.Y + z.H + 170)
            .OrderBy(z => (z.Middle() - p).sqrMagnitude).FirstOrDefault();

        static string Key(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
        public float Feels(string a, string b) => Feeling.TryGetValue(Key(a, b), out var f) ? f : 0;
        public void Warm(string a, string b, float by) { if (a != b && a != "" && b != "") Feeling[Key(a, b)] = Mathf.Clamp(Feels(a, b) + by, -1, 1); }
        public Deal Between(string a, string b, int night) => Deals.Find(d => Key(d.A, d.B) == Key(a, b) && d.Until >= night);
        public bool Fighting(string a, string b) => Fight != null && Fight.Outcome == "" && Key(Fight.A, Fight.B) == Key(a, b);

        public string Relation(string a, string b, int night)
        {
            if (Fighting(a, b)) return "open conflict";
            if (Between(a, b, night) != null) return "an agreement";
            float f = Feels(a, b);
            return f >= .45f ? "cooperative" : f > -.2f ? "neutral" : f > -.6f ? "suspicious" : "hostile";
        }

        public void Agree(string a, string b, string kind, int until, string words)
        {
            Deals.RemoveAll(d => Key(d.A, d.B) == Key(a, b));
            Deals.Add(new Deal { A = a, B = b, Kind = kind, Until = until, Words = words });
            Warm(a, b, .2f);
        }

        public void Tell(string text, int night, bool common, string zone = "", string org = "")
        {
            Events.Add(new Event { Night = night, Text = text, Zone = zone, Org = org, Public = common });
            if (Events.Count > 40) Events.RemoveAt(0);
        }

        /// <summary>The city as it stands in 1932 when this story begins.</summary>
        public void Begin(int night)
        {
            if (Started) return;
            Orgs.Add(new Org { Id = "rourke", Name = "Rourke's outfit", Short = "Rourke", Leader = "Rourke", Who = "rourke", Men = 9, Most = 11, Cash = 24000, Nerve = .45f,
                Way = "old, careful, owed favors all over Riverside", Wants = "Riverside kept quiet, and the North Branch trucks" });
            Orgs.Add(new Org { Id = "wrobel", Name = "The Market Street crew", Short = "Wrobel", Leader = "Kaz Wrobel", Who = "kaz", Men = 10, Most = 13, Cash = 14000, Nerve = .85f,
                Way = "young, loud, quick to push", Wants = "a dock of their own and Foundry Street" });
            Orgs.Add(new Org { Id = "solberg", Name = "The Solberg house", Short = "Solberg", Leader = "Ingrid Solberg", Who = "u_ingrid", Men = 6, Most = 7, Cash = 30000, Nerve = .25f,
                Way = "a shipping firm with good manners and a second set of books", Wants = "ships in and out with nobody looking" });
            Orgs.Add(new Org { Id = "hegarty", Name = "Hegarty's dock crew", Short = "Hegarty", Leader = "Con Hegarty", Who = "u_hegarty", Men = 5, Most = 7, Cash = 5000, Nerve = .4f,
                Way = "what is left of the old waterfront crowd", Wants = "to keep the docks their fathers had" });
            void Z(string id, string name, string district, float x, float y, float w, float h, string holder, float hold, int known, string what, string rival = "", float push = 0) =>
                Zones.Add(new Zone { Id = id, Name = name, District = district, X = x, Y = y, W = w, H = h, Holder = holder, Hold = hold, Known = known, What = what,
                    Believed = known > 0 ? holder : "", Rival = rival, Push = push });
            Z("owl", "the Copper Owl's corner", "riverside", 2108, -289, 1628, 2116, "rourke", .95f, 2, "Rourke's own streets");
            Z("marlowe", "Marlowe Avenue west of Kessler", "riverside", 160, -289, 1628, 2116, "rourke", .85f, 2, "shops that pay Rourke");
            Z("riverfront", "the Riverside waterfront", "riverside", 4056, -1248, 589, 3075, "hegarty", .45f, 1, "old piers and the bridge", "rourke", .2f);
            Z("pruitt", "Pruitt Street west", "riverside", 160, 2147, 1628, 1189, "rourke", .7f, 1, "garages and rooming houses");
            Z("local", "the Local's hall", "riverside", 2108, 2147, 1628, 1189, "hegarty", .55f, 1, "Local 9 and the men who drink after it");
            Z("dorsey", "west of Dorsey Street", "riverside", -1849, -289, 1689, 3625, "", .3f, 1, "nobody's in particular");
            Z("square", "Halloran Square", "halloran", -4160, -289, 1991, 2116, "", .3f, 2, "City Hall's doorstep: nobody collects here");
            Z("garrity", "Garrity Street", "halloran", -4160, 2147, 1991, 1189, "wrobel", .6f, 1, "shops above the old tunnel");
            Z("regulars", "the Regulars' end of Marlowe", "halloran", -5869, -289, 1389, 3625, "rourke", .4f, 1, "Doran's ward", "wrobel", .35f);
            Z("market", "Market Street", "market", -5867, 3656, 1707, 1531, "wrobel", .8f, 1, "the market and its stalls");
            Z("lantern", "the Golden Lantern's block", "market", -4160, 3656, 1991, 1531, "wrobel", .9f, 2, "Kaz's own streets");
            Z("canal", "Canal Street", "market", -5867, 5507, 3698, 997, "wrobel", .55f, 1, "barrels, pawn and back doors");
            Z("foundry", "Foundry Street west", "yards", 160, 3656, 1628, 2888, "", .3f, 1, "works, lodgings and Otto Polk's garage", "wrobel", .25f);
            Z("branch", "the North Branch block", "yards", 2108, 3656, 1628, 1531, "rourke", .65f, 2, "the freight company and its trucks");
            Z("solberg", "Solberg's block", "yards", 2108, 5507, 1628, 1037, "solberg", .85f, 0, "storage, ice and closed doors");
            Z("northdock", "the north docks", "yards", 4056, 3656, 589, 1531, "hegarty", .5f, 1, "coal and Union Transit", "wrobel", .4f);
            Z("southdock", "the customs docks", "yards", 4056, 5507, 589, 1437, "", .4f, 1, "the customs men, mostly", "solberg", .2f);
            Z("terrace", "Lincoln Boulevard", "terrace", -949, -4712, 5594, 3114, "", .2f, 2, "money, and policemen who answer to it");
            void F(string id, string name, string keeper, string keeperName, string place, string zone, string district, string kind, float x, float y, string boss, int income, int cost, int price,
                string nature, string pays = "", int rate = 0, bool illicit = false) =>
                Fronts.Add(new Front { Id = id, Name = name, Keeper = keeper, KeeperName = keeperName, Place = place, Zone = zone, District = district, Kind = kind, X = x, Y = y, Boss = boss,
                    Income = income, Cost = cost, Price = price, Nature = nature, Pays = pays, Rate = rate, Since = pays == "" ? -1 : night, Illicit = illicit });
            F("polk", "Polk's Garage", "u_polk", "Otto Polk", "yards/19", "foundry", "yards", "garage", 1480, 5580, "", 620, 180, 9000, "proud");
            F("canteen", "The Anchor Canteen", "u_hanna", "Hanna Dorsch", Harbor.Office, "southdock", "yards", "bar", 4320, 6215, "", 480, 150, 7000, "steady");
            F("union_transit", "Union Transit", "u_lyle", "Arthur Lyle", Harbor.Union, "northdock", "yards", "warehouse", 4176, 4750, "", 900, 300, 0, "frightened", "hegarty", 260);
            F("keeler", "Keeler Cold Storage", "u_keeler", "Sam Keeler", Harbor.Keeler, "solberg", "yards", "storage", 3327, 5590, "", 560, 200, 8500, "bargainer", "solberg", 200);
            F("solberg_storage", "Solberg Storage", "u_ingrid", "Ingrid Solberg", Harbor.Solberg, "solberg", "yards", "storage", 2458, 5590, "solberg", 1200, 300, 0, "steady", "", 0, true);
            F("brennan", "Brennan Coal & Ice", "", "the Brennan family", Harbor.Coal, "northdock", "yards", "storage", 4176, 4096, "", 420, 120, 0, "steady", "hegarty", 160);
            F("dutch", "Dutch's Night Lunch", "dutch", "Dutch", "yards/9", "foundry", "yards", "bar", 1399, 5090, "", 300, 120, 0, "steady");
            F("freight", "North Branch Freight", "leon", "Leon Sobczak", "dispatch_office", "branch", "yards", "shipping", 2307, 3740, "rourke", 900, 300, 0, "steady");
            F("market_garage", "Market Street Garage", "", "Kaz's cousins", "market/26", "canal", "market", "garage", -4744, 5590, "wrobel", 800, 220, 0, "steady", "", 0, true);
            F("cooperage", "Hradek Cooperage", "", "old Hradek", "market/32", "canal", "market", "workshop", -3616, 5920, "", 350, 120, 0, "proud", "wrobel", 180);
            F("lantern", "The Golden Lantern", "kaz", "Kaz Wrobel", "golden_lantern", "lantern", "market", "bar", -2752, 4180, "wrobel", 1400, 400, 0, "steady", "", 0, true);
            F("owl", "The Copper Owl", "augie", "Augie", "copper_owl", "owl", "riverside", "bar", 2738, 460, "rourke", 1500, 400, 0, "steady", "", 0, true);
            F("doyle", "Doyle's Garage", "", "Frank Doyle", "riverside/34", "pruitt", "riverside", "garage", 1457, 1730, "", 480, 150, 0, "steady", "rourke", 220);
            Feeling[Key("rourke", "wrobel")] = -.45f; Feeling[Key("rourke", "hegarty")] = .2f; Feeling[Key("rourke", "solberg")] = .1f;
            Feeling[Key("wrobel", "hegarty")] = -.5f; Feeling[Key("wrobel", "solberg")] = 0; Feeling[Key("solberg", "hegarty")] = .3f;
            Feeling[Key(Danny, "rourke")] = .4f; Feeling[Key(Danny, "wrobel")] = -.1f; Feeling[Key(Danny, "solberg")] = 0; Feeling[Key(Danny, "hegarty")] = .1f;
        }

        // --- streets change hands, for a reason ------------------------------------------------------------------------
        /// <summary>Somebody leans on a street, pays into it or stands up for it. True when it has changed hands.</summary>
        public bool Press(Zone z, string by, float how, int night, string why)
        {
            if (z == null || how == 0) return false;
            if (z.Holder == by) { z.Hold = Mathf.Clamp01(z.Hold + how * .6f); z.Push = Mathf.Max(0, z.Push - how); if (z.Push < .05f) z.Rival = ""; return false; }
            if (z.Rival != by)
            {
                // a second claimant first has to outdo the one already pushing
                if (z.Rival != "" && z.Push > how) { z.Push -= how * .5f; return false; }
                z.Rival = by; z.Push = Mathf.Min(z.Push * .3f, .2f);
            }
            z.Push = Mathf.Clamp01(z.Push + how);
            if (z.Push < .25f + z.Hold * .75f) return false;
            Turn(z, by, night, why);
            return true;
        }

        public void Turn(Zone z, string to, int night, string why)
        {
            string from = z.Holder;
            z.Holder = to; z.Hold = .45f; z.Push = from == "" ? 0 : .15f; z.Rival = from; z.Changed = night; z.Why = why;
            foreach (var f in Fronts.Where(f => f.Zone == z.Id && f.Pays == from && from != "")) { f.Pays = to; f.Since = night; f.Resent += .1f; }
            if (to == Danny || from == Danny) { z.Known = 2; z.Believed = to; }
            Tell($"{Cap(z.Name)} {(to == "" ? "is nobody's now" : $"{(z.Name.EndsWith("docks") ? "answer" : "answers")} to {NameOf(to)} now")}: {why}", night, true, z.Id, to);
        }
        static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
        public static string Capital(string s) => Cap(s ?? "");

        /// <summary>Danny learns how things stand on a street: by talk (1) or with his own eyes (2).</summary>
        public bool Learn(Zone z, int how, int night)
        {
            if (z == null) return false;
            bool news = z.Known < how || z.Believed != z.Holder;
            z.Known = Math.Max(z.Known, how); z.Believed = z.Holder; z.Seen = night;
            return news;
        }

        // --- protection and takings --------------------------------------------------------------------------------------
        /// <summary>What a place can stand to pay a night: never more than it makes.</summary>
        public static int Fair(Front f) => Mathf.RoundToInt(Mathf.Max(0, f.Income * f.Condition - f.Cost) * .3f / 10) * 10;

        /// <summary>Whether a keeper says yes to Danny's protection: from who he is, who is there already, what Danny is known as.</summary>
        public string Protection(Front f, bool leaned, float respect, float fear, int night)
        {
            if (night - f.Refused < 3) return "asked";
            var z = Area(f.Zone);
            float yes = f.Warmth * .6f + respect * .08f - f.Resent * .5f + (f.Pays != "" ? (Get(f.Pays)?.Men ?? 0) < 4 ? .1f : -.25f : 0) + (z?.Holder == Danny ? .35f : z?.Holder == "" ? .05f : -.15f);
            yes += f.Nature switch { "frightened" => .25f, "proud" => -.25f, "bargainer" => .1f, _ => 0 };
            if (leaned) yes += (.25f + fear * .06f) * (f.Nature == "proud" ? -.6f : 1);
            if (yes >= .35f) return "yes";
            f.Refused = night;
            return yes >= .12f ? "haggle" : leaned && f.Nature is "proud" or "steady" && leaned ? "police" : "no";
        }

        public void Protect(Front f, string by, int rate, int night)
        {
            if (f.Pays != "" && f.Pays != by && by != "") Warm(f.Pays, by, -.3f);
            f.Pays = by; f.Rate = rate; f.Since = night;
        }

        /// <summary>A place comes under somebody: bought into, taken, given.</summary>
        public void Take(Front f, string by, int night, string why)
        {
            if (f.Boss != "" && f.Boss != by) Warm(f.Boss, by, -.5f);
            if (by == Danny && f.Pays != "" && f.Pays != Danny) Warm(f.Pays, by, -.2f);
            f.Boss = by; f.Took = night; f.Why = why;
            if (f.Pays != "" ) { f.Pays = ""; f.Rate = 0; }
            Press(Area(f.Zone), by, .35f, night, why);
            Tell($"{f.Name} has {NameOf(by)} behind it now: {why}", night, by != Danny, f.Zone, by);
        }

        /// <summary>The police went in, or somebody broke the place up: shut for some nights, and worth less for longer.</summary>
        public void Hit(Front f, int night, int nights, float harm, string why)
        {
            f.Shut = Math.Max(f.Shut, night + nights - 1); f.Condition = Mathf.Max(.2f, f.Condition - harm); f.Till /= 2; f.Why = why;
            Tell($"{f.Name}: {why}", night, true, f.Zone, f.Boss);
        }

        /// <summary>The police go into a place somebody has a hand in: shut a while, goods gone, and whoever was minding it taken along. True when there was something to find.</summary>
        public bool Raided(Rackets r, Front f, int night)
        {
            bool found = f.Illicit || f.Boss == Danny && f.Kind is "garage" or "storage";
            Hit(f, night, found ? 2 : 1, .2f, "the police went in" + (found ? " and took goods away" : " and found nothing"));
            if (Get(f.Boss) is { } o) { o.Police = Mathf.Min(3, o.Police + .6f); if (found && o.Men > 2) { o.Men--; o.Jailed++; } }
            if (!found) return false;
            foreach (var l in r.Harbor.Lots.Where(l => l.Illicit && l.Store == f.Place && l.InStore > 0)) { l.Out += l.InStore; l.InStore = 0; }
            if (f.Boss == Danny && r.Mercer.Of(f.Manager != "" ? f.Manager : f.Guard) is { State: "with" } a)
            {
                r.Mercer.Recall(r.Mercer.DutyOf(a.Id), r);
                a.State = "jailed"; a.Back = night + 3; a.Heat = Mathf.Min(3, a.Heat + 1);
                r.Mercer.Reports.Add(new Mercer.Report { Night = night, Who = a.Id, Text = $"Taken along when the police went into {f.Name}. Out in three nights" });
            }
            return true;
        }

        // --- the night's work ------------------------------------------------------------------------------------------------
        /// <summary>
        /// What each organization took in, paid out and did tonight. <paramref name="night"/> is the night that just ended.
        /// </summary>
        public void EndNight(Rackets r, int night)
        {
            if (!Started) Begin(night);
            if (night <= Turns) return;   // never twice for one night
            Turns = night;
            // raids the precinct planned for a place somebody has a hand in, where Danny was not there to see it
            foreach (var op in r.Intel.Tonight.Where(o => o.Kind == "raid" && o.Outcome == ""))
                if (Fronts.Find(f => f.Place == op.Place) is { } f)
                {
                    bool found = Raided(r, f, night);
                    r.Intel.Raided(op, found, found ? "goods seized" : "nothing");
                }
            foreach (var f in Fronts)
            {
                if (f.Boss == Danny) continue;   // Danny's own are counted with his people (Mercer.EndNight)
                int net = f.Open(night) ? Mathf.RoundToInt(f.Income * f.Condition) - f.Cost : 0;
                if (f.Pays == Danny)
                {
                    int paid = Mathf.Min(f.Rate, Mathf.Max(0, net));
                    f.Till = Mathf.Min(f.Till + paid, f.Rate * 3);
                    if (f.Rate > Fair(f) + 60) f.Resent += .12f;
                }
                else if (Get(f.Pays) is { } c) c.Cash += Mathf.Min(f.Rate, Mathf.Max(0, net));
                if (Get(f.Boss) is { } b) b.Cash += net;
                f.Condition = Mathf.Min(1, f.Condition + .08f);
                f.Resent = Mathf.Max(0, f.Resent - .03f);
                // a keeper pushed too far goes to the police, or to the next man along
                if (f.Pays != "" && f.Resent >= .8f)
                {
                    r.Intel.Observe(f.Place, f.Name, f.District, f.Pays == Danny ? "the keeper says Mercer takes money off him" : "the keeper says he is made to pay", .9f, f.Pays == Danny, night);
                    Tell($"{f.KeeperName} at {f.Name} has had enough of paying, and has said so to a policeman", night, false, f.Zone, f.Pays);
                    f.Resent = .4f; f.Pays = ""; f.Rate = 0; f.Refused = night;
                }
            }
            foreach (var o in Orgs)
            {
                o.Cash = Mathf.Clamp(o.Cash - o.Men * 110, 0, 60000);
                if (o.Cash == 0 && o.Men > 3) { o.Men--; o.Last = "a man left for want of pay"; }
                else if (o.Men < o.Most && o.Cash > 8000 && Draw.Hash(o.Id, "hire", night) % 4 == 0) { o.Men++; o.Cash -= 900; }
                if (o.Hurt > 0 && Draw.Hash(o.Id, "heal", night) % 3 == 0) { o.Hurt--; o.Men++; }
                if (o.Jailed > 0 && Draw.Hash(o.Id, "bail", night) % 5 == 0 && o.Cash > 3000) { o.Jailed--; o.Men++; o.Cash -= 1200; }
                o.Police *= .85f;
            }
            Deals.RemoveAll(d => d.Until < night);
            foreach (var k in Feeling.Keys.ToList()) Feeling[k] = Mathf.MoveTowards(Feeling[k], 0, .01f);
            Conflict(r, night);
            foreach (var o in Orgs) Act(r, o, night);
            // streets settle: nobody pushing is nobody's claim
            foreach (var z in Zones)
            {
                if (z.Push > 0 && (Fight == null || Fight.Zone != z.Id)) z.Push = Mathf.Max(0, z.Push - .015f);
                if (z.Push <= 0) z.Rival = "";
                if (z.Holder != "") z.Hold = Mathf.MoveTowards(z.Hold, .8f, .02f);
                // what everybody sees, Danny hears of; a street he has no eyes on goes out of date
                if (z.Changed == night && z.Known == 2) z.Believed = z.Holder;
            }
        }

        /// <summary>One thing an organization does in a night, from what it is like and how it stands.</summary>
        void Act(Rackets r, Org o, int night)
        {
            int roll = Draw.Hash(o.Id, "act", night) % 100;
            o.Priority = o.Police >= 1.4f ? "lie low" : o.Cash < 3000 ? "money" : o.Men < 4 ? "hold" : o.Nerve > .6f ? "expand" : "hold";
            if (o.Priority == "lie low") { o.Last = "kept its head down"; return; }
            switch (o.Id)
            {
                case "wrobel":
                    if (roll < 45)
                    {
                        // pushes where it is weakest held: the streets next to its own, the docks first
                        var z = Zones.Where(z => z.Holder != "wrobel" && z.Id is "northdock" or "foundry" or "regulars" or "local" && z.Holder != "wrobel" && Between("wrobel", z.Holder, night) == null)
                            .OrderBy(z => z.Hold - z.Push - (z.Id == "northdock" ? .2f : 0)).FirstOrDefault();
                        if (z == null) break;
                        bool took = Press(z, "wrobel", .2f, night, "Wrobel's men stood on the corners until nobody argued");
                        o.Last = $"leaned on {z.Name}";
                        if (z.Holder != "" && !took) Warm("wrobel", z.Holder, -.06f);
                        if (!Events.Any(e => e.Zone == z.Id && e.Org == o.Id && night - e.Night < 4)) Tell($"Wrobel's men were about on {z.Name}", night, roll % 2 == 0, z.Id, o.Id);
                    }
                    else if (roll < 70)
                    {
                        // helps itself to somebody's freight; sometimes it is a mistake
                        var l = r.Harbor.Lots.Where(l => !l.Illicit && l.InStore > 4 && l.Store != Harbor.Coal && l.Kind != "timber").OrderBy(l => Draw.Hash("w", l.Id, night)).FirstOrDefault();
                        if (l == null) break;
                        if (roll < 52) { Arrested(r, o, l, night); break; }
                        int k = r.Harbor.Pilfer(l, 2 + roll % 4);
                        o.Cash += k * l.Value / 2; l.Hot = Mathf.Min(1, l.Hot + .3f);
                        o.Last = $"took {k} {l.Name} out of {Harbor.StoreName(l.Store)}";
                        Tell($"Somebody had {k} units of {l.Name} out of {Harbor.StoreName(l.Store)} in the night", night, true, "", o.Id);
                        r.Intel.Observe(l.Store, Harbor.StoreName(l.Store), "yards", $"{l.Name} stolen; Wrobel's crew is talked of", .5f, false, night);
                    }
                    break;
                case "solberg":
                    if (roll < 35 && o.Police > .5f) { o.Police *= .5f; o.Cash -= 1500; o.Last = "paid to have a file mislaid"; }
                    else if (roll < 55) { var h = Get("hegarty"); if (h.Cash < 4000) { o.Cash -= 1500; h.Cash += 1500; Warm("solberg", "hegarty", .05f); o.Last = "lent Hegarty money"; } }
                    else if (roll < 70) { Press(Area("southdock"), "solberg", .08f, night, "the Solberg house has rented one shed after another"); o.Last = "took a lease near the customs dock"; }
                    break;
                case "hegarty":
                    if (roll < 40 && Area("northdock").Holder == "hegarty") { Press(Area("northdock"), "hegarty", .08f, night, ""); o.Last = "walked the north docks"; }
                    else if (roll < 55 && Between("hegarty", "rourke", night) == null && Area("northdock").Push > .4f)
                    { Agree("hegarty", "rourke", "help", night + 4, "Rourke lends men to the north docks"); Press(Area("northdock"), "hegarty", .15f, night, ""); Tell("Two of Rourke's men have been seen drinking with Con Hegarty", night, true, "northdock", o.Id); o.Last = "asked Rourke for help"; }
                    else if (roll < 70) { o.Last = "drank the collection"; o.Cash = Math.Max(0, o.Cash - 700); }
                    break;
                case "rourke":
                    if (roll < 30) { var z = Area("regulars"); Press(z, "rourke", .1f, night, "Rourke had a word with the ward office"); o.Last = "saw to the Regulars"; }
                    else if (roll < 45 && Between("rourke", "wrobel", night) == null && Feels("rourke", "wrobel") > -.4f) { Agree("rourke", "wrobel", "truce", night + 3, "a truce, until somebody forgets it"); o.Last = "talked terms with Wrobel"; }
                    break;
            }
        }

        void Arrested(Rackets r, Org o, Harbor.Lot l, int night)
        {
            o.Police = Mathf.Min(3, o.Police + .5f);
            if (o.Men > 3) { o.Men--; o.Jailed++; }
            o.Last = "had a man taken at the sheds";
            Tell($"A Market Street man was picked up inside {Harbor.StoreName(l.Store)} with a case of {l.Name} under each arm", night, true, "", o.Id);
            r.Intel.Observe("market/26", "Market Street Garage", "market", "one of Wrobel's men taken with stolen freight", .7f, false, night);
        }

        /// <summary>At most one quarrel at a time: words, then broken windows, then a clash, and then somebody settles it.</summary>
        void Conflict(Rackets r, int night)
        {
            if (Fight == null || Fight.Outcome != "")
            {
                if (night - LastQuarrel < 4) return;
                var z = Zones.Where(z => z.Holder != "" && z.Rival != "" && z.Push >= .5f && z.Rival != Danny && z.Holder != Danny && Between(z.Holder, z.Rival, night) == null).OrderByDescending(z => z.Push).FirstOrDefault();
                if (z == null) return;
                Fight = new Quarrel { A = z.Rival, B = z.Holder, Zone = z.Id, Night = night };
                Tell($"{NameOf(z.Rival)} and {NameOf(z.Holder)} are at odds over {z.Name}", night, true, z.Id);
                return;
            }
            var f = Fight;
            var zone = Area(f.Zone); var a = Get(f.A); var b = Get(f.B);
            if (zone == null || a == null || b == null) { Fight = null; return; }
            f.Steps++;
            if (f.Stage == "words") { f.Stage = "pressure"; Press(zone, f.A, .08f, night, ""); Tell($"Windows were broken on {zone.Name}", night, true, f.Zone); return; }
            if (f.Stage == "pressure" && Draw.Hash("clash", night) % 2 == 0) { f.Stage = "clash"; return; }
            if (f.Stage == "pressure" && f.Steps < 4) return;
            // it comes to it, or it is talked out: by men and nerve, and whoever Danny stood with
            float pa = a.Men * (.6f + a.Nerve) + (f.Side == f.A ? 4 : 0) + Draw.Hash("a", night) % 4;
            float pb = b.Men * (.6f + b.Nerve) + (f.Side == f.B ? 4 : 0) + zone.Hold * 4 + Draw.Hash("b", night) % 4;
            if (f.Stage == "clash")
            {
                a.Men = Math.Max(2, a.Men - 1); a.Hurt++; b.Men = Math.Max(2, b.Men - 1); b.Hurt++;
                a.Police = Mathf.Min(3, a.Police + .5f); b.Police = Mathf.Min(3, b.Police + .5f);
                r.Intel.Observe("zone/" + zone.Id, Cap(zone.Name), zone.District, $"a fight between {a.Short}'s men and {b.Short}'s", .9f, false, night);
            }
            Settle(pa > pb ? f.A : f.B, night, f.Stage == "clash" ? "after a night nobody on the street will describe" : "talked out, and not for nothing");
        }

        public void Settle(string winner, int night, string how)
        {
            var f = Fight; var zone = f != null ? Area(f.Zone) : null;
            if (zone == null) return;
            f.Outcome = winner; LastQuarrel = night;
            if (winner == f.A && zone.Holder != f.A) Turn(zone, f.A, night, how);
            else { zone.Push = .1f; zone.Hold = Mathf.Min(1, zone.Hold + .2f); Tell($"{NameOf(zone.Holder)} kept {zone.Name}, {how}", night, true, zone.Id); }
            string loser = winner == f.A ? f.B : f.A;
            Agree(f.A, f.B, "settled", night + 5, $"quiet for now over {zone.Name}");
            Warm(winner, loser, -.2f);
        }

        /// <summary>After a load: no street or business held by somebody who does not exist.</summary>
        public int Mend()
        {
            int put = 0;
            bool Real(string id) => id == "" || id == Danny || Get(id) != null;
            foreach (var z in Zones) { if (!Real(z.Holder)) { z.Holder = ""; put++; } if (!Real(z.Rival) || z.Rival == z.Holder) { if (z.Rival != "") put++; z.Rival = ""; z.Push = 0; } }
            foreach (var f in Fronts) { if (!Real(f.Boss)) { f.Boss = ""; put++; } if (!Real(f.Pays)) { f.Pays = ""; f.Rate = 0; put++; } }
            if (Fight != null && (Area(Fight.Zone) == null || !Real(Fight.A) || !Real(Fight.B))) { Fight = null; put++; }
            return put;
        }
    }
}
