using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U013: how Danny stands with every quest, as the save keeps it, and the rules that move them. What the quests are (their
    /// steps, words, outcomes and what leads to what) is Quests.Script's, read from Data/quests.txt; conditions and effects are
    /// those of Affairs, with a few more (Docs/QUESTS.md). Nothing here knows any single quest.
    /// </summary>
    public class Quests
    {
        /// <summary>Stage: "" not begun, "offered" (he has been told), "active", and at the end "won", "lost" or "missed" (the chance went by).</summary>
        public class State
        {
            public string Stage = "", Outcome = "";
            /// <summary>The nights: it last moved, he took it on, it could first be had. Times: how often it was ended.</summary>
            public int Night = -1, Begun = -1, Since = -1, Times;
            public List<string> Done = new(), Open = new();
            /// <summary>Every outcome it ever had (a job can be done again).</summary>
            public List<string> Past = new();
            [JsonIgnore] public bool Over => Stage is "won" or "lost" or "missed";
        }

        /// <summary>By the quest's permanent id. A quest the data no longer has stays in the save and is left alone.</summary>
        public Dictionary<string, State> Book = new();

        /// <summary>Something to tell the player: "new", "taken", "step", "did", "won", "lost", "missed".</summary>
        public class Word { public string Kind, Quest, Text; }
        [JsonIgnore] public readonly List<Word> Words = new();

        /// <summary>Where Danny is, set by the game: the room he is in, the doors he is before, whether he sits in a car; and the minute.</summary>
        [JsonIgnore] public string Here = "";
        [JsonIgnore] public readonly HashSet<string> Near = new();
        [JsonIgnore] public bool Driving;
        [JsonIgnore] public float Minute = GameClock.StartMinute;

        static readonly State Nothing = new();
        public State Of(string id) => Book.TryGetValue(id, out var s) ? s : Nothing;
        State Own(string id) { if (!Book.TryGetValue(id, out var s)) Book[id] = s = new State(); return s; }

        // ------------------------------------------------------------------ what is so

        /// <summary>The atoms that begin with q. : id (ended), id:won, id:lost, id:missed, id:active, id:offered, id:outcome, id/step, id+nights, id&gt;times.</summary>
        internal bool Holds(string p, int night)
        {
            int at = p.IndexOfAny(new[] { ':', '/', '+', '>' });
            var s = Of(at < 0 ? p : p.Substring(0, at));
            if (at < 0) return s.Times > 0;
            string rest = p.Substring(at + 1);
            switch (p[at])
            {
                case '/': return s.Done.Contains(rest);
                case '+': return s.Times > 0 && night - s.Night >= int.Parse(rest, CultureInfo.InvariantCulture);
                case '>': return s.Times > int.Parse(rest, CultureInfo.InvariantCulture);
            }
            return rest is "active" or "offered" or "missed" ? s.Stage == rest
                : rest is "won" or "lost" ? s.Past.Any(o => Script.All.TryGetValue(p.Substring(0, at), out var q) && q.EndOf(o) is { } e && e.Won == (rest == "won"))
                : s.Past.Contains(rest);
        }

        /// <summary>Not begun, or a job whose nights between are over.</summary>
        public bool Fresh(Script.Quest q, int night)
        {
            var s = Of(q.Id);
            return s.Stage == "" || s.Over && q.Again > 0 && s.Stage != "missed" && night - s.Night >= q.Again;
        }

        public bool NeedsMet(Script.Quest q, Rackets r, Func<string, bool> met = null) => q.Needs.Count == 0 || q.Needs.Exists(n => Affairs.Holds(n, r, Minute, met));

        /// <summary>Could it be begun now?</summary>
        public bool Available(Script.Quest q, Rackets r, Func<string, bool> met = null) => Fresh(q, r.Night) && NeedsMet(q, r, met) && Affairs.Holds(q.When, r, Minute, met);

        // ------------------------------------------------------------------ what moves

        /// <summary>One move of a quest ("offer", "take", "did", "end"). What came too late or twice does nothing, so nothing is ever paid twice.</summary>
        public List<string> Do(string op, string id, string arg, Rackets r)
        {
            var left = new List<string>();
            if (!Script.All.TryGetValue(id, out var q)) return left;
            var s = Own(id);
            switch (op)
            {
                case "offer":
                    if (!Fresh(q, r.Night)) break;
                    Again(s);
                    s.Stage = "offered"; s.Night = r.Night;
                    if (s.Since < 0) s.Since = r.Night;
                    Say("new", q, q.About);
                    break;
                case "take":
                    if (s.Stage != "offered") { if (!Fresh(q, r.Night)) break; Again(s); }
                    s.Stage = "active"; s.Night = s.Begun = r.Night;
                    Say("taken", q, q.About);
                    left.AddRange(Update(r));
                    break;
                case "did":
                    if (s.Stage != "active" || s.Done.Contains(arg) || q.StepOf(arg) is not { } step) break;
                    s.Done.Add(arg);
                    if (!s.Open.Contains(arg)) s.Open.Add(arg);
                    s.Night = r.Night;
                    Say("did", q, step.Text);
                    left.AddRange(Affairs.Do(step.Then, r));
                    left.AddRange(Update(r));
                    break;
                case "end":
                    if (s.Stage is not ("active" or "offered") || q.EndOf(arg) is not { } end) break;
                    s.Stage = end.Won ? "won" : "lost";
                    s.Outcome = arg; s.Night = r.Night; s.Times++; s.Since = -1;
                    if (!s.Past.Contains(arg)) s.Past.Add(arg);
                    Say(s.Stage, q, end.Text);
                    left.AddRange(Affairs.Do(end.Does, r));
                    left.AddRange(Update(r));
                    break;
            }
            return left;

            static void Again(State s) { s.Done.Clear(); s.Open.Clear(); s.Outcome = ""; s.Stage = ""; }
        }

        void Say(string kind, Script.Quest q, string text) => Words.Add(new Word { Kind = kind, Quest = q.Id, Text = text });

        /// <summary>What follows by itself: steps that come open, steps and endings whose condition has come true, chances that have come up.</summary>
        public List<string> Update(Rackets r)
        {
            var left = new List<string>();
            foreach (var q in Script.All.Values)
            {
                if (q.Window > 0 && Fresh(q, r.Night) && Available(q, r) && Own(q.Id).Since < 0) Own(q.Id).Since = r.Night;
                var s = Of(q.Id);
                if (s.Stage != "active") continue;
                foreach (var t in q.Steps)
                {
                    if (s.Stage != "active") break;
                    if (s.Done.Contains(t.Id)) continue;
                    if (!s.Open.Contains(t.Id))
                    {
                        if (!Affairs.Holds(t.After, r, Minute)) continue;
                        s.Open.Add(t.Id);
                        if (t.Auto == "" || !Affairs.Holds(t.Auto, r, Minute)) Say("step", q, t.Text);
                    }
                    if (t.Auto != "" && Affairs.Holds(t.Auto, r, Minute)) left.AddRange(Do("did", q.Id, t.Id, r));
                }
                foreach (var e in q.Ends) if (s.Stage == "active" && e.Auto != "" && Affairs.Holds(e.Auto, r, Minute)) left.AddRange(Do("end", q.Id, e.Id, r));
            }
            return left;
        }

        /// <summary>The night is over: what was promised for too long comes to its end, chances nobody took are gone.</summary>
        internal void EndNight(Rackets r)
        {
            Minute = GameClock.StartMinute;
            Update(r);
            foreach (var q in Script.All.Values)
            {
                var s = Of(q.Id);
                if (s.Stage == "active" && q.Late > 0 && r.Night - s.Begun >= q.Late) Do("end", q.Id, q.LateEnd, r);
                else if (q.Window > 0 && s.Stage is "" or "offered" && s.Since >= 0 && r.Night - s.Since >= q.Window)
                {
                    bool told = s.Stage == "offered";
                    (s.Stage, s.Outcome, s.Night) = ("missed", told ? "missed" : "", r.Night);
                    // he hears of it, and it counts against him, only if somebody had asked him
                    if (told) { Say("missed", q, q.Missed); Affairs.Do(q.MissedDoes, r); }
                }
            }
        }

        // ------------------------------------------------------------------ for the developer tools

        /// <summary>To its beginning again. What it paid and what people remember stay.</summary>
        public void Forget(string id) => Book.Remove(id);

        /// <summary>Taken up whatever it waits for.</summary>
        public List<string> Force(string id, Rackets r) { Forget(id); return Do("take", id, "", r); }

        /// <summary>Begun if it was not, and brought to this end by its own rules.</summary>
        public List<string> ForceEnd(string id, string outcome, Rackets r)
        {
            var left = Of(id).Stage == "active" ? new List<string>() : Force(id, r);
            left.AddRange(Do("end", id, outcome, r));
            return left;
        }

        // ------------------------------------------------------------------ the script

        /// <summary>Data/quests.txt, read once, after affairs.txt (whose people, papers and nights it shares).</summary>
        public static class Script
        {
            public class Arc { public string Id, Name, About; public bool Main; public int Order, Line; }
            public class Step { public string Id, After = "", Text = "", Place = "", Who = "", Auto = "", Then = ""; public bool Optional; public int Line; }
            public class Close { public string Quest, End, Why; }
            public class End
            {
                public string Id, Auto = "", Text = "", Does = "", Stands = "";
                public bool Won;
                public int Line;
                public List<Close> Closes = new();
            }
            /// <summary>Where a talk of the quest begins: whom, when, and what Danny says. Ask: before he has taken it on.</summary>
            public class Talk { public string Who, When, Text, To; public bool Ask; public int Line; }
            public class Quest
            {
                public string Id, Title, Arc = "", Kind = "side", Giver = "", About = "", Reward = "", When = "", Missed = "", MissedDoes = "", LateEnd = "";
                public int Order, Window, Late, Again, Line;
                public bool Final;
                /// <summary>Each line of it is one way in; within a line everything has to be so.</summary>
                public List<string> Needs = new();
                public List<Step> Steps = new();
                public List<End> Ends = new();
                public List<Talk> Talks = new();
                public List<Affairs.Script.Node> Nodes = new();
                public List<string> Notes = new();
                public List<Close> MissedCloses = new();
                public Step StepOf(string id) => Steps.Find(s => s.Id == id);
                public End EndOf(string id) => Ends.Find(e => e.Id == id);
            }
            /// <summary>What somebody says first, now that something has happened (once a night).</summary>
            public class Hail { public string Who, When, Text, Quest; public int Line; }

            public static readonly Dictionary<string, Arc> Arcs = new();
            /// <summary>In the order of the file.</summary>
            public static readonly Dictionary<string, Quest> All = new();
            public static readonly List<Hail> Hails = new();
            /// <summary>The nightly lines and the papers that came from this file, for the catalogue.</summary>
            public static readonly List<(string quest, string when, string what)> Nights = new();
            /// <summary>What could not be read, with its line.</summary>
            public static readonly List<string> Unread = new();

            public static IEnumerable<Quest> InArc(string arc) => All.Values.Where(q => q.Arc == arc).OrderBy(q => q.Order);

            /// <param name="trial">Faults are expected (the validator is being tried): kept in Unread, not logged.</param>
            public static void Read(string text, bool trial = false)
            {
                foreach (var o in Nights) Affairs.Script.Nights.RemoveAll(x => x.Item1 == o.when && x.Item2 == o.what);   // read again: not twice
                Arcs.Clear(); All.Clear(); Hails.Clear(); Nights.Clear(); Unread.Clear();
                Quest q = null;
                Step step = null;
                End end = null;
                Affairs.Script.Node node = null;
                int n = 0;
                foreach (var raw in text.Split('\n'))
                {
                    n++;
                    string line = raw.Trim();
                    if (line == "" || line[0] == '#') continue;
                    int space = line.IndexOf(' ');
                    string word = space < 0 ? line : line.Substring(0, space), rest = space < 0 ? "" : line.Substring(space + 1).Trim();
                    string[] Cut(int most) => rest.Split(new[] { '|' }, most).Select(x => x.Trim()).ToArray();
                    string Cond(string c) => Local(c, q.Id);
                    string Eff(string e) => Moves(e, q.Id);
                    static string More(string a, string b) => a == "" ? b : a + "; " + b;
                    try
                    {
                        switch (word)
                        {
                            case "arc" when q == null || rest.Contains("|"):   // arc id | name | main or side | about
                            {
                                var c = Cut(4);
                                if (!Id(c[0]) || Arcs.ContainsKey(c[0])) throw new FormatException("an arc needs an id of its own");
                                Arcs[c[0]] = new Arc { Id = c[0], Name = c[1], Main = c[2] == "main", About = c[3], Order = Arcs.Count, Line = n };
                                q = null;
                                break;
                            }
                            case "quest":   // quest id | title
                            {
                                var c = Cut(2);
                                if (!Id(c[0]) || All.ContainsKey(c[0])) throw new FormatException("a quest needs an id of its own (small letters, figures and _)");
                                All[c[0]] = q = new Quest { Id = c[0], Title = c[1], Line = n };
                                step = null; end = null; node = null;
                                break;
                            }
                            case "arc": { var c = rest.Split(' '); q.Arc = c[0]; q.Order = c.Length > 1 ? int.Parse(c[1]) : 0; break; }
                            case "kind": q.Kind = rest; break;
                            case "giver": q.Giver = rest; break;
                            case "about": q.About = rest; break;
                            case "reward": q.Reward = rest; break;
                            case "needs": q.Needs.Add(Cond(rest)); break;
                            case "when": q.When = Cond(rest); break;
                            case "again": q.Again = int.Parse(rest); break;
                            case "final": q.Final = true; break;
                            case "note": q.Notes.Add(rest); break;
                            case "window": { var c = Cut(3); q.Window = int.Parse(c[0]); q.Missed = c[1]; q.MissedDoes = c.Length > 2 ? Eff(c[2]) : ""; end = null; break; }   // window nights | words | effects
                            case "late": { var c = rest.Split(' '); q.Late = int.Parse(c[0]); q.LateEnd = c[1]; break; }   // late nights outcome
                            case "step":   // step id ~ ?after | what to do | place | who        (~ optional)
                            {
                                var c = Cut(4);
                                var (id, after) = Head(c[0]);
                                bool may = id.EndsWith("~");
                                if (may) id = id.TrimEnd('~', ' ');
                                if (!Id(id) || q.StepOf(id) != null) throw new FormatException("a step needs an id of its own");
                                q.Steps.Add(step = new Step { Id = id, After = Cond(after), Optional = may, Text = c[1], Place = c.Length > 2 ? c[2] : "", Who = c.Length > 3 ? c[3] : "", Line = n });
                                break;
                            }
                            case "done": step.Auto = Cond(rest); break;
                            case "then": step.Then = More(step.Then, Eff(rest)); break;
                            case "end":   // end id won|lost ?by itself when | how it came out
                            {
                                var c = Cut(2);
                                var (head, auto) = Head(c[0]);
                                var h = head.Split(' ');
                                if (!Id(h[0]) || q.EndOf(h[0]) != null || h[1] is not ("won" or "lost") || h[0] is "won" or "lost" or "missed" or "active" or "offered") throw new FormatException("an outcome needs an id of its own, and won or lost");
                                q.Ends.Add(end = new End { Id = h[0], Won = h[1] == "won", Auto = Cond(auto), Text = c[1], Line = n });
                                break;
                            }
                            case "does": end.Does = More(end.Does, Eff(rest)); break;
                            case "stands": end.Stands = rest; break;
                            case "closes":   // closes quest or quest:outcome | why      (after a window: what the missed chance closes)
                            {
                                var c = Cut(2);
                                int at = c[0].IndexOf(':');
                                (end?.Closes ?? q.MissedCloses).Add(new Close { Quest = at < 0 ? c[0] : c[0].Substring(0, at), End = at < 0 ? "" : c[0].Substring(at + 1), Why = c[1] });
                                break;
                            }
                            case "ask": case "at":   // at who ?when | what Danny says -> page
                            {
                                var c = Cut(2);
                                var (who, when) = Head(c[0]);
                                int to = c[1].LastIndexOf("->", StringComparison.Ordinal);
                                if (to < 0) throw new FormatException("which page does it lead to (->)");
                                q.Talks.Add(new Talk { Who = who, When = Cond(when), Ask = word == "ask", Text = c[1].Substring(0, to).Trim(), To = c[1].Substring(to + 2).Trim(), Line = n });
                                break;
                            }
                            case "*": { var c = Cut(2); var (id, when) = Head(c[0]); q.Nodes.Add(node = new Affairs.Script.Node { Id = id, When = Cond(when), Text = c[1], Line = n }); break; }
                            case "+": { var c = Cut(2); var (id, when) = Head(c[0]); node.Choices.Add(new Affairs.Script.Choice { To = id, When = Cond(when), Text = c[1] }); break; }
                            case "!": node.What = More(node.What, Eff(rest)); break;
                            case "hail": { var c = Cut(2); var (who, when) = Head(c[0]); Hails.Add(new Hail { Who = who, When = Cond(when), Text = c[1], Quest = q.Id, Line = n }); break; }
                            case "night": { var c = Cut(2); var when = Cond(c[0].TrimStart('?')); Nights.Add((q.Id, when, Eff(c[1]))); Affairs.Script.Nights.Add((when, Eff(c[1]))); break; }
                            case "^": { var c = Cut(5); Affairs.Script.Papers[c[0]] = new Affairs.Script.Story { Key = c[0], Weight = int.Parse(c[1]), Head = c[2], Body = c[3], Said = c.Length > 4 ? c[4] : "" }; break; }
                            default: throw new FormatException($"\"{word}\" is not a word of this file");
                        }
                    }
                    catch (Exception e)
                    {
                        string bad = $"quests.txt line {n}: {(e is NullReferenceException or IndexOutOfRangeException ? "something is missing before or on this line" : e.Message)}: {line}";
                        Unread.Add(bad);
                        if (!trial) Debug.LogError(bad);
                    }
                }
            }

            static bool Id(string s) => s.Length > 0 && s.All(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
            static (string, string) Head(string s) { int at = s.IndexOf('?'); return at < 0 ? (s.Trim(), "") : (s.Substring(0, at).Trim(), s.Substring(at + 1).Trim()); }

            /// <summary>o.step is a step of this quest, done: written out in full, so that every condition can be read anywhere.</summary>
            static string Local(string when, string quest) => string.Join(" or ", when.Split(new[] { " or " }, StringSplitOptions.None).Select(a => string.Join("&", a.Split('&').Select(p =>
            {
                p = p.Trim();
                bool not = p.StartsWith("!");
                if (not) p = p.Substring(1);
                if (p.StartsWith("o.")) p = $"q.{quest}/{p.Substring(2)}";
                return (not ? "!" : "") + p;
            }))));

            /// <summary>offer, take, did step and end outcome are this quest's.</summary>
            static string Moves(string what, string quest) => string.Join("; ", what.Split(';').Select(p => p.Trim()).Where(p => p != "").Select(p =>
            {
                var w = p.Split(' ');
                return w[0] is "offer" or "take" && w.Length == 1 ? $"quest {w[0]} {quest}" : w[0] is "did" or "end" && w.Length == 2 ? $"quest {w[0]} {quest} {w[1]}" : p;
            }));
        }
    }

    public partial class Conversations
    {
        /// <summary>What the quests put on the first page somebody says: a greeting that knows what happened, and what Danny can bring up.</summary>
        void QuestChoices(string who, string step, Page p, TalkContext x)
        {
            if (step is not ("hello" or "holster") || x.Interrupted || x.FirstMeeting || p.Choices.Exists(c => c.Id is "holster" || c.Id.StartsWith("q."))) return;
            var book = r.Quests;
            float minute = book.Minute = x.Clock?.Minute ?? book.Minute;
            bool Met(string id) => id == "@" ? !x.New : x.Friends.Contains(id) || id == who && !x.New;
            for (int i = 0; i < Quests.Script.Hails.Count; i++)
            {
                var h = Quests.Script.Hails[i];
                if (h.Who != who || r.Had("hail" + h.Line) > 0 || !Affairs.Holds(h.When, r, minute, Met)) continue;
                r.Tonight["hail" + h.Line] = 1;
                (p.Text, p.Told, p.Voice, p.Tone) = (h.Text, true, null, null);
                break;
            }
            var more = new List<Choice>();
            foreach (bool ask in new[] { false, true })
                foreach (var q in Quests.Script.All.Values)
                {
                    string stage = book.Of(q.Id).Stage;
                    if (ask ? !(stage == "offered" || book.Available(q, r, Met)) : stage != "active") continue;
                    foreach (var t in q.Talks) if (t.Ask == ask && t.Who == who && Affairs.Holds(t.When, r, minute, Met)) more.Add(new Choice($"q.{q.Id}/{t.To}", t.Text));
                }
            if (more.Count == 0) return;
            more = more.Take(2).ToList();
            // four answers is what the panel holds: small talk waits, never the goodbye or another piece of work
            while (p.Choices.Count + more.Count > 4)
            {
                int small = p.Choices.FindLastIndex(c => c.Id is "news" or "later" or "trade" or "talk" or "work" or "gossip" or "shelves" or "place" or "late" or "list");
                if (small < 0) small = p.Choices.FindLastIndex(c => c.Id != "bye");
                if (small < 0) break;
                p.Choices.RemoveAt(small);
            }
            p.Choices.InsertRange(0, more);
        }

        /// <summary>A page of a quest: step is q.quest/page.</summary>
        Page QuestPage(string who, string step, TalkContext x)
        {
            int cut = step.IndexOf('/');
            if (cut < 0 || !Quests.Script.All.TryGetValue(step.Substring(2, cut - 2), out var q)) return null;
            string id = step.Substring(cut + 1);
            float minute = r.Quests.Minute = x.Clock?.Minute ?? r.Quests.Minute;
            bool Met(string m) => m == "@" ? !x.New : x.Friends.Contains(m) || m == who && !x.New;
            var node = q.Nodes.Find(n => n.Id == id && Affairs.Holds(n.When, r, minute, Met));
            if (node == null) return null;
            var left = Affairs.Do(node.What, r, who);
            var next = node.Choices.Where(c => Affairs.Holds(c.When, r, minute, Met)).Take(4).Select(c => new Choice(c.To == "bye" ? "bye" : $"q.{q.Id}/{c.To}", c.Text)).ToArray();
            return Tell(who, node.Text, next).Do("affair", string.Join(";", left));
        }
    }
}
