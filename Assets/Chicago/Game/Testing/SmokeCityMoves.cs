using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: the city going on by itself, checked by its state as a player would find it: cars left standing and burning
    /// taken away (the fire out first), a hydrant and a lamp mended, the crews seen at work; a car delivered to order and a
    /// wrong one turned away; a driver pulled out who runs; a flat broken into and its things sold; the Bohemia's rules; the
    /// red arrows toward the police; the manholes on the map; the two new underpasses; Greenlawn and its chapel; joyriders;
    /// saved and loaded; the night slept through. -smoke &lt;folder&gt; u008
    /// </summary>
    public partial class Smoke
    {
        static readonly Vector2 WorksAt = new(800f, 600f);

        IEnumerator CityMovesOn()
        {
            yield return U008OldSave();
            yield return U008Data();
            yield return U008Underpass();
            yield return U008OutOfSight();
            yield return U008CrewsAtWork();
            yield return U008Delivered();
            yield return U008Jacked();
            yield return U008BrokenInto();
            yield return U008Bohemia();
            yield return U008Arrows();
            yield return U008Greenlawn();
            yield return U008Joyriders();
            yield return U008Saved();
            yield return U008Slept();
            Time.timeScale = 1;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            game.Stage(Cemetery.Centre, 11 * 60, "clear");
            yield return Wait(3f);
            yield return Timed("Greenlawn by day");
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "rain");
            yield return Wait(2f);
            yield return Timed("Marlowe Avenue at night, rain (U007's measure)");
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved");
        }

        // ------------------------------------------------------------------ what the city is made of

        /// <summary>A save the U007 build wrote (its smoke run saves on the Halloran Square platform), when there is one beside the run's folder.</summary>
        IEnumerator U008OldSave()
        {
            string file = System.IO.Path.Combine(folder, "..", "u007-save.json");
            if (!System.IO.File.Exists(file)) { Note("INFO E: no U007 save beside the run's folder to load"); yield break; }
            System.IO.Directory.CreateDirectory(SaveGame.Folder);
            System.IO.File.Copy(file, System.IO.Path.Combine(SaveGame.Folder, "slot2.json"), true);
            var old = SaveGame.Read(2);
            if (old != null) game.Load(old);
            for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
            Check("E: a save made by the U007 build loads, below the street where it was made", old != null && game.Mode == Game.Modes.Playing && game.Rackets?.Works != null && game.Rackets.Chop != null && game.Rackets.House != null && (old.District == null || Here != "the street"),
                $"{old?.Title}; at {Danny.Pos}, {Here}; {game.CityWorks?.Jobs.Count} jobs");
            yield return Wait(1f);
        }

        IEnumerator U008Data()
        {
            var places = MapPlaces.Of(game.Whole);
            var hatches = Below.Networks.SelectMany(n => n.hatches).ToList();
            var holes = places.Where(p => p.Icon == "manhole").ToList();
            Check("D: every manhole that goes somewhere is on the map, and only those", holes.Count == hatches.Count && hatches.All(h => holes.Any(p => (p.Pos - h.pos).sqrMagnitude < 1f)) && holes.All(p => !p.Listed && p.Close),
                $"{holes.Count} badges for {hatches.Count} manholes ({string.Join(", ", Below.Networks.Select(n => $"{n.id} {n.hatches.Length}"))})");
            Check("D: Greenlawn is in the atlas's index", places.Any(p => p.Id == "greenlawn" && p.Listed));
            var chapel = game.Rooms.PlaceOf(Cemetery.ChapelId);
            Check("D: Greenlawn: grounds, graves and the chapel", Cemetery.Grounds.width > 300f && Cemetery.Graves.Length > 40 && chapel?.Plan != null &&
                chapel.Plan.furniture.Count(f => f.kind.EndsWith("pew")) >= 4 && chapel.Plan.furniture.Any(f => f.kind.EndsWith("altar")) && chapel.Plan.furniture.Any(f => f.kind.EndsWith("candles")),
                $"{Cemetery.Grounds.size}, {Cemetery.Graves.Length} graves, chapel {Cemetery.ChapelId}");
            yield break;
        }

        /// <summary>Dorsey and Kessler Streets under the railway: the road graph runs through, and so does Danny.</summary>
        IEnumerator U008Underpass()
        {
            var roads = game.Crews.Roads;
            foreach (var (name, x) in new[] { ("Dorsey Street", 0f), ("Kessler Street", 1650f) })
            {
                int a = roads.Nearest(Widening.Point(x, -1440f)), b = roads.Nearest(Widening.Point(x, -300f));
                bool linked = Enumerable.Range(0, roads.Links(a)).Any(k => roads.Neighbour(a, k) == b);
                Check($"D: {name} runs under the railway on the road graph", linked, $"{roads.Nodes[a]} to {roads.Nodes[b]}");
            }
            Vector2 south = Widening.Point(-60f, -900f), edge = Widening.Point(0f, -1300f);
            game.Stage(south, 1290, "clear");
            yield return Wait(1f);
            Keys.Move = new Vector2(0, -1);
            Keys.Sprint = true;
            yield return Wait(1.6f);
            yield return Shot("u008_underpass");
            yield return Wait(1.2f);
            Keys.Move = Vector2.zero;
            Keys.Sprint = false;
            Check("D: on foot under the bridge from Dorsey Street into Dearing Street", Danny.Pos.y < edge.y - 20f, $"{Danny.Pos}, the Terrace begins at y {edge.y:0}");
        }

        // ------------------------------------------------------------------ A: the municipal services

        (Car car, Works.Job job) StrandOut(string type, float damage, string kind)
        {
            if (!game.Somewhere(out int a, out int b, out float along)) return (null, null);
            var roads = game.Crews.Roads;
            Vector2 d = (roads.Nodes[b] - roads.Nodes[a]).normalized, at = Vector2.Lerp(roads.Nodes[a], roads.Nodes[b], along) + RoadGraph.Right(d) * (roads.LaneOf(a, b) + 6f);
            var c = game.Strand(at, MapMath.Angle(d), type, new[] { damage, 0, 0, 0 }, kind == "abandoned" ? "" : "a stranded motorist");
            return (c, game.Report(c, kind, 2f, false, kind != "abandoned"));
        }

        int Far(IEnumerable<int> which, System.Func<int, Vector2> at) => which.Where(i => (at(i) - Danny.Pos).magnitude > 1800f).DefaultIfEmpty(-1).First();

        bool Closed(Works.Job j) => j != null && game.CityWorks.Get(j.Id) == null && game.CityWorks.Done.Any(d => d.Id == j.Id);
        static bool Off(Car c) => c == null || c.Root == null || !c.Active;

        IEnumerator U008OutOfSight()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(1f);
            var w = game.CityWorks;
            var (left, leftJob) = StrandOut("sedan", .2f, "abandoned");
            var (burnt, burntJob) = StrandOut("coupe", .62f, "breakdown");
            yield return Wait(.5f);
            int fireId = burntJob?.After ?? 0;
            var view = game.Scenery;
            int hydrant = Far(game.hydrants.Where(i => !view.Gone[i]), i => view.Data.props[i].pos);
            int lamp = Far(Enumerable.Range(0, view.Data.lamps.Length).Where(i => !view.Dark[i]), i => view.Data.lamps[i]);
            if (hydrant >= 0) game.BreakHydrant(hydrant, false);
            if (lamp >= 0) game.BreakLamp(lamp, false, "knocked");
            var hJob = w.Jobs.LastOrDefault(j => j.Kind == "hydrant");
            var lJob = w.Jobs.LastOrDefault(j => j.Kind == "lamp");
            Note($"INFO out of sight: {w.Jobs.Count} jobs: {string.Join("; ", w.Jobs.Select(j => $"{j.Id} {j.Kind}/{j.Service} {j.Stage} at {j.Place}"))}");
            Check("A: four things wrong, out of sight, reported", leftJob != null && burntJob != null && fireId > 0 && hJob != null && lJob != null, $"fire job {fireId}");
            Time.timeScale = 8f;
            for (float t = 0; t < 40f && !(Closed(leftJob) && Closed(burntJob) && Closed(hJob) && Closed(lJob)); t += .5f) yield return Wait(.5f);
            Time.timeScale = 1f;
            var done = w.Done;
            int fireAt = done.FindIndex(d => d.Id == fireId), towAt = done.FindIndex(d => d.Id == burntJob?.Id);
            Check("A: the car left standing is towed away", Closed(leftJob) && Off(left), $"{leftJob?.Stage}, car {(Off(left) ? "gone" : "still there")}");
            Check("A: the burning car: the fire put out, then the car towed", fireAt >= 0 && towAt > fireAt && Off(burnt), $"fire done #{fireAt}, tow done #{towAt}");
            Check("A: the hydrant mended", Closed(hJob) && hydrant >= 0 && !view.Gone[hydrant], hJob?.Stage);
            Check("A: the lamp mended and lit", Closed(lJob) && lamp >= 0 && !view.Dark[lamp], lJob?.Stage);
            Check("A: no duplicate jobs", w.Jobs.GroupBy(j => (j.Kind, j.Service, Mathf.RoundToInt(j.X), Mathf.RoundToInt(j.Y))).All(g => g.Count() == 1),
                $"{w.Jobs.Count} still open: {string.Join("; ", w.Jobs.Select(j => $"{j.Kind} {j.Stage}"))}");
            Note($"INFO game time {GameClock.TextOf(game.Clock.Minute)}; closed: {string.Join("; ", done.TakeLast(8).Select(j => $"{j.Kind}/{j.Service} {j.Note}"))}");
        }

        /// <summary>The crews in sight: a car broken down ahead, a tow truck comes for it; an engine on fire, the fire engine first.</summary>
        IEnumerator U008CrewsAtWork()
        {
            foreach (var (type, damage, name) in new[] { ("sedan", .3f, "tow"), ("taxi", .62f, "fire") })
            {
                game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
                yield return Wait(1f);
                var roads = game.Crews.Roads;
                int a = roads.Nearest(Danny.Pos), b = Enumerable.Range(0, roads.Links(a)).Select(k => roads.Neighbour(a, k)).OrderBy(n => (roads.Nodes[n] - Danny.Pos).sqrMagnitude).First();
                Vector2 d = (roads.Nodes[b] - roads.Nodes[a]).normalized, at = Vector2.Lerp(roads.Nodes[a], roads.Nodes[b], .3f) + RoadGraph.Right(d) * (roads.LaneOf(a, b) + 6f);
                var car = game.Strand(at, MapMath.Angle(d), type, new[] { damage, 0, 0, 0 }, "a stranded motorist");
                var job = game.Report(car, "breakdown", 1f, false, true);
                int fireId = job.After;
                Danny.Danny.Place(at + RoadGraph.Right(d) * 120f - d * 60f, MapMath.Angle(-RoadGraph.Right(d)));
                game.View.Snap(Danny.Pos);
                Time.timeScale = 3f;
                bool shot = false, doused = false, seen = false;
                StreetWorks.Unit last = null;
                var way = new List<string>();
                void Heard(StreetWorks.Unit x, string what) => way.Add($"{x.Crew.Service} {what}");
                game.StreetCrews.Did += Heard;
                for (float t = 0; t < 90f && !Closed(job); t += .25f)
                {
                    if (t % 6 == 0) foreach (var x in game.StreetCrews.Units) way.Add($"{t * 3:0} s {x.Crew.Service} {game.StreetCrews.Held(x)}");
                    // the crew this part is about: the fire engine for the fire, the tow truck for the breakdown
                    string service = name == "fire" ? Works.Fire : Works.Tow;
                    var u = game.StreetCrews.Units.FirstOrDefault(x => x.Job != null && x.Crew.Service == service && (x.Job.Id == job.Id || x.Job.Id == fireId));
                    if (u != null) last = u;
                    seen |= u?.Truck != null && game.View.View.Contains(u.Truck.Pos);
                    doused |= !Off(car) && car.Damage.Doused >= 1f && !Closed(job);
                    if (!shot && u != null && u.Phase == "work" && u.Truck != null && (u.Truck.Pos - car.Pos).magnitude < (name == "fire" ? 620f : 200f))
                    {
                        shot = true;
                        Time.timeScale = 1f;
                        yield return Wait(name == "fire" ? 2.5f : 1.5f);
                        yield return Shot(name == "fire" ? "u008_fire_engine" : "u008_tow_truck");
                        Time.timeScale = 3f;
                    }
                    yield return Wait(.25f);
                }
                // the car hangs on the hook until the truck is out of sight; then it is gone
                for (float t = 0; t < 40f && Closed(job) && !Off(car); t += .25f)
                {
                    if (t % 6 == 0) foreach (var x in game.StreetCrews.Units) way.Add($"closed + {t * 3:0} s {x.Crew.Service} {game.StreetCrews.Held(x)}");
                    yield return Wait(.25f);
                }
                game.StreetCrews.Did -= Heard;
                if (!Closed(job) || !Off(car)) foreach (var line in way) Note("     " + line);
                Time.timeScale = 1f;
                if (!shot && last?.Truck != null)
                    Note($"INFO {name}: {last.Crew.Name} {last.Phase}/{last.Step}, {(last.Truck.Pos - car.Pos).magnitude:0} px from the car, {(last.Truck.Pos - last.Goal).magnitude:0} from its place, speed {last.Truck.Speed:0}, stuck {last.Stuck:0.0} s, route {(last.Route == null ? "none" : $"{last.Route.Next}/{last.End}")}");
                if (Closed(job) && !Off(car))
                    foreach (var x in game.StreetCrews.Units)
                        Note($"INFO {name}, still on the hook: {x.Crew.Name} {x.Phase}/{x.Step}, {(x.Truck.Pos - Danny.Pos).magnitude:0} px from Danny, speed {x.Truck.Speed:0}, stuck {x.Stuck:0.0} s, route {(x.Route == null ? "none" : $"{x.Route.Next}/{x.End}")}; {game.StreetCrews.Held(x)}; wreck {(car.Pos - x.Truck.Pos).magnitude:0} px from it");
                Check(name == "fire" ? "A: in sight: the fire engine comes and puts the fire out" : "A: in sight: the tow truck comes and hitches the car", seen && shot && (name != "fire" || doused), $"seen {seen}, at work {shot}, doused {doused}");
                Check(name == "fire" ? "A: then the tow, and the street is clear" : "A: the car taken away, the street clear again", Closed(job) && Off(car) && !game.Life.Wrecks.Contains(car) && !game.Life.Extra.Contains(car), $"{job.Stage}");
            }
        }

        // ------------------------------------------------------------------ B: crime

        /// <summary>A sedan wanted at the Market Street Garage: a coupe is turned away, a sedan paid for and taken off the street.</summary>
        IEnumerator U008Delivered()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(1f);
            var chop = game.Rackets.Chop;
            var o = new ChopShop.Order { Id = chop.Next++, Buyer = "kaz", Garage = "market", Type = "sedan", Words = "a sedan, any colour", Pay = 6000, Night = game.Rackets.Night, Expires = game.Rackets.Night + 3 };
            chop.Orders.Add(o);
            var yard = game.Yard("market");
            Check("B: the Market Street Garage has a yard", yard != null);
            if (yard == null) yield break;
            int money = game.Rackets.Money;
            foreach (var type in new[] { "coupe", "sedan" })
            {
                int i = game.Parked.FindIndex(c => c.Active && c.Type.id == type && c.Owner is not ("danny" or "lefty"));
                if (i < 0) { Check($"B: a parked {type} to take", false); continue; }
                var car = game.Parked[i];
                Danny.Enter(car);
                yield return Wait(.3f);
                car.Place(yard.Value + new Vector2(0, 30f), 0);
                yield return Wait(.5f);
                Danny.StepOut(car.Pos + new Vector2(0, -40f), Mathf.PI * .5f);
                game.View.Snap(car.Pos);
                for (float t = 0; t < 30f && (game.inspection == null || game.inspection.Car != car || game.inspection.Step < 3); t += .25f) yield return Wait(.25f);
                if (type == "coupe") yield return Shot("u008_chop_inspection");
                bool rejected = type == "coupe";
                Check(rejected ? "B: the wrong car (a coupe for a sedan) is turned away" : "B: the right car is paid for",
                    rejected ? chop.Rejected >= 1 && o.Open && game.Rackets.Money == money : chop.Delivered >= 1 && !o.Open && game.Rackets.Money > money,
                    $"{game.inspection?.Wrong ?? "accepted"}; money {money} -> {game.Rackets.Money}");
                if (!rejected)
                {
                    yield return Wait(4f);
                    Check("B: the delivered car leaves circulation for good", !car.Active && chop.Gone.Contains(i), $"active {car.Active}, gone list {string.Join(",", chop.Gone)}");
                    int paid = game.Rackets.Money;
                    yield return Wait(2f);
                    Check("B: paid once only", game.Rackets.Money == paid && chop.Paid >= 1);
                }
                yield return Wait(1f);
            }
        }

        /// <summary>A car of the street's stopped beside Danny: E, and its driver gets out on the clear side and runs, shouting.</summary>
        IEnumerator U008Jacked()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1260, "clear");
            yield return Wait(3f);
            Car car = null;
            for (float t = 0; t < 30f && car == null; t += .2f)
            {
                car = game.Life.Flow.Motors.Select(m => m.Car).FirstOrDefault(c => c != null && c.Active && c.Speed < 20f && game.View.View.Contains(c.Pos) && !c.Damage.EngineDead);
                // nobody waiting at a crossing just now: one of them pulls over, as for a fire engine's bell
                if (car == null && t > 4f) foreach (var m in game.Life.Flow.Motors) if (m.Car != null && m.Car.Active && game.View.View.Contains(m.Car.Pos) && !m.Car.Damage.EngineDead) m.Yield = 3f;
                if (car == null) yield return Wait(.2f);
            }
            if (car == null) { Check("B: a car of the street's stopped to pull a driver from", false); yield break; }
            Vector2 f = MapMath.FromAngle(car.Heading), left = -RoadGraph.Right(f);
            Danny.Danny.Place(car.Pos + left * (car.Type.size.y * .5f + 16f), MapMath.Angle(-left));
            game.View.Snap(Danny.Pos);
            yield return new WaitForFixedUpdate();
            yield return Press();
            var fl = game.flights.FirstOrDefault(x => x.Car == car);
            Check("B: E beside a stopped car: Danny pulls the door open", fl != null, car.Type.id);
            if (fl == null) yield break;
            Vector2 last = fl.Who.Pos;
            float jump = 0, most = 0;
            bool shot = false, wasOut = false;
            for (float t = 0; t < 4f && game.flights.Contains(fl); t += Time.deltaTime)
            {
                // (the frame he comes out of the door he is put at it: from there on, every step is a step)
                if (fl.Out && wasOut) { jump = Mathf.Max(jump, (fl.Who.Pos - last).magnitude); most = Mathf.Max(most, (fl.Who.Pos - car.Pos).magnitude); }
                wasOut = fl.Out;
                last = fl.Who.Pos;
                if (!shot && t > 1.4f) { shot = true; yield return Shot("u008_carjack"); }
                yield return null;
            }
            Check("B: the driver gets out on the side that is clear and runs from Danny", fl.Out && most > 80f, $"out by the {(fl.Side == left ? "driver's" : fl.Side == -left ? "far" : "back")} side, {most:0} px from the car");
            Check("B: no teleporting: he walks out of the door", jump < 30f, $"largest step {jump:0.0} px");
            Check("B: he shouts for the police", fl.Said, fl.Line);
            Check("B: Danny at the wheel", Danny.Car == car);
        }

        /// <summary>A flat broken into at night: the door forced, a drawer gone through; what he took sold, the hot things only to a fence.</summary>
        IEnumerator U008BrokenInto()
        {
            float minute = 1380;
            var home = game.Rooms.Places.FirstOrDefault(p => p.Record != null && p.Record.template == "flat" && p.Record.kind is "flats" or "townhouse" or "flat" && !p.Opens(minute) && p.Plan.doors.Any(d => !d.inner));
            Check("B: a flat that is locked at night", home != null);
            if (home == null) yield break;
            var door = home.Plan.doors.First(d => !d.inner);
            Vector2 outside = Room.Outside(home.Plan, door, 14f);
            game.Stage(outside, minute, "clear");
            yield return Wait(1f);
            Danny.Danny.Place(outside, MapMath.Angle(-door.side));
            yield return Wait(.4f);
            var force = game.Targets.FirstOrDefault(t => t.Kind == Game.TargetKind.Crime && t.Prompt.StartsWith("Force"));
            Check($"B: \"Force the door\" is offered at {home.Record.id}", force.Prompt != null, force.Prompt);
            if (force.Prompt == null) yield break;
            for (int k = 0; k < 5 && !(game.Active is { } a && a.Prompt != null && a.Prompt.StartsWith("Force")); k++) { Keys.Next = true; yield return Wait(.2f); }
            yield return Press();
            yield return Wait(4.5f);
            Check("B: the door gives", home.Forced && game.Rackets.Burglary.Of(home.Record.id) != null);
            var go = game.Targets.FirstOrDefault(t => t.Kind == Game.TargetKind.Door && t.InReach);
            if (go.Prompt != null) { yield return Press(); yield return Wait(1f); }
            Check("B: and he is in", Here == home.Plan.id, Here);
            var room = game.Rooms.Current;
            int searched = 0, goods = game.Rackets.Goods.Carried.Count, cash = game.Rackets.Money;
            if (room != null)
                for (int i = 0; i < room.Data.furniture.Length && searched < 2; i++)
                {
                    var fu = room.Data.furniture[i];
                    if (!fu.kind.EndsWith("dresser") && !fu.kind.EndsWith("wardrobe") && !fu.kind.EndsWith("chest") && !fu.kind.EndsWith("bed") && !fu.kind.EndsWith("sideboard") && !fu.kind.EndsWith("flat_table")) continue;
                    yield return Stand(home.Record.id, fu.pos + new Vector2(0, 30f), -Mathf.PI * .5f);
                    yield return Wait(.3f);
                    var t = game.Targets.FirstOrDefault(x => x.Kind == Game.TargetKind.Crime && x.InReach);
                    if (t.Prompt == null) continue;
                    yield return Press();
                    yield return Wait(3f);
                    searched++;
                }
            yield return Shot("u008_burglary");
            var b = game.Rackets.Burglary.Of(home.Record.id);
            Check("B: drawers gone through: something taken, or nothing there (some homes are poor)", searched > 0 && b != null && b.Searched.Count >= searched,
                $"{searched} searched; goods {goods} -> {game.Rackets.Goods.Carried.Count}, cash {cash} -> {game.Rackets.Money}; {string.Join(", ", game.Rackets.Goods.Carried.Select(x => $"{x.Name} {x.Value}"))}");
            Note($"INFO reputation after an unseen break-in: {game.Rackets.Name.Standing()} ({game.Rackets.Name.Deeds.Count} deeds known), burglary seen {b?.Seen}");

            // the selling, honest and not
            var g = game.Rackets.Goods;
            var hot = g.Add("a silver cigarette case", "silver", 2400, "test", "a flat", game.Rackets.Night);
            var cold = g.Add("a man's wristwatch", "watch", 1800, "test", "a flat", game.Rackets.Night);
            if (hot != null) hot.Hot = true;
            var (cents, n) = g.Sell(true, x => x == hot || x == cold);
            Check("B: the pawnbroker buys what is not hot, and turns the hot thing down", n == 1 && cents == Mathf.RoundToInt(1800 * .55f) && g.Carried.Contains(hot), $"{n} for {cents}");
            var (fenced, m) = g.Sell(false, x => x == hot);
            var (again, twice) = g.Sell(false, x => x == hot);
            Check("B: the fence takes the hot one, for less; it cannot be sold twice", m == 1 && fenced == Mathf.RoundToInt(2400 * .35f) && twice == 0 && again == 0, $"{fenced}");
            int deeds = game.Rackets.Name.Deeds.Count;
            game.Rackets.Name.Did("burglary", false, game.Rackets.Night);
            Check("C: an unseen crime does nothing to his name", game.Rackets.Name.Deeds.Count == deeds);
            game.Rackets.Name.Did("burglary", true, game.Rackets.Night);
            Check("C: a seen one does", game.Rackets.Name.Deeds.Count == deeds + 1, game.Rackets.Name.Standing());
        }

        /// <summary>The Bohemia: asked and agreed, through Madame; refused; leaning on a woman for money never opens a door and has its price.</summary>
        IEnumerator U008Bohemia()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 23 * 60, "clear");
            yield return Wait(.5f);
            var r = game.Rackets;
            r.Money = 10000;
            var talk = new Conversations(r);
            var x = new TalkContext { Clock = game.Clock };
            var h = r.House;
            string Text(Page p) => p?.Text ?? "(nothing)";
            var stranger = talk.Choose("mae", "u8_ask", x);
            Check("C: Mae will not go up with a stranger", Text(stranger).Contains("don't know"), Text(stranger));
            talk.Choose("odette", "u8_settle_lottie", x);
            Check("C: settled with Madame first, fifteen dollars", h.Settled == "lottie" && r.Money == 10000 - Bohemia.Price);
            var up = talk.Choose("lottie", "u8_up", x);
            bool offered = up?.Choices.Any(c => c.Id == "u8_fade") == true && up.Choices.Any(c => c.Id == "u8_not");
            Check("C: she agrees, and he may still change his mind", offered, Text(up));
            float before = game.Clock.Minute;
            var after = talk.Choose("lottie", "u8_fade", x);
            if (after != null && after.Effects.TryGetValue("bohemia", out var v)) game.Bohemia(v.Split(':'));
            Check("C: upstairs, a fade to black, time passes", h.Of("lottie").Visits == 1 && game.Clock.Minute - before >= 45f, $"{game.Clock.Minute - before:0} minutes");
            Check("C: not twice in a night", talk.Choose("lottie", "u8_fade", x) == null);
            yield return Wait(5f);
            // leaning on Mae: she pays the first time; she will not go up with him after, settled or not
            var lean = talk.Choose("mae", "u8_lean", x);
            Check("C: leaning on Mae: she pays, frightened", r.House.Extorted == 1 && h.Of("mae").Resent >= 1f, Text(lean));
            talk.Choose("odette", "u8_settle_mae", x);
            var refused = talk.Choose("mae", "u8_up", x);
            Check("C: extortion never buys her: she refuses and Madame refunds", refused != null && refused.Choices.All(c => c.Id != "u8_fade") && refused.Effects.ContainsKey("bohemia") && talk.Choose("mae", "u8_fade", x) == null, Text(refused));
            // Lottie, who liked him, is leaned on too: what was between them does not cancel it
            float warm = h.Of("lottie").Warmth;
            talk.Choose("lottie", "u8_lean", x);
            Check("C: a friendly history does not cancel the harm", h.Of("lottie").Warmth < warm && h.Willing("lottie", r.Night) == "resent" && r.Name.Deeds.Count(d => d.Kind == "extortion") >= 2,
                $"warmth {warm:0.0} -> {h.Of("lottie").Warmth:0.0}, Madame's anger {h.MadameAnger:0.0}");
            var madame = talk.Open("odette", x);
            Check("C: Madame bars him from upstairs and tells him so", !h.Upstairs(r.Night) && h.Confronted == r.Night && Text(madame).Contains("stairs"), Text(madame));
            h.Lean("mae", r.Night);
            Check("C: no money farming: soon there is nothing to take, and the house is shut to him", h.Lean("mae", r.Night).cents == 0 && !h.Welcome(r.Night));
        }

        // ------------------------------------------------------------------ D: the way

        IEnumerator U008Arrows()
        {
            var o = Beat("riverside");
            game.Stage(o.Body.Pos + new Vector2(160, 0), 1290, "clear");
            yield return Wait(.5f);
            o = Beat("riverside");
            Keys.Slot = 1;
            yield return Wait(.4f);
            Look(o.Body.Pos + new Vector2(0, 260));
            Keys.FirePressed = true;
            yield return InGame(2.5f);
            Keys.Slot = 0;
            Check("D: a copper after Danny", o.Brain.Hunting && game.Police.Wanted > 0, $"wanted {game.Police.Wanted}");
            Check("D: no arrow for a copper in plain sight", game.threatsAt.Count == 0 || game.threatsAt.All(p => !game.View.View.Contains(p)));
            // round the corner from him: the copper at a crossing just off the screen (Danny stays where he is, in the street)
            Rect v = Map.Grow(game.View.View, 220f);
            var roads = game.Crews.Roads;
            int node = Enumerable.Range(0, roads.Nodes.Length).Where(i => roads.Links(i) > 0 && !v.Contains(roads.Nodes[i]))
                .OrderBy(i => (roads.Nodes[i] - Danny.Pos).sqrMagnitude).DefaultIfEmpty(-1).First();
            if (node >= 0) o.Body.Place(roads.Nodes[node], 0);
            yield return InGame(.6f);
            bool off = !game.View.View.Contains(o.Body.Pos);
            Check("D: off the screen, a red arrow points to him", off && game.threatsAt.Count > 0 && game.ThreatsShown > 0, $"{game.threatsAt.Count} threats, {game.ThreatsShown} arrows, copper {(off ? "off" : "on")} the screen");
            yield return Shot("u008_police_arrows");
            // far off and long out of sight: the police he has no way of knowing about stay unknown
            Danny.Danny.Place(o.Body.Pos + new Vector2(-2600f, -400f), Mathf.PI * .5f);
            game.View.Snap(Danny.Pos);
            Time.timeScale = 4f;
            yield return InGame(34f);
            Time.timeScale = 1f;
            var squad = game.Police.Car;
            bool honest = game.threatsAt.All(p => (p - Danny.Pos).magnitude < 650f || squad?.Car != null && (squad.Car.Pos - p).sqrMagnitude < 1f && squad.Pursuing);
            Check("D: no arrow toward police he has not seen or heard", honest, $"{game.threatsAt.Count} threats");
        }

        IEnumerator U008Greenlawn()
        {
            game.Stage(Cemetery.EastGate + new Vector2(60f, 0), 11 * 60, "clear");
            yield return Wait(1.5f);
            Keys.Move = Vector2.left;
            Keys.Sprint = true;
            yield return Wait(1.2f);
            Keys.Move = Vector2.zero;
            Keys.Sprint = false;
            Check("D: in through Greenlawn's gate", Cemetery.Grounds.Contains(Danny.Pos), $"{Danny.Pos}");
            var grave = Cemetery.Graves.OrderBy(g => (g - Danny.Pos).sqrMagnitude).First();
            Danny.Danny.Place(grave, -Mathf.PI * .5f);
            yield return Wait(.4f);
            var stone = game.Targets.FirstOrDefault(t => t.Kind == Game.TargetKind.Crime && t.Prompt == "Read the stone");
            Check("D: a headstone can be read", stone.Prompt != null);
            if (stone.Prompt != null) yield return Press();
            game.View.Snap(Cemetery.Centre);
            Danny.Danny.Place(Cemetery.Centre + new Vector2(60f, 40f), 0);
            yield return Wait(2f);
            yield return Shot("u008_greenlawn");
            Danny.Danny.Place(Cemetery.ChapelDoor, Mathf.PI);
            yield return Wait(.5f);
            var door = game.Targets.FirstOrDefault(t => t.Kind == Game.TargetKind.Door && t.InReach);
            if (door.Prompt != null) yield return Press();
            yield return Wait(1.2f);
            Check("D: into Greenlawn Chapel", Here == game.Rooms.PlaceOf(Cemetery.ChapelId)?.Plan.id, $"{Here} (\"{door.Prompt}\")");
            yield return Shot("u008_chapel");
        }

        IEnumerator U008Joyriders()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 23 * 60, "clear");
            yield return Wait(1.5f);
            game.StartJoyride();
            var j = game.joyride;
            Check("D: joyriders at night: a cabriolet", j?.Car != null && j.Car.Type.id == "cabriolet");
            bool seen = false;
            for (float t = 0; t < 25f && j != null && game.joyride == j && !seen; t += .2f)
            {
                seen = game.View.View.Contains(j.Car.Pos) && (j.Car.Pos - Danny.Pos).magnitude < 260f;
                yield return Wait(.2f);
            }
            if (seen) yield return Shot("u008_joyriders");
            Check("D: they come by where he can see them", seen);
        }

        // ------------------------------------------------------------------ E: kept

        IEnumerator U008Saved()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(1f);
            var r = game.Rackets;
            r.Chop.Orders.Add(new ChopShop.Order { Id = r.Chop.Next++, Buyer = "leon", Garage = "freight", Type = "taxi", Words = "a taxi", Pay = 4000, Night = r.Night, Expires = r.Night + 2 });
            r.Goods.Add("a brooch", "jewel", 3000, "riverside/12", "a flat", r.Night).Hot = true;
            r.House.Visit("lottie", r.Night);
            r.Burglary.Start("riverside/12", "a flat on Pruitt Street", "riverside", r.Night, false);
            r.Name.Did("chop", true, r.Night);
            var (car, job) = StrandOut("sedan", .2f, "abandoned");
            var view = game.Scenery;
            int hydrant = Far(game.hydrants.Where(i => !view.Gone[i]), i => view.Data.props[i].pos);
            if (hydrant >= 0) game.BreakHydrant(hydrant, false);
            yield return Wait(.5f);
            int jobs = game.CityWorks.Jobs.Count, wrecks = game.Life.Wrecks.Count + game.Life.Extra.Count, money = r.Money;
            bool written = game.Save(3);
            yield return Wait(.3f);
            game.Load(SaveGame.Read(3));
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            r = game.Rackets;
            Check("E: saved and loaded: orders, goods, the Bohemia, a burglary, his name", written && r.Chop.Orders.Any(o => o.Buyer == "leon") && r.Goods.Carried.Any(g => g.Name == "a brooch" && g.Hot) &&
                r.House.Of("lottie").Visits == 1 && r.Burglary.Of("riverside/12") != null && r.Name.Deeds.Any(d => d.Kind == "chop") && r.Money == money);
            Check("E: the open jobs kept, and the car still waiting for its truck (once)", game.CityWorks.Jobs.Count == jobs && (job == null || game.StreetCrews.Cars.ContainsKey(job.Id)) && hydrant >= 0 && view.Gone[hydrant] == (game.CityWorks.Jobs.Any(x => x.Prop == hydrant)),
                $"{game.CityWorks.Jobs.Count} of {jobs} jobs; cars standing {game.Life.Wrecks.Count + game.Life.Extra.Count} (before {wrecks})");
            Check("E: no car twice", game.Life.Wrecks.Concat(game.Life.Extra).GroupBy(c => (Mathf.RoundToInt(c.Pos.x / 8f), Mathf.RoundToInt(c.Pos.y / 8f))).All(g => g.Count() == 1));
        }

        IEnumerator U008Slept()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(1f);
            var (car, job) = StrandOut("sedan", .2f, "abandoned");
            var view = game.Scenery;
            int lamp = Far(Enumerable.Range(0, view.Data.lamps.Length).Where(i => !view.Dark[i]), i => view.Data.lamps[i]);
            if (lamp >= 0) game.BreakLamp(lamp, false, "knocked");
            int night = game.Rackets.Night;
            game.Sleep("morning", "You sleep.");
            yield return Wait(1f);
            Check("E: slept through: the crews worked the night, nothing reset", Closed(job) && lamp >= 0 && !view.Dark[lamp] && game.Clock.Minute >= 1900f && game.Rackets.Night == night,
                $"tow {job?.Stage}, lamp {(lamp >= 0 && view.Dark[lamp] ? "dark" : "lit")}, night {night} -> {game.Rackets.Night}, {GameClock.TextOf(game.Clock.Minute)}");
            Check("E: no stuck or orphaned work, no queue grown", game.CityWorks.Jobs.Count <= 4 && game.StreetCrews.Units.All(u => u.Job == null || game.CityWorks.Get(u.Job.Id) != null),
                $"{game.CityWorks.Jobs.Count} open ({string.Join("; ", game.CityWorks.Jobs.Select(j => $"{j.Kind} {j.Stage}"))}), {game.StreetCrews.Units.Count} crews out");
        }
    }
}
