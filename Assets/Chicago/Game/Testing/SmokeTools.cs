using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5. -smoke &lt;folder&gt; u0105 (the developer tools, every one of them, the acceptance run, older saves), u0105streets
    /// (the fire engine going home, Doyle's mechanic and tow truck, telephones, the arrow, the little map) or u0105night
    /// (the hidden speakeasies and their bands). Three, so that they can run side by side.
    /// </summary>
    public partial class Smoke
    {
        static readonly Vector2 Corner = Widening.Point(1650, 600);

        IEnumerator Scaled(float k, float seconds) { Time.timeScale = k; yield return Wait(seconds); Time.timeScale = game.Mode == Game.Modes.Playing ? 1 : 0; }

        // ------------------------------------------------------------------ the developer tools

        IEnumerator Tools()
        {
            var w = new DevWindow(game, transform);
            game.DevKeys = w.Keys;
            yield return U0105Acceptance(w);
            yield return U0105Every(w);
            yield return U0105Window(w);
            w.Hide();
            yield return U0105Saves();
        }

        string Tool(DevWindow w, string section, string title, string label)
        {
            var row = w.Desk.Rows(section).FirstOrDefault(r => (r.Title ?? "").StartsWith(title) && r.Acts.Any(a => a.Label == label));
            if (row == null) { Note($"     no such action: {section} / {title} / {label}"); return "!missing"; }
            var act = row.Acts.First(a => a.Label == label);
            w.Press(row, act);
            if (act.Danger) w.Press(row, act);
            Note($"     {title} / {label}: {w.Status}");
            return w.Status;
        }

        /// <summary>The acceptance run of the brief, in one sitting.</summary>
        IEnumerator U0105Acceptance(DevWindow w)
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(1f);
            var r = game.Rackets;
            w.Show(); yield return Wait(.3f);
            Check("T: the window opens and the world stands still", w.Open && Time.timeScale == 0 && game.Mode == Game.Modes.Paused);
            yield return Shot("u0105_tools");
            float minute = game.Clock.Minute; Vector2 stood = Danny.Pos;
            Keys.Move = Vector2.right; Keys.Fire = true; yield return Wait(.6f); Keys.Move = Vector2.zero; Keys.Fire = false;
            Check("T: no time, no step and no shot through it", game.Clock.Minute == minute && Danny.Pos == stood && Danny.Danny.Gun.Ammo == Danny.Danny.Gun.Rules.magazine);
            int money = r.Money; Tool(w, DevDesk.Player, "Money", "+$1,000"); Check("T: $1,000", r.Money == money + 100000, $"{r.Money}");
            Danny.Danny.Condition.Hurt("torso", 50); Tool(w, DevDesk.Player, "Wounds", "Heal"); Check("T: healed", Danny.Danny.Condition.Total == 0);
            Tool(w, DevDesk.Vehicles, "A vehicle near", "coupe");
            var car = game.Life.Extra.FirstOrDefault(c => c.Owner == "a spare car");
            Check("T: a coupe stands near", car != null && (car.Pos - Danny.Pos).magnitude < 700f);
            if (car == null) yield break;
            game.DevDamage(car, CarDamage.Front, .35f); Check("T: damaged", car.Damage.Any);
            game.DevRepair(car); Check("T: repaired", !car.Damage.Any && car.Damage.Stage == 0);
            game.DevTotal(car); Check("T: totalled", car.Damage.EngineDead);
            w.Hide(); yield return Wait(.5f);
            Check("T: and the game goes on", game.Mode == Game.Modes.Playing && Time.timeScale == 1 && game.Clock.Minute > minute);
            // Danny's own car by the road, and Doyle's called
            w.Show(); Tool(w, DevDesk.Vehicles, "Danny's car", "Bring it here"); Tool(w, DevDesk.Vehicles, "Danny's car", "Knock it about");
            string sent = Tool(w, DevDesk.Vehicles, "Doyle's", "Send the mechanic");
            Check("T: the mechanic sent for", game.Doyle.Stage == "called" && game.MyCar.Damage.Any, sent);
            w.Hide();
            for (float t = 0; t < 45 && game.Doyle.Stage != ""; t += .5f) yield return Scaled(4, .5f);
            Check("T: and she is mended in the street", game.Doyle.Stage == "" && !game.MyCar.Damage.Any, $"\"{game.Doyle.Stage}\", {game.DevCarWords(game.MyCar)}");
            w.Show();
            var harbor = game.DevPlaces().First(p => p.Name.StartsWith("The harbor"));
            string went = game.DevGo(harbor); Check("T: at the harbor", (Danny.Pos - harbor.At).magnitude < 300 && game.Rooms.Level == 0, went);
            Tool(w, DevDesk.World, "The clock", "11 PM"); Check("T: 11 PM", Mathf.Abs(game.Clock.Hour - 23f) < .05f, game.Clock.Text);
            game.DevGo(game.DevPlaces().First(p => p.Group == "Districts")); yield return null;
            Tool(w, DevDesk.Crime, "Wanted", "3: armed police"); Check("T: armed police after him", game.Police.Wanted == 3, $"{game.Police.Wanted}");
            w.Hide(); yield return Wait(1.2f); yield return Shot("u0105_wanted"); w.Show();
            Tool(w, DevDesk.Crime, "Wanted", "Clear"); Check("T: nobody after him", game.Police.Wanted == 0 && r.Underworld.Heat == 0, $"{game.Police.Wanted}, {r.Underworld.Heat}");
            w.Turn(DevDesk.Missions); yield return Wait(.2f); yield return Shot("u0105_tools_missions");
            Check("T: the jobs can be read", w.Desk.Rows(DevDesk.Missions).Count(x => x.Now != null) > 10);
            int jobs = r.Works.Jobs.Count; string came = Tool(w, DevDesk.World, "The city's own", "Breakdown"); Check("T: an incident", r.Works.Jobs.Count > jobs, came);
            w.Hide(); yield return Wait(.5f);
            Check("T: back in the game", game.Mode == Game.Modes.Playing && game.DevTouched);
        }

        /// <summary>Every button there is, pressed in a game set up for it. None may fail with an error; a refusal must say why.</summary>
        IEnumerator U0105Every(DevWindow w)
        {
            int done = 0, refused = 0; var wrong = new List<string>(); var no = new List<string>();
            foreach (var section in DevDesk.Sections)
            {
                game.Stage(Corner, 1260, "clear"); yield return Wait(.4f);
                game.DevSaveState();
                w.Show();
                var names = w.Desk.Rows(section).SelectMany(r => r.Acts.Select(a => (r.Title, a.Label))).ToList();
                foreach (var (title, label) in names)
                {
                    // the page is made afresh each time, as the window does it: some buttons are gone once used
                    var row = w.Desk.Rows(section).FirstOrDefault(r => r.Title == title && r.Acts.Any(a => a.Label == label));
                    if (row == null) continue;
                    var act = row.Acts.First(a => a.Label == label);
                    bool look = Visuals.OldNextTime;
                    string words = w.Desk.Do(row, act);
                    if (Visuals.OldNextTime != look) Visuals.OldNextTime = look;   // remembered between starts: not the test's to change
                    if (game.Mode != Game.Modes.Paused) game.DevOpen(true);
                    if (words.StartsWith("!That went wrong") || words.Length < 4) wrong.Add($"{title}/{label}: {words}");
                    else if (words[0] == '!') { refused++; no.Add($"{title}/{label}: {words}"); }
                    else done++;
                    if (section == DevDesk.Travel && words[0] != '!')
                    {
                        bool deep = Below.Deep(Danny.Pos), inside = game.Rooms.Current != null;
                        if (deep && !inside || float.IsNaN(Danny.Pos.x)) wrong.Add($"{label}: nowhere, {Danny.Pos}");
                        if (inside && !game.Rooms.Current.Contains(Danny.Pos)) wrong.Add($"{label}: not on its floor");
                    }
                    if (section is DevDesk.Travel or DevDesk.People) { if (done % 6 == 0) yield return null; }
                    else { w.Hide(); yield return Steps(3); if (game.Mode == Game.Modes.Playing) w.Show(); else game.DevOpen(true); }
                }
                w.Hide(); if (game.Mode != Game.Modes.Playing) game.Resume();
                yield return Steps(5);
                Note($"     {section}: {names.Count} actions");
            }
            Check("T: every action works, or says why not", wrong.Count == 0 && done > 200, $"{done} done, {refused} refused\n       " + string.Join("\n       ", wrong.Concat(no.Take(40))));
            game.DevOrdinary();
            // a mission from the beginning by its own rules, and a reset that touches nothing else
            game.Stage(Corner, 1260, "clear"); yield return Wait(.4f); w.Show();
            var m = game.Rackets.Missions;
            foreach (var step in new[] { "Offer", "Accept", "Give the parcel", "Go to the Packard" }) Tool(w, DevDesk.Missions, "Duggan", step);
            Check("T: the car-bomb job set up by its own steps", m.Cafe.Stage == CafeJob.Stages.Accepted && m.Parcels == 1 && (Danny.Pos - CafeScene.Car).magnitude < 90f, $"{m.Cafe.Stage}, {(Danny.Pos - CafeScene.Car).magnitude:0}");
            w.Hide(); yield return Wait(.4f); yield return Press(); yield return Wait(.3f);
            Check("T: and the parcel goes under with E", m.Cafe.Stage == CafeJob.Stages.Planted, m.Cafe.Stage.ToString());
            game.DevGo(CafeScene.Car + new Vector2(0, 420), null, "over the way"); w.Show(); Tool(w, DevDesk.Missions, "Duggan", "Set it off"); w.Hide();
            yield return Wait(5.5f); yield return Shot("u0105_blast"); yield return Wait(9f);
            Check("T: it goes off", m.Cafe.Stage == CafeJob.Stages.Done, m.Cafe.Stage.ToString());
            w.Show(); int had = game.Rackets.Money; var job = game.Rackets.Job; Tool(w, DevDesk.Missions, "Duggan", "Reset");
            Check("T: reset: that job only", m.Cafe.Stage == CafeJob.Stages.NotOffered && game.Rackets.Job == job && game.Rackets.Money == had);
            w.Hide();
        }

        IEnumerator U0105Window(DevWindow w)
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            foreach (var (width, height) in new[] { (1600, 900), (1280, 800), (1024, 768), (1280, 720) })
            {
                Screen.SetResolution(width, height, FullScreenMode.Windowed); yield return Wait(.6f);
                w.Show(); w.Turn(DevDesk.Vehicles); yield return Wait(.3f); yield return Shot($"u0105_tools_{width}x{height}"); w.Hide();
            }
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed); yield return Wait(.5f);
            w.Show();
            foreach (var s in DevDesk.Sections) { w.Turn(s); yield return Wait(.15f); yield return Shot("u0105_page_" + s.Split(' ')[0].ToLowerInvariant()); }
            w.Find("fire"); yield return Wait(.3f); yield return Shot("u0105_tools_search");
            Check("T: the search finds things in several sections", w.Desk.Found("fire").Select(r => r.Section).Distinct().Count() >= 2);
            w.Find("");
            var row = w.Desk.Rows(DevDesk.Vehicles).First(r => r.Title == "Danny's car"); var total = row.Acts.First(a => a.Danger);
            game.MyCar.Repair(); w.Press(row, total); Check("T: what loses something is asked for twice", !game.MyCar.Damage.EngineDead && w.Status.Contains("again"), w.Status);
            w.Hide(); yield return Wait(.2f);
        }

        IEnumerator U0105Saves()
        {
            // a game the tools never touched writes the player's autosave; one they touched leaves it alone
            SaveGame Auto() => SaveGame.Read(0);
            game.Stage(Corner, 1260, "clear"); yield return Wait(.3f);
            game.Rackets.Money = 4321; game.Save(0); Check("S: an ordinary save isn't marked", Auto() is { Dev: false } a && a.Rackets.Money == 4321);
            game.DevMoney(100000, false); game.DevTouched = true; game.Save(0);
            Check("S: a game the tools changed leaves it alone", Auto().Rackets.Money == 4321 && SaveGame.Read(Game.DevAuto) is { Dev: true });
            game.Save(1); Check("S: and says so in the player's own slot", SaveGame.Read(1) is { Dev: true } b && b.Title.Contains("developer"));
            game.Load(Auto()); yield return Steps(5); Check("S: loading the ordinary one is ordinary again", !game.DevTouched && !Danny.Danny.Condition.Safe);
            // the car at Doyle's, saved and loaded: one car, one bill
            int cars = game.Parked.Count; game.DevGo(game.MyCar.Pos + new Vector2(0, 70), null, "the car"); game.DevTotal(game.MyCar); game.DevDouse(game.MyCar); Check("S: the tow called", game.CallTow());
            game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(8);
            Check("S: called, saved and loaded", game.Doyle.Stage == "called" && game.MyCar.Active && game.MyCar.Damage.EngineDead && game.Parked.Count == cars, game.Doyle.Stage);
            game.DevGo(Corner, null, "elsewhere"); game.PassHours(180); yield return Steps(5);
            Check("S: by the clock she gets to the shop", game.Doyle.Stage is "shop" or "ready", game.Doyle.Stage);
            game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(8);
            string stage = game.Doyle.Stage; int tab = game.Doyle.Tab;
            game.PassHours(600); yield return Wait(3f);
            Check("S: and back on the kerb, mended, once", game.MyCar.Active && !game.MyCar.Damage.Any && game.Parked.Count(c => c.Owner == "danny") == 1, $"{stage}, tab {tab}, then \"{game.Doyle.Stage}\", {game.DevCarWords(game.MyCar)}");
            foreach (var name in new[] { "u010", "u009", "u0085", "u007", "u005" })
            {
                string file = Path.Combine(folder, "..", name + "-save.json");
                if (!File.Exists(file)) { Note($"SKIPPED: no {name} save beside the run's folder"); continue; }
                Directory.CreateDirectory(SaveGame.Folder); File.Copy(file, Path.Combine(SaveGame.Folder, "slot2.json"), true);
                var old = SaveGame.Read(2); if (old != null) game.Load(old); yield return Steps(10);
                string Now() => $"night {game.Rackets.Night}, {Rackets.Dollars(game.Rackets.Money)}, {Own.Standing}, {Turf.Mine().Count()} places, {Own.Crew().Count()} people, {Docks.Crates.Count} crates, {game.Parked.Count(c => c.Active)} cars, Rourke {game.Rackets.Job.Stage}, heat {game.Rackets.Underworld.Heat:0.0}, \"{game.Doyle.Stage}\"";
                string before = Now();
                Check($"S: a save of the released {name} loads", old is { Dev: false } && game.Mode == Game.Modes.Playing && game.Doyle.Stage == "" && game.Rackets.Doors.Count == 0, before);
                game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(8);
                Check($"S: and is the same saved again", before == Now(), Now());
            }
        }

        // ------------------------------------------------------------------ the streets

        IEnumerator OnTheStreets()
        {
            yield return U0105Choice();
            yield return U0105Phones();
            yield return U0105Arrow();
            yield return U0105Shards();
        }

        /// <summary>The playtester's fire engine: a car burning in view, Danny standing there all through it, in three places.</summary>
        IEnumerator U0105Engine(int only = 0)
        {
            int scene = 0;
            foreach (var near in new[] { Corner, Widening.Point(1500, 900), Widening.Point(-300, 500) })
            {
                scene++;
                if (only > 0 && scene != only) continue;
                game.Stage(near, 1290, "clear"); yield return Wait(.8f);
                var roads = game.Crews.Roads;
                int a = roads.Nearest(Danny.Pos), b = Enumerable.Range(0, roads.Links(a)).Select(k => roads.Neighbour(a, k)).OrderBy(n => (roads.Nodes[n] - Danny.Pos).sqrMagnitude).First();
                Vector2 d = (roads.Nodes[b] - roads.Nodes[a]).normalized, at = Vector2.Lerp(roads.Nodes[a], roads.Nodes[b], .4f) + RoadGraph.Right(d) * (roads.LaneOf(a, b) + 6f);
                var car = game.Strand(at, MapMath.Angle(d), "taxi", new[] { .62f, 0, 0, 0 }, "a stranded motorist");
                var job = game.Report(car, "breakdown", 1f, false, true);
                game.DevGo(at + RoadGraph.Right(d) * 130f, null, "by it");
                StreetWorks.Unit engine = null; bool worked = false, home = false, vanished = false, shot = false; float still = 0, most = 0, homeFor = 0, backwards = 0; Vector2 left = default, was = default;
                for (float t = 0; t < 110; t += .25f)
                {
                    yield return Scaled(3, .25f);
                    engine ??= game.StreetCrews.Units.FirstOrDefault(u => u.Crew.Service == Works.Fire);
                    if (t % 8 == 0 && engine != null) foreach (var u in game.StreetCrews.Units) Note($"     {t * 3:0} s {u.Crew.Service}: {game.StreetCrews.Held(u)}");
                    if (engine == null) continue;
                    bool there = game.StreetCrews.Units.Contains(engine) && engine.Truck != null && !engine.Truck.Destroyed;
                    if (engine.Phase == "work") worked = true;
                    if (there && engine.Phase == "home")
                    {
                        if (!home) { home = true; left = was = engine.Truck.Pos; }
                        homeFor += .75f;
                        still = engine.Truck.Speed < 8f ? still + .75f : 0; most = Mathf.Max(most, still);
                        Vector2 went = engine.Truck.Pos - was; if (Vector2.Dot(went, MapMath.FromAngle(engine.Truck.Heading)) < -2f) backwards += went.magnitude;
                        was = engine.Truck.Pos;
                        if (!shot && homeFor > 3) { shot = true; yield return Shot("u0105_engine_leaves_" + scene); }
                    }
                    if (home && !there) { vanished = Map.Grow(game.View.View, -20f).Contains(was); break; }
                }
                Time.timeScale = 1;
                Check($"E{scene}: the engine comes, puts it out and goes", worked && home && !game.StreetCrews.Units.Contains(engine), $"worked {worked}, home {home}, {homeFor:0} s on its way, {(was - left).magnitude:0} px off");
                Check($"E{scene}: never standing long, nor sliding back, nor gone before his eyes", home && most < 14f && backwards < 160f && !vanished, $"stood {most:0} s at the most, {backwards:0} px backwards, in view when gone: {vanished}");
            }
        }

        IEnumerator U0105Doyle()
        {
            // the mechanic, seen
            game.Stage(Corner, 1200, "clear"); yield return Wait(.6f);
            var car = game.MyCar; var r = game.Rackets; r.Money = 20000;
            game.DevBringCar(); game.DevGo(car.Pos + new Vector2(70, 70), null, "the car"); game.DevDamage(car, CarDamage.Front, .34f); game.DevDamage(car, CarDamage.Left, .34f);
            Check("D: a mechanic sent for", game.CallMechanic(), game.DevCarWords(car));
            int bill = game.Doyle.Bill, money = r.Money; bool seen = false, shot = false; var did = new List<string>();
            void Heard(StreetWorks.Unit u, string what) { if (u.Crew.Service == Works.Mechanic) did.Add(what); }
            game.StreetCrews.Did += Heard;
            for (float t = 0; t < 70 && game.Doyle.Stage != ""; t += .25f)
            {
                yield return Scaled(3, .25f);
                if (t % 8 == 0) foreach (var k in game.StreetCrews.Units) Note($"     {t * 3:0} s {k.Crew.Service}: {game.StreetCrews.Held(k)}");
                var u = game.StreetCrews.Units.FirstOrDefault(x => x.Crew.Service == Works.Mechanic); seen |= u?.Truck != null && game.View.View.Contains(u.Truck.Pos);
                if (!shot && u is { Phase: "work", Step: > 0 }) { shot = true; yield return Wait(.6f); yield return Shot("u0105_mechanic"); }
            }
            Check("D: he comes in his own truck, looks, mends and is paid", seen && shot && !car.Damage.Any && money - r.Money == bill && bill > 0, $"{Rackets.Dollars(bill)}; {string.Join(", ", did)}");
            StreetWorks.Unit man = null; for (float t = 0; t < 40; t += .5f) { man = game.StreetCrews.Units.FirstOrDefault(x => x.Crew.Service == Works.Mechanic); if (man == null) break; yield return Scaled(3, .5f); }
            Check("D: and drives off again", man == null, man == null ? "" : $"{man.Phase}, {man.Truck?.Speed}");
            game.StreetCrews.Did -= Heard;
            // a wreck, the tow truck, no money
            game.Stage(Corner, 1200, "clear"); yield return Wait(.6f); car = game.MyCar; r = game.Rackets; r.Money = 100;
            game.DevBringCar(); game.DevGo(car.Pos + new Vector2(70, 70), null, "the car"); game.DevTotal(car); game.DevDouse(car); yield return Wait(.5f); yield return Shot("u0105_wreck");
            Check("D: a wreck wants the tow truck, not the mechanic", game.DevMechanic(false)[0] == '!' && game.CallTow()); bool hooked = false; shot = false;
            for (float t = 0; t < 100 && game.Doyle.Stage is "called" or "towing"; t += .25f)
            {
                yield return Scaled(3, .25f);
                if (t % 8 == 0) foreach (var k in game.StreetCrews.Units) Note($"     {t * 3:0} s {k.Crew.Service}: {game.StreetCrews.Held(k)}");
                var u = game.StreetCrews.Units.FirstOrDefault(x => x.Load == car); hooked |= u != null;
                if (u != null && !shot) { shot = true; yield return Wait(.5f); yield return Shot("u0105_towed"); }
                if (t > 100) break;
            }
            Check("D: hooked up before his eyes and taken to Doyle's", hooked && game.Doyle.Stage is "shop" or "ready", game.Doyle.Stage);
            game.PassHours(400); yield return Wait(3f); game.DevGo(game.MyCar.Pos + new Vector2(0, 60), null, "Doyle's"); yield return Wait(.6f); yield return Shot("u0105_doyles");
            Check("D: the same car, mended, at Doyle's kerb", game.MyCar == car && car.Active && !car.Damage.Any, game.DevCarWords(car));
            Danny.Enter(car); yield return Wait(.4f); Check("D: his again", Danny.Car == car && game.Doyle.Stage == "", game.Doyle.Stage);
            Check("D: the bill on the tab when he takes it, his last dollar towards it", game.Doyle.Tab > 0 && r.Money >= 0, $"bill {Rackets.Dollars(game.Doyle.Bill)}, tab {Rackets.Dollars(game.Doyle.Tab)}, {Rackets.Dollars(r.Money)} left");
            Danny.StepOut(car.Pos + new Vector2(0, 60), 0);
        }

        /// <summary>What E is on: never a chair while somebody can be spoken to; chosen with the wheel; and ordering from his seat.</summary>
        IEnumerator U0105Choice()
        {
            int stood = 0, several = 0, wrong = 0; string first = ""; Vector2 crowded = default; string crowdedIn = null; int most = 0; Vector2? stool = null;
            foreach (var id in new[] { "copper_owl", "backnumber", "paradise" })
            {
                game.Stage(Corner, 22 * 60, "clear"); game.DevGo(default, id, id); yield return Wait(1.5f);
                var room = game.Rooms.Current;
                for (float y = room.Data.room.yMin + 14; y < room.Data.room.yMax - 14; y += 12)
                    for (float x = room.Data.room.xMin + 14; x < room.Data.room.xMax - 14; x += 12)
                    {
                        Danny.Danny.Place(new Vector2(x, y), 0);
                        var all = game.Targets.Where(t => t.InReach).ToList(); if (all.Count == 0) continue;
                        stood++; if (all.Count > 1) several++;
                        bool person = all.Any(t => t.Kind == Game.TargetKind.Tenant || t.Kind == Game.TargetKind.Spot && room.People.ContainsKey(((SpotData)t.What).id));
                        var on = game.Active;
                        if (person && on is { } a && a.Kind == Game.TargetKind.Furniture) { wrong++; if (first == "") first = $"{id} ({x:0}, {y:0}): {a.Prompt} before {string.Join(", ", all.Select(t => t.Prompt))}"; }
                        if (all.Count > most) { most = all.Count; crowded = new Vector2(x, y); crowdedIn = id; }
                        if (id == "copper_owl" && on is { } b && b.Prompt.StartsWith("Sit")) stool = new Vector2(x, y);
                    }
            }
            Check("I: somebody to talk to goes before a chair or a counter, wherever he stands", wrong == 0 && several > 20, $"{stood} places, {several} with more than one thing, {wrong} wrong {first}");
            game.Stage(Corner, 22 * 60, "clear"); game.DevGo(default, crowdedIn, crowdedIn); yield return Wait(1f); Danny.Danny.Place(crowded, 0); yield return Wait(.4f);
            float zoom = game.View.Bias; var was = game.Active?.What; yield return Shot("u0105_choice");
            Keys.Pick = 1; yield return Wait(.3f); var now = game.Active?.What; yield return Wait(1.2f);
            Check("I: Ctrl and the wheel choose another, it holds, and the view doesn't zoom", most > 1 && !Equals(was, now) && Equals(now, game.Active?.What) && game.View.Bias == zoom, $"{most} things in {crowdedIn}: \"{game.Active?.Prompt}\"");
            yield return Shot("u0105_chosen");
            if (stool is { } at)
            {
                game.Stage(Corner, 22 * 60, "clear"); game.DevGo(default, "copper_owl", "the Owl"); yield return Wait(1f); Danny.Danny.Place(at, 0); yield return Wait(.3f);
                yield return Press(); yield return Wait(.6f); bool sat = game.Sitting; string offered = string.Join(", ", game.Targets.Where(t => t.InReach).Select(t => t.Prompt));
                int drinks = game.Drinks, money = game.Rackets.Money; yield return Shot("u0105_seated");
                for (int i = 0; i < 6 && !(game.Active?.Prompt ?? "").ToLower().Contains("drink") && !(game.Active?.Prompt ?? "").ToLower().Contains("order"); i++) { Keys.Pick = 1; yield return Wait(.2f); }
                yield return Press(); yield return Wait(.5f);
                Check("I: seated he orders without getting up", sat && game.Sitting && game.Drinks == drinks + 1 && game.Rackets.Money < money, $"offered: {offered}; drinks {drinks} -> {game.Drinks}");
            }
            else Check("I: a seat at the Owl", false);
            game.Stage(Corner, 1200, "clear"); yield return Wait(.5f); zoom = game.View.Bias; float wide = game.Options.MapZoom;
            Keys.MapZoom = -4; yield return Wait(1f); yield return Shot("u0105_map_wide"); float wider = game.Options.MapZoom; Keys.MapZoom = 9; yield return Wait(1f); yield return Shot("u0105_map_close");
            Check("I: the little map has a zoom of its own", wider > wide * 1.8f && game.Options.MapZoom < wide && game.View.Bias == zoom, $"{wide:0.00}, {wider:0.00}, {game.Options.MapZoom:0.00}");
            Keys.MapZoom = -4; yield return Wait(.2f); game.Options.MapZoom = 1f;
        }

        IEnumerator U0105Phones()
        {
            game.Stage(Corner, 1200, "clear"); yield return Wait(.5f);
            Check("P: booths in the streets", Phones.Booths.Count >= 12, $"{Phones.Booths.Count}");
            var (pos, side) = Phones.Booths[0]; yield return OnStreet(pos + side * 26f); yield return Wait(.5f);
            string prompt = game.PromptNow; yield return Shot("u0105_booth");
            int money = game.Rackets.Money; yield return Press(); yield return Wait(.3f);
            Check("P: E at a booth, a nickel, the operator", game.Talk.Going && game.Talk.Who == "phone" && game.Rackets.Money == money - 5, $"\"{prompt}\"; {game.Talk.Page?.Text}");
            yield return Shot("u0105_phone"); yield return Over();
            foreach (var p in new[] { "garage", "people", "hello" }) { yield return Say("phone", p); yield return Over(); }
            game.Rackets.Money = 0; yield return OnStreet(pos + side * 26f); yield return Wait(.3f); yield return Press(); yield return Wait(.2f);
            Check("P: without a nickel, still Doyle's", game.Talk.Going && game.Talk.Page.Choices.Count > 1, game.Talk.Page?.Text); yield return Over();
        }

        /// <summary>The arrow: it points straight at the place, and never jumps about, walking past crossings.</summary>
        IEnumerator U0105Arrow()
        {
            game.Stage(Corner, 1200, "clear"); yield return Wait(.5f);
            var to = game.DevPlaces().First(p => p.Group == "At the door" && (p.At - Danny.Pos).magnitude > 1800f);
            game.Guide.Choose("test", to.Name, to.At); yield return Wait(1f);
            float turned = 0, worst = 0, last = game.ArrowTurn ?? 0; int flips = 0; float sign = 0; var dirs = new[] { Vector2.right, Vector2.down, Vector2.right, Vector2.up };
            for (int i = 0; i < 80; i++)
            {
                Keys.Move = dirs[i / 10 % 4]; yield return new WaitForSeconds(.1f);
                float now = game.ArrowTurn ?? last, by = MapMath.AngleDifference(last, now); turned += Mathf.Abs(by); worst = Mathf.Max(worst, Mathf.Abs(by));
                if (Mathf.Abs(by) > .02f) { if (sign != 0 && Mathf.Sign(by) != sign) flips++; sign = Mathf.Sign(by); } last = now;
            }
            Keys.Move = Vector2.zero; yield return Wait(.5f);
            float off = Mathf.Abs(MapMath.AngleDifference(game.ArrowTurn ?? 99, MapMath.Angle(to.At - Danny.Pos)));
            Check("G: the arrow is steady and points at the place", game.ArrowTurn != null && worst < .25f && flips < 12 && off < .12f, $"turned {turned:0.00} in all, {worst:0.00} at once, {flips} changes of mind, {off:0.00} off");
            yield return Shot("u0105_arrow");
            game.Guide.Clear();
        }

        IEnumerator U0105Shards()
        {
            game.Stage(Corner, 780, "clear"); yield return Wait(.5f);
            game.DevSpawn("taxi", 0); var car = game.Life.Extra.Last(c => c.Owner == "a spare car"); game.View.Snap(car.Pos); Danny.Danny.Place(car.Pos + new Vector2(0, 90), 0); yield return Wait(.5f);
            game.DevDamage(car, CarDamage.Front, .3f); yield return Wait(.12f); yield return Shot("u0105_knock"); yield return Wait(1.2f); yield return Shot("u0105_bits_lie");
            game.DevTotal(car); yield return Wait(.15f); yield return Shot("u0105_totalled"); yield return Wait(1.5f); yield return Shot("u0105_burning");
            Check("F: the car's size is what it was", car.Type.size == game.Vehicles["taxi"].size);
        }

        // ------------------------------------------------------------------ the night

        IEnumerator InTheNight()
        {
            foreach (var h in Speakeasies.All)
            {
                game.Stage(Corner, 22 * 60, "clear"); yield return Wait(.3f);
                Check($"N: {h.Name} is there", game.Rooms.PlaceOf(h.Hall) != null && game.Rooms.PlaceOf(h.Door) != null && game.Rooms.PlaceOf(h.Stair) != null, h.Hall);
                if (game.Rooms.PlaceOf(h.Hall) == null) continue;
                game.DevGo(h.Entrance + h.Out * 60f, null, "the door"); yield return Wait(1f); yield return Shot("u0105_" + h.Id + "_outside");
                // in at the unmarked door on his own feet
                Keys.Move = -h.Out; yield return Wait(.9f); Keys.Move = Vector2.zero; yield return Wait(.4f);
                Check($"N: in at the unmarked door", game.Rooms.Current?.Data.id == h.Door, game.Rooms.Current?.Data.id ?? "the street");
                if (game.Rooms.Current?.Data.id != h.Door) { game.DevGo(default, h.Door, "the door"); yield return Wait(.4f); }
                yield return Shot("u0105_" + h.Id + "_door");
                var link = game.Rooms.Current.Data.links[0];
                yield return By(link); yield return Press(); yield return Wait(.3f);
                Check("N: stopped by the man on the door", game.Talk.Going && game.Talk.Who == h.Doorman && game.Rooms.Current.Data.id == h.Door, game.Talk.Page?.Text);
                yield return Over(); int money = game.Rackets.Money;
                yield return Say(h.Doorman, "pay", game.Rooms.Current); Check("N: a dollar", game.Rackets.Doors.Contains(h.Id) && game.Rackets.Money == money - 100); yield return Over();
                yield return By(link); yield return Press(); yield return Wait(.5f);
                Check("N: and through", game.Rooms.Current?.Data.id == h.Stair, game.Rooms.Current?.Data.id); yield return Shot("u0105_" + h.Id + "_stair");
                var f = game.Rooms.Current.Data.flights[0]; bool down = f.upper == h.Stair;
                Danny.Danny.Place((down ? f.Head : f.Foot) + f.rise * (down ? 16f : -16f), 0); yield return Wait(.2f);
                Keys.Move = down ? -f.rise : f.rise; for (float t = 0; t < 4 && game.Rooms.Current?.Data.id != h.Hall; t += .1f) yield return Wait(.1f); yield return Wait(.5f); Keys.Move = Vector2.zero; yield return Wait(1.5f);
                Check("N: by the stairs into the room", game.Rooms.Current?.Data.id == h.Hall, game.Rooms.Current?.Data.id);
                if (game.Rooms.Current?.Data.id != h.Hall) { game.DevGo(default, h.Hall, h.Name); yield return Wait(1.5f); }
                var room = game.Rooms.Current; yield return Wait(2f); yield return Shot("u0105_" + h.Id + "_hall");
                Danny.Danny.Place(h.Stage + new Vector2(-70, 40), 0); yield return Wait(2f); yield return Shot("u0105_" + h.Id + "_band");
                Check("N: the band plays, people listen", room.Band is { Going: true } && room.Band.Count >= 3 && room.Life != null && room.Life.Guests > 0, $"{room.Band?.Count} players, {room.Life?.Guests} guests");
                Check("N: its music is on", game.SongOf(h.Id) > .05f, $"{game.SongOf(h.Id):0.00}");
                foreach (var who in room.Data.spots.Select(s => s.id)) { yield return Say(who, "hello", room); yield return Over(); }
                game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(8);
                Check("N: saved and loaded in it, and still known at the door", game.Rooms.Current?.Data.id == h.Hall && game.Rackets.Doors.Contains(h.Id), game.Rooms.Current?.Data.id);
                // noon: shut
                game.Stage(Corner, 12 * 60, "clear"); game.DevGo(h.Entrance + h.Out * 60f, null, "the door"); yield return Wait(2.5f);
                var bar = Physics2D.OverlapPoint(Map.ToUnity(h.Entrance, 0), PhysicsLayers.WorldMask);
                Note($"     before: {game.Rooms.Current?.Data.id ?? "outside"}, {(Danny.Pos - h.Entrance).magnitude:0} px from the door, locked {game.Rooms.PlaceOf(h.Door).Locked}, open {game.Rooms.PlaceOf(h.Door).Open}, at the sill: {(bar == null ? "nothing" : bar.transform.parent.name + "/" + bar.name)}");
                Keys.Move = -h.Out; yield return Wait(.9f); Keys.Move = Vector2.zero; yield return Wait(.2f);
                Check("N: shut at noon", game.Rooms.Current == null, $"{game.Rooms.Current?.Data.id}; locked {game.Rooms.PlaceOf(h.Door).Locked}, open {game.Rooms.PlaceOf(h.Door).Open}, room {game.Rooms.PlaceOf(h.Door).Room != null}, {game.Clock.Text}, {game.Mode}");
            }
            foreach (var (id, from) in new[] { ("copper_owl", 22), ("paradise", 22) })
            {
                game.Stage(Corner, from * 60, "clear"); game.DevGo(default, id, id); yield return Wait(3f);
                var stage = game.Rooms.Current.Data.furniture.First(f => f.kind == "interiors/bandstand").pos; game.View.Snap(stage); Danny.Danny.Place(stage + new Vector2(id == "copper_owl" ? -80 : 0, 110), -1.5f); yield return Wait(1.5f);
                yield return Shot("u0105_band_" + id); Check($"N: {id} has its band", game.Rooms.Current.Band is { Count: >= 4 }, $"{game.Rooms.Current.Band?.Count}, playing {game.Rooms.Current.Band?.Going}");
            }
        }

        IEnumerator By(LinkData l) { Danny.Danny.Place(l.pos - l.side * 20f, MapMath.Angle(l.side)); game.View.Snap(Danny.Pos); yield return Wait(.35f); }
    }
}
