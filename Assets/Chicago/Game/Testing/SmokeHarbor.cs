using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U009, checked as a player would find it: A the harbor working; B a theft from ship to buyer; C the freight tunnel both
    /// ways; D a street changing hands, on the map and after a load; E a business taken over; F somebody hired, sent out and
    /// reporting; G the police working from what was seen; H loyal to Rourke; I on his own; J the city moving on; K an older
    /// save. Then the older milestones' systems, briefly. -smoke &lt;folder&gt; u009
    /// </summary>
    public partial class Smoke
    {
        Harbor Docks => game.Rackets.Harbor;
        Mercer Own => game.Rackets.Mercer;
        Organizations Turf => game.Rackets.Orgs;
        static readonly Vector2 Quay = new(4560, 5045);

        IEnumerator TheCityIsOurs()
        {
            yield return U009OldSave();
            yield return U009Harbor();
            yield return U009Rooms();
            yield return U009Theft();
            yield return U009Tunnel();
            yield return U009Territory();
            yield return U009Business();
            yield return U009People();
            yield return U009Rourke();
            yield return U009Police();
            yield return U009Saved();
            yield return U009MovesOn();
            yield return U009Regression();
            Time.timeScale = 1;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            game.Stage(Quay, 12 * 60, "clear"); yield return Wait(3f); yield return Timed("the quay at noon");
            game.Stage(Quay, 1320, "rain"); yield return Wait(3f); yield return Timed("the quay at night, rain");
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "rain"); yield return Wait(2f); yield return Timed("Marlowe Avenue at night, rain (U007's measure)");
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved");
        }

        IEnumerator Say(string who, string step, Room room = null) { game.Talk.With(who, room, step); yield return Wait(.15f); Note($"     {who}/{step}: {game.Talk.Page?.Text}"); }
        IEnumerator Over() { if (game.Talk.Going) game.Talk.End(); yield return Wait(.1f); }
        IEnumerator Steps(int n) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }

        IEnumerator U009OldSave()
        {
            string file = Path.Combine(folder, "..", "u0085-save.json");
            if (!File.Exists(file)) { Note("SKIPPED K: no U008.5 save beside the run's folder"); yield break; }
            Directory.CreateDirectory(SaveGame.Folder);
            File.Copy(file, Path.Combine(SaveGame.Folder, "slot2.json"), true);
            var old = SaveGame.Read(2);
            if (old != null) game.Load(old);
            yield return Steps(10);
            Check("K: a U008.5 save loads, and has a harbor", old != null && game.Mode == Game.Modes.Playing && Docks.Started && Docks.Ships.Count >= 5 && Turf.Orgs.Count == 4 && Own.People.Count > 0, $"{old?.Title}; night {game.Rackets.Night}, {Docks.Ships.Count} ships, {Docks.Lots.Count} lots");
            yield return Say("u_ingrid", "u_ice"); yield return Over();
            yield return OnStreet(Quay); yield return Wait(1f);
            game.Save(2); yield return Wait(.3f);
            game.Load(SaveGame.Read(2)); yield return Steps(8);
            Check("K: at the harbor, a job begun, saved and loaded again", Own.Job("ice").Step == 1 && Docks.Crates.Count(c => c.Room == "solberg_cellar") == 2 && (Danny.Pos - Quay).magnitude < 60, $"{Danny.Pos}");
        }

        IEnumerator U009Harbor()
        {
            game.Stage(new Vector2(4590, 5230), 12 * 60, "clear");
            yield return Wait(2f);
            Note("INFO ships: " + string.Join("; ", Docks.Ships.Select(s => $"{s.Name} {s.Stage} {s.Berth}")));
            Check("A: ships on the books, some alongside", Docks.Ships.Count >= 7 && Docks.Ships.Any(s => s.Stage == "alongside"));
            yield return Shot("u009_quay_day");
            // the clock run on quickly: every ship's way followed, the cargo counted
            double t = Works.Now(game.Rackets.Night, game.Clock.Minute);
            int landings = 0, jumps = 0; var was = Docks.Ships.ToDictionary(s => s.Id, s => (s.Stage, Docks.Where(s, t)));
            for (int k = 0; k < 2880; k++)
            {
                t += 1; Docks.Advance(t);
                foreach (var s in Docks.Ships)
                {
                    var at = Docks.Where(s, t);
                    if (at != null && was[s.Id].Item2 is { } b && (at.Value - b).magnitude > 260) jumps++;
                    if (s.Stage == "alongside" && was[s.Id].Stage == "in") landings++;
                    was[s.Id] = (s.Stage, at);
                }
            }
            Check("A: two days of ships: they come in, tie up and go, without a jump", landings >= 4 && jumps == 0, $"{landings} landings, {jumps} jumps");
            Check("A: no piece of cargo made or lost", Docks.Lots.All(l => l.Sum() == l.Units), $"{Docks.Lots.Count} lots");
            foreach (var (name, minute, weather) in new[] { ("night", 1330f, "clear"), ("rain", 1330f, "rain") })
            {
                game.Stage(Docks.Ships.Count > 0 ? new Vector2(4600, 4800) : Quay, minute, weather);
                yield return Wait(4f);
                yield return Shot("u009_union_" + name);
            }
            game.Stage(new Vector2(4600, 4800), 11 * 60, "clear"); yield return Wait(6f);
            Check("A: a gang at work on the dock and Brody with them", game.HandNames.Count(h => h.StartsWith("docker")) >= 2 && game.HandNames.Contains("u_brody"), string.Join(", ", game.HandNames));
            yield return Shot("u009_union_day");
            yield return OnStreet(new Vector2(4600, 5900)); yield return Wait(3f); yield return Shot("u009_customs_day");
            yield return OnStreet(new Vector2(4450, 6560)); yield return Wait(2f); yield return Shot("u009_office_day");
            // a truck comes for freight
            yield return OnStreet(new Vector2(3900, 4800));
            var lot = Docks.Lots.FirstOrDefault(l => !l.Export && l.InStore >= 2 && l.Store == Harbor.Union) ?? Docks.Lots.First(l => !l.Export && l.InStore + l.OnDock >= 2);
            if (lot.InStore < 2) { lot.OnDock -= 2; lot.InStore += 2; }
            lot.Store = Harbor.Union;
            Docks.Truck(lot, 2, Works.Now(game.Rackets.Night, game.Clock.Minute));
            float w = 0; Vector2? truck = null, first = null;
            for (; w < 45 && !game.TruckLoading; w += .5f) { yield return Wait(.5f); truck = game.TruckAt; first ??= truck; }
            Check("A: a truck drives in for its load", first != null && truck != null && game.TruckLoading, $"from {first} to {truck} in {w:0} s");
            if (truck is { } at2) { yield return OnStreet(at2 + new Vector2(-70, 60)); yield return Wait(.5f); yield return Shot("u009_truck"); }
        }

        IEnumerator U009Rooms()
        {
            game.Stage(Quay, 12 * 60, "clear"); yield return Wait(1f);
            foreach (var id in new[] { Harbor.Union, "union_loft", Harbor.Customs, "bonded_offices", Harbor.Keeler, "keeler_cellar", Harbor.Solberg, "solberg_offices", "solberg_cellar", Harbor.Office, "harbor_office" })
            {
                var plan = game.Rooms.PlaceOf(id)?.Plan;
                if (plan == null) { Check("A: " + id + " is there", false); continue; }
                var spot = plan.spots.FirstOrDefault()?.pos ?? plan.room.center;
                yield return Stand(id, spot + new Vector2(0, 14)); yield return Wait(.5f);
                Check($"A: inside {id}", Here == id, Here + ": " + string.Join(", ", game.Rooms.Current?.People.Keys.ToArray() ?? new string[0]));
                yield return Shot("u009_room_" + id);
            }
        }

        IEnumerator U009Theft()
        {
            game.Stage(new Vector2(4450, 6560), 12 * 60, "clear"); yield return Wait(1f);
            var r = game.Rackets;
            yield return Say("u_moe", "u_job"); yield return Over();
            Check("B: Moe has a job", Own.Job("furs").Step == 1 && game.CaseTitles.Contains("Something off a ship"), string.Join(", ", game.CaseTitles));
            var lot = Docks.Lots.Where(l => !l.Export).OrderByDescending(l => l.Valuable).First();
            lot.Valuable = true; lot.Store = Harbor.Customs; lot.InStore += lot.OnShip + lot.OnDock; lot.OnShip = lot.OnDock = 0;
            yield return Say("u_manifest", "hello"); yield return Over();
            Check("B: the bonded list says where it is", lot.Known && Own.Job("furs").Step == 2);
            var plan = game.Rooms.PlaceOf(Harbor.Customs).Plan;
            var spot = plan.spots.First(s => s.id == "crates/customs");
            yield return Stand(Harbor.Customs, spot.pos + new Vector2(0, -20)); yield return Wait(.3f);
            var offer = game.Targets.FirstOrDefault(x => x.InReach && x.Prompt != null && x.Prompt.StartsWith("Take a crate"));
            Check("B: a crate can be taken in the cage", offer.Prompt != null, offer.Prompt ?? string.Join(" | ", game.Targets.Select(t => t.Prompt)));
            int before = lot.InStore, sum = lot.Sum();
            yield return Press(); yield return Wait(2.2f);
            Check("B: in his arms, and gone from the shed", Docks.Carried() != null && lot.InStore == before - 1 && lot.Sum() == sum, $"{Docks.Carried()?.Name}");
            yield return Shot("u009_crate");
            // out to a car, and to the buyer
            yield return OnStreet(new Vector2(4100, 5900));
            var car = Danny.Cars.First(c => c.Active);
            car.Place(new Vector2(4060, 5900), -Mathf.PI / 2); yield return Wait(.3f);
            var into = game.Targets.FirstOrDefault(x => x.InReach && x.Prompt == "Put it in the back");
            Check("B: it can go in a car", into.Prompt != null, string.Join(" | ", game.Targets.Select(t => t.Prompt)));
            yield return Press(); yield return Wait(.3f);
            Check("B: in the car", Docks.Carried() == null && Docks.Crates.Any(c => c.State == "car"));
            for (int i = 0; i < 2; i++) { var c = Docks.Take(lot, "store", r.Night); if (c != null) { c.State = "ground"; c.Room = Harbor.Office; var m = game.Rooms.PlaceOf(Harbor.Office).Plan.people.First(p => p.id == "u_moe").pos; (c.X, c.Y) = (m.x + 30, m.y); } }
            car.Place(new Vector2(4120, 6400), -Mathf.PI / 2);
            var moe = game.Rooms.PlaceOf(Harbor.Office).Plan.people.First(p => p.id == "u_moe");
            yield return Stand(Harbor.Office, moe.pos + MapMath.FromAngle(moe.facing) * 30); yield return Wait(.4f);
            int money = r.Money;
            yield return Say("u_moe", "u9_sell"); yield return Say("u_moe", "u9_sell_all"); yield return Over();
            Check("B: sold once, and paid once", r.Money > money && Docks.Crates.Count == 0 && Own.Job("furs").Outcome == "sold", $"+{Rackets.Dollars(r.Money - money)}; {Docks.Crates.Count} crates left; {Own.Job("furs").Count} counted");
            int paid = r.Money; yield return Say("u_moe", "u9_sell_all"); yield return Over();
            Check("B: no second payment", r.Money == paid);
        }

        IEnumerator U009Tunnel()
        {
            game.Stage(Quay, 12 * 60, "clear"); yield return Wait(.5f);
            yield return Say("u_ingrid", "u_ice"); yield return Over();
            var links = game.Rooms.Places.SelectMany(p => p.Plan.links.Select(l => (p.Plan.id, l))).ToList();
            var down = links.FirstOrDefault(x => x.id == "solberg_cellar" && x.l.to != null && x.l.to.StartsWith("freight")); var across = links.FirstOrDefault(x => x.id == "keeler_cellar" && x.l.to != null && x.l.to.StartsWith("freight"));
            Check("C: both cellars have a door to the freight tunnel", down.l != null && across.l != null);
            if (down.l == null || across.l == null) yield break;
            yield return UseLink("solberg_cellar", down.l.id);
            Check("C: Solberg's cellar to the tunnel", game.Deep && Here == down.l.to, Here);
            yield return Shot("u009_tunnel");
            yield return Walked("in the docks' end of the tunnel", Vector2.right);
            string back = links.First(x => x.id == across.l.to && x.l.to == "keeler_cellar").l.id;
            yield return UseLink(across.l.to, back);
            Check("C: the tunnel to Keeler's cellar", Here == "keeler_cellar", Here);
            foreach (var c in Docks.Crates.Where(c => c.Room == "solberg_cellar").ToList())
            {
                yield return Stand("keeler_cellar", game.Rooms.PlaceOf("keeler_cellar").Plan.room.center + new Vector2(40, 60));
                c.State = "carried"; c.Room = ""; yield return Wait(.3f);
                var t = game.Targets.FirstOrDefault(x => x.InReach && x.Prompt == "Set the crate down");
                Check("C: the case can be set down", t.Prompt != null); yield return Press(); yield return Wait(.3f);
            }
            Check("C: both cases carried through", Own.Job("ice").Step == 2);
            yield return UseLink("keeler_cellar", across.l.id);
            Check("C: and back into the tunnel", game.Deep, Here);
        }

        IEnumerator U009Territory()
        {
            game.Stage(new Vector2(4100, 4720), 1230, "clear"); yield return Wait(3f);
            var z = Turf.Area("northdock");
            yield return Say("u_brody", "hello"); yield return Over();
            Own.Job("lean").Step = 1; Own.Job("lean").Outcome = ""; z.Holder = "hegarty"; z.Rival = "wrobel"; z.Push = .5f;
            game.Stay(); yield return Wait(2.5f);
            Check("D: two men on the north dock's corner", game.HandNames.Count(h => h.StartsWith("post/northdock/wrobel")) == 2, string.Join(", ", game.HandNames));
            yield return Shot("u009_corner");
            yield return Say("u_lean", "u_pay"); yield return Over(); yield return Wait(.5f);
            Check("D: paid to leave: the job is settled, the push falls", Own.Job("lean").Outcome == "bought" && z.Push < .5f, $"push {z.Push:0.00}");
            z.Hold = .2f; bool turned = false;
            for (int i = 0; i < 6 && !turned; i++) turned = Turf.Press(z, Organizations.Danny, .3f, game.Rackets.Night, "the dock took Mercer's word");
            Turf.Learn(z, 2, game.Rackets.Night);
            Check("D: the dock changes hands", z.Holder == Organizations.Danny && z.Believed == Organizations.Danny, z.State(game.Rackets.Night));
            game.OpenMap(); yield return Wait(.3f); yield return Shot("u009_map");
            game.Sheet.ToggleTurf(); yield return Wait(.3f); yield return Shot("u009_map_turf");
            game.Sheet.ShowCity(); yield return Wait(.3f); yield return Shot("u009_map_turf_city");
            Check("D: the territory layer is on", game.Sheet.TurfOn); game.Sheet.ToggleTurf(); game.CloseMap(); yield return Wait(.2f);
            game.Save(3); yield return Wait(.3f); game.Load(SaveGame.Read(3)); yield return Steps(6);
            Check("D: still his after a load", Turf.Area("northdock").Holder == Organizations.Danny && Turf.Zones.Count == 18);
        }

        IEnumerator U009Business()
        {
            var r = game.Rackets; r.Money = 90000; r.Name.Respect = 6; Own.Influence = 30;
            var f = Turf.Business("polk"); f.Warmth = .6f;
            yield return Say("u_polk", "u9_biz"); yield return Say("u_polk", "u9_b_buy"); yield return Say("u_polk", "u9_b_pay"); yield return Over();
            Check("E: Polk's garage is Danny's, and paid for", f.Boss == Organizations.Danny && r.Money < 90000, $"{Rackets.Dollars(90000 - r.Money)}");
            int nights = 6, most = 0;
            for (int i = 0; i < nights; i++) { int n = r.Night + i; Turf.EndNight(r, n); Own.EndNight(r, n); most = Mathf.Max(most, f.Till); }
            Check("E: it earns, and the till does not fill for ever", most > 0 && f.Till <= f.Income * 3, $"{Rackets.Dollars(f.Till)} in the till, {Rackets.Dollars(most)} at most");
        }

        IEnumerator U009People()
        {
            var r = game.Rackets; r.Money = 90000;
            yield return Say("u_teddy", "u9_hire"); yield return Over();
            var a = Own.Of("u_teddy"); Check("F: Teddy Marek works for Danny", a.State == "with", a.State);
            double now = Works.Now(r.Night, game.Clock.Minute); int said = Own.Reports.Count;
            var d = Own.Give(a, "watch", "southdock", "the south docks", now, 60, r.Night);
            Check("F: sent to watch the south docks, and only there", d != null && Own.Give(a, "watch", "foundry", "Foundry Street", now, 60, r.Night) == null);
            List<Mercer.Report> news = null;
            for (int i = 1; i <= 6 && news == null; i++) { var got = Own.Advance(r, now + 61 * i); if (got is { Count: > 0 }) news = got; }
            Check("F: a report comes back", news != null && Own.Reports.Count > said, news?[0].Text);
            a.State = "with"; foreach (var o in Own.Duties.Where(o => o.Who == a.Id && o.Outcome == "").ToList()) Own.Recall(o, r);
            Own.Give(a, "help", "", "you", now, 600, r.Night);
            yield return OnStreet(new Vector2(4100, 5000)); yield return Wait(1f);
            yield return Walked("with Teddy behind him", Vector2.up); yield return Wait(1f);
            Check("F: at his side on the street", game.HelperAt is { } at && (at - Danny.Pos).magnitude < 160, $"{game.HelperAt} and {Danny.Pos}");
            yield return Shot("u009_beside");
            game.OpenJournal(); yield return Wait(.2f); game.ShowOrganization(); yield return Wait(.3f); yield return Shot("u009_organization"); game.CloseJournal(); yield return Wait(.2f);
            Check("F: the page has him, the garage and the books", game.Organization.Any(l => l.Contains("Teddy")) && game.Organization.Any(l => l.Contains("A night:")));
        }

        IEnumerator U009Rourke()
        {
            game.Stage(Quay, 1230, "clear"); yield return Wait(.5f); var r = game.Rackets;
            r.Boss.Trust = 70; Own.Influence = 30; r.Name.Respect = 6;
            string before = Own.Standing;
            yield return Say("rourke", "u9_rise"); yield return Say("rourke", "u9_rise_lieutenant"); yield return Over();
            Check("H: loyal, and further up for it", before == "man" && Own.Standing == "lieutenant" && Own.Share > 0, $"{Own.Standing}, {Own.Share} in the hundred; Rourke {Turf.Relation(Organizations.Danny, "rourke", r.Night)}");
            game.Talk.With("rourke", null); yield return Wait(.2f); Check("H: his ordinary business goes on", game.Talk.Going && game.Talk.Page.Choices.Count > 1, string.Join(" | ", game.Talk.Page?.Choices.Select(c => c.Text) ?? new string[0])); yield return Over();
            yield return Say("rourke", "u9_rise_own"); yield return Say("rourke", "u9_rise_sure"); yield return Over();
            Check("I: on his own", Own.Standing == "own");
            game.Talk.With("rourke", null); yield return Wait(.2f); Check("I: Rourke still talks to him; the story is still there", game.Talk.Going, game.Talk.Page?.Text); yield return Over();
            Check("I: the cases are still in the journal", game.CaseTitles.Count > 0, string.Join(", ", game.CaseTitles));
            yield return Say("rourke", "u9_rise_man"); yield return Over();
            Note($"INFO I: asked back: {Own.Standing}");
        }

        IEnumerator U009Police()
        {
            game.Stage(Quay, 1230, "clear"); yield return Wait(.5f); var r = game.Rackets;
            var f = Turf.Business("polk"); f.Boss = Organizations.Danny;
            var quiet = r.Intel.Pressure(f.Place);
            for (int i = 0; i < 4; i++) r.Intel.Observe(f.Place, f.Name, f.District, "freight carried in at night", .8f, true, r.Night);
            Check("G: what is seen builds a case, nothing else does", quiet <= .01f && r.Intel.Pressure(f.Place) > 1, $"{quiet:0.0} -> {r.Intel.Pressure(f.Place):0.0}");
            bool found = Turf.Raided(r, f, r.Night);
            Check("G: a raid shuts it a while, not for good", found && !f.Open(r.Night) && f.Open(r.Night + 3) && f.Boss == Organizations.Danny, $"shut through night {f.Shut}");
        }

        IEnumerator U009Saved()
        {
            game.Stage(Quay, 1230, "clear"); yield return Wait(.5f); var r = game.Rackets;
            var lot = Docks.Lots.Where(l => l.InStore + l.OnDock > 3).OrderByDescending(l => l.InStore).First();
            string from = lot.InStore > 2 ? "store" : "dock";
            var held = Docks.Take(lot, from, r.Night); var ground = Docks.Take(lot, from, r.Night); if (ground != null) { ground.State = "ground"; ground.Room = Harbor.Union; }
            yield return Stand(Harbor.Union, game.Rooms.PlaceOf(Harbor.Union).Plan.spots.First().pos + new Vector2(0, 14)); yield return Wait(.4f);
            int crates = Docks.Crates.Count; string ships = string.Join(";", Docks.Ships.Select(s => s.Id + s.Stage + s.Berth)); int lots = Docks.Lots.Count;
            for (int i = 0; i < 2; i++) { game.Save(3); yield return Wait(.3f); game.Load(SaveGame.Read(3)); yield return Steps(5); }
            Check("K: saved in a shed with a crate in his arms, twice over: the same ships, lots and crates", Here == Harbor.Union && Docks.Crates.Count == crates && Docks.Carried() != null && Docks.Lots.Count == lots && ships == string.Join(";", Docks.Ships.Select(s => s.Id + s.Stage + s.Berth)), $"{Here}, {Docks.Crates.Count} crates of {crates}, {Docks.Lots.Count} lots");
            Check("K: every lot still adds up", Docks.Lots.All(l => l.Sum() == l.Units) && Docks.Mend() + Turf.Mend() + Own.Mend(game.Rackets) == 0);
        }

        IEnumerator U009MovesOn()
        {
            game.Stage(Quay, 1230, "clear"); yield return Wait(.5f); var r = game.Rackets;
            int events = Turf.Events.Count, voyages = Docks.Ships.Sum(s => s.Voyage), n = r.Night;
            game.Sleep("morning", "You sleep."); yield return Wait(1f);
            for (int i = 0; i < 5; i++) { Docks.Advance(Works.Now(n + i + 1, 1170)); Turf.EndNight(r, n + i); Own.EndNight(r, n + i); }
            Check("J: the city moved on without him", Docks.Ships.Sum(s => s.Voyage) > voyages && Turf.Events.Count > events, $"{Docks.Ships.Sum(s => s.Voyage) - voyages} sailings, {Turf.Events.Count - events} things happened: {string.Join(" / ", Turf.Events.TakeLast(4).Select(e => e.Text))}");
            Check("J: nobody swallowed the town", Turf.Orgs.Count(o => Turf.Zones.Any(z => z.Holder == o.Id)) >= 3, string.Join(", ", Turf.Orgs.Select(o => $"{o.Id} {Turf.Zones.Count(z => z.Holder == o.Id)}")));
        }

        /// <summary>The older milestones, each touched once.</summary>
        IEnumerator U009Regression()
        {
            yield return U008Data();
            yield return U008Delivered();
            yield return U008BrokenInto();
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear"); yield return Wait(1f);
            yield return UnderData();
            yield return ManholeDownAndUp();
            yield return OnStreet(Widening.Point(WorksAt.x, WorksAt.y));
            yield return StationStairs();
        }
    }
}
