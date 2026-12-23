using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using S = Chicago.Simulation.Quests.Script;

namespace Chicago.Simulation
{
    /// <summary>
    /// U013: looks for what is wrong with the quests before anybody plays them: names of nothing, circles, quests and outcomes
    /// nobody can come to, needs that cannot all be so, ways that end in nothing, and what one decision shuts without the file
    /// saying so. It works out, for every quest and outcome, in which "worlds" (how the other quests ended) it can happen.
    /// </summary>
    public class QuestCheck
    {
        public class Fault
        {
            public bool Error;
            /// <summary>reference, circular, unreachable, incompatible, dead end, exclusion, text.</summary>
            public string Kind, Quest, Text;
            public int Line;
            public override string ToString() => $"{(Error ? "ERROR" : "warning")} [{Kind}] {Quest}{(Line > 0 ? $" (line {Line})" : "")}: {Text}";
        }

        /// <summary>How some of the quests ended: a bit for each outcome, then "missed", then "not ended". A quest not named may be any way.</summary>
        class World : Dictionary<string, int>
        {
            public World() { }
            public World(World o) : base(o) { }
            public string Key => string.Join(",", this.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + p.Value));
        }

        public readonly List<Fault> Faults = new();
        public IEnumerable<Fault> Errors => Faults.Where(f => f.Error);
        /// <summary>Every place there is: id and name.</summary>
        readonly IReadOnlyDictionary<string, string> places;
        const int Most = 400;

        public QuestCheck(IReadOnlyDictionary<string, string> places) { this.places = places; }

        public static QuestCheck Run(IReadOnlyDictionary<string, string> places)
        {
            var c = new QuestCheck(places);
            c.All();
            return c;
        }

        void Bad(string kind, S.Quest q, string text, int line = 0, bool error = true)
        {
            var f = new Fault { Error = error, Kind = kind, Quest = q?.Id ?? "quests", Text = text, Line = line > 0 ? line : q?.Line ?? 0 };
            if (!Faults.Exists(o => o.ToString() == f.ToString())) Faults.Add(f);
        }

        void All()
        {
            foreach (var u in S.Unread) Bad("text", null, u);
            Flags();
            foreach (var q in S.All.Values) References(q);
            foreach (var h in S.Hails) { var q = S.All[h.Quest]; Person(q, h.Who, h.Line); Condition(q, h.When, h.Line); }
            foreach (var (id, when, what) in S.Nights) { Condition(S.All[id], when, 0); Effect(S.All[id], what, 0); }
            if (Faults.Exists(f => f.Error && f.Kind is "reference" or "text")) return;   // the rest would only repeat it
            Circles();
            foreach (var q in S.All.Values) { Reach(q); Inside(q); }
            foreach (var q in S.All.Values) Exclusions(q);
            Arcs();
        }

        // ------------------------------------------------------------------ names

        readonly HashSet<string> outside = new(), cleared = new();
        /// <summary>Where the quests set a flag: with the condition it is set under, as worlds.</summary>
        readonly Dictionary<string, List<(string quest, string end, Func<List<World>> when)>> setters = new();

        public static IEnumerable<string> Parts(string what) => (what ?? "").Split(';').Select(p => p.Trim()).Where(p => p != "");
        public static IEnumerable<string> Atoms(string when) => (when ?? "").Split(new[] { " or " }, StringSplitOptions.None).SelectMany(a => a.Split('&')).Select(a => a.Trim()).Where(a => a != "");

        void Flags()
        {
            void Out(string what) { foreach (var p in Parts(what)) if (p.StartsWith("f.")) outside.Add(p.Substring(2)); }
            foreach (var p in Affairs.Script.People.Values) foreach (var n in p.Nodes) Out(n.What);
            foreach (var (when, what) in Affairs.Script.Nights) if (!S.Nights.Exists(n => n.when == when && n.what == what)) Out(what);
            void In(S.Quest q, string end, string what, Func<List<World>> when)
            {
                foreach (var p in Parts(what))
                {
                    if (p.StartsWith("-f.")) cleared.Add(p.Substring(3));
                    if (!p.StartsWith("f.")) continue;
                    if (!setters.TryGetValue(p.Substring(2), out var l)) setters[p.Substring(2)] = l = new();
                    l.Add((q.Id, end, when));
                }
            }
            foreach (var q in S.All.Values)
            {
                foreach (var n in q.Nodes) In(q, "", n.What, () => ReqNode(q, n));
                foreach (var s in q.Steps) In(q, "", s.Then, () => ReqStep(q, s));
                foreach (var e in q.Ends) In(q, e.Id, e.Does, () => ReqEnd(q, e.Id));
                In(q, "missed", q.MissedDoes, () => ReqEnd(q, "missed"));
            }
            foreach (var (id, when, what) in S.Nights) In(S.All[id], "", what, () => Cond(when));
        }

