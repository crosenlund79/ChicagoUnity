using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using S = Chicago.Simulation.Quests.Script;

namespace Chicago.Simulation
{
    /// <summary>
    /// U013: the quests written out for people to read, from the same data the game plays: Docs/QUEST_CATALOGUE.md, with its
    /// Mermaid diagrams. The Editor writes it whenever quests.txt or affairs.txt is imported (Chicago.EditorTools.QuestTools).
    /// </summary>
    public class QuestBook
    {
        readonly IReadOnlyDictionary<string, string> places;
        readonly StringBuilder o = new();
        public QuestBook(IReadOnlyDictionary<string, string> places) { this.places = places; }

        string Place(string id) => places.TryGetValue(id, out var n) ? n : id;
        public static string Person(string id) => Conversations.Names.TryGetValue(id, out var n) ? n : Affairs.Script.People.TryGetValue(id, out var p) ? p.Name : id;
        static string Title(string id) => S.All.TryGetValue(id, out var q) ? q.Title : id;
        static string Dollars(string n) => "$" + n;
        void L(string s = "") => o.Append(s).Append('\n');

        // ------------------------------------------------------------------ in words

        static string Number(string name) => name switch
        {
            "n" => "the night", "respect" => "respect", "fear" => "fear of him", "liking" => "liking for him", "heat" => "police heat", "trust" => "Rourke's trust", "weight" => "his weight in the city",
            "described" => "how well the police can describe him", "bottles" => "bottles on him", "arrests" => "arrests", "hour" => "the hour", _ => null
        };

        /// <summary>A condition as a person would say it.</summary>
        public string Say(string when)
        {
            if (string.IsNullOrEmpty(when)) return "always";
            return string.Join(" **or** ", when.Split(new[] { " or " }, StringSplitOptions.None).Select(a => string.Join(" and ", a.Split('&').Select(x => One(x.Trim())))));
        }

        string One(string a)
        {
            bool not = a.StartsWith("!");
            if (not) a = a.Substring(1);
            string No(string yes, string no) => not ? no : yes;
            if (a.StartsWith("q."))
            {
                var (id, sign, rest) = QuestCheck.Split(a);
                string t = $"\"{Title(id)}\"";
                return sign switch
                {
                    '/' => $"{No("", "not yet ")}\"{Short(S.All.TryGetValue(id, out var q) ? q.StepOf(rest)?.Text ?? rest : rest)}\" done", '+' => $"{rest} nights since {t}", '>' => $"{t} done more than {rest} time{(rest == "1" ? "" : "s")}", ' ' => $"{t} {No("ended, any way", "not ended")}",
                    _ => rest switch { "won" => $"{t} {No("settled", "not settled")}", "lost" => $"{t} {No("failed", "not failed")}", "missed" => $"{t} {No("missed", "not missed")}", "active" or "offered" => $"{t} {No("", "not ")}{rest}", _ => $"{t} {No("ended", "did not end")} as `{rest}`" }
                };
            }
            if (a[0] == '$') return No($"{a} on him", $"less than {a} on him");
            switch (a) { case "new": return No("they have never met", "they have met before"); case "day": return No("by day", "not by day"); case "eve": return "in the evening"; case "late": return "after midnight"; case "car": return No("in a car", "on foot"); }
            int dot = a.IndexOf('.'), at = a.IndexOfAny(new[] { '=', '<', '>', '+', ':' });
            if (dot > 0 && at < 0)
            {
                string w = a.Substring(dot + 1);
                return a.Substring(0, dot) switch
                {
                    "f" => $"flag `{w}` {No("set", "not set")}", "had" => $"{No("", "not ")}had `{w}` tonight", "likes" => $"{Person(w)} {No("likes", "does not like")} him", "fears" => $"{Person(w)} {No("fears", "does not fear")} him", "met" => $"he has {No("", "not ")}met {Person(w)}",
                    "in" => $"in {Place(w)}", "at" => $"before the door of {Place(w)}", "been" => $"he has {No("", "never ")}been in {Place(w)}", "knows" => $"he {No("knows", "does not know")} of {Place(w)}", _ => a
                };
            }
            string name = a.Substring(0, at), v = a.Substring(at + 1);
            string head = Number(name) ?? (Affairs.Script.Sheets.TryGetValue(name, out var s) ? $"\"{s.Title}\" (story of U011)" : name);
            string text = a[at] switch { ':' => $"{head} went the way `{v}`", '+' => $"{v} nights since {head} moved", '=' => $"{head} at {v}", '>' => $"{head} above {v}", _ => $"{head} below {v}" };
            return not ? "not: " + text : text;
        }

