using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U006: the buildings with floors, as a player goes through them: in by the street door, up and down every flight with the
    /// walking keys only, everything on every floor within reach, saved and found again upstairs, the neighbours on their
    /// rounds, and out again. -smoke &lt;folder&gt; u006
    /// </summary>
    public partial class Smoke
    {
        static readonly string[] Houses = { "home_hall", "ledger_lobby", "bohemia" };

        IEnumerator Floors()
        {
            yield return Stairways();
            yield return FloorsReached();
            yield return SavedUpstairs();
            yield return Residents();
            yield return FloorViews();
            yield return FloorSpeed();
        }

        string Here => game.Rooms.Current?.Data.id ?? "the street";
        IEnumerable<InteriorData> FloorsOf(string hall) { int b = game.Rooms.PlaceOf(hall).Plan.building; return game.Rooms.Places.Where(p => p.Plan.building == b).Select(p => p.Plan); }

        /// <summary>Stands Danny on a floor of a building, wherever that is.</summary>
        IEnumerator Stand(string room, Vector2 at, float facing = 0)
        {
            game.Rooms.Floor(room);
            Danny.Danny.Place(at, facing);
            game.View.Snap(at);
            game.Rooms.Follow(at, true, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Walks along a flight by the keys alone; how it went.</summary>
        IEnumerator Along(FlightData f, bool up, string shot)
        {
            string from = up ? f.lower : f.upper, to = up ? f.upper : f.lower;
            Vector2 way = up ? f.rise : -f.rise, start = (up ? f.Foot : f.Head) - way * 26f;
            yield return Stand(from, start, MapMath.Angle(way));
            string before = Here;
            float jump = 0, eye = 0, dark = 1f, turned = -1f;
            Vector2 last = Danny.Pos, seen = game.View.Eye;
            bool shotTaken = false;
            Keys.Move = way;
            for (float t = 0; t < 4f && Vector2.Dot(Danny.Pos - start, way) < f.Length + 46f; t += Time.deltaTime)
            {
                yield return null;
                jump = Mathf.Max(jump, (Danny.Pos - last).magnitude / Mathf.Max(Time.deltaTime, 1 / 50f));
                eye = Mathf.Max(eye, (game.View.Eye - seen).magnitude / Mathf.Max(Time.deltaTime, 1 / 50f));
                last = Danny.Pos;
                seen = game.View.Eye;
                dark = Mathf.Min(dark, game.Rooms.All.Where(r => r.Data.building == game.Rooms.PlaceOf(from).Plan.building).Sum(r => r.Alpha));
                if (turned < 0 && Here == to) turned = f.Along(Danny.Pos);
                if (shot == null || shotTaken || turned < 0) continue;
                shotTaken = true;
                Keys.Move = Vector2.zero;
                yield return Wait(.12f);
                yield return Shot(shot);
                last = Danny.Pos;
                seen = game.View.Eye;
                Keys.Move = way;
            }
            Keys.Move = Vector2.zero;
            yield return Wait(.15f);
            float end = Vector2.Dot(Danny.Pos - start, way), off = Mathf.Abs(Vector2.Dot(Danny.Pos - start, MapMath.Orthogonal(way)));
            Check($"{from} {(up ? "up" : "down")} to {to}", before == from && Here == to && end > f.Length + 30f && off < 4f && jump < 260f && eye < 420f && dark > .9f,
                $"started in {before}, now in {Here}, {end:0} px along ({f.Length:0} of stairs), {off:0} aside; changed at {turned:0.00}; fastest step {jump:0} px/s, the view {eye:0}; floors shown at least {dark:0.00}");
        }

        IEnumerator Stairways()
        {
            foreach (var hall in Houses)
            {
                var plan = game.Rooms.PlaceOf(hall).Plan;
                var door = plan.doors.First(d => !d.inner);
                game.Stage(Room.Outside(plan, door, 14f), 1290, "rain");
                yield return Wait(.6f);
                yield return Press();
                yield return Wait(.5f);
                Check($"in at the street door of {plan.name}", Here == hall, $"in {Here}");
                yield return Shot("floor_" + hall);
                var flights = FloorsOf(hall).SelectMany(p => p.flights.Where(f => f.lower == p.id)).ToList();
                Note($"     {plan.name}: floors {string.Join(" ", game.Rooms.LevelsIn(plan.building))}, {flights.Count} flights, {FloorsOf(hall).Count()} rooms");
                foreach (var f in flights)
                {
                    yield return Along(f, true, "stairs_up_" + f.upper);
                    yield return Along(f, false, "stairs_down_" + f.lower);
                    // half way, and back: nothing has changed
                    yield return Stand(f.lower, f.Foot - f.rise * 20f);
                    Keys.Move = f.rise;
                    yield return Wait((20f + f.Length * .66f) / 108f);
                    string top = Here;
                    Keys.Move = -f.rise;
                    yield return Wait((f.Length * .66f + 24f) / 108f);
                    Keys.Move = Vector2.zero;
                    Check($"turned round on the stairs to {f.upper}", top == f.upper && Here == f.lower, $"{top} at two thirds, then {Here}");
                }
                // out again from where he is: the ground floor's door
                var room = game.Rooms.Get(hall);
                yield return Stand(hall, room.InsideOf(door, 12f));
                yield return Wait(.2f);
                yield return Press();
                yield return Wait(1f);
                Check($"and out of {plan.name}", game.Rooms.Current == null && game.Rooms.LevelOf(plan.building) == 0 && game.Rooms.All.All(r => r.Data.building != plan.building || r.Alpha == 0), $"in {Here}, floor {game.Rooms.LevelOf(plan.building)}");
            }
        }

        /// <summary>From the stairs or the door of every floor: every spot, door and flight on it can be walked to, and each closed floor is solid.</summary>
        IEnumerator FloorsReached()
        {
            foreach (var hall in Houses)
                foreach (var level in FloorsOf(hall).GroupBy(p => p.level).OrderBy(g => g.Key))
                {
                    var rooms = level.ToList();
                    var first = rooms[0];
                    var f = rooms.SelectMany(r => r.flights).First();
                    var owner = rooms.First(r => r.flights.Contains(f));
                    Vector2 from = f.lower == owner.id ? f.Foot - f.rise * 14f : f.Head + f.rise * 14f;
                    yield return Stand(owner.id, from);
                    // the doors between rooms stand in the way only as leaves, which are no walls: a flood over the whole floor
                    var seen = new HashSet<(int, int)> { (0, 0) };
                    var open = new Queue<(int, int)>();
                    var free = new List<Vector2>();
                    open.Enqueue((0, 0));
                    while (open.Count > 0 && free.Count < 20000)
                    {
                        var (x, y) = open.Dequeue();
                        Vector2 p = from + new Vector2(x, y) * 8f;
                        if (!first.building_rect.Contains(p) || Physics2D.OverlapCircle(Map.ToUnity(p), Person.Radius * .95f * Map.Unit, PhysicsLayers.WorldMask) != null) continue;
                        free.Add(p);
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (seen.Add((x + dx, y + dy))) open.Enqueue((x + dx, y + dy));
                    }
                    string bad = "";
                    foreach (var r in rooms)
                    {
                        foreach (var s in r.spots) if (!free.Any(p => (p - s.pos).magnitude < s.radius)) bad += " " + s.id;
                        foreach (var d in r.doors) if (!free.Any(p => (p - game.Rooms.Get(r.id).InsideOf(d, 10f)).magnitude < 20f)) bad += $" a door of {r.id}";
                        foreach (var q in r.quiet) if (q.id != "" && !free.Any(p => (p - (q.pos - q.side * 14f)).magnitude < 22f)) bad += " " + q.id;
                        foreach (var l in r.links) if (!free.Any(p => (p - (l.pos - l.side * 20f)).magnitude < 30f)) bad += " " + l.id;
                        foreach (var w in r.flights) if (!free.Any(p => (p - (w.lower == r.id ? w.Foot - w.rise * 14f : w.Head + w.rise * 14f)).magnitude < 10f)) bad += $" the stairs {w.lower}-{w.upper}";
                    }
                    Check($"{first.id}, {Rooms.NameOf(level.Key).ToLowerInvariant()}: all of it can be walked to", bad == "" && free.Count > 100, $"{free.Count} places, {rooms.Count} rooms;{bad}");
                }
        }

        /// <summary>On the sill of a door to the street or the yard, where they fade as they go.</summary>
        bool InDoorway(string hall, int level, Vector2 at) => FloorsOf(hall).Where(r => r.level == level).Any(r => r.doors.Any(d => !d.inner && (at - Room.DoorCentre(r, d)).magnitude < 20f));

        IEnumerator SavedUpstairs()
        {
            foreach (var id in new[] { "home", "marlowe_third", "marlowe_cellar", "ledger_newsroom", "ledger_third", "bohemia_third" })
            {
                var plan = game.Rooms.PlaceOf(id).Plan;
                Vector2 at = plan.flights.Length > 0 ? plan.flights[0].lower == id ? plan.flights[0].Foot - plan.flights[0].rise * 15f : plan.flights[0].Head + plan.flights[0].rise * 15f : game.Rooms.Get(id).InsideOf(plan.doors[0], 18f);
                yield return Stand(id, at);
                yield return Wait(.1f);
                at = Danny.Pos;
                bool written = game.Save(2);
                game.Stage(Widening.Point(1650, 600), 1260, "clear");
                yield return Wait(.2f);
                game.Load(SaveGame.Read(2));
                yield return Wait(.3f);
                bool stuck = Physics2D.OverlapCircle(Map.ToUnity(Danny.Pos), 7f * Map.Unit, PhysicsLayers.WorldMask) != null;
                Check($"saved in {id}, found there", written && Here == id && game.Rooms.Level == plan.level && (Danny.Pos - at).magnitude < 3f && !stuck, $"in {Here}, floor {game.Rooms.Level}, {(Danny.Pos - at).magnitude:0.0} px off");
            }
            // a save from before the house had floors: the flat was on the street, 314 px further west
            var flat = game.Rooms.PlaceOf("home").Plan;
            yield return Stand("home", flat.spots.First(s => s.id == "bed").pos);
            Vector2 bed = Danny.Pos;
            game.Save(2);
            string path = System.IO.Path.Combine(SaveGame.Folder, "");
            foreach (var file in System.IO.Directory.GetFiles(path, "*2*"))
            {
                var o = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(file));
                if (o["Floors"] == null) continue;
                o.Remove("Floors");
                o["X"] = (float)o["X"] - Storeys.HomeMoved;
                System.IO.File.WriteAllText(file, o.ToString());
            }
            game.Stage(Widening.Point(1650, 600), 1260, "clear");
            yield return Wait(.2f);
            game.Load(SaveGame.Read(2));
            yield return Wait(.3f);
            Check("a U005 save in the flat opens in the flat, upstairs now", Here == "home" && (Danny.Pos - bed).magnitude < 3f && game.Rooms.Level == 1, $"in {Here}, floor {game.Rooms.Level}, {(Danny.Pos - bed).magnitude:0.0} px off");
            // and he can sleep in his own bed, and wake in it
            Danny.Danny.Place(bed, 0);
            yield return Wait(.2f);
            yield return Press();
            yield return Through("sleep_evening");
            yield return Wait(1.6f);
            Check("he sleeps upstairs and wakes there", game.Rackets.Night == 2 && Here == "home", $"night {game.Rackets.Night}, in {Here}");
        }

        IEnumerator Residents()
        {
            foreach (var (hall, minute) in new[] { ("home_hall", 1200f), ("home_hall", 1290f), ("ledger_lobby", 1290f), ("bohemia", 1320f), ("home_hall", 2100f) })
            {
                var plan = game.Rooms.PlaceOf(hall).Plan;
                game.Stage(Room.Outside(plan, plan.doors.First(d => !d.inner), 14f), minute, "clear");
                yield return Wait(.4f);
                yield return Press();
                yield return Wait(.4f);
                int moved = 0, levels = 0, outside = 0, sudden = 0, walls = 0;
                string worst = "";
                var last = new Dictionary<Households.Tenant, (Vector2 at, float shown, int level)>();
                var walked = new Dictionary<Households.Tenant, float>();
                for (float t = 0; t < 30f; t += Time.deltaTime)
                {
                    yield return null;
                    foreach (var p in game.Households.All)
                    {
                        if (p.Building != plan.building || !p.Body.Active) continue;
                        if (last.TryGetValue(p, out var was))
                        {
                            float step = (p.Body.Pos - was.at).magnitude;
                            walked[p] = (walked.TryGetValue(p, out float w) ? w : 0) + step;
                            if (p.Level != was.level) levels++;
                            if (step > 24f) { sudden++; worst += $" {p.Data.id} went {step:0} px at once;"; }
                            if (p.Shown - was.shown > .5f) { sudden++; worst += $" {p.Data.id} appeared;"; }
                        }
                        if (!p.Hidden && game.Rooms.On(p.Building, p.Level, p.Body.Pos) == null && p.Shown > .5f && !InDoorway(hall, p.Level, p.Body.Pos)) { outside++; if (outside == 1) worst += $" {p.Data.id} is in no room at {p.Body.Pos - plan.building_rect.position} on {p.Level};"; }
                        if (p.Shown > .5f && p.Level == game.Rooms.Level && Physics2D.OverlapCircle(Map.ToUnity(p.Body.Pos), 2f * Map.Unit, PhysicsLayers.WorldMask) is { } c && p.Level == game.Rooms.Level) { walls++; if (walls == 1) worst += $" {p.Data.id} stands in {c.name} at {p.Body.Pos - plan.building_rect.position} on {p.Level};"; }
                        last[p] = (p.Body.Pos, p.Shown, p.Level);
                    }
                }
                moved = walked.Count(w => w.Value > 30f);
                var here = game.Households.All.Where(p => p.Building == plan.building).ToList();
                Check($"{plan.name} at {GameClock.TextOf(minute)}: the house lives", here.Count > 0 && moved > 0 && sudden == 0 && outside == 0 && walls == 0,
                    $"{here.Count} belong here, {here.Count(p => !p.Hidden)} about, {moved} walked, {levels} changes of floor;{worst}");
                yield return Shot($"residents_{hall}_{minute:0}");
            }
            // each has something to say, answers, and a word with the gun out
            string bad = "";
            int pages = 0;
            foreach (var id in Storeys.People.SelectMany(h => h.folk).Select(f => f.id).ToArray())
            {
                game.Talk.With(id, null);
                if (!game.Talk.Going) { bad += " " + id; continue; }
                foreach (int n in Enumerable.Range(0, game.Talk.Page.Choices.Count).ToArray())
                {
                    pages++;
                    Keys.Slot = n + 1;
                    game.Talk.Tick(Keys);
                    if (!game.Talk.Going) game.Talk.With(id, null);
                }
                game.Talk.End();
            }
            Check("every resident answers", bad == "", $"{pages} answers;{bad}");
            // a resident met on the landing can be spoken to with E
            game.Stage(Widening.Point(1650, 600), 1290, "clear");
            var flat = game.Rooms.PlaceOf("marlowe_second").Plan;
            yield return Stand("marlowe_second", flat.flights[0].upper == flat.id ? flat.flights[0].Head + flat.flights[0].rise * 18f : flat.flights[0].Foot - flat.flights[0].rise * 18f);
            yield return Wait(.5f);
            var one = game.Households.All.FirstOrDefault(p => p.Data.id == "kowalczyk");
            // she is met where she stops, from a side with room to stand
            for (float t = 0; t < 60f && one != null && !(one.Waiting && !one.Hidden && one.Level == game.Rooms.Level); t += Time.deltaTime) yield return null;
            if (one == null || !one.Waiting || one.Hidden) Check("she can be spoken to", false, "she never stopped on this floor");
            else
            {
                Vector2 near = one.Body.Pos;
                foreach (var side in new[] { Vector2.up, Vector2.down, Vector2.right, Vector2.left })
                    if (game.Rooms.On(one.Building, one.Level, one.Body.Pos + side * 26f) != null && Physics2D.OverlapCircle(Map.ToUnity(one.Body.Pos + side * 26f), Person.Radius * Map.Unit, PhysicsLayers.WorldMask) == null) { near = one.Body.Pos + side * 26f; break; }
                yield return Stand(game.Rooms.On(one.Building, one.Level, near).Data.id, near, MapMath.Angle(one.Body.Pos - near));
                yield return Wait(.4f);
                Check("she can be spoken to", game.PromptHere.Contains("neighbor"), game.PromptHere);
                yield return Press();
                yield return Wait(.3f);
                Check("and she answers", game.Talk.Going && game.Talk.Who == "kowalczyk", game.Talk.Going ? game.Talk.Page.Text : "nothing");
                yield return Shot("resident_talk");
                game.Talk.End();
            }
            // knocking, and the doors that lead nowhere yet
            foreach (var (room, what) in new[] { ("marlowe_second", "Knock"), ("marlowe_cellar", "iron door"), ("ledger_cellar", "iron door"), ("bohemia_cellar", "arch") })
            {
                var r = game.Rooms.PlaceOf(room).Plan;
                Vector2 at = r.links.Length > 0 ? r.links[0].pos - r.links[0].side * 18f : r.quiet.First(q => q.id != "").pos - r.quiet.First(q => q.id != "").side * 14f;
                yield return Stand(room, at);
                yield return Wait(.3f);
                Check($"{room}: {what}", game.PromptHere.Contains(what), game.PromptHere);
            }
        }

        IEnumerator FloorViews()
        {
            foreach (var hall in Houses)
                foreach (var p in FloorsOf(hall).ToArray())
                {
                    Vector2 at = p.flights.Length > 0 ? p.flights[0].lower == p.id ? p.flights[0].Foot - p.flights[0].rise * 24f : p.flights[0].Head + p.flights[0].rise * 24f : game.Rooms.Get(p.id).InsideOf(p.doors[0], 34f);
                    game.Stage(Widening.Point(1650, 600), p.level == 1 ? 2160 : 1290, "rain");
                    yield return Stand(p.id, at);
                    yield return Wait(1.4f);
                    yield return Shot("view_" + p.id);
                }
        }

        IEnumerator FloorSpeed()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            game.Stage(Widening.Point(2230, 600), 1260, "rain");
            yield return Timed("owl street, night, rain");
            foreach (var id in new[] { "home_hall", "marlowe_second", "ledger_lobby", "ledger_newsroom", "ledger_cellar", "bohemia", "bohemia_upstairs" })
            {
                var p = game.Rooms.PlaceOf(id).Plan;
                var f = p.flights[0];
                game.Stage(Widening.Point(1650, 600), 1260, "rain");
                yield return Stand(id, f.lower == id ? f.Foot - f.rise * 15f : f.Head + f.rise * 15f);
                yield return Timed(id);
            }
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved, process {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB");
        }

        IEnumerator Timed(string name)
        {
            yield return Wait(1.2f);
            var frames = new List<float>();
            for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { yield return null; frames.Add(Time.unscaledDeltaTime * 1000f); }
            frames.Sort();
            Note($"SPEED {name}: {1000f / frames.Average():0} fps, median {frames[frames.Count / 2]:0.00} ms, 99% under {frames[(int)(frames.Count * .99f)]:0.00} ms, {Screen.width}x{Screen.height}");
        }
    }
}
