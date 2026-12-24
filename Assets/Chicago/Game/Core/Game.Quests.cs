using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using Script = Chicago.Simulation.Quests.Script;

namespace Chicago
{
    /// <summary>
    /// U013: the quests in the running game: where Danny is, for those that ask after it; the card that says what has changed;
    /// their sheets in the journal, their marks on the map; and what the developer tools may do to them. All of it from the data.
    /// </summary>
    public partial class Game
    {
        const float DoorOnFoot = 90f, DoorByCar = 320f, Stopped = 45f;
        float questsDue;
        Dictionary<string, Vector2> questDoors;

        void TickQuests(float dt)
        {
            if ((questsDue -= dt) <= 0)
            {
                questsDue = .5f;
                Whereabouts();
                var left = Rackets.Quests.Update(Rackets);
                if (left.Count > 0) AffairDoes(string.Join(";", left));
            }
            if (!Talk.Going) TellQuests();
        }

        /// <summary>The room he is in, the doors he stands before (a car has to have stopped), whether he sits in one.</summary>
        void Whereabouts()
        {
            var book = Rackets.Quests;
            questDoors ??= Script.All.Values.SelectMany(q => q.Steps.Select(s => s.Auto).Concat(q.Steps.Select(s => s.After)).Concat(q.Ends.Select(e => e.Auto))).SelectMany(QuestCheck.Atoms)
                .Select(a => a.TrimStart('!')).Where(a => a.StartsWith("at.")).Select(a => a.Substring(3)).Distinct().Where(id => DoorOf(id) != null).ToDictionary(id => id, id => DoorOf(id).Value);
            book.Minute = Clock.Minute;
            book.Here = Rooms.Current?.Data.id ?? "";
            book.Driving = Player.Car != null;
            book.Near.Clear();
            if (book.Here != "" || Below.Deep(Player.Pos) || book.Driving && Player.Car.Speed > Stopped) return;
            float far = book.Driving ? DoorByCar : DoorOnFoot;
            foreach (var d in questDoors) if ((d.Value - Player.Pos).sqrMagnitude < far * far) book.Near.Add(d.Key);
        }

        /// <summary>One card for each quest that moved, however much of it did.</summary>
        void TellQuests()
        {
            var words = Rackets.Quests.Words;
            if (words.Count == 0) return;
            foreach (var g in words.GroupBy(w => w.Quest).ToList())
            {
                if (!Script.All.TryGetValue(g.Key, out var q)) continue;
                var end = g.LastOrDefault(w => w.Kind is "won" or "lost" or "missed");
                bool taken = g.Any(w => w.Kind == "taken"), offered = g.Any(w => w.Kind == "new");
                var s = Rackets.Quests.Of(q.Id);
                if (taken && end == null && journal.Followed == "") journal.Followed = "quest_" + q.Id;
                if (end != null) hud.Card(end.Kind == "won" ? "SETTLED" : end.Kind == "lost" ? "IT WENT WRONG" : "TOO LATE", q.Title, end.Text, end.Kind == "won" ? "ui/quest_won" : "ui/quest_lost");
                else if (taken) hud.Card("TAKEN ON", q.Title, NextStep(q, s)?.Text ?? q.About, "ui/quest_new");
                else if (offered) hud.Card("NEW IN THE JOURNAL", q.Title, q.About, "ui/quest_new");
                else if (NextStep(q, s) is { } next) hud.Card("IN THE JOURNAL", q.Title, next.Text, "ui/quest_step");
            }
            words.Clear();
            objectiveDue = 0;
        }

        /// <summary>What is to be done next: the first step that is open and has to be done, or any that may be.</summary>
        static Script.Step NextStep(Script.Quest q, Quests.State s)
        {
            var open = q.Steps.Where(t => s.Open.Contains(t.Id) && !s.Done.Contains(t.Id) && StillOpen(q, t, s)).ToList();
            return open.Find(t => !t.Optional) ?? open.FirstOrDefault();
        }