        void Person(S.Quest q, string who, int line) { if (!Conversations.Names.ContainsKey(who) && !Affairs.Script.People.ContainsKey(who)) Bad("reference", q, $"nobody is called \"{who}\"", line); }
        void Place(S.Quest q, string id, int line) { if (!places.ContainsKey(id)) Bad("reference", q, $"there is no place \"{id}\"", line); }

        void Condition(S.Quest q, string when, int line)
        {
            if (string.IsNullOrEmpty(when)) return;
            try { Affairs.Holds(when, new Rackets(), 1200); } catch (Exception e) { Bad("text", q, $"cannot be read as a condition: {when} ({e.Message})", line); return; }
            foreach (var raw in Atoms(when))
            {
                string a = raw.TrimStart('!');
                if (a.StartsWith("q."))
                {
                    var (id, sign, rest) = Split(a);
                    if (!S.All.TryGetValue(id, out var o)) { Bad("reference", q, $"there is no quest \"{id}\" ({a})", line); continue; }
                    if (sign == '/' && o.StepOf(rest) == null) Bad("reference", q, $"\"{id}\" has no step \"{rest}\"", line);
                    if (sign == ':' && rest is not ("won" or "lost" or "missed" or "active" or "offered") && o.EndOf(rest) == null) Bad("reference", q, $"\"{id}\" has no outcome \"{rest}\"", line);
                    if (sign == ':' && rest == "missed" && o.Window == 0) Bad("reference", q, $"\"{id}\" has no window, so it is never missed", line);
                    continue;
                }
                int dot = a.IndexOf('.'), at = a.IndexOfAny(new[] { '=', '<', '>', '+', ':' });
                if (dot > 0 && at < 0)
                {
                    string what = a.Substring(dot + 1);
                    switch (a.Substring(0, dot))
                    {
                        case "f": if (!outside.Contains(what) && !setters.ContainsKey(what)) Bad("reference", q, $"nothing ever sets the flag \"{what}\"", line); break;
                        case "in": case "at": case "been": case "knows": Place(q, what, line); break;
                        case "likes": case "fears": case "met": Person(q, what, line); break;
                    }
                }
                else if (at > 0 && !Numbers.Contains(a.Substring(0, at)) && !Affairs.Script.Sheets.ContainsKey(a.Substring(0, at))) Bad("reference", q, $"there is no story or number \"{a.Substring(0, at)}\"", line);
            }
        }

        public static readonly HashSet<string> Numbers = new() { "n", "respect", "fear", "liking", "heat", "trust", "weight", "described", "bottles", "arrests", "hour" };

        void Effect(S.Quest q, string what, int line)
        {
            try { Affairs.Do(what, Trial()); } catch (Exception e) { Bad("text", q, $"cannot be read as an effect: {what} ({e.Message})", line); return; }
            foreach (var p in Parts(what))
            {
                var w = p.Split(' ');
                switch (w[0])
                {
                    case "like": case "deal": case "cross": case "fears": case "lied": case "broke": Person(q, w[1], line); break;
                    case "news": if (!Affairs.Script.Papers.ContainsKey(w[1])) Bad("reference", q, $"the paper has no \"{w[1]}\"", line); break;
                    case "know": if (!Affairs.Script.PlaceNames.ContainsKey(w[1])) Bad("reference", q, $"there is no place \"{w[1]}\" to be told of", line); break;
                    case "quest":
                        if (!S.All.TryGetValue(w.Length > 2 ? w[2] : "", out var o)) Bad("reference", q, $"no such quest: {p}", line);
                        else if (w[1] == "did" && o.StepOf(w[3]) == null) Bad("reference", q, $"\"{o.Id}\" has no step \"{w[3]}\"", line);
                        else if (w[1] == "end" && o.EndOf(w[3]) == null) Bad("reference", q, $"\"{o.Id}\" has no outcome \"{w[3]}\"", line);
                        break;
                }
            }
        }

