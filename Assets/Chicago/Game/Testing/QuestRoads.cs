using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using Newtonsoft.Json;

namespace Chicago
{
    /// <summary>
    /// U013: every quest, by every road, to every outcome: said in the city's own talks, one answer after another, and only
    /// answers that are really offered. Rules only, no city: the smoke run goes through them on the ledgers of a running game.
    /// </summary>
    public class QuestRoads
    {
        readonly Func<Rackets> fresh;
        readonly Action<string, bool, string> check;
        public QuestRoads(Func<Rackets> fresh, Action<string, bool, string> check) { this.fresh = fresh; this.check = check; }

        static T Copy<T>(T o) => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(o));
        static TalkContext Context() => new() { Clock = new GameClock(), Friends = new List<string>(Affairs.Script.People.Keys), New = false };

        /// <summary>
        /// who/page: he answers so (the page has to be offered); in:place, by:place (on foot), car:place (stopped before its door);
        /// night: it ends; save: saved and loaded.
        /// </summary>
        string Walk(ref Rackets r, string quest, string road)
        {
            Page last = null;
            string with = "";
            foreach (string step in road.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (step == "night") { r.EndNight(); last = null; continue; }
                if (step == "save") { r = Copy(r); last = null; continue; }
                int colon = step.IndexOf(':');
                if (colon > 0)
                {
                    string how = step.Substring(0, colon), where = step.Substring(colon + 1);
                    r.Quests.Here = how == "in" ? where : "";
                    r.Quests.Driving = how == "car";
                    r.Quests.Near.Clear();
                    if (how != "in") r.Quests.Near.Add(where);
                    r.Quests.Update(r);
                    r.Quests.Here = ""; r.Quests.Near.Clear(); r.Quests.Driving = false;
                    last = null;
                    continue;
                }
                int cut = step.IndexOf('/');
                string who = step.Substring(0, cut), to = $"q.{quest}/{step.Substring(cut + 1)}";
                var words = new Conversations(r);
                if (last == null || with != who || !last.Choices.Exists(c => c.Id == to)) last = words.Open(who, Context());
                if (!last.Choices.Exists(c => c.Id == to)) return $"{step} is not offered ({string.Join(", ", last.Choices.Select(c => c.Id))})";
                last = words.Choose(who, to, Context());
                with = who;
                if (last == null || last.Text.Length < 3 || last.Choices.Count is 0 or > 4) return $"{step}: no page, or {last?.Choices.Count} answers";
                if (r.Money < 0) return $"{step}: below nothing";
            }
            return "";
        }

        void Road(string quest, string outcome, string how, string road, Action<Rackets> before = null, Func<Rackets, bool> after = null)
        {
            var r = fresh();
            string bad;
            try { before?.Invoke(r); bad = Walk(ref r, quest, road); }
            catch (Exception e) { bad = e.GetType().Name + " " + e.Message; }
            var s = r.Quests.Of(quest);
            if (bad == "" && (s.Stage == "missed" ? "missed" : s.Outcome) != outcome) bad = $"it stands at {s.Stage} {s.Outcome}, done {string.Join(",", s.Done)}, open {string.Join(",", s.Open)}";
            if (bad == "" && after != null && !after(r)) bad = "what should have come of it did not";
            // over is over: the same end again pays nothing, and nothing moves it afterwards
            if (bad == "" && s.Over)
            {
                int money = r.Money, times = s.Times;
                r.Quests.Do("end", quest, outcome, r); r.Quests.Update(r);
                if (r.Money != money || s.Times != times) bad = "it could be ended twice";
                if (Quests.Script.All[quest].Again == 0) { for (int i = 0; i < 8; i++) r.EndNight(); if (r.Quests.Of(quest).Times != times || !r.Quests.Of(quest).Over) bad = "it did not stay over"; }
            }
            been.Add(quest + ":" + outcome);
            check($"R: {Quests.Script.All[quest].Title}, {how}", bad == "", bad == "" ? outcome : bad);
        }

        readonly HashSet<string> been = new();
        static Action<Rackets> Ended(params string[] all) => r => { foreach (string a in all) { var w = a.Split(':'); r.Quests.ForceEnd(w[0], w[1], r); } };
        static bool Likes(Rackets r, string who) => r.Memory.Attitude(who, r.Night).y > 0;
        static bool Flag(Rackets r, string f) => r.Affairs.Flag(f);

