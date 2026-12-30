using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: the talk of everyday business. Whoever has work says so among their other answers, and so does whoever owes
    /// money or is waiting for something of Danny's; nothing here is a quest, and nothing makes a card. The people at the
    /// ordinary doors, the foreman on a site and whoever Danny finds himself looking at in an encounter speak here too.
    /// </summary>
    public partial class Conversations
    {
        Livelihood L => r.Living;
        Debts Owed => r.Debts;
        Encounters Seen => r.Seen;

        /// <summary>People who are only here: no other page knows them.</summary>
        static bool Strangers(string who) => who.StartsWith("debtor:") || who.StartsWith("enc:") || who == "foreman";

        static string NameOf(string who) => Names.TryGetValue(who, out var n) ? n : who;
        static readonly string[] Brokers = { "tierney", "whisper", "ida", "riley" };

        double Now(TalkContext x) => (r.Night - 1) * 1440.0 + (x.Clock?.Minute ?? 0);

        // ------------------------------------------------------------------ what it adds to anybody's first page

        void LivingChoices(string who, string step, Page p, TalkContext x)
        {
            if (step is not ("hello" or "holster" or "business") || x.GunOut || x.Interrupted || x.FirstMeeting || p.Choices.Exists(c => c.Id is "holster" || c.Id.StartsWith("w15."))) return;
            var more = new List<Choice>();
            foreach (var j in L.Jobs)
            {
                if (j.From == who) more.Add(j.Ready ? C("w15.back/" + j.Id, j.Carried > 0 ? $"Here's what they had ({D(j.Carried)})." : "It's done.") : C("w15.how/" + j.Id, "About that job."));
                if (j.Step != "go") continue;
                if (j.Kind == Livelihood.Protection && j.Stops.Exists(s => Livelihood.Stop(s).who == who)) more.Add(C("w15.col/" + j.Id, $"I'm collecting for {NameOf(j.From)} tonight."));
                if (j.To == who && j.Kind is Livelihood.Courier or Livelihood.Bootleg or Livelihood.Smuggle) more.Add(C("w15.give/" + j.Id, j.Kind == Livelihood.Courier ? "I've a letter for you." : j.Kind == Livelihood.Bootleg ? "Your case. Mind the bottom." : "This came off a boat."));
            }
            var debt = Owed.By(who);
            if (debt != null && debt.Known) more.Add(C("w15.debt/" + debt.Id, $"About what you owe {Debts.Of(debt.Lender).Short}."));
            if (L.Owes(who) > 0) more.Add(C("w15.repay", $"I've something of yours ({D(L.Owes(who))})."));
            else if (!L.Has(who) && Livelihood.Gigs.Any(g => g.From == who)) more.Add(C("w15.ask", "Any work going?"));
            if (Debts.Of(who) != null) more.Add(C("w15.book", "Who's behind with you?"));
            if (Brokers.Contains(who) && Seen.Secrets.Any(s => Encounters.Worth(s, who, r.Night) > 0)) more.Add(C("w15.sell", who == "riley" ? "I saw something." : "I've something to sell. It's only words."));
            if (who is "tierney" or "whisper" && L.Jobs.Exists(j => j.Kind == Livelihood.Courier && j.Step == "go")) more.Add(C("w15.peek", "What would this letter be worth, opened?"));
            if (more.Count == 0) return;
            if (more.Count > 1) { menu = more; more = new List<Choice> { C("w15.menu", more[0].Id == "w15.ask" ? "Any work going, or anything owing?" : more[0].Text.EndsWith("?") ? more[0].Text : "There's some business.") }; }
            // four answers, as everywhere: small talk makes room, then what has been asked before. What is in his hands and
            // belongs to them is said in any case (six is what the panel holds); "any work?" waits while there is a quest to talk of
            // (Rourke's "later" is a promise about his envelope: it only makes way for his own money)
            bool theirs = L.Has(who) || L.Owes(who) > 0 || L.Jobs.Exists(j => j.Step == "go" && (j.To == who || j.Stops.Exists(s => Livelihood.Stop(s).who == who)));
            bool Small(Choice c) => c.Id is "news" or "trade" or "talk" or "work" or "gossip" or "shelves" or "place" or "late" or "list" or "card" or "self" || c.Id == "later" && (who != "rourke" || theirs);
            var own = Affairs.Script.People.TryGetValue(who, out var known) && !known.Guest ? known.Nodes : null;
            bool Asked(Choice c) => c.Id != "bye" && (c.Id.StartsWith("u11.") || own != null && own.Exists(n => n.Id == c.Id));
            var kept = p.Choices.ToList();
            while (kept.Count > 3 && kept.Exists(Small)) kept.RemoveAt(kept.FindLastIndex(Small));
            while (kept.Count > 3 && kept.Exists(Asked)) kept.RemoveAt(kept.FindLastIndex(Asked));
            if (kept.Count > (theirs ? 5 : kept.Exists(c => c.Id.StartsWith("q.")) ? 3 : 4)) return;
            p.Choices.Clear();
            p.Choices.AddRange(kept);
            Insert(p, more[0]);
        }
        List<Choice> menu = new();

        // ------------------------------------------------------------------ the pages

        Page LivingPage(string who, string step, TalkContext x)
        {
            if (who.StartsWith("enc:")) return EncounterPage(who.Substring(4), step);
            if (step == "holster") { x.GunOut = false; var after = LivingPage(who, "hello", x); if (after != null) after.Holster = true; return after; }
            if (!step.StartsWith("w15."))
            {
                if (who == "foreman") return Foreman(x);
                return Doorstep(who, x);
            }
            string what = step.Substring(4), arg = "";
            int cut = what.IndexOf('/');
            if (cut >= 0) { arg = what.Substring(cut + 1); what = what.Substring(0, cut); }
            Livelihood.Job Job() => int.TryParse(arg, out int id) ? L.Jobs.Find(j => j.Id == id) : null;
            switch (what)
            {
                case "menu": return Tell(who, MenuWords(who), menu.Take(4).Append(C("bye", "Never mind.")).ToArray());
                case "ask": return Asked(who);
                case "take":
                {
                    var j = L.Offer(who, r);
                    if (j == null) return Asked(who);
                    L.Take(j, r, Now(x));
                    if (Affairs.Script.PlaceNames.ContainsKey(j.Place)) r.Affairs.Know(j.Place);
                    foreach (var s in j.Stops) r.Affairs.Know(Livelihood.Stop(s).place);
                    return Tell(who, Accepted(j), C("bye", "I'll see to it.")).Do("living", "took:" + j.Id);
                }
                case "how": return Job() is { } job ? Tell(who, $"\"It isn't done till it's done.\" {Livelihood.Line(job)}", C("w15.quit/" + job.Id, job.Carried > 0 ? "I'm out. Here's what I have." : "I can't do it after all."), C("bye", "I'm on it.")) : null;
                case "quit": return Quit(who, Job());
                case "back": return Back(who, Job());
                case "hand": case "skim": return Hand(who, Job(), what == "skim");
                case "repay": return L.Repay(who, r) ? Tell(who, "It's counted twice, in front of you. Then there's a nod: the kind that says a thing is over, and will be remembered.") : Tell(who, "\"That isn't all of it.\"");
                case "col": case "colask": case "collean": case "collet": return Collecting(who, what, Job());
                case "give": return Given(who, Job(), x);
                case "peek": return Peek(who);
                case "sell": return Sell(who, arg);
                case "book": return Book(who, arg);
                case "judge": return Judged(who, arg);
                case "debt": case "debtask": case "debtlean": case "debtwait": case "debtpay": case "debtall": case "debtclaim": return DebtTalk(who, what, arg);
            }
            return null;
        }

        static string MenuWords(string who) => Debts.Of(who) != null ? "\"There's always business,\" says " + NameOf(who) + ". \"Which?\"" : "\"Business,\" says " + NameOf(who) + ". \"Go on, then.\"";

        // ------------------------------------------------------------------ taking work on, and coming back from it

        Page Asked(string who)
        {
            string no = L.Refusal(who, r);
            if (no == "owes") return Tell(who, $"\"You've {D(L.Owes(who))} of mine. When I've got it back, ask me again.\"", C("w15.repay", $"Here it is ({D(L.Owes(who))})."), C("bye", "You'll have it."));
            if (no == "hands") return Tell(who, "\"From what I hear you've your hands full. Finish something.\"");
            if (no == "again") return Tell(who, "\"You've had what there was. Ask me tomorrow.\"");
            if (no == "enough") return Tell(who, "\"You've been seen all over town tonight. Go home, before somebody counts.\"");
            if (no == "cross") return Tell(who, "There's a look, and it goes on for some time. \"No,\" says " + NameOf(who) + ". \"Not for you.\"");
            if (no == "hot") return Tell(who, "\"With the police asking after your hat? I think not. When it's quieter.\"");
            var j = L.Offer(who, r);
            if (j == null) return Tell(who, Debts.Of(who) != null ? "\"They've all paid. I don't know what the city's coming to. Ask me tomorrow.\"" : "\"Nothing tonight. It comes and goes. Mostly it goes.\"");
            string names = j.Stops.Count > 0 ? string.Join(" and ", j.Stops.Select(s => NameOf(Livelihood.Stop(s).who))) : NameOf(j.To);
            string words = j.Words.Replace("{who}", names).Replace("{place}", Livelihood.Named(j.Place)).Replace("{pay}", D(j.Pay)).Replace("{sum}", D(j.Expected));
            return Tell(who, words, C("w15.take", "I'll do it."), C("bye", "Not tonight."));
        }

        static string Accepted(Livelihood.Job j) => j.Kind switch
        {
            Livelihood.Protection => "\"All of it, mind. They'll tell me what they gave.\"",
            Livelihood.Bootleg => "It's heavier than it looks, and it talks when you walk. \"If a policeman takes an interest, you found it.\"",
            Livelihood.Collect => "You're given a slip with a name, a sum and a street. The sum has been written more firmly than the name.",
            Livelihood.Wheels => "\"Don't bring it with a crowd behind it.\"",
            Livelihood.Guard => "\"Stay by the door. If you wander off I'll have paid for a walk.\"",
            Livelihood.Courier => "It goes inside your coat. \"Tonight,\" you're told. \"Tomorrow it's only paper.\"",
            Livelihood.Watch => "\"Not in the doorway. Across the way, like somebody waiting for a girl.\"",
            Livelihood.Dock => "\"Hook's on the nail. Mind the load, it doesn't mind you.\"",
            Livelihood.Smuggle => "\"You never saw me, and I'm drunk, so I never saw you.\"",
            _ => "\"Good.\""
        };

        Page Quit(string who, Livelihood.Job j)
        {
            if (j == null) return null;
            if (j.Carried > 0) j.Carried = 0;   // it was never his
            L.Fail(j, r, "gave it back");
            return Tell(who, "\"Then why say yes?\" It's a fair question, and nobody waits for the answer.").Do("living", "quit:" + j.Id);
        }

        Page Back(string who, Livelihood.Job j)
        {
            if (j == null || !j.Ready) return null;
            if (j.Kind is not (Livelihood.Protection or Livelihood.Collect))
            {
                int paid = L.Finish(j, r, j.Spent < 0 ? .5f : 1f);
                if (j.Kind == Livelihood.Watch) Seen.Learn("watch:" + j.Place, "gossip", j.Place, $"who calls at {Livelihood.Named(j.Place)} after dark", 250, r.Night);
                return Tell(who, j.Kind switch
                {
                    Livelihood.Guard => j.Spent < 0 ? $"\"I heard. Something went, and you were there.\" Half of it's put in your hand: {D(paid)}." : $"\"Nothing missing. I counted.\" {D(paid)}. \"Nothing happening is what I pay for.\"",
                    Livelihood.Watch => $"You say who went in, and how long, and what they did with their hands afterwards. It's all written down. \"{D(paid)},\" says {NameOf(who)}. \"You've an eye. It's a pity about the rest.\"",
                    Livelihood.Dock => $"You're signed off with a stub of pencil. {D(paid)}, and hands like raw beef.",
                    _ => $"\"Good.\" {D(paid)}, folded once."
                }).Do("living", "paid:" + paid);
            }
            // money that isn't his: all of it, or a story about it
            if (j.Carried == 0) { L.Fail(j, r, "came back with nothing"); return Tell(who, "\"Nothing.\" The word is turned over, to see if there's anything under it. \"I could have got nothing for nothing.\""); }
            int share = j.Kind == Livelihood.Collect ? Mathf.RoundToInt(j.Carried * Debts.Of(j.From).Cut / 25f) * 25 : j.Pay;
            return Tell(who, $"\"{D(j.Carried)}?\" The hand is already out. {(j.Carried < j.Expected ? $"\"I'd thought {D(j.Expected)}.\"" : "")}",
                C("w15.hand/" + j.Id, $"All of it. ({D(share)} of it's yours.)"), C("w15.skim/" + j.Id, $"That's all they had. (Keep back {D(j.Carried / 3 / 25 * 25)}.)"), C("bye", "In a minute."));
        }

        /// <summary>The money handed over: whole, or lighter than it was.</summary>
        Page Hand(string who, Livelihood.Job j, bool skim)
        {
            if (j == null || !j.Ready) return null;
            int kept = skim ? j.Carried / 3 / 25 * 25 : 0;
            if (j.Kind == Livelihood.Collect) j.Pay = Mathf.RoundToInt((j.Carried - kept) * Debts.Of(j.From).Cut / 25f) * 25;
            bool caught = skim && Draw.Hash("skim", j.Id, j.From, r.Night) % 100 < (j.From is "krantz" or "scalise" or "rourke" ? 45 : 28);
            if (caught)
            {
                r.Money += kept;
                L.Owing[j.From] = L.Owes(j.From) + kept;
                L.Fail(j, r, "came back light", true);
                if (j.From == "rourke") { r.Boss.Trust = Mathf.Max(0, r.Boss.Trust - 6); r.Boss.Hear("Dimes came back light", r.Night); }
                return Tell(who, $"It's counted, and then it's not said how much. \"They told me what they gave,\" says {NameOf(who)}. \"I said they would.\" You get nothing, and you owe {D(kept)}.");
            }
            r.Money += kept;
            int pay = L.Finish(j, r);
            if (j.From == "rourke") r.Boss.Trust = Mathf.Min(100, r.Boss.Trust + 1);
            return Tell(who, skim ? $"The sum gets a long look, and so do you. Then it goes in a drawer, and {D(pay)} comes out of it. Nobody says thank you, which is just as well." : $"It's counted once, which is a compliment. {D(pay)} is yours.").Do("living", "paid:" + pay);
        }

        // ------------------------------------------------------------------ the round

        Page Collecting(string who, string what, Livelihood.Job j)
        {
            int at = j?.Stops.FindIndex(s => Livelihood.Stop(s).who == who) ?? -1;
            if (at < 0) return null;
            int asked = 700 + Draw.Hash("round", who, r.Night) % 6 * 50;
            int mood = Draw.Hash("roundmood", who, r.Night) % 10;
            bool likes = r.Memory.Attitude(who, r.Night).y >= 2f, short_ = mood >= 6;
            Page Next(string words, int cents)
            {
                j.Stops.RemoveAt(at);
                j.Carried += cents;
                if (j.Stops.Count == 0) j.Step = "back"; else (j.To, j.Place) = Livelihood.Stop(j.Stops[0]);
                return Tell(who, words).Do("living", "collected:" + cents);
            }
            switch (what)
            {
                case "col":
                    if (!short_) return Next(likes ? $"\"I'd sooner it was you than the other one.\" An envelope, from under the till. {D(asked)}." : $"Nothing's said. It's been ready since the morning, in an envelope with nothing written on it. {D(asked)}.", asked);
                    return Tell(who, mood >= 9 ? "\"And who protects me from you?\" It comes out louder than it was meant to. \"No. Not this week. You tell him.\"" : $"\"It's been a slow week. I've {D(asked / 2)}, and I need that for the coal.\"",
                        C("w15.colask/" + j.Id, "Give me what you can."), C("w15.collean/" + j.Id, "He won't like that. Neither do I."), C("w15.collet/" + j.Id, "I'll say you were out."));
                case "colask": return Next($"{D(asked / 2)}, in small coin, counted slowly in the hope that you'll say stop.", asked / 2);
                case "collean":
                    r.Memory.Remember(who, "threat", r.Night, "collected the hard way");
                    r.Name.Did("extortion", true, r.Night, "collecting from " + NameOf(who));
                    return Next($"You don't raise your voice. You look at the window, and what it must have cost. {D(asked)}, all of it, and a face you'll see again.", asked);
                default:
                    r.Memory.Remember(who, "favour", r.Night, "said they were out");
                    r.Name.Did("kindness", true, r.Night, "letting " + NameOf(who) + " off");
                    return Next("It takes a moment to be believed. \"Out,\" they say. \"Yes. I was out.\" A door you'll always be let in at.", 0);
            }
        }

        // ------------------------------------------------------------------ handing over

        Page Given(string who, Livelihood.Job j, TalkContext x)
        {
            if (j == null || j.Step != "go") return null;
            bool late = j.Kind == Livelihood.Courier && j.Until > 0 && Now(x) > j.Until;
            int pay = L.Finish(j, r, late ? .5f : 1f, late ? "late" : "done");
            return Tell(who, j.Kind switch
            {
                Livelihood.Courier => late ? $"\"This was wanted hours ago.\" It's opened all the same, and read standing up. {D(pay)}, less than you were told." : $"The seal is looked at before the letter is. Then {D(pay)}, from the other end of the arrangement. \"There's no answer.\" There is, you can see it from here, but not one for writing down.",
                Livelihood.Bootleg => $"The case is under the counter before you've let go of it. A bottle's held to the light, and approved of. {D(pay)}.",
                _ => $"The paper's cut with a very small knife. Whatever's in there gets smelled, not looked at. {D(pay)}, and the back door's pointed out to you."
            }).Do("living", "paid:" + pay);
        }

        Page Peek(string who)
        {
            var j = L.Jobs.Find(q => q.Kind == Livelihood.Courier && q.Step == "go");
            if (j == null) return null;
            int cents = 400 + Draw.Hash("peek", j.Id) % 5 * 100;
            r.Money += cents;
            Seen.Learn("letter:" + j.Id, "letter", j.From, $"what {NameOf(j.From)} writes to {NameOf(j.To)}", 350, r.Night).Told.Add(who);
            bool shows = Draw.Hash("seal", j.Id) % 100 < 45;
            j.Risk = 1;
            if (shows) { L.Fail(j, r, "opened the letter", true); return Tell(who, $"Steam, and a hairpin. {NameOf(who)} reads it twice and copies out one line. {D(cents)}. The wax won't go back the way it was. You both look at it. \"Well,\" says {NameOf(who)}, \"letters get lost.\"").Do("living", "quit:" + j.Id); }
            return Tell(who, $"Steam, and a hairpin. It's read twice, one line is copied out, and it goes back under its wax as if it had never been anywhere. {D(cents)}. \"You can deliver it now. You'll notice it's no heavier.\"");
        }

        // ------------------------------------------------------------------ what he knows, and to whom

        Page Sell(string who, string id)
        {
            var goods = Seen.Secrets.Where(s => Encounters.Worth(s, who, r.Night) > 0).OrderByDescending(s => Encounters.Worth(s, who, r.Night)).ToList();
            if (id == "")
            {
                if (goods.Count == 0) return Tell(who, "\"I've heard that one.\"");
                return Tell(who, who switch
                {
                    "riley" => "Riley puts down the pencil. \"Saw something. Did you? Most people in this ward are struck blind about nine o'clock.\"",
                    "ida" => "\"I don't pay for stories,\" says Ida. \"I pay for being told where to stand. What have you got?\"",
                    "whisper" => "He comes up close to the wire. \"Say it quiet.\"",
                    _ => "Tierney opens the drawer that isn't the bottle. \"Say it once, and slowly.\""
                }, goods.Take(3).Select(s => C("w15.sell/" + s.Id, $"{Organizations.Capital(s.Text)} ({D(Encounters.Worth(s, who, r.Night))}).")).Append(C("bye", "It'll keep.")).ToArray());
            }
            var secret = goods.Find(s => s.Id == id);
            if (secret == null) return null;
            int cents = Encounters.Worth(secret, who, r.Night);
            secret.Told.Add(who);
            r.Money += cents;
            r.Memory.Remember(who, "deal", r.Night, "brought them something");
            string after = "";
            if (who is "ida" or "riley")
            {
                // it comes out, and whoever it is about can work out who was standing there
                if (secret.About != "") r.Memory.Remember(secret.About, "dispute", r.Night, "talked about what he saw");
                if (secret.Kind == "murder") { r.Name.Respect = Mathf.Max(-5, r.Name.Respect - .5f); r.Underworld.AddHeat(-.5f); after = who == "riley" ? " \"There'll be two men sent to look,\" says Riley, \"and by then it'll have set.\"" : " \"I'll need to see it myself. In daylight, with a hammer.\""; }
                else if (secret.Kind == "police") { r.Underworld.AddHeat(who == "ida" ? .4f : 0); after = who == "ida" ? " \"I'll leave the number of his badge in. I'll leave you out.\"" : " Riley doesn't write that one down."; }
                Owed.Note(r.Night, "told", NameOf(secret.About), who == "ida" ? "The Clarion's asking questions it didn't think of by itself." : "Somebody's been in to see Riley, and it wasn't about a lost dog.");
            }
            return Tell(who, $"You say it. It takes less time than you'd think. {D(cents)}.{after}").Do("living", "paid:" + cents);
        }

        // ------------------------------------------------------------------ the lenders' books

        Page Book(string who, string arg)
        {
            var l = Debts.Of(who);
            var behind = Owed.To(who).OrderByDescending(d => d.Missed).ThenByDescending(d => d.Owed).Take(3).ToList();
            foreach (var d in behind) d.Known = true;
            string list = behind.Count == 0 ? "Nobody, tonight. It seems to be a disappointment." : string.Join(" ", behind.Select(d => $"{d.Name}, {D(d.Owed)}{(d.Missed > 0 ? $", {(d.Missed == 1 ? "a payment" : $"{d.Missed} payments")} behind" : "")}{(d.Mood == "hiding" ? ", not answering the door" : "")}."));
            var choices = behind.Where(d => d.Disputes).Take(2).Select(d => C("w15.judge/" + d.Id, $"{d.Name} says that was paid. To {l.CallerName}.")).ToList();
            choices.Add(C("bye", "I only wondered."));
            return Tell(who, (who switch
            {
                "krantz" => "The drawer slides out by itself, nearly. ",
                "vi" => "She doesn't need a book. She counts them on her rings. ",
                "toth" => "\"Friends, all of them!\" He has a list of his friends. ",
                _ => "It's an appointments diary. The hours have been filled in. "
            }) + list, choices.ToArray());
        }

        Page Judged(string who, string id)
        {
            var d = Owed.Get(id);
            if (d == null || !d.Disputes) return null;
            var l = Debts.Of(d.Lender);
            bool right = Owed.Judge(d, r);
            if (!right) { r.Memory.Remember(d.Who, "dispute", r.Night, "found them out"); return Tell(who, $"{l.CallerName} is sent for, and asked, and is surprised. Turns out a coat pocket. There's a book, and the book is right. \"People get frightened,\" says {l.Short}, \"and then they get inventive.\""); }
            r.Memory.Remember(d.Who, "favour", r.Night, "stood up for them");
            r.Memory.Remember(l.Caller, "dispute", r.Night, "told on them");
            r.Name.Did("kindness", true, r.Night, "standing up for " + d.Name);
            return Tell(who, $"{l.CallerName} is sent for, and asked, and takes just too long. The money's in the hatband. {l.Short} crosses out a line. \"I dislike being robbed,\" you're told, \"by people I've hired to do it to others.\"");
        }

        // ------------------------------------------------------------------ the people who owe

        Page DebtTalk(string who, string what, string id)
        {
            var d = Owed.Get(id);
            if (d == null || !d.Open) return Tell(who, "\"That's finished. I've got the paper to say so.\"");
            var l = Debts.Of(d.Lender);
            var j = L.Jobs.Find(q => q.Kind == Livelihood.Collect && q.Target == d.Id && q.Step == "go");
            Page Over(string words, int cents)
            {
                if (j == null) return Tell(who, words);
                j.Carried += cents;
                j.Step = "back";
                return Tell(who, words).Do("living", "collected:" + cents);
            }
            switch (what)
            {
                case "debt":
                {
                    string how = d.Mood switch
                    {
                        "desperate" => d.Hurt > r.Night - 6 ? "One hand stays in a pocket. \"He's had his answer. He had it off me himself. What more is there?\"" : "It's all said at once: the job, the doctor, a brother in Gary who was going to send something. \"I'd give it you if I had it. I'd give it you to make you go away.\"",
                        "frightened" => $"\"Is it {l.Short}? Is it only you?\" A look past your shoulder, up the street and down it.",
                        _ => $"\"{Organizations.Capital(d.What)},\" you're told. \"That's what it was for. You'd think it'd be paid for by now.\""
                    };
                    if (d.Disputes) how = $"\"I paid that. I put it in {l.CallerName}'s hand on Friday, and I watched him put it in his hat.\"";
                    var c = new List<Choice>();
                    if (j != null && d.Asked != r.Night)
                    {
                        c.Add(C("w15.debtask/" + id, $"{D(j.Expected)} is what he's asking. What can you manage?"));
                        c.Add(C("w15.debtlean/" + id, "You'll find it. Now."));
                    }
                    if (r.Money >= Mathf.Min(d.Each, d.Owed)) c.Add(C("w15.debtpay/" + id, $"I'll see to this week's ({D(Mathf.Min(d.Each, d.Owed))})."));
                    if (j == null && r.Money >= d.Owed && d.Owed > d.Each) c.Add(C("w15.debtall/" + id, $"I'll clear it. All of it ({D(d.Owed)})."));
                    if (j != null) c.Add(C("w15.debtwait/" + id, "Take a few days. I never found you."));
                    c.Add(C("bye", j != null ? "Think about it." : "I hope it comes right."));
                    return Tell(who, how, c.ToArray());
                }
                case "debtask": case "debtlean":
                {
                    if (d.Asked == r.Night) return Tell(who, "\"I gave you what there was. There isn't a second one behind it.\"");
                    bool lean = what == "debtlean";
                    int got = Owed.Gives(d, lean, r);
                    Owed.Took(d, got, lean, r);
                    if (got == 0) return Over(lean ? "You lean, and there's nothing there to lean on. An empty tea tin is held out so you can see the bottom of it. Behind the door a child has stopped making a noise." : "\"Nothing. I'm sorry. I'm telling you to your face, that's worth something, isn't it?\"", 0);
                    return Over(lean ? $"It was in the clock. {D(got)}, and the hand shakes giving it. The door's shut on you quietly, the way one shuts it on a dog." : got >= d.Each ? $"\"Count it.\" You don't. {D(got)}. It seems to matter, that you don't." : $"{D(got)}. \"It's a part of it. Tell him it's a part of it, will you? Say it like that.\"", got);
                }
                case "debtwait":
                    Owed.Waits(d, r);
                    r.Name.Did("kindness", true, r.Night, "giving " + d.Name + " time");
                    return Over("\"You never...\" It takes a while to go in. \"No. No, you never did. Thank you. I don't know who you are, but thank you.\"", 0);
                default:
                {
                    int paid = Owed.Covers(d, what == "debtall" ? d.Owed : d.Each, r);
                    if (paid == 0) return Tell(who, "You count what you have, and it isn't enough. You're both polite about it.");
                    if (j != null) { j.Carried += paid; j.Step = "back"; }
                    return Tell(who, d.Mood == "paid" ? "You're looked at as if you'd said it in Latin. Then the wall is needed, to stand against. \"Why?\" It's a hard one. You say you were passing." : $"{D(paid)}. \"I'll pay you back,\" you're told, and it's so clearly meant that neither of you mentions it again.").Do("living", "covered:" + paid);
                }
            }
        }

        /// <summary>At an ordinary door, somebody who owes: opened on the chain.</summary>
        Page Doorstep(string who, TalkContext x)
        {
            var d = Owed.Book.Find(k => k.Who == who);
            if (d == null) return null;
            if (x.GunOut) { var away = Tell(who, "The door is already closing. \"I've got children in here!\"", C("holster", "(Put it away.)")); away.Choices.RemoveAll(c => c.Id == "bye"); return away; }
            if (!d.Open) return Tell(who, d.Mood == "paid" ? "The door opens all the way. \"Mr. Mercer. I'd ask you in, but it's wash day.\" It's the first time you've seen the hall behind it. There's a lamp on." : "Nobody.");
            var y = r.Memory.Attitude(who, r.Night);
            string hello = y.y >= 2.5f ? $"The chain comes off. \"It's you,\" says {d.Name}. \"Come in out of the light, quick.\"" : y.x >= 2.5f ? $"{d.Name} sees who it is, and opens the door, because of what happened the last time. \"Please. Not on the landing.\"" : d.Mood == "desperate" ? $"An eye, and the chain. \"I've told them. I've told them Friday,\" says {d.Name}." : $"The door opens on its chain. \"{d.Name},\" you're told. \"Who's asking?\"";
            d.Known = true;
            var page = Tell(who, hello, C("w15.debt/" + d.Id, $"It's about what you owe {Debts.Of(d.Lender).Short}."), C("bye", "Wrong door."));
            return page;
        }

        // ------------------------------------------------------------------ the foreman

        Page Foreman(TalkContext x)
        {
            var p = Tell("foreman", x.Clock is { Hour: >= 20f or < 5f } ? "\"Site's shut.\" The foreman has a lantern and a thermos, and would like to be left with both. \"There's holes. You'd fall in one, and I'd have the paperwork.\"" : (r.Night % 3) switch
            {
                0 => "\"Four floors, steam heat, and a man in a uniform at the door,\" says the foreman. \"And I'll never see the inside of it once the glass is in.\"",
                1 => "\"Mind the pit. We're pouring tomorrow, if the frost holds off, and the lorry comes, and nobody's drunk.\"",
                _ => "\"There was a family of nine where you're standing. Gone to Cicero, they said. They left a chair.\" The foreman is sitting on it."
            });
            LivingChoices("foreman", "hello", p, x);
            return p;
        }
    }
}