        /// <summary>Something to try an effect on without its moving any quest.</summary>
        static Rackets Trial() => new();

        void References(S.Quest q)
        {
            if (!S.Arcs.ContainsKey(q.Arc)) Bad("reference", q, $"there is no storyline \"{q.Arc}\"");
            if (q.Kind is not ("story" or "side" or "job" or "chance")) Bad("text", q, $"kind is story, side, job or chance, not \"{q.Kind}\"");
            if (q.Kind == "job" && q.Again == 0) Bad("text", q, "a job is one that comes again (again nights)");
            if (q.Kind == "chance" && q.Window == 0) Bad("text", q, "a chance is one that goes by (window nights)");
            if (q.Kind == "story" && q.Window > 0) Bad("dead end", q, "a story quest must stay within reach: it cannot have a window");
            if (q.About == "") Bad("text", q, "there is nothing for the journal (about)");
            Person(q, q.Giver, q.Line);
            foreach (var n in q.Needs) Condition(q, n, q.Line);
            Condition(q, q.When, q.Line);
            Effect(q, q.MissedDoes, q.Line);
            if (q.Late > 0 && q.EndOf(q.LateEnd) == null) Bad("reference", q, $"it ends late as \"{q.LateEnd}\", which is not one of its outcomes");
            if (q.Ends.Count == 0) Bad("dead end", q, "it has no outcome");
            if (!q.Ends.Exists(e => e.Won)) Bad("dead end", q, "none of its outcomes counts as done");
            if (!q.Nodes.Exists(n => Parts(n.What).Any(p => p == "quest take " + q.Id))) Bad("unreachable", q, "no page takes it on (take)");
            foreach (var s in q.Steps)
            {
                if (s.Place != "") Place(q, s.Place, s.Line);
                if (s.Who != "") Person(q, s.Who, s.Line);
                Condition(q, s.After, s.Line); Condition(q, s.Auto, s.Line); Effect(q, s.Then, s.Line);
                if (s.Auto == "" && !q.Nodes.Exists(n => Parts(n.What).Contains($"quest did {q.Id} {s.Id}")) && !s.Optional
                    && !q.Nodes.Exists(n => Parts(n.What).Any(p => p.StartsWith($"quest end {q.Id} ")))) Bad("dead end", q, $"nothing does the step \"{s.Id}\"", s.Line);
            }
            foreach (var e in q.Ends)
            {
                Condition(q, e.Auto, e.Line); Effect(q, e.Does, e.Line);
                foreach (var c in e.Closes) Closing(c, e.Line);
            }
            foreach (var c in q.MissedCloses) Closing(c, q.Line);
            void Closing(S.Close c, int line) { if (!S.All.TryGetValue(c.Quest, out var o)) Bad("reference", q, $"closes a quest there is not: \"{c.Quest}\"", line); else if (c.End != "" && o.EndOf(c.End) == null) Bad("reference", q, $"\"{c.Quest}\" has no outcome \"{c.End}\"", line); }
            foreach (var t in q.Talks)
            {
                Person(q, t.Who, t.Line); Condition(q, t.When, t.Line);
                if (!q.Nodes.Exists(n => n.Id == t.To)) Bad("reference", q, $"no page \"{t.To}\"", t.Line);
            }
            foreach (var n in q.Nodes)
            {
                Condition(q, n.When, n.Line); Effect(q, n.What, n.Line);
                if (n.Text.Length > 460) Bad("text", q, $"page \"{n.Id}\" is {n.Text.Length} letters long; the panel holds 460", n.Line);
                foreach (var c in n.Choices) { Condition(q, c.When, n.Line); if (c.To != "bye" && !q.Nodes.Exists(o => o.Id == c.To)) Bad("reference", q, $"no page \"{c.To}\"", n.Line); }
                bool pays = Parts(n.What).Any(p => p.StartsWith("get ") || p.StartsWith("pay ")), moves = Parts(n.What).Any(p => p.StartsWith("quest ") || p.StartsWith("f.") || p.StartsWith("had."));
                if (pays && !moves) Bad("text", q, $"page \"{n.Id}\" moves money but not the quest: it could be had again and again", n.Line);
                if (q.Nodes.TakeWhile(o => o != n).FirstOrDefault(o => o.Id == n.Id && (o.When == "" || o.When == n.When)) is { } first) Bad("unreachable", q, $"the page \"{n.Id}\" is there twice: the one on line {first.Line} is always shown instead", n.Line);
                if (!Named(q, n)) Bad("unreachable", q, $"nothing leads to the page \"{n.Id}\"", n.Line);
            }
        }

