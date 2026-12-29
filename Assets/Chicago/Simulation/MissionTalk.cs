using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U003: the talk of the other jobs and errands (the original's conversations.gd: _rourke_cafe, Eddie's parcel, _dutch,
    /// _feeney, Novak's crate, _leon, _walt, the yards' boards, _bird_scene). The words are the original's. This wraps the
    /// ordinary router (Base): a job's own steps first, then the ordinary page with the job's answers added to it.
    /// </summary>
    public partial class Conversations
    {
        Missions M => r.Missions;

        /// <summary>U013: a quest's own page, or what somebody says with what the quests add to it.</summary>
        Page Say(string who, string step, TalkContext x)
        {
            if (step.StartsWith("q.")) return QuestPage(who, step, x);
            if (step.StartsWith("w15.") || Strangers(who)) return LivingPage(who, step, x);   // U015
            var page = Ours(who, step, x);
            if (page != null) QuestChoices(who, step, page, x);
            if (page != null) LivingChoices(who, step, page, x);   // U015
            return page;
        }

        Page Ours(string who, string step, TalkContext x)
        {
            M.Ensure(r);
            bool shy = step == "hello" && x.GunOut && Shy.ContainsKey(who);
            if (step == "gossip" && !shy) return GossipPage(who);   // U004
            if (AffairPage(who, step, x) is { } affair) return affair;   // U011
            var own = shy ? null : HarborPage(who, step, x) ?? CrimePage(who, step, x) ?? SmugglePage(who, step, x) ?? MissionPage(who, step, x);   // U007: the runs first; U008: the new trades before them
            if (own != null) { if (!shy) SmuggleChoices(who, step, own, x); return own; }
            var p = Base(who, step, x);
            if (p != null && !shy) MissionChoices(who, step, p, x);
            if (p != null && !shy) SmuggleChoices(who, step, p, x);
            if (p != null && !shy) GossipChoice(who, step, p);
            if (p != null && !shy) CrimeChoices(who, step, p, x);   // U008
            if (p != null && !shy) HarborChoices(who, step, p, x);   // U009
            if (p != null && !shy) AffairChoices(who, step, p, x);   // U011
            return p;
        }

        static void Insert(Page p, Choice c, bool first = false)
        {
            if (first) { p.Choices.Insert(0, c); return; }
            int bye = p.Choices.FindIndex(k => k.Id == "bye");
            if (bye < 0) p.Choices.Add(c); else p.Choices.Insert(bye, c);
        }

        /// <summary>The answers the jobs add to ordinary pages.</summary>
        void MissionChoices(string who, string step, Page p, TalkContext x)
        {
            switch (who)
            {
                case "rourke" when step == "hello":
                    var cafe = RourkeCafeOption();
                    if (cafe != null) Insert(p, cafe);
                    break;
                case "eddie" when step == "wares":
                    if (M.ParcelWanted && M.Parcels == 0) Insert(p, C("parcel", $"Rourke says you've got a parcel for me. ({D(Missions.ParcelPrice)})"));
                    break;
                case "novak" when step == "hello":
                    if (M.Opportunities.Crate == "loaded" && M.CrateOutside) Insert(p, C("crate", "I've got a crate out front for you. From Dutch, at the yards."), true);
                    break;
                case "bird" when step == "hello" && !x.Interrupted && !x.FirstMeeting && M.BirdScene != "":
                    string after = M.BirdScene switch
                    {
                        "truth" => "My honest man. Make it quick, the band won't wait.",
                        "kind" => "The gentleman who hears nothing worth repeating. What'll it be?",
                        "guard" => "Know me any better yet, Mercer?",
                        "silent" => "You again. Still saving your words?",
                        _ => p.Text
                    };
                    p.Text = after;
                    p.Voice = null;
                    break;
            }
        }

        /// <summary>A job's own step, or null for the ordinary page.</summary>
        Page MissionPage(string who, string step, TalkContext x)
        {
            switch (who)
            {
                case "rourke" when step.StartsWith("cafe"): return RourkeCafe(step);
                case "eddie" when step == "parcel": return Parcel();
                case "novak" when step == "crate": return NovakCrate();
                case "dutch": return Dutch(step, x);
                case "feeney": return Feeney(step);
                case "leon": return Leon(step, x);
                case "walt": return Walt(step, x);
                case "dispatch_board":
                case "held_crates":
                case "union_board": return Board(who);
                case "bird" when M.BirdAsking && step == "hello": return BirdScene("hello");
                case "bird" when step.StartsWith("ls_"): return BirdScene(step.Substring(3));
            }
            return null;
        }

        // ------------------------------------------------------------------ Rourke: Rosie's Cafe

        Choice RourkeCafeOption() => M.Cafe.Stage switch
        {
            CafeJob.Stages.NotOffered or CafeJob.Stages.Offered => C("cafe", "Anything else you need taken care of, Mr. Rourke?"),
            CafeJob.Stages.Accepted or CafeJob.Stages.Planted => C("cafe_waiting", "About Duggan's car..."),
            CafeJob.Stages.Done => C("cafe_report", "Duggan's Packard. It's done."),
            _ => null
        };

        Page RourkeCafe(string step)
        {
            var c = M.Cafe;
            switch (step)
            {
                case "cafe":
                    if (!c.Offerable) return P("rourke", "You heard me the first time.");
                    c.Offer();
                    return P("rourke", "Sit. Vince Duggan's been selling beer in Halloran Square that comes off my trucks. Every night "
                        + "from ten he takes his coffee at Rosie's on Marlowe Avenue and leaves that green Packard of his at the kerb "
                        + "outside, like the street's his. I don't want him hurt. I want him to walk out of Rosie's and find a hole in "
                        + "the road where his car was. Eddie's got a parcel for you. You put it under the Packard, you walk away, you "
                        + "watch from somewhere it can't reach you. Nobody in that café gets a scratch, and nobody sees you do it. "
                        + $"{D(CafeJob.Reward)} when it's done.",
                        C("cafe_accept", "Consider it done."), C("cafe_later", "Not tonight, Mr. Rourke.")).Do("cafe", "offered");
                case "cafe_accept":
                    if (!M.TakeCafeJob()) return P("rourke", "We already shook on it.");
                    return P("rourke", "Good. Eddie's expecting you. And Dimes - quarter of an hour, Eddie says, once it's under. "
                        + "Don't be standing next to it.").Do("cafe", "accepted");
                case "cafe_later": return P("rourke", "Duggan's not going anywhere. Neither's the job. When you're ready.");
                case "cafe_waiting":
                    if (c.Stage == CafeJob.Stages.Planted) return P("rourke", "Then what are you doing here? Go and watch.");
                    return P("rourke", "Well? Last I looked it was still a Packard. Eddie's got the parcel; Duggan's at Rosie's from ten.");
                case "cafe_report":
                    int pay = M.ReportCafe(r);
                    if (pay <= 0) return P("rourke", "You've been paid, Dimes.");
                    string line = $"I heard it from three directions before you got here. Nice and loud. Duggan'll think twice. Here's your {D(pay)}.";
                    if (c.Seen) line += " And I hear a copper got a look at you. Keep your head down for a while.";
                    if (c.CaughtInIt) line += " Next time stand further off. You look like something the cat dragged in.";
                    return P("rourke", line).Do("cafe", "reported").Do("reward", pay.ToString());
            }
            return null;
        }

        Page Parcel()
        {
            if (!M.ParcelWanted) return P("eddie", "Parcel? I don't know nothing about any parcel.");
            if (M.Parcels > 0) return P("eddie", "You got it already. Don't make me nervous.");
            if (!M.BuyParcel(r)) return P("eddie", $"{D(Missions.ParcelPrice)}, cash. I don't give credit on these.");
            return P("eddie", $"Here. Brown paper and string, nice and plain. Don't shake it, don't drop it, don't open it and don't ask me what's in it. You never got it here. {D(Missions.ParcelPrice)}.").Do("parcel", "1");
        }

        // ------------------------------------------------------------------ Dutch's crate, the Bijou's reel

        Page NovakCrate()
        {
            if (M.Opportunities.Crate != "loaded" || !M.CrateOutside) return P("novak", "A crate? I don't see no crate, Mr. Mercer. Bring it round the side, not in here.");
            int pay = System.Math.Min(Opportunities.CratePay, System.Math.Max(0, r.Get("grocery").Cash));
            string line = $"\"From Dutch? Peaches! God bless the Dutchman.\" You heave it into his back room between you, and Novak counts {D(pay)} into your hand.";
            if (pay < Opportunities.CratePay) line = $"\"From Dutch? Peaches...\" You heave it into his back room. \"{D(pay)} is all the till has, Mr. Mercer. Dutch will understand.\"";
            return Tell("novak", line).Do("opportunity", "deliver_crate");
        }

        Page Dutch(string step, TalkContext x)
        {
            var o = M.Opportunities;
            var f = M.Freight;
            switch (step)
            {
                case "hello":
                    Page p;
                    bool sore = r.Memory.Recent("dutch", "broken_promise", r.Night, 4) > 0, good = r.Memory.Recent("dutch", "kept_promise", r.Night, 6) > 0;
                    switch (o.Crate)
                    {
                        case "waiting":
                            string ask = $"A big man in a grease-spotted apron wipes his hands. \"You got wheels, mister? I got a crate needs to go up to Novak's grocery in Riverside. Tinned goods, off a boxcar - don't ask which boxcar. Novak pays {D(Opportunities.CratePay)} at his door. Before two, mind; he don't open after.\"";
                            if (good) ask = $"\"Mercer! Novak says you're reliable. Got another one for him - same deal, {D(Opportunities.CratePay)} at his door, before two.\"";
                            else if (sore) ask = "\"You. Last time my crate went for a ride round Riverside all night.\" He looks you over. \"...I got another. You want it, you deliver it this time. Before two.\"";
                            p = Tell("dutch", ask, C("take", "I'll take it up."), C("what", "What's really in it?"), C("bye", "Not tonight, Dutch."));
                            break;
                        case "taken": p = Tell("dutch", "\"It's there by the door. Bring a car up to the kerb and we'll heave it in the boot.\""); break;
                        case "loaded": p = Tell("dutch", "\"Go on, Novak's waiting. Back way, quiet like. Before two.\""); break;
                        case "delivered": p = Tell("dutch", "\"Novak telephoned the drugstore to say it came. Peaches all round. Coffee's on the house tonight.\""); break;
                        case "gone": p = Tell("dutch", "\"Too late, pal. My nephew took it up in the ice truck. Coffee's a nickel, pie's a dime.\""); break;
                        case "dropped": p = Tell("dutch", "\"My nephew had to go find my crate in Riverside at three in the morning. Don't come round here making promises.\""); break;
                        default:
                            p = Tell("dutch", sore ? "\"Coffee's a nickel. Crates I give to people who deliver them.\"" : "\"Coffee's a nickel, pie's a dime. Nothing else tonight, mister.\"");
                            break;
                    }
                    if (f.IsOpen && !f.Knows("docked")) Insert(p, C("freight_ask", "Know anything about the North Branch shed?"), true);
                    return p;
                case "freight_ask":
                    f.Learn("docked");
                    return Tell("dutch", "\"Walt Haney's boys sat right where you're standing, sore as boils. Company docked the "
                        + "whole gang six bucks for a crate Mickey Duffy dropped. Walt says nothing leaves that shed till it's put "
                        + "back.\" He pours you a coffee you didn't ask for.").Do("freight", "learned");
                case "what":
                    return Tell("dutch", "\"Peaches. Mostly peaches. Some of 'em even say peaches on the tin.\"", C("take", "Peaches it is. I'll take it."), C("bye", "Not tonight."));
                case "take":
                    if (o.Crate != "waiting") return Tell("dutch", "\"Too late for that, pal.\"");
                    return Tell("dutch", "\"Good man. It's by the door. Bring a car up to the kerb here and we'll heave it in the boot.\"").Do("opportunity", "take_crate");
            }
            return null;
        }

        Page Feeney(string step)
        {
            var o = M.Opportunities;
            switch (step)
            {
                case "hello":
                    bool sore = r.Memory.Recent("feeney", "broken_promise", r.Night, 4) > 0;
                    switch (o.Reel)
                    {
                        case "lost":
                            string ask = $"A small man in a dinner jacket is wringing his hands under the marquee. \"The reel for the late show never came! The exchange's boy says he set the can down behind St. Brendan's, the dolt. I can't leave a full lobby. {D(Opportunities.ReelPay)} if it's in my hands before eleven.\"";
                            if (sore) ask = $"\"You again. The exchange's boy has lost a reel again - behind St. Brendan's, again. I suppose you'll say you'll fetch it. Before eleven, {D(Opportunities.ReelPay)}.\"";
                            return Tell("feeney", ask, C("take", "I'll find your reel."), C("bye", "Not my line of work."));
                        case "looking": return Tell("feeney", "\"Behind St. Brendan's, he said. Eleven o'clock, mister. Eleven!\"");
                        case "found": return Tell("feeney", "\"Is that...?\"", C("give", "One reel, slightly dusty."));
                        case "returned": return Tell("feeney", "\"The late show's running. Listen to them laugh. Any night you like, mister, there's a seat for you.\"");
                        case "cancelled":
                            return Tell("feeney", o.ReelPromised ? "\"No reel, no late show. Twenty-two refunds.\" He looks at you. \"Some help you were.\"" : "\"No reel, no late show. Twenty-two refunds. I could weep.\"");
                    }
                    return Tell("feeney", "\"Tonight at nine and eleven, 'Gentlemen of the Night'. Fifteen cents, mister, and worth every one.\"");
                case "take":
                    if (o.Reel != "lost") return Tell("feeney", "\"Too late for that now.\"");
                    return Tell("feeney", "\"Bless you! Behind the church, he said. Before eleven!\"").Do("opportunity", "take_reel");
                case "give":
                    if (o.Reel != "found") return null;
                    return Tell("feeney", $"Feeney clutches the can like a newborn. \"Saved! {D(Opportunities.ReelPay)}, and a seat any night you like.\" He hurries it up to the booth.").Do("opportunity", "return_reel");
            }
            return null;
        }

        // ------------------------------------------------------------------ Leon's freight

        Page Board(string who)
        {
            var f = M.Freight;
            string text = Reads[who];
            bool learned = false;
            switch (who)
            {
                case "dispatch_board":
                    if (f.Stage != FreightJob.Stages.NotOffered && !f.CratesOut)
                    {
                        text += $" At the bottom, underlined twice: HARTMANN'S - 12 CR - RADIO CABINETS - {Missions.Clock(f.Deadline).ToUpperInvariant()} TRUCK. HELD IN SHED??";
                        if (f.IsOpen) { f.Learn("consignee"); learned = true; }
                    }
                    break;
                case "held_crates":
                    if (f.CratesOut) text = "Just the marks on the concrete where a dozen crates stood, and a scrap of tarpaulin.";
                    else
                    {
                        text = "A dozen crates under a tarpaulin, stencilled NBF. The waybill tag: HARTMANN'S DEPT. STORE, STATE ST. - 12 CS. "
                            + "RADIO CABINETS - FRAGILE. Somebody has chalked on the top crate: NOT TILL WE'RE PAID.";
                        if (f.IsOpen) { f.Learn("consignee"); learned = true; }
                    }
                    break;
                case "union_board":
                    if (!f.IsOpen) return null;
                    text += " Pinned at the bottom, in pencil: SHED GANG, NORTH BRANCH FRT. - $6 DOCKED FOR ONE BROKEN CRATE. NOT ONE BOX MOVES TILL IT'S BACK. - W.H.";
                    if (!f.Knows("docked")) { f.Learn("docked"); learned = true; }
                    break;
            }
            var p = Tell(who, text, C("bye", "Leave it be."));
            return learned ? p.Do("freight", "learned") : p;
        }

        Page Leon(string step, TalkContext x)
        {
            var f = M.Freight;
            string truck = Missions.Clock(f.Deadline);
            switch (step)
            {
                case "hello":
                    switch (f.Stage)
                    {
                        case FreightJob.Stages.NotOffered:
                            return P("leon", "North Branch Freight, night dispatch.\" He looks you over. \"You've got the look of a fella "
                                + "who can carry a problem. Mine weighs twelve crates.", C("freight_hear", "Go on."));
                        case FreightJob.Stages.Offered:
                            return P("leon", $"Well? Twelve crates, the {truck} truck, ten dollars.", C("freight_accept", "I'll see to it."), C("freight_decline", "Find somebody else."));
                        case FreightJob.Stages.Accepted:
                            var o = f.Knows("docked") && !f.LeonAgreed
                                ? C("freight_square", "Your shed gang got docked six dollars for a dropped crate. Put it back.")
                                : C("freight_beef", "What's Walt's beef?");
                            return P("leon", f.LeonAgreed ? "Petty cash is six dollars lighter in my head already. Go tell Walt before I change my mind." : $"Walt's still sitting on my freight. Truck's at {truck}.", o);
                        case FreightJob.Stages.Settled:
                            f.CollectFee(r);
                            return P("leon", "The truck's loading! Twelve crates, all present and correct.\" He counts ten dollars "
                                + "onto the blotter. \"Mine, not the company's. Worth every cent.").Do("freight", "fee");
                        case FreightJob.Stages.Paid:
                            return P("leon", "Hartmann's got their radios. If I ever need a problem carried, I know where you drink.");
                        case FreightJob.Stages.Lapsed:
                            if (f.How == "" && r.Memory.Recent("leon", "broken_promise", r.Night, 14) > 0)
                                return P("leon", "I paid Walt's six myself at a quarter to the truck. It went out late. Next time just say no, Mercer - it's cheaper.");
                            return P("leon", "Paid the six out of my own pocket in the end. The company'll never know.");
                        case FreightJob.Stages.Declined:
                            return P("leon", "Suit yourself. I'll think of something before the truck.");
                    }
                    return null;
                case "freight_hear":
                    f.Offer(r.Night, x.Clock != null ? x.Clock.Minute : 20 * 60f);
                    truck = Missions.Clock(f.Deadline);
                    return P("leon", $"Radio cabinets for Hartmann's on State Street. Twelve crates, on the {truck} truck, or the "
                        + "company hangs it on me. They're sitting in my own shed under a tarp, and Walt Haney's gang won't "
                        + "lift a finger. Won't say why - not to the company man. Get that freight on the truck and there's ten "
                        + "dollars in it. Mine, not the company's.",
                        C("freight_accept", "I'll see to it."), C("freight_decline", "Find somebody else.")).Do("freight", "offered");
                case "freight_accept":
                    if (!f.Accept()) return P("leon", "Too late for that, Mercer.");
                    return P("leon", "Good man. The shed's at the far end - the loading door on the yard. Walt Haney runs it. "
                        + "Don't tell him I sent you; it won't help.").Do("freight", "accepted");
                case "freight_decline":
                    f.Decline();
                    return P("leon", "Suit yourself. I'll think of something before the truck.");
                case "freight_beef":
                    return P("leon", "If I knew that, mister, I wouldn't need you. Ask around the yard - Dutch's counter hears "
                        + "everything that's said with a mouth full of pie.");
                case "freight_square":
                    if (!f.TalkLeonRound()) return P("leon", "We'll see.");
                    return P("leon", "Six dollars. For a crate Mickey Duffy dropped on his own foot.\" He rubs his eyes. "
                        + "\"...Fine. Petty cash. Better six dollars than twelve crates and my job. Tell Walt it's back.").Do("freight", "leon_agrees");
            }
            return null;
        }

        Page Walt(string step, TalkContext x)
        {
            var f = M.Freight;
            switch (step)
            {
                case "hello":
                    switch (f.Stage)
                    {
                        case FreightJob.Stages.Accepted:
                            return P("walt", f.FightLostNight == r.Night ? "Back for seconds? Go home, Mercer. Put something on that eye." : "If Sobczak sent you about them crates, tell him what I told him: nothing.",
                                WaltChoices(x, !f.Knows("docked")));
                        case FreightJob.Stages.Settled:
                        case FreightJob.Stages.Paid:
                            return P("walt", f.How switch
                            {
                                "paid" => "Mercer. Drinks are on the gang, any night you like.",
                                "squared" => "Six bucks back and nobody had to bleed for it. You ain't bad, for one of Rourke's.",
                                "leaned" => "Got what you came for. Now get out of my shed.",
                                "beaten" => "You got lucky. Don't count on it twice.",
                                _ => "Freight's gone. Shed's closed."
                            });
                        case FreightJob.Stages.Lapsed:
                            return P("walt", "Sobczak paid up himself in the end. Funny how money turns up when the truck's waiting.");
                    }
                    return P("walt", "Shed's closed to visitors, pal. Company rules - which this week we're keeping real careful.");
                case "walt_why":
                    return P("walt", "Ask the company. They know everything, the company.\" He goes back to his stove. \"The whole "
                        + "yard knows, if you ask around. Ain't my job to tell you.", WaltChoices(x, false));
                case "walt_six":
                    f.Learn("walt_said");
                    return P("walt", "Mickey Duffy dropped one crate of glassware. One. Company takes six bucks off the whole "
                        + "gang for it - off men making forty cents an hour. So no, we ain't in a hurry for the company.", WaltChoices(x, false));
                case "walt_pay":
                    if (!f.Settle(r, "paid")) return P("walt", "Six dollars, Mercer. Not a nickel less.", WaltChoices(x, false));
                    return Tell("walt", "Walt looks at the money a long while, then at you. \"Boys! The Hartmann's crates. Shake a leg - "
                        + "Mercer's buying.\" The tarpaulin comes off and the shed gang get to work.").Do("freight", "settled");
                case "walt_squared":
                    if (!f.Settle(r, "squared")) return P("walt", "Sobczak ain't said nothing to me.", WaltChoices(x, false));
                    return Tell("walt", "\"Sobczak said that? Out of petty cash?\" He spits in the stove. \"All right. Boys - the "
                        + "Hartmann's crates.\" The tarpaulin comes off.").Do("freight", "settled");
                case "walt_threat":
                    if (f.Threaten(r, x.GunOut))
                        return Tell("walt", "Walt looks at the gun, then at his men. \"Boys. Load the Hartmann's crates. Mr. Mercer "
                            + "is in a hurry.\" Nobody looks at you while they work.").Do("freight", "settled").Do("police_threat", "walt");
                    return P("walt", "With what, harsh language?\" The shed gang laughs. \"Go home, Mercer.", WaltChoices(x, false).Where(c => c.Id != "walt_threat").ToArray());
                case "walt_fight":
                    if (!f.CanFight(r.Night)) return P("walt", "Once a night's plenty.");
                    return P("walt", "The old way, huh?\" He takes off his cap and hangs it on a nail. \"Suits me.", C("bye", "Raise your fists.")).Do("brawl", "walt");
                case "fight_won":
                    return Tell("walt", "Walt sits down hard on a crate and wipes his mouth. \"...Boys. Load the damn crates.\" "
                        + "They do it without a word.").Do("freight", "settled");
                case "fight_lost":
                    return P("walt", "That's how it goes in the yards, pal. Freight stays where it is.\" He puts his cap back on. "
                        + "\"Come back when you've got something better than fists.");
            }
            return null;
        }

        Choice[] WaltChoices(TalkContext x, bool askWhy)
        {
            var f = M.Freight;
            var o = new List<Choice>();
            if (askWhy) o.Add(C("walt_why", "Why's the Hartmann's freight sitting here?"));
            if (f.Knows("docked") && !f.Knows("walt_said")) o.Add(C("walt_six", "This is about the six dollars the company docked your gang."));
            if (f.Knows("docked") || f.Knows("walt_said"))
            {
                if (f.LeonAgreed) o.Add(C("walt_squared", "Sobczak's putting the six back out of petty cash. My word on it."));
                o.Add(C("walt_pay", "Here's six dollars for the gang. Load the truck."));
            }
            if (f.ThreatFailedNight != r.Night || x.GunOut) o.Add(C("walt_threat", "Load those crates, Walt. Now."));
            if (f.CanFight(r.Night)) o.Add(C("walt_fight", "Then we settle it the old way."));
            return o.ToArray();
        }

        // ------------------------------------------------------------------ after the last song

        /// <summary>
        /// The Bird at the end of the bar after her last number (the original's _bird_scene). The short film's captions come
        /// first, as the scene is set; then her question, and what Danny tells her.
        /// </summary>
        Page BirdScene(string step)
        {
            switch (step)
            {
                case "hello":
                    return Tell("bird", "The band packs up. Somebody starts stacking chairs on the tables. The Bird sits at the end of the bar "
                        + "with a glass of water dressed up as gin. \"Every night a man at that corner table decides what I'm worth,\" she says. "
                        + "\"Tonight it was Rourke.\"", C("ls_ask", "(Sit down beside her.)")).Do("bird_scene", "sat");
                case "ask":
                    var q = Tell("bird", "\"Last week it was a fella from the Water Department. They all want the same thing from a "
                        + "singer - to hear they're not like the other fellas.\" She turns the glass and doesn't drink. \"You sit by "
                        + "the door and watch the room, not the stage. So tell me, Mercer: what do they say about me, when I'm not up "
                        + "there?\"", C("ls_truth", "That you're Rourke's canary, and you hear more than you sing."),
                        C("ls_kind", "Nothing worth repeating."), C("ls_guard", "Ask me again when I know you better."));
                    q.Choices.RemoveAll(c => c.Id == "bye");
                    return q;
                case "truth":
                    M.Said(r, "truth");
                    return Tell("bird", "\"Rourke's canary.\" She laughs once, without much in it. \"Honest. That's rarer in here than "
                        + "gin.\" She sets the glass down. \"Here's one back, then. I hear everything up there. I just never decided "
                        + "what it's worth - to keep it, or to stay.\"", C("bye", "Goodnight, Bird.")).Do("bird_scene", "truth");
                case "kind":
                    M.Said(r, "kind");
                    return Tell("bird", "\"Liar.\" But she smiles at the glass. \"A kind one. Kind comes dear in this town, Mercer - "
                        + "mind it doesn't cost you more than it costs them.\"", C("bye", "Goodnight, Bird.")).Do("bird_scene", "kind");
                case "guard":
                    M.Said(r, "guard");
                    return Tell("bird", "\"Fair.\" She looks at you a little longer than she needs to. \"Knowing a man and trusting "
                        + "him ain't the same animal. Most of them in here never learned the difference.\"", C("bye", "Goodnight, Bird.")).Do("bird_scene", "guard");
            }
            return null;
        }
    }
}