        public void All()
        {
            const string watch = "mercer_watch", ham = "mercer_ham", coal = "people_coal", voice = "people_voice", tickets = "leech_tickets", book = "leech_book", bills = "squeeze_bills", vise = "squeeze_vise";
            const string Ticket = "margaret/gone margaret/get feld/ticket ";
            Road(watch, "returned", "paid", Ticket + "feld/pay margaret/table margaret/give", null, r => Likes(r, "margaret") && !Flag(r, "pa_watch"));
            Road(watch, "returned", "talked down, and the nun asked, over a save", Ticket + "feld/talk save benedicta/nine save margaret/table margaret/coal", r => r.Name.Respect = 4, r => r.Quests.Of(watch).Done.Contains("who"));
            Road(watch, "shamed", "leaned on him", Ticket + "feld/lean margaret/table margaret/shame", null, r => Flag(r, "pa_watch") && Flag(r, "feld_leaned"));
            Road(watch, "kept", "kept", Ticket + "feld/pay margaret/table margaret/lie", null, r => Flag(r, "pa_watch"));

            const string Ham = "margaret/ham margaret/take ";
            Road(ham, "returned", "taken back", Ham + "rourke/back rourke/plain", Ended("mercer_watch:kept"), r => Flag(r, "rourke_slighted"));
            Road(ham, "excused", "an excuse, after the coal", Ham + "rourke/back rourke/ill", Ended("people_coal:delivered"), r => !Flag(r, "rourke_slighted"));
            Road(ham, "table", "she comes, for the watch's sake", Ham + "rourke/back rourke/come", Ended("mercer_watch:returned"));
            Road(ham, "kitchen", "in the soup", Ham + "benedicta/soup benedicta/give", Ended("mercer_watch:shamed"), r => Flag(r, "rourke_slighted") && r.Affairs.News.Count > 0);

            const string Coal = "benedicta/low benedicta/take hattie/coal ";
            Road(coal, "delivered", "in his own car, over a save", Coal + "car:marquis save car:kitchen", null, r => Likes(r, "benedicta"));
            Road(coal, "hauled", "Tobin, for six dollars", Coal + "tobin/haul tobin/pay6");
            Road(coal, "hauled", "Tobin, for nothing", Coal + "tobin/haul tobin/free", r => { for (int i = 0; i < 3; i++) r.Memory.Remember("tobin", "favour", r.Night); });
            Road(coal, "sold", "sold", Coal + "car:marquis harmon/cheap harmon/sell", null, r => Flag(r, "kitchen_cold"));
            Road(coal, "missed", "asked, and left", "benedicta/low night night night night night night", null, r => Flag(r, "kitchen_cold"));

            const string List = "hungry/number hungry/take applegate/skip ";
            Road(voice, "spoke", "said aloud", List + "applegate/wife rose/rose rose/speak", Ended("people_coal:hauled"), r => Flag(r, "relief_open"));
            Road(voice, "printed", "in the Clarion, by way of the ham", List + "applegate/five ida/print ida/yes", Ended("mercer_ham:kitchen"), r => Flag(r, "relief_open"));
            Road(voice, "traded", "ten ticks, for one who is liked", List + "applegate/stern heeler/green heeler/ten", r => { r.Name.Liking = 4; r.Name.Fear = 4; }, r => Flag(r, "doran_favour"));
            Road(voice, "lapsed", "let lie", "hungry/number hungry/take night night night night night night night", Ended("people_coal:delivered"));

            const string Card = "novak/card novak/take hollis/ball ";
            Road(tickets, "book", "the drawer, by force", Card + "doran_desk/drawer doran_desk/force", null, r => Flag(r, "leech_book"));
            Road(tickets, "book", "the drawer, as Weil says", Card + "weil/dance doran_desk/drawer doran_desk/quiet", null, r => Flag(r, "leech_book"));
            Road(tickets, "book", "from Roz Tierney", Card + "tierney/roz tierney/pay", null, r => Flag(r, "leech_book"));
            Road(tickets, "bought", "bought off", Card + "heeler/heel heeler/cut", null, r => !Flag(r, "leech_book"));

            Road(book, "law", "to Riley", "novak/found novak/take riley/desk riley/give", Ended("leech_tickets:book"), r => !Flag(r, "leech_book"));
            Road(book, "shop", "the shops' money back", "novak/found novak/take heeler/card2 heeler/shop", Ended("leech_tickets:book"), r => Flag(r, "leech_book"));
            Road(book, "leash", "a leash, after the bribe", "novak/sorry novak/take doran_desk/crack heeler/card2 heeler/leash", Ended("leech_tickets:bought"), r => { int m = r.Money; var a = Copy(r); a.Affairs.Flags.Remove("leech_book"); a.EndNight(); var b = Copy(r); b.EndNight(); return b.Money - a.Money == 300; });

            const string Round = "in:grocery in:magyar in:boarding ";
            Road(bills, "league", "for June", "june/carry june/takej " + Round + "june/paidj", null, r => r.Quests.Of(bills).Times == 1);
            Road(bills, "ward", "for Quilty", "quilty/work quilty/takeq " + Round + "quilty/paidq", null, r => !Flag(r, "bills_quilty"));
            Road(bills, "pulped", "June's, to Quilty", "june/carry june/takej quilty/pulp quilty/sell");
            Road(bills, "lapsed", "let lie", "june/carry june/takej night night night night");
            Road(bills, "ward", "twice, two nights apart", "june/carry june/takej " + Round + "june/paidj night night quilty/work quilty/takeq " + Round + "quilty/paidq", null, r => r.Quests.Of(bills).Times == 2 && r.Quests.Available(Quests.Script.All[vise], r));

            const string Word = "quilty/word quilty/take ";
            Road(vise, "bent", "signed, after two rounds of bills", Word + "quilty/sit quilty/sign", r => { Ended("squeeze_bills:ward")(r); r.Quests.Of(bills).Times = 2; }, r => Flag(r, "quilty_man"));
            Road(vise, "traded", "the stub book", Word + "quilty/sit quilty/stubs", Ended("leech_tickets:book", "leech_book:shop"), r => !Flag(r, "leech_book"));
            Road(vise, "printed", "the records, and the Clarion", Word + "city_records/lot ida/self ida/yes", Ended("people_voice:lapsed"));
            Road(vise, "crowd", "four hundred with bowls", Word + "rose/hall rose/go", Ended("people_voice:spoke"));
            Road(vise, "rourke", "one telephone call", Word + "rourke/ring rourke/owe", r => { Ended("leech_tickets:book", "leech_book:law")(r); r.Boss.Trust = 80; }, r => Flag(r, "rourke_owed"));
            Road(vise, "shut", "let lie", Word + "night night night night night night", Ended("people_voice:traded"), r => Flag(r, "kitchen_cold"));

            var never = Quests.Script.All.Values.SelectMany(q => q.Ends.Select(e => q.Id + ":" + e.Id).Concat(q.Window > 0 ? new[] { q.Id + ":missed" } : new string[0])).Where(k => !been.Contains(k)).ToList();
            check("R: every outcome of every quest is among them", never.Count == 0, $"{been.Count} outcomes{(never.Count > 0 ? "; not " + string.Join(", ", never) : "")}");
            Shut();
            Panel();
            Kept();
        }

