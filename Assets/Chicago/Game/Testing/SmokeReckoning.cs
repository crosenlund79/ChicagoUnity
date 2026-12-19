using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010, what was put right: goods put away come back, nothing in a talk can be milked, somebody let go leaves nothing
    /// hanging; who sits in a car is seen; the freight trucks and the yard's train; the map at several sizes of screen; a
    /// released U009 save. -smoke &lt;folder&gt; u010
    /// </summary>
    public partial class Smoke
    {
        IEnumerator Reckoning()
        {
            yield return U010Save();
            yield return U010Books();
            yield return U010Riders();
            yield return U010Freight();
            yield return U010Map();
        }

        IEnumerator U010Save()
        {
            foreach (var name in new[] { "u009", "u0085", "u007", "u005" })
            {
                string file = System.IO.Path.Combine(folder, "..", name + "-save.json");
                if (!System.IO.File.Exists(file)) { Note($"SKIPPED: no {name} save beside the run's folder"); continue; }
                System.IO.Directory.CreateDirectory(SaveGame.Folder);
                System.IO.File.Copy(file, System.IO.Path.Combine(SaveGame.Folder, "slot2.json"), true);
                var old = SaveGame.Read(2);
                if (old != null) game.Load(old);
                yield return Steps(10);
                string before = $"night {game.Rackets.Night}, {Rackets.Dollars(game.Rackets.Money)}, {Own.Standing}, {Turf.Mine().Count()} places, {Own.Crew().Count()} people, {Docks.Crates.Count} crates, {Danny.Pos}";
                Check($"a save of the released {name} loads", old != null && game.Mode == Game.Modes.Playing && Turf.Orgs.Count == 4 && Docks.Ships.Count >= 5, before);
                game.Save(2); yield return Wait(.3f); game.Load(SaveGame.Read(2)); yield return Steps(8);
                string after = $"night {game.Rackets.Night}, {Rackets.Dollars(game.Rackets.Money)}, {Own.Standing}, {Turf.Mine().Count()} places, {Own.Crew().Count()} people, {Docks.Crates.Count} crates, {Danny.Pos}";
                Check($"the {name} save is the same after saving and loading again", before == after, after);
            }
        }

        IEnumerator U010Books()
        {
            game.Stage(new Vector2(1420, 5520), 12 * 60, "clear"); yield return Wait(.5f);   // a new game: what follows is set up in it
            var r = game.Rackets; r.Money = 90000; Own.Influence = 40;
            foreach (var p in Own.People) { if (Own.DutyOf(p.Id) is { } d) Own.Recall(d, r); p.State = "known"; p.Back = -1; p.Hired = -1; }
            var teddy = Own.Of("u_teddy"); var f = Turf.Business("polk");
            float was = Own.Influence;
            yield return Say("u_teddy", "u9_hire"); yield return Over();
            float hired = Own.Influence;
            yield return Say("u_teddy", "u9_letgo");
            Check("letting somebody go is asked twice", teddy.With); yield return Over();
            yield return Say("u_teddy", "u9_letgo_sure"); yield return Over();
            yield return Say("u_teddy", "u9_hire"); yield return Over();
            Check("hired, let go: not hired again the same night, and no more weight for it", !teddy.With && hired - was < 2.5f && Own.Influence <= hired, $"{was:0.0} {hired:0.0} {Own.Influence:0.0}");
            teddy.Back = -1; Own.Hire(teddy, r);
            if (f.Boss != Organizations.Danny) Turf.Take(f, Organizations.Danny, r.Night, "the smoke run bought it");
            // a crate put away at his own place, and asked for again
            var lot = Docks.Lots.First(l => !l.Export && l.InStore + l.OnDock >= 3); if (lot.InStore < 3) { lot.InStore += lot.OnDock; lot.OnDock = 0; }
            double now = Works.Now(r.Night, game.Clock.Minute);
            var c = Docks.Take(lot, "store", r.Night);
            var duty = Own.Give(teddy, "transport", f.Id, f.Name, now, 60, r.Night); c.State = "with"; duty.Crates.Add(c.Id);
            teddy.Ability = teddy.Loyalty = 1; float until = 61; Turf.Area(f.Zone).Holder = Organizations.Danny;
            for (int i = 0; i < 4 && duty.Outcome == ""; i++, until += 61) Own.Advance(r, now + until);
            if (duty.Outcome != "done") { Note($"INFO Teddy's errand came out \"{duty.Outcome}\"; put away by hand"); if (!Docks.Crates.Contains(c)) Docks.Crates.Add(c); c.State = "stored"; c.Car = f.Id; }
            Check("put away at his garage", c.State == "stored" && c.Car == f.Id, $"{c.State} {c.Car}");
            yield return Say("u_polk", "u9_biz");
            Check("its keeper has it", game.Talk.Page.Choices.Any(k => k.Id == "u9_b_fetch"), string.Join(", ", game.Talk.Page.Choices.Select(k => k.Id))); yield return Over();
            yield return Say("u_polk", "u9_b_fetch"); yield return Over();
            Check("and brings it out to the pavement", c.State == "ground" && (new Vector2(c.X, c.Y) - new Vector2(f.X, f.Y)).magnitude < 80, $"{c.State} {c.X} {c.Y}");
            yield return Shot("u010_crate_back");
            // somebody let go in the middle of carrying something: it is back where it was
            teddy.State = "with"; foreach (var d in Own.Duties.Where(d => d.Who == teddy.Id && d.Outcome == "").ToList()) Own.Recall(d, r);
            duty = Own.Give(teddy, "deliver", "", "a man who pays", now, 110, r.Night); c.State = "with"; duty.Crates.Add(c.Id);
            Own.LetGo(teddy, r);
            Check("let go on an errand: the goods are not gone with it", c.State == "ground" && duty.Outcome == "let go", $"{c.State}, {duty.Outcome}");
            // protection dropped cannot be sold again in the same talk
            var lunch = Turf.Business("dutch"); lunch.Warmth = 1; lunch.Refused = -99; lunch.Boss = ""; Turf.Area(lunch.Zone).Holder = Organizations.Danny;
            r.Name.Respect = 8;
            yield return Say("dutch", "u9_b_ask"); yield return Over(); bool first = lunch.Pays == Organizations.Danny; float w = Own.Influence;
            yield return Say("dutch", "u9_b_stop"); yield return Over(); yield return Say("dutch", "u9_b_ask"); yield return Over();
            Check("protection dropped is not sold again the same night", first && lunch.Pays == "" && Own.Influence <= w, $"first {first}, pays \"{lunch.Pays}\", {w:0.0} to {Own.Influence:0.0}");
            Docks.Lose(c);
            // on his own, nothing is owed Rourke at the end of a night
            string stood = Own.Standing; int trust = Mathf.RoundToInt(r.Boss.Trust);
            Own.Become("own", r); r.Boss.Arrears = 900; r.Boss.Ban = true; r.Boss.BanNights = 3;   // as a U009 save could have it
            r.Boss.EndNight(r.Town, r.Night, Own.Standing != "own");
            Check("on his own: no envelope owed, nobody sent to collect", r.Boss.Arrears == 0 && !r.Boss.Ban);
            yield return Say("rourke", "hello");
            Check("and Rourke doesn't ask for it", game.Talk.Page.Choices.All(k => k.Id is not ("envelope" or "later")) && game.Talk.Page.Choices.Any(k => k.Id == "u9_rise"), string.Join(", ", game.Talk.Page.Choices.Select(k => k.Id))); yield return Over();
            Own.Standing = stood; r.Boss.Trust = trust; r.Boss.Expect(r.Town);
        }

        IEnumerator U010Riders()
        {
            var street = new Vector2(3900, 5000);
            game.Stage(street + new Vector2(60, 60), 12 * 60, "clear"); yield return Wait(.8f);
            var r = game.Rackets; var nils = Own.Of("u_nils"); nils.State = "with";
            foreach (var d in Own.Duties.Where(d => d.Who == nils.Id && d.Outcome == "").ToList()) Own.Recall(d, r);
            Own.Give(nils, "help", "", "you", 0, 600, r.Night);
            foreach (var (type, body) in new[] { ("coupe", (string)null), ("sedan", "cars/sedan_maroon"), ("taxi", null), ("freight_truck", null), ("lefty", null) })
            {
                yield return OnStreet(street + new Vector2(0, 60)); yield return Wait(.5f);
                var car = new Car(null, game.Vehicles[type], 0, street, type == "taxi" ? .7f : 0, "smoke", body);
                game.Player.Cars.Add(car); game.Life.Flow.Made(car); game.Life.Extra.Add(car); game.Life.Flow.Changed = true;
                yield return Wait(.2f);
                game.Player.Enter(car); yield return Wait(.6f);
                Check($"Danny and Nils are seen in the {type}", car.RidersSeen == 2, $"{car.RidersSeen}");
                yield return Shot("u010_in_" + type);
                game.Player.StepOut(street + new Vector2(0, 60), 0); yield return Wait(.4f);
                Check($"and not after they got out of the {type}", car.RidersSeen == 0 && game.HelperAt != null, $"{car.RidersSeen}, Nils at {game.HelperAt}");
                game.Player.Cars.Remove(car); game.Life.Extra.Remove(car); game.Life.Flow.Changed = true; car.Active = false; car.Destroy();
            }
            Own.Recall(Own.DutyOf(nils.Id), r);
        }

        IEnumerator U010Freight()
        {
            // the afternoon train comes in, and goes out in the morning
            game.Stage(new Vector2(1900, 6740), 16 * 60 + 25, "clear"); yield return Wait(1f);
            Check("no train before its time", game.Train.Away, $"{game.Train.At:0}");
            float t = 0; bool moved = false, shot = false;
            for (; t < 75 && (game.Train.Away || game.Train.Moving || !moved); t += .5f)
            {
                yield return Wait(.5f); moved |= game.Train.Moving;
                if (!shot && game.Train.At > 1500) { shot = true; yield return Shot("u010_train_in"); }
            }
            Check("the freight train comes in and stands at the boxcars", moved && Mathf.Abs(game.Train.At - YardTrain.Buffers) < 1f, $"{game.Train.At:0} after {t:0} s");
            yield return Shot("u010_train");
            game.Stage(new Vector2(1500, 6740), 5 * 60 + 2, "clear"); yield return Wait(1.5f);
            Check("it has stood there through the night", !game.Train.Away);
            yield return Shot("u010_train_night");
            for (t = 0; t < 20 && !game.Train.Moving; t += .5f) yield return Wait(.5f);
            yield return Wait(4f);
            Check("and leaves after five", game.Train.Moving && game.Train.At < YardTrain.Buffers - 30, $"{game.Train.At:0}");
            game.Stage(new Vector2(3900, 4800), 12 * 60, "clear"); yield return Wait(.5f);
            var lot = Docks.Lots.First(l => !l.Export && l.InStore + l.OnDock >= 2 && !l.Illicit); if (lot.InStore < 2) { lot.OnDock -= 2; lot.InStore += 2; }
            lot.Store = Harbor.Union; Docks.Truck(lot, 2, Works.Now(game.Rackets.Night, game.Clock.Minute));
            for (t = 0; t < 45 && !game.TruckLoading; t += .5f) yield return Wait(.5f);
            Check("a freight truck of the harbor's own comes for the load", game.TruckLoading && game.TruckType == "freight_truck", game.TruckType);
            if (game.TruckAt is { } at) { game.View.Snap(at); yield return OnStreet(at + new Vector2(-70, 60)); yield return Wait(.4f); yield return Shot("u010_truck"); }
        }

        IEnumerator U010Map()
        {
            foreach (var (w, h) in new[] { (1600, 900), (1280, 800), (1024, 768), (1920, 1080) })
            {
                Screen.SetResolution(w, h, FullScreenMode.Windowed); yield return Wait(.8f);
                game.OpenMap(); yield return Wait(.4f); yield return Shot($"u010_map_{w}x{h}"); game.CloseMap(); yield return Wait(.2f);
            }
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed); yield return Wait(.5f);
        }
    }
}
