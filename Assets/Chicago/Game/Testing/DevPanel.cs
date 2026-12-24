using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// The developer tools. U014, and permanent until Chris says otherwise (CLAUDE.md): F10 and the options open their window
    /// (DevWindow) in every game, however it was started. The keys beside it (F3 to F12: the overlay, filling the streets, a crew
    /// after Danny) wake up once the window has been opened, so that nobody sets them off by accident. Started with -dev, the
    /// overlay is up from the first, the keys too, and the frame rate is not held to the screen's. -plain runs the background as ordinary C#. -wardbench file compares the two and quits.
    /// </summary>
    public class DevPanel : MonoBehaviour
    {
        static readonly int[] People = { 0, 100, 250, 500 }, Cars = { 0, 25, 50, 100 }, Wards = { 0, 500, 2000, 10000 };

        Game game;
        GUIStyle style;
        string text = "";
        bool log;
        static DevWindow window;
        /// <summary>The overlay is on the screen; what it last measured.</summary>
        public static bool Shown;
        public static string Measured = "";
        /// <summary>Started with -dev; the tools have been opened (or were from the start).</summary>
        static bool developer, awake;
        /// <summary>The developer tools' window.</summary>
        public static DevWindow Window => window;
        readonly List<float> frames = new();
        float since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var args = Environment.GetCommandLineArgs();
            Population.UseBurst = !args.Contains("-plain");
            int i = Array.IndexOf(args, "-wardbench");
            if (i >= 0 && i + 1 < args.Length) { Compare(args[i + 1]); Application.Quit(); }
            else { developer = args.Contains("-dev"); new GameObject("Dev panel").AddComponent<DevPanel>(); }
        }

        void Start()
        {
            game = FindAnyObjectByType<Game>();
            Shown = awake = developer;
            if (developer) QualitySettings.vSyncCount = 0;   // the true frame rate
            window = new DevWindow(game, transform);
            game.DevKeys = window.Keys;
            game.DevShow = window.Show;
            if (!developer) return;
            // always there in such a game, so that no picture or film of it is taken for the ordinary one
            var canvas = UiKit.Canvas(transform, "Developer mode", 890, false);
            UiKit.Label(canvas.transform, "DEVELOPER MODE  ·  F10", 12, UiKit.Fade(UiKit.Copper, .75f), null, TextAnchor.LowerRight).At(new Vector2(1, 0), new Vector2(-12, -5), new Vector2(240, 16));
        }

        void Update()
        {
            if (window.Open) { awake = true; return; }
            if (!awake) return;
            if (GameInput.Pressed(Key.F3)) Shown = !Shown;
            if (GameInput.Pressed(Key.F4)) Visuals.OldNextTime = !Visuals.OldNextTime;   // U008.5: the painted look, from the next start
            if (GameInput.Pressed(Key.F5)) { Stress.People = Next(People, Stress.People); Stress.Ward = 0; Fill(); }
            if (GameInput.Pressed(Key.F6)) { Stress.Cars = Next(Cars, Stress.Cars); Fill(); }
            if (GameInput.Pressed(Key.F7)) { Stress.Ward = Next(Wards, Stress.Ward); Stress.People = 0; Fill(); }
            if (GameInput.Pressed(Key.F8)) Population.UseBurst = !Population.UseBurst;
            // U002.5 drive-by scenarios: a crew after Danny, after somebody on the street, two crews at once; the record
            if (GameInput.Pressed(Key.F9)) { Scenario(game, 1); game.DevTouched = true; }
            if (GameInput.Pressed(Key.F11)) { Scenario(game, 3); game.DevTouched = true; }
            if (GameInput.Pressed(Key.F12)) log = !log;
            frames.Add(Time.unscaledDeltaTime * 1000f);
            since += Time.unscaledDeltaTime;
            if (since < .5f) return;
            frames.Sort();
            var life = game.Life;
            Measured = $"{frames.Count / since:0} fps    frame {since * 1000f / frames.Count:0.00} ms, 99% under {frames[(int)(frames.Count * .99f)]:0.00}\n" +
                $"step {Meter.Step.Take():0.00} ms ({Meter.Life.Take():0.00} street)    pictures {Meter.Late.Take():0.00} ms ({Meter.Draw.Take():0.00} people)\n" +
                $"people near {life.PeopleNear}    cars near {life.CarsNear} of {life.Flow.Running} driving\n" +
                $"background people {life.Background}    by {(Population.UseBurst ? "Burst" : "plain C#")}\n\n" +
                $"crews {game.Crews.Crews.Count}: {string.Join(", ", game.Crews.Crews.ConvertAll(c => $"{c.Name} {c.State} {c.Passes}/{c.Wanted}"))}\n" +
                $"wrecks {life.Wrecks.Count}    incidents {game.Incidents.Log.Count}";
            text = Measured + "\n\n" +
                $"F5  people round the view: {Say(Stress.People)}\nF6  cars in the ward: {Say(Stress.Cars)}\nF7  people in the ward: {Say(Stress.Ward)}\nF8  Burst / plain C#      F3  hide this\n" +
                $"F4  look: {(Visuals.Pixel ? "pixel (U008.5)" : "the old painted one")} now, {(Visuals.OldNextTime ? "the old painted one" : "pixel")} from the next start   (or start with -oldlook)\n" +
                "F9  a crew comes for Danny    F11  two crews at once    F12  the night's incidents\nF10  DEVELOPER TOOLS";
            if (log) text += "\n\n" + string.Join("\n", game.Incidents.Log.ConvertAll(i => i.ToString()).TakeLast(8));
            frames.Clear();
            since = 0;
        }

        /// <summary>The reproducible drive-by scenes (also the smoke run's): 1 Danny, 2 a passer-by, 3 two crews, one after a car.</summary>
        public static void Scenario(Game game, int which)
        {
            var crews = game.Crews;
            var danny = game.Player.Danny;
            if (which is 1 or 3) crews.Send(DriveBys.Of(danny, "Danny"), "the Halloran crew");
            if (which == 2)
            {
                Pedestrian mark = null;
                float best = float.MaxValue;
                foreach (var p in game.Life.Everyone())
                {
                    float d = (p.Body.Pos - danny.Pos).magnitude;
                    if (p.Body.Active && !p.Body.Down && d > 120f && d < best) { best = d; mark = p; }
                }
                if (mark != null) crews.Send(DriveBys.Of(mark.Body, "a man on the pavement"), "the North Side crew");
            }
            if (which == 3)
            {
                Car mark = null;
                float best = float.MaxValue;
                foreach (var c in game.Life.Cars())
                {
                    float d = (c.Pos - danny.Pos).magnitude;
                    if (c.Active && c.Owner == "traffic" && d < best) { best = d; mark = c; }
                }
                if (mark != null) crews.Send(DriveBys.Of(mark, "a taxi driver's car"), "the Wharf crew", 3);
            }
        }

        static string Say(int n) => n == 0 ? "as the hour calls for" : n.ToString();
        static int Next(int[] steps, int now) => steps[(Array.IndexOf(steps, now) + 1) % steps.Length];
        void Fill() => game.Life.Reset(game.Clock.Minute, game.Weather.Rain);

        void OnGUI()
        {
            if (!Shown || window.Open) return;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, padding = new RectOffset(10, 10, 8, 8), normal = { textColor = Color.white } };
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(18, 120, size.x, size.y), text, style);
        }

        /// <summary>The background population alone, at several sizes: microseconds a step, and for finding who is near.</summary>
        static void Compare(string file)
        {
            var data = CityFiles.Load<DistrictData>("riverside");
            var lines = new StringBuilder("people,burst_step_us,csharp_step_us,burst_find_us,csharp_find_us\n");
            foreach (int n in new[] { 150, 1000, 10000, 50000, 100000 })
            {
                using var ward = new Population(Array.ConvertAll(data.crowd_lanes, l => l.points));
                var rng = new System.Random(1932);
                ward.Resize(n);
                var all = ward.All;
                for (int i = 0; i < n; i++)
                {
                    int lane = rng.Next(data.crowd_lanes.Length), last = data.crowd_lanes[lane].points.Length - 1;
                    all[i] = new Citizen { Lane = lane, Hi = last, At = rng.Next(last + 1), Dir = (sbyte)(rng.Next(2) * 2 - 1), Speed = 46f, Doing = Doing.Walking, Partner = -1, Door = -1, Dice = (uint)rng.Next(1, int.MaxValue) };
                }
                var view = new Rect(Widening.Point(1700, 300), new Vector2(1066, 600));
                double Time(bool burst, Action act)
                {
                    Population.UseBurst = burst;
                    for (int i = 0; i < 60; i++) act();
                    long from = Stopwatch.GetTimestamp();
                    for (int i = 0; i < 600; i++) act();
                    return (Stopwatch.GetTimestamp() - from) * 1e6 / Stopwatch.Frequency / 600;
                }
                Action step = () => ward.Step(MapMath.Step), find = () => ward.Within(Map.Grow(view, 300f), Map.Grow(view, 90f));
                lines.AppendLine(FormattableString.Invariant($"{n},{Time(true, step):0.00},{Time(false, step):0.00},{Time(true, find):0.00},{Time(false, find):0.00}"));
            }
            File.WriteAllText(file, lines.ToString());
        }
    }
}