        static string Short(string s) => s.Length <= 60 ? s.TrimEnd('.') : s.Substring(0, s.LastIndexOf(' ', 57)) + "...";

        /// <summary>What it leaves behind, as a person would say it. The quests' own moves are told elsewhere.</summary>
        public IEnumerable<string> Leaves(string what)
        {
            foreach (var p in QuestCheck.Parts(what))
            {
                if (p.StartsWith("quest ")) { var w = p.Split(' '); if (w[1] is "did") yield return $"\"{Short(S.All.TryGetValue(w[2], out var q) ? q.StepOf(w[3])?.Text ?? w[3] : w[3])}\" is done"; continue; }
                if (p.StartsWith("f.")) { yield return $"sets the flag `{p.Substring(2)}`"; continue; }
                if (p.StartsWith("-f.")) { yield return $"clears the flag `{p.Substring(3)}`"; continue; }
                int sp = p.IndexOf(' ');
                string verb = sp < 0 ? p : p.Substring(0, sp), rest = sp < 0 ? "" : p.Substring(sp + 1);
                string who = rest.Split(' ')[0], note = rest.Length > who.Length ? $" ({rest.Substring(who.Length + 1)})" : "";
                string Sign(string n) => n.StartsWith("-") ? n : "+" + n;
                yield return verb switch
                {
                    "pay" => $"he pays {Dollars(rest)}", "get" => $"he gets {Dollars(rest)}", "like" => $"{Person(who)} remembers a favour{note}", "deal" => $"{Person(who)} remembers business done{note}", "cross" => $"{Person(who)} holds it against him{note}",
                    "fears" => $"{Person(who)} is afraid of him{note}", "lied" => $"he lied to {Person(who)}{note}", "broke" => $"he broke his word to {Person(who)}{note}", "respect" => $"respect {Sign(rest)}", "feared" => $"fear of him {Sign(rest)}", "liking" => $"liking {Sign(rest)}",
                    "heat" => $"police heat {Sign(rest)}", "trust" => $"Rourke's trust {Sign(rest)}", "weight" => $"weight in the city {Sign(rest)}", "described" => $"the police's description of him {Sign(rest)}", "news" => $"the paper has it: *{(Affairs.Script.Papers.TryGetValue(rest, out var n) ? n.Head : rest)}*",
                    "boss" => $"Rourke hears: {rest}", "know" => $"{Place(rest)} goes on his map", "pass" => $"{rest} minutes go by", _ => p
                };
            }
        }

        // ------------------------------------------------------------------ the diagrams

        static string Clean(string s) => s.Replace("\"", "'").Replace("**", "").Replace("`", "");
        static string Shape(S.Quest q) => q.Kind switch { "job" => $"{q.Id}([\"{Clean(q.Title)}\"])", "chance" => $"{q.Id}{{{{\"{Clean(q.Title)}\"}}}}", _ => $"{q.Id}[\"{Clean(q.Title)}\"]" };

