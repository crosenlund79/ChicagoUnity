using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    public class Choice
    {
        public string Id, Text;
        public Choice(string id, string text) { Id = id; Text = text; }
    }

    /// <summary>One page of talk: who says what, Danny's answers, and what it does.</summary>
    public class Page
    {
        public string Speaker, Text;
        /// <summary>The recording that says it (a logical audio name), or null.</summary>
        public string Voice;
        public List<Choice> Choices = new();
        /// <summary>"evening", "morning" or "noon" when Danny goes to sleep.</summary>
        public string Sleep;
        /// <summary>Rounds of .45 he has just bought.</summary>
        public int Rounds;
        public bool Holster;
        /// <summary>Described as well as spoken: it brings its own quotation marks.</summary>
        public bool Told;
        /// <summary>U003: how it is said (the original's performance tag), shown small beside the speaker.</summary>
        public string Tone;
        /// <summary>U003: what the page does in the game: "job", "fight", "thompson", "police", "reward", "case" ...</summary>
        public Dictionary<string, string> Effects = new();
        public Page Do(string key, string value = "true") { Effects[key] = value; return this; }
    }

    /// <summary>What a page may need to know about the moment.</summary>
    public class TalkContext
    {
        public bool GunOut, FirstMeeting, Interrupted, SetOver;
        /// <summary>Danny has never spoken to them before.</summary>
        public bool New;
        public int Spare;
        public GameClock Clock;
        /// <summary>U003: the job's moment: Lefty lies dead, Lefty is wounded, how badly Danny is hurt, the Thompson in hand.</summary>
        public bool LeftyDead, LeftyHurt, Thompson;
        public int DannyWorst;
        /// <summary>U004: the Doc's prices (all of it, and the wounds only), how long the wounds have waited, whether Danny was dressed in a hurry.</summary>
        public int Treatment, WorstTreatment, Untreated, Wounds;
        public bool Dressed, ReadPepik;
        /// <summary>U004: tonight's evening paper (Game makes it from what happened).</summary>
        public Newspaper.Edition Paper;
        /// <summary>U004: the street scene Danny walked into, if he is talking to one of its people.</summary>
        public string Scene = "";
        /// <summary>U009: the crates within reach: in his arms, beside him, in a car left close by.</summary>
        public List<Harbor.Crate> Near = new();
        /// <summary>U010.5: Danny's car for Doyle's; who he can telephone; the work in hand, as it can be talked over on the telephone.</summary>
        public CarCase Car = new();
        public List<Callee> Callees = new();
        public List<Matter> Matters = new();
        /// <summary>U010.5: whom Danny has met, for a name to drop at a door.</summary>
        public List<string> Friends = new();
    }

    /// <summary>U010.5: somebody with a telephone by them: whether they are there, where that is, and what the place says when they are not.</summary>
    public class Callee { public string Id, Name, Place, Away = ""; public bool There = true, With; }
    /// <summary>U010.5: a case or an errand whose people can be rung up about it.</summary>
    public class Matter { public string Id, Title, Giver, Objective, Hint, Where; public bool HasPlace; }

    /// <summary>The people's words and what Danny can answer, carried over from the original game. No scene dependencies.</summary>
    public partial class Conversations
    {
        public static readonly Dictionary<string, string> Names = new()
        {
            ["augie"] = "Augie", ["sal"] = "Sal", ["rourke"] = "Rourke", ["bird"] = "The Bird", ["novak"] = "Mr. Novak",
            ["lindqvist"] = "Mr. Lindqvist", ["eddie"] = "Eddie", ["bed"] = "Your bed", ["newsstand"] = "The newsstand",
            ["pettibone"] = "Doc Pettibone", ["dutch"] = "Dutch", ["feeney"] = "Mr. Feeney", ["union_board"] = "The noticeboard", ["heeler"] = "The precinct captain",
            ["doran_photos"] = "The photographs", ["doran_desk"] = "The alderman's desk", ["nightclerk"] = "The night clerk", ["city_board"] = "The notices",
            ["city_stairs"] = "The stairs", ["city_records"] = "The records", ["steward"] = "The steward", ["regulars_portrait"] = "The portrait",
            ["quilty"] = "Ald. Quilty", ["quilty_map"] = "The ward map", ["leon"] = "Leon Sobczak", ["dispatch_board"] = "The dispatch board", ["walt"] = "Walt Haney",
            ["held_crates"] = "The crates", ["mayor_gate"] = "At the gate", ["hrabal"] = "Josef Hrabal", ["dvorak"] = "Mrs. Dvorak", ["chu"] = "Henry Chu", ["feld"] = "Abe Feld",
            ["pratt"] = "Ellery Pratt", ["ruby"] = "Ruby Marchetti", ["bandleader"] = "The bandleader", ["kaz"] = "Kaz Wrobel", ["hall_board"] = "The noticeboard",
            ["belvedere_lift"] = "The lift", ["odette"] = "Madame Lavigne", ["lottie"] = "Lottie Sayers", ["mae"] = "Mae", ["gus"] = "Gus", ["clara"] = "Clara Voss",
            ["malloy"] = "Sgt. Malloy", ["nell"] = "Nell Brannigan", ["lefty"] = "Lefty Moran",
            ["stan"] = "Stan O'Dea", ["phone"] = "The telephone",
            ["home_photos"] = "The photographs", ["home_paper"] = "The Tribune",
            // U009: the harbor
            ["u_brody"] = "Mike Brody", ["u_lorenz"] = "Edith Lorenz", ["u_lyle"] = "Arthur Lyle", ["u_beck"] = "Inspector Beck", ["u_ruzicka"] = "Anna Ruzicka",
            ["u_oakes"] = "Patrolman Oakes", ["u_moe"] = "Moe Tillery", ["u_ingrid"] = "Ingrid Solberg", ["u_hegarty"] = "Con Hegarty", ["u_hanna"] = "Hanna Dorsch",
            ["u_keeler"] = "Sam Keeler", ["u_polk"] = "Otto Polk", ["u_teddy"] = "Teddy Marek", ["u_jo"] = "Jo Tannen", ["u_nils"] = "Nils Aune", ["u_pinky"] = "Pinky Doyle",
            ["u_ada"] = "Ada Finch", ["u_lean"] = "One of Wrobel's men", ["u_post"] = "The men on the corner", ["u_clerk"] = "The Solberg clerk", ["u_board"] = "The shipping board", ["u_timebook"] = "The time book", ["u_manifest"] = "The bonded list"
        };

        static readonly Dictionary<string, string> Reads = new()
        {
            ["doran_photos"] = "Doran shaking hands with a fellow in a silk hat outside the Stockyards. Doran cutting the ribbon on the new comfort station in Halloran Park. Doran at the ward picnic in his shirtsleeves, a beer in each fist, kids everywhere. In every one he's looking at the camera, never at the man beside him.",
            ["doran_desk"] = "A blotter, a fountain pen, a stack of letters. A widow asking after her pension. A contractor thanking the alderman for his understanding in the matter of the Garrity Street sewer. A list of names in pencil headed STREETS & SANITATION - SPRING, some ticked, some crossed through. The drawer's locked. You leave it that way.",
            ["city_board"] = "Notices behind glass: a tax sale of lots on Foundry Street; the Board of Health on milk; a hundred dollars for information on the Garfield Park fire; the ward committeemen for the spring primary in tidy columns, Doran's name and Quilty's among them. Somebody has given the Mayor a moustache.",
            ["city_stairs"] = "A velvet rope on brass posts and a card: OFFICE OF THE MAYOR - BY APPOINTMENT. The night clerk watches you read it. Somewhere up there a typewriter is going, at this hour.",
            ["city_records"] = "Births, deaths and building permits in calf-bound volumes, the ward rolls on the bottom shelf. Front Street, 1931, is back on the shelf the wrong way up - somebody had it out lately and didn't care who knew.",
            ["regulars_portrait"] = "Old Mike Halloran in oils, the man the square is named for: alderman for thirty years, dead for ten. The brass plate says FRIEND OF THE WORKING MAN. The painter has given him the eyes of a man counting votes.",
            ["quilty_map"] = "The Riverside Ward in red pencil, precinct by precinct. Every block has names written on it, and most of the names have a tick beside them. The Copper Owl's block has a star.",
            ["dispatch_board"] = "Chalked in a quick hand: car numbers, bays and times. CAR 4471 - BAY 3 - TANNERY HIDES - 10 PM. CAR 2210 - BAY 1 - EMPTY. A Chicago & North Western schedule pinned beside it, thumbed grey.",
            ["held_crates"] = "A dozen crates under a tarpaulin, stencilled NBF, a waybill tag on the corner. They look like they've been waiting a while.",
            ["union_board"] = "Shift lists for the North Branch Freight bays, smudged with coal dust. A typed notice: GENERAL MEETING, THURSDAY, 8 P.M. - ALL MEMBERS IN GOOD STANDING. Dues are fifty cents a week, payable at the office. A hand-lettered card: NO WORK FOR MEN WITHOUT A BOOK. A clipping from the Evening Courier about the new mayor's budget, with somebody's pencil all over it. A picnic at the Forest Preserve, if the weather holds.",
            ["hall_board"] = "The market master's notices behind chicken wire: STALL FEES DUE SATURDAY - PAY AT THE OFFICE ONLY - NO OTHER COLLECTOR IS AUTHORISED. Under it somebody has pencilled TELL THAT TO K. A brown dog lost, answers to Pepik. Rooms to let over the baths. The Sokol gymnastic society meets Tuesdays at eight.",
            ["belvedere_lift"] = "A bronze cage and its operator asleep on his stool, his cap over his eyes. A brass card on an easel: RESIDENTS AND THEIR GUESTS. Behind you the night manager clears his throat, just loud enough.",
            ["mayor_gate"] = "The gate's chained. Warm lamps behind the parlour curtains - Mayor Dunleavy keeps late hours.",
            ["home_photos"] = "Photographs in dime-store frames. The Riverside boys on a stoop on Marlowe Avenue, every one of them in a cap - two of them dead now, one in Joliet. Your mother at Riverview, holding her hat on in the wind. You, thinner, in a borrowed suit.",
            ["home_paper"] = "Yesterday's Tribune, folded to the racing page. FAIR PLANNERS PROMISE A CENTURY OF PROGRESS. WETS AND DRYS SQUARE OFF. In the margin, in your own pencil, a horse called Lucky Dime - scratched."
        };

        /// <summary>A first meeting is spoken: the recording, its words, and Danny's reply.</summary>
        static readonly Dictionary<string, (string voice, string text, string reply)> Greetings = new()
        {
            ["augie"] = ("voice/augie_greeting", "Welcome to the Copper Owl. Name's Augie. Best drinks in Chicago, worst customers in Illinois. Ha! Don't tell him I said that. Now, what'll it be, pal?", "Pleased to meet you, Augie. I'm Danny Mercer."),
            ["rourke"] = ("voice/rourke_greeting", "Well, well! Danny Mercer! Look what the wind dragged back into Chicago. How long's it been, kid? Two years? Three? Never mind. Good to see you breathing. Come on, sit down. Have a drink. Now, you and me got some catching up to do. And I've got a little work that needs doing.", "Good to be back, Mr. Rourke."),
            ["eddie"] = ("voice/eddie_greeting", "Eddie's the name. Hardware's out front, but you didn't come here for a hammer, did you? I don't ask questions, I don't give refunds, and I sure as hell don't sell to cops.", "No hammer. Something with a little more bang.")
        };

        /// <summary>Augie's hellos that were recorded.</summary>
        static readonly Dictionary<string, string> AugieVoices = new()
        {
            ["Evening. Keep it down, the swells are dancing."] = "voice/augie/evening_keep_it_down_the_swells_are_dancing",
            ["Dimes. Last time you leaned on me in my own club. I ain't forgot."] = "voice/augie/dimes_last_time_you_leaned_on_me_in_my_own_club",
            ["Rourke's orders, Dimes: not one more bottle from you till you're square with him."] = "voice/augie/rourke_s_orders_dimes_not_one_more_bottle_from_y",
            ["Thank God. The cellar's near dry and the swells are thirsty."] = "voice/augie/thank_god_the_cellar_s_near_dry_and_the_swells_a",
            ["You again. I paid already, remember?"] = "voice/augie/you_again_i_paid_already_remember",
            ["Evening. What'll it be?"] = "voice/augie/evening_what_ll_it_be"
        };

        /// <summary>Nobody who keeps a place of business talks to a man with a gun out.</summary>
        static readonly Dictionary<string, string> Shy = new()
        {
            ["augie"] = "Whoa, whoa - put that away, Dimes. Not in the Owl. I've got customers.",
            ["sal"] = "Madonna! Put that thing away before I nick somebody's ear.",
            ["novak"] = "Please, Mr. Mercer - not with that in your hand. Not in my store.",
            ["lindqvist"] = "Put that away or take your business somewhere else, Mercer.",
            ["rourke"] = "Put it away, Dimes. You're the only fella in here dumb enough to wave one.",
            ["bird"] = "You come up to my stage with that? Put it away, or go away.",
            ["pettibone"] = "No guns on my table. Put it away or bleed somewhere else.",
            ["nightclerk"] = "Put that away, mister, or I ring for the desk sergeant.",
            ["quilty"] = "Put that thing away. This is a public office.",
            ["steward"] = "Gentlemen don't carry them openly in the Regulars', Mr. Mercer. Put it away.",
            ["feeney"] = "Good heavens. Put that away, please - this is a picture house.",
            ["leon"] = "Put that away. I've got enough trouble without a gun in my office.",
            ["hrabal"] = "Put it away. I have a cleaver and I'm faster than you think.",
            ["dvorak"] = "Put that away, darling. Nobody gets coffee with a pistol in his hand.",
            ["chu"] = "Not at my tables, Mr. Mercer. Put it away and sit down.",
            ["feld"] = "I buy guns, young man. I don't talk to them. Put it away.",
            ["pratt"] = "Sir. Put that away, or I ring for the house detective and then for the police.",
            ["ruby"] = "Put that away, handsome. The girls only dance with one kind of rod.",
            ["bandleader"] = "Whoa, pal - put that away. We play requests, not hold-ups.",
            ["kaz"] = "Put that away, Riverside. In this place you'll get soy sauce on it."
        };

        readonly Rackets r;
        public Conversations(Rackets rackets) { r = rackets; }

        static string D(int cents) => Rackets.Dollars(cents);
        static Choice C(string id, string text) => new(id, text);

        static Page P(string who, string text, params Choice[] choices)
        {
            var p = new Page { Speaker = Names.TryGetValue(who, out var n) ? n : who, Text = text };
            p.Choices.AddRange(choices);
            if (p.Choices.All(c => c.Id != "bye")) p.Choices.Add(C("bye", choices.Length == 0 ? "So long." : "Never mind."));
            return p;
        }

        public static bool HasGreeting(string who) => Greetings.ContainsKey(who) || who == "bird";

        public Page Open(string who, TalkContext x)
        {
            if (x.FirstMeeting && Greetings.TryGetValue(who, out var g))
            {
                var page = P(who, g.text, C("hello", g.reply));
                page.Choices.RemoveAll(c => c.Id == "bye");
                page.Voice = g.voice;
                return page;
            }
            return Say(who, "hello", x);
        }

        /// <summary>The page after an answer; null ends the talk.</summary>
        public Page Choose(string who, string choice, TalkContext x) => choice == "bye" ? null : Say(who, choice, x);

        Page Base(string who, string step, TalkContext x)
        {
            if (step == "hello" && x.GunOut && Shy.TryGetValue(who, out var wary))
            {
                var away = P(who, wary, C("holster", "(Put it away.)"));
                away.Choices.RemoveAt(1);
                return away;
            }
            if (step == "holster")
            {
                x.GunOut = false;
                var p = Say(who, "hello", x);
                if (p != null) p.Holster = true;
                return p;
            }
            if (Reads.TryGetValue(who, out var text)) return Tell(who, text, C("bye", who.StartsWith("home") ? "Put it down." : "Leave it be."));
            switch (who)
            {
                case "augie": return Augie(step);
                case "sal": return Sal(step);
                case "rourke": return Rourke(step, x);
                case "bird": return Bird(step, x);
                case "novak": return Novak(step);
                case "lindqvist": return Lindqvist(step);
                case "eddie": return Eddie(step, x);
                case "lefty": return Lefty(step, x);
                case "stan": return Stan(step, x);
                case "phone": return Phone(step, x);
                case var n when SpotOf(n) != null: return Nightly(n, step, x);
                case "bed": return Bed(step, x);
                case "newsstand": return Newsstand(step, x);
                default: return who.StartsWith("scene:") ? Scene(who, step, x) : who.StartsWith("beat:") ? Beat(who.Substring(5), step) : who.StartsWith("arrest:") ? Arrest(who.Substring(7), step) : Elsewhere(who, step, x);
            }
        }

        Page Augie(string step)
        {
            var club = r.Get("copper_owl");
            r.Paid.TryGetValue("copper_owl", out var paidHow);
            switch (step)
            {
                case "hello":
                    var o = new List<Choice>();
                    if (r.Bottles > 0) o.Add(C("sell", $"I've got {r.Bottles} {(r.Bottles == 1 ? "bottle" : "bottles")} of rye for you."));
                    if (paidHow == null && r.Mercer.Standing != "own") o.Add(C("protection", "Time to pay your insurance, Augie."));
                    o.Add(C("news", "How's business?"));
                    string hello = "Evening. Keep it down, the swells are dancing.";
                    if (r.Memory.Recent("augie", "threat", r.Night, 3) > 0 && paidHow == null) hello = "Dimes. Last time you leaned on me in my own club. I ain't forgot.";
                    if (r.Boss.Ban) hello = "Rourke's orders, Dimes: not one more bottle from you till you're square with him.";
                    if (club.IsShort()) hello = "Thank God. The cellar's near dry and the swells are thirsty.";
                    if (paidHow != null) hello = paidHow == "leaned" ? "You again. I paid already, remember?" : "Evening. What'll it be?";
                    var page = P("augie", hello, o.ToArray());
                    AugieVoices.TryGetValue(hello, out page.Voice);
                    return page;
                case "sell":
                    if (r.OwlDemand() == 0)
                        return P("augie", r.Boss.Ban ? "Can't do it. You heard the man: not till you're square with him."
                            : club.Stock >= club.Capacity ? "Cellar's full tonight, pal. Bring me more tomorrow night."
                            : "I'd take it, but the till's empty. Come back when I've sold a few.");
                    int price = r.OwlPrice(), k = r.SellBottles();
                    string sum = D(k * price);
                    if (paidHow == "leaned") return P("augie", $"{k} bottles at {D(price)} a piece. That's what a shakedown buys you. {sum}, and not a cent more.");
                    if (price > Rackets.OwlBasePrice) return P("augie", $"You're a lifesaver. {k} bottles, and I'll pay over the odds: {sum}.");
                    return P("augie", $"The real McCoy, straight off the boat? I'll take {k}. Here's {sum}.");
                case "protection":
                    if (paidHow != null) return P("augie", "I paid you already. Come back tomorrow night.");
                    return P("augie", "Insurance? Against what, exactly?", C("ask", "Fires. Broken windows. You know how it is."), C("lean", "Don't make me ask twice."));
                case "ask":
                case "lean":
                    if (paidHow != null) return P("augie", "I paid you already. Come back tomorrow night.");
                    int got = r.Collect("copper_owl", step == "lean");
                    if (got == 0) return P("augie", "With what? Look at the till. Not a dime till the cellar's full again.");
                    if (step == "lean") return P("augie", $"All right, all right! {D(got)}. And you can forget top dollar for your hooch tonight.");
                    if (got < club.Protection) return P("augie", $"{D(got)}. That's all there is; a dry bar don't make money.");
                    return P("augie", $"{D(got)}. The till's thin, the band costs money. Same time tomorrow, I suppose.");
                case "news":
                    if (club.Stock >= club.Capacity - 2) return P("augie", "Busy. The cellar's full and so are the tables.");
                    if (club.IsShort()) return P("augie", "Rotten. No rye, no swells. My man got pinched; Sal down the street keeps a cupboard, if you follow me.");
                    if (club.Trend() < 0) return P("augie", "Thin. The band costs more than the bar brings in some nights.");
                    return P("augie", "Could use a few more bottles of rye. Sal down the street keeps a cupboard, if you follow me.");
            }
            return null;
        }

        Page Sal(string step)
        {
            var shop = r.Get("barber_shop");
            int each = r.SalPrice();
            string price = D(each);
            switch (step)
            {
                case "hello":
                    if (shop.Stock == 0) return P("sal", "Shave and a haircut? Ah, it's you. The cupboard's bare till my man comes from Cicero.");
                    var o = new List<Choice> { C("buy2", $"Two bottles of the good stuff. ({price} each)") };
                    if (shop.Stock > 2) o.Add(C("buy_all", "Give me all you can spare."));
                    o.Add(C("news", "Heard anything, Sal?"));
                    string hello = "Shave and a haircut? Ah, it's you. Lower your voice, the walls have ears.";
                    if (r.IsRegular()) hello = "My best customer! For a regular, a dime off the bottle.";
                    else if (each > Rackets.SalBasePrice) hello = $"Ah, it's you. Only a couple left, so it's {price} a bottle tonight.";
                    else if (each < Rackets.SalBasePrice) hello = $"Ah, it's you. The cupboard's full to bursting; {price} a bottle, as a friend.";
                    return P("sal", hello, o.ToArray());
                case "buy2":
                case "buy_all":
                    if (shop.Stock == 0) return P("sal", "The cupboard's bare till tomorrow night.");
                    if (r.RoomToCarry() == 0) return P("sal", "You can't hide another bottle under that coat, friend.");
                    if (r.Money < each) return P("sal", $"Cash on the barrelhead, friend. {price} a bottle.");
                    int k = r.BuyBottles(step == "buy2" ? 2 : Rackets.CarryLimit);
                    string last = shop.Stock == 0 ? " That's the last of it tonight." : "";
                    return P("sal", $"{k} {(k == 1 ? "bottle" : "bottles")} of Canadian rye, wrapped in yesterday's Tribune. {D(k * each)}.{last}");
                case "news":
                    return P("sal", r.Get("copper_owl").IsShort() ? "They say the Owl's cellar is near dry. A man with a few bottles could name his price."
                        : "A barber hears everything, and tonight everything is nothing.");
            }
            return null;
        }

        Page Rourke(string step, TalkContext x)
        {
            var b = r.Boss;
            int want = b.Want(), keep = r.Held / 2 / 50 * 50;
            var job = RourkeJobPage(step, x);
            if (job != null) return job;
            var jobOption = RourkeJobOption();
            var newsOption = jobOption ?? C("news", "How's business, Mr. Rourke?");
            switch (step)
            {
                case "hello":
                    if (r.Mercer.Standing == "own") { var own = P("rourke", "", newsOption); own.Text = "\"Mercer.\" Not Dimes. \"You don't owe me an envelope any more. So what is it?\""; own.Told = true; return own; }
                    if (b.Settled && b.Arrears == 0) return P("rourke", "We're square for tonight, Dimes. Go earn.", newsOption);
                    string line = b.Mood() switch
                    {
                        "warm" => "Danny boy. Sit down. You got something for me?",
                        "cool" => "Dimes. You got my envelope?",
                        "cold" => "You're behind, Danny. I'm a patient man, but patience costs money.",
                        _ => "Not one more bottle of yours goes through Augie's bar till we're square. My money."
                    };
                    if (!b.Settled && r.Memory.Recent("rourke", "lie", r.Night, 4) > 0) line = "Dimes. I count twice now, thanks to you. " + line;
                    else if (!b.Settled && r.Memory.Recent("rourke", "broken_promise", r.Night, 2) > 0) line = "You said tomorrow, Dimes. It's tomorrow. " + line;
                    if (b.Settled) line = $"You still owe me {D(b.Arrears)}, Dimes.";
                    else line += $" I make it {D(want)} tonight" + (b.RyeEnd() > 0 ? ", with my end of the rye you're running through my club." : ".");
                    var o = new List<Choice>();
                    if (r.Held > 0 || r.Money >= want) o.Add(C("envelope", "Here's your envelope."));
                    if (!b.Settled) o.Add(C("later", "Not tonight, Mr. Rourke. I'll have it tomorrow."));
                    o.Add(newsOption);
                    return P("rourke", line, o.ToArray());
                case "envelope":
                    var e = new List<Choice>();
                    if (r.Held >= want)
                    {
                        e.Add(C("hand_all", $"All of it: {D(r.Held)}."));
                        if (r.Money >= r.Held + 500) e.Add(C("extra", $"All of it, and {D(500)} extra for your trouble."));
                    }
                    else
                    {
                        if (r.Held > 0) e.Add(C("thin", $"It was a thin night. {D(r.Held)} is all of it."));
                        if (r.Money >= want) e.Add(C("top_up", $"Make it the full {D(want)}, out of my own pocket."));
                    }
                    if (keep > 0) e.Add(C("skim", $"Say it was a thin night: hand him {D(r.Held - keep)}, keep {D(keep)}."));
                    return P("rourke", "Let's see it.", e.ToArray());
                case "hand_all": return Verdict(r.PayBoss(r.Held), false);
                case "extra": return Verdict(r.PayBoss(r.Held + 500), false);
                case "top_up": return Verdict(r.PayBoss(want), false);
                case "thin": return Verdict(r.PayBoss(r.Held, true), true);
                case "skim": return Verdict(r.PayBoss(r.Held - keep, true), true);
                case "later":
                    var v = r.PayBoss(0);
                    r.PromiseDue = r.Night + 1;
                    return P("rourke", $"Tomorrow, then. {D(v.Owed)}, and don't make me come looking for you."
                        + (b.Ban ? " Till then Augie don't buy so much as a bottle off you." : ""));
                case "news":
                    var bits = new List<string>();
                    if (b.BeliefOf("copper_owl") != "good") bits.Add("Augie's cellar is running dry and the swells notice.");
                    if (b.BeliefOf("grocery") != "good") bits.Add("I hear the grocer's struggling.");
                    if (r.Memory.Recent("rourke", "lie", r.Night, 3) > 0) bits.Add("And I hear things about you, Dimes. Don't make me hear more.");
                    // what Danny gets up to on his own time, as far as talk has carried it
                    var talk = b.Heard.FindLast(h => h.Text.StartsWith("Dimes "));
                    if (talk != null) bits.Add($"I hear {talk.Text.Substring(6).Replace("Dimes", "you")}. Your own time's your own business, Dimes - so long as it don't bring coppers to my door.");
                    if (bits.Count == 0) bits.Add("Quiet. Quiet is good. Quiet means everybody pays.");
                    string news = string.Join(" ", bits);
                    return b.Trust >= 75 && b.Commission < 30 ? P("rourke", news, C("my_end", "About my end, Mr. Rourke...")) : P("rourke", news);
                case "my_end":
                    if (b.Trust < 75 || b.Commission >= 30) return P("rourke", "Your end is what I say it is.");
                    b.Commission += 5;
                    return P("rourke", $"You've been straight with me. {b.Commission} percent. Earn it.");
            }
            return null;
        }

        Page Verdict(Boss.Verdict v, bool thin)
        {
            string line = v.Caught ? $"Thin, is it? Augie tells me different. You're into me for {D(v.Owed)}, Dimes, and from now on I count twice."
                : v.Accepted ? (thin ? "Yeah, I heard. Times are hard. All right, this once." : "That's the way.")
                : thin ? $"Thin? Don't feed me lines. That's {D(v.Owed)} on the slate." : $"You're short, Danny. {D(v.Owed)} goes on the slate.";
            if (v.Cut > 0) line += $" Here's your end: {D(v.Cut)}.";
            if (v.JobReward > 0) line += $" And {D(v.JobReward)} for the Lindqvist business, like I said.";
            if (r.Boss.Ban) line += " And Augie don't buy another bottle off you till we're square.";
            else if (r.Boss.Commission < 20) line += " Till you're straight with me, your end's half.";
            return P("rourke", line);
        }

        Page Novak(string step)
        {
            var g = r.Get("grocery");
            r.Paid.TryGetValue("grocery", out var paidHow);
            bool grateful = r.Memory.Attitude("novak", r.Night).y >= 2f;
            switch (step)
            {
                case "hello":
                    if (paidHow != null)
                        return P("novak", paidHow == "asked" ? "You again? I paid! There is nothing left in the till, look for yourself." : "Please. I have nothing more. Please go.",
                            C("apples", "Just an apple, Mr. Novak."));
                    string hello = "We're closing. Oh. It's you.";
                    if (r.Memory.Attitude("novak", r.Night).x >= 4f) hello = "Please. Not again. Not the shelves again.";
                    else if (grateful) hello = "Mr. Mercer! Come in, come in. I don't forget what you did.";
                    if (g.MissedDelivery > 0) hello = "Look at these shelves. The truck came half empty; I could not pay the driver.";
                    var o = new List<Choice>(); if (r.Mercer.Standing != "own") o.Add(C("protection", "It's Friday somewhere, Mr. Novak. Protection."));
                    int need = r.LoanNeeded(g);
                    if (r.Loans.ContainsKey("novak")) o.Add(C("repay", "About that loan, Mr. Novak."));
                    else if (need > 0 && r.Money >= need) o.Add(C("lend", $"I could lend you {D(need)} for the truck."));
                    o.Add(C("apples", "Just an apple."));
                    return P("novak", hello, o.ToArray());
                case "lend":
                    int amount = r.LoanNeeded(g);
                    if (!r.Lend("grocery", amount)) return P("novak", "No, no. I cannot take it.");
                    return P("novak", $"You would do that? {D(amount)}... I pay you back {D(r.Loans["novak"].Owed)} in two nights, with something for your trouble. I promise.");
                case "repay":
                    int back = r.CollectLoan("novak");
                    if (back == 0) return P("novak", "Not yet. If I pay you tonight, the truck does not come. Tomorrow, I swear it.");
                    return P("novak", r.Loans.ContainsKey("novak") ? $"Here, {D(back)} of it. The rest when the till allows." : $"{D(back)}, all of it, as I said. You are an honest crook, Mr. Mercer.");
                case "protection":
                    if (paidHow != null) return P("novak", "I paid already tonight!");
                    return P("novak", "Again? Business is terrible. Nobody has money, the Depression...",
                        C("ask", "Everybody's got troubles. Pay up and you won't have mine."), C("lean", "(Sweep a row of tins off the shelf.)"));
                case "ask":
                    if (paidHow != null) return P("novak", "I paid already tonight!");
                    int got = r.Collect("grocery", false);
                    if (got == 0) return P("novak", "I have nothing. If I pay you, the truck does not come tomorrow, and then I have nothing forever.");
                    if (got < g.Protection) return P("novak", $"{D(got)}. That is all; the rest is for the driver in the morning.");
                    return P("novak", $"Here. {D(got)}. My wife will kill me. Same as always, yes? Same as always.");
                case "lean":
                    if (paidHow != null) return P("novak", "I paid already tonight!");
                    int took = r.Collect("grocery", true);
                    if (took == 0) return P("novak", "Take what? The till is empty! Look!");
                    return P("novak", grateful ? $"{D(took)}. After what you did for me... take it. I say nothing to nobody." : $"Take it! {D(took)}, everything, take it and go!");
                case "apples": return P("novak", "Take one. Take one and go, please. On the house.");
            }
            return null;
        }

        Page Lindqvist(string step)
        {
            var job = r.Job;
            switch (step)
            {
                case "hello":
                    var o = new List<Choice> { C("back", "Is Eddie in the back?"), C("rope", "Just looking at the rope.") };
                    // Rourke's job: who has been squeezing him, and his money
                    if (job.Stage == RourkeJob.Stages.Accepted && !job.KnowsCulprit) o.Insert(0, C("job_ask", JobLines.Answer("lindqvist_ask")));
                    if (job.Recovered > 0 && job.MoneyWent == "" && r.Money >= job.Recovered) o.Insert(0, C("job_return", string.Format(JobLines.Answer("lindqvist_return"), D(job.Recovered))));
                    if (job.Outcome != "")
                        return JobPage(job.Outcome switch { "deal" => "lindqvist_deal", "killed" => "lindqvist_killed", _ => "lindqvist_rid" }, o.ToArray());
                    if (job.KnowsCulprit && job.FightLostNight >= 0) return JobPage("lindqvist_waiting", o.ToArray());
                    return P("lindqvist", "Lindqvist Hardware. Nails, paint, rope. Something else, maybe?", o.ToArray());
                case "job_ask":
                    job.Learn("culprit");
                    return JobPage("lindqvist_tells").Do("job", "learned");
                case "job_return":
                    job.ReturnMoney(r);
                    return JobPage("lindqvist_returned").Do("job", "returned");
                case "back": return P("lindqvist", "Through the door. Knock first. And I didn't see you.");
                case "rope": return P("lindqvist", "Good rope. Holds anything. I don't ask what.");
            }
            return null;
        }

        Page Eddie(string step, TalkContext x)
        {
            string price = D(Rackets.AmmoPrice);
            switch (step)
            {
                case "hello":
                    var eo = new List<Choice> { C("wares", "Let's see what you've got.") };
                    if (r.Loan.Out) eo.Add(C("give_back", "Here's your Thompson back. Not a scratch on her."));
                    if (r.Job.KnowsCulprit && !r.Job.Learned.Contains("tip") && r.Job.Outcome == "") eo.Add(C("job_lefty", JobLines.Answer("eddie_lefty")));
                    if (r.Loan.Overdue(r.Night))
                        return P("eddie", $"Dimes. {r.Night - r.Loan.Since} nights you've had my chopper. I got customers asking, and I got a deposit that ain't worth the trouble. Bring her home.", eo.ToArray());
                    return P("eddie", "Well, if it ain't the Copper Owl's errand boy. Pull up a chair. Don't touch the crate.", eo.ToArray());
                case "give_back":
                    if (!r.Loan.Out) return P("eddie", "Give back what? You been drinking Sal's rye again?");
                    int back = r.ReturnThompson();
                    return P("eddie", $"Let's see... she's been working. Fine - what you do on your own time is your business. {D(back)} back, I keep the buck for my trouble.").Do("thompson", "returned");
                case "job_lefty":
                    r.Job.Learn("tip");
                    return JobPage("eddie_tip").Do("job", "tip");
                case "wares":
                    var p = P("eddie", "You want something that'll make a noise, or something that'll finish an argument?", C("ammo", $"A box of .45 rounds. ({price} for {Rackets.AmmoBox})"), C("heavy", "Got anything heavier?"));
                    p.Voice = "voice/eddie_sales";
                    return p;
                case "heavy":
                    if (r.Loan.Out) return P("eddie", "You got the heaviest thing I own under your coat already.");
                    return P("eddie", "A Thompson costs more than you make in a year, kid. I don't sell her. But I rent her out, to fellas I know. Five bucks down. Bring her back and you get four of it. Two spare sticks of twenty go with her, and she don't come back empty-handed into my shop with my name on her - understood?",
                        C("borrow", $"I'll take her. ({D(GunLoan.Deposit)} deposit)"), C("bye", "Not tonight."));
                case "borrow":
                    if (r.Loan.Out) return P("eddie", "You got her already.");
                    if (!r.BorrowThompson()) return P("eddie", "Five bucks down, I said. Come back when your pockets jingle.");
                    return P("eddie", "There she is. Twenty in the stick, forty more in your coat. She climbs when you hold the trigger, so short bursts. And Dimes - she's a loan. She comes back to me. (2 takes the Thompson in hand, 1 the .45.)").Do("thompson", "lent");
                case "ammo":
                    if (r.Get("eddie").Stock <= 0) return P("eddie", "Crate's empty. My fella brings a box a day; come back tomorrow night.");
                    if (r.Money < Rackets.AmmoPrice) return P("eddie", "Money first, pal. This ain't the Salvation Army.");
                    int k = r.BuyAmmo(x.Spare);
                    if (k == 0) return P("eddie", "You're carrying enough lead to sink a rowboat already.");
                    var sold = P("eddie", $"{k} rounds of .45, still in the paper. {price}. Don't say where you got 'em.");
                    sold.Rounds = k;
                    return sold;
            }
            return null;
        }

        static Page Bird(string step, TalkContext x)
        {
            var secrets = C("secrets", "Heard any good secrets lately?");
            var song = C("song", "That song. Who's it for?");
            var bye = C("bye", x.SetOver ? "Goodnight, Bird." : "Go on, finish your number.");
            Page p;
            switch (step)
            {
                case "hello":
                    if (x.Interrupted)
                    {
                        const string cut = "Well, well, Mercer. Ever heard of waiting till a lady finishes her song, sweetheart? Ah, forget it. What do you want?";
                        p = x.FirstMeeting ? P("bird", cut, C("who", "Sorry, sweetheart. Do I know you?")) : P("bird", cut, secrets, song, bye);
                        p.Voice = "voice/bird_interrupted";
                        return p;
                    }
                    if (x.FirstMeeting) goto case "who";
                    return P("bird", x.SetOver ? "The set's over, Mercer. What is it?" : "Make it quick, Mercer. The band won't wait all night.", secrets, song, bye);
                case "who":
                    p = P("bird", "They call me the Bird. Don't ask why, honey. I've been singing at the Copper Owl long enough to know everybody's secrets. And believe me, some of them are worth a whole lot more than the drinks.", secrets, song, bye);
                    p.Voice = "voice/bird_greeting";
                    return p;
                case "secrets": return P("bird", "Secrets cost more than a drink, Mercer. Come back when you're buying the bottle.", song, bye);
                case "song": return P("bird", "'Leave the Lights Low.' It's for whoever's still sitting there at closing time. Most nights that's Rourke.", secrets, bye);
            }
            return null;
        }

        static Page Bed(string step, TalkContext x)
        {
            var clock = x.Clock;
            Page Sleep(string until, string text) { var p = Tell("bed", text); p.Sleep = until; return p; }
            switch (step)
            {
                case "sleep_evening": return Sleep("evening", "You hang up your hat, pull the blind and sleep like the dead.");
                case "sleep_morning": return Sleep("morning", "You set the alarm clock for eight and turn your face to the wall.");
                case "sleep_noon": return Sleep("noon", "You pull the blind and tell yourself noon. The El rattles you under.");
            }
            string period = clock.Period, line = $"Only {clock.Text}. The night's still young out there.";
            if (period == "dawn" || (period == "night" && clock.Hour is >= 3f and < 12f)) line = "The sky's going grey over the El. Time to turn in.";
            else if (period is "morning" or "afternoon") line = $"Daylight round the edges of the blind. {clock.Text}, and the city's at work.";
            else if (clock.IsLate) line = $"{clock.Text}. Your eyes are full of sand.";
            var o = new List<Choice>();
            foreach (var until in new[] { "morning", "noon", "evening" })
            {
                float wake = WakeMinute(clock.Minute, until);
                int hours = Mathf.RoundToInt((wake - clock.Minute) / 60f);
                if (until != "evening" && hours > 20) continue;
                o.Add(C("sleep_" + until, $"Sleep till {until}. ({GameClock.TextOf(wake)}, {(hours <= 1 ? "about an hour" : hours + " hours")})"));
            }
            o.Add(C("bye", "Not yet."));
            return Tell("bed", line, o.ToArray());
        }

        /// <summary>The next 8 AM, noon or 7:30 PM after this minute of the night's clock.</summary>
        public static float WakeMinute(float now, string until)
        {
            float at = until == "morning" ? 8 * 60 : until == "noon" ? 12 * 60 : GameClock.StartMinute;
            while (at <= now + 1) at += 1440f;
            return at;
        }
    }
}
