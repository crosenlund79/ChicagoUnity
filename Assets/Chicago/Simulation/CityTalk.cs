using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// The people beyond Riverside: the yards, Halloran Square, Canal Market and Lincoln Terrace, and Madame Lavigne's
    /// house. Their words are the original's. What hangs on work that is not in the game yet (the freight, the market's
    /// insurance man, the police and their envelopes) stays unsaid.
    /// </summary>
    public partial class Conversations
    {
        static readonly string[] MarketTalk =
        {
            "\"The El's last train goes at twenty to two. After that you hear the barges knock on the canal all night, like somebody wants to be let in.\"",
            "\"Father Wiśniewski is collecting for a new bell. The old one cracked in the cold of twenty-nine, like everything else.\" She drops a nickel in her own jar, for luck.",
            "\"The baths on Canal Street stay open all night for the men off the late shift. And for some men who aren't off any shift,\" she says, and won't say more.",
            "\"Hrabal's boy has gone to work for the Belvedere's kitchen. Two dollars more a week and a white jacket. His mother lit a candle anyway.\""
        };
        static readonly string[] LanternTalk =
        {
            "\"Two men from the stockyards ate here at eleven and paid with a twenty. Nobody pays a chop suey with a twenty unless he wants the whole street to know he has one.\"",
            "\"The Paradise's bandleader eats here after the last set. Tonight he says the hostesses had their tips counted - by a man who doesn't work there.\"",
            "\"The market master's clerk had the egg foo young and cried into it. Somebody has been collecting the stall fees before he gets to them.\"",
            "\"A gentleman from Lincoln Terrace came down here in a Pierce-Arrow for my spare ribs. He sent the driver in. The driver ate two plates first.\""
        };
        static readonly string[] Shelves =
        {
            "A cornet with a dented bell, a set of false teeth in a jar, eleven wedding rings in a velvet tray, a policeman's whistle. \"The whistle,\" Feld says, \"is not for sale.\"",
            "A Philco radio, three overcoats with the labels cut out, a christening mug, a typewriter missing its Q. \"Nobody in this neighbourhood needs a Q,\" Feld says.",
            "A saxophone in a velvet case, a pair of opera glasses, a box of somebody's medals from the Argonne. Feld turns the medals face down when he sees you looking."
        };
        static readonly string[] Upstairs =
        {
            "\"Room 902 has its drapes drawn: Judge Harlan Voss of the Municipal Court, who is not to be disturbed, and a young lady who is his niece. He has a great many nieces.\"",
            "\"The Mayor's campaign treasurer has the corner suite. He pays in cash, he tips in cash, and twice a week men come up the side stairs with more of it.\"",
            "\"Three gentlemen from Detroit on the seventh floor. They don't take their hats off in the lift and they don't use the front door. I mention it only because you asked.\"",
            "\"A man from the State's Attorney's office, drinking the hotel's coffee as if it were evidence. He asked after you people, in a general way.\""
        };
        static readonly (string name, string says)[] Hostesses =
        {
            ("Fay", "\"You dance like a man who's carrying something heavy,\" she says. \"In your pocket, I mean.\""),
            ("Lottie", "\"Don't look at the door,\" she says, \"look at me. That's what the ten cents is for.\""),
            ("Irene", "She hums along with the band and steers you clear of a broker with two left feet. \"Regular customer,\" she says. \"Pays for three dances and stands on all of them.\"")
        };
        static readonly string[] Tunes = { "Two Bits a Dance", "Blue Canal", "Lake Shore Shuffle", "Paradise After Midnight" };
        static readonly HashSet<string> Recorded = new()
        {
            "gus hello", "gus upstairs", "odette hello", "odette house", "lottie hello", "lottie how", "lottie stay", "clara hello", "clara selling", "malloy hello", "nell hello", "nell road"
        };
        const int Coffee = 5, Meal = 25, Ticket = 10, Tune = 5, Tip = 100, FeldBox = 375;

        static Page Tell(string who, string text, params Choice[] choices)
        {
            var p = P(who, text, choices);
            p.Told = true;
            return p;
        }

        string Night(string[] lines) => lines[(r.Night - 1) % lines.Length];
        static Choice[] But(List<Choice> all, string id) => all.Where(c => c.Id != id).ToArray();

        Page Elsewhere(string who, string step, TalkContext x)
        {
            switch (who)
            {
                case "pettibone": return Vet(step, x);
                case "dutch": return Tell(who, "\"Coffee's a nickel, pie's a dime. Nothing else tonight, mister.\"");
                case "feeney": return Tell(who, "\"Tonight at nine and eleven, 'Gentlemen of the Night'. Fifteen cents, mister, and worth every one.\"");
                case "leon": return P(who, "Hartmann's got their radios. If I ever need a problem carried, I know where you drink.");
                case "walt": return P(who, "Shed's closed to visitors, pal. Company rules - which this week we're keeping real careful.");
                case "heeler": return Heeler(step, x);
                case "nightclerk": return NightClerk(step, x);
                case "steward": return Steward(step);
                case "quilty": return Quilty(step);
                case "hrabal": return Hrabal(step, x);
                case "dvorak": return Dvorak(step, x);
                case "chu": return Chu(step, x);
                case "feld": return Feld(step, x);
                case "pratt": return Pratt(step, x);
                case "ruby": return Ruby(step, x);
                case "bandleader": return Bandleader(step);
                case "kaz":
                    return step == "business"
                        ? Tell(who, "\"The market's a dangerous place, friend. Fires. Breakages. Carts that tip over in the night.\" He taps his cigar into the soy sauce. \"Insurance. Fifty cents a stall, Saturdays. Cheaper than a fire.\"")
                        : Tell(who, "A heavy man in a good coat, a plate of egg foo young and a cigar going at once. \"Kaz Wrobel. And you're Rourke's boy from Riverside, the one who goes about in other people's business.\" He pushes a chair out with his foot. \"Sit, if you're sitting.\"", C("business", "How's business?"));
            }
            var p = House(who, step) ?? OnTheFloors(who, step, x) ?? Below(who, step, x);   // U006: and who lives and works on the floors; U007: and under the streets
            if (p != null && Recorded.Contains(who + " " + step)) p.Voice = "voice/underworld/" + who + "_" + Slug(Spoken(p.Text));
            return p;
        }

        /// <summary>What is inside the quotation marks; the rest is told, not said.</summary>
        static string Spoken(string text)
        {
            var parts = text.Split('"');
            return string.Join(" ", parts.Where((_, i) => i % 2 == 1));
        }

        /// <summary>The words as a file name, as the recordings were named.</summary>
        static string Slug(string text)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in text.ToLowerInvariant())
                if (c is >= 'a' and <= 'z' or >= '0' and <= '9') b.Append(c);
                else if (b.Length > 0 && b[^1] != '_') b.Append('_');
            return (b.Length > 48 ? b.ToString(0, 48) : b.ToString()).Trim('_');
        }

        // ------------------------------------------------------------------ Riverside's doctor, Halloran Square's offices

        /// <summary>
        /// Doc Pettibone, the vet on Pruitt Street (the original's _vet, its words kept): a visit and each wound by how bad it
        /// is, cash first. U004: the worst of it only (cheaper; the grazes are left to sleep), words for how long Danny waited,
        /// and the dog in the kennel.
        /// </summary>
        Page Vet(string step, TalkContext x)
        {
            int price = x.Treatment, worst = x.Wounds;
            switch (step)
            {
                case "patch":
                case "worst":
                {
                    int cost = step == "worst" ? x.WorstTreatment : price;
                    if (cost <= 0) return P("pettibone", "Nothing to patch.");
                    if (r.Money < cost) return P("pettibone", "Cash first, Mr. Mercer. Even the horses pay up front.");
                    r.PayDoctor(cost);
                    var done = step == "worst"
                        ? P("pettibone", "There. The holes are closed. The scrapes you can sleep off - I'm not charging a man for a scraped knee.")
                        : P("pettibone", "Hold still... there. All of it, head to foot. Same thing I tell a bulldog: no running for a week. You won't listen either.");
                    return done.Do(step == "worst" ? "treat_worst" : "treat", cost.ToString());
                }
                case "horses":
                    return P("pettibone", "A bullet's a bullet, son. Goes into a horse much the same as a hoodlum. The horse holds still better.", Dog(x));
                case "dog":
                    return x.ReadPepik
                        ? P("pettibone", "Brown mutt, a cab driver brought him in from Canal Market. Won't answer to a thing I call him. Eats like a precinct captain.", C("pepik", "Try \"Pepik\"."))
                        : P("pettibone", "Brown mutt, a cab driver brought him in from Canal Market. Won't answer to a thing I call him. Eats like a precinct captain.");
                case "pepik":
                    if (!FoundPepik) r.Memory.Remember("pettibone", "favour", r.Night, "pepik");
                    return Tell("pettibone", "\"Pepik?\" The dog's head comes up and his tail starts going like a bandleader's arm. Pettibone stares at you. \"Well, I'll be. I'll send word to the market in the morning. You're full of surprises, Mercer.\"");
            }
            if (price <= 0)
                return P("pettibone", "Dogs, cats, the odd dray horse - and fellas who can't go to County. You look healthy as a horse, Mercer. Healthier than most of my horses.",
                    C("horses", "You really patch up gangsters, Doc?"), Dog(x));
            string greet = x.Dressed ? "That was a field dressing, Mercer - I had you on the table ten minutes. Up again, and I'll do the job right."
                : worst >= BodyCondition.Critical ? "Lie down before you fall down. Now. Don't argue with me, I've put down bigger animals than you."
                : x.Untreated > 0 ? "You waited. Of course you waited. Smell that? That's a night of not coming to me. Up on the table."
                : "Up on the table. Let's see what they did to you this time.";
            var choices = new List<Choice> { C("patch", $"Patch me up, Doc. ({D(price)})") };
            if (x.WorstTreatment > 0 && x.WorstTreatment < price) choices.Add(C("worst", $"Just the worst of it. ({D(x.WorstTreatment)})"));
            choices.Add(C("horses", "You really patch up gangsters, Doc?"));
            return P("pettibone", greet, choices.ToArray());
        }

        bool FoundPepik => r.Memory.Entries.TryGetValue("pettibone", out var l) && l.Any(e => e.Note == "pepik");
        Choice Dog(TalkContext x) => FoundPepik ? C("bye", "So long, Doc.") : C("dog", "Whose dog is that?");

        static Page Heeler(string step, TalkContext x) => step switch
        {
            "ward" => P("heeler", "Martin J. Doran runs it, the way his father did. A turkey at Christmas, coal when it's cold, and everybody votes. You're Rourke's boy, ain't you? Mr. Rourke and the alderman understand each other. Let's all keep it that way.", C("list", "What's keeping you up?")),
            "list" => P("heeler", "The spring list for Streets and Sanitation. Who gets a shovel and who gets a handshake. Some of these fellas even live in the ward.", C("ward", "Who runs this ward, then?")),
            _ => P("heeler", x.Clock.Hour < 6 ? "You're up late. So am I - forty men want twelve shovels with the street department, and every one of 'em swears his whole family votes."
                : "Office is shut, friend. The alderman's back Tuesday. 'Course, if it's a job with the city, a box for your mother or a cousin in the lockup, I'm the fella you want.", C("ward", "Who runs this ward, then?"), C("list", "Busy night?"))
        };

        static Page NightClerk(string step, TalkContext x) => step switch
        {
            "upstairs" => P("nightclerk", "The Mayor's office keeps its own hours. I keep the door. You'd want an appointment, and you'd want to be somebody.", C("streetcars", "Then I'll complain about the streetcars.")),
            "streetcars" => P("nightclerk", "Get in line. Third floor, Monday, on the green form - not the blue one, the blue one's for compliments. We don't get many."),
            _ => P("nightclerk", x.Clock.Hour < 6 ? "This hour, mister? You're the third fella tonight come in asking for nobody in particular."
                : "City Hall's closed till nine, mister. The night window's for bail money for the night court, dog licences and complaints about the streetcars. Which is it?", C("upstairs", "Who's working upstairs this late?"), C("streetcars", "The streetcars."))
        };

        static Page Steward(string step) => step switch
        {
            "who" => P("steward", "Precinct captains, a judge who isn't here and a man from the water department who is. They come for the quiet.", C("pour", "Pour me one.")),
            "pour" => P("steward", "The club doesn't serve, sir, not since the Volstead Act. What the gentlemen bring in their own flasks is the gentlemen's own affair.", C("who", "Who are the gentlemen?")),
            _ => P("steward", "Members and their guests, sir. Mr. Rourke's man, isn't it? You may sit in the lounge, but the gentlemen are talking. Hat on, voice down.", C("who", "Who are the gentlemen?"), C("pour", "Pour me one."))
        };

        static Page Quilty(string step) => step switch
        {
            "respects" => P("quilty", "That's the spirit. Remember me in the spring, and tell Mr. Rourke his alderman asked after him.", C("late", "What keeps you up?")),
            "late" => P("quilty", "Coal for the Widow Kerrigan, a job at the pumping station for the Nolan boy, and a letter to the Courier explaining why the holes in Kessler Street are a Republican plot.", C("respects", "I'll let you get on.")),
            _ => P("quilty", "Mercer! Danny Mercer, back in the ward. Sit, sit. Office hours are ten till four, but the ward don't keep office hours. What can your alderman do for you?", C("respects", "Just paying my respects."), C("late", "What keeps you up?"))
        };

        // ------------------------------------------------------------------ Canal Market

        static Page Hrabal(string step, TalkContext x)
        {
            var o = new List<Choice> { C("night", "What's a butcher doing up at this hour?"), C("who_runs", "Who runs things around here?"), C("bye", "Just looking.") };
            return step switch
            {
                "night" => Tell("hrabal", "\"The restaurants want it cut by four, the hotels by five. The Belvedere's chef sends his own boy for the tenderloins, and the boy counts every ounce.\" The cleaver comes down. \"So I count them first.\"", But(o, "night")),
                "who_runs" => Tell("hrabal", "\"The market master has an office upstairs and a book with every stall in it. The ward has its alderman. And lately there's a fellow comes round on Saturdays for stall insurance.\" He spits into the sawdust. \"Insurance against him, I think.\"", But(o, "who_runs")),
                _ => Tell("hrabal", x.New ? "\"Ahoj. You're not from the market. Nobody from the market comes in with clean shoes.\" He wipes the cleaver on his apron and looks you over, slowly, the way he looks at a side of beef."
                    : "\"Back again. You want a chop? No? Then stand where the blood doesn't reach.\"", o.ToArray())
            };
        }

        Page Dvorak(string step, TalkContext x)
        {
            List<Choice> Offers() { var l = new List<Choice>(); if (r.Had("coffee") < 2) l.Add(C("coffee", "A cup of coffee. (5¢)")); l.Add(C("talk", "What's the talk tonight?")); return l; }
            switch (step)
            {
                case "coffee":
                    if (r.Had("coffee") >= 2) return Tell("dvorak", "\"Two cups is enough for anybody. Any more and you'll shake like the El.\"", Offers().ToArray());
                    if (!r.Buy("coffee", Coffee, 2)) return Tell("dvorak", "\"A nickel, darling. Even the priest pays.\"", C("talk", "What's the talk tonight?"));
                    x.Clock.Awake = UnityEngine.Mathf.Max(0, x.Clock.Awake - 40f);
                    return Tell("dvorak", "She pours it black without asking and pushes the sugar at you anyway. It is strong enough to stand a spoon in. The heaviness behind your eyes backs off a step.", Offers().ToArray());
                case "talk": return Tell("dvorak", Night(MarketTalk), But(Offers(), "talk"));
            }
            return Tell("dvorak", x.New ? "A big enamel urn, a row of thick white cups and Mrs. Dvorak behind them in two cardigans. \"Coffee is a nickel. Talk is free, and worth it.\""
                : "Mrs. Dvorak is already reaching for a cup. \"You again. You look like a man who needs it.\"", Offers().ToArray());
        }

        Page Chu(string step, TalkContext x)
        {
            var o = new List<Choice>();
            if (r.Had("meal") < 1) o.Add(C("eat", "A plate of chop suey. (25¢)"));
            o.Add(C("talk", "Heard anything worth hearing?"));
            switch (step)
            {
                case "eat":
                    if (!r.Buy("meal", Meal, 1)) return Tell("chu", "\"Twenty-five cents. The cook is my cousin, but he is not that kind of cousin.\"", But(o, "eat"));
                    return Tell("chu", "A plate comes through the hatch in a cloud of steam - rice, pork, bean sprouts, a sauce the colour of the lanterns. Chu sits down across from you, which he does not do for everybody. " + Night(LanternTalk), C("bye", "Thanks, Henry."));
                case "talk":
                    return r.Had("meal") > 0 ? Tell("chu", Night(LanternTalk), C("bye", "Thanks, Henry."))
                        : Tell("chu", "\"I hear many things. Most of them over a plate of something.\" He taps the menu.", But(o, "talk"));
            }
            return Tell("chu", x.New ? "\"Welcome to the Golden Lantern. Chop suey, egg foo young, tea or tea.\" He smiles like a man who has heard every joke about his menu and laughed at none of them."
                : "\"Mr. Mercer.\" He has never asked your name. \"Your table is free.\"", o.ToArray());
        }

        Page Feld(string step, TalkContext x)
        {
            Choice rounds = C("rounds", "Anything for a .45? ($3.75)"), shelves = C("shelves", "What's on the shelves tonight?");
            switch (step)
            {
                case "rounds":
                    if (r.Had("feld") >= 1) return Tell("feld", "\"One box a night. I'm a pawnbroker, not an arsenal.\"", shelves);
                    int room = Rackets.SpareLimit - x.Spare;
                    if (room <= 0) return Tell("feld", "\"You're carrying enough lead to sink a barge. Come back lighter.\"", shelves);
                    if (!r.Buy("feld", FeldBox, 1)) return Tell("feld", "\"Three seventy-five. Not three seventy-four.\"", shelves);
                    var p = Tell("feld", "He goes into the back and comes out with a box of .45s that smells of somebody's tackle drawer. \"Eddie Lindqvist sells cheaper, I hear. Eddie Lindqvist is asleep.\"", shelves);
                    p.Rounds = UnityEngine.Mathf.Min(room, Rackets.AmmoBox);
                    return p;
                case "shelves": return Tell("feld", Night(Shelves), rounds);
            }
            return Tell("feld", x.New ? "Behind the brass grille a small man in sleeve garters looks up from a watch with its back off. \"A. Feld, Loans. I buy, I sell, I lend. I don't ask and I don't remember. Mostly.\""
                : "Feld doesn't look up from the watch. \"The young man with the heavy coat. What can I not remember for you tonight?\"", rounds, shelves);
        }

        // ------------------------------------------------------------------ Lincoln Terrace

        Page Pratt(string step, TalkContext x)
        {
            Choice who = C("who", "Who's upstairs tonight?"), rourke = C("rourke", "I'm here for Mr. Rourke."), marble = C("bye", "Just admiring the marble.");
            switch (step)
            {
                case "who":
                    if (r.Had("tip") > 0) return Tell("pratt", "\"I believe we've had that conversation, sir. Once a night is discretion. Twice is a habit.\"", rourke, marble);
                    const string no = "\"The Belvedere does not discuss its guests.\" He squares a pen with the edge of the blotter. \"Not for nothing, at least.\"";
                    return r.Money >= Tip ? Tell("pratt", no, C("tip", "(Slide him a dollar.)")) : Tell("pratt", no);
                case "tip":
                    if (!r.Buy("tip", Tip, 1)) return Tell("pratt", "\"Sir.\" Nothing more.", rourke, marble);
                    return Tell("pratt", "The dollar goes under the blotter without his hand seeming to move. " + Night(Upstairs), rourke, C("bye", "Much obliged."));
                case "rourke": return Tell("pratt", "\"Mr. Rourke does not keep rooms here. Mr. Rourke's friends occasionally do, and they use the side door on Astor Street.\" A thin smile. \"So should his employees.\"", who, marble);
            }
            return Tell("pratt", (x.New ? "The night manager looks at your shoes before he looks at your face. " : "The night manager's smile arrives a moment after he does. ")
                + "\"Good evening. The Belvedere's guests are asleep, or would like to be. Is there something the hotel can do for you?\"", who, rourke, marble);
        }

        int TuneNow => r.Tonight.TryGetValue("tune", out int t) ? t : (r.Night - 1) % 2;

        Page Ruby(string step, TalkContext x)
        {
            List<Choice> Offers() { var l = new List<Choice>(); if (r.Had("dance") < 3) l.Add(C("ticket", "A ticket. (10¢)")); l.Add(C("business", "Your place does all right.")); return l; }
            switch (step)
            {
                case "ticket":
                    if (r.Had("dance") >= 3) return Tell("ruby", "\"Three's plenty. The girls have their regulars, and you're not one yet.\"", But(Offers(), "ticket"));
                    if (!r.Buy("dance", Ticket, 3)) return Tell("ruby", "\"A dime, handsome. The stars are free; the girls aren't.\"", But(Offers(), "ticket"));
                    var h = Hostesses[(r.Night + r.Had("dance") - 2) % Hostesses.Length];
                    return Tell("ruby", $"{h.name} takes your ticket and your hand. For four minutes she leads and you follow while the band plays \"{Tunes[TuneNow]}\". {h.says}", Offers().ToArray());
                case "business": return Tell("ruby", "\"The Paradise is a respectable dance academy, mister. The police captain says so every Thursday when he picks up his envelope.\" She snaps the cash box shut. \"Everybody gets an envelope. That's how a place stays respectable.\"", But(Offers(), "business"));
            }
            return Tell("ruby", (x.New ? "A woman in emerald satin with a roll of blue tickets and a cash box. " : "Ruby Marchetti tears a ticket off the roll before you've asked. ")
                + "\"Ten cents a dance, four minutes a dance, hands where the bandleader can see them. You want a ticket, handsome, or are you here to look at the stars?\"", Offers().ToArray());
        }

        Page Bandleader(string step)
        {
            if (step.StartsWith("tune_"))
            {
                int t = step[5] - '0';
                if (r.Money < Tune) return Tell("bandleader", "\"A nickel, pal. Musicians gotta eat.\"");
                r.Money -= Tune;
                r.Tonight["tune"] = t;
                return Tell("bandleader", $"The nickel rings in the cup. He counts the band in and they swing into \"{Tunes[t]}\". The couples on the floor change step.", C("bye", "(Nod.)"));
            }
            var o = new List<Choice>();
            for (int i = 0; i < Tunes.Length; i++) if (i != TuneNow) o.Add(C("tune_" + i, $"\"{Tunes[i]}\". (5¢)"));
            return Tell("bandleader", $"The bandleader leans down from the stand between numbers, mopping his face. \"They're playing '{Tunes[TuneNow]}' over there, it says on the card. Request? A nickel in the cup and we play it like we mean it.\"", o.ToArray());
        }

        // ------------------------------------------------------------------ the Bohemia and the Lantern's corner table

        static Page House(string who, string step)
        {
            Choice upstairs = C("upstairs", "What goes on upstairs?"), how = C("how", "How did you end up here?"), stay = C("stay", "You don't sound like you mean to stay.");
            switch (who + " " + step)
            {
                case "gus hello": return Tell(who, "\"Evening. This is Madame Lavigne's house. You here to spend money, or to talk?\"", C("madame", "I'd like a word with Madame."), upstairs);
                case "gus madame": return Tell(who, "\"Office at the back. Knock first. She doesn't care for surprises - the last man who surprised her is still looking for his teeth.\"", upstairs);
                case "gus upstairs": return Tell(who, "\"What goes on upstairs is between the guests, the girls and Madame. You want to go up, you settle it with her first, and you treat the girls like you'd want your sister treated. Anybody forgets that, I remind him.\"");
                case "odette hello": return Tell(who, "\"Mr. Mercer. Rourke's man, they tell me. Sit. I don't serve drinks in here and I don't give credit.\"", C("house", "What kind of house is this?"));
                case "odette house": return Tell(who, "\"The kind men pay for and pretend not to know about. Clean rooms, a doctor on Thursdays, the girls keep half, and nobody is hurt under my roof. I ran a house on Basin Street for nine years before the reformers came. Chicago is more honest - here they only want to be paid.\"");
                case "lottie hello": return Tell(who, "\"I'm off the clock until somebody settles with Gus. You buying, or just looking at the wallpaper?\"", C("talk", "Just talking."), how, stay);
                case "lottie talk": return Tell(who, "\"Talking's free. Most men don't know what to do with free.\"", how);
                case "lottie how": return Tell(who, "\"Four years taxi-dancing at the Paradise, ten cents a song. Ruby's girls. The Bird and me shared a room on Halsted Street when she was nobody - ask her about the landlady's cat. Here the money's better. Madame keeps the books, so Madame keeps us.\"", stay);
                case "lottie stay": return Tell(who, "\"I owe Madame sixty dollars board. Every week I pay, and every week it's still sixty. My sister has a room in Milwaukee. You give me sixty and I'm on the morning train - and I'll tell you something about Sergeant Malloy that's worth more than that.\"", C("bye", "Not my business."));
                case "mae hello": return Tell(who, "\"I don't talk to men who haven't settled with Gus. Nothing personal.\"", C("madame", "What's Madame like to work for?"));
                case "mae madame": return Tell(who, "\"Fair, for a woman who owns your debts. She pays the doctor and she pays the police. She also remembers every dollar. Don't get ideas about any of us - Gus has a long memory too.\"");
                case "clara hello": return Tell(who, "\"Mr. Mercer. Win, place or show? Or are you after something I don't keep on the board?\"", C("selling", "What are you selling, Clara?"));
                case "clara selling": return Tell(who, "\"Names. Debts. Who owes who, and how badly. Thirty dollars buys you a city official who'd sign anything to keep his job and his wife.\"");
                case "malloy hello": return Tell(who, "\"Mercer. Sit down, you're in my light. I'm not here, by the way. I'm at my sister's in Cicero.\"");
                case "nell hello": return Tell(who, "\"You're the fella who carries Rourke's bag. I've nothing against Rourke. I've nothing against anyone who stays out of my road.\"", C("road", "What's your road, Mrs. Brannigan?"));
                case "nell road": return Tell(who, "\"Canadian rye, off the boats at Calumet, through the yards, into half the glasses on this side of the river. Brannigan drove it for ten years and the Outfit shot him for it. I've driven it for three. The Lantern drinks mine. So should the Bohemia.\"");
            }
            return null;
        }

        // ------------------------------------------------------------------ ordinary rooms

        static readonly HashSet<string> Keepers = new() { "shopkeeper", "counterman", "night clerk", "landlady", "proprietor", "bartender", "sexton" };

        /// <summary>Whoever is in an ordinary building: a word about the place, the talk of the quarter, and no more.</summary>
        public static Page Occupant(string name, string role, string hello, string place, float[] hours, string[] talk, int seed, int night, bool met, string step, bool gun)
        {
            Page Say(string text, params Choice[] c)
            {
                var p = Tell(met || step != "hello" ? name : char.ToUpperInvariant(role[0]) + role[1..], text, c);
                if (c.All(o => o.Id != "bye")) p.Choices[^1] = C("bye", role == "resident" ? "Wrong door. Sorry." : "Never mind.");
                return p;
            }
            if (step == "hello" && gun)
            {
                var wary = Say("\"Mister - mister, put that away. I don't want trouble. Please.\"", C("holster", "(Put it away.)"));
                wary.Choices.RemoveAll(c => c.Id == "bye");
                return wary;
            }
            var offers = new List<Choice> { C("place", "What sort of place is this?") };
            if (role != "resident") offers.Add(C("talk", "What's the talk around here?"));
            bool keeper = Keepers.Contains(role);
            switch (step)
            {
                case "place":
                    string open = hours is not { Length: 2 } ? "We're open all hours." : hours[1] - hours[0] >= 1439 ? "We're open all night." : $"We close at {GameClock.TextOf(hours[1])}.";
                    return Say(keeper ? $"\"{place} {open}\"" : $"\"{place}\"", But(offers, "place"));
                case "talk": return Say(talk.Length == 0 ? "\"Nothing. It's quiet.\"" : $"\"{talk[((seed % talk.Length) + talk.Length + night) % talk.Length]}\"", But(offers, "talk"));
            }
            string[] again = { "Evening.", "Back so soon?", "The usual?" };
            return Say(met && keeper ? $"\"You again. {again[((seed % 3) + 3 + night) % 3]}\"" : hello, offers.ToArray());
        }

        /// <summary>Something to read in an ordinary building.</summary>
        public static Page Reading(string name, string text) => Tell(name, text, C("bye", "Leave it be."));

        // ------------------------------------------------------------------ their hours

        public static System.Func<string, bool> Absent;
        static readonly Dictionary<string, (float from, float until, string words)[]> AwayHours = new()
        {
            // U009: the harbor goes home in shifts
            ["u_lorenz"] = new[] { (1290f, 1890f, "The shipping office is shut. MISS LORENZ, the card says, EIGHT TO HALF PAST NINE, SHIPS PERMITTING.") }, ["u_lyle"] = new[] { (1320f, 1860f, "Lyle has gone home. The night man has the keys and no opinions.") },
            ["u_brody"] = new[] { (1560f, 1860f, "") }, ["u_ruzicka"] = new[] { (1470f, 2040f, "") }, ["u_hanna"] = new[] { (1500f, 1830f, "Hanna Dorsch shuts the canteen from one till half past six.") },
            ["u_moe"] = new[] { (1620f, 2340f, "") }, ["u_hegarty"] = new[] { (1500f, 2160f, "") }, ["u_ingrid"] = new[] { (1500f, 1980f, "Mrs. Solberg is not in her office. The lamp on the desk is still warm.") },
            ["u_keeler"] = new[] { (1380f, 1860f, "") }, ["u_teddy"] = new[] { (1500f, 1860f, "") }, ["u_nils"] = new[] { (1560f, 2100f, "") }, ["u_ada"] = new[] { (1440f, 2040f, "") },
            ["augie"] = new[] { (1800f, 2400f, "Augie opens up at four. The chairs are still on the tables.") },
            ["rourke"] = new[] { (1770f, 2220f, "Rourke doesn't keep his table till one in the afternoon.") },
            ["bird"] = new[] { (1770f, 2580f, "The Bird sings from seven. The bandstand is empty, the piano covered.") },
            ["bandleader"] = new[] { (1770f, 2580f, "The band comes in at seven.") },
            ["nightclerk"] = new[] { (1860f, 2520f, "The night clerk's off till six. The day man has stepped out.") },
            ["leon"] = new[] { (1440f, 1465f, "Leon's at Dutch's counter for his coffee."), (1800f, 2460f, "Leon's off shift. The night dispatcher is back at five.") },
            ["quilty"] = new[] { (1500f, 2040f, "The alderman's office is dark. Office hours from ten, the card on the door says.") },
            ["odette"] = new[] { (1770f, 2340f, "Madame Lavigne sees nobody before three in the afternoon, Gus says.") },
            ["gus"] = new[] { (1770f, 2400f, "") }, ["lottie"] = new[] { (1740f, 2580f, "") }, ["mae"] = new[] { (1740f, 2580f, "") }, ["clara"] = new[] { (1680f, 2460f, "") },
            ["malloy"] = new[] { (1170f, 1320f, ""), (1530f, 2610f, "") }, ["nell"] = new[] { (1170f, 1260f, ""), (1620f, 2610f, "") },
            // U006: the Evening Ledger goes home by turns, and the Bohemia's upstairs guests do sleep
            ["pell"] = new[] { (1560f, 1890f, "The switchboard's dark. Reception opens at half past seven.") },
            ["thorne"] = new[] { (1560f, 2040f, "") }, ["vance"] = new[] { (1500f, 2010f, "") }, ["webb"] = new[] { (1440f, 2040f, "") }, ["whitcomb"] = new[] { (1380f, 1980f, "") }, ["lorne"] = new[] { (1500f, 2100f, "") },
            ["pruett"] = new[] { (1620f, 2100f, "") }, ["nora"] = new[] { (1680f, 2100f, "") }, ["mccrae"] = new[] { (1740f, 2460f, "") }, ["abernathy"] = new[] { (1380f, 1920f, "") }, ["marsh"] = new[] { (1740f, 2280f, "") },
            ["ledger_typist"] = new[] { (1620f, 1920f, "") }, ["brandt"] = new[] { (1800f, 2280f, "") }, ["tibbs"] = new[] { (1920f, 2520f, "") }, ["irina"] = new[] { (1290f, 1590f, "") }
        };

        /// <summary>U011: whether one of the new places' people is not there at this minute.</summary>
        public static System.Func<string, float, bool> OutNow;

        /// <summary>Is somebody with hours of their own in their room now? If not, what the room says about it.</summary>
        public static bool InRoom(string who, float minute, out string words)
        {
            words = "";
            if (Absent != null && Absent(who)) { words = ""; return false; }   // U009: out on something of Danny's, hurt, or held
            if (OutNow != null && OutNow(who, minute)) return false;   // U011: the people of the new places
            if (!AwayHours.TryGetValue(who, out var list)) return true;
            if (minute < 1170f) minute += 1440f;
            foreach (var (from, until, text) in list) if (minute >= from && minute < until) { words = text; return false; }
            return true;
        }
    }
}
