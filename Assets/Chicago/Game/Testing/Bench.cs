using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using Unity.Profiling;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Fixed scenes measured in the built game: Chicago1932.exe -bench folder [only=name,name]. Writes bench.csv.
    /// The same file runs against U001 and everything after it.
    /// </summary>
    public class Bench : MonoBehaviour
    {
        static string folder;
        static string[] only;
        Game game;
        readonly List<string> rows = new();

        struct Scene
        {
            public string Name, Weather;
            public Vector2 At;
            public float Minute;
            public int People, Cars, Ward;
            public bool Shots, Drive, Asked;   // Asked: only when named
        }

        static readonly Vector2 Owl = new(2230, 600), Crossing = new(1650, 600);
        static readonly Scene[] Scenes =
        {
            new() { Name = "normal night rain", At = Owl, Minute = 1260, Weather = "rain" },
            new() { Name = "normal noon", At = Crossing, Minute = 720, Weather = "clear" },
            new() { Name = "normal drive", At = Owl, Minute = 1260, Weather = "clear", Drive = true },
            new() { Name = "people 100", At = Owl, Minute = 1260, Weather = "clear", People = 100 },
            new() { Name = "people 250", At = Owl, Minute = 1260, Weather = "clear", People = 250 },
            new() { Name = "people 500", At = Owl, Minute = 1260, Weather = "clear", People = 500 },
            new() { Name = "cars 25", At = Crossing, Minute = 1260, Weather = "clear", Cars = 25 },
            new() { Name = "cars 50", At = Crossing, Minute = 1260, Weather = "clear", Cars = 50 },
            new() { Name = "cars 100", At = Crossing, Minute = 1260, Weather = "clear", Cars = 100 },
            new() { Name = "people 250 cars 50", At = Crossing, Minute = 1260, Weather = "clear", People = 250, Cars = 50 },
            new() { Name = "people 500 cars 100", At = Crossing, Minute = 1260, Weather = "clear", People = 500, Cars = 100 },
            new() { Name = "people 250 gunfire", At = Owl, Minute = 1260, Weather = "clear", People = 250, Shots = true },
            new() { Name = "people 250 drive", At = Owl, Minute = 1260, Weather = "clear", People = 250, Drive = true },
            new() { Name = "ward 500", At = Owl, Minute = 1260, Weather = "clear", Ward = 500 },
            new() { Name = "ward 2000", At = Owl, Minute = 1260, Weather = "clear", Ward = 2000 },
            new() { Name = "ward 10000", At = Owl, Minute = 1260, Weather = "clear", Ward = 10000, Asked = true },
            new() { Name = "busy 60", At = Owl, Minute = 1260, Weather = "rain", Ward = 600, Cars = 40, Asked = true },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bench");
            if (i < 0 || i + 1 >= args.Length) return;
            folder = args[i + 1];
            only = args.FirstOrDefault(a => a.StartsWith("only="))?.Substring(5).Split(',');
            Directory.CreateDirectory(folder);
            new GameObject("Bench").AddComponent<Bench>();
        }

        IEnumerator Start()
        {
            game = FindAnyObjectByType<Game>();
            game.Scripted = true;
            SaveGame.Folder = Path.Combine(folder, "saves");
            Application.logMessageReceived += (text, trace, type) => { if (type is LogType.Error or LogType.Exception) File.AppendAllText(Path.Combine(folder, "errors.txt"), text + "\n" + trace + "\n"); };
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            float first = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(2f);
            File.WriteAllText(Path.Combine(folder, "machine.txt"), $"{SystemInfo.processorType}, {SystemInfo.processorCount} threads\n{SystemInfo.systemMemorySize} MB\n{SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType}\n{Screen.width}x{Screen.height}\nUnity {Application.unityVersion}, development {Debug.isDebugBuild}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}\nbuild the ward {Meter.AwakeMs:0} ms, first frame at {first:0.00} s\n");
            rows.Add("scene,fps,median_ms,p99_ms,worst1pct_ms,cpu_main_ms,gpu_ms,step_ms,life_step_ms,steps_per_s,life_draw_ms,late_ms,gc_bytes_frame,draws,setpass,mb_total,mb_gc,people_near,cars_near,background,objects");
            foreach (var s in Scenes) if (only == null ? !s.Asked : only.Contains(s.Name)) yield return Measure(s);
            Application.Quit();
        }

        IEnumerator Measure(Scene s)
        {
            Stress.Clear();
            Stress.People = s.People;
            Stress.Cars = s.Cars;
            Stress.Ward = s.Ward;
            game.Stage(s.At, s.Minute, s.Weather);
            TrafficDriver pilot = null;
            if (s.Drive)
            {
                var car = game.Parked.Find(c => c.Owner == "danny");
                var loop = game.Life.Traffic.Find(m => m.Spec.loop == 0).Driver.Route;
                car.Place(Vector2.Lerp(loop[0], loop[1], .3f), 0);
                game.Player.Enter(car);
                pilot = new TrafficDriver(loop, 0);
            }
            yield return new WaitForSecondsRealtime(3f);
            GC.Collect();
            yield return new WaitForSecondsRealtime(.5f);
            using var alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            using var total = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
            using var managed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory", 1);
            yield return null;
            foreach (var m in new[] { Meter.Step, Meter.Life, Meter.Draw, Meter.Late }) m.Take();
            var ms = new List<float>(60000);
            var timing = new FrameTiming[1];
            double cpu = 0, gpu = 0, bytes = 0, drawn = 0, passed = 0;
            int timed = 0, shown = 0;
            float length = s.Drive ? 20f : 8f, t = 0, shot = 0;
            while (t < length)
            {
                if (pilot != null)
                {
                    var c = game.Player.Car;
                    pilot.Decide(c.Pos, c.Heading, c.Model.ForwardSpeed, Nobody, c, false, out float steer, out bool go, out bool stop);
                    game.Controls.Move = new Vector2(steer, go ? -1 : stop ? 1 : 0);
                }
                if (s.Shots && (shot -= Time.unscaledDeltaTime) <= 0) { shot = 1f; game.Life.HearGunshot(game.Player.Pos); }
                yield return null;
                t += Time.unscaledDeltaTime;
                ms.Add(Time.unscaledDeltaTime * 1000f);
                bytes += alloc.LastValue;
                drawn += draws.LastValue;
                passed += passes.LastValue;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { cpu += timing[0].cpuMainThreadFrameTime; timed++; if (timing[0].gpuFrameTime is > 0 and < 100) { gpu += timing[0].gpuFrameTime; shown++; } }
            }
            game.Controls.Move = Vector2.zero;
            int steps = Meter.Step.Count;
            double step = Meter.Step.Take(), life = Meter.Life.Take(), draw = Meter.Draw.Take(), late = Meter.Late.Take();
            ms.Sort();
            int tail = Mathf.Max(1, ms.Count / 100), objects = FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            rows.Add(FormattableString.Invariant($"{s.Name},{ms.Count / t:0},{ms[ms.Count / 2]:0.000},{ms[(int)(ms.Count * .99f)]:0.000},{ms.Skip(ms.Count - tail).Average():0.000},{cpu / Math.Max(1, timed):0.000},{gpu / Math.Max(1, shown):0.000},{step:0.000},{life:0.000},{steps / t:0},{draw:0.000},{late:0.000},{bytes / ms.Count:0},{drawn / ms.Count:0},{passed / ms.Count:0},{total.LastValue / 1048576f:0.0},{managed.LastValue / 1048576f:0.0},{game.Life.PeopleNear},{game.Life.CarsNear},{game.Life.Background},{objects}"));
            File.WriteAllLines(Path.Combine(folder, "bench.csv"), rows);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, s.Name.Replace(' ', '_') + ".png"));
            yield return null;
            yield return null;
            if (s.Drive) game.Player.StepOut(s.At, 0);
        }

        static readonly List<Obstacle> Nobody = new();
    }
}