        /// <summary>A way that has closed since (the coal is in his own car by now) is no longer one.</summary>
        static bool StillOpen(Script.Quest q, Script.Step t, Quests.State s) => !QuestCheck.Atoms(t.After).Any(a => a.StartsWith($"!q.{q.Id}/") && s.Done.Contains(a.Substring(q.Id.Length + 4)));

        string PlaceName(string id) => Rooms.PlaceOf(id)?.Plan.name ?? id;

        /// <summary>The quests Danny has heard of, as the journal has them: nothing he doesn't know, not even that there is more to know.</summary>
        void QuestSheets(List<CaseEntry> into)
        {
            var book = Rackets.Quests;
            bool Heard(Script.Quest q) => book.Of(q.Id) is { Stage: not "" } s && !(s.Stage == "missed" && s.Outcome == "");
            foreach (var arc in Script.Arcs.Values)
            {
                var chapters = Script.InArc(arc.Id).Where(Heard).ToList();
                foreach (var q in chapters)
                {
                    var s = book.Of(q.Id);
                    var c = new CaseEntry
                    {
                        Id = "quest_" + q.Id, Title = q.Title, Giver = QuestBook.Person(q.Giver), Kind = q.Kind == "story" ? CaseEntry.Kinds.Assignment : CaseEntry.Kinds.Errand,
                        Story = arc.Name, StoryAbout = arc.About, StoryOrder = arc.Order, Main = arc.Main, About = q.About, Reward = q.Reward, Night = s.Night,
                        State = s.Stage switch { "offered" => CaseEntry.States.Available, "active" => CaseEntry.States.Active, "won" => CaseEntry.States.Done, _ => CaseEntry.States.Failed }
                    };
                    foreach (var o in chapters) c.Chain.Add((o.Title, book.Of(o.Id).Stage switch { "won" => CaseEntry.States.Done, "active" => CaseEntry.States.Active, "offered" => CaseEntry.States.Available, _ => CaseEntry.States.Failed }, o == q));
                    c.ChainOpen = !chapters.Exists(o => o.Final && book.Of(o.Id).Over);
                    foreach (var need in q.Needs.Append(q.When).SelectMany(QuestCheck.Atoms).Where(a => a.StartsWith("q.")))
                        if (Script.All.TryGetValue(QuestCheck.Split(need).id, out var from) && from != q && book.Of(from.Id).Over && Heard(from) && !c.CameOf.Contains(from.Title)) c.CameOf.Add(from.Title);
                    c.Persons.Add(QuestBook.Person(q.Giver));
                    if (s.Stage != "offered")
                        foreach (var t in q.Steps.Where(t => s.Open.Contains(t.Id)))
                        {
                            bool done = s.Done.Contains(t.Id);
                            if (!done && (s.Over || !StillOpen(q, t, s))) continue;
                            c.Steps.Add(new CaseEntry.Step { Text = t.Text, Done = done, Optional = t.Optional });
                            if (t.Who != "" && !c.Persons.Contains(QuestBook.Person(t.Who)) && !t.Who.EndsWith("_desk") && !t.Who.EndsWith("_records")) c.Persons.Add(QuestBook.Person(t.Who));
                            if (t.Place == "") continue;
                            string name = PlaceName(t.Place);
                            if (!c.Places.Contains(name)) c.Places.Add(name);
                            if (!done && DoorOf(t.Place) is { } door && !c.Marks.Exists(m => m.name == name)) c.Marks.Add((name, door));
                        }
                    if (s.Stage == "active" && NextStep(q, s) is { } next)
                    {
                        c.Objective = next.Text;
                        if (DoorOf(next.Place) is { } to) { CaseMark(c, to, PlaceName(next.Place)); c.PlaceId = next.Place; if (next.Who != "" && !IsThing(next.Who)) c.WhoId = next.Who; }
                        if (q.Late > 0) { int left = q.Late - (Rackets.Night - s.Begun); if (left <= 2) c.Urgent = left <= 1 ? "Tonight, or not at all." : "It won't keep much longer."; }
                    }
                    if (s.Stage == "offered")
                    {
                        c.Objective = $"{c.Giver} is waiting for an answer.";
                        c.WhoId = q.Giver;
                        var at = Rooms.Places.Find(p => p.Plan.people.Any(o => o.id == q.Giver) || p.Plan.spots.Any(o => o.id == q.Giver));
                        if (at != null) { c.Places.Add(at.Plan.name); if (DoorOf(at.Plan.id) is { } door) { CaseMark(c, door, at.Plan.name); c.PlaceId = at.Plan.id; c.Objective = $"Give {c.Giver} your answer: {at.Plan.name}."; } }
                        if (q.Window > 0) c.Urgent = "It won't wait for ever.";
                    }
                    if (s.Over) c.Ending = s.Stage == "missed" ? q.Missed : q.EndOf(s.Outcome)?.Text ?? "";
                    if (q.Again > 0 && s.Times > 0) c.Notes.Add(s.Times == 1 ? "You've done this once." : $"You've done this {s.Times} times.");
                    into.Add(c);
                }
            }
        }

