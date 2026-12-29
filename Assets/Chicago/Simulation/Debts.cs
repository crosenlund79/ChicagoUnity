using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: who in the city owes whom. Four lenders, each with a door, a manner and somebody who calls; and their customers,
    /// some of whom Danny knows already. Every few nights a payment falls due and is made or not, out of what the customer
    /// has; what is missed grows, and what the lender does about it depends on the lender. None of it waits for Danny. He can
    /// collect for them, cover for somebody, give time that isn't his to give, or keep some of it for himself.
    /// </summary>
    public class Debts
    {
        public class Lender
        {
            public string Id, Name, Short, Place, Caller, CallerName, District, Manner;
            /// <summary>What a missed payment adds (of what is owed), how rough they are (0..1), what Danny keeps of what he brings.</summary>
            public float Adds, Hard, Cut;
        }

        public static readonly Lender[] Lenders =
        {
            new() { Id = "krantz", Name = "Leopold Krantz", Short = "Krantz", Place = "krantz", Caller = "dugan", CallerName = "Moose Dugan", District = "halloran", Adds = .08f, Hard = .35f, Cut = .2f,
                Manner = "Buys paper at ten cents on the dollar and collects the dollar. All of it legal." },
            new() { Id = "vi", Name = "Violet Amory", Short = "Aunt Vi", Place = "aunt_vi", Caller = "ferdy", CallerName = "Ferdy Amory", District = "riverside", Adds = .1f, Hard = .25f, Cut = .2f,
                Manner = "Lends to women and shopkeepers over a cup of tea. Knows everybody's mother, and would hate to have to write to her." },
            new() { Id = "toth", Name = "Gaspar Toth", Short = "Toth", Place = "toth", Caller = "imre", CallerName = "Imre", District = "market", Adds = .14f, Hard = .5f, Cut = .22f,
                Manner = "Lends at the works gates on pay day and takes it back the next. Sells what he can't collect." },
            new() { Id = "scalise", Name = "Nick Scalise", Short = "Scalise", Place = "scalise", Caller = "ox", CallerName = "Ox Bielski", District = "yards", Adds = .22f, Hard = .95f, Cut = .28f,
                Manner = "They call him the Dentist. He sells dental chairs, and nobody has ever seen one leave." }
        };
        public static Lender Of(string id) => Lenders.FirstOrDefault(l => l.Id == id);
        public static Lender Calls(string caller) => Lenders.FirstOrDefault(l => l.Caller == caller);

        public class Debt
        {
            public string Id = "", Lender = "", Who = "", Name = "", Place = "", What = "", Mood = "steady", Look = "";
            /// <summary>Cents: what was lent, what is owed now, what is due each time.</summary>
            public int Lent, Owed, Each;
            /// <summary>The next night a payment is due; how many in a row were missed; the nights since something happened to them.</summary>
            public int Due, Missed, Hurt = -99, Closed = -99, Asked = -99;
            /// <summary>How well they can pay, 0..1; it wanders with the nights.</summary>
            public float Means = .6f;
            /// <summary>Danny has heard of it; they say it was paid already, and whether that is true.</summary>
            public bool Known, Disputes, Right;
            public string Last = "";
            public bool Open => Owed > 0 && Mood is not ("paid" or "fled");
            public bool AtDoor => Who.StartsWith("debtor:");
        }

        public class Event { public int Night; public string Text = "", Who = "", Kind = ""; public bool Told; }

        public List<Debt> Book = new();
        public List<Event> Events = new();

        static Debt D(string id, string lender, string who, string name, string place, int dollars, int each, float means, string what, string look = "", int missed = 0, int due = 2) => new()
        { Id = id, Lender = lender, Who = who, Name = name, Place = place, Lent = dollars * 100, Owed = dollars * 100, Each = each * 100, Means = means, What = what, Look = look, Missed = missed, Due = due, Mood = missed >= 2 ? "desperate" : missed == 1 ? "frightened" : "steady" };

        /// <summary>Who owed whom on the night the story opens. Those with a door of their own are new; the rest Danny may know.</summary>
        static IEnumerable<Debt> First()
        {
            yield return D("weil", "krantz", "weil", "Tobias Weil", "tailor", 40, 5, .55f, "the rent on the shop, last winter");
            yield return D("moss", "krantz", "moss", "Gideon Moss", "moss", 55, 6, .5f, "a dead man's library that turned out to be sermons", due: 3);
            yield return D("bellini", "krantz", "bellini", "The Great Bellini", "orpheus", 210, 12, .3f, "a curtain, a piano, and a trunk with a false side", missed: 1, due: 4);
            yield return D("belka", "vi", "belka", "Anton Belka", "belka", 25, 4, .75f, "leather, and a new last");
            yield return D("novak", "vi", "novak", "Mr. Novak", "grocery", 30, 4, .8f, "the icebox, after the old one died in July", due: 3);
            yield return D("mooney", "scalise", "mooney", "Mooney", "tobin", 60, 8, .4f, "a horse called Lucky Dime", missed: 1);
            yield return D("koss", "vi", "debtor:koss", "Wanda Koss", "riverside/21", 35, 4, .5f, "her sister's operation", "patron_woman", 1, 3);
            yield return D("lucey", "scalise", "debtor:lucey", "Tom Lucey", "riverside/2", 80, 10, .15f, "a sick kid, and then a poker game to pay for the sick kid", "worker", 2);
            yield return D("ryan", "toth", "debtor:ryan", "Ed Ryan", "riverside/64", 45, 6, .3f, "eating, since Harmon's let him go", "patron_man", 1);
            yield return D("sokol", "toth", "debtor:sokol", "Jan Sokol", "halloran/33", 70, 9, .55f, "an oven that came without a chimney", "grocer", 0, 4);
            yield return D("burke", "toth", "debtor:burke", "Nora Burke", "halloran/5", 28, 4, .45f, "a headstone", "lady", 0, 3);
            yield return D("feig", "krantz", "debtor:feig", "Morris Feig", "halloran/22", 95, 10, .4f, "a cigar stand in a building they then pulled down", "clerk", 1, 5);
        }

        /// <summary>A new game, or a save from before there were debts: the book is opened as of tonight.</summary>
        public void Begin(int night)
        {
            Book.RemoveAll(d => d == null || Of(d.Lender) == null);
            foreach (var d in First())
            {
                if (Book.Exists(b => b.Id == d.Id)) continue;
                d.Due += night - 1;
                Book.Add(d);
            }
            foreach (var d in Book.Where(d => d.AtDoor)) Conversations.Names[d.Who] = d.Name;
        }

        public Debt Get(string id) => Book.Find(d => d.Id == id);
        /// <summary>What somebody owes, as far as it is still open.</summary>
        public Debt By(string who) => Book.Find(d => d.Who == who && d.Open);
        public IEnumerable<Debt> To(string lender) => Book.Where(d => d.Lender == lender && d.Open);

        public Event Note(int night, string kind, string who, string text)
        {
            var e = new Event { Night = night, Kind = kind, Who = who, Text = text };
            Events.Add(e);
            if (Events.Count > 30) Events.RemoveAt(0);
            return e;
        }

        /// <summary>The latest thing the street has to say about money, if it is fresh.</summary>
        public Event Fresh(int night) => Events.LastOrDefault(e => night - e.Night <= 2);

        void Settle(Debt d)
        {
            if (d.Mood is "paid" or "fled") return;
            if (d.Owed <= 0) { d.Mood = "paid"; d.Owed = 0; d.Missed = 0; }
            else d.Mood = d.Missed >= 2 ? "desperate" : d.Missed == 1 ? "frightened" : "steady";
        }

        // ------------------------------------------------------------------ nights

        public void EndNight(Rackets r)
        {
            int night = r.Night;
            Begin(night);
            foreach (var d in Book.ToList())
            {
                var l = Of(d.Lender);
                float Roll(string what) => Draw.Hash("debt", d.Id, what, night) % 1000 / 1000f;
                if (!d.Open)
                {
                    // nobody in this city stays out of debt: some weeks on, the same people are back at the same doors, or a poorer one is
                    if (d.Closed < 0) d.Closed = night;
                    if (d.Mood == "paid" && night - d.Closed >= 9 && Roll("again") < .25f)
                    {
                        (d.Owed, d.Missed, d.Mood, d.Closed, d.Due, d.Disputes) = (d.Lent, 0, "steady", -99, night + 4, false);
                        d.Last = "borrowed again";
                        Note(night, "borrowed", d.Name, $"{d.Name} has been to see {l.Short} again.");
                    }
                    continue;
                }
                d.Means = Mathf.Clamp(d.Means + (Roll("means") - .5f) * .16f, .05f, .95f);
                if (d.Mood == "hiding" && Roll("back") < .35f) { d.Mood = "desperate"; d.Last = "came home"; }
                if (night < d.Due) continue;
                d.Due = night + 4;
                bool hiding = d.Mood == "hiding";
                if (!hiding && Roll("pays") < d.Means)
                {
                    int paid = Mathf.Min(d.Owed, d.Each);
                    d.Owed -= paid;
                    d.Missed = 0;
                    d.Disputes = false;
                    d.Last = $"paid {Rackets.Dollars(paid)}";
                    Settle(d);
                    if (d.Mood == "paid") Note(night, "cleared", d.Name, $"{d.Name} has paid off {l.Short}. Drinks were bought, on credit.");
                    // sometimes the money goes as far as whoever calls for it, and no further
                    else if (l.Hard > .3f && Roll("skim") < .12f) { d.Disputes = d.Right = true; d.Owed += paid; d.Last = $"paid {l.CallerName}, who has no memory of it"; }
                    continue;
                }
                d.Missed++;
                d.Owed += Mathf.RoundToInt(d.Owed * l.Adds / 50f) * 50;
                d.Last = d.Missed == 1 ? "missed a payment" : $"missed {d.Missed} payments";
                if (!hiding) Settle(d);
                if (d.Missed == 1 && Roll("argue") < .2f) { d.Disputes = true; d.Right = false; }
                if (d.Missed < 2) continue;
                float rough = Roll("rough");
                if (d.Missed >= 4 && Roll("flee") < .5f)
                {
                    if (d.AtDoor) { d.Mood = "fled"; d.Closed = night; Note(night, "fled", d.Name, $"{d.Name} went out for cigarettes with a suitcase. {l.Short} would like a word."); }
                    else Sold(d, l, night);
                }
                else if (rough < l.Hard * .55f) Beaten(d, l, r);
                else if (l.Id != "krantz" && rough > .82f) Sold(d, l, night);
                else if (d.AtDoor && Roll("hide") < .4f) { d.Mood = "hiding"; Note(night, "hiding", d.Name, $"{d.Name} isn't answering the door. {l.CallerName} knocks anyway."); }
                else Note(night, "called", d.Name, $"{l.CallerName} was seen outside {d.Name}'s, not doing anything.");
            }
        }

        void Beaten(Debt d, Lender l, Rackets r)
        {
            d.Hurt = r.Night;
            d.Means = Mathf.Max(.05f, d.Means - .1f);
            // it shakes something loose: a ring, a brother-in-law
            int got = Mathf.Min(d.Owed, d.Each);
            d.Owed -= got;
            d.Missed = Mathf.Max(1, d.Missed - 1);
            d.Last = l.Hard > .8f ? "was taken to see Scalise" : $"had a visit from {l.CallerName}";
            Settle(d);
            Note(r.Night, "hurt", d.Name, l.Hard > .8f ? $"{d.Name} says it was a car door. Nobody asked which finger." : $"{d.Name} walked into {l.CallerName}. That's how it's being told.");
        }

        void Sold(Debt d, Lender l, int night)
        {
            if (d.Lender == "krantz") { d.Last = "Krantz wrote, politely, for the third time"; return; }
            d.Lender = "krantz";
            d.Missed = 1;
            d.Due = night + 5;
            d.Last = $"sold by {l.Short} to Krantz";
            Settle(d);
            Note(night, "sold", d.Name, $"{l.Short} has sold {d.Name}'s paper to Krantz. Ten cents on the dollar.");
        }

        // ------------------------------------------------------------------ what Danny does about it

        /// <summary>What they can put in his hand tonight: asked for, or leaned on (cents). Nothing twice in a night.</summary>
        public int Gives(Debt d, bool lean, Rackets r)
        {
            if (!d.Open || d.Asked == r.Night) return 0;
            float have = d.Means + r.Name.Respect * .015f + (lean ? .35f + r.Name.Fear * .03f : 0) - d.Missed * .06f - (r.Night - d.Hurt < 4 ? .2f : 0);
            float roll = Draw.Hash("gives", d.Id, r.Night) % 1000 / 1000f;
            int due = Mathf.Min(d.Owed, d.Each * Mathf.Clamp(1 + d.Missed, 1, 3));
            if (roll < have * .75f) return due;
            if (roll < have + .15f) return Mathf.Max(100, due / 2 / 50 * 50);
            return 0;
        }

        /// <summary>Money taken from a customer, whoever ends up with it.</summary>
        public void Took(Debt d, int cents, bool lean, Rackets r)
        {
            d.Asked = r.Night;
            d.Owed = Mathf.Max(0, d.Owed - cents);
            if (cents >= d.Each) d.Missed = 0; else if (cents > 0) d.Missed = Mathf.Max(0, d.Missed - 1);
            if (cents > 0) d.Due = Mathf.Max(d.Due, r.Night + 3);
            d.Last = cents > 0 ? $"gave Danny Mercer {Rackets.Dollars(cents)}" : "had nothing for Danny Mercer";
            Settle(d);
            if (d.Mood == "paid") d.Closed = r.Night;
            string who = d.Who;
            if (lean)
            {
                r.Memory.Remember(who, "threat", r.Night, "leaned on them for " + Of(d.Lender).Short);
                r.Name.Did("extortion", true, r.Night, "collecting from " + d.Name);
                if (cents == 0 && d.AtDoor) { d.Mood = "hiding"; Note(r.Night, "hiding", d.Name, $"{d.Name} has stopped answering the door, since Danny Mercer knocked on it."); }
            }
            else r.Memory.Remember(who, "deal", r.Night, "was civil about the money");
        }

        /// <summary>He lets them off for now, on his own say.</summary>
        public void Waits(Debt d, Rackets r)
        {
            d.Asked = r.Night;
            d.Due = Mathf.Max(d.Due, r.Night + 3);
            d.Last = "was given time by Danny Mercer";
            r.Memory.Remember(d.Who, "favour", r.Night, "gave them time");
        }

        /// <summary>He pays some of it himself.</summary>
        public int Covers(Debt d, int cents, Rackets r)
        {
            cents = Mathf.Min(cents, d.Owed, r.Money);
            if (cents <= 0) return 0;
            r.Money -= cents;
            d.Owed -= cents;
            d.Missed = 0;
            d.Due = r.Night + 5;
            d.Asked = r.Night;
            d.Last = $"had {Rackets.Dollars(cents)} paid by Danny Mercer";
            Settle(d);
            if (d.Mood == "paid") { d.Closed = r.Night; Note(r.Night, "cleared", d.Name, $"Somebody paid off {d.Name}'s debt to {Of(d.Lender).Short}. Nobody pays off other people's debts."); }
            r.Memory.Remember(d.Who, "favour", r.Night, "paid their debt");
            r.Memory.Remember(d.Lender, "deal", r.Night, "paid somebody's debt");
            r.Name.Did("kindness", true, r.Night, "paying for " + d.Name);
            return cents;
        }

        /// <summary>A disputed payment looked into: true if the customer was right all along.</summary>
        public bool Judge(Debt d, Rackets r)
        {
            bool right = d.Right;
            d.Disputes = d.Right = false;
            if (right) { d.Owed = Mathf.Max(0, d.Owed - d.Each); d.Missed = 0; d.Last = "was right about it"; Settle(d); if (d.Mood == "paid") d.Closed = r.Night; }
            else d.Last = "wasn't telling the truth about it";
            return right;
        }

        public static string MoodWords(Debt d) => d.Mood switch
        {
            "frightened" => "frightened", "desperate" => "desperate", "hiding" => "not answering the door", "paid" => "paid up", "fled" => "gone", _ => "keeping up"
        };

        public string Line(Debt d) => $"{d.Name}: {(d.Open ? $"{Rackets.Dollars(d.Owed)} to {Of(d.Lender).Short}, " : "")}{MoodWords(d)}{(d.Last != "" ? "; " + d.Last : "")}";
    }
}
