using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: a night's work, for people who have some. It is asked for in ordinary talk and is nobody's quest: a round of
    /// collections, a case of something, a debt, a car, a door to stand at, an envelope, a look at who comes and goes, a few
    /// hours on the hooks. What there is and what it pays follows the night, the quarter, Danny's name and how he left the
    /// last job; the same work over again pays less until it has rested, and nobody has more than one thing for him a night.
    /// </summary>
    public class Livelihood
    {
        public const string Protection = "protection", Bootleg = "bootleg", Collect = "debt", Wheels = "car", Guard = "guard", Courier = "courier", Watch = "watch", Dock = "dock", Smuggle = "smuggle";
        public static readonly string[] Kinds = { Protection, Bootleg, Collect, Wheels, Guard, Courier, Watch, Dock, Smuggle };
        /// <summary>At most so many jobs in hand, and so many done in one night.</summary>
        public const int InHand = 2, ANight = 4;
        /// <summary>How long Danny stands at a door or across from one, in the city's minutes; and how many turns on the hooks make a shift.</summary>
        public const float GuardFor = 80, WatchFor = 45;
        public const int Hooks = 3;

        public class Job
        {
            public int Id;
            public string Kind = "", From = "", Place = "", To = "", Target = "", Step = "go", Words = "";
            /// <summary>A round's stops: who is still to be seen, by name.</summary>
            public List<string> Stops = new();
            public int Pay, Night, Carried, Expected;
            public double Until;
            public float Risk, Spent;
            public bool Ready => Step == "back";
        }

        public class Entry { public string Kind = "", From = "", How = ""; public int Night, Pay; }

        public List<Job> Jobs = new();
        public List<Entry> Done = new();
        /// <summary>How tired each kind of work is: up with every job, down with every night.</summary>
        public Dictionary<string, float> Wear = new();
        /// <summary>By employer: the last night he worked for them, how it has gone (good less bad), and what he owes them.</summary>
        public Dictionary<string, int> Last = new(), Standing = new(), Owing = new();
        public int Next = 1, Tonight;

        /// <summary>One line of work that somebody has: the words are said with {place}, {who} and {pay} filled in.</summary>
        public class Gig { public string From, Kind, Words, Target = ""; public string[] To = Array.Empty<string>(); public int Pay; public float Risk; }

        // who@where: somebody of the new places, and the place
        static readonly string[] Letters = { "crane@crane", "goodwin@merchants", "prentiss@prentiss", "thwaite@library", "ravenel@ravenel", "ezra@funeral", "hale@nightschool", "stokes@unclaimed" };
        static readonly string[] Bars = { "kit@kits", "woodbar@woodshed", "captain@samovar", "lou@smiling", "hattie@marquis" };

        public static readonly Gig[] Gigs =
        {
            new() { From = "rourke", Kind = Protection, Pay = 500, Risk = .25f, To = new[] { "weil@tailor", "belka@belka", "greer@arcade", "zora@zora" }, Words = "\"Regular's collector has the mumps. At forty.\" Rourke writes on the back of a menu. \"{who}. They know what it's for. You bring it here, all of it, and {pay} of it's yours.\"" },
            new() { From = "kaz", Kind = Protection, Pay = 600, Risk = .35f, To = new[] { "cantor@birds", "roth@exchange", "kasimir@marionettes", "lipska@lipski" }, Words = "\"My cousin does the Market round. My cousin is in love, he forgets doors.\" Kaz holds up fingers. \"{who}. Be polite, they're customers. {pay}, when it's on this table.\"" },
            new() { From = "prantl", Kind = Bootleg, Pay = 600, Risk = .35f, To = Bars, Words = "\"There is a case that isn't on the books,\" says Prantl to the vat. \"For {place}. It's awake, the yeast, so don't shake it. {pay}.\"" },
            new() { From = "sal", Kind = Bootleg, Pay = 450, Risk = .25f, To = Bars, Words = "\"I got a hatbox here,\" says Sal, \"that clinks. {place} is waiting for it. {pay}, and you never had a haircut.\"" },
            new() { From = "krantz", Kind = Collect, Risk = .15f, Words = "Krantz takes out a card. \"{who}. {sum}. I'm not asking you to frighten anybody, that's Dugan's department. I'm asking you to be seen to have asked. A fifth is yours.\"" },
            new() { From = "vi", Kind = Collect, Risk = .1f, Words = "\"It's {who}, dear. {sum}, and not a word to me about it, and I sent a card at Christmas.\" She fills your cup. \"Just let them see your nice face. You'll have a fifth.\"" },
            new() { From = "toth", Kind = Collect, Risk = .2f, Words = "\"{who}!\" Toth spreads his hands as if it were good news. \"{sum}! They've forgotten. People forget. You remind them, I give you better than a fifth, everybody is friends.\"" },
            new() { From = "scalise", Kind = Collect, Risk = .3f, Words = "Scalise is cleaning a small mirror on a stick. \"{who}. {sum}. You can bring it, or you can bring them.\" He breathes on the glass. \"Better than a quarter, for the money. For the other I pay Ox.\"" },
            new() { From = "tobin", Kind = Wheels, Pay = 1800, Risk = .5f, Target = "bakery_van", Words = "\"I'm a van short, and I've a man who'll paint one.\" Tobin looks at the ceiling. \"If a baker's van was to be left outside my doors, I'd not ask what became of the bread. {pay}, if it still looks like a van.\"" },
            new() { From = "captain", Kind = Wheels, Pay = 1500, Risk = .5f, Target = "taxi", Words = "\"In this city one drives for a company, or one owns,\" says Dragunov. \"I have a driver who would like to own. A yellow one. He doesn't need the papers. {pay}, at our door.\"" },
            new() { From = "lou", Kind = Wheels, Pay = 1700, Risk = .5f, Target = "coupe", Words = "Smiling Lou smiles. \"Fella lost his shirt here, and it turns out his shirt's still going at it with his wife. He'd like the wife's fella's roadster to go missing. Any roadster. He won't know. {pay}.\"" },
            new() { From = "tobin", Kind = Guard, Pay = 700, Risk = .4f, To = new[] { "@tobin" }, Words = "\"My night man's seen a ghost, he says, with a crowbar.\" Tobin pushes a chair at you with his foot. \"Stand outside the doors an hour and a bit and be bigger than a ghost. {pay}.\"" },
            new() { From = "goodwin", Kind = Guard, Pay = 800, Risk = .35f, To = new[] { "@moss", "@tailor", "@bank" }, Words = "\"One of our members has had his window looked into,\" says Goodwin. \"{place}. Repeatedly. By the same hat. If a man stood there this evening... {pay}. The Association has a fund.\"" },
            new() { From = "foreman", Kind = Guard, Pay = 650, Risk = .4f, To = new[] { "@site" }, Words = "\"Brick walks,\" says the foreman. \"Lead walks. Last week a mixer walked, and it weighs half a ton. Stand here an hour and a bit and let them see you. {pay}.\"" },
            new() { From = "pike", Kind = Courier, Pay = 400, Risk = .1f, To = Letters, Words = "\"It's only a letter,\" says Pike. She's written it by hand and sealed it with wax, and she isn't in the habit. \"{place}. Into the hand it's meant for. {pay}.\"" },
            new() { From = "ida", Kind = Courier, Pay = 350, Risk = .1f, To = Letters, Words = "\"Proofs. For {place}, so they can tell me what I can't print before I print it.\" Ida holds out a long envelope and doesn't let go at once. \"{pay}. Don't read it on the way, it'll spoil the paper.\"" },
            new() { From = "crane", Kind = Courier, Pay = 500, Risk = .15f, To = new[] { "penhallow@nightcourt", "goodwin@merchants", "ravenel@ravenel", "krantz@krantz", "ezra@funeral" }, Words = "\"A document,\" says Crane, \"of no interest. {place}. My boy has been followed twice this week, and he's a dull boy.\" He slides it over. \"{pay}. You haven't been here.\"" },
            new() { From = "tierney", Kind = Watch, Pay = 550, Risk = .2f, To = new[] { "@krantz", "@merchants", "@scalise", "@samovar", "@league" }, Words = "\"I can't sit outside {place} again, they've started bringing me coffee.\" Tierney tears a page off. \"Stand across the way for three quarters of an hour. Who goes in, who comes out, who's sorry. {pay}.\"" },
            new() { From = "whisper", Kind = Watch, Pay = 300, Risk = .2f, To = new[] { "@smiling", "@toth", "@kits", "@arcade" }, Words = "\"Fella asked me who calls at {place}. I said I'd hear.\" Whisper touches the wire. \"I can't hear that far. You go look for me, three quarters of an hour. {pay}. It's half what I'm getting.\"" },
            new() { From = "u_brody", Kind = Dock, Pay = 450, Risk = .05f, To = new[] { "@zone/northdock" }, Words = "\"I'm two men short on the hooks. You've got two arms.\" Brody looks at your shoes, and lets it pass. \"Three turns, and I sign you off at {pay}. It's honest. You'll hate it.\"" },
            new() { From = "u_hegarty", Kind = Dock, Pay = 400, Risk = .1f, To = new[] { "@zone/southdock" }, Words = "\"There's a gang on the customs docks that's drunk to a man,\" says Hegarty. \"Three turns with a hook. {pay}, and nobody'll ask you for a card. They wouldn't dare.\"" },
            new() { From = "u_moe", Kind = Smuggle, Pay = 1100, Risk = .55f, Target = "zone/northdock", To = new[] { "woodbar@woodshed", "fell@fell", "lipska@lipski", "captain@samovar" }, Words = "\"There's a parcel come off a boat that never stopped here.\" Moe holds his hands a foot apart. \"North docks, behind the bollard. It wants to be at {place}. The customs would like it too. {pay}.\"" }
        };

        // ------------------------------------------------------------------ what there is tonight

        public bool Has(string from) => Jobs.Exists(j => j.From == from);
        public Job Of(string from) => Jobs.Find(j => j.From == from);
        float Worn(string kind) => Wear.TryGetValue(kind, out var w) ? w : 0;
        int Stands(string from) => Standing.TryGetValue(from, out var s) ? s : 0;
        public int Owes(string from) => Owing.TryGetValue(from, out var c) ? c : 0;

        static string District(Gig g) => g.From switch { "rourke" or "sal" or "vi" or "tierney" or "whisper" => "riverside", "kaz" or "captain" or "lou" or "toth" => "market", "krantz" or "goodwin" or "pike" or "ida" or "crane" => "halloran", _ => "yards" };

        /// <summary>Why they have nothing for him, as they would put it; "" when they might have.</summary>
        string No(string from, Rackets r)
        {
            if (Owes(from) > 0) return "owes";
            if (Jobs.Count >= InHand) return "hands";
            if (Last.TryGetValue(from, out int n) && n >= r.Night) return "again";
            if (Tonight >= ANight) return "enough";
            var how = r.Memory.Attitude(from, r.Night);
            if (how.y < -2.5f || Stands(from) <= -3) return "cross";
            if (from == "rourke" && (r.Boss.Ban || r.Boss.Trust < 25)) return "cross";
            if (from == "kaz" && r.Orgs.Started && r.Orgs.Feels(Organizations.Danny, "wrobel") < -.45f) return "cross";
            // the respectable ones read the papers
            if (from is "pike" or "ida" or "goodwin" or "crane" && r.Underworld.Heat >= 4f) return "hot";
            return "";
        }

        /// <summary>What this person has for Danny tonight, or null. The same answer all night, however often he asks.</summary>
        public Job Offer(string from, Rackets r, bool sure = false, string kind = null)
        {
            var mine = Gigs.Where(g => g.From == from && (kind == null || g.Kind == kind)).ToList();
            if (mine.Count == 0 || !sure && No(from, r) != "") return null;
            int seed = Draw.Hash("work", from, r.Night);
            // some nights there is nothing; less often so for a man who gets things done
            float chance = .62f + Mathf.Clamp(Stands(from), -3, 4) * .06f + r.Name.Respect * .02f;
            if (!sure && seed % 1000 / 1000f > chance) return null;
            var gig = mine[seed / 7 % mine.Count];
            var j = new Job { Kind = gig.Kind, From = from, Night = r.Night, Target = gig.Target, Risk = Risky(gig, r) };
            int pick = seed / 91;
            switch (gig.Kind)
            {
                case Protection:
                    for (int i = 0; i < gig.To.Length && j.Stops.Count < 2; i++) j.Stops.Add(gig.To[(pick + i) % gig.To.Length]);
                    (j.To, j.Place) = Split(j.Stops[0]);
                    j.Expected = 1500 + pick % 5 * 200;
                    break;
                case Collect:
                    var d = r.Debts.To(from).Where(x => x.Mood != "hiding" && x.Asked != r.Night && (x.Missed > 0 || x.Due <= r.Night + 1)).OrderByDescending(x => x.Missed).ThenBy(x => Draw.Hash(x.Id, r.Night)).FirstOrDefault();
                    if (d == null) return null;
                    (j.Target, j.To, j.Place) = (d.Id, d.Who, d.Place);
                    j.Expected = Mathf.Min(d.Owed, d.Each * Mathf.Clamp(1 + d.Missed, 1, 3));
                    break;
                case Wheels: (j.To, j.Place) = (from, Home(from)); break;
                default: (j.To, j.Place) = Split(gig.To[pick % gig.To.Length]); break;
            }
            if (gig.Kind == Smuggle) j.Step = "fetch";
            j.Pay = gig.Kind == Collect ? Mathf.RoundToInt(j.Expected * Debts.Of(from).Cut * Tired(Collect) / 25f) * 25 : Price(gig, r);
            j.Words = gig.Words;
            return j;
        }

        static (string who, string place) Split(string s) { int at = s.IndexOf('@'); return (s.Substring(0, at), s.Substring(at + 1)); }
        /// <summary>Where an employer's own door is, for a car left before it.</summary>
        static string Home(string from) => from switch { "captain" => "samovar", "lou" => "smiling", _ => from };

        float Tired(string kind) => 1f / (1f + .35f * Worn(kind));

        /// <summary>A quarter that is quarrelled over, or hot, pays more for the same errand and is likelier to go wrong.</summary>
        static float Trouble(Gig g, Rackets r)
        {
            string d = District(g);
            float t = Mathf.Clamp01(r.Underworld.Heat / 8f) * .5f;
            foreach (var z in r.Orgs.Zones) if (z.District == d && z.State(r.Night) != "controlled" && z.State(r.Night) != "neutral") t += .12f;
            return Mathf.Clamp01(t);
        }

        static float Risky(Gig g, Rackets r) => Mathf.Clamp(g.Risk + Trouble(g, r) * .35f - r.Name.Fear * .01f, .02f, .9f);

        int Price(Gig g, Rackets r)
        {
            float k = 1f + Trouble(g, r) * .5f + Mathf.Clamp(r.Name.Respect, -3, 8) * .03f + Mathf.Clamp(Stands(g.From), -3, 6) * .04f + Mathf.Clamp(r.Memory.Attitude(g.From, r.Night).y, -2, 4) * .025f;
            return Mathf.Max(100, Mathf.RoundToInt(g.Pay * k * Tired(g.Kind) / 25f) * 25);
        }

        public string Refusal(string from, Rackets r) => No(from, r);

        public Job Take(Job j, Rackets r, double now)
        {
            j.Id = Next++;
            j.Night = r.Night;
            Last[j.From] = r.Night;
            if (j.Kind == Courier) j.Until = now + 300;   // a letter is wanted tonight
            Jobs.Add(j);
            if (j.Kind == Collect && r.Debts.Get(j.Target) is { } d) d.Known = true;
            return j;
        }

        // ------------------------------------------------------------------ how it ends

        /// <summary>Done, and paid for. What a round or a debt brought in goes over, and his share comes back.</summary>
        public int Finish(Job j, Rackets r, float share = 1f, string how = "done")
        {
            int pay = Mathf.RoundToInt(j.Pay * Mathf.Clamp01(share) / 25f) * 25;
            Jobs.Remove(j);
            r.Money += pay;
            Tonight++;
            Wear[j.Kind] = Worn(j.Kind) + 1f;
            Standing[j.From] = Mathf.Min(8, Stands(j.From) + (share >= .5f ? 1 : 0));
            r.Memory.Remember(j.From, "deal", r.Night, "did a job of work");
            Log(j, how, pay, r);
            return pay;
        }

        public void Fail(Job j, Rackets r, string how, bool lied = false)
        {
            Jobs.Remove(j);
            Standing[j.From] = Mathf.Max(-6, Stands(j.From) - (lied ? 2 : 1));
            r.Memory.Remember(j.From, lied ? "lie" : how == "gave it back" ? "dispute" : "broken_promise", r.Night, how);
            Log(j, how, 0, r);
        }

        void Log(Job j, string how, int pay, Rackets r)
        {
            Done.Add(new Entry { Kind = j.Kind, From = j.From, How = how, Night = r.Night, Pay = pay });
            if (Done.Count > 30) Done.RemoveAt(0);
        }

        /// <summary>He never came back with what he collected: it is remembered to the cent.</summary>
        void Kept(Job j, Rackets r)
        {
            Owing[j.From] = Owes(j.From) + j.Carried;
            Fail(j, r, "kept the money", true);
            r.Debts.Note(r.Night, "kept", Conversations.Names.TryGetValue(j.From, out var n) ? n : j.From, $"Danny Mercer is walking about with {Rackets.Dollars(j.Carried)} that isn't his.");
        }

        public bool Repay(string from, Rackets r)
        {
            int c = Owes(from);
            if (c <= 0 || r.Money < c) return false;
            r.Money -= c;
            Owing.Remove(from);
            r.Memory.Remember(from, "deal", r.Night, "gave back what he had kept");
            return true;
        }

        public void EndNight(Rackets r)
        {
            Tonight = 0;
            foreach (var k in Wear.Keys.ToList()) { Wear[k] = Mathf.Max(0, Wear[k] - .5f); if (Wear[k] <= 0) Wear.Remove(k); }
            foreach (var j in Jobs.ToList())
            {
                if (j.Kind == Collect && r.Debts.Get(j.Target) is not { Open: true } && j.Carried == 0) { Jobs.Remove(j); continue; }   // it settled itself
                if (r.Night - j.Night < 2 && !(j.Kind == Courier && r.Night > j.Night)) continue;
                if (j.Carried > 0) Kept(j, r);
                else Fail(j, r, "never turned up");
            }
        }

        /// <summary>Loose ends in a save: a job for somebody or some debt that is no more.</summary>
        public void Mend(Rackets r) => Jobs.RemoveAll(j => j == null || !Kinds.Contains(j.Kind) || j.Kind == Collect && r.Debts.Get(j.Target) == null);

        // ------------------------------------------------------------------ in a few words

        /// <summary>The game says what a place is called.</summary>
        public static Func<string, string> Named = p => p;

        public static string Title(string kind) => kind switch
        {
            Protection => "Collections", Bootleg => "A delivery", Collect => "A debt", Wheels => "A car", Guard => "A door to watch", Courier => "A letter", Watch => "Eyes open", Dock => "On the hooks", Smuggle => "A parcel", _ => "Work"
        };

        static string Name(string who) => Conversations.Names.TryGetValue(who, out var n) ? n : who;

        /// <summary>The one line shown while he has it to do.</summary>
        public static string Line(Job j) => j.Ready ? $"{Title(j.Kind)}: back to {Name(j.From)}{(j.Carried > 0 ? $" with {Rackets.Dollars(j.Carried)}" : "")}." : j.Kind switch
        {
            Protection => $"Collections for {Name(j.From)}: {string.Join(", ", j.Stops.Select(s => Name(Split(s).who)))}.",
            Collect => $"A debt for {Name(j.From)}: {Name(j.To)}, {Named(j.Place)}.",
            Bootleg => $"A case for {Named(j.Place)}. Keep clear of the police.",
            Smuggle => j.Step == "fetch" ? "A parcel on the north docks, by the bollard." : $"The parcel, to {Named(j.Place)}. Keep clear of the police.",
            Courier => $"A letter for {Name(j.To)}, {Named(j.Place)}, tonight.",
            Wheels => $"{(j.Target == "taxi" ? "A yellow cab" : j.Target == "coupe" ? "A roadster" : "A baker's van")}, left outside {Named(j.Place)}.",
            Guard => $"Stand guard outside {Named(j.Place)}{(j.Spent > 0 ? $": {Mathf.Max(1, Mathf.CeilToInt(GuardFor - j.Spent))} minutes more" : "")}.",
            Watch => $"Watch {Named(j.Place)} from across the way{(j.Spent > 0 ? $": {Mathf.Max(1, Mathf.CeilToInt(WatchFor - j.Spent))} minutes more" : "")}.",
            Dock => $"On the hooks at {Named(j.Place)}{(j.Spent > 0 ? $": {Hooks - (int)j.Spent} turns more" : "")}.",
            _ => ""
        };
        public static (string who, string place) Stop(string s) => Split(s);
    }
}
