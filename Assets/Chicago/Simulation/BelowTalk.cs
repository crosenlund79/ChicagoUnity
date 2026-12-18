using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U007: who and what Danny meets under the streets - the sewer men, the ticket agents, the man in the grey coat, the
    /// grate at the outfall - and the talk of the smuggling runs (Smuggling): the offer, the pick-up, the hand-over. And
    /// what the people he knows say when the police lean on their place (Intel).
    /// </summary>
    public partial class Conversations
    {
        Smuggling Runs => r.Smuggling;
        Intel Law => r.Intel;
        /// <summary>The run on offer while Danny thinks about it.</summary>
        Smuggling.Run offered;

        static Page Named(Page p, string name) { p.Speaker = name; return p; }

        /// <summary>Somebody or something under the streets; null if it is neither.</summary>
        Page Below(string who, string step, TalkContext x)
        {
            switch (who)
            {
                case "ike":
                    return Named(step == "ike_why"
                        ? Tell(who, "\"Warm. Dry, near enough. Nobody asks for rent.\" He pats the steam pipe like a dog. \"The city men come through Tuesdays. I hear 'em coming a block off.\"")
                        : Tell(who, "An old man in three coats sits up on his bedroll and blinks at your light. \"Mind the pipes, they bite.\"", C("ike_why", "You live down here?")), "Old Ike");
                case "dunne":
                    if (step == "dunne_way") return Named(Tell(who, "\"North, the Wharf Street main takes you to the outfall at Calloway. West through that door's the subway's tail tracks - their side, not mine. Steam main's along the alley behind Marlowe Flats; there's a ladder up by the bins.\" He tamps his pipe. \"And there's men who use it more than I do, nights.\""), "Mick Dunne");
                    return Named(Tell(who, "A sewer man in hip boots, a lantern and an enamel mug on the bench beside him. \"Department of Public Works, overflow chamber number four. You're lost, or you're not, and I'd rather not know which.\"",
                        C("dunne_way", "Which way is which down here?")), "Mick Dunne");
                case "stosh":
                    return Named(Tell(who, Runs.Job?.Pickup == "stosh" && Runs.Taken
                        ? "A big Polish face behind a lantern. \"Kaz sent you.\" It isn't a question. He lifts a parcel in brown paper out of a crate of sawdust."
                        : "A big man on an upturned crate, a lantern at his feet and a thermos in his fist. \"This is a tunnel company tunnel, mister. The tunnel company went broke. So it's nobody's tunnel.\" He doesn't get up."), "Stosh");
                case "greycoat":
                    return Named(Tell(who, Runs.Job?.Recipient == "greycoat" && Runs.Carrying
                        ? "A man in a grey coat, the evening Ledger held up in front of him. He doesn't lower it. \"Set it down by the bench.\""
                        : "A man in a grey coat reading the Ledger on the bench. He turns a page and does not look up."), "The man in the grey coat");
                case "outfall_grate":
                    return Named(Tell(who, Runs.Job?.Pickup == "outfall_grate" && Runs.Taken
                        ? $"Behind the grate, wedged above the water line: {Runs.Current.Qty} cases in oilcloth, roped together. Somebody rowed them in under the quay."
                        : "Through the bars: the river, black and moving, the lights of the far bank on it. A rowboat could come right up to this grate at night and nobody on the quay would see."), "The outfall grate");
                case "chamber_sluice":
                    return Named(Tell(who, "An iron sluice gate on a screw, chained and padlocked at OPEN. Chalked on it: NO 4 - DO NOT CLOSE IN RAIN - M.D."), "The sluice gate");
                case "freight_car":
                    return Named(Tell(who, "A little tunnel company car on its two-foot rails, its sides stencilled CHICAGO TUNNEL CO. - 1909. Somebody has oiled its wheels this year."), "The tunnel car");
            }
            if (who.StartsWith("agent_"))
            {
                const int Fare = 5;
                if (step == "token")
                {
                    if (r.Money < Fare) return Named(Tell(who, "\"A nickel, mister. I can't change a promise.\""), "The ticket agent");
                    r.Money -= Fare;
                    return Named(Tell(who, "A brass token slides out under the glass. \"Through the turnstile and down the stairs. Trains every ten minutes, or near enough.\""), "The ticket agent").Do("token");
                }
                string watched = Law.OpAt("station_" + who.Substring(6)) != null ? " He nods across the hall at a man reading the timetable for the third time. \"Him? Railroad police, or something like it. Been there since six.\"" : "";
                return Named(Tell(who, "The agent behind the brass grille looks up from his roll of tokens. \"Fare's a nickel.\"" + watched,
                    C("token", $"One token. ({D(Fare)})")), "The ticket agent");
            }
            return null;
        }

        // ------------------------------------------------------------------ the runs

        /// <summary>A run's own step (run, run_take, run_no, run_collect, run_give), or null.</summary>
        Page SmugglePage(string who, string step, TalkContext x)
        {
            if (!step.StartsWith("run")) return null;
            var job = Runs.Job;
            switch (step)
            {
                case "run":
                {
                    var k = Smuggling.ByGiver(who);
                    if (k == null || !Runs.Offerable(who, r.Night)) return null;
                    if (HangoutOf(who) is { } own && Law.OpAt(own) != null)
                        return P(who, "Not tonight. There's a man on my corner who's read the same newspaper since six o'clock.");
                    // the police have Feld's buyer: they have a case on the pawnshop strong enough to work it
                    bool sting = k.Recipient == "greycoat" && (Law.CaseAt("pawnshop")?.Evidence ?? 0) >= Intel.Search;
                    offered = Runs.Offer(who, r.Night, sting);
                    string pay = D(offered.Pay);
                    string text = who switch
                    {
                        "feeney" => $"Feeney looks up and down the street. \"A favour, and paid. {offered.Qty} film cans - not film. For Bull Hanley at the Ledger. {pay}.\"",
                        "kaz" => $"Kaz lays his cigar down. \"{offered.Qty} ounces, hospital quality. Stosh has it in the freight tunnel. Abe Feld gets it, Abe Feld pays you, {pay}. Don't open it, don't sample it, don't get stopped.\"",
                        "dutch" => $"Dutch wipes the counter in the same place for a while. \"{offered.Qty} cases came in on the river last night, behind the outfall grate at the end of Calloway. Augie at the Owl wants them. {pay}.\"",
                        "feld" => $"Feld takes off his spectacles. \"A suitcase. {offered.Qty} ounces of something I never saw. A man on the Marlowe Avenue platform, grey coat, reading the Ledger. {pay}.\"",
                        _ => ""
                    };
                    return P(who, $"{text} {Smuggling.Of(offered.Kind).Why}", C("run_take", "I'll carry it."), C("run_no", "Not tonight.")).Do("smuggle", "offered");
                }
                case "run_take":
                {
                    if (offered == null || Runs.Current != null) return P(who, "You've got your hands full already.");
                    Runs.Take(offered);
                    var k = Smuggling.Of(offered.Kind);
                    offered = null;
                    string text = Runs.Carrying ? (who == "feld" ? "He slides a cheap brown suitcase across the counter. It's heavier than it looks." : "A canvas bag changes hands. It's heavier than film.")
                        : $"\"Good. {k.PickupName}.\"";
                    return P(who, text).Do("smuggle", Runs.Carrying ? "carrying" : "taken");
                }
                case "run_no":
                    offered = null;
                    return P(who, "Suit yourself. Somebody else'll want the money.");
                case "run_collect":
                    if (job == null || !Runs.Taken) return null;
                    Runs.Collect();
                    return Named(Tell(who, job.Crate ? "You haul the cases out from behind the bars, rope and all. They clink. Your arms will remember this." : "The parcel goes inside your coat. Stosh is already looking at his thermos again."), who == "stosh" ? "Stosh" : "The outfall grate").Do("smuggle", "collect");
                case "run_give":
                    if (job == null || !Runs.Carrying || job.Recipient != who) return null;
                    if (Runs.Current.Sting)
                        return Named(Tell(who, "He takes the case, opens it an inch and shuts it. Then the Ledger comes down, and there's a badge behind it. \"Federal Narcotics, son. That's far enough.\" Boots on the stairs."), "The man in the grey coat").Do("smuggle", "sting");
                    int paid = Runs.Deliver(r);
                    string done = who switch
                    {
                        "hanley" => "Hanley weighs the bag, grins with half his teeth and pushes a fold of bills into your hand. \"Tell Feeney the night shift thanks him.\"",
                        "feld" => "Feld weighs the parcel on his own scales, twice, and counts out the money like it hurts.",
                        "augie" => "Augie has the cases through to the cellar before the band finishes the number. \"Dutch's? Good. Same again, any time.\"",
                        "greycoat" => "The case goes under the bench; an envelope comes out of the Ledger. The man turns a page.",
                        _ => "The goods change hands, and the money does."
                    };
                    return Named(Tell(who, $"{done} ({D(paid)})"), Names.TryGetValue(who, out var n) ? n : who == "greycoat" ? "The man in the grey coat" : who).Do("smuggle", "deliver");
            }
            return null;
        }

        /// <summary>The run's answers on their ordinary pages: the offer, the pick-up, the hand-over.</summary>
        void SmuggleChoices(string who, string step, Page p, TalkContext x)
        {
            if (step != "hello" || p == null) return;
            var job = Runs.Job;
            if (Smuggling.ByGiver(who) != null && Runs.Offerable(who, r.Night)) Insert(p, C("run", "Got anything that needs carrying?"));
            if (job != null && Runs.Taken && job.Pickup == who) Insert(p, C("run_collect", who == "stosh" ? "Kaz sent me." : "Take the cases."), true);
            if (job != null && Runs.Carrying && job.Recipient == who) Insert(p, C("run_give", who switch { "hanley" => "Feeney sent these.", "feld" => "From Kaz.", "augie" => "Dutch's cases.", _ => "(Set the suitcase down by the bench.)" }), true);
            if (Pressure(who) is { } line) { p.Text += " " + line; p.Voice = null; }
        }

        /// <summary>The place the police would watch to watch them.</summary>
        static string HangoutOf(string who) => who switch
        {
            "augie" or "rourke" or "bird" => "copper_owl", "kaz" => "golden_lantern", "feld" => "pawnshop", "odette" or "malloy" => "bohemia",
            "dunne" or "ike" => "hatch/alley", "hanley" => "ledger", "stosh" => "hatch/garrity", _ => null
        };

        /// <summary>What they say when the police lean on their place; null when nobody is.</summary>
        string Pressure(string who)
        {
            string place = HangoutOf(who);
            if (place == null) return null;
            var op = Law.OpAt(place);
            float heat = Law.Pressure(place);
            if (op == null && heat < Intel.Watch) return null;
            return who switch
            {
                "augie" => op?.Kind == "raid" ? "\"They're coming in tonight, Dimes. I can smell it. Nothing in the cellar that shouldn't be.\"" : "\"There's been a fellow in a brown suit across the street two nights running. Reads the same paper.\"",
                "rourke" => "\"The precinct's taken an interest in my place. Somebody's been careless, and it wasn't me.\"",
                "kaz" => "\"The cops are counting my trucks now. Somebody talks.\" He looks at you a long moment.",
                "feld" => "\"Business is slow. Business is slow because there's a cop in a cheap suit pricing my watches all evening.\"",
                "odette" or "malloy" => "\"Madame says there's a policeman who has taken a room across the street. She says it as if it were a joke.\"",
                "dunne" => "\"Had a detective down here Tuesday. Asked about men with a boat. I told him about the rats.\"",
                "ike" => "\"Somebody's watching the ladder by the bins. Plain clothes. I know a cop's shoes.\"",
                "hanley" => "\"The cops have been round the loading dock asking who works nights. We all work nights.\"",
                "stosh" => "\"There was a light at the Garrity shaft last night that wasn't ours. Tell Kaz.\"",
                _ => null
            };
        }
    }
}
