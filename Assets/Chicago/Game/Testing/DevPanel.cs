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
    /// For development, and only there when the game is started with -dev: what the simulation costs, and keys to
    /// fill the streets. -plain runs the background as ordinary C#. -wardbench file compares the two and quits.
    /// </summary>
    public class DevPanel : MonoBehaviour
    {
        static readonly int[] People = { 0, 100, 250, 500 }, Cars = { 0, 25, 50, 100 }, Wards = { 0, 500, 2000, 10000 };

        Game game;
        GUIStyle style;
        string text = "";
        bool shown = true;
        readonly List<float> frames = new();
        float since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var args = Environment.GetCommandLineArgs();
            Population.UseBurst = !args.Contains("-plain");
            int i = Array.IndexOf(args, "-wardbench");
            if (i >= 0 && i + 1 < args.Length) { Compare(args[i + 1]); Application.Quit(); }
            else if (args.Contains("-dev")) new GameObject("Dev panel").AddComponent<DevPanel>();
        }

        void Start()
        {
            game = FindAnyObjectByType<Game>();
            QualitySettings.vSyncCount = 0;   // the true frame rate
        }

        void Update()
        {
            if (GameInput.Pressed(Key.F3)) shown = !shown;
            if (GameInput.Pressed(Key.F5)) { Stress.People = Next(People, Stress.People); Stress.Ward = 0; Fill(); }
            if (GameInput.Pressed(Key.F6)) { Stress.Cars = Next(Cars, Stress.Cars); Fill(); }
            if (GameInput.Pressed(Key.F7)) { Stress.Ward = Next(Wards, Stress.Ward); Stress.People = 0; Fill(); }
            if (GameInput.Pressed(Key.F8)) Population.UseBurst = !Population.UseBurst;
            frames.Add(Time.unscaledDeltaTime * 1000f);
            since += Time.unscaledDeltaTime;
            if (since < .5f) return;
            frames.Sort();
            var life = game.Life;
            text = $"{frames.Count / since:0} fps    frame {since * 1000f / frames.Count:0.00} ms, 99% under {frames[(int)(frames.Count * .99f)]:0.00}\n" +
                $"step {Meter.Step.Take():0.00} ms ({Meter.Life.Take():0.00} street)    pictures {Meter.Late.Take():0.00} ms ({Meter.Draw.Take():0.00} people)\n" +
                $"people near {life.PeopleNear}    cars near {life.CarsNear} of {life.Flow.Running} driving\n" +
                $"background people {life.Background}    by {(Population.UseBurst ? "Burst" : "plain C#")}\n\n" +
                $"F5  people round the view: {Say(Stress.People)}\nF6  cars in the ward: {Say(Stress.Cars)}\nF7  people in the ward: {Say(Stress.Ward)}\nF8  Burst / plain C#      F3  hide this";
            frames.Clear();
            since = 0;
        }

        static string Say(int n) => n == 0 ? "as the hour calls for" : n.ToString();
        static int Next(int[] steps, int now) => steps[(Array.IndexOf(steps, now) + 1) % steps.Length];
        void Fill() => game.Life.Reset(game.Clock.Minute, game.Weather.Rain);

        void OnGUI()
        {
            if (!shown) return;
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
                var view = new Rect(1700, 300, 1066, 600);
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
