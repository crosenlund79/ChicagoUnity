using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// Plays the real game by its own controls and writes down what happened: Chicago1932.exe -smoke folder [views].
    /// It only exists when asked for on the command line.
    /// </summary>
    public partial class Smoke : MonoBehaviour
    {
        static string folder;
        static bool viewsOnly, livingOnly, mute, pictures;
        static string part;
        Game game;
        readonly List<string> report = new();
        readonly Dictionary<string, int> logged = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-smoke");
            if (i < 0 || i + 1 >= args.Length) return;
            folder = args[i + 1];
            viewsOnly = args.Contains("views");
            livingOnly = args.Contains("living");
            pictures = !args.Contains("-nopictures");   // U010.5: drawing and writing one makes a long frame, which a timing check sees
            mute = args.Contains("-mute");   // U006: a run on a machine somebody is using stays quiet
            part = args.FirstOrDefault(a => a is "city" or "rooms" or "sights" or "traffic" or "crowd" or "compare" or "damage" or "driveby" or "underworld" or "u004" or "u005" or "u005views" or "u005map" or "u006" or "u007" or "u008" or "u0085" or "u009" or "u010" or "u0105" or "u0105streets" or "u0105engine1" or "u0105engine2" or "u0105engine3" or "u0105doyle" or "u0105night" or "u011" or "u011doors1" or "u011doors2" or "u011doors3" or "u011doors4" or "u012" or "u013" or "u014" or "u014space" or "u014cars" or "u014people" or "u014screens" or "u014onset" or "u015" or "u015rules" or "u015lots" or "u015work" or "u015enc" or "u015look");
            Ear.Silent = mute;
            Directory.CreateDirectory(folder);
            new GameObject("Smoke").AddComponent<Smoke>();
        }

        IEnumerator Start()
        {
            game = FindAnyObjectByType<Game>();
            game.Scripted = true;
            // U008.5: each error once (with how often it came at the end), so one fault every frame can't swamp the run
            Application.logMessageReceived += (text, trace, type) =>
            {
                if (type is not (LogType.Error or LogType.Exception)) return;
                logged.TryGetValue(text, out int n);
                logged[text] = n + 1;
                if (n == 0) Note("LOG " + text + "\n" + trace);
                else if (n is 10 or 100 or 1000) Note($"LOG again ({n + 1} times): {text}");
            };
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("title");
            SaveGame.Folder = Path.Combine(folder, "saves");
            if (part != null) { yield return part.StartsWith("u015") ? TheCityNeverSleeps() : part.StartsWith("u014") ? TheSoundOfChicago() : part == "u013" ? QuestsAndJournal() : part == "u012" ? PeopleOfChicago() : part == "u011" ? TheCityHasAPrice() : part.StartsWith("u011doors") ? U011Doors(part[^1] - '0') : part == "u0105" ? Tools() : part.StartsWith("u0105engine") ? U0105Engine(part[^1] - '0') : part == "u0105doyle" ? U0105Doyle() : part == "u0105streets" ? OnTheStreets() : part == "u0105night" ? InTheNight() : part == "u010" ? Reckoning() : part == "u009" ? TheCityIsOurs() : part == "u0085" ? VisualOverhaul() : part == "u008" ? CityMovesOn() : part == "u007" ? BeneathTheStreets() : part == "u006" ? Floors() : part == "u005views" ? UsabilityViews() : part == "u005map" ? MapAndWay() : part == "u005" ? StreetsAndUse() : part == "u004" ? LivingCity() : part == "compare" ? Compare() : part == "underworld" ? Underworld() : part == "damage" ? Damage() : part == "driveby" ? DriveBy() : part == "city" ? WholeCity() : part == "rooms" ? AllRooms() : part == "traffic" ? Crossings() : part == "crowd" ? ComeAndGo(50) : Sights(); Note("DONE"); Application.Quit(); yield break; }
            if (livingOnly) { yield return Living(); Note("DONE"); Application.Quit(); yield break; }
            if (!viewsOnly) yield return Devices();
            game.Scripted = true;
            yield return Views();
            if (!viewsOnly) yield return Play();
            Note("DONE");
            Application.Quit();
        }

        void Note(string s) { report.Add(s); File.WriteAllLines(Path.Combine(folder, "report.txt"), report); }
        void Check(string what, bool ok, string detail = "") => Note($"{(ok ? "PASS" : "FAIL")} {what} {detail}");

        IEnumerator Shot(string name)
        {
            if (Application.isBatchMode) { if (pictures) yield return Picture(name); yield break; }   // a frame never "ends" there
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        IEnumerator View(string name, float x, float y, float minute, string weather)
        {
            game.Stage(Widening.Point(x, y), minute, weather);
            yield return Wait(1.2f);
            float t = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            yield return Wait(1.5f);
            Note($"{name}: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - t):0} fps, people {game.Life.Everyone().Count(p => p.Body.Active)}, traffic {game.Life.Traffic.Count(m => m.Car != null)} of {game.Life.Flow.Running}, crowd {game.Life.Crowd.People.Count} of {game.Life.Crowd.Wanted(game.View.View, minute, game.Weather.Rain)}, background {game.Life.Background}");
            yield return Shot(name);
        }

        IEnumerator Views()
        {
            yield return View("owl_rain", 2320, 480, 1200, "rain");
            yield return View("owl_clear", 2320, 480, 1260, "clear");
            yield return View("crossing_fog", 1650, 600, 1260, "fog");
            yield return View("owl_noon", 2320, 480, 2160, "clear");
            yield return View("alley", 2200, 1040, 1260, "clear");
            yield return View("calloway", 700, -180, 1260, "rain");
            yield return View("owl_inside", 2291, 400, 1260, "clear");
            yield return View("sal_inside", 1080, 410, 1260, "clear");
            yield return View("home_inside", 2478, 400, 1260, "clear");
        }

        // ------------------------------------------------------------------ playing

        GameInput Keys => game.Controls;
        Player Danny => game.Player;
        Vector2 DoorOf(string room, float inside) => game.Rooms.Get(room).InsideOf(game.Rooms.Get(room).Data.doors[0], inside);
        Vector2 Front(string room, float outside) => game.Rooms.Get(room).Outside(game.Rooms.Get(room).Data.doors[0], outside);
        void Look(Vector2 at) => Keys.Mouse = game.View.Camera.WorldToScreenPoint(Map.ToUnity(at, 0));
        IEnumerator Press() { Keys.Interact = true; yield return Wait(.15f); }
        IEnumerator Answer(int n) { Keys.Slot = n; yield return Wait(.15f); }
        IEnumerator Go(Vector2 dir, float s, bool run = false) { Keys.Move = dir; Keys.Sprint = run; yield return Wait(s); Keys.Move = Vector2.zero; Keys.Sprint = false; yield return Wait(.2f); }

        IEnumerator Play()
        {
            Handling();
            yield return Streets();
            yield return Living();
            yield return Beginning();
            yield return OnFoot();
            yield return Shooting();
            yield return Driving();
            yield return Trade();
            yield return Saving();
            yield return Speed();
        }

        /// <summary>One fixed drive in every type of car, written out to lay beside the original's.</summary>
        void Handling()
        {
            var lines = new List<string>();
            foreach (var type in CityFiles.Load<Dictionary<string, VehicleData>>("vehicles").Values)
            {
                var m = new CarModel(type.@params);
                Vector2 at = Vector2.zero;
                for (int i = 0; i < 720; i++)
                {
                    float t = i / 60f;
                    float steer = t < 3 ? 0 : t < 5 ? 1 : t < 6 ? 0 : t < 7 ? -1 : t < 9.5f ? 0 : 1;
                    m.Update(1f / 60f, steer, t < 6, t >= 7, t is >= 6 and < 7);
                    at += m.Velocity / 60f;
                    if (i % 30 == 29) lines.Add(FormattableString.Invariant($"{type.id},{i},{at.x:0.00},{at.y:0.00},{m.Heading:0.0000},{m.ForwardSpeed:0.00}"));
                }
            }
            File.WriteAllLines(Path.Combine(folder, "handling.csv"), lines);
        }

        /// <summary>People and cars change between a body and a number only where nobody sees it, and nobody is lost.</summary>
        IEnumerator Living()
        {
            game.Stage(Widening.Point(2230, 600), 1260, "clear");
            var life = game.Life;
            var ward = life.Crowd.Residents.People;
            var car = game.Parked.Find(c => c.Owner == "danny");
            var loop = life.Traffic.Find(m => m.Spec.loop == 0).Driver.Route;
            car.Place(Vector2.Lerp(loop[0], loop[1], .3f), 0);
            Danny.Enter(car);
            var pilot = new TrafficDriver(loop, 0);
            var nobody = new List<Obstacle>();
            yield return Wait(1f);
            var were = new Dictionary<int, Vector2>();
            var rolled = new Dictionary<Motor, Vector2>();
            foreach (var p in life.Crowd.People) were[p.Citizen] = p.Body.Pos;
            foreach (var m in life.Traffic) if (m.Car != null) rolled[m] = m.Car.Pos;
            int met = 0, came = 0, went = 0, carsCame = 0, carsMet = 0, carsWent = 0, wrong = 0, total = ward.Count;
            string where = "";
            Time.timeScale = 3f;
            for (float end = Time.time + 110f; Time.time < end;)
            {
                pilot.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, nobody, car, false, out float steer, out bool go, out bool stop);
                Keys.Move = new Vector2(steer, go ? -1 : stop ? 1 : 0);
                yield return null;
                Rect view = game.View.View;
                var now = new Dictionary<int, Vector2>();
                foreach (var p in life.Crowd.People)
                {
                    if (now.ContainsKey(p.Citizen)) wrong++;
                    now[p.Citizen] = p.Body.Pos;
                    if (were.ContainsKey(p.Citizen)) continue;
                    met++;
                    if (view.Contains(p.Body.Pos) && (p.Brain.Route[0] - p.Body.Pos).magnitude > 30f) { came++; where += $" in {p.Body.Pos}"; }
                }
                foreach (var w in were) if (!now.ContainsKey(w.Key) && view.Contains(w.Value)) { went++; where += $" out {w.Value}"; }
                were = now;
                var all = ward.All;
                int near = 0;
                for (int i = 0; i < all.Length; i++) if (all[i].Doing == Doing.Near) near++;
                if (near != life.Crowd.People.Count || all.Length != total) wrong++;
                foreach (var m in life.Traffic)
                {
                    bool had = rolled.TryGetValue(m, out var at);
                    if (m.Car != null && !had) { carsMet++; if (view.Contains(m.Car.Pos)) { carsCame++; where += $" car in {m.Car.Pos}"; } }
                    if (m.Car == null && had) { if (view.Contains(at)) { carsWent++; where += $" car out {at}"; } rolled.Remove(m); }
                    if (m.Car != null) rolled[m] = m.Car.Pos;
                }
            }
            Time.timeScale = 1f;
            Keys.Move = Vector2.zero;
            Danny.StepOut(Widening.Point(2230, 600), 0);
            Check("nobody appears or vanishes in view", came + went == 0 && met > 30, $"{met} people met on the drive, {came} in, {went} out;{where}");
            Check("no car appears or vanishes in view", carsCame + carsWent == 0 && carsMet > 2, $"{carsMet} cars met, {carsCame} in, {carsWent} out");
            Check("everybody is counted once", wrong == 0, $"{total} residents");

            game.Stage(Widening.Point(2230, 600), 1260, "clear");
            yield return Wait(1f);
            var marked = life.Crowd.People.Where(p => p.Brain.Kind == "stroll" && p.Visit == null && p.Pair == null).Take(16)
                .Select(p => (p.Citizen, Looks: p.Body.Appearance, p.Body.Pos, p.Body)).ToList();
            foreach (var m in marked) m.Body.Condition.Damage["left_arm"] = 20;
            game.View.Snap(Widening.Point(-500, 2000));
            Danny.Danny.Place(Widening.Point(-500, 2000), 0);
            yield return Wait(12f);
            // some of them have gone in at a door by now, as people do: follow one who is still out
            // (U006: sixteen, not eight, and said so when every one of them has gone in, not a stranger taken for one of them)
            int still = marked.Count(m => ward.All[m.Citizen].Doing == Doing.Walking);
            if (still == 0) Note($"     all {marked.Count} marked went in within 12 s");
            var (who, looks, left, _) = still > 0 ? marked.First(m => ward.All[m.Citizen].Doing == Doing.Walking) : marked[0];
            var citizen = ward.All[who];
            bool walkedOn = citizen.Doing == Doing.Walking && (citizen.Pos - left).magnitude is > 5f and < 70f * 14f;
            Danny.Danny.Place(citizen.Pos + new Vector2(0, 30), 0);
            game.View.Snap(citizen.Pos);
            yield return Wait(1f);
            var again = life.Crowd.People.Find(p => p.Citizen == who);
            Check("somebody left behind walks on and is met again", walkedOn && again != null && again.Body.Appearance == looks && again.Body.Condition.Damage["left_arm"] == 20,
                $"{(citizen.Pos - left).magnitude:0} px further in 12 s, {citizen.Doing}, met again {again != null}, {still} of {marked.Count} still out");

            yield return ComeAndGo(12);
        }

        /// <summary>
        /// Five hundred people and a hundred cars come and go, over and over. Bodies are kept for the next one, and a body that has once
        /// carried a crate keeps the picture of it, so the plain count climbs for a long time without anything being lost. What must
        /// hold: every body is either out or waiting, none has more than its five parts, and all the rest stays as it was.
        /// </summary>
        IEnumerator ComeAndGo(int rounds)
        {
            var counts = new List<int>();
            var bodies = new List<int>();
            var crates = new List<int>();
            var rest = new List<int>();
            int lost = 0, parts = 0, regulars = game.Life.Walkers.Concat(game.Life.Locals).Count(p => p.Body.Id == "Passer-by");
            for (int i = 0; i < rounds; i++)
            {
                Stress.People = 500;
                Stress.Cars = 100;
                game.Stage(Widening.Point(2230, 600), 1260, "clear");
                yield return Wait(1f);
                Stress.Clear();
                game.Stage(Widening.Point(2230, 600), 1260, "clear");
                yield return Wait(1f);
                var all = FindObjectsByType<Transform>(FindObjectsInactive.Include);
                counts.Add(all.Length);
                bodies.Add(all.Count(t => t.name == "Passer-by"));
                var views = all.Where(t => t.name == "Passer-by (view)").ToArray();
                crates.Add(all.Count(t => t.name == "Crate" && t.parent != null && t.parent.name == "Passer-by (view)"));
                int theirs = bodies[^1] + views.Sum(v => v.GetComponentsInChildren<Transform>(true).Length);
                rest.Add(all.Length - theirs);
                parts = Mathf.Max(parts, views.Max(v => v.GetComponentsInChildren<Transform>(true).Length) + 1);
                lost = Mathf.Max(lost, Mathf.Abs(bodies[^1] - views.Length), Mathf.Abs(bodies[^1] - regulars - game.Life.Crowd.People.Count - game.Life.Crowd.Spare));
                if (rounds <= 12 || (i % 5 != 4 && i != 0)) continue;
                var kinds = all.GroupBy(Kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
                Resources.UnloadUnusedAssets();
                yield return Wait(1f);
                Note($"     round {i + 1}: {all.Length} objects; {string.Join(", ", kinds)}; meshes {Resources.FindObjectsOfTypeAll<Mesh>().Length}, textures {Resources.FindObjectsOfTypeAll<Texture>().Length}, "
                    + $"sprites {Resources.FindObjectsOfTypeAll<Sprite>().Length}, materials {Resources.FindObjectsOfTypeAll<Material>().Length}, native {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, managed {GC.GetTotalMemory(true) >> 20} MB");
            }
            Check("a crowd that comes and goes leaves nothing behind", lost == 0 && parts <= 5 && rest[^1] <= rest[rounds / 2 - 1] + 5 && game.Life.Crowd.People.Count < 60,
                $"bodies unaccounted for {lost}, {regulars} regulars, most parts to a body {parts}; everything else {string.Join(" ", rest)}; bodies {string.Join(" ", bodies)}; crates {string.Join(" ", crates)}; objects {string.Join(" ", counts)}; passers-by near {game.Life.Crowd.People.Count}");

            static string Kind(Transform t)
            {
                var top = t;
                while (top.parent != null && top.parent.parent != null) top = top.parent;
                string n = top.name.Contains("(view)") ? top.name.StartsWith("Car") ? "car view" : "person view" : top.name.StartsWith("Car ") ? "car" : top.name;
                return (top.parent != null ? top.parent.name + "/" : "") + n;
            }
        }

        /// <summary>The traffic at one busy crossing of every quarter, by night and at noon.</summary>
        IEnumerator Crossings()
        {
            foreach (var at in new Vector2[] { Widening.Point(1650, 600), Widening.Point(-2650, 560), Widening.Point(1650, 2800), Widening.Point(-2650, 2800), Widening.Point(3300, -2540) })
                foreach (float minute in new[] { 1260f, 720f }) yield return Streets(at, minute);
        }

        IEnumerator Streets() => Streets(Widening.Point(1650, 600), 1260);

        IEnumerator Streets(Vector2 at, float minute)
        {
            game.Stage(at, minute, "clear");
            Danny.Danny.Active = false;
            Time.timeScale = 5f;
            var worst = new Dictionary<Motor, float>();
            var still = new Dictionary<Motor, float>();
            var travelled = new Dictionary<Motor, float>();
            float end = Time.time + 150f, last = Time.time;
            while (Time.time < end)
            {
                yield return null;
                float dt = Time.time - last;
                last = Time.time;
                foreach (var m in game.Life.Traffic)
                {
                    if (m.Car == null) continue;
                    float off = float.MaxValue;
                    var r = m.Driver.Route;
                    for (int i = 0; i < r.Length; i++) off = Mathf.Min(off, (MapMath.ClosestOnSegment(m.Car.Pos, r[i], r[(i + 1) % r.Length]) - m.Car.Pos).magnitude);
                    if (m.Passing == null && m.Driver.Shift < 5f) worst[m] = Mathf.Max(worst.TryGetValue(m, out var w) ? w : 0, off);   // going round a wreck is not leaving the lane
                    else worst.TryAdd(m, 0);
                    still[m] = (still.TryGetValue(m, out var s) ? s : 0) + (m.Car.Speed < 5f ? dt : 0);
                    if (m.Waited > 5.8f && m.Waited - dt <= 5.8f) Note($"     waits: {m.Spec.type}/{m.Spec.loop} at {m.Car.Pos}, heading {m.Car.Heading * Mathf.Rad2Deg:0}");
                    travelled[m] = (travelled.TryGetValue(m, out var t) ? t : 0) + m.Car.Speed * dt;
                }
            }
            Time.timeScale = 1f;
            foreach (var m in game.Life.Traffic)
                if (m.Car != null && m.Car.Speed < 5f) Note($"     still: {m.Spec.type}/{m.Spec.loop} at {m.Car.Pos}, heading {m.Car.Heading * Mathf.Rad2Deg:0}, next {m.Driver.Route[m.Driver.Next]}, throttle {m.Car.Throttle}, brake {m.Car.Brake}");
            Check("traffic keeps to its lanes", worst.All(w => w.Value < (w.Key.Spec.type == "dump_truck" ? 70f : 60f) * TrafficDriver.Size)   // the truck swings wide; the cars are larger since U002.5
                 && still.Values.All(s => s < 35f), string.Join(" ", worst.Select(w => $"{w.Key.Spec.type}/{w.Key.Spec.loop}: {w.Value:0} px off, {travelled[w.Key]:0} px, still {still[w.Key]:0} s;")));
            int moved = game.Life.Everyone().Count(p => p.Body.Active && p.Body.Speed > 8f);
            Check("people walk", moved > 4, moved + " walking");
        }

        Keyboard keys;
        Mouse mouse;

        IEnumerator Type(float s, params Key[] held)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(held));
            yield return Wait(s);
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return Wait(.15f);
        }

        IEnumerator Click(Vector2 at)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return Wait(.15f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return Wait(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return Wait(.3f);
        }

        IEnumerator ClickOn(string words)
        {
            var b = FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(x => x.GetComponentInChildren<Text>()?.text == words);
            if (b == null) { Check("button " + words, false, "not there"); yield break; }
            // without a window no pointer reaches the canvas: the button is given its click itself
            if (Application.isBatchMode) { UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler); yield return Wait(.4f); yield break; }
            var r = (RectTransform)b.transform;
            yield return Click(r.TransformPoint(r.rect.center));
        }

        /// <summary>U014: silent at the very end (Ear), so that a muted run can still be measured and taped.</summary>
        void LateUpdate() { if (mute) Ear.Silent = true; }

        float Loudness()
        {
            var samples = new float[4096];
            AudioListener.GetOutputData(samples, 0);
            return Mathf.Sqrt(samples.Average(x => x * x));
        }

        /// <summary>From the menu into the street with a keyboard and a mouse, through the same events real ones send.</summary>
        IEnumerator Devices()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            game.Scripted = false;
            yield return ClickOn("New Game");
            yield return Wait(4f);
            Check("a click on New Game starts the opening", game.Mode == Game.Modes.Opening);
            float spoken = 0;
            for (int i = 0; i < 60; i++) { spoken = Mathf.Max(spoken, Loudness()); yield return Wait(.05f); }
            if (mute) Note("SKIP Danny is heard telling it: a muted run"); else Check("Danny is heard telling it", game.Sounds.Talking && spoken > .005f, $"level {spoken:0.0000}");
            yield return Type(.1f, Key.E);
            yield return Wait(2f);
            Check("E skips it", game.Mode == Game.Modes.Playing);
            Vector2 from = Danny.Pos;
            yield return Type(.5f, Key.A);
            Check("A walks left", Danny.Pos.x < from.x - 20f, $"{from} to {Danny.Pos}");
            float heard = 0;
            for (int i = 0; i < 30; i++) { heard = Mathf.Max(heard, Loudness()); yield return Wait(.05f); }
            if (mute) Note("SKIP the city is heard: a muted run"); else Check("the city is heard", heard > .0005f, $"level {heard:0.0000}");
            var gun = Danny.Danny.Gun;
            yield return Type(.1f, Key.Digit1);
            yield return Wait(.3f);
            int ammo = gun.Ammo;
            yield return Click(new Vector2(Screen.width * .5f, Screen.height * .8f));
            Check("1 and a click fire the gun", gun.Ammo == ammo - 1, $"{ammo} to {gun.Ammo}");
            yield return Type(.1f, Key.Digit0);
            yield return Type(.1f, Key.Escape);
            Check("Esc opens the menu", game.Mode == Game.Modes.Paused);
            yield return ClickOn("Options");
            yield return Shot("options");
            yield return ClickOn("Back");
            yield return ClickOn("Save Game");
            yield return Shot("save_page");
            yield return ClickOn("Back");
            yield return ClickOn("Resume");
            Check("Resume goes on", game.Mode == Game.Modes.Playing && Time.timeScale == 1f, State());
            yield return Type(.1f, Key.M);
            bool opened = game.Mode == Game.Modes.Map;
            yield return Type(.1f, Key.M);
            Check("M opens the city map and shuts it", opened && game.Mode == Game.Modes.Playing && Time.timeScale == 1f, State());
            Note($"     override: weapons/pistol_reload is {game.Sounds.Clip("weapons/pistol_reload").length:0.000} s");
            game.ToTitle();
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
            yield return Wait(.5f);
        }

        IEnumerator Beginning()
        {
            game.NewGame();
            yield return Wait(6f);
            Check("the opening plays", game.Mode == Game.Modes.Opening);
            yield return Shot("opening");
            FindAnyObjectByType<Game>().SkipOpening();
            yield return Wait(1.5f);
            Check("then Danny is ours", game.Mode == Game.Modes.Playing && Danny.Danny.Active);
            yield return Shot("new_game");
        }

        IEnumerator OnFoot()
        {
            game.Stage(Widening.Point(2420, 560), 1260, "clear");
            yield return Wait(.3f);
            Vector2 from = Danny.Pos;
            yield return Go(Vector2.right, 1f);
            float walk = Danny.Pos.x - from.x;
            from = Danny.Pos;
            yield return Go(Vector2.right, 1f, true);
            float run = Danny.Pos.x - from.x;
            Check("walk and run", walk > 80 && walk < 135 && run > 150, $"{walk:0} and {run:0} px in a second");
            yield return Go(Vector2.up * -1f, 3f);
            var house = game.Rooms.Get("home").Data.building_rect;
            Check("walls stop him", Danny.Pos.y > house.yMax, $"at {Danny.Pos}, wall at y {house.yMax}");
            Keys.Slot = 1;
            Look(Danny.Pos + new Vector2(-100, 0));
            yield return Wait(.4f);
            Look(Danny.Pos + new Vector2(-100, 0));
            yield return Wait(.1f);
            Check("armed, he looks at the mouse", Mathf.Abs(MapMath.AngleDifference(Danny.Danny.Facing, Mathf.PI)) < .15f, $"facing {Danny.Danny.Facing:0.00}");
            Keys.Slot = 0;
            yield return Wait(.3f);
        }

        string State() => $"{game.Mode}, time x{Time.timeScale}, talk {(game.Talk.Going ? game.Talk.Who : "none")}, down {Danny.Danny.Down}, knocked {Danny.Danny.Knocked:0.0}, hurt {Danny.Danny.Condition.Total}, wanted {game.Police.Wanted}, arrests {game.Rackets.Arrests}";

        IEnumerator Shooting()
        {
            game.Stage(Widening.Point(2100, 470), 1260, "clear");
            foreach (var o in game.Police.Officers) o.Body.Active = false;   // this is about the gun: a copper who saw it would shoot him down
            yield return Wait(.5f);
            var gun = Danny.Danny.Gun;
            Look(Danny.Pos + new Vector2(100, 0));
            Keys.FirePressed = true;
            yield return Wait(.3f);
            bool nothing = gun.Ammo == gun.Rules.magazine;
            Keys.Slot = 1;
            yield return Wait(.4f);
            Check("1 draws the gun, and it fires only drawn", nothing && gun.IsDrawn);
            var target = game.Life.Everyone().Where(p => p.Body.Active && !p.Body.Down).OrderBy(p => (p.Body.Pos - Danny.Pos).magnitude).First().Body;
            for (int i = 0; i < 5 && !target.Down; i++)
            {
                Danny.Danny.Place(target.Pos + new Vector2(0, 60), -Mathf.PI * .5f);
                Look(target.Pos);
                yield return Wait(.1f);
                Look(target.Pos);
                Keys.FirePressed = true;
                yield return null;
                yield return null;
                if (i == 1) yield return Shot("shooting");
                yield return Wait(.35f);
            }
            Check("bullets hit people", target.Condition.Total > 0, $"damage {target.Condition.Total}, down {target.Down}, rounds left {gun.Ammo}");
            int fleeing = game.Life.Everyone().Count(p => p.Body.Active && p.Brain.State == PedestrianBrain.States.Flee);
            Check("people run from gunfire", fleeing > 0, fleeing + " running");
            yield return Shot("after_shooting");
            Danny.Danny.Place(Widening.Point(2330, 452), -Mathf.PI * .5f);
            var inside = game.Rooms.Get("copper_owl").People.Values.Sum(p => p.Condition.Total);
            Look(Danny.Pos + new Vector2(0, -100));
            Keys.FirePressed = true;
            yield return Wait(.6f);
            Check("walls stop bullets", game.Rooms.Get("copper_owl").People.Values.Sum(p => p.Condition.Total) == inside);
            Keys.Reload = true;
            yield return Wait(2f);
            Check("reload", gun.Ammo == gun.Rules.magazine, $"{gun.Ammo} + {gun.Spare}, {State()}");
            Keys.Slot = 0;
            yield return Wait(.2f);
            Check("0 holsters", !gun.IsDrawn, State());
        }

        IEnumerator Driving()
        {
            var car = game.Parked.Find(c => c.Owner == "danny");
            game.Stage(car.Pos + new Vector2(0, 32), 1260, "rain");
            yield return Wait(.3f);
            yield return Press();
            Check("E gets in the car", Danny.Car == car);
            // an empty road: this is about the car, not the traffic
            game.Life.Flow.Clear();
            car.Place(Widening.Point(1700, 630), 0);
            Keys.Move = new Vector2(0, -1);
            string touched = "";
            car.HitCar += v => touched += $" car {car.Pos}";
            car.HitWall += v => touched += $" wall {car.Pos}";
            car.Struck += (who, v) => touched += $" person {car.Pos}";
            float t = 0, top = 0;
            while (t < 3f) { t += Time.deltaTime; top = Mathf.Max(top, car.Speed); if (t > 1.5f && t - Time.deltaTime <= 1.5f) StartCoroutine(Shot("driving")); yield return null; }
            float before = car.Speed;
            Vector2 heading = MapMath.FromAngle(car.Heading);
            Keys.Move = Vector2.left;
            Keys.Handbrake = true;
            float slip = 0;
            for (t = 0; t < .8f; t += Time.deltaTime) { slip = Mathf.Max(slip, Mathf.Abs(car.Model.Slip)); yield return null; }
            Keys.Handbrake = false;
            Keys.Move = new Vector2(0, 1);
            yield return Wait(2.5f);
            Check("it drives and slides", top > 250f && slip > 20f, $"top {top * .168f:0} mph, before the handbrake {before * .168f:0}, slip {slip:0}, turned {Vector2.Angle(heading, MapMath.FromAngle(car.Heading)):0} degrees;{touched}");
            // into the Copper Owl's front at speed
            car.Place(Widening.Point(2230, 439) + new Vector2(0, 300), -Mathf.PI * .5f);
            Keys.Move = new Vector2(0, -1);
            yield return Wait(2.2f);
            Check("a house stops it", car.Pos.y > Widening.Point(2230, 439).y + 20f, $"stopped at {car.Pos}, {car.Speed:0} px/s");
            yield return Shot("crash");
            Keys.Move = Vector2.zero;
            // and another car
            var other = game.Parked.Find(c => c.Owner == "a Copper Owl customer");
            car.Place(other.Pos + new Vector2(-260, 0), 0);
            Vector2 was = other.Pos;
            Keys.Move = new Vector2(0, -1);
            yield return Wait(2f);
            Check("cars push cars", (other.Pos - was).magnitude > 3f, $"pushed {(other.Pos - was).magnitude:0} px");
            Keys.Move = Vector2.zero;
            yield return Wait(.3f);
            car.Place(Widening.Point(2450, 640), 0);
            yield return Press();
            yield return Wait(1f);
            Check("E gets out again", Danny.OnFoot && Danny.Danny.Active, $"{(Danny.Pos - car.Pos).magnitude:0} px from the car");
            yield return Shot("out_of_car");
        }

        /// <summary>Rye from Sal, sold over Augie's bar, and Rourke's share of it.</summary>
        IEnumerator Trade()
        {
            game.Stage(Front("barber_shop", 12), 1230, "clear");
            yield return Wait(.4f);
            yield return Press();
            Check("E goes into Sal's", game.Rooms.Current?.Data.id == "barber_shop");
            var sal = game.Rooms.Get("barber_shop");
            Danny.Danny.Place(sal.Data.spots[0].pos, 0);
            yield return Wait(.4f);
            yield return Press();
            Check("Sal talks", game.Talk.Going);
            yield return Shot("sal");
            yield return Through("rye", "buy", "all", "six", "yes");
            Check("rye bought", game.Rackets.Bottles > 0 && game.Rackets.Money < 1200, $"{game.Rackets.Bottles} bottles, {Rackets.Dollars(game.Rackets.Money)} left");
            game.Talk.End();
            Danny.Danny.Place(Front("copper_owl", 12), 0);
            yield return Wait(.5f);
            yield return Press();
            yield return Wait(.5f);
            Check("E goes into the Copper Owl", game.Rooms.Current?.Data.id == "copper_owl");
            Danny.Danny.Place(game.Rooms.Current.Data.spots.First(s => s.id == "augie").pos, -Mathf.PI * .5f);
            yield return Wait(.5f);
            yield return Press();
            yield return Wait(.5f);
            yield return Shot("augie");
            int money = game.Rackets.Money + game.Rackets.Held;
            yield return Through("hello", "sell", "rye");
            Check("rye sold to Augie", game.Rackets.Bottles == 0 && game.Rackets.Money + game.Rackets.Held > money, $"{Rackets.Dollars(game.Rackets.Money)}, {Rackets.Dollars(game.Rackets.Held)} of it Rourke's");
            yield return Shot("sold");
            game.Talk.End();
            Danny.Danny.Place(DoorOf("copper_owl", 12), Mathf.PI * .5f);
            yield return Wait(.5f);
            yield return Press();
            yield return Wait(.3f);
            Check("E goes out again", game.Rooms.Current == null);
        }

        /// <summary>Follows the first answer whose name is wanted, page after page.</summary>
        IEnumerator Through(params string[] wanted)
        {
            for (int i = 0; i < 6 && game.Talk.Going; i++)
            {
                var choices = game.Talk.Page.Choices;
                Note($"     {game.Talk.Page.Speaker}: {game.Talk.Page.Text} [{string.Join(" | ", choices.Select(c => c.Id + ": " + c.Text))}]");
                int n = choices.FindIndex(c => wanted.Any(w => c.Id.Contains(w)));
                if (n < 0) yield break;
                yield return Answer(n + 1);
            }
        }

        /// <summary>The frame rate without the screen's limit, at the busiest places.</summary>
        IEnumerator Speed()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            foreach (var (name, at, minute, weather) in new[] { ("owl street, night, rain", Widening.Point(2230, 600), 1260f, "rain"), ("crossing, noon", Widening.Point(1650, 600), 720f, "clear"), ("crossing, fog", Widening.Point(1650, 600), 1260f, "fog") })
            {
                game.Stage(at, minute, weather);
                yield return Wait(1.5f);
                var frames = new List<float>();
                for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { yield return null; frames.Add(Time.unscaledDeltaTime * 1000f); }
                frames.Sort();
                Note($"SPEED {name}: {1000f / frames.Average():0} fps, median {frames[frames.Count / 2]:0.00} ms, 99% under {frames[(int)(frames.Count * .99f)]:0.00} ms, {Screen.width}x{Screen.height}");
            }
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved, process {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB");
        }

        IEnumerator Saving()
        {
            game.Rackets.Money = 4321;
            Danny.Danny.Place(Widening.Point(2200, 700), 1f);
            yield return Wait(.2f);
            float minute = game.Clock.Minute;
            bool written = game.Save(1);
            game.Rackets.Money = 1;
            Danny.Danny.Place(Widening.Point(1900, 700), 0);
            game.ToTitle();
            yield return Wait(.5f);
            game.Load(SaveGame.Latest());
            yield return Wait(.3f);
            Check("save and load", written && game.Rackets.Money == 4321 && (Danny.Pos - Widening.Point(2200, 700)).magnitude < 2f && Mathf.Abs(game.Clock.Minute - minute) < 2f, $"{Rackets.Dollars(game.Rackets.Money)} at {Danny.Pos}, {game.Clock.Text}");
            var bed = game.Rooms.Get("home").Data.spots.First(s => s.id == "bed");
            game.Rooms.Floor("home");
            Danny.Danny.Place(bed.pos, 0);
            yield return Wait(.3f);
            yield return Press();
            yield return Through("sleep_evening");
            yield return Wait(1.5f);
            yield return Shot("asleep");
            Check("sleeping brings the next night", game.Rackets.Night == 2, $"night {game.Rackets.Night}, {game.Clock.Text}");
            game.OpenPause();
            yield return Wait(.3f);
            yield return Shot("pause");
            Check("the menu stops the world", Time.timeScale == 0);
            game.Resume();
        }
    }
}