        static bool Named(S.Quest q, Affairs.Script.Node n) => q.Talks.Exists(t => t.To == n.Id) || q.Nodes.Exists(o => o.Id != n.Id && o.Choices.Exists(c => c.To == n.Id));

        public static (string id, char sign, string rest) Split(string atom)
        {
            string p = atom.Substring(2);
            int at = p.IndexOfAny(new[] { ':', '/', '+', '>' });
            return at < 0 ? (p, ' ', "") : (p.Substring(0, at), p[at], p.Substring(at + 1));
        }

        // ------------------------------------------------------------------ circles

        void Circles()
        {
            var next = S.All.Values.ToDictionary(q => q.Id, q => q.Needs.Append(q.When).SelectMany(Atoms).Where(a => a.StartsWith("q.")).Select(a => Split(a).id).Distinct().ToList());
            var done = new HashSet<string>();
            var road = new List<string>();
            void Go(string id)
            {
                int at = road.IndexOf(id);
                if (at >= 0) { var ring = road.Skip(at).Append(id).ToList(); if (ring.Take(ring.Count - 1).OrderBy(x => x, StringComparer.Ordinal).First() is { } first) Bad("circular", S.All[first], "waits for itself: " + string.Join(" -> ", ring)); return; }
                if (!done.Add(id)) return;
                road.Add(id);
                foreach (var n in next[id]) Go(n);
                road.RemoveAt(road.Count - 1);
            }
            foreach (var id in next.Keys) Go(id);
        }

        // ------------------------------------------------------------------ worlds

        static int Bit(S.Quest q, string end) => 1 << (end == "missed" ? q.Ends.Count : end == "none" ? q.Ends.Count + 1 : q.Ends.FindIndex(e => e.Id == end));
        static int Any(S.Quest q) => (1 << q.Ends.Count) - 1;
        static int Every(S.Quest q) => (1 << (q.Ends.Count + 2)) - 1;
        static List<World> Free => new() { new World() };
        static List<World> Only(S.Quest q, int bits) => q.Again > 0 ? Free : new() { new World { [q.Id] = bits } };   // a job can end every way in time

        static World Meet(World a, World b)
        {
            var w = new World(a);
            foreach (var p in b) { int v = w.TryGetValue(p.Key, out int o) ? o & p.Value : p.Value; if (v == 0) return null; w[p.Key] = v; }
            return w;
        }

        static List<World> And(List<World> a, List<World> b) => Thin(a.SelectMany(x => b.Select(y => Meet(x, y))).Where(w => w != null));
        static List<World> Or(IEnumerable<List<World>> all) => Thin(all.SelectMany(x => x));

        /// <summary>Without those that say no more than another.</summary>
        static List<World> Thin(IEnumerable<World> all)
        {
            var o = new List<World>();
            foreach (var w in all.GroupBy(w => w.Key).Select(g => g.First()).OrderBy(w => w.Count))
            {
                if (o.Exists(v => v.All(p => w.TryGetValue(p.Key, out int b) && (b & p.Value) == b))) continue;
                o.Add(w);
                if (o.Count >= Most) break;
            }
            return o;
        }

        // each is worked out once; one met again while it is being worked out adds nothing (it would only lead to itself)
        readonly Dictionary<string, List<World>> known = new();
        readonly List<string> busy = new();
        int lowest = int.MaxValue;

        List<World> Once(string key, Func<List<World>> work)
        {
            if (known.TryGetValue(key, out var had)) return had;
            int at = busy.IndexOf(key);
            if (at >= 0) { lowest = Mathf.Min(lowest, at); return new(); }
            int mine = busy.Count, before = lowest;
            lowest = int.MaxValue;
            busy.Add(key);
            var o = work();
            busy.RemoveAt(mine);
            if (lowest >= mine) { known[key] = o; lowest = before; }   // nothing in it hung on something half done
            else lowest = Mathf.Min(before, lowest);
            return o;
        }

