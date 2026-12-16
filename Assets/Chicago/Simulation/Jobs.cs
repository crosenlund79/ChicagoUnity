using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// Talk about town (the original's Rumours, pure): what one person knows, the people they talk to hear the next night,
    /// one step a night along who actually talks to whom. What Danny does at Novak's reaches Rourke two nights later; what
    /// he does in the club, at once.
    /// </summary>
    public class Rumours
    {
        public static readonly Dictionary<string, string[]> Links = new()
        {
            ["novak"] = new[] { "sal", "augie", "lindqvist", "quilty" },
            ["sal"] = new[] { "novak", "augie", "quilty" },
            ["augie"] = new[] { "sal", "rourke", "eddie", "novak" },
            ["rourke"] = new[] { "augie" },
            ["lindqvist"] = new[] { "novak", "eddie" },
            ["eddie"] = new[] { "lindqvist", "augie" },
            ["lefty"] = new[] { "eddie" },
            ["dutch"] = new[] { "novak" },
            ["feeney"] = new[] { "sal" },
            ["quilty"] = new[] { "sal" },
            ["leon"] = new[] { "dutch" },
            ["walt"] = new[] { "dutch" },
            // U003: a copper's precinct talk reaches the ward through the barber's chair
            ["police"] = new[] { "sal" }
        };

        public class Item
        {
            public int Id, Night, Cents;
            public string Kind, Origin, Text, Business;
            public List<string> Known = new();
        }

        public List<Item> Items = new();
        public int Next = 1;

        public Item Start(string kind, string origin, int night, string text = "", int cents = 0, string business = "")
        {
            var r = new Item { Id = Next++, Kind = kind, Origin = origin, Night = night, Text = text, Cents = cents, Business = business };
            r.Known.Add(origin);
            Items.Add(r);
            return r;
        }

        /// <summary>A night of talk: everyone tells the people they talk to what they knew this morning. Returns who learnt what.</summary>
        public List<(string to, Item rumour)> Spread()
        {
            var learnt = new List<(string, Item)>();
            foreach (var r in Items)
                foreach (var person in r.Known.ToList())
                    if (Links.TryGetValue(person, out var others))
                        foreach (var other in others)
                            if (!r.Known.Contains(other)) { r.Known.Add(other); learnt.Add((other, r)); }
            return learnt;
        }

        public IEnumerable<Item> KnownTo(string person, string kind = "") =>
            Enumerable.Range(0, Items.Count).Reverse().Select(i => Items[i]).Where(r => r.Known.Contains(person) && (kind == "" || r.Kind == kind));

        /// <summary>Old talk is forgotten after a week.</summary>
        public void Forget(int night) => Items.RemoveAll(r => night - r.Night > 7);
    }

    /// <summary>
    /// Rourke's first job for Danny (the original's RourkeJob, M007), pure and saved: somebody has been collecting at
    /// Lindqvist Hardware on Rourke's ground. Rourke offers it at the Copper Owl; Mr. Lindqvist tells who and where (Lefty
    /// Moran, outside Doyle's Garage); Eddie can tell how Lefty fights; Danny settles it by talking, threatening, with his
    /// fists or with a gun, and reports to Rourke, truthfully or not. Rourke judges by what Danny tells him and what
    /// reaches him as talk. Money in cents.
    /// </summary>
    public class RourkeJob
    {
        public enum Stages { NotOffered, Offered, Accepted, Declined, Resolved, Reported, Moot }

        public const int Taken = 3200, Recoverable = 2000, Reward = 1000, KilledReward = 500, MaxPostpones = 3;

        public class Attempt { public int Night; public string How, Result; }
        public class Lie { public string Kind; public int Night; public bool Found, Talked; }

        public Stages Stage;
        public int OfferedNight, Postpones, PostponedNight = -1, ResolvedNight, Recovered, RewardOwed;
        public List<string> Learned = new();
        public List<Attempt> Attempts = new();
        /// <summary>"" | "deal" | "backed_down" | "beaten" | "killed".</summary>
        public string Outcome = "", MoneyWent = "", Told = "", Verdict = "", RourkeNews = "";
        public bool HidMoney, Success, LeftyShot;
        public List<Lie> Lies = new();
        public int FightLostNight = -1, BluffCalledNight = -1;
        int paidNow, paidOffDebt;

        public bool RourkeHasBusiness(int night) => Stage switch
        {
            Stages.NotOffered => true,
            Stages.Offered => PostponedNight != night,
            Stages.Accepted or Stages.Resolved => true,
            _ => RourkeNews != ""
        };

        public string Offer(Rackets r, bool leftyDead)
        {
            if (leftyDead) { Stage = Stages.Moot; return "moot"; }
            if (Stage == Stages.NotOffered) OfferedNight = r.Night;
            Stage = Stages.Offered;
            return "offer";
        }

        public string Accept(Rackets r)
        {
            Stage = Stages.Accepted;
            r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + 2);
            r.Memory.Remember("rourke", "deal", r.Night, "took the Lindqvist job");
            return "accepted";
        }

        public string Postpone(Rackets r)
        {
            Postpones++;
            PostponedNight = r.Night;
            if (Postpones >= MaxPostpones)
            {
                Stage = Stages.Declined;
                Verdict = "disappointed";
                r.Boss.Trust = Mathf.Max(0, r.Boss.Trust - 4);
                return "given_away";
            }
            if (Postpones >= 2) { r.Boss.Trust = Mathf.Max(0, r.Boss.Trust - 1); return "postponed_again"; }
            return "postponed";
        }

        public string Decline(Rackets r)
        {
            Stage = Stages.Declined;
            Verdict = "disappointed";
            r.Boss.Trust = Mathf.Max(0, r.Boss.Trust - 5);
            r.Memory.Remember("rourke", "dispute", r.Night, "turned down the Lindqvist job");
            r.Boss.Hear("Dimes turned down the Lindqvist job", r.Night);
            return "declined";
        }

        public void Learn(string fact) { if (!Learned.Contains(fact)) Learned.Add(fact); }
        public bool KnowsCulprit => Learned.Contains("culprit");

        /// <summary>Danny can have it out with Lefty: the job is his and he knows who it is (also after lying that it was handled).</summary>
        public bool CanConfront => KnowsCulprit && Outcome == "" && (Stage == Stages.Accepted || (Stage == Stages.Reported && Told == "handled"));

        /// <summary>Whether a threat works: a drawn gun, being in one piece, Lefty hurt and knowing how he fights; against
        /// being badly hurt, a fight lost to him and a bluff already called.</summary>
        public int ThreatScore(bool gunDrawn, int dannyWorst, bool leftyHurt)
        {
            int s = 0;
            if (gunDrawn) s += 2;
            if (dannyWorst < BodyCondition.Wounded) s += 1;
            else if (dannyWorst >= BodyCondition.Critical) s -= 2;
            if (leftyHurt) s += 2;
            if (Learned.Contains("tip")) s += 1;
            if (FightLostNight >= 0) s -= 3;
            if (BluffCalledNight >= 0) s -= 1;
            return s;
        }

        public bool ThreatWorks(bool gunDrawn, int dannyWorst, bool leftyHurt) => ThreatScore(gunDrawn, dannyWorst, leftyHurt) >= 2;
        public bool LeftyTalks => !LeftyShot;
        public bool LeftyFights(int night) => FightLostNight != night;

        public void Record(string how, string result, int night) => Attempts.Add(new Attempt { Night = night, How = how, Result = result });

        /// <summary>Settled: how, and what Lefty handed over. The ward hears of it; the people involved remember.</summary>
        public void Resolve(string how, Rackets r)
        {
            Outcome = how;
            ResolvedNight = r.Night;
            if (Stage == Stages.Accepted) Stage = Stages.Resolved;
            if (how is "backed_down" or "beaten")
            {
                Recovered = Recoverable;
                r.Money += Recovered;   // Lefty's money: it comes into the ward from outside
                r.Rumours.Start("job_paid_back", "lefty", r.Night, cents: Recovered);
            }
            switch (how)
            {
                case "deal":
                    r.Memory.Remember("lefty", "deal", r.Night, "a deal over the Swede");
                    r.Memory.Remember("lindqvist", "favour", r.Night, "Lefty stopped coming");
                    r.Rumours.Start("job_deal", "lefty", r.Night);
                    break;
                case "backed_down":
                    r.Memory.Remember("lefty", "threat", r.Night, "made him back down");
                    r.Memory.Remember("lindqvist", "favour", r.Night, "Lefty stopped coming");
                    r.Rumours.Start("job_backed_down", "lefty", r.Night);
                    break;
                case "beaten":
                    r.Memory.Remember("lefty", "threat", r.Night, "beat him with his fists");
                    r.Memory.Remember("lindqvist", "favour", r.Night, "Lefty stopped coming");
                    r.Rumours.Start("job_beaten", "lefty", r.Night);
                    break;
                case "killed":
                    r.Memory.Remember("lindqvist", "heard_threat", r.Night, "Lefty's in the Morgue");
                    r.Boss.Hear("Lefty Moran turned up dead on Pruitt Street", r.Night);
                    r.Rumours.Start("job_killed", "lindqvist", r.Night);
                    break;
            }
        }

        public void LostFight(Rackets r)
        {
            FightLostNight = r.Night;
            Record("fight", "lost", r.Night);
            r.Rumours.Start("job_lost", "lefty", r.Night);
        }

        /// <summary>Lefty shot by Danny: the first wound and his death are recorded. Dead, the job is settled the hard way, if it was Danny's to settle.</summary>
        public void ShotLefty(Rackets r, bool dead)
        {
            if (!dead && LeftyShot) return;
            LeftyShot = true;
            Record("gun", dead ? "killed" : "wounded", r.Night);
            if (!dead || Outcome != "") return;
            if (Stage == Stages.Accepted || (Stage == Stages.Reported && Told == "handled")) Resolve("killed", r);
            else r.Boss.Hear("Lefty Moran turned up dead on Pruitt Street", r.Night);
        }

        public int ReturnMoney(Rackets r)
        {
            if (Recovered <= 0 || MoneyWent != "") return 0;
            int cents = Mathf.Min(Recovered, r.Money);
            r.Money -= cents;
            MoneyWent = "lindqvist";
            r.Memory.Remember("lindqvist", "favour", r.Night, "brought back his money");
            r.Rumours.Start("job_returned", "lindqvist", r.Night);
            return cents;
        }

        public List<string> ReportOptions()
        {
            if (Outcome == "") return new List<string> { "job_working", "job_handled" };
            if (Recovered > 0 && MoneyWent == "") return new List<string> { "job_truth_hand", "job_truth_keep" };
            return new List<string> { "job_truth" };
        }

        /// <summary>Danny tells Rourke. Returns the line ids and the reward paid now (cents).</summary>
        public (List<string> lines, int reward) Report(string claim, Rackets r)
        {
            var b = r.Boss;
            var lines = new List<string>();
            switch (claim)
            {
                case "job_working":
                    lines.Add("report_working");
                    if (r.Night - OfferedNight >= 2) b.Trust = Mathf.Max(0, b.Trust - 1);
                    return (lines, 0);
                case "job_handled":
                    Told = "handled";
                    Stage = Stages.Reported;
                    Lies.Add(new Lie { Kind = "unresolved", Night = r.Night });
                    Verdict = "pleased";
                    Success = true;   // as far as Rourke knows
                    lines.Add("report_handled");
                    int handled = Pay(r, Reward);
                    RewardLines(lines);
                    return (lines, handled);
            }
            Told = Outcome;
            Stage = Stages.Reported;
            lines.Add("report_" + Outcome);
            switch (Outcome)
            {
                case "deal": b.Trust = Mathf.Min(100, b.Trust + 3); Verdict = "satisfied"; break;
                case "backed_down": case "beaten": b.Trust = Mathf.Min(100, b.Trust + 6); Verdict = "pleased"; break;
                case "killed": b.Patience = Mathf.Max(0, b.Patience - 1); Verdict = "uneasy"; break;
            }
            if (claim == "job_truth_hand" && Recovered > 0 && MoneyWent == "")
            {
                int cents = Mathf.Min(Recovered, r.Money);
                r.Money -= cents;
                b.Purse += cents;
                MoneyWent = "rourke";
                b.Trust = Mathf.Min(100, b.Trust + 2);
                lines.Add("report_handed");
            }
            else if (claim == "job_truth_keep")
            {
                HidMoney = true;
                Lies.Add(new Lie { Kind = "money", Night = r.Night });
            }
            else if (MoneyWent == "lindqvist") lines.Add("report_returned");
            Success = true;
            r.Memory.Remember("rourke", "deal", r.Night, "the Lindqvist job: " + Outcome);
            int reward = Pay(r, Outcome == "killed" ? KilledReward : Reward);
            RewardLines(lines);
            return (lines, reward);
        }

        /// <summary>Rourke pays out of what Danny has handed him (nothing from thin air); what his purse cannot cover comes
        /// off what Danny owes him, and the rest out of the next envelope.</summary>
        int Pay(Rackets r, int cents)
        {
            var b = r.Boss;
            paidNow = Mathf.Min(cents, b.Purse);
            b.Purse -= paidNow;
            r.Money += paidNow;
            int rest = cents - paidNow;
            paidOffDebt = Mathf.Min(rest, b.Arrears);
            b.Arrears -= paidOffDebt;
            RewardOwed += rest - paidOffDebt;
            return paidNow;
        }

        void RewardLines(List<string> lines)
        {
            if (paidNow > 0) lines.Add("report_reward");
            if (paidOffDebt > 0) lines.Add("report_reward_debt");
            if (RewardOwed > 0) lines.Add("report_reward_later");
        }

        /// <summary>Danny hands Rourke an envelope: what Rourke owes him for the job comes out of it.</summary>
        public int PayOwed(Rackets r)
        {
            int paid = Mathf.Min(RewardOwed, r.Boss.Purse);
            if (paid <= 0) return 0;
            RewardOwed -= paid;
            r.Boss.Purse -= paid;
            r.Money += paid;
            return paid;
        }

        /// <summary>A piece of talk reaches Rourke.</summary>
        public void RourkeHears(string kind, Rackets r)
        {
            switch (kind)
            {
                case "job_still":
                    foreach (var lie in Lies)
                    {
                        if (lie.Kind != "unresolved" || lie.Found) continue;
                        lie.Found = true;
                        int unpaid = Mathf.Min(RewardOwed, Reward);   // what he had not paid yet, he keeps
                        RewardOwed -= unpaid;
                        Caught(r, Reward - unpaid);
                        Verdict = "lied_to";
                        Success = false;
                        Stage = Stages.Accepted;   // he still wants it done
                        Told = "";
                        RourkeNews = "found_unresolved";
                        return;
                    }
                    break;
                case "job_paid_back":
                    foreach (var lie in Lies)
                    {
                        if (lie.Kind != "money" || lie.Found) continue;
                        lie.Found = true;
                        Caught(r, Recovered);
                        Verdict = "lied_to";
                        RourkeNews = "found_money";
                        return;
                    }
                    break;
                case "job_deal": case "job_backed_down": case "job_beaten": r.Boss.Hear("Dimes settled the Lindqvist business", r.Night); break;
                case "job_lost": r.Boss.Hear("Lefty Moran gave Dimes a beating", r.Night); break;
            }
        }

        void Caught(Rackets r, int owed)
        {
            var b = r.Boss;
            b.Trust = Mathf.Max(0, b.Trust - 15);
            b.Patience = Mathf.Max(0, b.Patience - 1);
            b.Arrears += owed;
            b.Caught++;
            r.Memory.Remember("rourke", "lie", r.Night, "the Lindqvist job");
            b.Hear("Dimes lied about the Lindqvist job", r.Night);
            b.Pressure();
        }

        /// <summary>The night is over: if Danny said it was handled and it is not, the Swede is paying Lefty again and says so.</summary>
        public void EndNight(Rackets r)
        {
            if (Outcome != "" || Told != "handled") return;
            foreach (var lie in Lies)
                if (lie.Kind == "unresolved" && !lie.Found && !lie.Talked) { lie.Talked = true; r.Rumours.Start("job_still", "lindqvist", r.Night); }
        }

        public string TakeRourkeNews() { string n = RourkeNews; RourkeNews = ""; return n; }

        /// <summary>What to do next, in a few words, and where: a place id ("copper_owl", "hardware", "lefty") or "".</summary>
        public (string text, string where) Objective()
        {
            switch (Stage)
            {
                case Stages.Offered: return ("Rourke has work for you (the Copper Owl).", "copper_owl");
                case Stages.Accepted:
                    if (Outcome != "") return ("Tell Rourke how it went (the Copper Owl).", "copper_owl");
                    if (!KnowsCulprit) return ("Ask Mr. Lindqvist who's been squeezing him (Lindqvist Hardware).", "hardware");
                    return ("Settle it with Lefty Moran (outside Doyle's Garage).", "lefty");
                case Stages.Resolved: return ("Tell Rourke how it went (the Copper Owl).", "copper_owl");
                case Stages.Reported:
                    if (Outcome == "" && Told == "handled") return ("Rourke thinks it's handled. Lefty Moran is still collecting.", "lefty");
                    return ($"Rourke's job: done ({VerdictWords()}).", "");
                case Stages.Declined: return ("You turned down Rourke's job.", "");
            }
            return ("", "");
        }

        string VerdictWords() => Verdict switch
        {
            "pleased" => "Rourke is pleased",
            "satisfied" => "Rourke is satisfied",
            "uneasy" => "Rourke is uneasy about it",
            "lied_to" => "Rourke knows you lied",
            _ => "settled"
        };
    }

    /// <summary>
    /// Everything said in Rourke's first job, as data (the original's JobLines): who says it, how (the performance tag,
    /// shown small beside the speaker and used to direct the recording) and the words. Danny's own answers in Answers.
    /// </summary>
    public static class JobLines
    {
        public static readonly Dictionary<string, (string who, string tone, string text)> Lines = new()
        {
            ["offer"] = ("rourke", "leaning in, low", "Somebody's been collecting at Lindqvist's hardware store. Not my collector. Not my say-so. Find out who, and stop it."),
            ["accepted"] = ("rourke", "sitting back, satisfied", "Good. Start with the Swede - he's scared, but he talks. Settle it quiet if you can, Dimes. Loud if you have to."),
            ["postponed"] = ("rourke", "drumming his fingers", "A night or two. Don't make me ask a third time."),
            ["postponed_again"] = ("rourke", "flat", "You're making a habit of 'later', Dimes. Last chance."),
            ["declined"] = ("rourke", "cold, then a shrug", "Then I'll find somebody who wants the work. Go on. Earn your end some other way."),
            ["given_away"] = ("rourke", "not looking up", "Forget it. I gave the Lindqvist business to somebody who shows up."),
            ["moot"] = ("rourke", "dry", "Some North Side punk was squeezing the Swede. Somebody left him on Pruitt Street for the Morgue. Saves me a job."),
            ["waiting"] = ("rourke", "impatient", "Well? Is the Swede still paying somebody who isn't me?"),
            ["report_deal"] = ("rourke", "sour, then a shrug", "He keeps what he took, and walks? ... Fine. Talk's cheaper than a funeral. Next time I want my money back."),
            ["report_backed_down"] = ("rourke", "pleased", "Folded, did he? Good. Let the North Side know whose ward this is."),
            ["report_beaten"] = ("rourke", "a slow grin", "With your fists? Like the old days. I like that."),
            ["report_killed"] = ("rourke", "quietly", "I said settle it, Dimes. A dead North Side man brings more North Side men. ... Still. It's settled."),
            ["report_handed"] = ("rourke", "counting it", "And you brought me my money. That's the kind of thing I remember."),
            ["report_returned"] = ("rourke", "a long look", "You gave it back to the Swede. Generous with my money. ... He'll remember who looked after him. So will I."),
            ["report_reward"] = ("rourke", "sliding an envelope across", "For your trouble."),
            ["report_reward_debt"] = ("rourke", "making a note", "Call it a few dollars off what you owe me."),
            ["report_reward_later"] = ("rourke", "patting an empty pocket", "Your end comes out of the next envelope you bring me."),
            ["report_handled"] = ("rourke", "pleased", "Handled. That's what I like to hear."),
            ["report_working"] = ("rourke", "impatient", "Then get back to work."),
            ["found_unresolved"] = ("rourke", "very quiet", "The Swede's still paying Lefty Moran. You told me it was handled. I want that money back, and I still want the job done."),
            ["found_money"] = ("rourke", "cold", "Word is Lefty paid you twenty dollars. You told me he didn't have a dime. I'll be taking that, Dimes."),
            ["done"] = ("rourke", "", "The Lindqvist business is closed. Don't open it again."),
            ["lindqvist_tells"] = ("lindqvist", "glancing at the door, voice down", "A fella from the North Side. Camel coat, white hat, a cigar. Lefty Moran. Eight dollars every Friday for a month, or my windows go. He stands about outside Doyle's Garage on Pruitt Street."),
            ["lindqvist_waiting"] = ("lindqvist", "worried", "He was in again. Said you'd been round. Said it like a joke."),
            ["lindqvist_deal"] = ("lindqvist", "relieved, but rueful", "He's stopped coming. I won't see that money again, but it's something. Thank you, Mr. Mercer."),
            ["lindqvist_rid"] = ("lindqvist", "relieved", "He hasn't been back. Whatever you said to him... I don't want to know."),
            ["lindqvist_killed"] = ("lindqvist", "pale", "They say he's in the Morgue. I didn't want that, Mr. Mercer. I wanted my windows."),
            ["lindqvist_returned"] = ("lindqvist", "moved", "You brought it back? ... Nobody brings anything back in this city. I won't forget it."),
            ["eddie_tip"] = ("eddie", "snorting", "Lefty? Leads with his right, every time. Drops his left shoulder when he does it. Watch for that and he's yours."),
            ["lefty_open"] = ("lefty", "flicking ash, unbothered", "Mercer. Rourke's errand boy. What brings you down to Pruitt Street?"),
            ["lefty_why"] = ("lefty", "shrugging", "The Swede's shop sits on the line. North Side says the line's ours. Says Rourke's getting fat."),
            ["lefty_deal"] = ("lefty", "a thin smile", "You're the sensible kind, Mercer. Fine. The Swede's yours. ... You ever get tired of running Rourke's errands, the North Side pays better."),
            ["lefty_no_money"] = ("lefty", "laughing", "Then Rourke can come and get it himself."),
            ["lefty_no_talk"] = ("lefty", "spitting", "After what you did? We're past talking, Mercer."),
            ["lefty_folds"] = ("lefty", "backing off, hands up", "Easy. Easy, Mercer. ... Fine. The Swede's off my list. Here - twenty bucks, it's what I've got. We never had this talk."),
            ["lefty_calls_bluff"] = ("lefty", "smirking", "You don't scare me, Mercer. Not with your hands in your pockets."),
            ["lefty_calls_bluff_hurt"] = ("lefty", "smirking", "Look at you. You can barely stand up. Go home."),
            ["lefty_fight"] = ("lefty", "grinning, rolling his shoulders", "Been waiting for somebody to ask."),
            ["lefty_no_fight"] = ("lefty", "laughing", "Again? Come back when you can see out of both eyes."),
            ["lefty_beaten"] = ("lefty", "on one knee, spitting blood", "All right! All right. The Swede's off my list. ... Here. Twenty bucks. Now get out of my sight."),
            ["lefty_won"] = ("lefty", "standing over him", "Come back when you can stand up straight, errand boy. Friday's still collection day."),
            ["lefty_after_deal"] = ("lefty", "civil", "Mercer. We're square, you and me."),
            ["lefty_after_backed_down"] = ("lefty", "keeping his distance", "Easy, Mercer. I'm just standing here."),
            ["lefty_after_beaten"] = ("lefty", "rubbing his jaw", "You again. I ain't been near the Swede."),
            ["lefty_after_lost"] = ("lefty", "smirking", "How's the jaw, Mercer?")
        };

        public static readonly Dictionary<string, string> Answers = new()
        {
            ["job_offer"] = "You said you had work, Mr. Rourke?",
            ["job_accept"] = "I'll handle it, Mr. Rourke.",
            ["job_postpone"] = "Give me a night or two.",
            ["job_decline"] = "Not my kind of work.",
            ["job_report"] = "About Lindqvist's, Mr. Rourke...",
            ["job_working"] = "Still working on it, Mr. Rourke.",
            ["job_handled"] = "It's handled. (It isn't.)",
            ["job_truth_hand"] = "{0} And here's the {1} he gave back.",
            ["job_truth"] = "{0}",
            ["job_truth_keep"] = "{0} He didn't have a dime on him. (He did.)",
            ["truth_deal"] = "We talked. He's done collecting at Lindqvist's.",
            ["truth_backed_down"] = "I leaned on him. He folded.",
            ["truth_beaten"] = "We settled it with our fists. I won.",
            ["truth_killed"] = "Lefty Moran won't be collecting anywhere.",
            ["truth_returned"] = "And I gave the Swede back his money.",
            ["lindqvist_ask"] = "Rourke says somebody's been squeezing you.",
            ["lindqvist_return"] = "Here's your {0} back. From Lefty.",
            ["eddie_lefty"] = "Know anything about Lefty Moran?",
            ["lefty_confront"] = "You've been squeezing Lindqvist.",
            ["lefty_talk"] = "Let's talk about it.",
            ["lefty_threaten"] = "Lindqvist's off limits. Walk away or get carried.",
            ["lefty_fight"] = "Put 'em up, Lefty.",
            ["lefty_deal"] = "Keep what you took. Just stop.",
            ["lefty_money"] = "Rourke wants his money back."
        };

        public static string Text(string id) => Lines.TryGetValue(id, out var l) ? l.text : "";
        public static string Tone(string id) => Lines.TryGetValue(id, out var l) ? l.tone : "";
        public static string Answer(string id) => Answers.TryGetValue(id, out var a) ? a : id;
    }
}

namespace Chicago.Simulation
{
    /// <summary>
    /// U004: Lefty Moran's speedster (the original's LeftysCar, M015), pure and saved: what Lefty knows about his car.
    /// "" nothing wrong; "gone" it's not at his kerb and he doesn't know who; "danny" he knows Danny took it (how: saw him
    /// take it, saw him driving it, or heard it from a copper). A grudge lasts until the car is back at the kerb.
    /// </summary>
    public class LeftysCar
    {
        public string Knows = "", How = "";
        public int Since = -1;
        public bool Returned, Word;

        public bool LearnGone(int night)
        {
            if (Knows != "") return false;
            Knows = "gone";
            Since = night;
            return true;
        }

        public bool LearnDanny(string how, int night)
        {
            if (Knows == "danny" && !Returned) return false;
            Knows = "danny";
            How = how;
            Since = night;
            Returned = false;
            return true;
        }

        /// <summary>The car is at his kerb again. True when it squares a grudge.</summary>
        public bool BringBack()
        {
            if (Knows == "gone") { Knows = ""; return false; }
            if (Knows != "danny" || Returned) return false;
            Returned = true;
            return true;
        }

        public bool Grudge => Knows == "danny" && !Returned;
    }
}
