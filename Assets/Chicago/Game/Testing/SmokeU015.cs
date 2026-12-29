using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U015. -smoke &lt;folder&gt; u015: the work, the debts, what Danny comes upon and the houses that change. Five parts that need
    /// nothing of each other, to be run side by side: u015rules (the ledgers over many nights), u015lots, u015work, u015enc, u015look.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator TheCityNeverSleeps()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(1f);
            bool Of(string which) => part == "u015" || part == "u015" + which;
            if (Of("rules")) { U015Script(); U015Safe(); U015Nights(); U015Economy(); U015Pages(); }
            if (Of("lots")) yield return U015Lots();
            if (Of("work")) { yield return U015Work(); yield return U015Debts(); }
            if (Of("enc")) yield return U015Encounters();
            if (Of("look")) yield return U015Look();
        }

        // ------------------------------------------------------------------ the ledgers

        void U015Script()
        {
            var missing = new List<string>();
            foreach (var g in Livelihood.Gigs)
            {
                if (g.From is not ("foreman" or "u_brody") && !game.DevPeople().Any(p => p.Id == g.From)) missing.Add($"employer {g.From}");
                foreach (var to in g.To)
                {
                    var (who, place) = Livelihood.Stop(to);
                    if (place != "site" && !place.StartsWith("zone/") && game.Rooms.PlaceOf(place) == null) missing.Add($"{g.From}: place {place}");
                    if (who != "" && game.Rooms.PlaceOf(place)?.Plan.people.Any(p => p.id == who) != true) missing.Add($"{g.From}: {who} at {place}");
                }
            }
            Check("every employer and every address of the work is there", missing.Count == 0, string.Join("; ", missing.Distinct()));
            missing.Clear();
            foreach (var l in Debts.Lenders) foreach (var who in new[] { l.Id, l.Caller }) if (game.Rooms.PlaceOf(l.Place)?.Plan.people.Any(p => p.id == who) != true) missing.Add($"{who} at {l.Place}");
            foreach (var d in game.Rackets.Debts.Book) if (game.Rooms.PlaceOf(d.Place) is not { } p || !d.AtDoor && !p.Plan.people.Any(o => o.id == d.Who)) missing.Add($"{d.Who} at {d.Place}");
            Check("four lenders, their callers and their customers are where the books say", missing.Count == 0, string.Join("; ", missing));
        }

        void U015Safe()
        {
            var bad = new List<string>();
            var text = CityFiles.Text("quests") + CityFiles.Text("affairs");
            foreach (var p in Properties.Plots)
            {
                var place = game.Rooms.PlaceOf(p.Id);
                if (place == null) { bad.Add(p.Id + " is no house"); continue; }
                int b = place.Plan.building;
                if (game.Rooms.Places.Any(o => o.Plan.building == b && o != place)) bad.Add(p.Id + " has somebody's room in it");
                if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b" + p.Id + @"\b(?!\d)")) bad.Add(p.Id + " is in the script");
                if (game.Rackets.Debts.Book.Any(d => d.Place == p.Id)) bad.Add(p.Id + " has a debtor in it");
                if (game.Rackets.Orgs.Fronts.Any(f => f.Place == p.Id)) bad.Add(p.Id + " is a front");
                if (game.Rooms.Places.Any(o => o.Plan.building == b && o.Plan.is_home)) bad.Add(p.Id + " is a home of the story's");
            }
            Check("every house that changes is in the city, and stands as the ledger has it", Properties.Plots.All(p => game.DevLotShown(p.Id) == game.Rackets.Lots.Get(p.Id).Stage), string.Join(", ", Properties.Plots.Select(p => $"{p.Id} {game.DevLotShown(p.Id)}")));
            Check("no house that changes is one the city needs", bad.Count == 0, string.Join("; ", bad));
        }

        void U015Nights()
        {
            var r = Copy(game.Rackets);
            var said = new HashSet<string>();
            int faults = 0;
            for (int n = 0; n < 40; n++)
            {
                r.EndNight();
                foreach (var l in r.Lots.Lots) if (r.Lots.Due(l, r.Night)) r.Lots.Advance(l, r.Night);
                foreach (var e in r.Debts.Events) said.Add(e.Kind);
                faults += r.Debts.Book.Count(d => d.Owed < 0 || d.Missed < 0 || d.Owed > 100000 || Debts.Of(d.Lender) == null);
            }
            foreach (var d in r.Debts.Book) Note("     " + r.Debts.Line(d));
            Check("forty nights without him: debts are paid, missed, sold and fled", faults == 0 && said.Count >= 4 && r.Debts.Book.Select(d => d.Mood).Distinct().Count() >= 3, string.Join(", ", said));
            Check("forty nights: every house has become another", r.Lots.Lots.All(l => l.Stage == Properties.New), string.Join(", ", r.Lots.Lots.Select(l => l.Id + " " + l.Stage)));
            var back = Copy(r);
            Check("it is all in the save", back.Debts.Book.Count == r.Debts.Book.Count && back.Debts.Book.Sum(d => d.Owed) == r.Debts.Book.Sum(d => d.Owed) && back.Lots.Lots.Count == Properties.Plots.Length && back.Lots.Lots.All(l => l.Stage == Properties.New));
            // a save from before: none of the fields
            var old = Newtonsoft.Json.Linq.JObject.FromObject(game.Rackets);
            foreach (string k in new[] { "Lots", "Debts", "Living", "Seen" }) old.Remove(k);
            var was = old.ToObject<Rackets>();
            was.Lots.Begin(was.Night); was.Debts.Begin(was.Night); was.Living.Mend(was);
            Check("a save from before U015 gets its lots and its debts", was.Lots.Lots.Count == Properties.Plots.Length && was.Debts.Book.Count == game.Rackets.Debts.Book.Count && was.Living.Jobs.Count == 0);
        }

        void U015Economy()
        {
            // the greedy man: every job there is, as fast as they come, for twenty nights
            var r = Copy(game.Rackets);
            var takings = new List<int>();
            var kinds = new Dictionary<string, int>();
            int most = 0;
            for (int n = 0; n < 20; n++)
            {
                int before = r.Money, count = 0;
                foreach (string from in Livelihood.Gigs.Select(g => g.From).Distinct())
                {
                    var j = r.Living.Offer(from, r);
                    if (j == null) continue;
                    r.Living.Take(j, r, 0);
                    r.Living.Finish(j, r);
                    kinds[j.Kind] = kinds.TryGetValue(j.Kind, out int c) ? c + 1 : 1;
                    if (r.Living.Offer(from, r) != null) most = 99;
                    count++;
                }
                most = Mathf.Max(most, count);
                takings.Add(r.Money - before);
                r.EndNight();
            }
            Check("nobody has work for him twice in a night, and four jobs are a night", most <= Livelihood.ANight, $"at most {most}");
            Check("a living and not a fortune", takings.Average() is > 800 and < 5000 && takings.Max() < 7500, $"{Rackets.Dollars((int)takings.Average())} a night on average, {Rackets.Dollars(takings.Max())} at best; {string.Join(", ", kinds.Select(k => $"{k.Key} {k.Value}"))}");
            r = Copy(game.Rackets);
            int fresh = r.Living.Offer("prantl", r, true).Pay;
            for (int i = 0; i < 4; i++) { var j = r.Living.Offer("prantl", r, true); r.Living.Finish(r.Living.Take(j, r, 0), r); }
            int tired = r.Living.Offer("prantl", r, true).Pay;
            for (int i = 0; i < 9; i++) r.EndNight();
            Check("the same work over and over pays less, until it has rested", tired < fresh * .55f && r.Living.Offer("prantl", r, true).Pay >= fresh * .85f, $"{fresh}, {tired}, {r.Living.Offer("prantl", r, true).Pay}");
        }

        /// <summary>Every page of the everyday talk, down every answer.</summary>
        void U015Pages()
        {
            var faults = new List<string>();
            int pages = 0;
            var clock = new TalkContext { Clock = game.Clock };
            void Walk(string who, System.Action<Rackets> set, string first)
            {
                var todo = new Queue<List<string>>();
                todo.Enqueue(new List<string> { first });
                var been = new HashSet<string>();
                while (todo.Count > 0 && been.Count < 400)
                {
                    var road = todo.Dequeue();
                    var r = Copy(game.Rackets);
                    r.Money = 60000;
                    set(r);
                    var words = new Conversations(r);
                    Page p = null;
                    try { foreach (string step in road) p = words.Choose(who, step, clock); }
                    catch (System.Exception e) { faults.Add($"{who} {string.Join(">", road)}: {e.GetType().Name} {e.Message}"); continue; }
                    if (p == null) { if (road[^1] != "bye") faults.Add($"{who} {string.Join(">", road)}: no page"); continue; }
                    pages++;
                    if (p.Choices.Count is 0 or > 6) faults.Add($"{who} {string.Join(">", road)}: {p.Choices.Count} answers ({string.Join(", ", p.Choices.Select(c => c.Id))})");
                    // money in his hand that is somebody's, and no way to give it back
                    if (road.Count == 1 && r.Living.Of(who) is { Ready: true } && !p.Choices.Any(c => c.Id.StartsWith("w15."))) faults.Add($"{who}: no way to say it's done ({string.Join(", ", p.Choices.Select(c => c.Id))})");
                    if (p.Text.Contains("{") || p.Text.Trim() == "") faults.Add($"{who} {string.Join(">", road)}: \"{p.Text}\"");
                    foreach (var c in p.Choices)
                    {
                        if (c.Text.Trim() == "") faults.Add($"{who} {string.Join(">", road)}: an empty answer");
                        if (c.Id == "bye" || road.Count > 5 || !been.Add(p.Text.Substring(0, Mathf.Min(40, p.Text.Length)) + "|" + c.Id)) continue;
                        if (road.Count > 1 && !c.Id.StartsWith("w15.") && !who.StartsWith("enc:")) continue;   // the rest of their talk is not ours to walk
                        todo.Enqueue(new List<string>(road) { c.Id });
                    }
                }
            }
            foreach (string from in Livelihood.Gigs.Select(g => g.From).Distinct())
                foreach (var g in Livelihood.Gigs.Where(g => g.From == from))
                {
                    Livelihood.Job Taken(Rackets r) => r.Living.Offer(from, r, true, g.Kind) is { } j ? r.Living.Take(j, r, 0) : null;
                    Walk(from, r => { }, "hello");
                    Walk(from, r => Taken(r), "hello");
                    Walk(from, r => { if (Taken(r) is { } j) { j.Step = "back"; if (g.Kind is Livelihood.Protection or Livelihood.Collect) j.Carried = 900; } }, "hello");
                    foreach (string to in g.To) if (Livelihood.Stop(to).who is var who && who != "") Walk(who, r => { if (Taken(r) is { } j) { j.Step = "go"; j.To = who; if (j.Stops.Count > 0) j.Stops[0] = to; } }, "hello");
                }
            foreach (var d in game.Rackets.Debts.Book)
                foreach (string mood in new[] { "steady", "frightened", "desperate", "paid" })
                    foreach (bool dispute in new[] { false, true })
                        Walk(d.Who, r => { var x = r.Debts.Get(d.Id); x.Known = true; x.Mood = mood; x.Disputes = x.Right = dispute; if (mood == "paid") x.Owed = 0; else if (r.Debts.To(x.Lender).Any()) r.Living.Take(new Livelihood.Job { Kind = Livelihood.Collect, From = x.Lender, Target = x.Id, To = x.Who, Place = x.Place, Expected = x.Each, Pay = 100 }, r, 0); }, "hello");
            foreach (string b in new[] { "tierney", "whisper", "ida", "riley" })
                Walk(b, r => { r.Seen.Learn("a", "murder", "scalise", "a thing", 900, r.Night); r.Seen.Learn("b", "police", "", "another thing", 600, r.Night); r.Living.Take(r.Living.Offer("pike", r, true), r, 0); }, "hello");
            foreach (var s in Encounters.All)
            {
                (Conversations.EncounterWho, Conversations.EncounterBy, Conversations.EncounterPlace) = ("debtor:lucey", s.Id == "finger" ? "ox" : s.Id == "shopkeeper" ? "ferdy" : "", "Pruitt Street");
                foreach (string first in new[] { "hello" }.Concat(s.Id is "car" or "envelope" or "eviction" ? new string[0] : new[] { "won", "lost" }))
                    foreach (int name in new[] { 0, 8 })
                        Walk("enc:" + s.Id, r => { r.Name.Respect = r.Name.Fear = name; r.Seen.Happened(s.Id, r.Night, "debtor:lucey", "Pruitt Street"); }, first);
            }
            foreach (var f in faults.Take(20)) Note("     " + f);
            Check("every page of the everyday talk, down every answer", faults.Count == 0, $"{pages} pages, {faults.Count} faults");
        }

        // ------------------------------------------------------------------ the houses

        IEnumerator U015Lots()
        {
            foreach (var p in Properties.Plots)
            {
                var trouble = new List<string>();
                var place = game.Rooms.PlaceOf(p.Id);
                Rect r = game.CityMapData.buildings[place.Plan.building].rect;
                foreach (string stage in Properties.Stages.Append(Properties.Standing))
                {
                    game.DevLotTo(p.Id, stage);
                    string went = game.DevToLot(p.Id);
                    if (went[0] == '!') trouble.Add($"{stage}: {went}");
                    yield return Steps(12);
                    bool open = Properties.Open(stage), solid = Physics2D.OverlapPoint(Map.ToUnity(Vector2.Lerp(r.center, game.LotGate(p.Id) ?? r.center, .97f)), PhysicsLayers.WorldMask) != null;
                    if (open == solid) trouble.Add($"{stage}: {(solid ? "solid at the gate" : "nothing solid")}");
                    if ((place.Boarded != null) != (stage != Properties.Standing)) trouble.Add($"{stage}: the door");
                    if (open && game.DevCrewBadly(p.Id) is var badly && badly != "") trouble.Add($"{stage}: a man stands in something at {badly}");
                    if (open)
                    {
                        // in at the gate, on his own feet
                        Vector2 gate = game.LotGate(p.Id).Value, from = Danny.Pos;
                        Vector2 into = (gate - from).normalized;
                        yield return OnStreet(gate - into * 40f);
                        for (int i = 0; i < 70 && Vector2.Dot(Danny.Pos - gate, into) < 6f; i++) { game.Controls.Move = into; yield return new WaitForFixedUpdate(); }
                        game.Controls.Move = Vector2.zero;
                        if (!r.Contains(Danny.Pos)) trouble.Add($"{stage}: could not walk in (at {Danny.Pos}, gate {gate})");
                    }
                }
                Check($"{p.Becomes}: every stage stands, opens and shuts as it should", trouble.Count == 0, string.Join("; ", trouble));
            }
            // a game saved in the yard: the house that stood there is not in the way when it is loaded
            var plot = Properties.Plots[0];
            game.DevLotTo(plot.Id, Properties.Rubble); game.DevToLot(plot.Id); yield return Wait(.3f);
            yield return OnStreet(game.LotGate(plot.Id).Value);
            game.Save(3); yield return Wait(.3f);
            game.DevGo(default, "home", "home"); yield return Wait(.5f);
            game.Load(SaveGame.Read(3)); yield return Wait(1f);
            Check("a game saved in the yard loads in the yard, and not in the flat that was there", game.Rooms.Current == null && game.LotGate(plot.Id) is { } g && (Danny.Pos - g).magnitude < 20f, $"{game.Rooms.Current?.Data.id ?? "out of doors"}, {Danny.Pos}");
            // moves on only out of sight
            game.DevLotTo(plot.Id, Properties.Rubble);
            game.Rackets.Lots.Get(plot.Id).Since = -50;
            game.DevToLot(plot.Id);
            yield return Wait(4f);
            bool stayed = game.Rackets.Lots.Get(plot.Id).Stage == Properties.Rubble;
            game.DevGo(new Vector2(-4500, 4800), null, "far off");
            yield return Wait(4f);
            string now = game.Rackets.Lots.Get(plot.Id).Stage;
            Check("a house changes when he is far away, and not before his eyes", stayed && now == Properties.Building, $"{stayed}, {now}");
            game.Rackets.Lots.Get(plot.Id).Since = -50;
            game.DevGo(default, "home", "home"); yield return Wait(.5f);
            game.Sleep("evening", "He sleeps."); yield return Wait(1f);
            Check("or while he sleeps", game.Rackets.Lots.Get(plot.Id).Stage == Properties.New, game.Rackets.Lots.Get(plot.Id).Stage);
            game.Save(3); yield return Wait(.3f);
            game.DevLotTo(plot.Id, Properties.Standing);
            game.Load(SaveGame.Read(3)); yield return Wait(1f);
            Check("and a loaded game has it as it was", game.Rackets.Lots.Get(plot.Id).Stage == Properties.New && game.Rooms.PlaceOf(plot.Id).Boarded != null);
        }

        // ------------------------------------------------------------------ work

        Livelihood.Job Mine => game.Rackets.Living.Jobs.FirstOrDefault();

        IEnumerator U015Work()
        {
            var r = game.Rackets;
            game.DevTake("prantl", Livelihood.Bootleg);
            yield return Wait(.8f);
            Check("work in hand is a line on the screen and a way on the map, and no case in the book", game.WorkLine != "" && game.Guide.Now?.Id == "work", $"{game.WorkLine} / {game.Guide.Now?.Name}");
            var j = Mine; j.Risk = 0;
            int money = r.Money;
            yield return Say(j.To, "hello");
            string give = game.Talk.Page.Choices.FirstOrDefault(c => c.Id.StartsWith("w15.give") || c.Id == "w15.menu")?.Id ?? "";
            yield return Say(j.To, "w15.give/" + j.Id); yield return Over();
            Check("a case handed over is paid for", give != "" && Mine == null && r.Money == money + j.Pay, $"{give}, {Rackets.Dollars(r.Money - money)}");

            // the police look at what he carries
            game.DevTake("sal", Livelihood.Bootleg); Mine.Risk = 0;
            float heat = r.Underworld.Heat;
            var cop = game.Police.Officers.First(o => o.Body.Active && !o.Down);
            for (int i = 0; i < 480 && Mine != null; i++) { if (i % 20 == 0) { Danny.Danny.Place(cop.Body.Pos + new Vector2(50, 0), 0); game.Rooms.Follow(Danny.Pos, true, true); } yield return new WaitForFixedUpdate(); }
            Check("whiskey under a policeman's nose is lost", Mine == null && r.Underworld.Heat > heat, $"heat {heat:0.0} to {r.Underworld.Heat:0.0}");

            // a door to stand at, and one to watch
            game.DevTake("tobin", Livelihood.Guard); Mine.Risk = 0; Mine.Spent = Livelihood.GuardFor - 2;
            yield return OnStreet(game.WorkAt.Value + new Vector2(0, 0)); yield return Wait(3f);
            Check("standing guard, to the end of it", Mine?.Ready == true, game.WorkLine);
            yield return Say("tobin", "w15.back/" + Mine.Id); yield return Over();
            game.DevWorkRest();
            game.DevTake("tierney", Livelihood.Watch); Mine.Spent = Livelihood.WatchFor - 2;
            Vector2 door = game.WorkAt.Value;
            foreach (var off in new[] { new Vector2(0, 130), new Vector2(0, -130), new Vector2(130, 0), new Vector2(-130, 0) }) if (game.CityOpen(door + off)) { yield return OnStreet(door + off); break; }
            yield return Wait(3f);
            Check("a door watched from across the way", Mine?.Ready == true, game.WorkLine);
            yield return Say("tierney", "w15.back/" + Mine.Id); yield return Over();
            Check("and what was seen is worth something to somebody else", r.Seen.Secrets.Any(s => Encounters.Worth(s, "whisper", r.Night) > 0));

            // the hooks
            game.DevTake("u_hegarty", Livelihood.Dock);
            yield return OnStreet(game.WorkAt.Value);
            for (int i = 0; i < 3; i++) { yield return Wait(.2f); yield return Take("on the hooks"); }
            Check("three turns on the hooks", Mine?.Ready == true, game.WorkLine);
            game.DevWorkStep();

            // a car
            var car = game.Parked.First(c => c.Active && c.Owner is not ("danny" or "lefty") && c.Type.id == "coupe");
            game.DevTake("lou", Livelihood.Wheels);
            money = r.Money;
            int pay = Mine.Pay;
            car.Place(game.WorkAt.Value + new Vector2(0, 70), 0);
            game.DevDriven(car);
            yield return OnStreet(game.WorkAt.Value); yield return Wait(.3f);
            yield return Take("Hand over the car");
            Check("a car left where it was wanted", Mine == null && !car.Active && r.Money == money + pay, Rackets.Dollars(r.Money - money));

            // a man in the way
            game.DevWorkRest(); game.DevTake("u_moe", Livelihood.Smuggle);
            yield return OnStreet(game.WorkAt.Value); yield return Wait(.3f);
            yield return Take("parcel");
            Check("a parcel taken up on the docks", Mine is { Step: "go" }, game.WorkLine);
            Mine.Risk = 9;
            var there = game.WorkAt.Value;
            yield return OnStreet(there + (Danny.Pos - there).normalized * 10f + new Vector2(0, 0));
            for (int i = 0; i < 12 && !game.InTrouble; i++) { var at = game.OpenNear(there, 260f + i * 30f); if (at != null) yield return OnStreet(at.Value); yield return Wait(.3f); if (Mine != null) Mine.Risk = 9; }
            Check("somebody has heard about it", game.InTrouble);
            game.DevNoTrouble();
            game.DevWorkLose();
            yield return Wait(.6f);
            Check("nothing in hand, nothing on the screen", game.WorkLine == "" && game.Guide.Now?.Id != "work");
        }

        /// <summary>The thing with these words that Danny could do here, done.</summary>
        IEnumerator Take(string words)
        {
            yield return Steps(3);
            var t = game.Targets.FirstOrDefault(x => x.InReach && x.Prompt.Contains(words));
            if (t.Prompt == null) { Check($"\"{words}\" is offered", false, string.Join(", ", game.Targets.Select(x => x.Prompt))); yield break; }
            game.DevDo(t);
            yield return Steps(3);
        }

        IEnumerator U015Debts()
        {
            var r = game.Rackets;
            game.DevWorkRest();
            game.DevDebtSet("lucey", "behind");
            game.DevTime(21); yield return Wait(.3f);
            foreach (var d in r.Debts.Book.Where(d => d.AtDoor))
            {
                game.DevDebtSet(d.Id, "due");
                game.DevToDebt(d.Id); yield return Wait(.3f);
                yield return Take("Knock for");
                Check($"{d.Name} comes to the door", game.Talk.Who == d.Who, game.Talk.Page?.Text);
                yield return Over();
            }
            game.DevTake("scalise", Livelihood.Collect);
            var j = Mine;
            var owing = r.Debts.Get(j.Target);
            int owed = owing.Owed;
            yield return Say(j.To, "w15.debtlean/" + owing.Id); yield return Over();
            Check("money collected comes off the debt and is carried, not his", j.Ready && owing.Owed == owed - j.Carried && r.Memory.Attitude(j.To, r.Night).x > 0, $"{Rackets.Dollars(j.Carried)} of {Rackets.Dollars(owed)}");
            j.Carried = Mathf.Max(j.Carried, 900);
            int money = r.Money;
            yield return Say("scalise", "w15.hand/" + j.Id); yield return Over();
            Check("and his share comes back", Mine == null && r.Money > money, Rackets.Dollars(r.Money - money));
        }

        // ------------------------------------------------------------------ what he comes upon

        IEnumerator U015Encounters()
        {
            var r = game.Rackets;
            foreach (var s in Encounters.All)
            {
                game.DevForgetEncounters();
                game.DevTime(s.Id == "eviction" ? 12 : 23); yield return Wait(.3f);
                Vector2[] tries = s.Id == "quay" ? new[] { new Vector2(4156, 4640) } : new[] { game.CityMapData.spawn, new Vector2(-1000, 600), new Vector2(1720, 5092) };
                string how = "!";
                foreach (var from in tries) { game.DevGo(from, null, "a street"); yield return Wait(.4f); how = game.DevStage(s.Id); if (how[0] != '!') break; }
                if (how[0] == '!') { Check($"{s.Title}: put up", false, how); continue; }
                yield return Wait(.6f);
                if (s.Id == "finger") yield return Stand("scalise", game.EncounterAt + new Vector2(0, 30));
                yield return Wait(3.4f);
                bool seen = game.EncounterSeen;
                if (pictures) yield return Shot("u015_" + s.Id);
                // step up and see it to its quiet end
                yield return OnOrIn(s.Id, game.EncounterAt); yield return Wait(.2f);
                var t = game.Targets.FirstOrDefault(x => x.Kind == Game.TargetKind.Living);
                game.DevSpeakUp(); yield return Wait(.2f);
                bool talking = game.Talk.Going && game.Talk.Who == "enc:" + s.Id;
                game.Talk.With("enc:" + s.Id, null, "walk"); yield return Wait(.2f);
                yield return Over();
                Check($"{s.Title}: come upon, looked at, walked away from", seen && t.Prompt != null && talking && r.Seen.Get(s.Id) is { Times: 1 } p && p.Outcome is not ("" or "seen" or "saw it") && r.Seen.Secrets.Count == 1, $"{how} seen {seen}, \"{t.Prompt}\", {r.Seen.Get(s.Id)?.Outcome}");
                yield return Wait(.5f);
            }
            // left to itself: how often, over thirty nights of walking about
            int nights = 0;
            var rr = Copy(r); rr.Seen = new Encounters();
            for (int n = 0; n < 30; n++)
            {
                if (rr.Seen.Tonight(rr.Night) && Encounters.All.FirstOrDefault(s => rr.Seen.May(s, rr.Night, 23f)) is { } s) { rr.Seen.Happened(s.Id, rr.Night, "", ""); nights++; }
                rr.Night++;
            }
            Check("rare: at the very most every second or third night", nights is > 3 and < 13, $"{nights} in thirty nights");
        }

        IEnumerator OnOrIn(string id, Vector2 at) { if (id == "finger") yield return Stand("scalise", at + new Vector2(0, 30)); else
            {
                // (no lot counts as open ground: in at the gate, then, and up to the form)
                var gate = id == "concrete" ? Properties.Plots.Select(p => game.LotGate(p.Id)).Where(g => g != null).OrderBy(g => (g.Value - at).sqrMagnitude).FirstOrDefault() : null;
                yield return OnStreet(gate is { } g ? Vector2.MoveTowards(at, g, 60f) : game.OpenNear(at, 44f) ?? at);
            }
        }

        // ------------------------------------------------------------------ pictures, for whoever judges them

        IEnumerator U015Look()
        {
            foreach (var p in Properties.Plots.Take(4))
                foreach (string stage in new[] { Properties.Closed, Properties.Rubble, Properties.Building, Properties.New })
                {
                    game.DevTime(stage is Properties.Building or Properties.Rubble && p == Properties.Plots[0] ? 11 : 22);
                    game.DevLotTo(p.Id, stage); game.DevToLot(p.Id); yield return Wait(1.6f);
                    yield return Shot($"u015_{p.Id.Replace('/', '_')}_{stage}");
                }
            foreach (string v in new[] { "aunt_vi", "toth", "scalise" }) { game.DevTime(19); game.DevGo(default, v, v); yield return Wait(1.2f); yield return Shot("u015_" + v); }
            yield return Say("vi", "hello"); yield return Shot("u015_talk"); yield return Over();
        }
    }
}
