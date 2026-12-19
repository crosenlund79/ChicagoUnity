using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U002.5: the car damage, Danny shooting from the wheel, and the crews, played by the game's own controls:
    /// -smoke folder damage, -smoke folder driveby.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator Damage()
        {
            var car = game.Parked.Find(c => c.Owner == "danny");
            game.Stage(car.Pos + new Vector2(0, 60), 1290, "clear");
            game.View.Snap(car.Pos);
            yield return Wait(1.5f);
            yield return Shot("damage_0_intact");
            // the original's stages, one zone after another: dented, wrecked, totalled
            car.Damage.Blow(CarDamage.Front, 300f);
            car.Damage.Blow(CarDamage.Left, 260f);
            yield return Wait(1.2f);
            Note($"after two blows: {Describe(car)}");
            yield return Shot("damage_1_damaged");
            car.Damage.Blow(CarDamage.Front, 700f);
            car.Damage.Blow(CarDamage.Right, 600f);
            yield return Wait(1.5f);
            Note($"after four: {Describe(car)}");
            yield return Shot("damage_2_wrecked");
            car.Damage.Blow(CarDamage.Rear, 900f);
            car.Damage.Blow(CarDamage.Front, 900f);
            car.Damage.Blow(CarDamage.Left, 900f);
            yield return Wait(2.5f);
            Note($"totalled: {Describe(car)}");
            Check("a car is wrecked stage by stage and dies", car.Damage.Stage == CarDamage.Totalled && car.Damage.EngineDead);
            yield return Shot("damage_3_totalled");

            // a crash: Danny drives the Owl customer's car into a wall
            var other = game.Parked.Find(c => c.Owner == "a Copper Owl customer");
            game.Stage(other.Pos + new Vector2(0, 40), 1290, "clear");
            yield return Wait(.3f);
            Danny.Enter(other);
            game.Life.Flow.Clear();
            other.Place(Widening.Point(2230, 439) + new Vector2(0, 300), -Mathf.PI * .5f);
            Keys.Move = new Vector2(0, -1);
            yield return Wait(2.2f);
            Keys.Move = Vector2.zero;
            yield return Wait(.6f);
            Check("a crash dents the front", other.Damage.Level[CarDamage.Front] >= 1, Describe(other));
            yield return Shot("damage_crash");
            Danny.StepOut(other.Pos + new Vector2(0, 90), 0);

            // rounds into a parked car
            var target = game.Parked.Where(c => c.Owner != "danny" && c != other).OrderBy(c => (c.Pos - car.Pos).magnitude).First();
            game.Stage(target.Pos + MapMath.Rotate(new Vector2(0, 150), target.Heading), 1290, "clear");
            yield return Wait(.4f);
            Keys.Slot = 1;
            yield return Wait(.4f);
            for (int i = 0; i < 6; i++) { Look(target.Pos); Keys.FirePressed = true; yield return Wait(.32f); }
            Check("bullets damage cars", target.Damage.Total > 0, Describe(target));
            Keys.Slot = 0;
            yield return Wait(.2f);

            // damage keeps in the save
            car.Damage.Blow(CarDamage.Front, 300f);
            float[] kept = car.Damage.Save();
            game.Save(1);
            var s = SaveGame.Read(1);
            Check("damage is saved", s?.Cars.Any(c => c.Damage != null && Mathf.Approximately(c.Damage[0], kept[0])) == true);
            game.Load(s);
            yield return Wait(.5f);
            var again = game.Parked.Find(c => c.Owner == "danny");
            Check("and loaded", Mathf.Approximately(again.Damage.Amount[0], kept[0]) && again.Damage.Stage >= CarDamage.Wrecked, Describe(again));

            // a save from U002 (no layout in it): Danny at the Owl's door on the narrow streets, put on the wide ones
            game.Save(2);
            string file = System.IO.Path.Combine(SaveGame.Folder, "slot2.json");
            var json = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(file));
            json.Remove("Layout");
            json["X"] = 2230f;
            json["Y"] = 470f;
            System.IO.File.WriteAllText(file, json.ToString());
            var old = SaveGame.Read(2);
            Vector2 moved = Widening.Point(2230, 470);
            Check("a U002 save is moved onto the wide streets", old != null && Mathf.Abs(old.X - moved.x) < 1f && Mathf.Abs(old.Y - moved.y) < 1f, old == null ? "unreadable" : $"{old.X:0},{old.Y:0} (expected {moved.x:0},{moved.y:0})");
        }

        static string Describe(Car c) =>
            $"{CarDamage.StageNames[c.Damage.Stage]}, levels {string.Join("/", c.Damage.Level)}, total {c.Damage.Total:0.00}, engine {(c.Damage.EngineDead ? "dead" : "running")}";

        IEnumerator DriveBy()
        {
            // Danny at the wheel, the .45 out of the window at a passer-by on Marlowe
            var car = game.Parked.Find(c => c.Owner == "danny");
            game.Stage(car.Pos + new Vector2(0, 40), 1290, "clear");
            yield return Wait(.3f);
            Danny.Enter(car);
            car.Place(Widening.Point(1750, 645), 0);
            Keys.Slot = 1;
            Keys.Move = new Vector2(0, -1);
            yield return Wait(1.2f);
            Keys.Move = Vector2.zero;
            var gun = Danny.Danny.Gun;
            Check("the gun comes out in the car", gun.IsDrawn);
            int before = gun.Ammo, recorded = game.Incidents.Log.Count;
            // ahead: no line through the windscreen
            Look(car.Pos + MapMath.FromAngle(car.Heading) * 300f);
            yield return Wait(.1f);
            Keys.FirePressed = true;
            yield return Wait(.3f);
            Check("no shot through the windscreen", gun.Ammo == before && Danny.AimBlocked);
            // to the side, out of the driver's window
            Vector2 side = car.Pos + MapMath.Rotate(new Vector2(40, -240), car.Heading);
            for (int i = 0; i < 4; i++)
            {
                Look(side);
                Keys.FirePressed = true;
                yield return null;
                yield return null;
                if (i == 1) yield return Shot("driveby_player");
                yield return Wait(.33f);
            }
            Check("Danny shoots from the wheel", gun.Ammo < before, $"{before - gun.Ammo} rounds, sway {Danny.Sway:0.0} degrees");
            Check("the record has it", game.Incidents.Log.Count > recorded && game.Incidents.Log[^1].Vehicle != null, game.Incidents.Log.LastOrDefault()?.ToString());
            Keys.Slot = 1;
            yield return Wait(.2f);
            Danny.StepOut(car.Pos + new Vector2(0, -90), 0);

            // a crew comes for Danny, standing outside the Owl
            game.Stage(Widening.Point(2120, 455), 1290, "clear");
            yield return Wait(.5f);
            DevPanel.Scenario(game, 1);
            var crew = game.Crews.Crews.LastOrDefault();
            Check("a crew is sent", crew != null);
            if (crew == null) yield break;
            float t = 0;
            bool fired = false, pictured = false, passed = false, downed = false;
            int shots = 0, fleeing = 0;
            game.Crews.Did += Heard;
            void Heard(DriveBys.Crew c, string what) { if (what.StartsWith("opens fire")) fired = true; }
            while (t < 75f && game.Crews.Crews.Contains(crew))
            {
                t += Time.deltaTime;
                if (crew.State == DriveBys.States.Passing && crew.Gunner.Gun.Ammo < 7) shots = 7 - crew.Gunner.Gun.Ammo;
                if (fired && !pictured && (crew.Car.Pos - Danny.Pos).magnitude < 420f) { pictured = true; yield return Shot("driveby_crew"); }
                passed |= crew.Passes > 0;
                downed |= Danny.Danny.Down;   // he may be on his feet again by the end of it
                fleeing = Mathf.Max(fleeing, game.Life.Everyone().Count(p => p.Body.Active && p.Brain.State == PedestrianBrain.States.Flee));
                yield return null;
            }
            game.Crews.Did -= Heard;
            Check("the crew finds Danny and opens fire", fired, $"{t:0} s, state {crew.State}, passes {crew.Passes}, Danny hurt {Danny.Danny.Condition.Total}, down {Danny.Danny.Down}");
            Check("and passes (or Danny is down), and gets away", (passed || downed) && crew.State is DriveBys.States.Escaping or DriveBys.States.Gone or DriveBys.States.OnFoot or DriveBys.States.Leaving or DriveBys.States.Hunting,
                $"state {crew.State}, passed {passed}, downed {downed}");
            Check("people run from the shooting", fleeing > 0, $"{fleeing} at most");
            foreach (var i in game.Incidents.Log) Note("incident " + i);

            // two crews at once, one after a car in the traffic: what it costs
            game.Stage(Widening.Point(1650, 600), 1260, "clear");
            Stress.Cars = 50;
            game.Life.Reset(1260, 0);
            yield return Wait(2f);
            DevPanel.Scenario(game, 3);
            float from = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            yield return Wait(20f);
            Note($"two crews and 50 cars: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - from):0} fps, crews {string.Join(", ", game.Crews.Crews.Select(c => c.Name + " " + c.State))}, wrecks {game.Life.Wrecks.Count}");
            yield return Shot("driveby_two_crews");
            Stress.Clear();
        }
    }
}