        List<World> ReqQuest(S.Quest q) => Once(q.Id, () => And(q.Needs.Count == 0 ? Free : Or(q.Needs.Select(Cond)), Cond(q.When)));

        List<World> ReqNode(S.Quest q, Affairs.Script.Node n) => Once($"{q.Id}*{n.Line}", () => And(ReqQuest(q), And(Cond(n.When),
            Or(q.Talks.Where(t => t.To == n.Id).Select(t => Cond(t.When)).Concat(q.Nodes.SelectMany(o => o.Choices.Where(c => c.To == n.Id).Select(c => And(ReqNode(q, o), Cond(c.When)))))))));

        List<World> ReqStep(S.Quest q, S.Step s) => Once($"{q.Id}/{s.Id}", () => And(And(ReqQuest(q), Cond(s.After)),
            Or(Doing(q, $"quest did {q.Id} {s.Id}").Concat(s.Auto != "" ? new[] { Cond(s.Auto) } : new List<World>[0]))));

        List<World> ReqEnd(S.Quest q, string end) => Once($"{q.Id}:{end}", () =>
        {
            if (end == "missed") return q.Window > 0 ? And(ReqQuest(q), Only(q, Bit(q, end))) : new();
            var e = q.EndOf(end);
            var ways = Doing(q, $"quest end {q.Id} {end}").ToList();
            if (e.Auto != "") ways.Add(Cond(e.Auto));
            if (q.Late > 0 && q.LateEnd == end) ways.Add(Free);
            // what is asked of the quest itself on the way was so before it ended
            return And(And(ReqQuest(q), Or(ways)).Select(w => { var o = new World(w); o.Remove(q.Id); return o; }).ToList(), Only(q, Bit(q, end)));
        });

        /// <summary>A flag that this ending clears can never come back: whatever sets it is this quest, or one that had to be over before it.</summary>
        bool GoneFor(string flag, S.Quest q) => setters[flag].All(s => s.quest == q.Id || S.All[s.quest].Again == 0 && ReqQuest(q) is { Count: > 0 } all && all.All(w => w.TryGetValue(s.quest, out int b) && (b & ~Any(S.All[s.quest])) == 0));

        List<World> NotCleared(string flag)
        {
            var w = new World();
            foreach (var q in S.All.Values.Where(q => q.Again == 0))
                foreach (var e in q.Ends.Where(e => Parts(e.Does).Contains("-f." + flag)))
                    if (GoneFor(flag, q)) w[q.Id] = (w.TryGetValue(q.Id, out int b) ? b : Every(q)) & ~Bit(q, e.Id);
            return new() { w };
        }

        /// <summary>Every page and step, of any quest, that makes this move.</summary>
        IEnumerable<List<World>> Doing(S.Quest own, string move)
        {
            foreach (var q in S.All.Values)
            {
                foreach (var n in q.Nodes) if (Parts(n.What).Contains(move)) yield return ReqNode(q, n);
                foreach (var s in q.Steps) if (Parts(s.Then).Contains(move)) yield return ReqStep(q, s);
                foreach (var e in q.Ends) if (Parts(e.Does).Contains(move)) yield return ReqEnd(q, e.Id);
            }
        }

        List<World> Cond(string when)
        {
            if (string.IsNullOrEmpty(when)) return Free;
            return Or(when.Split(new[] { " or " }, StringSplitOptions.None).Select(a =>
            {
                var all = a.Split('&').Select(x => x.Trim()).ToList();
                if (Against(all) != "") return new List<World>();
                var w = Free;
                foreach (var atom in all) { w = And(w, Atom(atom)); if (w.Count == 0) break; }
                return w;
            }));
        }