        /// <summary>The quests of these storylines (all, if null), what leads to them, and what each decision opens or shuts.</summary>
        public string Diagram(string arc = null)
        {
            var b = new StringBuilder("```mermaid\nflowchart LR\n");
            var shown = S.All.Values.Where(q => arc == null || q.Arc == arc).ToList();
            var drawn = new HashSet<string>(shown.Select(q => q.Id));
            var lines = new List<string>();
            int joint = 0;
            foreach (var q in shown)
            {
                foreach (var need in q.Needs.SelectMany(n => n.Split(new[] { " or " }, StringSplitOptions.None)))
                {
                    var atoms = need.Split('&').Select(x => x.Trim()).ToList();
                    string to = q.Id;
                    if (atoms.Count > 1) { to = $"all{q.Id}{++joint}"; lines.Add($"  {to}{{\"all of\"}} --> {q.Id}"); }
                    foreach (var a in atoms)
                    {
                        if (a.StartsWith("q.")) { var (id, sign, rest) = QuestCheck.Split(a); drawn.Add(id); lines.Add($"  {id} -->|\"{(sign == ' ' ? "any ending" : sign == '>' ? $"more than {rest} time{(rest == "1" ? "" : "s")}" : rest is "won" ? "settled" : rest is "lost" ? "failed" : rest)}\"| {to}"); }
                        else { string c = $"c{q.Id}{++joint}"; lines.Add($"  {c}>\"{Clean(One(a))}\"] --> {to}"); }
                    }
                }
                // a decision elsewhere that opens a way inside this one
                foreach (var (from, end, way) in Opens(q)) { drawn.Add(from); lines.Add($"  {from} -.->|\"{end} opens {way}\"| {q.Id}"); }
            }
            foreach (var q in S.All.Values.Where(q => drawn.Contains(q.Id)))
                foreach (var g in q.Ends.SelectMany(e => e.Closes.Select(c => (e.Id, c))).Concat(q.MissedCloses.Select(c => ("missed", c))).Where(c => drawn.Contains(c.c.Quest)).GroupBy(c => (c.c.Quest, c.c.End)))
                    if (arc == null || q.Arc == arc || S.All[g.Key.Quest].Arc == arc) lines.Add($"  {q.Id} --x|\"{string.Join(" / ", g.Select(c => c.Item1))} shuts {(g.Key.End == "" ? "it" : g.Key.End)}\"| {g.Key.Quest}");
            foreach (var g in S.All.Values.Where(q => drawn.Contains(q.Id)).GroupBy(q => q.Arc).OrderBy(g => S.Arcs[g.Key].Order))
            {
                b.Append($"  subgraph {g.Key}_arc[\"{Clean(S.Arcs[g.Key].Name)}\"]\n");
                foreach (var q in g.OrderBy(q => q.Order)) b.Append("    " + Shape(q) + "\n");
                b.Append("  end\n");
            }
            foreach (var l in lines.Distinct()) b.Append(l + "\n");
            return b.Append("```\n").ToString();
        }

        /// <summary>Outcomes of other quests that a step, a talk or an answer of this one asks for, and the outcomes they lead to.</summary>
        static IEnumerable<(string quest, string end, string way)> Opens(S.Quest q)
        {
            var all = new List<(string, string, string)>();
            void From(string when, string way) { foreach (var a in QuestCheck.Atoms(when)) if (a.StartsWith("q.")) { var (id, sign, rest) = QuestCheck.Split(a); if (id != q.Id && sign == ':') all.Add((id, rest, way)); } }
            string Leads(string node, int deep = 0)
            {
                foreach (var n in q.Nodes.Where(n => n.Id == node))
                {
                    foreach (var p in QuestCheck.Parts(n.What)) if (p.StartsWith($"quest end {q.Id} ")) return p.Substring(p.LastIndexOf(' ') + 1);
                    if (deep < 6 && n.Choices.Where(c => c.To != "bye").Select(c => Leads(c.To, deep + 1)).FirstOrDefault(e => e != null) is { } e) return e;
                }
                return null;
            }
            foreach (var t in q.Talks) From(t.When, Leads(t.To) ?? "a talk");
            foreach (var n in q.Nodes) foreach (var c in n.Choices) From(c.When, Leads(c.To) ?? "an answer");
            return all.GroupBy(x => (x.Item1, x.Item3)).Select(g => (g.Key.Item1, string.Join(" / ", g.Select(x => x.Item2).Distinct()), g.Key.Item2));
        }