        /// <summary>What a decision shuts is not offered afterwards; what nobody was told of goes by without a word.</summary>
        void Shut()
        {
            bool Offers(Action<Rackets> before, string quest, string who, string page) { var r = fresh(); r.Boss.Trust = 80; before(r); r.Quests.Force(quest, r); return new Conversations(r).Open(who, Context()).Choices.Exists(c => c.Id == $"q.{quest}/{page}"); }
            check("X: Rourke rings nobody up for a man who sent back his ham", Offers(Ended("people_voice:traded"), "squeeze_vise", "rourke", "ring") && !Offers(Ended("mercer_watch:returned", "mercer_ham:returned"), "squeeze_vise", "rourke", "ring"), "");
            check("X: the hall comes out only for one it has heard", Offers(Ended("people_voice:spoke"), "squeeze_vise", "rose", "hall") && !Offers(Ended("people_voice:printed"), "squeeze_vise", "rose", "hall"), "");
            var q = fresh();
            for (int i = 0; i < 12; i++) q.EndNight();
            var s = q.Quests.Of("people_coal");
            check("X: a chance nobody told him of goes by without a word or a price", s.Stage == "missed" && s.Outcome == "" && !q.Affairs.Flag("kitchen_cold") && q.Quests.Words.Count == 0, $"{s.Stage}, {q.Quests.Words.Count} words");
            check("X: and the storylines are still to be had", q.Quests.Available(Quests.Script.All["mercer_watch"], q) && q.Quests.Available(Quests.Script.All["leech_tickets"], q) && !q.Quests.Available(Quests.Script.All["people_voice"], q), "");
            q.Name.Liking = 4;
            check("X: the people's too, by another way in", q.Quests.Available(Quests.Script.All["people_voice"], q), "");
        }

        /// <summary>With everything in hand at once, nobody has more than four answers for him, and he can always go.</summary>
        void Panel()
        {
            var wrong = new List<string>();
            int pages = 0;
            foreach (string stage in new[] { "", "offer", "take" })
            {
                var r = fresh();
                if (stage != "") foreach (var q in Quests.Script.All.Values) r.Quests.Do(stage, q.Id, "", r);
                foreach (string who in Conversations.Names.Keys.Concat(Affairs.Script.People.Keys).Distinct())
                {
                    Page p;
                    try { p = new Conversations(r).Open(who, Context()); } catch (Exception e) { if (stage != "") wrong.Add($"{who}: {e.Message}"); continue; }
                    if (p == null) continue;
                    if (!p.Choices.Exists(c => c.Id.StartsWith("q."))) continue;   // the gaming tables have more, on boards of their own
                    pages++;
                    if (p.Choices.Count > 4) wrong.Add($"{who} ({stage}): {p.Choices.Count} answers");
                    if (!p.Choices.Exists(c => c.Id == "bye")) wrong.Add($"{who} ({stage}): no goodbye");
                }
            }
            check("T: four answers at most, and a goodbye", wrong.Count == 0, wrong.Count == 0 ? $"{pages} first pages" : string.Join("; ", wrong.Distinct().Take(8)));
        }