        // ------------------------------------------------------------------ the developer tools

        internal Dictionary<string, string> QuestPlaces() => Rooms.Places.Where(p => !string.IsNullOrEmpty(p.Plan.id)).GroupBy(p => p.Plan.id).ToDictionary(g => g.Key, g => g.First().Plan.name);

        // for the smoke run
        internal Vector2? QuestDoor(string place) => DoorOf(place);
        internal string CardUp => hud.CardUp;
        internal Journal Notes => journal;
        internal StreetData[] StreetPlan => data.streets;

        internal string DevCheckQuests()
        {
            var c = QuestCheck.Run(QuestPlaces());
            foreach (var f in c.Faults) Debug.Log("[quests] " + f);
            int bad = c.Errors.Count();
            return bad == 0 ? $"{Script.All.Count} quests, nothing wrong with them{(c.Faults.Count > 0 ? $"; {c.Faults.Count} warnings" : "")}." : $"!{bad} wrong: {string.Join(" | ", c.Errors.Take(4))}";
        }

        internal string DevForgetQuests() { Rackets.Quests.Book.Clear(); return Moved("No quest has begun. What they paid, and what people remember, stays."); }

        /// <summary>What it waits for, line by line, and how each stands now.</summary>
        internal string DevQuestNeeds(Script.Quest q)
        {
            var words = new QuestBook(QuestPlaces());
            var r = Rackets;
            string Line(string when) => string.Join(", ", when.Split(new[] { " or " }, System.StringSplitOptions.None).Select(alt => string.Join(" + ", alt.Split('&').Select(a => $"[{(Affairs.Holds(a.Trim(), r, Clock.Minute, Talk.Met.Contains) ? "x" : "  ")}] {words.Say(a.Trim())}"))));
            var all = q.Needs.Count == 0 ? new List<string> { "waits for nothing" } : q.Needs.Select(Line).ToList();
            if (q.When != "") all.Add("while " + Line(q.When));
            var leads = Script.All.Values.Where(o => o != q && o.Needs.Append(o.When).SelectMany(QuestCheck.Atoms).Any(a => a.TrimStart('!').StartsWith("q.") && QuestCheck.Split(a.TrimStart('!')).id == q.Id)).Select(o => o.Title).ToList();
            return $"Way in: {string.Join("  OR  ", all)}{(leads.Count > 0 ? $"\nLeads to: {string.Join(", ", leads)}" : "")}";
        }

        internal string DevQuestState(Script.Quest q)
        {
            var s = Rackets.Quests.Of(q.Id);
            string now = s.Stage switch
            {
                "" => Rackets.Quests.Available(q, Rackets, Talk.Met.Contains) ? $"could be had now, from {QuestBook.Person(q.Giver)}" : "not to be had yet",
                "offered" => $"offered on night {s.Night}", "active" => $"in hand since night {s.Begun}; done: {(s.Done.Count == 0 ? "nothing" : string.Join(", ", s.Done))}; open: {string.Join(", ", s.Open.Except(s.Done))}",
                _ => $"{s.Stage} ({(s.Outcome == "" ? "never heard of it" : s.Outcome)}) on night {s.Night}" + (s.Times > 1 ? $", {s.Times} times" : "")
            };
            return $"{q.Id}: {now}\n{DevQuestNeeds(q)}";
        }