        /// <summary>One quest's inside: its steps, and the ways to its outcomes.</summary>
        string Inside(S.Quest q)
        {
            var b = new StringBuilder("```mermaid\nflowchart LR\n");
            b.Append($"  begin(({Clean(Person(q.Giver)).Replace(".", "")}))\n");
            foreach (var s in q.Steps) b.Append($"  s_{s.Id}[\"{Clean(Short(s.Text))}{(s.Optional ? " (optional)" : "")}\"]\n");
            foreach (var e in q.Ends) b.Append($"  e_{e.Id}{(e.Won ? $"([\"{e.Id}\"])" : $"[/\"{e.Id} (failed)\"/]")}\n");
            var lines = new List<string>();
            IEnumerable<string> Before(string when) => QuestCheck.Atoms(when).Where(a => a.StartsWith($"q.{q.Id}/")).Select(a => a.Substring(q.Id.Length + 3));
            foreach (var s in q.Steps) { var from = Before(s.After).ToList(); if (from.Count == 0) lines.Add($"  begin --> s_{s.Id}"); foreach (var f in from) lines.Add($"  s_{f} --> s_{s.Id}"); }
            foreach (var t in q.Talks.Where(t => !t.Ask))
            {
                var from = Before(t.When).Select(f => "s_" + f).DefaultIfEmpty("begin").Last();
                var seen = new HashSet<string>();
                void Go(string node, string when)
                {
                    if (!seen.Add(node)) return;
                    foreach (var n in q.Nodes.Where(n => n.Id == node))
                    {
                        foreach (var p in QuestCheck.Parts(n.What)) if (p.StartsWith($"quest end {q.Id} ")) lines.Add($"  {from} -->|\"{Clean(Person(t.Who))}\"| e_{p.Substring(p.LastIndexOf(' ') + 1)}");
                        foreach (var c in n.Choices.Where(c => c.To != "bye")) Go(c.To, c.When);
                    }
                }
                Go(t.To, t.When);
            }
            foreach (var e in q.Ends.Where(e => e.Auto != "")) foreach (var f in Before(e.Auto)) lines.Add($"  s_{f} --> e_{e.Id}");
            if (q.Late > 0) lines.Add($"  begin -.->|\"after {q.Late} nights\"| e_{q.LateEnd}");
            foreach (var l in lines.Distinct()) b.Append(l + "\n");
            return b.Append("```\n").ToString();
        }

        // ------------------------------------------------------------------ the catalogue

        public string Catalogue(QuestCheck check)
        {
            o.Clear();
            L("# Quest catalogue");
            L();
            L("<!-- GENERATED from Assets/Chicago/Resources/Data/quests.txt. Do not edit: change the data, and the Editor writes this again (Docs/QUESTS.md). -->");
            L();
            L($"**Generated from the quest data; edits here are lost.** {S.All.Count} quests in {S.Arcs.Count} storylines, as the game plays them. For Chris and Atlas to read for the story's sake. **It gives everything away.**");
            L("How to change a quest: [QUESTS.md](QUESTS.md).");
            L();
            int errors = check.Errors.Count();
            L($"Validator: **{(errors == 0 ? "no errors" : $"{errors} errors")}**, {check.Faults.Count - errors} warnings.");
            foreach (var f in check.Faults) L("- " + f);
            L();
            L("## The whole of it");
            L();
            L("Arrows into a quest are **alternatives**: any one of them is enough, unless they meet in an \"all of\". Dotted: a decision opens a way inside a later quest. Crossed: a decision shuts one, on purpose. Box: story or side quest; hexagon: a chance that goes by; rounded: a job that comes again.");
            L();
            o.Append(Diagram());
            L();
            L("| Quest | Storyline | Kind | From | Begins when | Outcomes |");
            L("|---|---|---|---|---|---|");
            foreach (var arc in S.Arcs.Values) foreach (var q in S.InArc(arc.Id)) L($"| [{q.Title}](#{q.Id}) | {arc.Name} | {Kind(q)} | {Person(q.Giver)} | {Needs(q)} | {string.Join(", ", q.Ends.Select(e => $"`{e.Id}`" + (e.Won ? "" : " (failed)")))}{(q.Window > 0 ? ", `missed`" : "")} |");
            L();
            Meant();
            foreach (var arc in S.Arcs.Values) { ArcOf(arc); foreach (var q in S.InArc(arc.Id)) QuestOf(q); }
            Remembered();
            return o.ToString();
        }

        static string Kind(S.Quest q) => q.Kind switch { "story" => "story", "job" => $"paid job, again after {q.Again} night{(q.Again == 1 ? "" : "s")}", "chance" => $"chance, gone after {q.Window} nights", _ => "side" };
        string Needs(S.Quest q)
        {
            string w = q.Needs.Count == 0 ? "from the start" : string.Join(" **or** ", q.Needs.Select(Say));
            return q.When == "" ? w : $"{w}; while {Say(q.When)}";
        }

        void Meant()
        {
            L("## What is shut on purpose");
            L();
            L("Decisions that make something else impossible. The validator fails if one is missing here or no longer true.");
            L();
            L("| Decision | Shuts | Why |");
            L("|---|---|---|");
            foreach (var q in S.All.Values)
                foreach (var (end, c) in q.Ends.SelectMany(e => e.Closes.Select(c => (e.Id, c))).Concat(q.MissedCloses.Select(c => ("missed", c))))
                    L($"| \"{q.Title}\" `{end}` | \"{Title(c.Quest)}\"{(c.End == "" ? "" : $" `{c.End}`")} | {c.Why} |");
            foreach (var q in S.All.Values) foreach (var e in q.Ends.Where(e => e.Stands != "")) L($"| \"{q.Title}\" `{e.Id}` | the rest of \"{S.Arcs[q.Arc].Name}\" | {e.Stands} |");
            L();
        }

        void ArcOf(S.Arc arc)
        {
            L($"## {arc.Name}");
            L();
            L($"*{(arc.Main ? "Main storyline" : "Side storyline")}.* {arc.About}");
            L();
            o.Append(Diagram(arc.Id));
            L();
        }

        void QuestOf(S.Quest q)
        {
            L($"<a id=\"{q.Id}\"></a>");
            L($"### {q.Title}");
            L();
            L($"`{q.Id}` · {Kind(q)} · from {Person(q.Giver)}{(q.Final ? " · the last of its storyline so far" : "")}");
            L();
            L($"> {q.About}");
            L();
            L($"- **Begins when:** {Needs(q)}");
            L($"- **Known reward:** {(q.Reward == "" ? "none named" : q.Reward)}");
            if (q.Window > 0) L($"- **Goes by:** {q.Window} nights after it first could be had. {q.Missed} {Tail(Leaves(q.MissedDoes))} (only if he had been asked)");
            if (q.Late > 0) L($"- **Once taken on:** ends by itself as `{q.LateEnd}` after {q.Late} nights");
            foreach (var n in q.Notes) L($"- **Note:** {n}");
            L();
            o.Append(Inside(q));
            L();
            L("| Step | Where | With | Comes open | Done |");
            L("|---|---|---|---|---|");
            foreach (var s in q.Steps)
                L($"| {s.Text}{(s.Optional ? " *(optional)*" : "")} | {(s.Place == "" ? "" : Place(s.Place))} | {(s.Who == "" ? "" : Person(s.Who))} | {(s.After == "" ? "at once" : Say(s.After))} | {(s.Auto != "" ? "by itself: " + Say(s.Auto) : string.Join("; ", Ways(q, $"quest did {q.Id} {s.Id}").DefaultIfEmpty("with the outcome")))} |");
            L();
            L("**Outcomes**");
            L();
            foreach (var e in q.Ends)
            {
                L($"- **`{e.Id}`**{(e.Won ? "" : " (failed)")}: {e.Text}");
                var ways = Ways(q, $"quest end {q.Id} {e.Id}").ToList();
                if (e.Auto != "") ways.Add("by itself: " + Say(e.Auto));
                if (q.LateEnd == e.Id) ways.Add($"after {q.Late} nights");
                L($"  - How: {string.Join("; ", ways)}");
                var left = Leaves(e.Does).ToList();
                if (left.Count > 0) L($"  - Leaves behind: {string.Join("; ", left)}");
                foreach (var r in Reads($"q.{q.Id}:{e.Id}", q)) L($"  - Later: {r}");
                foreach (var c in e.Closes) L($"  - Shuts \"{Title(c.Quest)}\"{(c.End == "" ? "" : $" `{c.End}`")}: {c.Why}");
            }
            var any = Reads($"q.{q.Id}", q).Concat(Reads($"q.{q.Id}:won", q).Select(x => x + " (if settled)")).Concat(Reads($"q.{q.Id}:lost", q).Select(x => x + " (if failed)")).Concat(Reads($"q.{q.Id}>", q)).Distinct().ToList();
            if (any.Count > 0) { L(); L("**Whatever the outcome**"); L(); foreach (var a in any) L("- " + a); }
            L();
        }

        static string Tail(IEnumerable<string> all) { var l = all.ToList(); return l.Count == 0 ? "" : "Leaves behind: " + string.Join("; ", l) + "."; }

        /// <summary>The talks that make this move: with whom, on what condition, and what he says last.</summary>
        IEnumerable<string> Ways(S.Quest q, string move)
        {
            foreach (var n in q.Nodes.Where(n => QuestCheck.Parts(n.What).Contains(move)))
            {
                var road = q.Nodes.SelectMany(p => p.Choices.Where(c => c.To == n.Id).Select(c => (c.Text, c.When, from: p.Id))).ToList();
                var talk = q.Talks.FirstOrDefault(t => t.To == n.Id) ?? (road.Count > 0 ? q.Talks.FirstOrDefault(t => Comes(q, t.To, road[0].from)) : null);
                string who = talk == null ? "" : Person(talk.Who);
                string line = road.Count > 0 ? string.Join(" / ", road.Select(r => $"\"{r.Text}\"" + (r.When == "" ? "" : $" [{Say(r.When)}]"))) : $"\"{talk?.Text}\"";
                yield return $"{who}: {line}{(road.Count > 0 && talk != null && talk.When != "" && QuestCheck.Atoms(talk.When).Any(a => !a.Contains($"q.{q.Id}/")) ? $" [{Say(talk.When)}]" : "")}";
            }
        }

        static bool Comes(S.Quest q, string from, string to, int deep = 0) => from == to || deep < 8 && q.Nodes.Where(n => n.Id == from).SelectMany(n => n.Choices).Any(c => c.To != "bye" && Comes(q, c.To, to, deep + 1));

        /// <summary>Where else this is asked after: other quests, greetings, nights, and the stories and people of affairs.txt.</summary>
        IEnumerable<string> Reads(string atom, S.Quest own)
        {
            bool In(string when) => QuestCheck.Atoms(when).Any(a => a.TrimStart('!') == atom || atom.EndsWith(">") && a.StartsWith(atom));
            foreach (var q in S.All.Values)
            {
                if (q != own && (q.Needs.Exists(In) || In(q.When))) yield return $"a way into \"{q.Title}\"";
                if (q != own && (q.Steps.Exists(s => In(s.After)) || q.Talks.Exists(t => In(t.When)) || q.Nodes.Exists(n => In(n.When) || n.Choices.Exists(c => In(c.When))))) yield return $"changes what can be done in \"{q.Title}\"";
            }
            foreach (var h in S.Hails.Where(h => In(h.When))) yield return $"{Person(h.Who)} speaks of it";
            foreach (var n in S.Nights.Where(n => In(n.when))) yield return $"every night: {string.Join("; ", Leaves(n.what))}";
            foreach (var p in Affairs.Script.People.Values.Where(p => p.Nodes.Exists(n => In(n.When) || n.Choices.Exists(c => In(c.When))))) yield return $"{Person(p.Id)}'s talk changes";
        }

        /// <summary>The flags of the quests: what sets them and what asks after them, over quests and the older stories.</summary>
        void Remembered()
        {
            L("## What the city remembers");
            L();
            L("Flags the quests set or ask after. They stay in the save.");
            L();
            L("| Flag | Set by | Cleared by | Asked after by |");
            L("|---|---|---|---|");
            var all = new SortedDictionary<string, (SortedSet<string> set, SortedSet<string> clear, SortedSet<string> read)>(StringComparer.Ordinal);
            (SortedSet<string> set, SortedSet<string> clear, SortedSet<string> read) Of(string f) { if (!all.TryGetValue(f, out var x)) all[f] = x = (new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal)); return x; }
            void Does(string what, string who) { foreach (var p in QuestCheck.Parts(what)) { if (p.StartsWith("f.")) Of(p.Substring(2)).set.Add(who); if (p.StartsWith("-f.")) Of(p.Substring(3)).clear.Add(who); } }
            void Asks(string when, string who) { foreach (var a in QuestCheck.Atoms(when)) if (a.TrimStart('!').StartsWith("f.")) Of(a.TrimStart('!').Substring(2)).read.Add(who); }
            foreach (var q in S.All.Values)
            {
                string t = $"\"{q.Title}\"";
                foreach (var n in q.Needs) Asks(n, t);
                Asks(q.When, t); Does(q.MissedDoes, t + " `missed`");
                foreach (var s in q.Steps) { Asks(s.After, t); Asks(s.Auto, t); Does(s.Then, t); }
                foreach (var e in q.Ends) { Asks(e.Auto, t); Does(e.Does, $"{t} `{e.Id}`"); }
                foreach (var k in q.Talks) Asks(k.When, t);
                foreach (var n in q.Nodes) { Asks(n.When, t); Does(n.What, t); foreach (var c in n.Choices) Asks(c.When, t); }
            }
            foreach (var h in S.Hails) Asks(h.When, Person(h.Who) + "'s greeting");
            foreach (var n in S.Nights) { Asks(n.when, "every night"); Does(n.what, "every night"); }
            var mine = new HashSet<string>(all.Keys);
            foreach (var p in Affairs.Script.People.Values)
                foreach (var n in p.Nodes)
                {
                    string who = Person(p.Id) + " (U011)";
                    foreach (var a in QuestCheck.Atoms(n.When).Concat(n.Choices.SelectMany(c => QuestCheck.Atoms(c.When)))) if (a.TrimStart('!').StartsWith("f.") && mine.Contains(a.TrimStart('!').Substring(2))) Of(a.TrimStart('!').Substring(2)).read.Add(who);
                    foreach (var e in QuestCheck.Parts(n.What)) { if (e.StartsWith("f.") && mine.Contains(e.Substring(2))) Of(e.Substring(2)).set.Add(who); if (e.StartsWith("-f.") && mine.Contains(e.Substring(3))) Of(e.Substring(3)).clear.Add(who); }
                }
            foreach (var (when, what) in Affairs.Script.Nights.Where(n => !S.Nights.Exists(x => x.when == n.when && x.what == n.what)))
                foreach (var e in QuestCheck.Parts(what)) if (e.StartsWith("f.") && mine.Contains(e.Substring(2))) Of(e.Substring(2)).set.Add("a story of U011, by night");
            foreach (var p in all) L($"| `{p.Key}` | {string.Join(", ", p.Value.set)} | {string.Join(", ", p.Value.clear)} | {string.Join(", ", p.Value.read)} |");
            L();
        }
    }
}
