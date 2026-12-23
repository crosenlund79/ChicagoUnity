using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using Script = Chicago.Simulation.Quests.Script;

namespace Chicago
{
    /// <summary>
    /// U013. -smoke &lt;folder&gt; u013: the validator (and that it notices what is wrong), every quest by every road, everybody and
    /// every door the quests speak of where they say; then in the running game: a quest taken in a talk, the card, the journal,
    /// the atlas, coal in a real car, saves, and every button the developer tools have for quests.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator QuestsAndJournal()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            var roads = new QuestRoads(() => { var r = Copy(game.Rackets); r.Quests = new Quests(); r.Affairs = new Affairs(); r.Money = 60000; return r; }, Check);
            roads.Faults(CityFiles.Text("quests").Replace("\r\n", "\n"), game.QuestPlaces());
            roads.All();
            U013Places();
            yield return U013Taken();
            yield return U013Coal();
            yield return U013Pages();
            yield return U013Save();
            yield return U013Tools();
        }

        /// <summary>Whom and where the quests speak of: there, and by a door one can come to from the street.</summary>
        void U013Places()
        {
            var bad = new List<string>();
            bool There(string who, string place) => game.Rooms.PlaceOf(place) is { } p && (p.Plan.people.Any(o => Conversations.Self(o.id) == who) || p.Plan.spots.Any(s => s.id == who));
            foreach (var q in Script.All.Values)
            {
                if (!game.Rooms.Places.Any(p => p.Plan.people.Any(o => o.id == q.Giver) || p.Plan.spots.Any(s => s.id == q.Giver))) bad.Add($"{q.Id}: {q.Giver} is nowhere");
                foreach (var t in q.Steps)
                {
                    if (t.Place != "" && (game.Rooms.PlaceOf(t.Place) == null || game.QuestDoor(t.Place) == null)) bad.Add($"{q.Id}/{t.Id}: no door to {t.Place}");
                    if (t.Who != "" && !There(t.Who, t.Place)) bad.Add($"{q.Id}/{t.Id}: {t.Who} is not in {t.Place}");
                }
                foreach (var t in q.Talks) if (!game.Rooms.Places.Any(p => There(t.Who, p.Plan.id))) bad.Add($"{q.Id}: {t.Who} is nowhere");
            }
            Check("P: everybody and every door the quests speak of is there", bad.Count == 0, bad.Count == 0 ? $"{Script.All.Values.Sum(q => q.Steps.Count)} steps" : string.Join("; ", bad));
        }

        IEnumerator U013Until(System.Func<bool> so, float most) { float to = Time.realtimeSinceStartup + most; while (!so() && Time.realtimeSinceStartup < to) yield return null; }

        /// <summary>From his mother's sideboard to Feld's counter, in the rooms themselves.</summary>
        IEnumerator U013Taken()
        {
            var r = game.Rackets;
            r.Quests = new Quests(); r.Money = 20000;
            game.DevToPerson("margaret"); yield return Wait(.4f);
            var room = game.Rooms.Current;
            Check("G: in his mother's flat", room?.Data.id == "mother", room?.Data.id);
            game.Talk.Met.Add("margaret");
            game.Talk.With("margaret", room); yield return Wait(.2f);
            Check("G: she can be asked about the watch", game.Talk.Page.Choices.Exists(c => c.Id == "q.mercer_watch/gone"), string.Join(", ", game.Talk.Page.Choices.Select(c => c.Id)));
            yield return Shot("u013_talk");
            yield return Say("margaret", "q.mercer_watch/gone", room);
            Check("G: nothing is shown while she speaks", game.CardUp == "" && r.Quests.Of("mercer_watch").Stage == "offered");
            yield return Over();
            yield return U013Until(() => game.CardUp != "", 3f);
            Check("G: then a card says there is something new", game.CardUp == "NEW IN THE JOURNAL: The Good Watch", game.CardUp);
            yield return Say("margaret", "q.mercer_watch/get", room); yield return Over();
            yield return U013Until(() => game.CardUp.StartsWith("TAKEN ON"), 12f);
            yield return Wait(.4f);
            Check("G: taken on, it is the one he follows", game.CardUp.StartsWith("TAKEN ON") && game.Notes.Followed == "quest_mercer_watch", $"{game.CardUp}; {game.Notes.Followed}");
            yield return Shot("u013_card");
            game.DevToPerson("feld"); yield return Wait(.3f);
            int money = r.Money;
            yield return Say("feld", "q.mercer_watch/pay", game.Rooms.Current); yield return Over();
            Check("G: Feld is paid and the next step is open", r.Money == money - 1400 && r.Quests.Of("mercer_watch").Open.Contains("home"), Rackets.Dollars(r.Money));
            yield return U013Until(() => game.CardUp.StartsWith("IN THE JOURNAL"), 12f);
            Check("G: and a card says what is next", game.CardUp.StartsWith("IN THE JOURNAL"), game.CardUp);
            yield return Wait(.6f);
            yield return Shot("u013_next");
            game.DevToPerson("margaret"); yield return Wait(.3f);
            yield return Say("margaret", "q.mercer_watch/give", game.Rooms.Current); yield return Over();
            yield return U013Until(() => game.CardUp.StartsWith("SETTLED"), 12f);
            Check("G: settled, said so, and no longer followed", game.CardUp.StartsWith("SETTLED") && r.Quests.Of("mercer_watch").Outcome == "returned", game.CardUp);
            yield return Wait(.6f); yield return Shot("u013_settled");
        }

        /// <summary>The coal, with a car of the street that stops at the doors.</summary>
        IEnumerator U013Coal()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.3f);
            var r = game.Rackets;
            r.Quests.Do("take", "people_coal", "", r); r.Quests.Do("did", "people_coal", "yard", r);
            Vector2 yard = game.QuestDoor("marquis").Value, kitchen = game.QuestDoor("kitchen").Value;
            yield return OnStreet(yard); yield return Wait(1.2f);
            Check("C: on foot at the yard, nothing is loaded", !r.Quests.Of("people_coal").Done.Contains("load") && r.Quests.Near.Contains("marquis"));
            var car = game.Parked.First(c => c.Active);
            foreach (var (name, door, step) in new[] { ("the yard", yard, "load"), ("the kitchen", kitchen, "drive") })
            {
                var near = U013Street(door);
                Note($"     {name}: the middle of its street is {(near - door).magnitude:0} px from the door");
                if (Danny.Car != null) Danny.StepOut(near, 0);
                car.Repair(); car.Place(near, 0); car.Active = true;
                Danny.Enter(car); yield return Steps(5);
                game.View.Snap(near);
                yield return U013Until(() => r.Quests.Of("people_coal").Done.Contains(step), 3f);
                Check($"C: a car stopped in the street before {name} will do", r.Quests.Of("people_coal").Done.Contains(step), $"{(car.Pos - door).magnitude:0} px, {car.Speed:0} px/s");
            }
            Check("C: delivered", r.Quests.Of("people_coal").Outcome == "delivered");
            Danny.StepOut(U013Street(kitchen), 0); yield return Steps(5);
        }

        /// <summary>The nearest point of the middle of a street.</summary>
        Vector2 U013Street(Vector2 to)
        {
            Vector2 best = to; float far = float.MaxValue;
            foreach (var s in game.StreetPlan)
            {
                Rect q = s.rect;
                Vector2 at = q.width > q.height ? new Vector2(Mathf.Clamp(to.x, q.xMin + 40, q.xMax - 40), q.center.y) : new Vector2(q.center.x, Mathf.Clamp(to.y, q.yMin + 40, q.yMax - 40));
                if ((at - to).sqrMagnitude < far) (best, far) = (at, (at - to).sqrMagnitude);
            }
            return best;
        }

        /// <summary>The journal with a good deal in it: what is open, settled and gone wrong; a sheet; from it to the atlas.</summary>
        IEnumerator U013Pages()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.3f);
            var r = game.Rackets;
            var j = game.Notes;
            r.Quests = new Quests(); j.Followed = "";
            game.OpenJournal(); yield return Wait(.2f);
            string empty = j.Written;
            Check("J: not a word of what he hasn't heard of", Script.All.Values.All(q => !empty.Contains(q.Title)) && Script.Arcs.Values.All(a => !empty.Contains(a.Name)));
            yield return Shot("u013_journal_empty");
            game.CloseJournal(); yield return Wait(.1f);

            r.Job.Offer(r, false); r.Job.Accept(r); Affairs.Do("hand=2; soup=1", r);
            r.Quests.ForceEnd("mercer_watch", "returned", r); r.Quests.ForceEnd("people_coal", "sold", r); r.Quests.ForceEnd("leech_tickets", "book", r); r.Quests.ForceEnd("squeeze_bills", "league", r);
            r.Quests.Force("people_voice", r); r.Quests.Do("did", "people_voice", "list", r);
            r.Quests.Force("squeeze_vise", r); r.Quests.Do("offer", "mercer_ham", "", r);
            r.Quests.Words.Clear();
            float t = Time.realtimeSinceStartup;
            game.OpenJournal();
            float took = (Time.realtimeSinceStartup - t) * 1000f;
            yield return Wait(.2f);
            Check("J: it opens at once", took < 60f, $"{took:0.0} ms");
            j.Pick("quest_people_voice"); yield return Wait(.2f);
            string page = j.Written;
            var voice = Script.All["people_voice"];
            Check("J: the sheet has what is done, what is to do, whom, where", new[] { "A Man of the People", "Percy Applegate", "Magyar Workers' Hall", "TO DO", "WHAT'S IN IT" }.All(page.Contains) && voice.Steps.All(s => page.Contains(s.Text)));
            Check("J: and nothing of how it may end", Script.All.Values.Where(q => !r.Quests.Of(q.Id).Over).SelectMany(q => q.Ends).All(e => !page.Contains(e.Text)) && !page.Contains("What the Book Is Worth"));
            Check("J: a step that isn't open yet isn't there", j.Pick("quest_squeeze_vise") && !j.Written.Contains(Script.All["squeeze_vise"].StepOf("print").Text) && !j.Written.Contains(Script.All["squeeze_vise"].StepOf("crowd").Text));
            j.Pick("quest_people_voice"); yield return Wait(.2f);
            j.Keys(false, false, true, 0); yield return Wait(.1f);
            Check("J: F tracks it", j.Followed == "quest_people_voice");
            yield return Shot("u013_journal_active");
            j.Pick("quest_mercer_ham"); yield return Wait(.2f); yield return Shot("u013_journal_offered");
            j.Pick("rourke_lindqvist"); yield return Wait(.2f); yield return Shot("u013_journal_older");
            j.Keys(false, false, false, 0, 1); yield return Wait(.2f);
            Check("J: settled work on its own page", j.Written.Contains("The Good Watch") && !j.Written.Contains("Somebody to Say It   "));
            j.Pick("quest_mercer_watch"); yield return Wait(.2f); yield return Shot("u013_journal_completed");
            j.Keys(false, false, false, 0, 1); yield return Wait(.2f);
            Check("J: and what went wrong on its own", j.Picked?.Id == "quest_people_coal" && j.Written.Contains(Script.All["people_coal"].EndOf("sold").Text), j.Picked?.Id);
            yield return Shot("u013_journal_failed");
            j.Keys(false, false, false, 2); yield return Wait(.2f); yield return Shot("u013_journal_people");
            j.Keys(false, false, false, 3); yield return Wait(.2f); yield return Shot("u013_journal_notebook");
            j.Keys(false, false, false, 4); yield return Wait(.2f); yield return Shot("u013_journal_organization");
            j.Keys(false, false, false, 1); j.Pick("quest_people_voice"); yield return Wait(.1f);
            j.ToMap(); yield return Wait(.4f);
            Check("M: from the sheet to the atlas, at the place", game.Mode == Game.Modes.Map && Mathf.Abs(game.Sheet.Centre.x - game.QuestDoor("magyar").Value.x) < 5f && game.Sheet.OnScreen("magyar") != null, $"{game.Sheet.Centre}");
            yield return Shot("u013_map");
            game.CloseMap(); yield return Wait(1f);
            Check("M: and back in the street, led there", game.Mode == Game.Modes.Playing && game.Guide.Now?.Id == "quest_people_voice", game.Guide.Now?.Name);
            yield return Shot("u013_tracked");
        }

        IEnumerator U013Save()
        {
            var r = game.Rackets;
            string was = Newtonsoft.Json.JsonConvert.SerializeObject(r.Quests);
            game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(10);
            Check("K: saved and loaded in the game, quests and the one he follows", Newtonsoft.Json.JsonConvert.SerializeObject(game.Rackets.Quests) == was && game.Notes.Followed == "quest_people_voice", $"{game.Rackets.Quests.Book.Count} quests");
            yield return Wait(1f);
            Check("K: and no card for what he knew", game.CardUp == "", game.CardUp);
            // a save as U012 wrote it: the same file without the quests
            string file = Directory.GetFiles(SaveGame.Folder, "slot2*").First(f => f.EndsWith(".json"));
            var o = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(file));
            bool had = ((Newtonsoft.Json.Linq.JObject)o["Rackets"]).Remove("Quests");
            File.WriteAllText(file, o.ToString());
            int money = game.Rackets.Money;
            var old = SaveGame.Read(2);
            if (old != null) game.Load(old);
            yield return Steps(20);
            Check("K: a save from before the quests goes on", had && old != null && game.Mode == Game.Modes.Playing && game.Rackets.Money == money && game.Rackets.Quests.Book.Values.All(s => s.Stage == ""), $"{Rackets.Dollars(game.Rackets.Money)}");
            game.PassHours(1440); yield return Steps(10);
            Check("K: and its nights pass", game.Mode == Game.Modes.Playing);
        }

        /// <summary>Every button of the section, each quest from its beginning to each of its ends.</summary>
        IEnumerator U013Tools()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.3f);
            game.Rackets.Quests = new Quests();
            var w = new DevWindow(game, transform);
            w.Show(); yield return Wait(.3f);
            var wrong = new List<string>(); int done = 0;
            foreach (var q in Script.All.Values)
                foreach (string label in new[] { "Open the way", "Offer", "Start" }.Concat(q.Steps.Select(s => "Do: " + s.Id)).Concat(q.Ends.Select(e => $"End: {e.Id}{(e.Won ? "" : " (failed)")}")).Append("Let it go by").Append("Reset"))
                {
                    var row = w.Desk.Rows(DevDesk.QuestBook).First(r => r.Title == q.Title);
                    var act = row.Acts.Find(a => a.Label == label);
                    if (act == null) continue;
                    string words = w.Desk.Do(row, act);
                    done++;
                    if (words.StartsWith("!") && label != "Open the way" || words.Contains("went wrong")) wrong.Add($"{q.Title}/{label}: {words}");
                    if (label == "Open the way" && !words.StartsWith("!") && !game.Rackets.Quests.NeedsMet(q, game.Rackets)) wrong.Add($"{q.Title}: the way is not open");
                    if (label.StartsWith("End: ") && game.Rackets.Quests.Of(q.Id).Outcome != label.Split(' ')[1]) wrong.Add($"{q.Title}/{label}: it ended {game.Rackets.Quests.Of(q.Id).Outcome}");
                    if (label == "Reset" && game.Rackets.Quests.Of(q.Id).Stage != "") wrong.Add($"{q.Title}: not reset");
                }
            Check("D: every button for every quest", wrong.Count == 0, wrong.Count == 0 ? $"{done} pressed" : string.Join("; ", wrong.Take(6)));
            Check("D: the validator from the tools", game.DevCheckQuests().Contains("nothing wrong"), game.DevCheckQuests());
            w.Turn(DevDesk.QuestBook); yield return Wait(.3f); yield return Shot("u013_devtools");
            w.Hide(); yield return Wait(.2f);
        }
    }
}