        List<World> Atom(string a)
        {
            bool not = a.StartsWith("!");
            if (not) a = a.Substring(1);
            if (a.StartsWith("f."))
            {
                string f = a.Substring(2);
                if (outside.Contains(f) || !setters.TryGetValue(f, out var all)) return Free;
                if (!not) return And(Or(all.Select(s => s.when())), cleared.Contains(f) ? NotCleared(f) : Free);
                var w = new World();
                if (!cleared.Contains(f)) foreach (var s in all.Where(s => s.end != "" && S.All[s.quest].Again == 0)) { var q = S.All[s.quest]; w[q.Id] = (w.TryGetValue(q.Id, out int b) ? b : Every(q)) & ~Bit(q, s.end); }
                return new() { w };
            }
            if (!a.StartsWith("q.")) return Free;
            var (id, sign, rest) = Split(a);
            var of = S.All[id];
            if (not)
                return sign == '/' || rest is "active" or "offered" || sign is '+' or '>' ? Free
                    : Only(of, Every(of) & ~(sign == ' ' ? Any(of) : rest is "won" or "lost" ? of.Ends.Where(e => e.Won == (rest == "won")).Aggregate(0, (b, e) => b | Bit(of, e.Id)) : Bit(of, rest)));
            if (sign == '/') return ReqStep(of, of.StepOf(rest));
            if (rest is "active" or "offered") return ReqQuest(of);
            if (sign == ':' && rest is not ("won" or "lost")) return ReqEnd(of, rest);
            return Or(of.Ends.Where(e => sign != ':' || e.Won == (rest == "won")).Select(e => ReqEnd(of, e.Id)));
        }

        /// <summary>Two parts of one line that can never both be so, or "".</summary>
        static string Against(List<string> all)
        {
            foreach (var a in all) if (all.Contains("!" + a)) return $"{a} and !{a}";
            var least = new Dictionary<string, float>();
            var most = new Dictionary<string, float>();
            var ways = new Dictionary<string, string>();
            foreach (var a in all)
            {
                if (a.StartsWith("!") || a.StartsWith("q.") || a.IndexOf('.') is > 0 and var d && a.IndexOfAny(new[] { '=', '<', '>', ':' }) < 0) continue;
                int at = a.IndexOfAny(new[] { '=', '<', '>', ':' });
                if (at < 1) continue;
                string name = a.Substring(0, at), rest = a.Substring(at + 1);
                if (a[at] == ':') { if (ways.TryGetValue(name, out var o) && o != rest) return $"{name}:{o} and {name}:{rest}"; ways[name] = rest; continue; }
                float v = float.Parse(rest, CultureInfo.InvariantCulture);
                if (a[at] is '=' or '>') least[name] = Mathf.Max(least.TryGetValue(name, out float l) ? l : float.MinValue, a[at] == '=' ? v : v + .001f);
                if (a[at] is '=' or '<') most[name] = Mathf.Min(most.TryGetValue(name, out float m) ? m : float.MaxValue, a[at] == '=' ? v : v - .001f);
                if (least.TryGetValue(name, out float lo) && most.TryGetValue(name, out float hi) && lo > hi) return $"{name} cannot be both";
            }
            return "";
        }

        /// <summary>Can this quest (or one outcome of it) happen when that one ended so?</summary>
        bool Possible(S.Quest q, string end, S.Quest given, string gave)
        {
            var worlds = end == "" ? ReqQuest(q) : ReqEnd(q, end);
            if (given == null || given.Again > 0) return worlds.Count > 0;
            int bit = Bit(given, gave);
            return worlds.Exists(w => !w.TryGetValue(given.Id, out int b) || (b & bit) != 0);
        }

        // ------------------------------------------------------------------ the questions

        void Reach(S.Quest q)
        {
            foreach (var line in q.Needs.Append(q.When).Concat(q.Steps.Select(s => s.After)).Concat(q.Talks.Select(t => t.When)))
                foreach (var alt in line.Split(new[] { " or " }, StringSplitOptions.None))
                {
                    var atoms = alt.Split('&').Select(x => x.Trim()).Where(x => x != "").ToList();
                    string why = Against(atoms);
                    if (why != "") Bad("incompatible", q, $"these can never be so together: {why} (in \"{alt}\")");
                    else if (Cond(alt).Count == 0 && atoms.All(a => Atom(a).Count > 0)) Bad("incompatible", q, $"each of these can be so, but never all of them: \"{alt}\"");
                }
            if (ReqQuest(q).Count == 0) { Bad("unreachable", q, "there is no way to come to it"); return; }
            foreach (var s in q.Steps) if (!Marker(q, s) && ReqStep(q, s).Count == 0) Bad("unreachable", q, $"the step \"{s.Id}\" can never be done", s.Line);
            foreach (var e in q.Ends) if (ReqEnd(q, e.Id).Count == 0) Bad("unreachable", q, $"the outcome \"{e.Id}\" can never come about", e.Line);
            foreach (var n in q.Nodes) if (ReqNode(q, n).Count == 0) Bad("unreachable", q, $"the page \"{n.Id}\" can never be come to", n.Line);
        }

