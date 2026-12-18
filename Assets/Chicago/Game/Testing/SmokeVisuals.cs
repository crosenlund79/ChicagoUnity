using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008.5: the new look checked as it is drawn: every figure and every sheet in pixel art and no painted figure left on
    /// the screen; the furniture and props; every vehicle's details, turning, at every car size with its body unchanged;
    /// the framing; the player's zoom; the look ahead (and a shot while it is held); the keys changed, clashing, kept and
    /// put back; pictures of it all for the release. -smoke &lt;folder&gt; u0085
    /// </summary>
    public partial class Smoke
    {
        IEnumerator VisualOverhaul()
        {
            Check("V: the new look is on", Visuals.Pixel);
            yield return VFigures();
            VProps();
            yield return VCars();
            yield return VCamera();
            yield return VLookAhead();
            yield return VBindings();
            yield return VPictures();
            Time.timeScale = 1;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 11 * 60, "clear");
            yield return Timed("Marlowe Avenue by day (U008.5)");
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "rain");
            yield return Timed("Marlowe Avenue at night, rain (U008.5)");
            var bohemia = game.Rooms.Get("bohemia");
            game.Stage(bohemia.InsideOf(bohemia.Data.doors[0], 24f), 1380, "clear");
            yield return Timed("the Hotel Bohemia's lobby at night (U008.5)");
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB allocated, {Art.Loaded} pictures loaded");
        }

        // ------------------------------------------------------------------ people

        IEnumerator VFigures()
        {
            var all = Appearances.All().ToList();
            var noMain = all.Where(a => !Art.HasFigure(a)).ToList();
            var noDown = all.Where(a => !Art.HasFigure(a, "down")).ToList();
            Check("V: every figure in the game has a pixel sheet and a lying-down one", noMain.Count == 0 && noDown.Count == 0, $"{all.Count} figures; without: {string.Join(", ", noMain)}; without down: {string.Join(", ", noDown)}");
            Check("V: Danny aims and holds the Thompson in pixel art; the police aim", Art.HasFigure("mercer", "aim") && Art.HasFigure("mercer", "tommy") && Art.HasFigure("cop", "aim"));
            Check("V: the Bird has her own pixel figure", Appearances.Pick("characters/singer", "bird", 1) == "bird" && Art.HasFigure("bird"), Appearances.Pick("characters/singer", "bird", 1));
            // out on the street, in the Copper Owl and the Bohemia, at night: everything drawn as a figure is pixel art
            var painted = new HashSet<string>();
            int seen = 0;
            foreach (var (at, minute) in new[] { (Widening.Point(WorksAt.x, WorksAt.y), 11 * 60f), (game.Rooms.Get("copper_owl").InsideOf(game.Rooms.Get("copper_owl").Data.doors[0], 24f), 1380f), (game.Rooms.Get("bohemia").InsideOf(game.Rooms.Get("bohemia").Data.doors[0], 24f), 1380f) })
            {
                game.Stage(at, minute, "clear");
                yield return Wait(1.4f);
                foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
                {
                    if (!r.enabled || r.sprite == null || r.name is not ("Figure" or "Trunk")) continue;
                    seen++;
                    if (!Art.IsPixelTexture(r.sprite.texture) || r.sharedMaterial != Art.SpriteMaterial(r.sprite)) painted.Add(r.transform.parent?.name + ": " + r.sprite.texture.name);
                }
            }
            Check("V: no painted figure on the screen (street, Copper Owl, Bohemia)", seen > 10 && painted.Count == 0, $"{seen} drawn; painted: {string.Join("; ", painted.Take(8))}");
        }

        void VProps()
        {
            var used = new HashSet<string>();
            foreach (var r in game.Rooms.All) foreach (var f in r.Data.furniture) used.Add(f.kind);
            foreach (var p in game.Scenery.Data.props) used.Add(p.kind);
            var pixel = used.Where(Art.IsPixel).ToList();
            var rooms = new[] { "home", "bohemia", "copper_owl", "ledger_newsroom", "grocery", "hardware", "freight_shed", "subway_marlowe", "pawnshop", Cemetery.ChapelId };
            var cover = rooms.Select(id => game.Rooms.Get(id)?.Data).Where(d => d != null)
                .Select(d => (d.id, n: d.furniture.Count(f => Art.IsPixel(f.kind)), of: d.furniture.Count())).ToList();
            Note($"INFO V: pixel furniture and props: {pixel.Count} of {used.Count} kinds in use; by room: {string.Join(", ", cover.Select(c => $"{c.id} {c.n}/{c.of}"))}");
            Check("V: furniture in pixel art in every kind of place (homes, Bohemia, Copper Owl, newspaper, shops, warehouses, subway, chapel)", cover.Count >= 8 && cover.All(c => c.n > 0), string.Join(", ", cover.Where(c => c.n == 0).Select(c => c.id)));
            Check("V: a pixel piece stands for the same thing: drawn a little larger than it, never smaller", pixel.All(k => { var d = Art.Drawn(k, Art.Size(k)); return d.x >= Art.Size(k).x * .9f && d.x <= Art.Size(k).x * 1.6f + 6f && d.y >= Art.Size(k).y * .9f && d.y <= Art.Size(k).y * 1.6f + 6f; }),
                string.Join(", ", pixel.Where(k => { var d = Art.Drawn(k, Art.Size(k)); return d.x < Art.Size(k).x * .9f || d.y < Art.Size(k).y * .9f || d.x > Art.Size(k).x * 1.6f + 6f || d.y > Art.Size(k).y * 1.6f + 6f; }).Take(8)));
        }

        // ------------------------------------------------------------------ cars

        IEnumerator VCars()
        {
            var types = game.Vehicles;
            var missing = new List<string>();
            foreach (var t in types.Values) foreach (var p in t.paints) if (CarDetails.For(t, p) == null) missing.Add(p);
            Check("V: every vehicle and paint has its pixel details", missing.Count == 0, string.Join(", ", missing));
            // the whole fleet in rows on Marlowe Avenue, early in the morning, Danny just below them
            Vector2 o = Widening.Point(WorksAt.x, WorksAt.y);
            game.Stage(o + new Vector2(0, 40f), 7 * 60, "clear");
            yield return Wait(1f);
            var fleet = new List<Car>();
            float x = -640f;
            int row = 0;
            foreach (var t in types.Values.OrderBy(t => t.size.x))
                for (int p = 0; p < t.paints.Length; p++)
                {
                    float step = t.size.x + 30f;
                    if (x + step > 660f) { x = -640f; row++; }
                    fleet.Add(game.Strand(o + new Vector2(x + step * .5f, -280f + row * 92f), 0, t.id, new float[4], "the smoke run's line-up", p));
                    x += step;
                }
            yield return Wait(.5f);
            var bodies = fleet.Select(c => c.Root.GetComponent<Collider2D>().bounds.size).ToList();
            var sizes = new List<string>();
            foreach (int s in Visuals.CarSizes)
            {
                Visuals.CarSize = s;
                yield return Wait(.5f);
                bool drawn = fleet.All(c => Mathf.Abs(c.DrawnScale - s / 150f) < .001f && c.DetailFrame >= 0);
                bool same = fleet.Select(c => c.Root.GetComponent<Collider2D>().bounds.size).Zip(bodies, (a, b) => (a - b).sqrMagnitude < 1e-6f).All(k => k);
                sizes.Add($"{s}: drawn {drawn}, body unchanged {same}");
                Check($"V: cars at {s} %: drawn {s / 150f:0.00} of the game's size with their details, their bodies in the world unchanged", drawn && same);
                if (s is 130 or 150 or 180) yield return Shot($"u0085_fleet_{s}");
            }
            Visuals.CarSize = game.Options.CarSize;
            // turning: the details keep to the nearest of 32 directions, turned by the rest, never more than half a step and a bit away
            var car = fleet[0];
            Vector2 at = car.Pos;
            float step32 = Mathf.PI * 2f / CarDetails.Dirs, worst = 0;
            int changes = 0, last = -1;
            for (int k = 0; k <= 128; k++)
            {
                float h = k * Mathf.PI * 2f / 128f;
                car.Place(at, h);
                yield return null;
                yield return null;
                int f = car.DetailFrame;
                if (f != last) changes++;
                last = f;
                worst = Mathf.Max(worst, Mathf.Abs(Mathf.DeltaAngle(h * Mathf.Rad2Deg, f * step32 * Mathf.Rad2Deg)));
            }
            Check("V: a car turning round shows each of its 32 directions in turn, the rest turned smoothly", changes >= 32 && worst <= step32 * Mathf.Rad2Deg * .56f, $"{changes} changes, at most {worst:0.0}° off a frame");
            car.Place(at, .35f);
            game.Stage(at + new Vector2(0, 70f), 7 * 60, "clear");
            yield return Closer(1.6f);
            yield return Shot("u0085_turning");
            yield return Closer(1f);
            game.Life.Tow();
            yield return Wait(.3f);
        }

        // ------------------------------------------------------------------ the camera

        IEnumerator VCamera()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 11 * 60, "clear");
            yield return Wait(1.2f);
            var v = game.View;
            Check("V: on foot the view is the lab's zoom 0.9: 800 map pixels high", Mathf.Abs(v.View.height - 800f / v.Bias) < 4f && Mathf.Abs(v.Bias - 1f) < .001f, $"{v.View.height:0} high at zoom {v.Zoom:0.000}, player's zoom {v.Bias:0.00}");
            float before = v.Zoom;
            Keys.Zoom = 2;
            yield return Wait(2.5f);
            float nearer = v.Zoom;
            Keys.Zoom = -4;
            yield return Wait(2.5f);
            float further = v.Zoom;
            Keys.Zoom = 2;
            yield return Wait(2.5f);
            Check("V: the player's zoom: two notches in, four out, two in again", nearer > before * 1.15f && further < before * .87f && Mathf.Abs(v.Zoom - before) < .02f, $"{before:0.000} -> {nearer:0.000} -> {further:0.000} -> {v.Zoom:0.000}");
            game.Options.Zoom = 1f;
            game.Options.Save();
        }

        IEnumerator VLookAhead()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 11 * 60, "clear");
            yield return Wait(1.2f);
            var v = game.View;
            Vector2 rest = v.Eye;
            Keys.Mouse = new Vector2(Screen.width * .97f, Screen.height * .5f);
            yield return Shot("u0085_lookahead_before");
            Keys.LookAhead = true;
            yield return Wait(1.8f);
            Vector2 leaned = v.Eye - rest;
            yield return Shot("u0085_lookahead_held");
            // a shot while it is held: the gun goes where the mouse is, as ever
            int ammo = game.Player.Danny.Gun.Ammo;
            Keys.Slot = 1;
            yield return Wait(.6f);
            Keys.FirePressed = true;
            Keys.Fire = true;
            yield return Wait(.4f);
            Keys.Fire = false;
            bool shot = game.Player.Danny.Gun.IsDrawn && game.Player.Danny.Gun.Ammo < ammo;
            Keys.Slot = 0;
            yield return Wait(.3f);
            Keys.LookAhead = false;
            yield return Wait(2.4f);
            Vector2 back = v.Eye - rest;
            Check("V: look ahead: held, the view leans toward the mouse; let go, it comes back to Danny", leaned.x > 180f && Mathf.Abs(leaned.y) < 40f && back.magnitude < 25f, $"leaned {leaned}, back to within {back.magnitude:0} px");
            Check("V: shooting while looking ahead", shot, $"ammo {ammo} -> {game.Player.Danny.Gun.Ammo}");
            // a little to the side does nothing (the dead zone)
            Keys.Mouse = new Vector2(Screen.width * .5f + Screen.height * .05f, Screen.height * .5f);
            Keys.LookAhead = true;
            yield return Wait(1.2f);
            Vector2 small = v.Eye - rest;
            Keys.LookAhead = false;
            yield return Wait(1.5f);
            Check("V: look ahead: the middle of the screen is a dead zone", small.magnitude < 12f, $"{small}");
        }

        // ------------------------------------------------------------------ the keys

        IEnumerator VBindings()
        {
            string kept = PlayerPrefs.GetString("bindings", null);
            Bindings.Reset();
            Bindings.Set(Act.LookAhead, 0, "LeftCtrl");
            string note = Bindings.Set(Act.Reload, 0, "E");
            bool swapped = Bindings.Get(Act.Reload, 0) == "E" && Bindings.Get(Act.Interact, 0) == "R";
            Bindings.Set(Act.Handbrake, 0, "LeftShift");
            bool shared = Bindings.Get(Act.Handbrake, 0) == "LeftShift" && Bindings.Get(Act.Sprint, 0) == "LeftShift";
            Bindings.Reread();
            bool keptOver = Bindings.Get(Act.LookAhead, 0) == "LeftCtrl" && Bindings.Get(Act.Reload, 0) == "E";
            Check("V: keys: Ctrl for the look ahead; E taken for Reload swaps Interact onto R; Shift both runs and handbrakes; all kept over a restart", swapped && shared && keptOver, note);
            game.OpenPause();
            yield return Wait(.3f);
            game.Menu.ShowControls();
            yield return Wait(.4f);
            yield return Shot("u0085_controls");
            game.Menu.ListenFor(Act.LookAhead, 1);
            yield return Wait(.4f);
            Check("V: choosing a key: the game waits for it, nothing else takes it", game.Menu.Listening && game.Mode == Game.Modes.Paused);
            yield return Shot("u0085_controls_listening");
            game.Menu.StopListening();
            Bindings.Reset();
            Check("V: keys reset to their defaults", Bindings.All.All(i => Bindings.Get(i.Act, 0) == i.Defaults[0] && Bindings.Get(i.Act, 1) == i.Defaults[1]));
            if (kept == null) PlayerPrefs.DeleteKey("bindings"); else PlayerPrefs.SetString("bindings", kept);
            PlayerPrefs.Save();
            Bindings.Reread();
            game.Resume();
            yield return Wait(.5f);
        }

        // ------------------------------------------------------------------ for the release

        IEnumerator VPictures()
        {
            yield return View("u0085_street_day", WorksAt.x, WorksAt.y, 11 * 60, "clear");
            yield return View("u0085_street_night", WorksAt.x, WorksAt.y, 1290, "rain");
            foreach (var id in new[] { "bohemia", "copper_owl", "ledger_newsroom", "home", "grocery", "freight_shed", Cemetery.ChapelId })
            {
                var room = game.Rooms.Get(id);
                if (room == null) { Note($"INFO V: no room {id}"); continue; }
                float minute = id == Cemetery.ChapelId ? 11 * 60 : 1380;
                if (room.Data.doors.Length > 0) game.Stage(room.InsideOf(room.Data.doors[0], 24f), minute, "clear");
                else
                {
                    // a floor up or down: at the head of the flight that comes to it
                    var flight = game.Rooms.All.SelectMany(r => r.Data.flights).FirstOrDefault(f => f.upper == id || f.lower == id);
                    Vector2 at = flight == null ? room.Data.room.center : flight.upper == id ? flight.Head + flight.rise * 20f : flight.Foot - flight.rise * 20f;
                    game.Stage(at, minute, "clear");
                    yield return Stand(id, at);
                }
                yield return Wait(1.6f);
                yield return Shot("u0085_room_" + id.Replace('/', '_'));
            }
            // Danny with the .45 out, and somebody down
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(1f);
            Keys.Slot = 1;
            Look(Danny.Pos + new Vector2(120f, -60f));
            yield return Wait(.8f);
            var who = game.Life.Everyone().Where(p => p.Body.Active).OrderBy(p => (p.Body.Pos - Danny.Pos).sqrMagnitude).FirstOrDefault()?.Body;
            if (who != null)
            {
                who.Place(Danny.Pos + new Vector2(60, 50), .6f);
                who.HitByCar(new Vector2(400, 0), 400, who.Pos);
            }
            yield return Closer(1.6f);
            yield return Shot("u0085_aim_and_down");
            Keys.Slot = 0;
            yield return Closer(1f);
        }

        /// <summary>The view nearer (or back), settled on Danny.</summary>
        IEnumerator Closer(float zoom)
        {
            game.View.Bias = zoom;
            game.View.Snap(Danny.Pos);
            yield return Wait(.5f);
        }
    }
}
