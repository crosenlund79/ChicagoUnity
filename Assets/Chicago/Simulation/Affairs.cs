using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U011: what is going on in the city besides Danny, as the save keeps it: how far each story has come and by which road,
    /// what people know or have agreed to, the places he has been told of, and what the papers had. The stories themselves,
    /// and the words, are Affairs.Script's (Data/affairs.txt).
    /// </summary>
    public class Affairs
    {
        public class Story { public int Step, Night, Begun; public string Way = "", Outcome = ""; public bool Done; }
        public class Item { public string Key; public int Night, Paper; }

        public Dictionary<string, Story> Stories = new();
        public List<string> Flags = new();
        /// <summary>Places Danny knows of (told, passed or entered), and those he has been inside.</summary>
        public List<string> Known = new(), Visited = new();
        public List<Item> News = new();

        public Story Of(string id) { if (!Stories.TryGetValue(id, out var s)) Stories[id] = s = new Story(); return s; }
        public int Step(string id) => Stories.TryGetValue(id, out var s) ? s.Step : 0;
        public bool Flag(string f) => Flags.Contains(f);
        public void Set(string f, bool on = true) { if (!on) Flags.Remove(f); else if (!Flags.Contains(f)) Flags.Add(f); }
        /// <summary>True the first time.</summary>
        public bool Know(string place) { if (Known.Contains(place)) return false; Known.Add(place); return true; }

        // ------------------------------------------------------------------ the conditions and what they lead to

        /// <summary>
        /// Every part of it, joined by &amp;: f.flag, had.thing (tonight), story=2, story&gt;1, story&lt;3, story+2 (that many nights since
        /// it last moved), story:way, $5 (money on him), new (he has never spoken to them), day, eve, late, likes.who, fears.who, met.who, and the numbers n (the night), respect, fear,
        /// liking, heat, trust, weight, described, bottles, arrests, hour. A ! in front turns a part round.
        /// U013: " or " between whole conditions; q.quest... (Quests.Holds); in.place (he is in it), at.place (before its door), been.place, car.
        /// </summary>
        public static bool Holds(string when, Rackets r, float minute, Func<string, bool> met = null)
        {
            if (string.IsNullOrEmpty(when)) return true;
            int or = when.IndexOf(" or ", StringComparison.Ordinal);   // U013
            if (or >= 0) return Holds(when.Substring(0, or), r, minute, met) || Holds(when.Substring(or + 4), r, minute, met);
            foreach (var part in when.Split('&'))
            {
                string p = part.Trim();
                bool not = p.StartsWith("!");
                if (not) p = p.Substring(1);
                if (p.Length > 0 && One(p, r, minute, met) == not) return false;
            }
            return true;
        }

        static bool One(string p, Rackets r, float minute, Func<string, bool> met)
        {
            var a = r.Affairs;
            float hour = minute / 60f % 24f;
            if (p.StartsWith("q.")) return r.Quests.Holds(p.Substring(2), r.Night);
            if (p[0] == '$') return r.Money >= Cents(p.Substring(1));
            switch (p) { case "new": return met != null && !met("@"); case "day": return hour >= 7 && hour < 18; case "eve": return hour >= 18; case "late": return hour < 6; case "car": return r.Quests.Driving; }
            int dot = p.IndexOf('.');
            if (dot > 0 && p.IndexOfAny(Signs) < 0)
            {
                string what = p.Substring(dot + 1);
                switch (p.Substring(0, dot))
                {
                    case "f": return a.Flag(what);
                    case "had": return r.Had("u11." + what) > 0;
                    case "likes": return r.Memory.Attitude(what, r.Night).y >= 2f;
                    case "fears": return r.Memory.Attitude(what, r.Night).x >= 2f;
                    case "met": return met != null && met(what);
                    case "knows": return a.Known.Contains(what);
                    case "in": return r.Quests.Here == what;
                    case "at": return r.Quests.Near.Contains(what);
                    case "been": return a.Visited.Contains(what);
                }
                throw new FormatException("condition " + p);
            }
            int at = p.IndexOfAny(Signs);
            if (at < 1) throw new FormatException("condition " + p);
            string name = p.Substring(0, at), rest = p.Substring(at + 1);
            if (p[at] == ':') return a.Of(name).Way == rest;
            float want = float.Parse(rest, CultureInfo.InvariantCulture);
            if (p[at] == '+') return a.Step(name) > 0 && r.Night - a.Of(name).Night >= want;
            float have = name switch
            {
                "n" => r.Night, "respect" => r.Name.Respect, "fear" => r.Name.Fear, "liking" => r.Name.Liking, "heat" => r.Underworld.Heat, "trust" => r.Boss.Trust,
                "weight" => r.Mercer.Influence, "described" => r.Intel.Description, "bottles" => r.Bottles, "arrests" => r.Arrests, "hour" => hour, _ => a.Step(name)
            };
            return p[at] == '=' ? Mathf.Abs(have - want) < .01f : p[at] == '>' ? have > want : have < want;
        }

        static readonly char[] Signs = { '=', '<', '>', '+', ':' };
        static int Cents(string dollars) => Mathf.RoundToInt(float.Parse(dollars, CultureInfo.InvariantCulture) * 100f);

        /// <summary>
        /// What a page or a night leads to, in order. What the game has to do (time passing, a bed, a dressing) comes back as a
        /// list; the rest is done here, on the ledgers everything else uses.
        /// </summary>
        public static List<string> Do(string what, Rackets r, string who = "")
        {
            var left = new List<string>();
            if (string.IsNullOrEmpty(what)) return left;
            var a = r.Affairs;
            foreach (var part in what.Split(';'))
            {
                string p = part.Trim();
                if (p == "") continue;
                int space = p.IndexOf(' ');
                string verb = space < 0 ? p : p.Substring(0, space), rest = space < 0 ? "" : p.Substring(space + 1).Trim();
                float N() => float.Parse(rest.Substring(rest.LastIndexOf(' ') + 1), CultureInfo.InvariantCulture);
                if (space < 0 && p.StartsWith("f.")) { a.Set(p.Substring(2)); continue; }
                if (space < 0 && p.StartsWith("-f.")) { a.Set(p.Substring(3), false); continue; }
                if (space < 0 && p.StartsWith("had.")) { r.Tonight["u11." + p.Substring(4)] = r.Had("u11." + p.Substring(4)) + 1; continue; }
                int at = verb.IndexOfAny(Signs);
                if (at > 0)
                {
                    var s = a.Of(verb.Substring(0, at));
                    if (verb[at] == ':') s.Way = verb.Substring(at + 1);
                    else
                    {
                        int step = int.Parse(verb.Substring(at + 1));
                        if (s.Step == 0 && step > 0) s.Begun = r.Night;
                        s.Step = step;
                        s.Night = r.Night;
                    }
                    if (rest != "") { s.Outcome = rest; s.Done = true; }   // "story=9 how it came out": the end of it
                    continue;
                }
                switch (verb)
                {
                    case "pay": r.Money = Mathf.Max(0, r.Money - Cents(rest)); break;
                    case "get": r.Money += Cents(rest); break;
                    case "like": r.Memory.Remember(Who(rest), "favour", r.Night, Note(rest)); break;
                    case "deal": r.Memory.Remember(Who(rest), "deal", r.Night, Note(rest)); break;
                    case "cross": r.Memory.Remember(Who(rest), "dispute", r.Night, Note(rest)); break;
                    case "fears": r.Memory.Remember(Who(rest), "threat", r.Night, Note(rest)); break;
                    case "lied": r.Memory.Remember(Who(rest), "lie", r.Night, Note(rest)); break;
                    case "broke": r.Memory.Remember(Who(rest), "broken_promise", r.Night, Note(rest)); break;
                    case "respect": r.Name.Respect = Mathf.Clamp(r.Name.Respect + N(), -5, 10); break;
                    case "feared": r.Name.Fear = Mathf.Clamp(r.Name.Fear + N(), 0, 10); break;
                    case "liking": r.Name.Liking = Mathf.Clamp(r.Name.Liking + N(), -5, 10); break;
                    case "heat": r.Underworld.AddHeat(N()); break;
                    case "trust": r.Boss.Trust = Mathf.Clamp(r.Boss.Trust + (int)N(), 0, 100); break;
                    case "weight": r.Mercer.Gain(N()); break;
                    case "described": r.Intel.Description = Mathf.Clamp01(r.Intel.Description + N()); break;
                    case "boss": r.Boss.Hear(rest, r.Night); break;
                    case "warm": { var w = rest.Split(' '); r.Orgs.Warm(w[0], w[1], N()); break; }
                    case "watch": { var w = rest.Split(new[] { ' ' }, 2); Watch(r, w[0], w[1]); break; }
                    case "know": if (a.Know(rest)) left.Add("told " + rest); break;
                    case "news": a.News.Add(new Item { Key = rest, Night = r.Night, Paper = a.ending ? r.Night : r.Night + 1 }); if (a.News.Count > 40) a.News.RemoveAt(0); break;
                    case "rye": r.Bottles = Mathf.Clamp(r.Bottles + (int)N(), 0, Rackets.CarryLimit); break;
                    case "lead": Lead(r, (int)N()); break;
                    case "quest": { var w = rest.Split(' '); left.AddRange(r.Quests.Do(w[0], w[1], w.Length > 2 ? w[2] : "", r)); break; }   // U013
                    case "pass": case "sleep": case "heal": case "dress": case "drink": case "sound": case "notice": case "checks": left.Add(p); break;
                    default: throw new FormatException("effect " + p);
                }
            }
            return left;
            static string Who(string s) { int i = s.IndexOf(' '); return i < 0 ? s : s.Substring(0, i); }
            static string Note(string s) { int i = s.IndexOf(' '); return i < 0 ? null : s.Substring(i + 1); }
        }

        /// <summary>The police have something to write down about a place of the U011 stories.</summary>
        static void Watch(Rackets r, string place, string what)
        {
            var v = Script.PlaceNames.TryGetValue(place, out var n) ? n : (place, "");
            r.Intel.Observe(place, v.Item1, v.Item2, what, .8f, false, r.Night);
        }

        /// <summary>Somebody who finds things out: the streets Danny knows least about, as they are now.</summary>
        static void Lead(Rackets r, int how)
        {
            foreach (var z in r.Orgs.Zones.Where(z => z.Known < 2 || z.Believed != z.Holder).OrderBy(z => z.Known).Take(how)) r.Orgs.Learn(z, 2, r.Night);
        }

        // ------------------------------------------------------------------ the nights go by

        /// <summary>The city acts whether Danny is there or not: each line of it that is due, once (it changes what it waits for).</summary>
        public void EndNight(Rackets r)
        {
            ending = true;
            r.Quests.EndNight(r);   // U013: here, so that tonight's paper has it
            foreach (var (when, what) in Script.Nights)
                if (Holds(when, r, GameClock.StartMinute)) Do(what, r);
            ending = false;
            News.RemoveAll(n => r.Night - n.Night > 12);
        }

        bool ending;

        /// <summary>What this evening's paper has from it, once: what Danny does himself is in the next one.</summary>
        public IEnumerable<Script.Story> Printed(int night) =>
            News.Where(n => n.Paper == night && Script.Papers.ContainsKey(n.Key)).Select(n => Script.Papers[n.Key]).OrderByDescending(p => p.Weight);

        /// <summary>What the bars have from it tonight, the weightiest first.</summary>
        public IEnumerable<Script.Story> Tonight(int night) =>
            News.Where(n => n.Night >= night - 1 && Script.Papers.ContainsKey(n.Key)).Select(n => Script.Papers[n.Key]).OrderByDescending(p => p.Weight);

        // ------------------------------------------------------------------ the script

        /// <summary>Data/affairs.txt, read once: people and what they say, stories, nights, newspaper lines.</summary>
        public static class Script
        {
            public class Choice { public string To, When, Text; public bool First; }
            public class Node { public string Id, When, Text, What = ""; public List<Choice> Choices = new(); public int Line; }
            public class Person { public string Id, Name, Shy; public bool Guest; public List<Node> Nodes = new(); }
            public class Step { public int At; public string Place, Objective, Known; }
            public class Sheet { public string Id, Title, Giver; public List<Step> Steps = new(); }
            public class Story { public string Key, Head, Body, Said; public int Weight; }

            public static readonly Dictionary<string, Person> People = new();
            public static readonly Dictionary<string, Sheet> Sheets = new();
            public static readonly Dictionary<string, Story> Papers = new();
            public static readonly List<(string when, string what)> Nights = new();
            /// <summary>The places' names and quarters, from Venues.</summary>
            public static readonly Dictionary<string, (string, string)> PlaceNames = new();

            public static void Read(string text)
            {
                People.Clear(); Sheets.Clear(); Papers.Clear(); Nights.Clear();
                Person who = null;
                Node node = null;
                int n = 0;
                foreach (var raw in text.Split('\n'))
                {
                    n++;
                    string line = raw.Trim();
                    if (line.Length < 2 || line[0] == '#') continue;
                    string rest = line.Substring(1).Trim();
                    string[] Cut(int most) => rest.Split(new[] { '|' }, most).Select(x => x.Trim()).ToArray();
                    try
                    {
                        switch (line[0])
                        {
                            case '=':   // = id | name | what they say to a gun      (+id: somebody the game had already)
                            {
                                var c = Cut(3);
                                bool guest = c[0].StartsWith("+");
                                who = new Person { Id = c[0].TrimStart('+'), Guest = guest, Name = c.Length > 1 ? c[1] : "", Shy = c.Length > 2 ? c[2] : "" };
                                People[who.Id] = who;
                                if (!guest) Conversations.Names[who.Id] = who.Name;
                                break;
                            }
                            case '*':   // * step ?when | words
                            {
                                var c = Cut(2);
                                var (id, when) = Split(c[0]);
                                who.Nodes.Add(node = new Node { Id = id, When = when, Text = c[1], Line = n });
                                break;
                            }
                            case '+':   // + step ?when | Danny's answer     (+! always among the first)
                            {
                                bool first = rest.StartsWith("!");
                                if (first) rest = rest.Substring(1);
                                var c = Cut(2);
                                var (id, when) = Split(c[0]);
                                node.Choices.Add(new Choice { To = id, When = when, Text = c[1], First = first });
                                break;
                            }
                            case '!': node.What = node.What == "" ? rest : node.What + ";" + rest; break;
                            case '~':   // ~ story | title | who      ~ story=2 | place | what to do | what he knows
                            {
                                var c = Cut(4);
                                int at = c[0].IndexOf('=');
                                if (at < 0) Sheets[c[0]] = new Sheet { Id = c[0], Title = c[1], Giver = c[2] };
                                else Sheets[c[0].Substring(0, at)].Steps.Add(new Step { At = int.Parse(c[0].Substring(at + 1)), Place = c[1], Objective = c[2], Known = c.Length > 3 ? c[3] : "" });
                                break;
                            }
                            case '%': { var c = Cut(2); Nights.Add((c[0], c[1])); break; }
                            case '^': { var c = Cut(5); Papers[c[0]] = new Story { Key = c[0], Weight = int.Parse(c[1]), Head = c[2], Body = c[3], Said = c.Length > 4 ? c[4] : "" }; break; }
                            default: throw new FormatException("what is this");
                        }
                    }
                    catch (Exception e) { Debug.LogError($"affairs.txt line {n}: {e.Message}: {line}"); }
                }
            }

            static (string, string) Split(string s) { int q = s.IndexOf('?'); return q < 0 ? (s.Trim(), "") : (s.Substring(0, q).Trim(), s.Substring(q + 1).Trim()); }

            /// <summary>What is wrong with it: answers that lead nowhere, unknown places and papers (for the smoke run).</summary>
            public static List<string> Faults(Rackets r)
            {
                var bad = new List<string>();
                void Try(string where, Action a) { try { a(); } catch (Exception e) { bad.Add($"{where}: {e.Message}"); } }
                void Says(string where, string what)
                {
                    foreach (var p in what.Split(';').Select(x => x.Trim()))
                    {
                        if (p.StartsWith("know ") && !PlaceNames.ContainsKey(p.Substring(5).Trim())) bad.Add($"{where}: no place {p}");
                        if (p.StartsWith("news ") && !Papers.ContainsKey(p.Substring(5).Trim())) bad.Add($"{where}: no paper {p}");
                    }
                }
                foreach (var p in People.Values)
                    foreach (var node in p.Nodes)
                    {
                        string where = $"{p.Id}/{node.Id} ({node.Line})";
                        Try(where, () => Holds(node.When, r, 1200));
                        Says(where, node.What);
                        Try(where, () => Do(node.What, JsonCopy(r), p.Id));
                        if (node.Text.Length > 460) bad.Add($"{where}: {node.Text.Length} letters");
                        foreach (var c in node.Choices)
                        {
                            Try(where, () => Holds(c.When, r, 1200));
                            if (c.To != "bye" && !p.Nodes.Exists(x => x.Id == c.To)) bad.Add($"{where}: no step {c.To}");
                        }
                    }
                foreach (var (when, what) in Nights) { Try("night " + when, () => Holds(when, r, 1200)); Try("night " + what, () => Do(what, JsonCopy(r))); Says("night " + when, what); }
                foreach (var s in Sheets.Values) foreach (var step in s.Steps) if (step.Place != "" && !step.Place.StartsWith("@") && !PlaceNames.ContainsKey(step.Place)) bad.Add($"{s.Id}={step.At}: no place {step.Place}");
                return bad;
            }

            /// <summary>Something to try things on without touching the game.</summary>
            static Rackets JsonCopy(Rackets r) => Newtonsoft.Json.JsonConvert.DeserializeObject<Rackets>("{}");
        }
    }

    public partial class Conversations
    {
        /// <summary>Somebody who keeps more than one place is one person: "corrigan@morgue" is Corrigan.</summary>
        public static string Self(string who) { int at = who?.IndexOf('@') ?? -1; return at < 0 ? who : who.Substring(0, at); }

        /// <summary>How often Danny has asked what, so that what he has not asked comes first.</summary>
        readonly Dictionary<string, int> asked = new();

        static string Step(string step) => step.StartsWith("u11.") ? step.Substring(4) : step;

        /// <summary>U011: the people of the new places, and the new things the others have to say.</summary>
        Page AffairPage(string who, string step, TalkContext x)
        {
            if (!Affairs.Script.People.TryGetValue(who, out var p) || p.Guest && !step.StartsWith("u11.")) return null;
            step = Step(step);
            if (step == "hello" && x.GunOut)
            {
                var wary = Tell(who, string.IsNullOrEmpty(p.Shy) ? "\"Not with that in your hand.\"" : p.Shy, C("holster", "(Put it away.)"));
                wary.Choices.RemoveAll(c => c.Id == "bye");
                return wary;
            }
            bool away = step == "holster";
            if (away) { x.GunOut = false; step = "hello"; }
            float minute = x.Clock?.Minute ?? GameClock.StartMinute;
            bool Met(string id) => id == "@" ? !x.New : x.Friends.Contains(id) || id == who && !x.New;
            var node = p.Nodes.Find(n => n.Id == step && Affairs.Holds(n.When, r, minute, Met));
            if (node == null) return step == "hello" ? Tell(who, "Nothing to say, and time to say it in.") : AffairPage(who, "u11.hello", x);
            string key = who + "/" + step;
            asked[key] = (asked.TryGetValue(key, out int k) ? k : 0) + 1;
            // the answers that are open now, as the page stands, before anything it does
            var left = Affairs.Do(node.What, r, who);
            if (node.Text.StartsWith("THROW ")) node = Dice(node, int.Parse(node.Text.Substring(6)));
            var texts = node.Text.Split(new[] { " // " }, StringSplitOptions.None);
            var page = Tell(who, texts[(r.Night + asked[key] - 1) % texts.Length], Replies(p, node, step, minute, Met));
            page.Holster = away;
            if (left.Count > 0) page.Do("affair", string.Join(";", left));
            else if (node.What != "") page.Do("affair", "");
            foreach (var e in left) if (e.StartsWith("sleep ")) page.Sleep = e.Substring(6);
            return page;
        }

        int throws;

        /// <summary>Smiling Lou's table: seven or eleven wins, two, three or twelve loses, and any other number has to come again before a seven.</summary>
        Affairs.Script.Node Dice(Affairs.Script.Node node, int dollars)
        {
            var draw = new Draw(Draw.Hash("lou", r.Night, r.Money, throws++));
            int Roll() => draw.Range(1, 6) + draw.Range(1, 6);
            int first = Roll(), last = first;
            string how;
            bool won = first is 7 or 11, lost = first is 2 or 3 or 12;
            if (won) how = first == 7 ? "Seven, out of your hand, as if it had been waiting there." : "Eleven. Somebody behind you breathes out.";
            else if (lost) how = first == 2 ? "Two ones. They look up at you like eyes." : first == 3 ? "Three. It's over before you've straightened up." : "Boxcars. Twelve.";
            else
            {
                int n = 0;
                do { last = Roll(); n++; } while (last != 7 && last != first);
                won = last == first;
                how = $"{first}. You want it again before a seven. " + (won ? $"{(n == 1 ? "And there it is, the very next throw" : $"It takes {n} throws, and nobody talks")}: {first}." : $"{(n == 1 ? "The next throw" : $"{n} throws later")}: seven.");
            }
            int cents = dollars * 100;
            r.Money += won ? cents : -Mathf.Min(cents, r.Money);
            return new Affairs.Script.Node { Id = node.Id, Choices = node.Choices, Text = $"{how} {(won ? $"The man with the stick pushes {Rackets.Dollars(cents)} across to you as though it had always been yours." : $"The stick takes your {Rackets.Dollars(cents)} away with the others.")}" };
        }

        Choice[] Replies(Affairs.Script.Person p, Affairs.Script.Node node, string step, float minute, Func<string, bool> met)
        {
            bool Open(Affairs.Script.Choice c) => Affairs.Holds(c.When, r, minute, met) && (c.To == "bye" || p.Nodes.Exists(n => n.Id == c.To && Affairs.Holds(n.When, r, minute, met)));
            var own = node.Choices.Where(Open).ToList();
            // a page without answers of its own goes back to what else there is to say
            if (own.Count == 0 && step != "hello" && !p.Guest)
            {
                var hello = p.Nodes.Find(n => n.Id == "hello" && Affairs.Holds(n.When, r, minute, met));
                if (hello != null && node.Choices.Count == 0) own = hello.Choices.Where(c => c.To != step && Open(c)).ToList();
            }
            int Times(Affairs.Script.Choice c) => c.First ? -1 : asked.TryGetValue(p.Id + "/" + c.To, out int n) ? n : 0;
            return own.OrderBy(Times).Take(own.Exists(c => c.To == "bye") ? 4 : 3).Select(c => new Choice(c.To == "bye" || !p.Guest ? c.To : "u11." + c.To, c.Text)).ToArray();
        }

        /// <summary>What the people of the older places can be asked since U011, before their goodbye.</summary>
        void AffairChoices(string who, string step, Page p, TalkContext x)
        {
            if (step != "hello" || !Affairs.Script.People.TryGetValue(who, out var person) || !person.Guest || x.FirstMeeting || x.Interrupted) return;
            float minute = x.Clock?.Minute ?? GameClock.StartMinute;
            bool Met(string id) => id == "@" ? !x.New : x.Friends.Contains(id) || id == who && !x.New;
            var hello = person.Nodes.Find(n => n.Id == "hello" && Affairs.Holds(n.When, r, minute, Met));
            if (hello == null) return;
            foreach (var c in hello.Choices.Where(c => Affairs.Holds(c.When, r, minute, Met)).Take(1))
            {
                if (p.Choices.Count >= 4) p.Choices.RemoveAt(p.Choices.Count - 2);   // four answers is what the panel holds: the last small thing waits
                Insert(p, new Choice("u11." + c.To, c.Text), c.First);
            }
        }
    }
}
