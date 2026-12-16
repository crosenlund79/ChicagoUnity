using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U003: the talk of Rourke's Lindqvist job and of the law, carried over from the original (conversations.gd _rourke,
    /// _lefty, _job_page; underworld_talk.gd _beat). The words are the original's; only the arrest is new to the port.
    /// </summary>
    public partial class Conversations
    {
        /// <summary>A line of the job as a page, with its performance tag.</summary>
        static Page JobPage(string id, params Choice[] choices)
        {
            var (who, tone, text) = JobLines.Lines[id];
            var page = P(who, text, choices);
            page.Tone = tone == "" ? null : tone;
            return page;
        }

        /// <summary>The job's answer on Rourke's page (it takes the place of "How's business?"), or null.</summary>
        Choice RourkeJobOption()
        {
            var job = r.Job;
            if (!job.RourkeHasBusiness(r.Night)) return null;
            return job.Stage switch
            {
                RourkeJob.Stages.NotOffered or RourkeJob.Stages.Offered => C("job_offer", JobLines.Answer("job_offer")),
                RourkeJob.Stages.Accepted or RourkeJob.Stages.Resolved => C("job_report", JobLines.Answer("job_report")),
                _ => null
            };
        }

        List<Choice> JobReportOptions()
        {
            var job = r.Job;
            string truth = job.Outcome != "" ? JobLines.Answer("truth_" + job.Outcome) : "";
            if (job.MoneyWent == "lindqvist") truth += " " + JobLines.Answer("truth_returned");
            var o = new List<Choice>();
            foreach (var id in job.ReportOptions())
            {
                string text = id switch
                {
                    "job_truth" => truth,
                    "job_truth_hand" => string.Format(JobLines.Answer(id), truth, D(job.Recovered)),
                    "job_truth_keep" => string.Format(JobLines.Answer(id), truth),
                    _ => JobLines.Answer(id)
                };
                o.Add(C(id, text));
            }
            return o;
        }

        /// <summary>Rourke's pages of the job, or null when the step is not the job's.</summary>
        Page RourkeJobPage(string step, TalkContext x)
        {
            var job = r.Job;
            switch (step)
            {
                case "job_offer":
                    if (job.Offer(r, x.LeftyDead) == "moot") return JobPage("moot");
                    return JobPage("offer", C("job_accept", JobLines.Answer("job_accept")), C("job_postpone", JobLines.Answer("job_postpone")), C("job_decline", JobLines.Answer("job_decline")));
                case "job_accept": return JobPage(job.Accept(r)).Do("job", "accepted");
                case "job_postpone": return JobPage(job.Postpone(r)).Do("job", "postponed");
                case "job_decline": return JobPage(job.Decline(r)).Do("job", "declined");
                case "job_report": return JobPage("waiting", JobReportOptions().ToArray());
                case "job_working": case "job_handled": case "job_truth": case "job_truth_hand": case "job_truth_keep":
                    var (lines, reward) = job.Report(step, r);
                    var page = P("rourke", string.Join(" ", lines.Select(JobLines.Text))).Do("job", "reported").Do("reward", reward.ToString());
                    page.Tone = JobLines.Tone(lines[0]);
                    return page;
            }
            if (step == "hello" && job.RourkeNews != "")
            {
                string news = job.TakeRourkeNews();
                var o = RourkeJobOption();
                return o != null ? JobPage(news, o) : JobPage(news);
            }
            return null;
        }

        List<Choice> LeftyChoices(int night, bool withTalk = true)
        {
            var job = r.Job;
            var o = new List<Choice>();
            if (withTalk) o.Add(C("job_talk", JobLines.Answer("lefty_confront") + " " + JobLines.Answer("lefty_talk")));
            if (job.BluffCalledNight != night) o.Add(C("job_threaten", JobLines.Answer("lefty_threaten")));
            if (job.LeftyFights(night)) o.Add(C("job_fight", JobLines.Answer("lefty_fight")));
            return o;
        }

        /// <summary>Lefty Moran on his corner outside Doyle's Garage.</summary>
        Page Lefty(string step, TalkContext x)
        {
            var job = r.Job;
            int night = r.Night;
            switch (step)
            {
                case "hello":
                    if (job.Outcome != "" && job.Outcome != "killed") return JobPage("lefty_after_" + job.Outcome);
                    if (job.CanConfront) return JobPage(job.FightLostNight >= 0 ? "lefty_after_lost" : "lefty_open", LeftyChoices(night).ToArray());
                    return P("lefty", "Keep walking, pal. This corner's spoken for.", C("who", "Spoken for by who?"), C("bye", "Sure. Nice hat."));
                case "who":
                    return P("lefty", "Lefty Moran. North Side. I don't take Rourke's money and I don't drink in his club. You want trouble, Mercer, you know where the garage is.");
                case "job_talk":
                    if (!job.LeftyTalks) return JobPage("lefty_no_talk", LeftyChoices(night, false).ToArray());
                    return JobPage("lefty_why", C("job_deal", JobLines.Answer("lefty_deal")), C("job_money", JobLines.Answer("lefty_money")));
                case "job_deal":
                    job.Record("talk", "deal", night);
                    job.Resolve("deal", r);
                    return JobPage("lefty_deal").Do("job", "settled");
                case "job_money":
                    job.Record("talk", "refused", night);
                    return JobPage("lefty_no_money", LeftyChoices(night, false).ToArray());
                case "job_threaten":
                    if (job.ThreatWorks(x.GunOut, x.DannyWorst, x.LeftyHurt))
                    {
                        job.Record("threat", "worked", night);
                        job.Resolve("backed_down", r);
                        return JobPage("lefty_folds").Do("job", "settled");
                    }
                    job.BluffCalledNight = night;
                    job.Record("threat", "called", night);
                    return JobPage(x.DannyWorst >= BodyCondition.Wounded ? "lefty_calls_bluff_hurt" : "lefty_calls_bluff", LeftyChoices(night, false).ToArray());
                case "job_fight":
                    if (!job.LeftyFights(night)) return JobPage("lefty_no_fight", LeftyChoices(night, false).ToArray());
                    return JobPage("lefty_fight", C("bye", "(Raise your fists.)")).Do("fight", "lefty");
                // after the fistfight (the game sends these when it is done)
                case "job_fight_won":
                    job.Record("fight", "won", night);
                    job.Resolve("beaten", r);
                    return JobPage("lefty_beaten").Do("job", "settled");
                case "job_fight_lost":
                    job.LostFight(r);
                    return JobPage("lefty_won");
            }
            return null;
        }

        /// <summary>A word with a district's beat copper in the street (underworld_talk.gd _beat): a night's blind eye or a week's.</summary>
        Page Beat(string district, string step)
        {
            var c = r.Underworld;
            int n = r.Night;
            string who = "beat:" + district;
            string disp = Corruption.Disposition(district);
            Page Say(string text, params Choice[] choices) { var p = P(who, text, choices); p.Speaker = Corruption.BeatName(district); p.Told = true; return p; }
            switch (step)
            {
                case "hello":
                    if (c.LooksAway(district, n))
                    {
                        var week = c.Active(who, n) && c.Arrangements[who].PaidUntil - n <= 2 ? new[] { C("week", $"Here's the week. ({D(c.Price(who))})") } : new Choice[0];
                        return Say("\"Mercer. Quiet night. Let's keep it that way.\"", week);
                    }
                    if (c.TrustOf(who) <= -2) return Say("\"Move along, Mercer. I remember you.\"");
                    string line = disp switch
                    {
                        "honest" => "\"Evening. Help you with something?\"",
                        "frightened" => "\"Evening.\" He glances up the street before he looks at you.",
                        "opportunist" => "\"Evening, Mercer. Cold enough for you?\"",
                        "kept" => "\"Evening. Lot of traffic at the Bohemia tonight.\"",
                        "rourke" => "\"Mercer. How's the big fella?\"",
                        _ => "\"Evening.\""
                    };
                    return Say(line, C("dinner", "Buy yourself a dinner, officer. ($5)"), C("regular", $"How about a regular understanding? ({D(c.Price(who))} a week)"));
                case "dinner":
                case "regular":
                    string why = c.Refusal(district);
                    if (why == "honest")
                    {
                        c.RefusedBy(district, n);
                        return Say("\"Put that away before I decide I saw it. I'll be remembering your face, Mercer.\"").Do("heat").Do("case");
                    }
                    if (why == "scared") return Say("\"Not tonight. The sergeant's been asking questions up and down the beat.\"");
                    if (why == "hot") return Say("\"With the precinct looking at you? Nobody on this force will be seen taking your money now.\"");
                    int cost = step == "dinner" ? Corruption.Square : c.Price(who);
                    if (r.Money < cost) return Say("\"Generous. Come back when you've got it.\"");
                    r.Money -= cost;
                    if (step == "dinner") c.SquareFor(district, n);
                    else { c.PayWeek(who, n); c.Write(n, $"{Corruption.BeatName(district)}: {D(cost)} a week to look the other way."); }
                    if (disp == "rourke") r.Memory.Remember("rourke", "bought_copper", n);
                    r.Rumours.Start("squared", "police", n, "in the " + district);
                    string thanks = disp switch
                    {
                        "kept" => "\"Madame's man already sees to me. But a fella can have two friends.\"",
                        "rourke" => "\"Sure. Rourke'll hear I'm your friend too - that's how it works out here.\"",
                        "frightened" => "He takes it without looking at it. \"I never saw you.\"",
                        _ => "\"Much obliged. I'm a little short-sighted at night.\""
                    };
                    return Say(thanks).Do("case");
                case "week":
                    int cost2 = c.Price(who);
                    if (r.Money < cost2) return Say("\"Short this week? So's my eyesight, Mercer.\"");
                    r.Money -= cost2;
                    c.PayWeek(who, n);
                    c.Write(n, $"You paid {Corruption.BeatName(district)} another week: {D(cost2)}.");
                    return Say("\"Next week it's a little more. Coal's gone up.\"").Do("case");
            }
            return null;
        }

        /// <summary>
        /// U003, new to the port (the original's copper only stopped beside Danny, "no arrests yet"): the copper has his hand
        /// on Danny's collar. Go quietly, or try the same money that buys his blind eye on the beat; running is done with the feet.
        /// </summary>
        Page Arrest(string district, string step)
        {
            var c = r.Underworld;
            string who = "beat:" + district;
            Page Say(string text, params Choice[] choices) { var p = P(who, text, choices); p.Speaker = Corruption.BeatName(district); p.Told = true; p.Choices.RemoveAll(k => k.Id == "bye"); return p; }
            switch (step)
            {
                case "hello":
                    var o = new List<Choice> { C("quiet", "(Go quietly.)") };
                    if (r.Money >= Corruption.Square * 2) o.Add(C("bribe", $"There's {D(Corruption.Square * 2)} in it if you were looking the other way."));
                    o.Add(C("run", "(Twist free and run for it.)"));
                    return Say("\"That'll do, Mercer. You're coming with me.\"", o.ToArray());
                case "quiet": return Say("\"Sensible.\" The cuffs go on, and he walks you to the call box.", C("taken", "(Go with him.)")).Do("arrest", "taken");
                case "run": return null;   // the game lets go of him
                case "bribe":
                    string why = c.Refusal(district);
                    if (why == "")
                    {
                        r.Money -= Corruption.Square * 2;
                        c.SquareFor(district, r.Night);
                        r.Rumours.Start("squared", "police", r.Night, "in the " + district);
                        return Say("He looks up the street and down it, and the money's gone. \"Get lost, Mercer. I never had you.\"", C("free", "(Walk away.)")).Do("arrest", "bribed");
                    }
                    c.AddHeat(.5f);
                    return Say(why == "honest" ? "\"Bribing an officer, too. Keep talking, Mercer.\"" : "\"Not tonight, Mercer. Not with the whole precinct looking.\"", C("quiet", "(Go quietly.)"), C("run", "(Twist free and run for it.)"));
                case "free": return null;
                case "taken": return null;
            }
            return null;
        }
    }
}
