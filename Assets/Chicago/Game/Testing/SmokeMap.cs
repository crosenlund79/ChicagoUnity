using System.Collections;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Chicago
{
    /// <summary>U005 (-smoke folder u005map): the printed map under a real mouse and keyboard, and the way to a place picked on it, on foot and by car.</summary>
    public partial class Smoke
    {
        IEnumerator MapAndWay()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            game.Stage(Widening.Point(2291, 470), 1260, "clear");
            game.Scripted = false;
            var map = game.Sheet;
            var guide = game.Guide;
            guide.Clear();
            yield return Wait(.6f);
            yield return Type(.1f, Key.M);
            Check("M opens the map", map.Open && Time.timeScale == 0);
            yield return Shot("map_open");
            var (near, inside) = map.Crowding();
            Check("no badge lies on another, none under the frame", near >= 36f && inside, $"nearest {near:0.0} ui px of {CityMap.PlaceSize}, all inside: {inside}");

            // wheel
            Vector2 middle = new(Screen.width * .36f, Screen.height * .5f);
            float was = map.Scale;
            yield return Wheel(middle, 120f);
            Check("the wheel comes closer", map.Scale < was, $"{was:0.00} to {map.Scale:0.00}");
            was = map.Scale;
            yield return Wheel(middle, -120f);
            Check("and farther", map.Scale > was, $"{was:0.00} to {map.Scale:0.00}");

            // drag: the sheet goes with the hand, and no place is picked by it
            Vector2 c = map.Centre;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle }.WithButton(MouseButton.Left));
            yield return Wait(.1f);
            for (int i = 1; i <= 8; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = middle + new Vector2(20f * i, 10f * i) }.WithButton(MouseButton.Left));
                yield return null;
            }
            yield return Wait(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle + new Vector2(160f, 80f) });
            yield return Wait(.2f);
            float ui = Screen.height / 720f;
            Vector2 moved = map.Centre - c, meant = new Vector2(-160f, 80f) / ui * map.Scale;
            Check("a drag moves the sheet with the hand", (moved - meant).magnitude < 12f * map.Scale, $"moved {moved}, the hand {meant}");
            Check("a drag picks nothing", guide.Chosen == null);

            // the whole city, with every badge
            yield return Type(.1f, Key.C);
            Check("C shows the whole city", Mathf.Approximately(map.Scale, map.Farthest));
            yield return Shot("map_city");
            (near, inside) = map.Crowding();
            Check("the whole city's badges stand clear of one another", near >= 36f && inside, $"{map.Badges} badges, nearest {near:0.0} ui px, all inside: {inside}");
            for (int i = 0; i < 40; i++) map.Zoom(1.2f, new Vector2(400, 300));
            Check("no farther than the sheet", Mathf.Approximately(map.Scale, map.Farthest));
            map.Pan(new Vector2(90000, 90000));
            Vector2 kept = map.Centre;
            Check("nor off its edge", game.Streets.Data.bounds.Contains(kept), $"{kept}");

            // a click on a badge, far away in another district
            var at = map.OnScreen("belvedere");
            Check("the Belvedere is on the sheet", at != null);
            if (at != null) yield return Click(at.Value);
            Check("a click on a badge picks it", guide.Chosen?.Id == "belvedere" && guide.Way.Count > 1, $"{guide.Chosen?.Id}, {guide.Way.Count} corners, {Guide.Words(guide.Distance)}");
            yield return Shot("map_picked");
            yield return Type(.1f, Key.R);
            Check("R comes back to Danny", (map.Centre - Danny.Pos).magnitude < 1500f, $"{(map.Centre - Danny.Pos).magnitude:0} px off");
            yield return Shot("map_you");
            for (int i = 0; i < 12; i++) map.Zoom(1 / 1.2f, Vector2.zero);
            yield return Wait(.2f);
            yield return Shot("map_close");
            yield return Type(.1f, Key.M);
            yield return Wait(.5f);
            Check("shut, the place stays picked", !map.Open && guide.Chosen?.Id == "belvedere");
            yield return Shot("way_foot");
            float far = guide.Distance;
            game.Scripted = true;
            yield return Go(Vector2.right, 2f, true);
            Check("the distance follows his feet", Mathf.Abs(guide.Distance - far) > 30f, $"{far:0} to {guide.Distance:0}");

            // kept in a save
            game.Save(2);
            guide.Clear();
            game.Load(SaveGame.Read(2));
            yield return Wait(.4f);
            Check("a save keeps where he is going", guide.Chosen?.Id == "belvedere");

            // by car through the streets: the car is put down along the way, corner by corner, and the way must shorten to the door
            var car = game.Parked.Find(x => x.Owner == "danny");
            Danny.Enter(car);
            yield return Wait(.5f);
            yield return Shot("way_car");
            string said = "";
            guide.Arrived += t => said = t.Name;
            float last = float.MaxValue;
            bool shorter = true;
            int hops = 0;
            string seen = "";
            while (guide.Chosen != null && hops++ < 120)
            {
                Vector2 d = guide.Way[0] - car.Pos;   // U010.5: the arrow points at the place itself; the way is what is on the map
                car.Place(car.Pos + Vector2.ClampMagnitude(d, 400f), MapMath.Angle(d));
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                if (guide.Chosen == null) break;
                if (guide.Distance > last + 60f) { shorter = false; seen += $" {last:0}>{guide.Distance:0}"; }
                last = guide.Distance;
                if (!seen.Contains(game.Streets.City.At(car.Pos).id)) seen += " " + game.Streets.City.At(car.Pos).id;
            }
            Check("the way leads to the door, through the districts, and ends there", said == "The Belvedere" && shorter, $"{hops} hops,{seen}, '{said}'");
            yield return Wait(.3f);
            yield return Shot("way_arrived");

            // a spot of his own, and letting go
            game.Stage(Widening.Point(-3000, 560), 1260, "clear");
            Check("a new night goes nowhere", guide.Chosen == null);
            game.Scripted = false;
            yield return Type(.1f, Key.M);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle + new Vector2(150, 90) });
            yield return Wait(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle + new Vector2(150, 90) }.WithButton(MouseButton.Right));
            yield return Wait(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle + new Vector2(150, 90) });
            yield return Wait(.2f);
            Check("a right click marks a spot on a street", guide.Chosen?.Id == "spot", guide.Chosen?.Name);
            yield return Shot("map_spot");
            yield return Type(.1f, Key.X);
            Check("X lets it go", guide.Chosen == null);
            var line = GameObject.Find("golden_lantern");
            Check("the index has the Golden Lantern", line != null);
            if (line != null) { var r = (RectTransform)line.transform; yield return Click(r.TransformPoint(r.rect.center)); }
            Check("a line of the index picks it", guide.Chosen?.Id == "golden_lantern");
            yield return Shot("map_market");
            yield return Type(.1f, Key.Escape);
            Check("Esc shuts the map", !map.Open && game.Mode == Game.Modes.Playing);

            // what moving the sheet costs
            game.OpenMap();
            yield return null;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 200; i++) map.Pan(new Vector2(i % 2 == 0 ? 8 : -8, 0));
            float pan = (float)clock.Elapsed.TotalMilliseconds / 200f;
            clock.Restart();
            for (int i = 0; i < 60; i++) map.Zoom(i % 2 == 0 ? 1.2f : 1 / 1.2f, Vector2.zero);
            Note($"     moving the sheet {pan:0.000} ms, zooming {clock.Elapsed.TotalMilliseconds / 60f:0.000} ms, {map.Badges} badges, at {Screen.width}x{Screen.height}");
            game.CloseMap();
            game.Scripted = true;
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
        }

        IEnumerator Wheel(Vector2 at, float by)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return Wait(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at, scroll = new Vector2(0, by) });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return Wait(.15f);
        }
    }
}
