using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U009: what Danny Mercer becomes. His weight in the city (apart from what people think of him, and from heat), how he
    /// stands with Rourke, the few people who work for him and what he has given them to do, and the chances that come his
    /// way. Nothing here ever makes him turn on Rourke: every step away from him is one Danny asks for himself, and a
    /// loyal man can have most of it.
    /// </summary>
    public class Mercer
    {
        public class Associate
        {
            public string Id = "", Name = "", Skill = "", Nature = "", Looks = "", Note = "";
            /// <summary>"away" not met; "known"; "with" him; "hurt", "jailed", "gone".</summary>
            public string State = "known";
            public float Loyalty = .5f, Bond, Ability = .6f, Heat;
            /// <summary>What he wants a night (cents), what he is owed, and what it took to take him on.</summary>
            public int Pay, Owed, Advance, Back = -1, Hired = -1, Jobs, Failed;
            public bool With => State == "with";
            public string Trade() => Skill switch { "wheels" => "a driver", "muscle" => "a strong arm", "eyes" => "a lookout", "books" => "a bookkeeper", _ => "a hand" };
        }

        /// <summary>Something an associate has been given to do.</summary>
        public class Duty
        {
            public int Id, Stake, Night;
            /// <summary>"deliver", "guard", "transport", "watch", "help", "manage".</summary>
            public string Kind = "", Who = "", Target = "", Name = "", Outcome = "", Words = "";
            public double Start, End;
            /// <summary>What is being moved: Danny's own crates, off the ground and out of cars until it is over.</summary>
            public List<int> Crates = new();
            public bool Standing => Kind is "guard" or "manage" or "help";
        }

        public class Report { public int Night, Cents; public string Who = "", Text = ""; public bool Read; }

        /// <summary>A chance in the harbor or the streets: good for a night or two, then gone.</summary>
        public class Lead
        {
            public int Id, Lot, Night, Until, Pay;
            public string Kind = "", From = "", Text = "", Target = "", Outcome = "";
            public bool Taken;
            public bool Open(int night) => Outcome == "" && night <= Until;
        }

        /// <summary>An authored harbor job: how far it has come, and how it came out.</summary>
        public class Work { public int Step, Night, Count; public string Way = "", Outcome = ""; public bool Done => Outcome != ""; }

        /// <summary>0..100: how much is decided with Danny in mind. Fades if he does nothing with it.</summary>
        public float Influence;
        /// <summary>"man" (works for Rourke), "lieutenant", "arranged" (his own things, with Rourke's blessing), "own".</summary>
        public string Standing = "man";
        public int Since = 1, LastAsked = -99, TributeMissed, PaidRourke;
        /// <summary>What Rourke gets of what Danny's own things bring in (percent), and Danny's bigger cut of Rourke's (percent).</summary>
        public int Tribute, Share;
        public List<Associate> People = new();
        public List<Duty> Duties = new();
        public List<Report> Reports = new();
        public List<Lead> Leads = new();
        public Dictionary<string, Work> Jobs = new();
        public int NextDuty = 1, NextLead = 1, Turned, Earned, Spent;
        /// <summary>Money the associates have brought back, until Danny sees one of them.</summary>
        public int Purse;
        /// <summary>U010: the last night somebody was thanked for bringing freight back.</summary>
        public int Returned = -99;

        public bool Started => People.Count > 0;
        public string Stage() => Influence < 18 ? "early" : Influence < 50 ? "middle" : "late";
        public string Weight() => Influence < 6 ? "nobody asks what you think" : Influence < 18 ? "a few people ask for you by name" : Influence < 35 ? "a man worth keeping on the right side of"
            : Influence < 50 ? "what you say on the docks mostly happens" : Influence < 75 ? "there are streets that wait to hear from you" : "nobody opens a crate on the waterfront without thinking of you";
        public string StandingWords() => Standing switch
        {
            "lieutenant" => "Rourke's lieutenant", "arranged" => "your own man, by arrangement with Rourke", "own" => "on your own, and Rourke knows it", _ => "Rourke's man"
        };
        public void Gain(float by) => Influence = Mathf.Clamp(Influence + by, 0, 100);
        public Associate Of(string id) => People.Find(p => p.Id == id);
        public Duty DutyOf(string id) => Duties.Find(d => d.Who == id && d.Outcome == "");
        public IEnumerable<Associate> Crew() => People.Where(p => p.State is "with" or "hurt" or "jailed");
        public Work Job(string id) { if (!Jobs.TryGetValue(id, out var w)) Jobs[id] = w = new Work(); return w; }
        /// <summary>How many he can keep at once: it comes with weight.</summary>
        public int Room() => Influence < 10 ? 1 : Influence < 30 ? 2 : Influence < 55 ? 4 : 5;

        public void Begin()
        {
            if (Started) return;
            void P(string id, string name, string skill, string nature, float loyalty, float ability, int pay, int advance, string looks) =>
                People.Add(new Associate { Id = id, Name = name, Skill = skill, Nature = nature, Loyalty = loyalty, Ability = ability, Pay = pay, Advance = advance, Looks = looks });
            P("u_teddy", "Teddy Marek", "wheels", "steady, tired of the docks, sends money home", .65f, .6f, 180, 600, "worker");
            P("u_jo", "Jo Tannen", "wheels", "knows every truck in the Yards and forgives nobody a late one", .5f, .8f, 260, 1200, "dispatcher");
            P("u_nils", "Nils Aune", "muscle", "says little; was a ship's bosun", .55f, .75f, 240, 1000, "worker");
            P("u_pinky", "Pinky Doyle", "eyes", "sees everything, says too much of it", .4f, .55f, 120, 400, "rival");
            P("u_ada", "Ada Finch", "books", "kept a bank's ledgers until there was no bank", .6f, .8f, 220, 1500, "clerk");
        }

        // --- people ------------------------------------------------------------------------------------------------------
        /// <summary>Why somebody will not come in with Danny yet; "" when they will.</summary>
        public string WontJoin(Associate a, Rackets r)
        {
            if (a.With) return "with you";
            if (a.State is "hurt" or "jailed") return a.State;
            if (r.Night < a.Back) return "gone";   // let go or walked out: not the same week
            if (Crew().Count() >= Room()) return "room";
            float need = a.Id switch { "u_teddy" => 2, "u_pinky" => 3, "u_nils" => 8, "u_jo" => 12, _ => 16 };
            if (Influence + a.Bond * 10 < need) return "weight";
            if (r.Name.Fear >= 5 && r.Name.Liking < 0 && a.Nature.Contains("steady")) return "afraid";
            if (r.Money < a.Advance) return "money";
            return "";
        }

        public bool Hire(Associate a, Rackets r)
        {
            if (WontJoin(a, r) != "") return false;
            r.Money -= a.Advance; Spent += a.Advance;
            if (a.Hired < 0) Gain(2);   // people talk about it the first time
            a.State = "with"; a.Hired = r.Night; a.Bond = Mathf.Min(1, a.Bond + .15f); a.Loyalty = Mathf.Max(a.Loyalty, .45f); a.Owed = 0;
            return true;
        }

        public void LetGo(Associate a, Rackets r)
        {
            Drop(a.Id, "let go", r);
            a.State = "known"; a.Back = r.Night + 2; a.Owed = 0; a.Loyalty = Mathf.Max(.2f, a.Loyalty - .15f);
        }

        /// <summary>Whoever it is stops what they were doing: places are without them, and what they were moving is back where it was.</summary>
        void Drop(string who, string why, Rackets r)
        {
            foreach (var d in Duties.Where(d => d.Who == who && d.Outcome == "").ToList()) { Recall(d, r); d.Outcome = why; }
        }

        public int PayUp(Associate a, Rackets r)
        {
            int due = Mathf.Min(a.Owed, r.Money);
            r.Money -= due; a.Owed -= due; Spent += due;
            if (a.Owed == 0 && due > 0) a.Loyalty = Mathf.Min(1, a.Loyalty + .05f);
            return due;
        }

        /// <summary>What the people Danny meets hand over: the takings they brought in.</summary>
        public int Collect(Rackets r) { int c = Purse; Purse = 0; r.Money += c; return c; }

        // --- what they are given to do --------------------------------------------------------------------------------------
        public Duty Give(Associate a, string kind, string target, string name, double now, float minutes, int night, int stake = 0)
        {
            if (!a.With || DutyOf(a.Id) != null) return null;
            var d = new Duty { Id = NextDuty++, Who = a.Id, Kind = kind, Target = target, Name = name, Start = now, End = now + minutes, Stake = stake, Night = night };
            Duties.Add(d);
            return d;
        }

        /// <summary>Called back from a standing job (a guard, a place to run): no harm done.</summary>
        public void Recall(Duty d, Rackets r)
        {
            if (d == null || d.Outcome != "") return;
            d.Outcome = "called back";
            foreach (var f in r.Orgs.Fronts) { if (f.Manager == d.Who) f.Manager = ""; if (f.Guard == d.Who) f.Guard = ""; }
            GiveBack(d, r);
        }

        static void GiveBack(Duty d, Rackets r) { foreach (var c in r.Harbor.Crates.Where(c => c.State == "with" && d.Crates.Contains(c.Id))) c.State = "ground"; }

        /// <summary>How likely a job is to come off: the person, the place, the police, and whose street it is.</summary>
        public float Odds(Duty d, Rackets r)
        {
            var a = Of(d.Who);
            if (a == null) return 0;
            float fit = (d.Kind, a.Skill) switch
            {
                ("deliver" or "transport", "wheels") => .25f, ("guard", "muscle") => .25f, ("watch", "eyes") => .3f, ("manage", "books") => .3f, ("help", "muscle") => .2f,
                ("watch", "muscle") => -.1f, ("guard", "books") => -.3f, ("deliver" or "transport", "books") => -.15f, _ => 0
            };
            var f = r.Orgs.Business(d.Target); var z = f != null ? r.Orgs.Area(f.Zone) : r.Orgs.Area(d.Target);
            float street = z == null || z.Holder is "" ? 0 : z.Holder == Organizations.Danny ? .12f : r.Orgs.Feels(Organizations.Danny, z.Holder) * .2f - (r.Orgs.Fighting(z.Holder, Organizations.Danny) ? .2f : 0);
            float law = -.1f * Mathf.Clamp(r.Intel.Pressure(f?.Place ?? "zone/" + d.Target), 0, 3) - .08f * a.Heat;
            float goods = d.Crates.Count == 0 ? 0 : -.1f * d.Crates.Select(id => r.Harbor.Crates.Find(c => c.Id == id)).Where(c => c != null).Select(c => r.Harbor.Cargo(c.Lot)?.Hot ?? 0).DefaultIfEmpty(0).Max();
            return Mathf.Clamp(.35f + a.Ability * .4f + a.Loyalty * .15f + fit + street + law + goods - .03f * a.Owed / Mathf.Max(1, a.Pay), .08f, .96f);
        }

        /// <summary>The clock's part: errands that are due come back one way or another. Returns the new reports.</summary>
        public List<Report> Advance(Rackets r, double now)
        {
            List<Report> news = null;
            foreach (var d in Duties.Where(d => d.Outcome == "" && !d.Standing && now >= d.End).ToList()) (news ??= new()).Add(Resolve(d, r, now));
            if (Duties.Count > 30) Duties.RemoveAll(d => d.Outcome != "" && d.Night < r.Night - 2);
            return news;
        }

        Report Resolve(Duty d, Rackets r, double now)
        {
            var a = Of(d.Who); int night = r.Night;
            float odds = Odds(d, r), roll = Draw.Hash("duty", d.Id, d.Who, d.Night) % 1000 / 1000f;
            a.Jobs++;
            string text; int cents = 0;
            if (roll < odds)
            {
                d.Outcome = "done"; a.Bond = Mathf.Min(1, a.Bond + .05f); a.Ability = Mathf.Min(1, a.Ability + .01f); Gain(.6f);
                switch (d.Kind)
                {
                    case "deliver":
                        foreach (int id in d.Crates)
                            if (r.Harbor.Crates.Find(c => c.Id == id && c.State == "with") is { } c) { cents += r.Harbor.Price(c, .5f); r.Harbor.Lose(c); }
                        Purse += cents; Earned += cents;
                        text = $"{d.Crates.Count} {(d.Crates.Count == 1 ? "crate" : "crates")} to {d.Name}, and {Rackets.Dollars(cents)} for them. No trouble.";
                        break;
                    case "transport":
                        foreach (var c in r.Harbor.Crates.Where(c => c.State == "with" && d.Crates.Contains(c.Id))) { c.State = "stored"; c.Car = d.Target; }
                        text = $"It's under cover at {d.Name}. Nobody followed. Ask there when you want it.";
                        break;
                    default:
                        text = Seen(d, r, night);
                        break;
                }
            }
            else
            {
                a.Failed++; a.Loyalty = Mathf.Max(0, a.Loyalty - .04f);
                float bad = (roll - odds) / Mathf.Max(.01f, 1 - odds);
                float police = r.Intel.Pressure(r.Orgs.Business(d.Target)?.Place ?? "") + a.Heat;
                if (bad < .4f && d.Kind != "deliver" || bad < .25f)
                {
                    // late, not lost: tried again by itself, once
                    if (d.Words != "late") { d.Words = "late"; d.End = now + 60; a.Jobs--; a.Failed--; return Note(night, a, $"Held up. {(d.Kind == "watch" ? "Nothing to see yet" : "There were police on the corner")}; it'll take another hour.", 0); }
                    d.Outcome = "given up"; GiveBack(d, r);
                    text = "It couldn't be done tonight. Everything's back where it was.";
                }
                else if (bad < .6f) { d.Outcome = "hurt"; a.State = "hurt"; a.Back = night + 2; GiveBack(d, r); text = "Got hurt. A cracked rib and a lot of questions. Two nights, maybe three."; }
                else if (bad < .8f || police > 1.2f)
                {
                    d.Outcome = "jailed"; a.State = "jailed"; a.Back = night + 3; a.Heat = Mathf.Min(3, a.Heat + 1);
                    Seize(d, r);
                    float talk = 1 - a.Loyalty;
                    if (talk > .5f) r.Intel.Observe(r.Orgs.Business(d.Target)?.Place ?? Harbor.Office, r.Orgs.Business(d.Target)?.Name ?? "the docks", "yards", $"{a.Name}, under questions, named Mercer", .8f, true, night);
                    text = talk > .5f ? "Picked up with the goods. The word is there was some talking done." : "Picked up with the goods. Hasn't said a word.";
                }
                else if (a.Loyalty < .35f) { d.Outcome = "left"; a.State = "gone"; a.Back = night + 6; Seize(d, r); text = "Gone, and whatever was being carried gone too."; }
                else { d.Outcome = "lost"; Seize(d, r); text = "Somebody was waiting. The goods are gone."; if (r.Orgs.Get("wrobel") is { } w) w.Cash += 800; }
            }
            return Note(night, a, text, cents);
        }

        static void Seize(Duty d, Rackets r) { foreach (var c in r.Harbor.Crates.Where(c => c.State == "with" && d.Crates.Contains(c.Id)).ToList()) r.Harbor.Lose(c); }

        Report Note(int night, Associate a, string text, int cents)
        {
            var rep = new Report { Night = night, Who = a.Id, Text = text, Cents = cents };
            Reports.Add(rep);
            if (Reports.Count > 24) Reports.RemoveAt(0);
            return rep;
        }

        /// <summary>What a watcher saw: how a street or a place really stands.</summary>
        string Seen(Duty d, Rackets r, int night)
        {
            var f = r.Orgs.Business(d.Target); var z = f != null ? r.Orgs.Area(f.Zone) : r.Orgs.Area(d.Target);
            if (z == null) return "Nothing worth the shoe leather.";
            r.Orgs.Learn(z, 2, night);
            var s = $"{Organizations.Capital(z.Name)}: {(z.Holder == "" ? "nobody's" : r.Orgs.NameOf(z.Holder) + "'s")}{(z.Rival != "" ? $", and {r.Orgs.NameOf(z.Rival)} wants it" : "")}.";
            var op = r.Intel.Tonight.Find(o => r.Orgs.Fronts.Any(x => x.Zone == z.Id && x.Place == o.Place));
            if (op != null) { op.Known = true; s += $" There's a policeman interested in {op.Name}."; }
            return s;
        }

        // --- Rourke ---------------------------------------------------------------------------------------------------------
        /// <summary>What Rourke says to being asked for something. "" is yes; otherwise why not.</summary>
        public string Asks(string what, Rackets r)
        {
            if (r.Boss.Ban) return "ban";
            if (r.Night - LastAsked < 2) return "again";
            switch (what)
            {
                case "lieutenant": return r.Boss.Trust < 65 ? "trust" : Influence < 15 ? "weight" : r.Boss.Arrears > 0 ? "arrears" : "";
                case "share": return Standing != "lieutenant" ? "standing" : r.Boss.Trust < 75 ? "trust" : "";
                case "arranged": return Influence < 22 ? "weight" : r.Boss.Trust < 50 ? "trust" : "";
                case "own": return Influence < 35 ? "weight" : "";
            }
            return "no";
        }

        public void Become(string what, Rackets r)
        {
            LastAsked = r.Night; Since = r.Night;
            switch (what)
            {
                case "lieutenant": Standing = "lieutenant"; Share = 5; Tribute = 0; Gain(6); r.Orgs.Warm(Organizations.Danny, "rourke", .3f); break;
                case "share": Share = 10; Gain(2); break;
                case "arranged": Standing = "arranged"; Share = 0; Tribute = 20; Gain(6); r.Orgs.Agree(Organizations.Danny, "rourke", "arrangement", 100000, "a fifth of what is yours, and no surprises"); break;
                // a break with Rourke ends the arrangement and the goodwill, never the story: he still talks business, coldly
                case "own":
                    Standing = "own"; Share = 0; Tribute = 0; Gain(8);
                    r.Boss.Quits(); r.Held = 0; r.PromiseDue = -1;
                    r.Orgs.Deals.RemoveAll(d => d.A == Organizations.Danny && d.B == "rourke");
                    r.Orgs.Warm(Organizations.Danny, "rourke", -.8f); r.Orgs.Warm(Organizations.Danny, "wrobel", .15f);
                    r.Boss.Trust = Mathf.Max(25, r.Boss.Trust - 25);
                    break;
                case "man": r.Boss.Settled = true; Standing = "man"; Tribute = 0; Share = 0; r.Orgs.Warm(Organizations.Danny, "rourke", .4f); r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + 5); Gain(-4); break;
            }
            r.Orgs.Tell(what switch { "lieutenant" => "Rourke has put Danny Mercer next to him", "arranged" => "Mercer has things of his own now, and Rourke allows it", "own" => "Mercer doesn't work for Rourke any more",
                "man" => "Mercer went back to Rourke", _ => "Mercer gets a bigger cut" }, r.Night, true, "", "rourke");
        }

        // --- the night's accounts ---------------------------------------------------------------------------------------------
        public class Account { public int Takings, Protection, Wages, Tribute, Net; }
        /// <summary>What a night brings in and costs as things stand (for the page in the journal).</summary>
        public Account Books(Rackets r)
        {
            var a = new Account();
            foreach (var f in r.Orgs.Mine().Where(f => f.Open(r.Night))) a.Takings += Mathf.Max(0, Mathf.RoundToInt(f.Income * f.Condition * (f.Manager != "" ? 1.15f : .8f)) - f.Cost);
            foreach (var f in r.Orgs.Fronts.Where(f => f.Pays == Organizations.Danny && f.Open(r.Night))) a.Protection += f.Rate;
            foreach (var p in People.Where(p => p.With)) a.Wages += p.Pay;
            a.Tribute = (a.Takings + a.Protection) * Tribute / 100;
            a.Net = a.Takings + a.Protection - a.Wages - a.Tribute;
            return a;
        }

        public void EndNight(Rackets r, int night)
        {
            if (night <= Turned) return;
            Turned = night;
            int gross = 0;
            foreach (var f in r.Orgs.Mine().ToList())
            {
                var m = Of(f.Manager); if (m is not { With: true }) { f.Manager = ""; m = null; }
                var g = Of(f.Guard); if (g is not { With: true }) { f.Guard = ""; g = null; }
                // trouble finds a place with nobody in it more often: a thief, a rival, the law
                int roll = Draw.Hash("trouble", f.Id, night) % 100;
                var z = r.Orgs.Area(f.Zone);
                float risk = 7 + (z?.Rival != "" && z?.Rival != Organizations.Danny ? 10 : 0) + (f.Illicit ? 5 : 0) - (g != null ? 9 : 0) - (m != null ? 3 : 0);
                if (f.Open(night) && roll < risk)
                {
                    if (roll % 2 == 0 || g == null)
                    {
                        string who = z?.Rival is { Length: > 0 } v && v != Organizations.Danny ? r.Orgs.NameOf(v) + "'s men" : "Somebody";
                        f.Condition = Mathf.Max(.3f, f.Condition - .25f); f.Till /= 2;
                        r.Orgs.Tell($"{who} broke up {f.Name} and went through the till", night, true, f.Zone);
                        Reports.Add(new Report { Night = night, Who = f.Manager, Text = $"{f.Name}: {(who == "Somebody" ? "somebody" : who)} came in after closing. It'll want fixing." });
                        r.Intel.Observe(f.Place, f.Name, f.District, "a break-in, and an owner who did not report it", .2f, false, night);
                    }
                    else { g.Bond = Mathf.Min(1, g.Bond + .05f); Reports.Add(new Report { Night = night, Who = g.Id, Text = $"Two men tried the back of {f.Name}. They won't again." }); }
                }
                int net = f.Open(night) ? Mathf.Max(0, Mathf.RoundToInt(f.Income * f.Condition * (m != null ? 1.15f : .8f)) - f.Cost) : 0;
                f.Condition = Mathf.Min(1, f.Condition + (m != null ? .1f : .04f));
                gross += net;
                // a manager brings it in; otherwise it waits in the till, and no till is bottomless
                if (m != null) Purse += net; else f.Till = Mathf.Min(f.Till + net, Mathf.Max(0, f.Income - f.Cost) * 3);
                Earned += net;
                // repeated traffic at a garage or a store is noticed, a little
                if (f.Kind is "garage" or "storage" && Draw.Hash("seen", f.Id, night) % 4 == 0) r.Intel.Observe(f.Place, f.Name, f.District, "trucks at odd hours", .25f, false, night);
                if (z != null) r.Orgs.Press(z, Organizations.Danny, .05f, night, $"{f.Name} is Mercer's, and the street goes with it");
                Gain(.5f);
            }
            foreach (var f in r.Orgs.Fronts.Where(f => f.Pays == Organizations.Danny && f.Open(night))) gross += f.Rate;   // a shut place pays nobody
            if (Tribute > 0 && gross > 0)
            {
                int due = gross * Tribute / 100, from = Mathf.Min(due, Purse); Purse -= from;
                int rest = Mathf.Min(due - from, r.Money); r.Money -= rest; PaidRourke += from + rest;
                if (from + rest < due) { TributeMissed++; r.Boss.Trust = Mathf.Max(0, r.Boss.Trust - 3); } else r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + 1);
                if (r.Orgs.Get("rourke") is { } boss) boss.Cash += from + rest;
            }
            foreach (var d in Duties.Where(d => d.Kind == "help" && d.Outcome == "").ToList()) { d.Outcome = "done"; if (Of(d.Who) is { } h) { h.Bond = Mathf.Min(1, h.Bond + .08f); h.Jobs++; } }
            foreach (var a in People)
            {
                a.Heat = Mathf.Max(0, a.Heat - .15f);
                if (a.State is "hurt" or "jailed" && night >= a.Back) { a.State = "with"; Reports.Add(new Report { Night = night, Who = a.Id, Text = "Back on my feet, and looking for something to do." }); }
                if (!a.With) continue;
                a.Owed += a.Pay;
                int paid = Mathf.Min(a.Owed, Purse); Purse -= paid; a.Owed -= paid; Spent += paid;
                if (a.Owed >= a.Pay * 3) a.Loyalty -= .1f; else if (a.Owed == 0) a.Loyalty = Mathf.Min(1, a.Loyalty + .015f);
                if (a.Loyalty < .15f)
                {
                    Drop(a.Id, "left", r); a.State = "gone"; a.Back = night + 5; a.Owed = 0;
                    Reports.Add(new Report { Night = night, Who = a.Id, Text = $"{a.Name} has gone. The pay was always tomorrow." });
                }
            }
            while (Reports.Count > 24) Reports.RemoveAt(0);
            if (!r.Orgs.Mine().Any()) Influence = Mathf.Max(0, Influence - .25f);
            NewLeads(r, night + 1);
        }

        /// <summary>What there is to hear of in a night: from what is really lying in the sheds and on the streets.</summary>
        public void NewLeads(Rackets r, int night)
        {
            foreach (var l in Leads.Where(l => l.Outcome == "" && night > l.Until)) l.Outcome = l.Taken ? "missed" : "passed";
            if (Leads.Count > 20) Leads.RemoveAll(l => l.Outcome != "" && l.Night < night - 3);
            if (Leads.Count(l => l.Open(night)) >= 3 || Leads.Any(l => l.Night == night)) return;
            var lots = r.Harbor.Lots.Where(l => !l.Export && l.OnShip + l.OnDock + l.InStore >= 4 && l.Kind is not ("coal" or "timber" or "grain") && l.Owner != "solberg" && Leads.All(o => o.Lot != l.Id))
                .OrderBy(l => Draw.Hash("lead", l.Id, night)).Take(2).ToList();
            foreach (var l in lots)
            {
                bool truck = l.By == "truck" && Draw.Hash("way", l.Id) % 2 == 0;
                Leads.Add(new Lead { Id = NextLead++, Kind = truck ? "truck" : "shed", Lot = l.Id, Night = night, Until = night + 1, From = truck ? "u_jo" : "u_moe",
                    Text = truck ? $"{Organizations.Capital(l.Name)}, going out by truck to {l.Dest}." : $"{Organizations.Capital(l.Name)}, {l.Where()}." });
            }
            if (Draw.Hash("watchman", night) % 3 == 0)
                Leads.Add(new Lead { Id = NextLead++, Kind = "stand", Night = night, Until = night, Pay = 500, From = "u_brody", Target = "northdock", Text = "The night gang wants somebody standing about who isn't a policeman." });
        }

        /// <summary>After a load: nobody on two jobs, no job without a man, no place run by somebody who has gone.</summary>
        public int Mend(Rackets r)
        {
            int put = 0;
            foreach (var g in Duties.Where(d => d.Outcome == "").GroupBy(d => d.Who).ToList())
                foreach (var d in g.Skip(Of(g.Key) is { With: true } ? 1 : 0).ToList()) { Recall(d, r); put++; }
            foreach (var d in Duties.Where(d => d.Outcome == "" && d.Kind is "guard" or "manage").ToList())
                if (d.Outcome == "" && (r.Orgs.Business(d.Target) is not { } f || f.Boss != Organizations.Danny && f.Pays != Organizations.Danny)) { Recall(d, r); put++; }
            foreach (var f in r.Orgs.Fronts)
            {
                if (f.Manager != "" && DutyOf(f.Manager) is not { Kind: "manage" }) { f.Manager = ""; put++; }
                if (f.Guard != "" && DutyOf(f.Guard) is not { Kind: "guard" }) { f.Guard = ""; put++; }
            }
            foreach (var c in r.Harbor.Crates.Where(c => c.State == "with" && !Duties.Any(d => d.Outcome == "" && d.Crates.Contains(c.Id)))) { c.State = "ground"; put++; }
            return put;
        }
    }
}