        internal string DevQuest(string what, string id, string arg = "")
        {
            var q = Script.All[id];
            var book = Rackets.Quests;
            Whereabouts();
            List<string> left;
            switch (what)
            {
                case "offer": left = book.Do("offer", id, "", Rackets); break;
                case "start": left = book.Force(id, Rackets); break;
                case "step": left = book.Do("did", id, arg, Rackets); break;
                case "end": left = book.ForceEnd(id, arg, Rackets); break;
                case "miss":
                    book.Do("offer", id, "", Rackets);
                    for (int i = 0; i < 40 && book.Of(id).Stage == "offered"; i++) { book.Of(id).Since--; if (Rackets.Night - book.Of(id).Since >= q.Window) return Moved($"\"{q.Title}\" goes by when this night is over."); }
                    return Moved($"\"{q.Title}\" is not waiting any more.");
                default: book.Forget(id); return Moved($"\"{q.Title}\" has not begun. What it paid, and what people remember of it, stays.");
            }
            if (left.Count > 0) AffairDoes(string.Join(";", left));
            var s = book.Of(id);
            return Moved(s.Over ? $"\"{q.Title}\" is over: {s.Outcome}." : $"\"{q.Title}\": {(NextStep(q, s)?.Text ?? "offered")}");
        }

        /// <summary>The first line of what it needs, made so by its own quests' own endings.</summary>
        internal string DevQuestOpen(string id)
        {
            var q = Script.All[id];
            if (q.Needs.Count == 0) return "It waits for nothing.";
            foreach (string need in q.Needs)
            {
                if (!QuestCheck.Atoms(need).All(a => a.StartsWith("q."))) continue;
                foreach (string a in QuestCheck.Atoms(need))
                {
                    var (of, sign, rest) = QuestCheck.Split(a);
                    var o = Script.All[of];
                    string end = o.EndOf(rest)?.Id ?? o.Ends.Find(e => rest != "lost" ? e.Won : !e.Won)?.Id ?? o.Ends[0].Id;
                    for (int times = sign == '>' ? int.Parse(rest) + 1 : 1; times > 0 && !Affairs.Holds(a, Rackets, Clock.Minute); times--)
                    {
                        int before = Rackets.Quests.Of(of).Times;
                        var past = Rackets.Quests.Of(of).Past.ToList();
                        DevQuest("end", of, end);
                        Rackets.Quests.Of(of).Times += before;
                        foreach (string p in past) if (!Rackets.Quests.Of(of).Past.Contains(p)) Rackets.Quests.Of(of).Past.Add(p);
                    }
                }
                return Moved($"The way into \"{q.Title}\" is open: {new QuestBook(QuestPlaces()).Say(need).Replace("**", "").Replace("`", "")}.");
            }
            return "!Its way in is not through other quests.";
        }

        internal string DevQuestGo(string id)
        {
            var q = Script.All[id];
            var s = Rackets.Quests.Of(id);
            if (s.Stage != "active") return DevToPerson(q.Giver);
            var t = NextStep(q, s);
            if (t == null || t.Place == "") return "!It has nowhere to go now.";
            return t.Who != "" && Rooms.PlaceOf(t.Place) is { } p && p.Plan.people.Any(o => o.id == t.Who) ? DevToPerson(t.Who)
                : QuestCheck.Atoms(t.Auto).Any(a => a.StartsWith("at.")) && DoorOf(t.Place) is { } door ? DevGo(door, null, PlaceName(t.Place)) : DevGo(default, t.Place, PlaceName(t.Place));
        }
    }
}