        /// <summary>A step that is done by the quest's ending ("decide"), and never by itself.</summary>
        static bool Marker(S.Quest q, S.Step s) => s.Auto == "" && !q.Nodes.Exists(n => Parts(n.What).Contains($"quest did {q.Id} {s.Id}"));

        /// <summary>From everywhere he can get to within the quest there has to be a way to an end that asks only for time, money and walking.</summary>
        void Inside(S.Quest q)
        {
            if (q.Late > 0 || ReqQuest(q).Count == 0) return;
            var own = setters.Where(s => s.Value.Exists(x => x.quest == q.Id && x.end == "")).Select(s => s.Key).ToHashSet();
            // 2 so, 1 perhaps (it hangs on what was done elsewhere, or on what people think of him), 0 not so
            int So(string when, HashSet<string> state) => string.IsNullOrEmpty(when) ? 2 : when.Split(new[] { " or " }, StringSplitOptions.None).Max(alt => alt.Split('&').Select(x => x.Trim()).Min(a =>
            {
                bool not = a.StartsWith("!");
                if (not) a = a.Substring(1);
                bool? now = a.StartsWith($"q.{q.Id}/") ? state.Contains(a.Substring(q.Id.Length + 3)) : a.StartsWith("f.") && own.Contains(a.Substring(2)) && !outside.Contains(a.Substring(2)) ? state.Contains(a) : null;
                if (now is { } b) return b != not ? 2 : 0;
                if (a[0] == '$' || a is "day" or "eve" or "late" or "car" or "new" || a.StartsWith("in.") || a.StartsWith("at.") || a.StartsWith("been.") || a.StartsWith("had.") || a.StartsWith("hour") || a.StartsWith("n>") || a.StartsWith("bottles")) return 2;
                return 1;
            }));
            const string End = "END";
            HashSet<string> After(HashSet<string> from, string what)
            {
                var to = new HashSet<string>(from);
                foreach (var p in Parts(what))
                {
                    if (p.StartsWith("f.")) to.Add(p); else if (p.StartsWith("-f.")) to.Remove(p.Substring(1));
                    else if (p.StartsWith($"quest did {q.Id} ")) { var s = q.StepOf(p.Substring(p.LastIndexOf(' ') + 1)); if (to.Add(s.Id)) to = After(to, s.Then); }
                    else if (p.StartsWith($"quest end {q.Id} ")) return new HashSet<string> { End };
                }
                return to;
            }
            IEnumerable<(HashSet<string> to, bool sure)> Moves(HashSet<string> from, bool ask)
            {
                var todo = new Queue<(Affairs.Script.Node n, HashSet<string> state, int sure)>();
                var been = new HashSet<string>();
                void Into(string id, HashSet<string> state, int sure) { foreach (var n in q.Nodes.Where(n => n.Id == id)) { int so = Mathf.Min(sure, So(n.When, state)); if (so > 0 && been.Add($"{n.Line} {so} {string.Join(",", state.OrderBy(x => x))}")) todo.Enqueue((n, After(state, n.What), so)); } }
                foreach (var t in q.Talks.Where(t => t.Ask == ask)) { int so = So(t.When, from); if (so > 0) Into(t.To, from, so); }
                while (todo.Count > 0)
                {
                    var (n, state, sure) = todo.Dequeue();
                    if (!ask || Parts(n.What).Contains("quest take " + q.Id)) yield return (state, sure == 2);
                    if (state.Contains(End)) continue;
                    foreach (var c in n.Choices.Where(c => c.To != "bye")) { int so = Mathf.Min(sure, So(c.When, state)); if (so > 0) Into(c.To, state, so); }
                }
                if (ask) yield break;
                foreach (var s in q.Steps.Where(s => s.Auto != "" && !from.Contains(s.Id)))
                {
                    int so = Mathf.Min(So(s.After, from), So(s.Auto, from));
                    if (so > 0) yield return (After(from, $"quest did {q.Id} {s.Id}"), so == 2);
                }
                foreach (var e in q.Ends.Where(e => e.Auto != "")) { int so = So(e.Auto, from); if (so > 0) yield return (new HashSet<string> { End }, so == 2); }
            }
            static string Key(HashSet<string> s) => string.Join(",", s.OrderBy(x => x, StringComparer.Ordinal));
            var sureTo = new Dictionary<string, HashSet<string>>();
            var states = new Queue<HashSet<string>>(Moves(new HashSet<string>(), true).Select(m => m.to));
            var seen = new HashSet<string>();
            while (states.Count > 0 && seen.Count < 4000)
            {
                var s = states.Dequeue();
                if (!seen.Add(Key(s)) || s.Contains(End)) continue;
                sureTo[Key(s)] = new HashSet<string>();
                foreach (var (to, sure) in Moves(s, false)) { if (sure) sureTo[Key(s)].Add(Key(to)); states.Enqueue(to); }
            }
            var good = new HashSet<string> { End };
            for (bool more = true; more;) { more = false; foreach (var p in sureTo) if (!good.Contains(p.Key) && p.Value.Overlaps(good)) more = good.Add(p.Key); }
            foreach (var p in sureTo.Keys.Where(k => !good.Contains(k))) Bad("dead end", q, $"with {(p == "" ? "nothing done" : p)} he can be left with no way to finish it, whatever he pays and wherever he goes");
        }

