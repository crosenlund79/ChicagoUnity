using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>The same for the whole city: its borders, quarters, rooms, map and saves (-smoke folder city | rooms | sights).</summary>
    public partial class Smoke
    {
        static readonly List<Obstacle> NoTraffic = new();

        City City => game.Streets.City;

        IEnumerator Sights()
        {
            yield return View("halloran_night", -3000, 560, 1260, "clear");
            yield return View("halloran_day", -3000, 560, 720, "clear");
            yield return Before("city_hall", 1200, "rain");
            yield return View("bijou", -1985, 500, 1260, "clear");
            yield return Before("dispatch_office", 1260, "fog");
            yield return View("yards_night", 1500, 3960, 1260, "rain");
            yield return View("yards_day", 1500, 3960, 720, "clear");
            yield return View("docks", 2900, 4300, 1260, "clear");
            yield return Before("golden_lantern", 1260, "rain");
            yield return Before("bohemia", 1320, "clear");
            yield return Before("market_hall", 720, "clear");
            yield return View("el_terminal", -2150, 3400, 1260, "clear");
            yield return Before("belvedere", 1260, "clear");
            yield return Before("paradise", 1260, "rain");
            yield return View("terrace_day", 1650, -2500, 720, "clear");
            yield return View("underpass", 3300, -1150, 1260, "clear");
            yield return View("corner", -1640, -380, 1260, "clear");
            game.Stage(Widening.Point(-3000, 560), 1260, "clear");
            yield return Wait(.5f);
            yield return MapShots();
        }

        IEnumerator Before(string room, float minute, string weather)
        {
            var plan = game.Rooms.PlaceOf(room).Plan;
            Vector2 at = Room.Outside(plan, plan.doors[0], 60f);
            yield return View(room + "_front", at.x, at.y, minute, weather);
        }

        IEnumerator MapShots()
        {
            game.OpenMap();
            yield return null;
            Check("the map stops the world", game.Mode == Game.Modes.Map && game.Sheet.Open && Time.timeScale == 0);
            yield return Shot("map_district");
            game.Sheet.Zoom(.3f, Vector2.zero);
            yield return Shot("map_close");
            game.Sheet.Zoom(20f, Vector2.zero);
            yield return Shot("map_city");
            game.CloseMap();
            Check("and lets it go on", game.Mode == Game.Modes.Playing && !game.Sheet.Open && Time.timeScale == 1f);
        }

        /// <summary>Every room: in by its door and out again, a look at the ones with a name, and everything there is to say in it.</summary>
        IEnumerator AllRooms()
        {
            game.Stage(Widening.Point(2230, 600), 1260, "clear");
            int entered = 0, shut = 0, spots = 0, pages = 0;
            string bad = "";
            foreach (var place in game.Rooms.Places.ToArray())
            {
                if (place.Upstairs) continue;
                var door = place.Plan.doors.FirstOrDefault(d => !d.inner);
                if (door == null) continue;
                Vector2 before = Room.Outside(place.Plan, door, 12f);
                Danny.Danny.Place(before, 0);
                game.View.Snap(before);
                yield return new WaitForFixedUpdate();
                Keys.Interact = true;
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                if (!place.Opens(1260))
                {
                    if (game.Rooms.Current == null) shut++;
                    else bad += $" {place.Plan.id} was shut and opened;";
                    continue;
                }
                if (game.Rooms.Current == null || game.Rooms.Current != place.Room) { bad += $" {place.Plan.id} not entered from {before} (at {Danny.Pos});"; continue; }
                entered++;
                if (place.Record == null)
                {
                    Danny.Danny.Place(Danny.Pos - door.side * 26f, 0);
                    yield return Wait(.7f);
                    yield return Shot("room_" + place.Plan.id);
                }
                Danny.Danny.Place(place.Room.InsideOf(door, 10f), 0);
                yield return new WaitForFixedUpdate();
                Keys.Interact = true;
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                if (game.Rooms.Current != null) bad += $" {place.Plan.id} not left;";
            }
            Check("every open door lets Danny in and out", bad == "", $"{entered} entered, {shut} shut;{bad}");

            bad = "";
            foreach (var place in game.Rooms.Places)
            {
                var room = game.Rooms.Get(place.Plan.id);
                if (room == null || !room.Built) { bad += $" {place.Plan.id} does not stand;"; continue; }
                foreach (var s in place.Plan.spots)
                {
                    spots++;
                    if (s.id.StartsWith("lights/") || s.id.StartsWith("bohemia_") || s.id.StartsWith("slot_") || s.id == Refit.RopedStairs || s.id is "poker" or "roulette" or "bed") continue;
                    game.Talk.With(s.id, room);
                    if (!game.Talk.Going) { bad += $" {s.id} says nothing;"; continue; }
                    foreach (int n in Enumerable.Range(0, game.Talk.Page.Choices.Count).ToArray())
                    {
                        pages++;
                        if (string.IsNullOrWhiteSpace(game.Talk.Page.Text)) bad += $" {s.id} has an empty page;";
                        Keys.Slot = n + 1;
                        game.Talk.Tick(Keys);
                        if (!game.Talk.Going) game.Talk.With(s.id, room);
                        if (!game.Talk.Going) break;
                    }
                    game.Talk.End();
                }
                foreach (var f in place.Plan.people) if (!room.Contains(f.pos)) bad += $" {f.id} stands outside {place.Plan.id};";
                foreach (var d in place.Plan.doors)
                    if (Physics2D.OverlapCircle(Map.ToUnity(room.InsideOf(d, 14f)), 8f * Map.Unit, PhysicsLayers.WorldMask) is { } c && place.Plan.level == 0 && place.Opens(1260)) bad += $" the door of {place.Plan.id} is blocked by {c.name} at {Map.FromUnity(c.transform.position)};";
            }
            Check("everybody has something to say", bad == "", $"{game.Rooms.Places.Count} rooms, {spots} spots, {pages} answers;{bad}");

            // up Madame Lavigne's stairs and down again
            game.Stage(Widening.Point(2230, 600), 1320, "clear");
            var house = game.Rooms.Get("bohemia");
            Danny.Danny.Place(house.Data.spots.First(s => s.id == "bohemia_up").pos, 0);
            yield return Wait(.6f);
            yield return Press();
            yield return Wait(.6f);
            Check("up the stairs", game.Rooms.Current?.Data.id == "bohemia_upstairs", $"in {game.Rooms.Current?.Data.id}");
            yield return Shot("room_bohemia_upstairs");
            Vector2 up = Danny.Pos;
            game.Save(2);
            game.Load(SaveGame.Read(2));
            yield return Wait(.3f);
            Check("saved upstairs, found upstairs", game.Rooms.Current?.Data.id == "bohemia_upstairs" && (Danny.Pos - up).magnitude < 3f, $"in {game.Rooms.Current?.Data.id} at {Danny.Pos}");
            Danny.Danny.Place(game.Rooms.Get("bohemia_upstairs").Data.spots.First(s => s.id == "bohemia_down").pos, 0);
            yield return Wait(.2f);
            yield return Press();
            yield return Wait(.6f);
            Check("and down", game.Rooms.Current?.Data.id == "bohemia", $"in {game.Rooms.Current?.Data.id}");
        }

        IEnumerator WholeCity()
        {
            // every way from one district into the next, on foot
            string shut = "";
            int ways = 0;
            foreach (var d in City.Districts)
                foreach (var e in d.exits)
                {
                    Vector2 mid = e.rect.center, c = d.play_area.center;
                    float left = Mathf.Abs(mid.x - d.play_area.xMin), right = Mathf.Abs(mid.x - d.play_area.xMax), top = Mathf.Abs(mid.y - d.play_area.yMin), low = Mathf.Abs(mid.y - d.play_area.yMax);
                    float least = Mathf.Min(left, right, top, low);
                    Vector2 way = least == left ? Vector2.left : least == right ? Vector2.right : least == top ? new Vector2(0, -1) : new Vector2(0, 1);
                    Vector2 edge = way.x != 0 ? new Vector2(way.x < 0 ? d.play_area.xMin : d.play_area.xMax, mid.y) : new Vector2(mid.x, way.y < 0 ? d.play_area.yMin : d.play_area.yMax);
                    game.Stage(edge - way * 90f, 1260, "clear");
                    game.Life.Flow.Clear();
                    yield return null;
                    Keys.Move = way;
                    Keys.Sprint = true;
                    yield return Wait(1.3f);
                    Keys.Move = Vector2.zero;
                    Keys.Sprint = false;
                    ways++;
                    if (City.At(Danny.Pos) == d) shut += $" {d.id} to {e.to} at {edge}, stuck at {Danny.Pos};";
                }
            Check("every border is open", shut == "", $"{ways} ways;{shut}");

            // by car through all five, in one go
            var seen = new HashSet<string>();
            var loops = City.All.drive_loops;
            int late = game.Streets.Late, made = game.Streets.Made;
            string stuck = "", people = "";
            for (int l = loops.Length - 5; l < loops.Length; l++)
            {
                var loop = loops[l];
                game.Stage(loop[0] + new Vector2(0, 200), 1260, "clear");
                var car = game.Parked.Find(c => c.Owner == "danny");
                car.Place(Vector2.Lerp(loop[0], loop[1], .1f), MapMath.Angle(loop[1] - loop[0]));
                Danny.Enter(car);
                var pilot = new TrafficDriver(loop, 0);
                Time.timeScale = 2f;
                float still = 0, length = 0;
                for (int i = 0; i < loop.Length; i++) length += (loop[(i + 1) % loop.Length] - loop[i]).magnitude;
                float travelled = 0;
                var moved = new HashSet<Motor>();
                for (float end = Time.time + 130f; Time.time < end && travelled < length;)
                {
                    pilot.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, NoTraffic, car, false, out float steer, out bool go, out bool stop);
                    Keys.Move = new Vector2(steer, go ? -1 : stop ? 1 : 0);
                    yield return null;
                    travelled += car.Speed * Time.deltaTime;
                    still = car.Speed < 5f ? still + Time.deltaTime : 0;
                    seen.Add(City.At(car.Pos).id);
                    foreach (var m in game.Life.Traffic) if (m.Car != null) moved.Add(m);
                    if (still > 6f)   // this pilot sees no traffic: a car he ran into is his own fault, anything else is the city's
                    {
                        bool bumped = game.Life.Cars().Any(o => (o.Pos - car.Pos).magnitude < 110f * TrafficDriver.Size);
                        if (bumped) people += $" bumped at {car.Pos};"; else stuck += $" loop {l} at {car.Pos};";
                        game.Life.Flow.Clear();
                        game.Life.Tow();
                        still = 0;
                        car.Place(car.Pos + MapMath.FromAngle(car.Heading) * 60f, car.Heading);
                        car.Repair();   // since U002.5 a blind pilot's rammings wreck the car, and a dead engine is not the city's fault
                    }
                }
                people += $" loop {l}: {travelled:0} of {length:0} px, {moved.Count} cars met;";
                Keys.Move = Vector2.zero;
                Time.timeScale = 1f;
                Danny.StepOut(car.Pos + new Vector2(0, 40), 0);
            }
            Check("one drive through all five districts", seen.Count == 5 && stuck == "", $"{string.Join(", ", seen)};{people}{stuck}");
            Check("the streets are there before the car", game.Streets.Late == late, $"{game.Streets.Made - made} cells built, {game.Streets.Late - late} late, dearest {game.Streets.WorstMs:0.00} ms");

            // people who live in one quarter are met in another
            game.Stage(Widening.Point(-1600, 560), 1260, "clear");
            var folk = game.Life.Crowd.Residents.People;
            var lanes = new int[folk.Count];
            for (int i = 0; i < lanes.Length; i++) lanes[i] = Quarter(folk.All[i].Pos);
            Time.timeScale = 6f;
            yield return Wait(40f);
            Time.timeScale = 1f;
            int crossed = 0;
            for (int i = 0; i < lanes.Length; i++) if (Quarter(folk.All[i].Pos) != lanes[i]) crossed++;
            Check("people walk from quarter to quarter", crossed > 3, $"{crossed} of {lanes.Length} in four minutes");
            foreach (var d in City.Districts)
            {
                Vector2 at = d.streets[0].rect.center;
                game.Stage(d.play_area.center, 1260, "clear");
                yield return null;
                Note($"     {d.name}: {folk.All.Count(c => City.At(c.Pos) == d && c.Doing is not (Doing.Indoors or Doing.Gone))} people about, {game.Life.Traffic.Count(m => City.At(m.Driver.Route[0]) == d)} cars at home");
            }

            yield return MapShots();
            yield return Crossing();
        }

        int Quarter(Vector2 p) => System.Array.IndexOf(City.Districts, City.At(p));

        /// <summary>What is done in one district is still done after a visit to another, and after a save.</summary>
        IEnumerator Crossing()
        {
            game.Stage(Widening.Point(2230, 600), 1300, "rain");
            game.Weather.Force("");
            var car = game.Parked.Find(c => c.Owner == "danny");
            car.Place(Widening.Point(1650, -2300), 1.2f);
            var novak = game.Rooms.Get("grocery").People["novak"];
            for (int i = 0; i < 12 && !novak.Down; i++) novak.HitByBullet(novak.Pos, Vector2.right);
            yield return Wait(4.6f);
            string lit = game.Rooms.Places.First(p => p.Record != null && p.Opens(1300)).Plan.id;
            game.Rooms.Switch(game.Rooms.Get(lit));
            game.Rackets.Money = 777;
            var lantern = game.Rooms.PlaceOf("golden_lantern").Plan;
            Danny.Danny.Place(Room.Outside(lantern, lantern.doors[0], 12f), 0);
            yield return Wait(1f);
            yield return Press();
            yield return Wait(.4f);
            Check("into the Golden Lantern", game.Rooms.Current?.Data.id == "golden_lantern");
            Vector2 at = Danny.Pos;
            float rain = game.Weather.Rain;
            bool gone = !game.Rooms.Get("grocery").People["novak"].Active;
            bool written = game.Save(3);
            game.ToTitle();
            yield return Wait(.5f);
            game.Load(SaveGame.Read(3));
            yield return Wait(.3f);
            var s = SaveGame.Read(3);
            Check("saved and loaded in another district", written && s.District == "market" && game.Rooms.Current?.Data.id == "golden_lantern" && (Danny.Pos - at).magnitude < 3f && game.Rackets.Money == 777, $"{s.District}, {Danny.Pos}");
            Check("the car is where it was left", (game.Parked.Find(c => c.Owner == "danny").Pos - Widening.Point(1650, -2300)).magnitude < 30f, $"{game.Parked.Find(c => c.Owner == "danny").Pos}");
            Check("the weather is the same", Mathf.Abs(game.Weather.Rain - rain) < .05f, $"{rain:0.00} and {game.Weather.Rain:0.00}");
            Check("who fell is still gone, across town", gone && !game.Rooms.Get("grocery").People["novak"].Active);
            Check("and the lights are still off", game.Rooms.Get(lit).Dark, lit);

            // a save the U001.5 build wrote, when there is one beside the run's folder
            string old = Path.Combine(folder, "..", "u0015-save.json");
            if (!File.Exists(old)) yield break;
            File.Copy(old, Path.Combine(SaveGame.Folder, "slot1.json"), true);
            var was = SaveGame.Read(1);
            if (was != null) game.Load(was);
            yield return Wait(.5f);
            Check("a save from U001.5 still loads", was != null && was.District == null && game.Rooms.Current == null && (Danny.Pos - new Vector2(was.X, was.Y)).magnitude < 3f && game.Rackets.Money == was.Rackets.Money
                && was.Cars.Select((c, i) => (game.Parked[i].Pos - new Vector2(c.X, c.Y)).magnitude).All(d => d < 30f), $"{was?.Title} at {Danny.Pos}, {was?.Cars.Count} cars of {game.Parked.Count}");
        }
    }
}
