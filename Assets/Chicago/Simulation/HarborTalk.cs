using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U009: the harbor's people, and the talk that business is done in: who has cargo to move, who pays whom, who works for
    /// Danny, and how he stands with the men at the top. Steps begin with "u9_"; everybody new is called "u_...".
    /// </summary>
    public partial class Conversations
    {
        Harbor Docks => r.Harbor;
        Organizations Orgs => r.Orgs;
        Mercer Mine => r.Mercer;
        const string Me = Organizations.Danny;
        double Clocked(TalkContext x) => Works.Now(r.Night, x.Clock?.Minute ?? GameClock.StartMinute);

        Page HarborPage(string who, string step, TalkContext x)
        {
            if (!who.StartsWith("u_") && !step.StartsWith("u9_")) return null;
            if (!Orgs.Started) Orgs.Begin(r.Night);
            if (!Mine.Started) Mine.Begin();
            if (!Docks.Started) Docks.Begin(Clocked(x));
            Mine.Job("seen").Count++;
            var p = Business(who, step, x) ?? who switch
            {
                "u_brody" => Brody(step), "u_lorenz" => Lorenz(step, x), "u_lyle" => Lyle(step), "u_beck" => Beck(step, x), "u_ruzicka" => Ruzicka(step), "u_oakes" => Oakes(step),
                "u_moe" => Moe(step), "u_ingrid" => Ingrid(step), "u_hegarty" => Hegarty(step), "u_hanna" => Hanna(step), "u_keeler" => KeelerTalk(step), "u_polk" => Polk(step),
                "u_teddy" or "u_jo" or "u_nils" or "u_pinky" or "u_ada" => Hand(who, step, x), "u_lean" => Lean(step), "u_post" => Post(step), "u_clerk" => Clerk(step), "u_board" => Board(x), "u_timebook" => TimeBook(), "u_manifest" => ManifestPage(),
                _ => null
            };
            if (p != null && step == "hello") HarborChoices(who, step, p, x);
            return p;
        }

        /// <summary>What U009 adds to anybody's first page.</summary>
        void HarborChoices(string who, string step, Page p, TalkContext x)
        {
            if (step is not ("hello" or "business") || !Orgs.Started) return;
            if (Buys(who) > 0 && x.Near.Count > 0) Insert(p, C("u9_sell", x.Near.Count == 1 ? $"I've a crate here. {Organizations.Capital(x.Near[0].Name)}." : $"I've {x.Near.Count} crates to move."));
            if (who is "u_lyle" or "u_beck" or "u_brody" or "u_oakes" && x.Near.Any(c => c.Hot)) Insert(p, C("u9_return", "This came out of one of your sheds. I'm bringing it back."));
            if (who is "rourke") Insert(p, C("u9_rise", "About how things stand between us."));
            if (who is "kaz" or "u_ingrid" or "u_hegarty") Insert(p, C("u9_terms", "You and me. How do we stand?"));
            if (Orgs.Kept(who) is { } f && who is not ("kaz" or "u_ingrid" or "augie" or "leon")) Insert(p, C("u9_biz", f.Boss == Me ? "How's business?" : $"About {f.Name}."));
        }

        static float Buys(string who) => who switch { "u_moe" => .4f, "kaz" => .5f, "u_ingrid" => .55f, "rourke" => .42f, "stosh" => .35f, "u_keeler" => .3f, _ => 0 };

        // --- cargo, businesses, and the men at the top ----------------------------------------------------------------------
        Page Business(string who, string step, TalkContext x)
        {
            switch (step)
            {
                case "u9_sell": return Sell(who, x, false);
                case "u9_sell_all": return Sell(who, x, true);
                case "u9_return":
                {
                    var back = x.Near.Where(c => c.Hot).ToList();
                    if (back.Count == 0) return Tell(who, "\"Bringing what back?\"");
                    int value = back.Sum(c => c.Value), reward = Mathf.RoundToInt(value * .12f / 5) * 5;
                    foreach (var c in back) Docks.Return(c);
                    // honesty is paid for once a night: nobody makes a living carrying crates out and in again
                    bool again = Mine.Returned == r.Night && !(Mine.Job("stray") is { Step: > 0, Done: false } lost && back.Any(c => c.Name == lost.Way));
                    if (again) return Tell(who, "The count goes back in the book. \"That's twice in one night. I'm starting to wonder who's taking them out.\"").Do("cargo");
                    Mine.Returned = r.Night;
                    r.Money += reward; r.Name.Did("kindness", true, r.Night);
                    if (Mine.Job("stray") is { Step: > 0, Done: false } stray && back.Any(c => c.Name == stray.Way)) { stray.Count += back.Count; if (stray.Count >= 2) { stray.Outcome = "returned"; r.Money += 1200; reward += 1200; Mine.Gain(3); Orgs.Business("union_transit").Warmth += .6f; } }
                    Orgs.Tell("Somebody brought freight back to the sheds. Nobody can remember that happening", r.Night, true);
                    return Tell(who, who == "u_beck" ? $"Beck counts them twice and writes a receipt. \"I won't ask where you found {(back.Count == 1 ? "it" : "them")}. I'll write down that you did.\" He adds {D(reward)} from a tin box."
                        : $"\"Well, I'll be damned.\" The count goes back in the book. \"There's {D(reward)} in it for honesty. It isn't often I get to pay that.\"").Do("cargo");
                }
                case "u9_rise": return Rise(x);
                case "u9_rise_lieutenant": case "u9_rise_share": case "u9_rise_arranged": case "u9_rise_own": case "u9_rise_man": case "u9_rise_sure": return RiseAsk(step[8..]);
                case "u9_terms": return Terms(who);
                case "u9_truce": case "u9_stand": case "u9_tribute": case "u9_buyout": case "u9_work_for": return TermsAsk(who, step);
                case "u9_biz": return Biz(who);
            }
            if (step.StartsWith("u9_b_") && Orgs.Kept(who) is { } f) return BizDo(who, f, step[5..]);
            return null;
        }

        Page Sell(string who, TalkContext x, bool sure)
        {
            float share = Buys(who);
            if (share <= 0 || x.Near.Count == 0) return Tell(who, "\"Sell me what? I see a man with his hands empty.\"");
            if (who == "u_ingrid" && Orgs.Feels(Me, "solberg") < -.4f || who == "kaz" && Orgs.Feels(Me, "wrobel") < -.5f) return Tell(who, "\"From you? No.\"");
            int own = x.Near.Count(c => c.Owner == (who == "u_ingrid" ? "solberg" : "-"));
            if (own > 0) { Orgs.Warm(Me, "solberg", -.25f); return Tell(who, "She looks at the chalk mark, then at you, for rather a long time. \"That is already mine, Mr. Mercer. Put it back where it was. I will pretend this was a joke.\""); }
            int total = x.Near.Sum(c => Docks.Price(c, share));
            float hot = x.Near.Max(c => Docks.Cargo(c.Lot)?.Hot ?? 0);
            if (!sure)
                return Tell(who, $"\"{x.Near.Count} {(x.Near.Count == 1 ? "crate" : "crates")}. {Organizations.Capital(x.Near[0].Name)}{(x.Near.Select(c => c.Name).Distinct().Count() > 1 ? ", and the rest" : "")}. {D(total)} for the lot.\"" +
                    (hot > .4f ? " \"It'd be more if the whole precinct wasn't looking for it.\"" : ""), C("u9_sell_all", $"{D(total)}. Take it."), C("hello", "I'll keep it for now."));
            bool valuable = x.Near.Any(c => c.Valuable); int n = x.Near.Count;
            foreach (var c in x.Near.ToList())
            {
                if (Mine.Job("furs") is { Step: > 0, Done: false } w && c.Valuable) { w.Count++; w.Way = who; if (w.Count >= 3) { w.Outcome = "sold"; Mine.Gain(5); } }
                if (Mine.Job("stray") is { Step: > 0, Done: false } s && c.Name == s.Way && ++s.Count >= 2) { s.Outcome = "kept"; Orgs.Business("union_transit").Warmth -= .2f; }
                foreach (var l in Mine.Leads.Where(l => l.Lot == c.Lot && l.Outcome == "")) l.Outcome = "done";
                Docks.Lose(c);
            }
            x.Near.Clear();
            r.Money += total; Mine.Earned += total; Mine.Gain(valuable ? 1.5f : .5f);
            r.Name.Did(valuable ? "hard_burglary" : "fence", true, r.Night);
            string org = who switch { "kaz" or "stosh" => "wrobel", "u_ingrid" => "solberg", "rourke" => "rourke", _ => "" };
            if (org != "") Orgs.Warm(Me, org, .05f);
            if (who == "rourke") r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + Mathf.Min(3, n));
            return Tell(who, who switch
            {
                "u_ingrid" => $"She writes a figure in a small black book, tears nothing out, and counts {D(total)} onto the blotter. \"A pleasure. The men will see to the crates.\"",
                "rourke" => $"\"Off the docks.\" Rourke peels off {D(total)}. \"You're getting about, Dimes. I like to be told before, next time.\"",
                "kaz" => $"\"Now that's what I'm talking about!\" {D(total)}, in small bills. \"You find any more lying around, you think of me first.\"",
                _ => $"The bills are counted out twice: {D(total)}. The crates are gone before you've put the money away."
            }).Do("cargo");
        }

        // --- a business and its keeper -------------------------------------------------------------------------------------------
        Page Biz(string who)
        {
            var f = Orgs.Kept(who); if (f == null) return null;
            var z = Orgs.Area(f.Zone); Orgs.Learn(z, 1, r.Night);
            if (f.Boss == Me)
            {
                var p = Tell(who, $"\"{(f.Open(r.Night) ? f.Condition > .8f ? "It's holding up." : "It's open. It's been better." : "It's shut, is how it is.")} {(f.Till > 0 ? $"There's {D(f.Till)} put by for you." : "Nothing in the till for you yet.")}\" " +
                    (f.Manager != "" ? $"{Names[f.Manager]} is running the books. " : "") + (f.Guard != "" ? $"{Names[f.Guard]} is on the door." : ""));
                if (f.Till > 0) Insert(p, C("u9_b_till", $"(Take the {D(f.Till)}.)"));
                if (f.Condition < .8f) Insert(p, C("u9_b_mend", $"Get the place put right. ({D(Mend(f))})"));
                foreach (var a in Mine.People.Where(a => a.With && Mine.DutyOf(a.Id) == null))
                {
                    if (f.Manager == "") Insert(p, C("u9_b_m_" + a.Id, $"{a.Name} will run it from now on."));
                    if (f.Guard == "" && a.Skill != "books") Insert(p, C("u9_b_g_" + a.Id, $"{a.Name} will keep an eye on the door."));
                }
                int kept = Put(f).Count();
                if (kept > 0) Insert(p, C("u9_b_fetch", kept == 1 ? "I want the crate that was put away here." : $"I want the {kept} crates that were put away here."));
                if (f.Manager != "" || f.Guard != "") Insert(p, C("u9_b_free", "I need my people elsewhere."));
                return p;
            }
            string state = f.Boss != "" ? $"\"You'd want to talk to {Orgs.NameOf(f.Boss)} about that.\"" : f.Pays == Me ? $"\"{D(f.Rate)} a night, like we said.\" {(f.Till > 0 ? $"{D(f.Till)} in an envelope." : "Nothing yet tonight.")}"
                : f.Pays != "" ? $"\"We pay {Orgs.NameOf(f.Pays)}. {D(f.Rate)} a night. {(f.Resent > .3f ? "I'm about sick of it" : "It's quiet, so I pay")}.\"" : "\"It's a living. I don't pay anybody, if that's the question. Is that the question?\"";
            var q = Tell(who, state);
            if (f.Boss != "") return q;
            if (f.Pays == Me) { if (f.Till > 0) Insert(q, C("u9_b_till", "(Take the envelope.)")); if (f.Rate > 60) Insert(q, C("u9_b_less", "Make it less. Times are hard.")); Insert(q, C("u9_b_stop", "You don't have to pay me any more.")); }
            else { Insert(q, C("u9_b_ask", $"You could do with somebody looking out for you. {D(Organizations.Fair(f))} a night.")); Insert(q, C("u9_b_lean", "Things break. It'd be a shame. (Lean on them)")); Insert(q, C("u9_b_help", "Anybody giving you trouble?")); }
            if (f.Price > 0) Insert(q, C("u9_b_buy", $"What would it take to buy in? (about {D(Price(f))})"));
            return q;
        }

        /// <summary>Crates an associate put away at a place of Danny's (those from before U010 carry no place: any of his has them).</summary>
        IEnumerable<Harbor.Crate> Put(Organizations.Front f) => Docks.Crates.Where(c => c.State == "stored" && (c.Car == f.Id || Orgs.Business(c.Car)?.Boss != Me));

        static int Mend(Organizations.Front f) => Mathf.RoundToInt((1 - f.Condition) * 2500 / 50) * 50;
        int Price(Organizations.Front f) => Mathf.RoundToInt(f.Price * Mathf.Clamp(1.1f - f.Warmth * .25f - (1 - f.Condition) * .4f - r.Name.Respect * .01f, .55f, 1.2f) / 100) * 100;

        Page BizDo(string who, Organizations.Front f, string what)
        {
            var job = Mine.Job("polk");
            if (what == "till")
            {
                if (f.Boss != Me && f.Pays != Me || f.Till <= 0) return Biz(who);
                int c = f.Till; f.Till = 0; r.Money += c; if (f.Pays == Me) Mine.Earned += c;
                return Tell(who, $"{D(c)}, in an envelope that has been used before.", C("u9_biz", "About the place."));
            }
            if (f.Boss == Me)
            {
                if (what == "mend") { int c = Mend(f); if (r.Money < c) return Tell(who, "\"With what? You're short, and so am I.\""); r.Money -= c; Mine.Spent += c; f.Condition = 1; f.Shut = Mathf.Min(f.Shut, r.Night); f.Warmth += .1f; return Tell(who, "\"I'll have the glazier here by noon. Thanks, Dimes.\""); }
                if (what == "fetch")
                {
                    int i = 0;
                    foreach (var c in Put(f).ToList()) { c.State = "ground"; c.Room = ""; c.Car = ""; c.X = f.X - 30 + i % 4 * 28; c.Y = f.Y + i / 4 * 26; i++; }
                    return i == 0 ? Biz(who) : Tell(who, "\"Out on the pavement by the door. I never saw them, and I'd like them gone.\"").Do("cargo");
                }
                if (what == "free") { foreach (var d in new[] { f.Manager, f.Guard }.Where(a => a != "").Select(a => Mine.DutyOf(a)).ToList()) Mine.Recall(d, r); return Tell(who, "\"I'll manage. I did before.\""); }
                if (what.Length > 2 && what[1] == '_' && Mine.Of(what[2..]) is { } a)
                {
                    bool run = what[0] == 'm';
                    if (Mine.Give(a, run ? "manage" : "guard", f.Id, f.Name, 0, 0, r.Night) == null) return Tell(who, $"\"{a.Name} is busy with something else of yours.\"");
                    if (run) f.Manager = a.Id; else f.Guard = a.Id;
                    return Tell(who, run ? $"\"{a.Name}. All right. They can have the stool by the till.\" What comes in will come to you from now on." : $"\"Good. I'll sleep.\" {a.Name} takes the chair by the door.");
                }
                return null;
            }
            switch (what)
            {
                case "help":
                    Orgs.Learn(Orgs.Area(f.Zone), 1, r.Night); if (f.Helped != r.Night) { f.Helped = r.Night; f.Warmth = Mathf.Min(1, f.Warmth + .1f); }
                    var z = Orgs.Area(f.Zone);
                    return Tell(who, z.Rival != "" ? $"\"{Orgs.NameOf(z.Rival)}'s boys. They come in, they don't buy anything, they look at the ceiling. {(z.Holder != "" ? $"And {Orgs.NameOf(z.Holder)} says it's being seen to" : "And there's nobody to tell")}.\""
                        : "\"No more than anybody. It's decent of you to ask.\" You get the feeling it was remembered.", C("u9_biz", "About the place."));
                case "less": f.Rate = Mathf.Max(50, f.Rate / 2 / 10 * 10); f.Resent = Mathf.Max(0, f.Resent - .4f); f.Warmth = Mathf.Min(1, f.Warmth + .2f); r.Name.Did("kindness", true, r.Night); return Tell(who, $"\"{D(f.Rate)}?\" It takes a moment. \"That's the first time anybody's ever done that.\"");
                case "stop": Orgs.Protect(f, "", 0, r.Night); f.Refused = r.Night; f.Warmth = Mathf.Min(1, f.Warmth + .4f); r.Name.Did("kindness", true, r.Night); return Tell(who, "\"You're a strange sort of racketeer, Mr. Mercer.\"");
                case "ask": case "lean":
                {
                    bool lean = what == "lean";
                    if (f.Pays != "" && f.Pays == "rourke" && Mine.Standing is "man" or "lieutenant") return Tell(who, "\"I already pay your boss. You want me to pay you for what, the walk?\"");
                    var say = Orgs.Protection(f, lean, r.Name.Respect, r.Name.Fear, r.Night);
                    if (lean) { r.Name.Did("extortion", true, r.Night); f.Resent = Mathf.Min(1, f.Resent + .35f); f.Warmth = Mathf.Max(-1, f.Warmth - .4f); }
                    if (say == "yes")
                    {
                        int rate = Mathf.Max(50, lean ? Mathf.RoundToInt(Organizations.Fair(f) * 1.4f / 10) * 10 : Organizations.Fair(f));
                        Orgs.Protect(f, Me, rate, r.Night); Mine.Gain(lean ? 2 : 3); Orgs.Press(Orgs.Area(f.Zone), Me, lean ? .2f : .28f, r.Night, $"{f.Name} took Mercer's word over anybody's");
                        return Tell(who, lean ? $"A long look at the door, and nobody comes through it. \"{D(rate)}. A night. All right.\" You could light a cigarette off the silence." : $"\"{D(rate)} a night, and when I call, somebody comes? All right. I'll hold you to the second part.\"");
                    }
                    if (say == "police") r.Intel.Observe(f.Place, f.Name, f.District, $"{f.KeeperName} says Mercer came in asking for money", .8f, true, r.Night);
                    return Tell(who, say switch
                    {
                        "haggle" => "\"Not at that price, and not yet. Show me you can keep somebody off this street, then come back.\"",
                        "police" => "\"Get out of my place.\" The telephone is already off its hook when you reach the door.",
                        "asked" => "\"You asked me that. It hasn't got any better with keeping.\"",
                        _ => f.Pays != "" ? $"\"I pay {Orgs.NameOf(f.Pays)}. One's enough. Sort it out between yourselves.\"" : "\"No. Nothing personal. If I start, I'll never be done.\""
                    }, C("u9_biz", "About the place."));
                }
                case "buy":
                    int price = Price(f);
                    if (Mine.Influence < 6 && f.Warmth < .3f) return Tell(who, "\"Buy in? I don't know you from Adam. Do something down here first, so I've heard of you.\"");
                    return Tell(who, $"\"{D(price)}, and you're in for the lot: I keep the keys, you keep the wolf off. {(f.Pays != "" ? $"You'd be telling {Orgs.NameOf(f.Pays)} yourself" : "Nobody else has a claim on it")}.\"",
                        C("u9_b_pay", $"Done. (Pay {D(price)})"), C("u9_b_half", $"Half now, and I look after you for nothing. ({D(price / 2)})"), C("u9_biz", "Let me think."));
                case "pay": case "half":
                {
                    int c = what == "half" ? Price(f) / 2 : Price(f);
                    if (what == "half" && f.Warmth < .25f && r.Name.Respect < 3) return Tell(who, "\"Half. From a man I hardly know. No, thank you.\" It might be different if you'd done something for the place.", C("u9_b_pay", $"The whole of it, then. ({D(Price(f))})"));
                    if (r.Money < c) return Tell(who, $"\"That's {D(r.Money)}. It's a nice thought.\"");
                    r.Money -= c; Mine.Spent += c; f.Warmth = Mathf.Min(1, f.Warmth + .2f);
                    Orgs.Take(f, Me, r.Night, what == "half" ? "Mercer bought in, half money and half promises" : "Mercer bought in, fair and square");
                    Mine.Gain(8); job.Outcome = f.Id; job.Night = r.Night;
                    return Tell(who, $"You shake on it. {f.Name} is yours: what it makes, what it costs, and whatever comes looking for it.").Do("saved");
                }
            }
            return null;
        }

        // --- Rourke ------------------------------------------------------------------------------------------------------------------
        Page Rise(TalkContext x)
        {
            var m = Mine;
            string how = m.Standing switch
            {
                "lieutenant" => "\"You're the man next to me, Dimes. That's how it stands. Sit down, you're making the room untidy.\"",
                "arranged" => $"\"You've your things and I've mine, and a fifth of yours is mine too. {(m.TributeMissed > 0 ? "When it comes." : "It comes on time. I notice that.")}\"",
                "own" => "\"You went your own way. I didn't have your legs broken for it, and don't think nobody offered.\" He moves his glass an inch. \"There's still business. There's always business.\"",
                _ => r.Boss.Trust >= 65 ? "\"You do what you say, and you don't say much. That's how it stands. You want something, so ask.\"" : "\"You work for me. Some nights I'm even glad of it.\""
            };
            var p = P("rourke", "");
            p.Text = how; p.Told = true;
            if (m.Standing == "man") Insert(p, C("u9_rise_lieutenant", "Let me carry more of it. I want to be the man you send."));
            if (m.Standing == "lieutenant" && m.Share < 10) Insert(p, C("u9_rise_share", "I bring in more than I did. I want a bigger cut."));
            if (m.Standing is "man" or "lieutenant") Insert(p, C("u9_rise_arranged", "I'd like something of my own on the docks. With your blessing, and your end of it."));
            if (m.Standing != "own") Insert(p, C("u9_rise_own", "I'm thinking of working for myself."));
            else Insert(p, C("u9_rise_man", "I was better off with you. If the door's open."));
            if (m.Standing == "arranged") Insert(p, C("u9_rise_man", "Take it all back under you. I'd sooner work for you."));
            return p;
        }

        Page RiseAsk(string what)
        {
            if (what == "own")
            {
                var why = Mine.Asks("own", r);
                if (why == "weight") return Tell("rourke", "\"With what? You've a flat, a hat and a nickname.\" He isn't angry. That's the worst of it. \"Come back when there's something to leave with.\"");
                if (why != "") return Tell("rourke", "\"Not tonight.\" He's stopped listening.");
                return Tell("rourke", "Rourke says nothing for as long as it takes a cigarette to burn down. \"There's two ways out of that door, Dimes. One, you come to an arrangement. Two, you just go. I won't come after you. But I won't come when you call, either.\"",
                    C("u9_rise_sure", "I'm going. No hard feelings."), C("u9_rise_arranged", "An arrangement, then."), C("bye", "Forget I said it."));
            }
            if (what == "sure") { Mine.Become("own", r); return Tell("rourke", "\"There's always feelings.\" He holds out his hand anyway. \"Mind the step.\" The room has heard every word."); }
            if (what == "man") { Mine.Become("man", r); return Tell("rourke", "\"The door was never locked.\" He pushes a chair out with his foot. \"What's yours you can keep. What you owe me is to be where I can find you.\""); }
            var no = Mine.Asks(what, r);
            if (no == "")
            {
                Mine.Become(what, r);
                return Tell("rourke", what switch
                {
                    "lieutenant" => "\"All right.\" He says it as if it had been settled for a week. \"You speak for me on the docks and up Marlowe. A twentieth of what you bring in is yours on top. And Dimes: men will be nice to you now. Don't enjoy it.\"",
                    "share" => "\"A tenth.\" He doesn't look up. \"You'd have had it last month if you'd asked. Remember that about me.\"",
                    _ => "\"Something of your own.\" He thinks it over, and lets you watch him do it. \"A fifth comes here. You don't touch what's mine, and I hear about trouble from you and not from the papers. Then you've my blessing, for whatever that buys.\""
                });
            }
            return Tell("rourke", no switch
            {
                "trust" => "\"I'd want to be surer of you.\" He means it kindly. \"Settle on time. Don't be clever with the count. Then ask me again.\"",
                "weight" => "\"Who'd listen to you? I'm asking. Go and get a name down there, and then it's worth something to both of us.\"",
                "arrears" => "\"You owe me money, Dimes. Men who owe me money don't speak for me.\"",
                "again" => "\"You asked me something the other night. One thing at a time.\"",
                "ban" => "\"You've a nerve. Pay what you owe.\"",
                _ => "\"No.\""
            });
        }

        // --- the other leaders -------------------------------------------------------------------------------------------------------------
        static string OrgOf(string who) => who switch { "kaz" => "wrobel", "u_ingrid" => "solberg", "u_hegarty" => "hegarty", "rourke" => "rourke", _ => "" };

        Page Terms(string who)
        {
            string id = OrgOf(who); var o = Orgs.Get(id);
            string rel = Orgs.Relation(Me, id, r.Night);
            foreach (var z in Orgs.Zones.Where(z => z.Holder == id)) Orgs.Learn(z, Mathf.Max(1, z.Known), r.Night);
            var p = Tell(who, (rel switch
            {
                "an agreement" => $"\"We've an understanding. {Organizations.Capital(Orgs.Between(Me, id, r.Night).Words)}. I'm keeping my side.\"",
                "open conflict" => "\"You've come here? Now?\" Somebody behind you shuts the door, softly.",
                "cooperative" => who == "kaz" ? "\"You and me? Like that.\" He crosses two fingers. \"I wish I had three of you.\"" : "\"Well, I should say. Better than most, these days.\"",
                "suspicious" => who == "kaz" ? "\"I hear things about you. I'd like to hear different things.\"" : "\"Carefully, Mr. Mercer. Let us say carefully.\"",
                "hostile" => "\"We don't. Say what you came for, and then be somewhere else.\"",
                _ => "\"I've nothing against you. I've nothing for you, either. Yet.\""
            }) + (Orgs.Fight is { Outcome: "" } q && (q.A == id || q.B == id) ? $" There is {Orgs.Area(q.Zone).Name} to think of, too: {Orgs.NameOf(q.A)} wants it, and {Orgs.NameOf(q.B)} has it." : ""));
            if (Orgs.Fight is { Outcome: "", Side: "" } f && (f.A == id || f.B == id)) { f.Known = true; Insert(p, C("u9_stand", $"I'll stand with you over {Orgs.Area(f.Zone).Name}.")); }
            if (rel is "suspicious" or "hostile" or "open conflict" or "neutral" && Orgs.Between(Me, id, r.Night) == null) Insert(p, C("u9_truce", $"Let's leave each other alone for a while. ({D(Truce(o))})"));
            if (id == "hegarty" && Orgs.Area("northdock").Holder == "hegarty" && Orgs.Feels(Me, id) > -.2f) Insert(p, C("u9_buyout", "You're tired, Con. Let me look after the north docks for you. ($60)"));
            if (id == "wrobel" && Mine.Standing is "arranged" or "own" && rel != "hostile") Insert(p, C("u9_tribute", "The south end's mine, the market's yours. Let's write it down."));
            return p;
        }

        int Truce(Organizations.Org o) => Mathf.RoundToInt((800 + 2500 * Mathf.Max(0, -Orgs.Feels(Me, o.Id))) / 100) * 100;

        Page TermsAsk(string who, string step)
        {
            string id = OrgOf(who); var o = Orgs.Get(id); if (o == null) return null;
            switch (step)
            {
                case "u9_truce":
                {
                    int c = Truce(o);
                    if (Orgs.Between(Me, id, r.Night) != null) return Tell(who, "\"We have that already.\"");
                    if (r.Money < c) return Tell(who, "\"Peace costs money. So does the other thing. You seem to have neither.\"");
                    if (Orgs.Feels(Me, id) < -.8f && o.Nerve > .6f && r.Name.Respect < 4) return Tell(who, "\"No. Maybe when you've bled a little.\"");
                    r.Money -= c; Mine.Spent += c; o.Cash += c; Orgs.Agree(Me, id, "truce", r.Night + 5, "each to his own streets for five nights"); Mine.Gain(1.5f);
                    return Tell(who, "\"Five nights.\" You shake on it. It is a good handshake. They always are.");
                }
                case "u9_stand":
                {
                    if (Orgs.Fight is not { Outcome: "", Side: "" } f) return Tell(who, "\"That's over. You're late.\"");
                    string other = f.A == id ? f.B : f.A;
                    f.Side = id; Orgs.Warm(Me, id, .3f); Orgs.Warm(Me, other, -.35f); Mine.Gain(2);
                    Orgs.Press(Orgs.Area(f.Zone), id, .12f, r.Night, "Mercer put his name to it");
                    return Tell(who, $"\"I'll remember that.\" So will {Orgs.NameOf(other)}.");
                }
                case "u9_buyout":
                {
                    if (r.Money < 6000) return Tell(who, "\"Sixty dollars, you said. I may be old but I can count to sixty.\"");
                    if (Mine.Influence < 14) return Tell(who, "\"Look after them with what, son? There's a dozen men on that dock could throw you off it. Get to know them first.\"");
                    r.Money -= 6000; Mine.Spent += 6000; o.Cash += 6000;
                    Orgs.Turn(Orgs.Area("northdock"), Me, r.Night, "Con Hegarty shook hands on it and went home early"); Orgs.Agree(Me, "hegarty", "sale", r.Night + 30, "the old crew keeps its corner of the canteen"); Mine.Gain(8);
                    if (Orgs.Fight is { Outcome: "" } q && q.Zone == "northdock") { q.Outcome = Me; Orgs.LastQuarrel = r.Night; }
                    return Tell(who, "He looks at the money for a while. \"My father ran that dock with a hook and a bad temper.\" He puts it away without counting. \"The boys stay on. That's the price. The sixty's for the sentiment.\"");
                }
                case "u9_tribute":
                    if (Orgs.Feels(Me, id) < -.3f && r.Name.Respect < 4) return Tell(who, "\"Write it down! Listen to him.\" He isn't laughing much. \"Show me you can hold it first.\"");
                    Orgs.Agree(Me, id, "border", r.Night + 12, "Foundry Street and south is yours, the market is theirs");
                    Press(Orgs.Area("foundry"), "wrobel"); Press(Orgs.Area("northdock"), "wrobel"); Mine.Gain(3);
                    return Tell(who, "\"Foundry Street. Fine. I never liked the smell.\" Kaz spits in his palm, because somebody told him once that's how it's done.");
            }
            return null;
        }
        static void Press(Organizations.Zone z, string rival) { if (z != null && z.Rival == rival) { z.Rival = ""; z.Push = 0; } }

        // --- the harbor's own ------------------------------------------------------------------------------------------------------------------
        Page Brody(string step)
        {
            var lean = Mine.Job("lean");
            switch (step)
            {
                case "u_ships": return Tell("u_brody", Docks.Ships.Where(s => s.Stage == "alongside").Select(s => s.Name).DefaultIfEmpty(null).First() is { } n
                    ? $"\"That's the {n}. My gang's had {(Docks.Now != null ? "one eye on the tug all shift" : "her hatches off since she tied up")}. Two men on the hook, four on the hand trucks, and one who thinks he's in charge of it. That's me.\"" : "\"Nothing in. You can hear the gulls think.\"");
                case "u_pay": return Tell("u_brody", "\"Fifty cents an hour when there's a ship, and nothing when there isn't. The company calls that a job. Anna Ruzicka calls it something else. Ask her, she's good at it.\"");
                case "u_lean":
                    if (lean.Step == 0) { lean.Step = 1; lean.Night = r.Night; }
                    return Tell("u_brody", "\"Two fellows off Market Street. Good coats. They stand by Union Transit from eight o'clock and tell my men there's a collection now. Con used to keep that sort off. Con's asleep by nine.\" He looks at his hands. \"I've kids. I can't do it. But if somebody did, the gang would know who.\"").Do("case");
                case "u_lean_done": lean.Way = "paid"; r.Money += 800; Orgs.Press(Orgs.Area("northdock"), Me, .3f, r.Night, "the night gang says Mercer stood up for them"); Orgs.Business("union_transit").Warmth += .3f; Mine.Gain(3);
                    return Tell("u_brody", $"\"The boys passed a hat.\" {D(800)}, most of it in quarters. \"You need a thing looked away from down here, you ask for my shift.\"");
                case "u_stand": { var l = Mine.Leads.Find(l => l.Kind == "stand" && l.Open(r.Night)); if (l != null) { l.Outcome = "done"; r.Money += l.Pay; Mine.Gain(1); Orgs.Press(Orgs.Area("northdock"), Me, .1f, r.Night, "Mercer's been seen walking the dock"); }
                    return Tell("u_brody", "You walk up and down with your hands in your pockets for an hour. Two men in a Ford look at you, and drive on. Brody counts out five dollars. \"Easiest money on the river.\"").Do("hour"); }
            }
            if (step != "hello") return null;
            var p = Tell("u_brody", Docks.Dispute > .8f ? "\"Don't ask me how it's going. Half of them want to walk off and the other half want to walk off first.\"" : "\"Mind the sling. And mind the man under it, he's slower than you are.\"", C("u_ships", "What's she carrying?"), C("u_pay", "How's the work?"));
            if (lean.Step == 0) Insert(p, C("u_lean", "Your men look like somebody's been at them."));
            if (lean.Done && lean.Way != "paid" && lean.Outcome != "lost") Insert(p, C("u_lean_done", "Those two won't be back."));
            if (Mine.Leads.Any(l => l.Kind == "stand" && l.Open(r.Night))) Insert(p, C("u_stand", "I hear you want somebody standing about tonight."));
            return p;
        }

        Page Lorenz(string step, TalkContext x)
        {
            switch (step)
            {
                case "u_due":
                {
                    var next = Docks.Ships.Where(s => s.Stage is "away" or "waiting").OrderBy(s => s.Due).First();
                    var l = Docks.Lots.Where(l => l.Ship == next.Id && !l.Export).OrderByDescending(l => l.Value).FirstOrDefault();
                    return Tell("u_lorenz", $"She runs a pencil down a list. \"The {next.Name}, {next.Master switch { "" => "towed", _ => next.Master }}, {Docks.Board(next, Clocked(x))}. {Organizations.Capital(next.Line)}. {(l != null ? Organizations.Capital(l.Illicit ? "salt herring" : l.Name) + ", mostly" : "In ballast")}. If you're meeting somebody, wear boots.\"");
                }
                case "u_bonded":
                    if (r.Name.Liking < -1 || r.Name.Fear > 5) return Tell("u_lorenz", "\"I couldn't say, Mr. Mercer. I really couldn't.\" She has moved the list to her side of the desk.");
                    if (Docks.Prize() is { } prize) { prize.Known = true; Found(); return Tell("u_lorenz", $"\"Anything worth insuring goes to Inspector Beck's cage. Just now that's {prize.Name}, for {prize.Owner}. {Organizations.Capital(prize.Where())}.\" She stops. \"You're from the insurers, of course.\""); }
                    return Tell("u_lorenz", "\"Nothing in bond worth the paper, this week.\"");
                case "u_herself": return Tell("u_lorenz", "\"My father was a master on the Lakes. I got the voice and no beard, so I got the desk. I know where every hull on Lake Michigan is tonight. Ask me where my umbrella is.\"");
            }
            return step != "hello" ? null : Tell("u_lorenz", "\"Great Lakes shipping, good evening. If it floats, it's on that board. If it isn't on that board, it has sunk or it's late, and I'm told to say late.\"", C("u_due", "What's coming in?"), C("u_bonded", "Where does the good stuff go?"), C("u_herself", "You run this place?"));
        }

        /// <summary>Danny knows which lot is worth the trouble, and where it lies.</summary>
        void Found() { var w = Mine.Job("furs"); if (w.Step == 1) w.Step = 2; }

        Page Lyle(string step)
        {
            var stray = Mine.Job("stray"); var pay = Mine.Job("dispute");
            switch (step)
            {
                case "u_stray":
                    if (stray.Step == 0) { stray.Step = 1; stray.Night = r.Night; stray.Way = "radio sets"; }
                    return Tell("u_lyle", "\"Three cases of radio sets. Signed for on the dock, never seen again. It comes out of my pay, if you can believe that.\" He lowers his voice. \"The watchman saw a Ford go up Foundry Street with its lights out. Ask Otto Polk, his garage looks onto everything. I'd be generous. I'd be pathetically generous.\"").Do("stray");
                case "u_pay":
                    if (pay.Step is 1) pay.Step = 2;
                    return Tell("u_lyle", "\"The company gives me a figure. I give it to the men. They give me a look.\" He rubs his eyes. \"I could find two cents an hour. Not five. And I'd need the night gang to stop helping themselves. Nobody will say that to Miss Ruzicka but you.\"", C("u_terms", "Suppose I brought the two of you an offer."));
                case "u_terms":
                    if (pay.Step < 2 || pay.Done) return Tell("u_lyle", "\"There isn't anything to offer on.\"");
                    return Tell("u_lyle", "\"I'm listening. God knows I'm listening.\"", C("u_terms_two", "Two cents, and Anna answers for the pilfering."), C("u_terms_book", pay.Way == "book" ? "I've read your time book. The overtime you never paid, and three cents." : "There's something in your time book you'd rather not show me."), C("u_terms_press", "Five cents, or the sheds have a run of bad luck. (Lean on him)"));
                case "u_terms_two": return Settle(.15f, "settled", "\"Two cents, and she answers for it.\" He writes it down before it can change. \"You should have been a judge.\" Down the quay somebody is already telling somebody.", 4, .3f);
                case "u_terms_book":
                    if (pay.Way != "book") return Tell("u_lyle", "\"There's nothing in that book but hours.\" He puts his hand flat on it all the same.");
                    return Settle(0, "fair", "He goes a bad color. \"That was the company's idea. All right. Back pay and three cents. I'll say the insurers made me.\" It is the first time you've seen him sit up straight.", 6, .1f);
                case "u_terms_press": r.Name.Did("extortion", true, r.Night); return Settle(.45f, "forced", "\"Five. Five! I'll sign it. Just leave the sheds alone.\" He won't last the year, and neither will five cents.", 3, -.5f);
            }
            if (step != "hello") return null;
            var p = Tell("u_lyle", "\"Union Transit, we move everything and we've lost very little of it. Are you a customer? You don't look like a customer.\"", C("u_pay", "There's talk of a strike."));
            if (stray.Step == 0) Insert(p, C("u_stray", "Lost anything lately?"));
            if (pay.Step == 2 && !pay.Done) Insert(p, C("u_terms", "About the men's pay. I've an offer."), true);
            return p;
        }

        Page Settle(float dispute, string outcome, string words, float gain, float warmth)
        {
            var pay = Mine.Job("dispute");
            if (pay.Done) return Tell("u_lyle", "\"It's signed, Mr. Mercer. Please let it stay signed.\"");
            pay.Outcome = outcome; pay.Night = r.Night; Docks.Dispute = dispute; Mine.Gain(gain); r.Name.Respect = Mathf.Min(10, r.Name.Respect + .8f);
            if (outcome != "forced") r.Name.Liking = Mathf.Min(10, r.Name.Liking + 1);
            Orgs.Business("union_transit").Warmth += warmth; Orgs.Press(Orgs.Area("northdock"), Me, .18f, r.Night, "the men and the company both took Mercer's word");
            r.Money += 1500; Orgs.Tell("There will be no strike at the Yards: the men and Union Transit have come to terms", r.Night, true, "northdock");
            return Tell("u_lyle", words + $" There is an envelope, too: {D(1500)}, marked SUNDRIES.");
        }

        Page Beck(string step, TalkContext x)
        {
            switch (step)
            {
                case "u_cage": return Tell("u_beck", "\"Bonded goods. Duty unpaid, seals unbroken, my name on every line. The cage is locked at all hours, and there's a man on it at night with a shotgun and no conversation.\"");
                case "u_bribe": return Tell("u_beck", "He waits until you have finished the sentence. \"I'm going to take that as a joke, because it's late. I was nineteen years in the Treasury, Mr. Mercer, and I've been offered a house.\"");
                case "u_tip":
                {
                    var w = Mine.Job("furs"); if (w.Step > 0 && !w.Done) { w.Outcome = "told"; Mine.Gain(2); }
                    r.Money += 1800; r.Name.Liking = Mathf.Min(10, r.Name.Liking + .6f); Docks.GuardedUntil = r.Night + 4; Orgs.Warm(Me, "solberg", -.05f);
                    return Tell("u_beck", $"\"Moe Tillery. Thank you. I'd wondered who was doing his reading for him.\" He writes it down, then opens a drawer. \"The government pays for that sort of thing. {D(1800)}. Sign here. You can sign any name you like.\" The guard on the cage will be doubled.");
                }
            }
            if (step != "hello") return null;
            var p = Tell("u_beck", Docks.Prize() is { Hot: > .3f } ? "\"I've goods missing from a locked cage, and half the waterfront being helpful. What can I do for you?\"" : "\"Customs. If it came over the water I want to see it, and if it didn't I want to know why it's wet.\"", C("u_cage", "What do you keep in there?"), C("u_bribe", "A man in your position must hear offers."));
            if (Mine.Job("furs") is { Step: > 0, Done: false }) Insert(p, C("u_tip", "Somebody's planning to rob your cage. I could tell you who."));
            return p;
        }

        Page Ruzicka(string step)
        {
            var pay = Mine.Job("dispute");
            switch (step)
            {
                case "u_pay":
                    if (pay.Step == 0) { pay.Step = 1; pay.Night = r.Night; }
                    return Tell("u_ruzicka", "\"Five cents more an hour, and the overtime they forgot. They did forget it: there's a time book in Lyle's office with every hour in it, and nobody's allowed to read it.\" She drinks her coffee as if it had insulted her. \"I don't want a strike. Strikes are how widows happen. But I can count, and so can the men.\"", C("u_side", "What would you settle for?"));
                case "u_side": return Tell("u_ruzicka", "\"Three, and what's owed. I'd take two if it came with an apology, which it won't. If you're going to talk to Lyle, talk to him like he's a person. He folds if you shout and then he goes back on it.\"");
                case "u_local": return Tell("u_ruzicka", "\"Local 9. My husband was on the hook fourteen years before it was on him. I keep the book now. Some of the men said a woman couldn't. They've stopped saying it.\"");
            }
            return step != "hello" ? null : Tell("u_ruzicka", pay.Done ? pay.Outcome == "forced" ? "\"You got us five cents with a threat. They'll take it back the same way. But I suppose thank you.\"" : "\"You did that decently. I won't forget it, and I'll tell people not to.\"" : "\"If you're selling something, the men have no money. If you're from the company, neither have you, I'm told.\"",
                pay.Done ? new[] { C("u_local", "How's the Local?") } : new[] { C("u_pay", "I hear there might be a strike."), C("u_local", "You speak for them?") });
        }

        Page Oakes(string step)
        {
            if (step == "u_night") return Tell("u_oakes", "\"Drunks, ropes and rats. Two weeks ago a horse. The sheds have their own watch; I walk past, so that somebody has.\" He shifts his belt. \"The yard behind the fence is for them that works here, and the sheds are locked to everybody. You'd be surprised how many gentlemen can't read.\"");
            if (step == "u_word") return Tell("u_oakes", r.Intel.Places.Values.Where(p => p.District == "yards" && p.Suspicion > .5f).OrderByDescending(p => p.Suspicion).FirstOrDefault() is { } p ? $"\"Between us? The precinct keeps asking about {p.Name}. I keep saying I never saw a thing, which is true, because I look at the water.\"" : "\"Quiet. I don't say it out loud, as a rule.\"");
            return step != "hello" ? null : Tell("u_oakes", "\"Evening. You're all right on the road and the quay. Past the chains it's company ground.\"", C("u_night", "Much happen down here?"), C("u_word", "What are the detectives after?"));
        }

        Page Moe(string step)
        {
            var w = Mine.Job("furs"); var prize = Docks.Prize();
            switch (step)
            {
                case "u_job":
                    if (w.Step == 0) { w.Step = 1; w.Night = r.Night; }
                    return Tell("u_moe", prize != null ? "\"There's a lot in off the boats somebody's going to be very sorry to lose. I know it's valuable, because the insurers sent a man with a briefcase. I don't know what it is or where they've put it. The shipping office does. So does the list on Beck's desk.\" He smiles at his soup. \"Three crates. I don't care which three.\""
                        : "\"The good stuff comes on the Harlan and the Marquette Star. Find out from the shipping office what's due, and where it's stored. Three crates would do it. I can wait. I've a chair.\"").Do("case");
                case "u_how": return Tell("u_moe", "\"The cage has a night man, but he's only a man. He walks round at the hours and sits down at the halves. The yard door's on a bolt. Or you wait till it goes out on a truck, and then it's a Ford and a fellow who wants to see his wife. Bring a car. You can't run with a crate.\"");
                case "u_leads":
                {
                    var l = Mine.Leads.Find(l => l.Open(r.Night) && l.Kind is "shed"); if (l == null) return Tell("u_moe", "\"Nothing. It's all coal and honest work.\"");
                    l.Taken = true; if (Docks.Cargo(l.Lot) is { } lot) lot.Known = true;
                    return Tell("u_moe", $"\"{l.Text} It won't be there past tomorrow.\" He doesn't write things down, and he'd rather you didn't.").Do("case");
                }
            }
            if (step != "hello") return null;
            var p = Tell("u_moe", w.Outcome == "told" ? "\"You've a short memory for who your friends are.\" He turns his chair round. It takes him some time." : "\"Sit down, sit down. Moe Tillery. I sell things that fall off ships. It's a wonder anything floats.\"");
            if (w.Outcome == "told") return p;
            if (!w.Done) Insert(p, C("u_job", w.Step == 0 ? "Anything falling tonight?" : "Tell me again about that lot."));
            if (w.Step > 0) Insert(p, C("u_how", "How would a man get at it?"));
            if (Mine.Leads.Any(l => l.Open(r.Night) && l.Kind == "shed")) Insert(p, C("u_leads", "Heard of anything lying about?"));
            return p;
        }

        Page Ingrid(string step)
        {
            var ice = Mine.Job("ice");
            if (step == "u_house") return Tell("u_ingrid", "\"My husband had ships. Then he had debts, then he had a heart. I kept the ships. People are very willing to tell a widow things.\" She squares a sheet of paper with the desk. \"We import herring.\"");
            if (step == "u_herring") { Orgs.Learn(Orgs.Area("solberg"), 2, r.Night); return Tell("u_ingrid", "\"You have good eyes. Then use them to see how quiet it is here. Nobody shoots at herring. Nobody writes about it.\" A pause. \"If you ever need something brought over water, or put where nobody looks, that is also herring.\""); }
            if (step == "u_ice") { if (ice.Step == 0) { ice.Step = 1; ice.Night = r.Night; } return Tell("u_ingrid", "\"Two cases for Mr. Keeler. They are in my cellar, by the tunnel door. There is a customs car outside his street entrance, so they cannot go by the street. The old freight tunnel runs from my cellar to his.\" She gives you a small flat key. \"He will pay you, and I will remember you.\"").Do("ice"); }
            if (step != "hello") return null;
            var p = Tell("u_ingrid", "\"Mr. Mercer. I have heard the name said three ways.\" She doesn't say which way she is saying it.", C("u_house", "This is quite a business."), C("u_herring", "That's a lot of herring."));
            if (!ice.Done) Insert(p, C("u_ice", ice.Step == 0 ? "I'm looking for work that pays." : "Tell me again about Keeler's cases."));
            return p;
        }

        Page Clerk(string step) => step switch
        {
            "u_stock" => Tell("u_clerk", $"\"{Docks.Stored(Harbor.Solberg).Where(l => !l.Illicit).Sum(l => l.InStore)} pieces on the floor, all paid for.\" He turns a page so that it faces the other way. \"And herring.\""),
            "u_boss" => Tell("u_clerk", "\"Mrs. Solberg is upstairs. She knows you're here.\" He hasn't moved, or rung anything."),
            "hello" => Tell("u_clerk", "\"Solberg Storage. Storage by the week, by the month, or by arrangement.\"", C("u_stock", "What have you got in?"), C("u_boss", "Is Mrs. Solberg about?")),
            _ => null
        };

        Page Hegarty(string step) => step switch
        {
            "u_old" => Tell("u_hegarty", "\"In '19 you couldn't land a crate of eggs on this river without my father got an egg. There were forty of us. There's five, and one of them's my cousin.\" He finishes the glass. \"Kaz Wrobel called me grandpa. On my own dock.\""),
            "u_help" => Tell("u_hegarty", "\"Stand about with me some night, and look like you mean it. That's all it ever was: standing about. Or have a word with those two in the good coats. Mike Brody knows when they come.\""),
            "hello" => Tell("u_hegarty", Orgs.Area("northdock")?.Holder == Me ? "\"Evening, boss.\" He says it with his hat off and one eye shut. \"My knees thank you.\"" : "\"Con Hegarty. You're sitting in a Hegarty chair, on a Hegarty dock. Enjoy it, we're running out of both.\"", C("u_old", "You go back a long way here."), C("u_help", "Wrobel's men giving you trouble?")),
            _ => null
        };

        Page Hanna(string step)
        {
            if (step == "u_eat") { if (r.Money < 25) return Tell("u_hanna", "\"Then sit by the stove. That's free.\""); r.Money -= 25; return Tell("u_hanna", "Stew, bread, coffee you could caulk a hull with. A quarter. Nobody at the long table looks up until they hear you scrape the plate."); }
            if (step == "u_talk") return Tell("u_hanna", $"\"{(Docks.Dispute > .6f ? "They're all counting cents tonight. I water the coffee and say nothing" : Docks.Log.Count > 0 ? $"{Docks.Log[^1]}. That's the news. The rest is Mike Brody's back" : "Quiet")}. {(Orgs.Events.LastOrDefault(e => e.Public) is { } e ? $"And they do say: {e.Text[..1].ToLowerInvariant()}{e.Text[1..]}" : "And my sister's boy is on relief")}.\"");
            return step != "hello" ? null : Tell("u_hanna", "\"Shut the door, you're heating the lake. It's stew, or it's stew.\"", C("u_eat", "Stew, then. (25 cents)"), C("u_talk", "What do they talk about in here?"));
        }

        Page KeelerTalk(string step)
        {
            var ice = Mine.Job("ice");
            if (step == "u_cold") return Tell("u_keeler", "\"Twenty-six degrees in there, winter and summer. Butter, trout, furs in the hot months. You stay in past a quarter of an hour, you start liking it, and that's when somebody has to fetch you.\"");
            if (step == "u_iced" && ice is { Step: 2, Done: false }) { ice.Outcome = "done"; r.Money += 2200; Mine.Earned += 2200; Mine.Gain(4); Orgs.Warm(Me, "solberg", .3f); Orgs.Business("keeler").Warmth += .4f; return Tell("u_keeler", $"He goes down to look, and comes back with frost on his eyebrows. \"Both of them, and the customs man still reading his newspaper out front.\" {D(2200)}. \"That tunnel goes all the way to Halloran, you know. I never had the nerve.\""); }
            if (step != "hello") return null;
            var p = Tell("u_keeler", "\"Keeler. Like the keel of a boat. Keep your coat on and your hands out of the butter.\"", C("u_cold", "How cold does it get?"));
            if (ice is { Step: 2, Done: false }) Insert(p, C("u_iced", "Mrs. Solberg's cases are in your cellar."), true);
            return p;
        }

        Page Polk(string step)
        {
            var stray = Mine.Job("stray");
            if (step == "u_saw") { if (stray.Step == 1) stray.Step = 2; Orgs.Business("polk").Warmth += .05f; return Tell("u_polk", "\"Ford with no lights? They went round behind the empty warehouse at the Dorsey end. Market Street boys. They've left a couple of fellows with the stuff till they've got a buyer. They bought a can of gas off me and didn't pay.\" He wipes his hands. \"You didn't hear it here. You hear it better if you get my dollar-ten back.\"").Do("stray"); }
            if (step == "u_shop") return Tell("u_polk", "\"Trucks, mostly. I had four men. I've got me. Every week somebody comes in to tell me how dangerous the neighborhood is, and every week it's them.\"");
            if (step != "hello") return null;
            var p = Tell("u_polk", "\"If it's the axle, no. If it's the brakes, God help you, no. Anything else, bring it in.\"", C("u_shop", "How's trade?"));
            if (stray is { Step: 1, Done: false }) Insert(p, C("u_saw", "You see a Ford go by with its lights out?"), true);
            return p;
        }

        // --- the things to read -----------------------------------------------------------------------------------------------------------
        Page Board(TalkContext x) => Tell("u_board", string.Join("\n", Docks.Ships.Select(s => $"{s.Name.ToUpperInvariant()}: {Docks.Board(s, Clocked(x))}.")));
        Page TimeBook() { var w = Mine.Job("dispute"); if (w.Step > 0) { w.Way = "book"; if (w.Step == 1) w.Step = 2; } return Tell("u_timebook", "Hours, in a clerk's good hand. Down the right side somebody has ruled a column, headed it OVERTIME, filled it in for eleven weeks, and then drawn a line through every figure. At the bottom: \"Not to be discussed. - Head office.\""); }
        Page ManifestPage()
        {
            foreach (var l in Docks.Lots.Where(l => l.Valuable && l.OnShip + l.OnDock + l.InStore > 0)) l.Known = true;
            Found();
            return Tell("u_manifest", Docks.Lots.Where(l => l.Store == Harbor.Customs && l.OnDock + l.InStore + l.OnShip > 0 && !l.Export).Select(l => $"{l.Name.ToUpperInvariant()}, {l.OnDock + l.InStore + l.OnShip} pieces, for {l.Owner}: {l.Where()}{(l.Valuable ? " - CAGE" : "")}.").DefaultIfEmpty("Nothing in bond. Somebody has drawn a fish in the margin.").Aggregate((a, b) => a + "\n" + b));
        }

        /// <summary>Wrobel's two men by Union Transit's dock.</summary>
        Page Lean(string step)
        {
            var w = Mine.Job("lean");
            void Over(string how, float gain, float wrobel) { w.Outcome = how; w.Night = r.Night; Mine.Gain(gain); Orgs.Warm(Me, "wrobel", wrobel); var z = Orgs.Area("northdock"); if (z.Rival == "wrobel") z.Push = Mathf.Max(0, z.Push - .3f); }
            switch (step)
            {
                case "u_pay": if (r.Money < 1000) return Tell("u_lean", "\"With that? Go home.\""); r.Money -= 1000; Over("bought", 1, .05f); return Tell("u_lean", "\"Ten bucks to go and stand somewhere warm?\" They look at each other. \"Kaz doesn't have to know how cold it was.\"").Do("lean", "leave");
                case "u_talk":
                    if (r.Name.Respect + r.Name.Fear >= 3 || Mine.DutyOf("u_nils") is { Kind: "help" } || Mine.Standing == "lieutenant" || Orgs.Feels(Me, "wrobel") > .2f)
                    { Over("talked", 4, -.05f); r.Name.Respect = Mathf.Min(10, r.Name.Respect + .5f); return Tell("u_lean", "The bigger one has heard of you. You can see him trying to remember what. \"It's only a dock,\" he says at last, to nobody, and they go.").Do("lean", "leave"); }
                    return Tell("u_lean", "\"And who're you?\" He seems really to want to know. \"Nobody. Right. Then nobody gets hurt.\"", C("u_pay", "Ten dollars says you were never here."), C("u_fight", "You first. (Fight)"));
                case "u_fight": w.Way = "fight"; return Tell("u_lean", "\"Suit yourself.\"").Do("lean", "fight");
            }
            return step != "hello" ? null : Tell("u_lean", "\"Dock's got a collection now, pal. You working here? Then it's nothing to you.\"", C("u_talk", "It is, though. These men are with me."), C("u_pay", "What would it cost to have you stand somewhere else? ($10)"), C("u_fight", "Let's see about that. (Fight)"));
        }

        /// <summary>Whose men Danny is talking to on a corner, and where (the game says so before the talk begins).</summary>
        public static string PostZone = "", PostOrg = "";
        public static string PostName(string org) => org switch { "wrobel" => "One of Wrobel's men", "hegarty" => "One of Hegarty's men", "solberg" => "Solberg's man", _ => "One of Rourke's men" };

        Page Post(string step)
        {
            var z = Orgs.Area(PostZone); var o = Orgs.Get(PostOrg); if (z == null || o == null) return null;
            bool ours = PostOrg == "rourke" && Mine.Standing != "own" || Orgs.Between(Me, PostOrg, r.Night) != null;
            Page Says(string text, params Choice[] c) { var p = Tell("u_post", text, c); p.Speaker = PostName(PostOrg); return p; }
            switch (step)
            {
                case "u_whose": Orgs.Learn(z, 2, r.Night); return Says(z.Holder == PostOrg ? $"\"{Orgs.NameOf(PostOrg)}'s. {(z.Rival != "" ? $"{Orgs.NameOf(z.Rival)} thinks different. He can come and say so" : "Has been, will be")}.\"" : $"\"{(z.Holder == "" ? "Nobody's, up to now" : $"{Orgs.NameOf(z.Holder)}'s, if you ask him")}. Ask again next week.\"", C("hello", "I see."));
                case "u_pay": if (r.Money < 1000) return Says("\"Keep it. You need it more.\""); r.Money -= 1000; z.Push = Mathf.Max(0, z.Push - .12f); return Says("\"We were going for a drink anyhow.\"").Do("lean", "leave");
                case "u_fight": return Says("\"You and who?\"").Do("lean", "fight");
                case "u_claim":
                    if (r.Name.Respect + r.Name.Fear * .7f >= 6 && Draw.Hash("claim", PostZone, r.Night) % 2 == 0) { Orgs.Press(z, Me, .2f, r.Night, "nobody cared to argue it with Mercer"); Orgs.Warm(Me, PostOrg, -.12f); Mine.Gain(1.5f); return Says("They look at you, and at each other, and at how far it is to the corner. \"We'll tell him you said so.\"").Do("lean", "leave"); }
                    return Says("\"Is that right?\" The other one takes his hands out of his pockets.", C("u_fight", "That's right. (Fight)"), C("bye", "Some other night."));
            }
            if (step != "hello") return null;
            if (ours) return Says(PostOrg == "rourke" ? "\"Evening, Dimes. Nothing doing. Cold, is all.\"" : "\"Mercer. We've no quarrel, I'm told. So: evening.\"", C("u_whose", "How is it round here?"));
            var h = Says("\"Help you with something?\" It isn't an offer.", C("u_whose", "Whose street is this?"), C("u_pay", "Ten dollars, and you take the night off."));
            if (Mine.Influence >= 8) Insert(h, C("u_claim", "It's mine now. Tell him so."));
            Insert(h, C("u_fight", "You're standing in my way. (Fight)"));
            return h;
        }

        // --- Danny's people -------------------------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, (string hello, string who, string yes)> HandWords = new()
        {
            ["u_teddy"] = ("\"Teddy Marek. I've been on the hook since I was sixteen. I can drive anything with a seat.\"", "\"My mother's in Gary with my sister's kids. I send what I can. It's never what I said I'd send.\"", "\"I'd like that. I'd like to come home dry one night.\""),
            ["u_jo"] = ("\"Dispatch. If you're the eleven o'clock you're late, and if you're the twelve o'clock you're lying.\"", "\"I've put trucks out of this yard for nine years, and I can tell you what's in them by how they sit. Nobody's ever asked me.\"", "\"About time somebody with some sense ran something. I do the routes. Nobody argues with the routes.\""),
            ["u_nils"] = ("The big man nods. It seems to be the whole of it.", "\"Bosun. Nineteen years. The line sold the ship.\" He considers whether there is more. \"It was a good ship.\"", "\"Yes,\" says Nils. After a while he adds: \"Good.\""),
            ["u_pinky"] = ("\"You're Mercer. Dimes. You were on Pruitt Street Tuesday, you had a different hat. I notice things, see. It's a gift.\"", "\"I had a brother in the rackets. He wasn't any good at it. I only watch. You can't get shot for watching, can you? That's a real question.\"", "\"Me? On the payroll? Wait till I tell... nobody. I'll tell nobody. I'm already not telling them.\""),
            ["u_ada"] = ("\"Good evening. If it's about the account, we closed. We closed rather suddenly.\"", "\"Eleven years at the Foundry Street Savings. I found the hole in the books a month before anybody else did. I was thanked for my diligence and shown the door.\"", "\"You'll want two sets of books. I shall keep one, and it will be correct. What you do with the other is between you and your conscience.\"")
        };

        Page Hand(string who, string step, TalkContext x)
        {
            var a = Mine.Of(who); if (a == null) return null;
            var (hello, about, yes) = HandWords[who];
            var duty = Mine.DutyOf(who);
            if (step == "hello")
            {
                if (a.State == "away") a.State = "known";
                if (a.With)
                {
                    var p = Tell(who, duty != null ? $"\"{DutyWords(duty)}\"" : Mine.Reports.LastOrDefault(q => q.Who == who && !q.Read) is { } rep ? $"\"{rep.Text}\"" : a.Owed > 0 ? "\"What do you need? And there's the matter of what I'm owed.\"" : "\"What do you need, boss?\"");
                    foreach (var q in Mine.Reports.Where(q => q.Who == who)) q.Read = true;
                    if (Mine.Purse > 0) Insert(p, C("u9_purse", $"What have we got? ({D(Mine.Purse)})"));
                    if (duty == null) Insert(p, C("u9_work", "I've something for you to do.")); else Insert(p, C("u9_call", duty.Standing ? "Leave that. I need you." : "How's it going?"));
                    if (who == "u_jo" && Mine.Leads.Any(l => l.Open(r.Night) && l.Kind == "truck")) Insert(p, C("u_trucks", "Anything interesting going out tonight?"));
                    if (a.Owed > 0) Insert(p, C("u9_pay", $"Here's what you're owed. ({D(a.Owed)})"));
                    Insert(p, C("u_about", "Sit down a minute. How are things?"));
                    Insert(p, C("u9_letgo", "We're done, you and me."));
                    return p;
                }
                var h = Tell(who, hello, C("u_about", "Tell me about yourself."), C("u9_hire", $"Come and work for me. ({D(a.Advance)} now, {D(a.Pay)} a night)"));
                if (who == "u_jo" && Mine.Leads.Any(l => l.Open(r.Night) && l.Kind == "truck")) Insert(h, C("u_trucks", "Anything interesting going out tonight?"));
                return h;
            }
            switch (step)
            {
                case "u_about": a.Bond = Mathf.Min(1, a.Bond + (a.Jobs == 0 && a.Bond > .3f ? 0 : .12f)); return Tell(who, about, C("hello", "Right."));
                case "u_trucks": { var l = Mine.Leads.Find(l => l.Open(r.Night) && l.Kind == "truck"); if (l == null) return Tell(who, "\"Coal.\""); l.Taken = true; if (Docks.Cargo(l.Lot) is { } lot) lot.Known = true; return Tell(who, $"\"{l.Text} Through the gate and up Wharf Street, between seven and seven. The driver stops for a pie at Dutch's if nobody's looking.\" She looks at you. \"Why?\"").Do("case"); }
                case "u9_hire":
                    switch (Mine.WontJoin(a, r))
                    {
                        case "": Mine.Hire(a, r); return Tell(who, yes).Do("hired", who);
                        case "money": return Tell(who, $"\"{D(a.Advance)}, in front. I've worked for promises.\"");
                        case "room": return Tell(who, "\"You can't pay the ones you've got. I hear things.\" There's a limit to how many people a man your size can look after.");
                        case "afraid": return Tell(who, "\"I've heard how you talk to people who can't hit back. No, thanks.\"");
                        case "gone": return Tell(who, "\"Not yet. Ask me when I've forgotten the last time.\"");
                        default: return Tell(who, "\"Work for you at what? I don't mean it badly. Do something down here people talk about, and then ask me.\"", C("u_about", "Fair enough. What's your story?"));
                    }
                case "u9_purse": { int c = Mine.Collect(r); return Tell(who, $"{D(c)}, with a list of where it came from. The list goes into the stove.", C("hello", "Good.")); }
                case "u9_pay": { int c = Mine.PayUp(a, r); return Tell(who, c == 0 ? "\"That's an empty hand, boss.\"" : $"\"{D(c)}. {(a.Owed > 0 ? $"And {D(a.Owed)} to come" : "We're square")}.\"", C("hello", "Good.")); }
                case "u9_letgo": return Tell(who, "\"You mean that?\"", C("hello", "No. Forget I said it."), C("u9_letgo_sure", "I mean it. Find something else."));
                case "u9_letgo_sure": Mine.LetGo(a, r); return Tell(who, "\"Just like that.\" The hat goes back on. \"You know where I am.\"");
                case "u9_call":
                    if (duty == null) return Hand(who, "hello", x);
                    if (!duty.Standing) return Tell(who, $"\"{DutyWords(duty)}\"");
                    Mine.Recall(duty, r); return Tell(who, "\"Sure. What is it?\"", C("u9_work", "Something else."));
                case "u9_work": return Assign(who, a, x);
            }
            if (step.StartsWith("u9_d_")) return AssignDo(who, a, step[5..], x);
            return null;
        }

        static string DutyWords(Mercer.Duty d) => d.Kind switch
        {
            "deliver" => $"I'm on my way to {d.Name} with it.", "transport" => $"It's going under cover at {d.Name}.", "guard" => $"I'm on the door at {d.Name}. Nobody's tried it.",
            "manage" => $"{d.Name} is running. I'd rather be there than here.", "watch" => $"I'm watching {d.Name}. Don't look at me.", _ => "I'm right behind you."
        };

        Page Assign(string who, Mercer.Associate a, TalkContext x)
        {
            if (!a.With || Mine.DutyOf(who) != null) return Hand(who, "hello", x);
            var p = Tell(who, "\"Say it.\"");
            int n = x.Near.Count;
            if (n > 0) { Insert(p, C("u9_d_deliver", $"Sell {(n == 1 ? "this crate" : $"these {n} crates")} for me.")); if (Orgs.Mine().FirstOrDefault() is { } s) Insert(p, C("u9_d_transport", $"Put {(n == 1 ? "this" : "these")} away at {s.Name}.")); }
            if (Orgs.Mine().FirstOrDefault(f => f.Guard == "") is { } g && a.Skill != "books") Insert(p, C("u9_d_guard_" + g.Id, $"Keep the door at {g.Name}."));
            if (Orgs.Mine().FirstOrDefault(f => f.Manager == "") is { } m) Insert(p, C("u9_d_manage_" + m.Id, $"Run {m.Name} for me."));
            foreach (var z in Orgs.Zones.Where(z => z.Known < 2 || z.Rival != "" || z.Seen < r.Night - 5).OrderBy(z => z.District == "yards" ? 0 : 1).ThenBy(z => z.Known).Take(3)) Insert(p, C("u9_d_watch_" + z.Id, $"Have a look at {z.Name}. Who's there, and who's watching."));
            if (a.Skill is "muscle" or "eyes" or "wheels") Insert(p, C("u9_d_help", "Stay with me tonight."));
            return p;
        }

        Page AssignDo(string who, Mercer.Associate a, string what, TalkContext x)
        {
            double now = Clocked(x); Mercer.Duty d = null;
            if (what is "deliver" or "transport")
            {
                var f = Orgs.Mine().FirstOrDefault();
                if (x.Near.Count == 0 || what == "transport" && f == null) return Assign(who, a, x);
                d = Mine.Give(a, what, what == "transport" ? f.Id : "", what == "transport" ? f.Name : "a man who pays", now, what == "deliver" ? 110 : 60, r.Night);
                if (d == null) return Assign(who, a, x);
                foreach (var c in x.Near) { c.State = "with"; c.Car = ""; c.Room = ""; d.Crates.Add(c.Id); }
                x.Near.Clear();
                return Tell(who, what == "deliver" ? "\"Two hours. Less if the bridge is down.\"" : $"\"It'll be at {d.Name}, under something dull.\"").Do("cargo");
            }
            if (what == "help") { Mine.Give(a, "help", "", "you", now, 0, r.Night); return Tell(who, "\"Right behind you.\"").Do("help", who); }
            int at = what.IndexOf('_'); if (at < 0) return null;
            string kind = what[..at], target = what[(at + 1)..];
            if (kind is "guard" or "manage" && Orgs.Business(target) is { } b)
            {
                if (b.Boss != Me || Mine.Give(a, kind, b.Id, b.Name, now, 0, r.Night) == null) return Assign(who, a, x);
                if (kind == "guard") b.Guard = who; else b.Manager = who;
                return Tell(who, kind == "guard" ? "\"Nobody gets in who can't say why.\"" : "\"I'll have it written up by morning.\"");
            }
            if (kind == "watch" && Orgs.Area(target) is { } zone) { Mine.Give(a, "watch", zone.Id, zone.Name, now, 90, r.Night); return Tell(who, "\"An hour and a half. I'll find you, or you'll find me.\""); }
            return null;
        }
    }
}