        /// <summary>The save keeps it all; an older one, that has none of it, begins with none.</summary>
        void Kept()
        {
            var r = fresh();
            Ended("mercer_watch:returned", "people_coal:sold")(r);
            Walk(ref r, "leech_tickets", "novak/card novak/take hollis/ball weil/dance");
            var again = Copy(r);
            check("K: saved and loaded as it stood", JsonConvert.SerializeObject(again.Quests) == JsonConvert.SerializeObject(r.Quests) && again.Quests.Of("leech_tickets").Done.Count == 2 && again.Affairs.Flag("kitchen_cold"), $"{again.Quests.Book.Count} quests");
            var old = Newtonsoft.Json.Linq.JObject.Parse(JsonConvert.SerializeObject(r));
            old.Remove("Quests");
            var older = old.ToObject<Rackets>();
            check("K: ledgers from before U013 have no quest begun, and can", older.Quests != null && older.Quests.Book.Count == 0 && older.Quests.Available(Quests.Script.All["mercer_watch"], older), "");
        }

        // ------------------------------------------------------------------ the validator, shown what is wrong

        /// <summary>One fault at a time put into the data: the validator has to name it. The data is read anew afterwards.</summary>
        public void Faults(string data, IReadOnlyDictionary<string, string> places)
        {
            Quests.Script.Read(data);
            var clean = QuestCheck.Run(places);
            check("V: nothing wrong with the quests", clean.Faults.Count == 0, clean.Faults.Count == 0 ? $"{Quests.Script.All.Count} quests, {Quests.Script.All.Values.Sum(q => q.Ends.Count)} outcomes" : string.Join(" | ", clean.Faults.Take(6)));
            void Fault(string what, string kind, string old, string now)
            {
                if (!data.Contains(old)) { check($"V: {what}", false, $"the line it changes is gone: {old}"); return; }
                Quests.Script.Read(data.Replace(old, now), true);
                var found = QuestCheck.Run(places).Errors.Where(f => f.Kind == kind).ToList();
                check($"V: {what}", found.Count > 0, found.Count > 0 ? found[0].ToString() : "not noticed");
            }
            Fault("a quest that isn't there", "reference", "needs q.leech_tickets\n", "needs q.leech_ticket\n");
            Fault("a place that isn't there", "reference", "| pawnshop | feld", "| pawnshops | feld");
            Fault("a person who isn't there", "reference", "at hattie ?!o.yard", "at hatty ?!o.yard");
            Fault("a page that isn't there", "reference", "+ sell | Fourteen.", "+ sells | Fourteen.");
            Fault("a flag nothing sets", "reference", "f.leech_book | I've brought you", "f.leech_books | I've brought you");
            Fault("a circle", "circular", "quest leech_tickets | Tickets to a Ball\n", "quest leech_tickets | Tickets to a Ball\nneeds q.squeeze_vise\n");
            Fault("a quest nobody can come to", "unreachable", "needs q.leech_tickets\n", "needs q.mercer_watch:kept&q.mercer_ham:table\n");
            Fault("needs that can't all be so", "incompatible", "needs q.leech_tickets\n", "needs q.leech_tickets:book&q.leech_tickets:bought\n");
            Fault("numbers that can't both be so", "incompatible", "needs liking>2\n", "needs liking>2&liking<1\n");
            Fault("a dead end inside a quest", "dead end", "+ shame ?f.feld_leaned | (Put the watch on the sideboard.)\n+ lie | It was sold, Ma. I was too late.\n", "");
            Fault("a storyline that can't be finished", "dead end", "needs q.leech_tickets\n", "needs q.leech_tickets:book\n");
            Fault("a decision that shuts another, unsaid", "exclusion", "closes squeeze_vise:crowd | He settled it", "# closes squeeze_vise:crowd | He settled it");
            Fault("an exclusion that is said but isn't so", "exclusion", "end bent won |", "end bent won | x\ncloses leech_book | x\nend bent2 won |");
            Fault("a story quest that goes by", "dead end", "quest leech_book | What the Book Is Worth\narc leech 2\nkind side\n", "quest leech_book | What the Book Is Worth\narc leech 2\nkind story\nwindow 3 | Gone.\n");
            Fault("a line that can't be read", "text", "kind chance\n", "kindly chance\n");
            Quests.Script.Read(data);
        }
    }
}
