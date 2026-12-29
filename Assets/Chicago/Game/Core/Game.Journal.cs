using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>U003: the journal (J) over the casebook, and the followed objective on the HUD and both maps.</summary>
    public partial class Game
    {
        Journal journal;

        void MakeJournal()
        {
            journal = new Journal(transform) { Ways = WaysTo };
            journal.Map += JournalToMap;
            hud.CardShown += s => sounds.Tap(s, -7f);
            journal.Follow += id => hud.Notice(id == "" ? "You stop following it." : "Marked on your map.");
        }

        /// <summary>U013: from a sheet to the atlas, opened where the work is.</summary>
        internal void JournalToMap(CaseEntry c)
        {
            if (c.Where is not { } at) return;
            journal.Hide();
            OpenMap();
            Sheet.LookClose(at);
        }

        Vector2? DoorOf(string place)
        {
            var p = Rooms.PlaceOf(place);
            // U014: a floor up, or a back room: by the house's own street door
            if (p != null && (p.Plan.level != 0 || p.Plan.doors.Length == 0 || p.Plan.doors[0].inner) && !Below.Is(p.Plan.building))
                p = Rooms.Places.Find(o => o.Plan.building == p.Plan.building && o.Plan.level == 0 && o.Plan.doors.Any(d => !d.inner)) ?? p;
            if (p == null || p.Plan.doors.Length == 0) return null;
            return Room.Outside(p.Plan, p.Plan.doors.FirstOrDefault(d => !d.inner) ?? p.Plan.doors[0], 20f);
        }

        /// <summary>Every case sheet: Rourke's job and the Thompson here, the rest from the missions.</summary>
        List<CaseEntry> Cases()
        {
            var all = new List<CaseEntry>();
            QuestSheets(all);   // U013
            RourkeSheet(all);
            ThompsonSheet(all);
            MissionCases(all);
            RunsSheet(all);
            PoliceSheet(all);
            Under("Odd Jobs", 104);
            HarborSheets(all);   // U009
            Under("The Harbor", 102);
            AffairSheets(all);   // U011
            Under("Other People's Troubles", 101);
            return all;

            // U013: the older work under headings of its own
            void Under(string story, int order)
            {
                foreach (var c in all.Where(c => c.Story == ""))
                    (c.Story, c.StoryOrder) = c.Giver == "Rourke" ? ("Working for Rourke", 100) : c.Id == "police_tonight" ? ("The Police", 103) : (story, order);
            }
        }

        /// <summary>U007: where somebody stands in a room, under the street or in it, as the map shows it.</summary>
        Vector2? WhereIs(string person)
        {
            foreach (var p in Rooms.Places)
            {
                foreach (var o in p.Plan.people) if (o.id == person) return Below.Up(o.pos);
                foreach (var s in p.Plan.spots) if (s.id == person) return Below.Up(s.pos);
            }
            return null;
        }

        /// <summary>U007: the run Danny is on, and the last few he did or lost.</summary>
        void RunsSheet(List<CaseEntry> into)
        {
            var s = Rackets.Smuggling;
            for (int i = System.Math.Max(0, s.Done.Count - 3); i < s.Done.Count; i++)
            {
                var run = s.Done[i];
                var k = Smuggling.Of(run.Kind);
                var d = new CaseEntry { Id = $"run_{run.Kind}_{run.Night}", Title = $"Carrying for {k.GiverName}", Giver = k.GiverName, Kind = CaseEntry.Kinds.Errand,
                    State = run.Stage == "delivered" ? CaseEntry.States.Done : CaseEntry.States.Failed };
                d.Things.Add($"{run.Qty} {k.Goods}");
                d.Known.Add(run.Stage == "delivered" ? $"Delivered to {k.RecipientName}. Paid {Rackets.Dollars(run.Pay)}." : $"Lost: {run.Outcome}. {k.GiverName} won't forget it.");
                into.Add(d);
            }
            if (s.Current is not { } now || s.Job is not { } job) return;
            var c = new CaseEntry { Id = "run_" + now.Kind, Title = $"Carrying for {job.GiverName}", Giver = job.GiverName, Kind = CaseEntry.Kinds.Errand, State = CaseEntry.States.Active };
            c.Things.Add($"{now.Qty} {job.Goods}" + (job.Crate ? " - in your arms, for anybody to see" : " - under your coat"));
            c.Persons.Add($"{job.RecipientName} - pays {Rackets.Dollars(now.Pay)} on delivery");
            c.Places.Add(job.PlaceName);
            c.Known.Add(job.Why);
            if (s.Taken) { c.Objective = $"Pick up the goods: {job.PickupName}."; CaseMark(c, WhereIs(job.Pickup), job.PickupName); }
            else { c.Objective = $"Deliver to {job.RecipientName}."; CaseMark(c, WhereIs(job.Recipient), job.RecipientName); }
            if (job.Risk >= 3) c.Unknown.Add("Whether anybody else knows about this delivery.");
            into.Add(c);
        }

        /// <summary>U007: the police's work, as far as Danny has seen it or heard of it.</summary>
        void PoliceSheet(List<CaseEntry> into)
        {
            var known = new List<string>();
            foreach (var o in KnownOperations())
                known.Add(o.Kind switch
                {
                    "watch" or "stakeout" => $"A plainclothesman watching {o.Name}.",
                    "checkpoint" => "A patrolman stopping cars" + (o.District != "" ? $" in {o.District}." : "."),
                    "roadblock" => $"A roadblock in {o.District}.",
                    "raid" => $"The police raided {o.Name}: {(o.Outcome == "nothing" ? "they found nothing" : "they carried out " + o.Outcome)}.",
                    _ => o.Reason
                });
            var i = Rackets.Intel;
            if (known.Count == 0 && i.Description < .3f) return;
            var c = new CaseEntry { Id = "police_tonight", Title = "The police", Giver = "", Kind = CaseEntry.Kinds.Lead, State = CaseEntry.States.Hunch };
            c.Known.AddRange(known);
            if (i.Description >= .3f) c.Known.Add(i.Description >= .7f ? "The precinct has a good description of you. Coppers look twice." : "Witnesses have been describing somebody like you.");
            c.Unknown.Add("What else the precinct knows, and where its men will be tomorrow.");
            c.Objective = known.Count > 0 ? known[0] : c.Known[0];
            into.Add(c);
        }

        /// <summary>The original's Casebook._rourke_job, word for word.</summary>
        void RourkeSheet(List<CaseEntry> into)
        {
            var j = Rackets.Job;
            if (j.Stage == RourkeJob.Stages.NotOffered) return;
            var c = new CaseEntry { Id = "rourke_lindqvist", Title = "Collecting at Lindqvist's", Giver = "Rourke", Kind = CaseEntry.Kinds.Assignment, State = CaseEntry.States.Active };
            c.Things.Add("Protection money - collected at Lindqvist Hardware without Rourke's say-so");
            c.Persons.Add("Mr. Rourke - your boss; his corner table at the Copper Owl");
            c.Persons.Add("Mr. Lindqvist - owns Lindqvist Hardware");
            c.Places.Add("The Copper Owl, Marlowe Avenue");
            c.Places.Add("Lindqvist Hardware");
            c.Known.Add("Somebody's been collecting at Lindqvist Hardware, and it isn't Rourke's people.");
            if (j.KnowsCulprit)
            {
                c.Persons.Add("Lefty Moran - camel coat, white hat; from the North Side");
                c.Places.Add("Outside Doyle's Garage, Pruitt Street (Lefty's corner)");
                c.Known.Add("It's Lefty Moran: eight dollars every Friday for a month, or the windows go.");
                c.Known.Add("He stands about outside Doyle's Garage on Pruitt Street.");
            }
            if (j.Learned.Contains("tip"))
            {
                c.Persons.Add("Eddie - Lindqvist's back room");
                c.Known.Add("Eddie says Lefty leads with his right and drops his left shoulder when he does.");
            }
            void Mark(Vector2? at, string name) { c.Where = at; c.WhereName = name; }
            switch (j.Stage)
            {
                case RourkeJob.Stages.Offered:
                    c.State = CaseEntry.States.Available;
                    c.Standing = "Rourke has offered you the job. He's waiting on an answer.";
                    c.Unknown.Add("Who's doing the collecting.");
                    c.Leads.Add("Tell Rourke yes, or put it off - he won't wait for ever.");
                    Mark(DoorOf("copper_owl"), "Rourke");
                    break;
                case RourkeJob.Stages.Accepted:
                case RourkeJob.Stages.Resolved:
                    c.Known.Add("You took the job.");
                    if (j.Outcome != "")
                    {
                        c.Standing = "Lefty's settled. Rourke will want to hear how it went.";
                        c.Known.Add(OutcomeLine(j.Outcome));
                        if (j.Recovered > 0) c.Things.Add($"{Rackets.Dollars(j.Recovered)} Lefty handed back");
                        c.Leads.Add("Tell Rourke at his table in the Copper Owl.");
                        Mark(DoorOf("copper_owl"), "Rourke");
                    }
                    else if (!j.KnowsCulprit)
                    {
                        c.Standing = "Find out who's been collecting at Lindqvist Hardware.";
                        c.Unknown.Add("Who's doing the collecting, and where to find him.");
                        c.Leads.Add("Ask Mr. Lindqvist himself - he'll know who comes round on Fridays.");
                        Mark(DoorOf("hardware"), "Mr. Lindqvist");
                    }
                    else
                    {
                        c.Standing = "Settle it with Lefty Moran.";
                        c.Unknown.Add("Whether Lefty can be talked round, or has to be leaned on.");
                        if (!j.Learned.Contains("tip"))
                        {
                            c.Unknown.Add("How Lefty handles himself in a fight.");
                            c.Leads.Add("Eddie in Lindqvist's back room knows everybody's business.");
                        }
                        c.Leads.Add("Talk to him, lean on him, or use your fists. Nobody needs shooting.");
                        if (!j.LeftyShot) Mark(Lefty.Corner, "Lefty Moran");
                    }
                    break;
                case RourkeJob.Stages.Reported:
                    if (j.Outcome == "" && j.Told == "handled")
                    {
                        c.Standing = "You told Rourke it was handled. It isn't - Lefty's still collecting.";
                        c.Known.Add("Rourke thinks the job's done.");
                        c.Unknown.Add("How long before Rourke hears otherwise.");
                        c.Leads.Add("Make it true: settle it with Lefty before the talk reaches Rourke.");
                        Mark(Lefty.Corner, "Lefty Moran");
                    }
                    else
                    {
                        c.State = CaseEntry.States.Done;
                        c.Standing = "Done. " + VerdictLine(j.Verdict);
                        if (j.Outcome != "") c.Known.Add(OutcomeLine(j.Outcome));
                        c.Known.Add($"You told Rourke: {ToldLine(j.Told)}.");
                    }
                    break;
                case RourkeJob.Stages.Declined:
                    c.State = CaseEntry.States.Done;
                    c.Standing = "You turned Rourke down. Somebody else got the job.";
                    break;
                case RourkeJob.Stages.Moot:
                    c.State = CaseEntry.States.Done;
                    c.Standing = "Lefty Moran's dead. There's nothing left to settle.";
                    break;
            }
            c.Objective = c.Standing;
            into.Add(c);
        }

        static string OutcomeLine(string o) => o switch
        {
            "deal" => "Lefty listened to reason and handed back what he had.",
            "backed_down" => "Lefty backed down when you leaned on him.",
            "beaten" => "You beat Lefty in a fair fight. He's off Lindqvist's back.",
            "killed" => "Lefty Moran is dead.",
            _ => "It's settled."
        };

        static string ToldLine(string t) => t switch
        {
            "handled" => "it was handled", "deal" => "you talked Lefty round", "backed_down" => "Lefty backed down", "beaten" => "you beat him", "killed" => "Lefty's dead",
            _ => "how it went"
        };

        static string VerdictLine(string v) => v switch
        {
            "pleased" => "Rourke was pleased.", "satisfied" => "Rourke was satisfied.", "uneasy" => "Rourke was uneasy about how it went.",
            "lied_to" => "Rourke knows you lied to him.", "disappointed" => "Rourke was disappointed.", _ => ""
        };

        /// <summary>The original's Casebook._thompson.</summary>
        void ThompsonSheet(List<CaseEntry> into)
        {
            var l = Rackets.Loan;
            if (!l.Out && l.Lent == 0) return;
            var c = new CaseEntry { Id = "thompson", Title = "Eddie's Thompson", Giver = "Your own", Kind = CaseEntry.Kinds.Errand, State = l.Out ? CaseEntry.States.Active : CaseEntry.States.Done };
            c.Things.Add("A Thompson submachine gun - Eddie's, on loan");
            c.Persons.Add("Eddie - Lindqvist's back room");
            c.Places.Add("Lindqvist Hardware (the back room)");
            if (l.Out)
            {
                c.Standing = "On loan to you. It goes back to Eddie.";
                c.Known.Add("Eddie holds your deposit till it's back; he keeps a dollar for his trouble.");
                if (l.Overdue(Rackets.Night)) c.Known.Add($"He's been waiting on it {Rackets.Night - l.Since} nights.");
                c.Leads.Add("Bring it back to the back room of Lindqvist Hardware.");
                c.Where = DoorOf("hardware");
                c.WhereName = "Eddie";
                c.Sure = l.Overdue(Rackets.Night);
            }
            else c.Standing = "Back with Eddie.";
            c.Objective = c.Standing;
            into.Add(c);
        }

        /// <summary>The people Danny has met, and how they stand with him (the original's notebook of persons).</summary>
        List<string> PeopleLines()
        {
            var lines = new List<string>();
            var ids = new HashSet<string>(Talk.Met.Where(Conversations.Names.ContainsKey));
            foreach (var k in Rackets.Memory.Entries.Keys) if (Conversations.Names.ContainsKey(k)) ids.Add(k);
            foreach (var id in ids.OrderBy(i => Conversations.Names[i]))
            {
                var a = Rackets.Memory.Attitude(id, Rackets.Night);
                string mood = a.x > 2.5f ? "afraid of you" : a.y > 2f ? "warm to you" : a.y < -2f ? "has no use for you" : a.x > 1f ? "wary of you" : "knows you";
                lines.Add($"{Conversations.Names[id]}   ·   {mood}");
                if (Rackets.Memory.Entries.TryGetValue(id, out var e))
                    foreach (var m in e.Skip(Mathf.Max(0, e.Count - 3)))
                        lines.Add($"  Night {m.Night}: {MemoryWords(m.Kind)}{(string.IsNullOrEmpty(m.Note) ? "" : " - " + m.Note)}");
            }
            if (lines.Count == 0) lines.Add("You haven't got to know anybody yet.");
            return lines;
        }

        static string MemoryWords(string kind) => kind switch
        {
            "threat" => "you threatened them", "favour" => "you did them a favour", "deal" => "you did business", "dispute" => "words were had",
            "lie" => "you lied to them", "broken_promise" => "you broke a promise", "shot" => "you shot them", "heard_threat" => "heard you're dangerous",
            "heard_favour" => "heard you're good for a favour", "arrested" => "heard you got pinched", "took_car" => "heard you took a car",
            "bought_copper" => "heard you bought a copper", "interrupted" => "you broke into her song",
            _ => kind.Replace('_', ' ')
        };

        /// <summary>The notebook: the police (heat in words, who is squared), what the law has cost him, the talk going round.</summary>
        List<string> NotebookLines()
        {
            var r = Rackets;
            var u = r.Underworld;
            var lines = new List<string> { "THE POLICE" };
            float h = u.Heat;
            lines.Add("  " + (h >= Corruption.TooHot ? "The precinct is hot for you. No copper will take your money now." : h >= 2f ? "The precinct has heard your name." : h > .5f ? "A few coppers know your face." : "The police have nothing on you."));
            int wanted = Police.Wanted;
            if (wanted > 0) lines.Add("  Right now: " + Police.WantedWords(wanted).ToLowerInvariant() + ".");
            foreach (var row in u.Rows(r.Night)) lines.Add("  " + row);
            if (r.Arrests > 0 || r.Fines > 0) lines.Add($"  Taken in {r.Arrests} time{(r.Arrests == 1 ? "" : "s")}; fines paid {Rackets.Dollars(r.Fines)}.");
            if (r.DoctorFees > 0) lines.Add($"  Doc Pettibone's fees: {Rackets.Dollars(r.DoctorFees)}.");
            if (r.Thefts.Stolen > 0 || r.Thefts.Taken.Count > 0) lines.Add($"  Cars taken: {r.Thefts.Stolen + r.Thefts.Taken.Count}; seen at it {r.Thefts.Witnessed} time{(r.Thefts.Witnessed == 1 ? "" : "s")}.");
            lines.Add("");
            lines.AddRange(StreetLines());   // U008
            lines.Add("");
            lines.Add("THE TALK");
            int n = 0;
            foreach (var item in r.Rumours.Items.OrderByDescending(i => i.Night))
            {
                if (n++ >= 6) break;
                lines.Add($"  Night {item.Night}: {RumourWords(item)}");
            }
            if (n == 0) lines.Add("  Nobody's talking about you. Yet.");
            lines.Add("");
            lines.AddRange(PlaceLines());   // U011
            return lines;
        }

        static string RumourWords(Rumours.Item r) => r.Kind switch
        {
            "shot" => $"word is you shot {r.Text}", "arrested" => "word is you got pinched", "squared" => $"word is you squared a copper {r.Text}",
            "lie" => "word is you lied to Rourke", "job_beaten" => "word is you beat Lefty Moran", "job_killed" => "word is Lefty Moran is dead",
            "job_deal" => "word is you talked Lefty round", "job_backed_down" => "word is Lefty backed down to you", "job_lost" => "word is Lefty beat you in the street",
            _ => r.Kind.Replace('_', ' ').Replace("job ", "")
        };

        /// <summary>While the journal is open it has the keys; J opens it.</summary>
        bool JournalKeys()
        {
            if (journal.Open)
            {
                var k = Keyboard.current;
                int number = k == null ? -1 : k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3 : k.digit4Key.wasPressedThisFrame ? 4 : -1;
                journal.Keys(GameInput.Pressed(Key.UpArrow) || GameInput.Pressed(Act.Up), GameInput.Pressed(Key.DownArrow) || GameInput.Pressed(Act.Down), GameInput.Pressed(Key.F), number,
                    (GameInput.Pressed(Key.RightArrow) || GameInput.Pressed(Act.Right) ? 1 : 0) - (GameInput.Pressed(Key.LeftArrow) || GameInput.Pressed(Act.Left) ? 1 : 0),
                    (GameInput.Pressed(Key.PageDown) ? 1 : 0) - (GameInput.Pressed(Key.PageUp) ? 1 : 0));
                if (GameInput.Pressed(Act.Map)) { journal.ToMap(); return true; }
                if (GameInput.Pressed(Act.Journal) || GameInput.Pressed(Key.Escape)) { journal.Hide(); sounds.Tap("ui/journal_close", -6f); Resume(); }
                return true;
            }
            if (Mode == Modes.Playing && !Talk.Going && !hud.Covered && !fightDial.Going && GameInput.Pressed(Act.Journal))
            {
                Mode = Modes.Paused;
                Pause(true);
                sounds.Tap("ui/journal_open", -6f);
                journal.Show(Cases(), PeopleLines, NotebookLines, OrganizationLines);
                return true;
            }
            return false;
        }

        /// <summary>The followed case (or Rourke's job by default) on the HUD and the maps.</summary>
        void Objective()
        {
            CaseEntry followed = null;
            if (journal.Followed != "")
            {
                followed = Cases().Find(c => c.Id == journal.Followed);
                if (followed == null || !followed.Open) journal.Followed = "";
            }
            string text = followed is { Story: not "", Steps: { Count: > 0 } } ? $"<b>{followed.Title}</b>\n{followed.Objective}" : followed != null ? followed.Standing != "" ? followed.Standing : followed.Objective : Followed();
            Vector2? at = followed?.Where;
            // U015: work in hand, in a line under whatever else there is; it leads the way only when nothing else does
            var work = WorkInHand();
            if (work.line != "") text = (text != "" ? text + "\n" : "") + $"<color=#b8a888>{work.line}</color>";
            string followedId = followed?.Id ?? "", followedPlace = followed?.WhereName;
            if (at == null && followed == null && work.at != null) (at, followedId, followedPlace) = (work.at, "work", work.place);
            hud.Law(Police.WantedWords(Police.Wanted), text);
            hud.Track(at);
            Guide.Follow(followedId, followedPlace, at);
        }
    }
}