        /// <summary>What an ending shuts for good has to be written with it, and what is written has to be true.</summary>
        void Exclusions(S.Quest q)
        {
            if (q.Again > 0) return;
            foreach (var (end, closes, line) in q.Ends.Select(e => (e.Id, e.Closes, e.Line)).Concat(q.Window > 0 ? new[] { ("missed", q.MissedCloses, q.Line) } : new (string, List<S.Close>, int)[0]))
            {
                foreach (var o in S.All.Values.Where(o => o != q))
                {
                    if (Possible(o, "", null, "") && !Possible(o, "", q, end)) { if (!closes.Exists(c => c.Quest == o.Id && c.End == "")) Bad("exclusion", q, $"\"{end}\" shuts the quest \"{o.Id}\" for good, and does not say so (closes {o.Id} | why)", line); continue; }
                    foreach (var e in o.Ends)
                        if (Possible(o, e.Id, null, "") && !Possible(o, e.Id, q, end) && !closes.Exists(c => c.Quest == o.Id && (c.End == e.Id || c.End == ""))) Bad("exclusion", q, $"\"{end}\" shuts the outcome \"{o.Id}:{e.Id}\" for good, and does not say so (closes {o.Id}:{e.Id} | why)", line);
                }
                foreach (var c in closes) if (Possible(S.All[c.Quest], c.End, q, end)) Bad("exclusion", q, $"\"{end}\" is said to close {c.Quest}{(c.End == "" ? "" : ":" + c.End)}, but it can still be come to", line);
            }
        }

        /// <summary>However a quest of a storyline ends, the storyline can still be brought to its end, or the file says why not (stands).</summary>
        void Arcs()
        {
            foreach (var arc in S.Arcs.Values)
            {
                var last = S.InArc(arc.Id).Where(q => q.Final).ToList();
                if (!S.InArc(arc.Id).Any()) { Bad("unreachable", null, $"the storyline \"{arc.Id}\" has no quests", arc.Line, false); continue; }
                if (last.Count == 0) { Bad("dead end", S.InArc(arc.Id).Last(), $"no quest of \"{arc.Name}\" is marked as its last (final)"); continue; }
                foreach (var q in S.InArc(arc.Id).Where(q => !q.Final && q.Again == 0))
                    foreach (string end in q.Ends.Select(e => e.Id).Concat(q.Window > 0 ? new[] { "missed" } : new string[0]))
                        if (!last.Exists(l => Possible(l, "", q, end)) && (q.EndOf(end)?.Stands ?? "") == "") Bad("dead end", q, $"after \"{end}\" the storyline \"{arc.Name}\" can never be finished, and the file does not say that it is meant (stands)", q.EndOf(end)?.Line ?? q.Line);
            }
        }
    }
}
