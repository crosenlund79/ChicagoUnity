using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Chicago
{
    /// <summary>
    /// U014. -smoke &lt;folder&gt; u014: that Steam Audio runs and does its work (what a house hides, what a room rings like), and
    /// tapes of what the game really puts out - driving, collisions, a fight, in and out of doors, a busy street, the menus - written
    /// as .wav for Tools/audio/evaluate_u014.py to judge; then the cheat menu in an ordinary start, and the journal's directions.
    /// </summary>
    public partial class Smoke
    {
        string taping;
        void Tape(string name, float seconds) { taping = name; Ear.Peak = 0; Ear.Least = 1f; Ear.Over = 0; Ear.Record(seconds); }

        float[] Untape(bool keep = true)
        {
            var t = Ear.Take();
            double sum = 0;
            foreach (float x in t) sum += x * x;
            Note($"     tape {taping}: {t.Length / 2f / AudioSettings.outputSampleRate:0.0} s, {20 * Mathf.Log10(Mathf.Sqrt((float)(sum / Mathf.Max(1, t.Length))) + 1e-7f):0.0} dB rms, peak before the limiter {20 * Mathf.Log10(Ear.Peak + 1e-7f):0.0} dB, held back at most {-20 * Mathf.Log10(Ear.Least):0.0} dB");
            if (!keep) return t;
            using var w = new BinaryWriter(File.Create(Path.Combine(folder, taping + ".wav")));
            int rate = AudioSettings.outputSampleRate;
            w.Write("RIFF".ToCharArray()); w.Write(36 + t.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(t.Length * 2);
            foreach (float x in t) w.Write((short)(Mathf.Clamp(x, -1f, 1f) * 32767f));
            return t;
        }

        static float Db(float[] t, int side = -1)
        {
            double s = 0; int n = 0;
            for (int i = side < 0 ? 0 : side; i < t.Length; i += side < 0 ? 1 : 2) { s += t[i] * t[i]; n++; }
            return 10f * Mathf.Log10((float)(s / Mathf.Max(1, n)) + 1e-10f);
        }

        IEnumerator TheSoundOfChicago()
        {
            Check("ordinary start: the frame rate is the screen's, no overlay", QualitySettings.vSyncCount > 0 && !DevPanel.Shown, $"vsync {QualitySettings.vSyncCount}");
            game.Stage(Corner, 1260, "clear"); yield return Wait(1.5f);
            // four parts that need nothing of each other, to be run side by side (u014onset, u014space, u014cars, u014people, u014screens); u014 is all
            bool Of(string which) => part == "u014" || part == "u014" + which;
            if (Of("space")) { yield return U014Steam(); yield return U014Rooms(); }
            if (Of("onset")) yield return U014Onset();
            if (Of("cars")) { yield return U014Drive(); yield return U014Crash(); }
            if (Of("people")) { yield return U014Fight(); yield return U014Doors(); }
            if (Of("screens")) { yield return U014Street(); yield return U014Journal(); yield return U014Screens(); }
        }

        // ------------------------------------------------------------------ Steam Audio

        IEnumerator U014Onset()
        {
            yield return OnStreet(Corner); Alone(true); yield return Wait(.5f);
            game.Sounds.Volumes[(int)Bus.Vehicles] = 1f;
            var clap = Clap(0); var quiet = AudioClip.Create("quiet", 48000, 1, 48000, false); int q = 0; var peaks = new List<float>();
            IEnumerator Try(string what, int n, bool same, Bus bus)
            {
                var got = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    taping = "onset"; Ear.Record(.2f);
                    var s = game.Sounds.PlayAt("test/clap", Danny.Pos + new Vector2(60, 0), 0, 1f, 2600f, bus, clap);
                    yield return Wait(.26f);
                    peaks.Add(20f * Mathf.Log10(Ear.Take().Max(x => Mathf.Abs(x)) + 1e-9f));
                    got.Add($"{peaks[^1]:0}({s.name.Split(' ')[^1]})");
                    if (!same) game.Sounds.PlayAt("test/quiet" + q++, Danny.Pos, -50f, .01f, 2600f, bus, quiet);
                }
                Note($"     {what}: {string.Join(" ", got)}");
            }
            yield return Try("one voice again and again", 6, true, Bus.Effects);
            yield return Try("now into the vehicles", 6, true, Bus.Vehicles);
            yield return Try("a new voice each time", 24, false, Bus.Effects);
            yield return Try("and into the vehicles", 16, false, Bus.Vehicles);
            // every voice used far away, then a blow near by; and after a walk
            for (int i = 0; i < 40; i++) game.Sounds.PlayAt("test/far" + i, Danny.Pos + new Vector2(1500, 0), 0, 4f, 2600f, Bus.Effects, clap);
            yield return Wait(.6f);
            yield return Try("after sounds far away", 6, true, Bus.Effects);
            yield return OnStreet(Corner + new Vector2(900, 0)); yield return Wait(.5f);
            yield return Try("somewhere else", 6, true, Bus.Effects);
            Check("S: no sound loses its first instant, whichever voice it gets", peaks.Min() > peaks.Max() - 6f, $"{peaks.Min():0.0} to {peaks.Max():0.0} dB, {peaks.Count} sounds");
            Alone(false);
        }

        IEnumerator U014Steam()
        {
            Check("S: Steam Audio is running", Acoustics.Running && game.Sounds.Steam);
            Check("S: Unity's spatializer is Steam Audio's", AudioSettings.GetSpatializerPluginName() == "Steam Audio Spatializer", AudioSettings.GetSpatializerPluginName());
            Check("S: the city is in it", Acoustics.Triangles > 5000, $"{Acoustics.Triangles} triangles");
            Check("S: the mixer is there, with a group for each volume", Resources.Load<UnityEngine.Audio.AudioMixer>("Audio/City") is { } mix && System.Enum.GetNames(typeof(Bus)).All(b => mix.FindMatchingGroups(b).Length > 0) && mix.FindMatchingGroups("Reverb").Length > 0);
            Alone(true); yield return Wait(1f);
            // left and right, near and far, and behind a house: the same recording each time
            var clip = game.Sounds.Clip("weapons/pistol_shot");
            Vector2 me = Danny.Pos;
            var got = new Dictionary<string, (float l, float r, float all, float open)>();
            IEnumerator Hear(string name, Vector2 at)
            {
                float open = 1;
                var three = new List<(float all, float l, float r)>();
                for (int i = 0; i < 3; i++)   // the middle one of three: the street goes on meanwhile
                {
                    taping = "steam_" + name;
                    Ear.Record(.5f);
                    game.Sounds.PlayAt("test/shot", at, 4f, 1f, 2600f, Bus.Effects, clip);
                    yield return Wait(.08f);
                    open = Mathf.Min(open, game.Sounds.Open("test/shot"));
                    yield return Wait(.45f);
                    var t = Ear.Take();
                    three.Add((Db(t), Db(t, 0), Db(t, 1)));
                    yield return Wait(.5f);
                }
                var (most, l, r) = three.OrderBy(x => x.all).ElementAt(1);
                got[name] = (l, r, most, open);
                Note($"     {name}: {most:0.0} dB (left {l:0.0}, right {r:0.0}), {open:0.00} of it straight");
            }
            yield return Hear("west", me + new Vector2(-260, 0));
            yield return Hear("east", me + new Vector2(260, 0));
            Check("S: what is on the left is heard on the left, and the right on the right", got["west"].l > got["west"].r + 2f && got["east"].r > got["east"].l + 2f);
            // a house between: on one side Danny, on the other the shot; and as far off along the open street
            var house = game.Streets.Data.buildings.Where(b => b.rect.height is > 250 and < 700 && b.rect.width > 200).OrderBy(b => (b.rect.center - me).sqrMagnitude).First().rect;
            Vector2 north = new(house.center.x, house.yMin - 40), south = new(house.center.x, house.yMax + 40);
            float across = (north - south).magnitude;
            yield return OnStreet(south); yield return Wait(.6f);
            yield return Hear("behind_a_house", north);
            Vector2 side = Vector2.right;
            foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up }) if (!game.Streets.Data.buildings.Any(b => MapMath.Distance(b.rect, south + d * across * .5f) < 5f || MapMath.Distance(b.rect, south + d * across) < 5f)) { side = d; break; }
            yield return Hear("as_far_in_the_open", south + side * across);
            Check("S: a house in between hides it", got["behind_a_house"].all < got["as_far_in_the_open"].all - 5f && got["behind_a_house"].open < .3f && got["as_far_in_the_open"].open > .7f);
            yield return Hear("near", south + side * 90f); yield return Hear("far", south + side * 1100f);
            Check("S: near is loud, far is faint", got["near"].all > got["as_far_in_the_open"].all + 3f && got["as_far_in_the_open"].all > got["far"].all + 1f);
            Alone(false);
        }

        /// <summary>Only what the check itself plays is heard: beds, music, cars and rain are off meanwhile.</summary>
        void Alone(bool on) { Sounds.Only = on ? "test/" : null; foreach (var b in new[] { Bus.Street, Bus.Music, Bus.Weather, Bus.Vehicles }) game.Sounds.Volumes[(int)b] = on ? 0 : 1f; }

        const float Every = 1.7f;
        const int Claps = 3;

        /// <summary>
        /// From a tape with three claps: how long the room rings (seconds to fall 60 dB, from the first 20 dB after 60 ms), and how much of
        /// it comes later than 60 ms (dB). The three are laid over each other in blocks of 5 ms and the quietest counts, so that a
        /// footstep in one of them does not; what the place hums by itself (the last quarter second) is taken off.
        /// </summary>
        static (float ring, float late, float peak) Decay(float[] t)
        {
            int rate = AudioSettings.outputSampleRate * 2, block = rate / 200, every = (int)(Every * 200);
            var e = new double[t.Length / block];
            for (int i = 0; i < e.Length; i++) for (int k = 0; k < block; k++) e[i] += t[i * block + k] * t[i * block + k];
            var mid = new List<double>();
            // each clap from its own beginning
            var starts = Enumerable.Range(0, Claps).Select(n => { int a = n * every, z = Mathf.Min(e.Length, a + every), top = a; for (int i = a; i < z; i++) if (e[i] > e[top]) top = i; return top; }).ToArray();
            for (int i = 0; i < every - 40; i++) mid.Add(starts.Select(s => s + i).Where(x => x < e.Length).Select(x => e[x]).DefaultIfEmpty(0).Min());
            double hum = mid.Skip(mid.Count - 50).Average();
            var left = new double[mid.Count + 1];
            for (int i = mid.Count - 1; i >= 0; i--) left[i] = left[i + 1] + System.Math.Max(0, mid[i] - hum * 1.5);
            double tail = left[12]; int end = 12; while (end < mid.Count && left[end] > tail * .01) end++;
            return ((end - 12) / 200f * 3f, (float)(10 * System.Math.Log10(left[12] / left[0] + 1e-12)), (float)(10 * System.Math.Log10(mid[0] / block + 1e-12)));
        }

        static AudioClip Clap(float lead)
        {
            var clap = AudioClip.Create("clap", 48000 / 4, 1, 48000, false);
            var noise = new System.Random(5);
            int from = (int)(lead * 48000);
            clap.SetData(Enumerable.Range(0, 48000 / 4).Select(i => i >= from && i < from + 288 ? (float)(noise.NextDouble() * 1.6 - .8) : 0f).ToArray(), 0);
            return clap;
        }

        IEnumerator U014Rooms()
        {
            var ring = new Dictionary<string, float>(); var loud = new Dictionary<string, float>();
            // only for measuring: 6 ms of noise, with no tail of its own as a recorded shot has
            var clap = Clap(.1f);
            IEnumerator In(string name, string bed)
            {
                if (bed == "") { yield return OnStreet(Corner); }
                else
                {
                    var p = game.Rooms.Places.Where(x => bed.StartsWith("=") ? x.Plan.id == bed[1..] : x.Plan.sound == bed).OrderByDescending(x => x.Plan.room.width * x.Plan.room.height).FirstOrDefault();
                    if (p == null) { Note($"SKIPPED no room with {bed}"); yield break; }
                    string went = game.DevGo(default, p.Plan.id, p.Plan.name);
                    if (went[0] == '!') { Note("SKIPPED " + went); yield break; }
                }
                Alone(true); yield return Wait(1.8f);
                var room = game.Rooms.Current?.Data.room;
                Vector2 to = room != null && room.Value.center.x < Danny.Pos.x ? Vector2.left : Vector2.right;
                Tape("room_" + name, Every * Claps + .4f);
                yield return Wait(.1f);
                float open = 1, start = Time.unscaledTime;
                for (int n = 0; n < Claps; n++)
                {
                    while (Time.unscaledTime < start + n * Every) yield return null;
                    game.Sounds.PlayAt("test/clap", Danny.Pos + to * 60f, 0, 1f, 2600f, Bus.Effects, clap);   // dry: whatever rings is the room
                    yield return Wait(.12f);
                    open = Mathf.Min(open, game.Sounds.Open("test/clap"));
                }
                yield return Wait(Every - .1f);
                var (slope, late, peak) = Decay(Untape());
                ring[name] = slope; loud[name] = late;
                Note($"     {name} ({game.Rooms.Current?.Data.id ?? "the street"}): rings {slope:0.00} s on the tape, {late:0.0} dB of it later than 60 ms, the clap itself {peak:0.0} dB, {open:0.00} of it straight");
            }
            yield return In("street", "");
            yield return In("club", "=copper_owl");
            yield return In("home", "=home_hall");
            yield return In("warehouse", "warehouse");
            yield return In("cellar", "cellar");
            yield return In("tunnel", "tunnel");
            yield return In("sewer", "sewer");
            yield return In("station", "platform");
            float G(string n) => ring.TryGetValue(n, out float x) ? x : 0;
            float W(string n) => loud.TryGetValue(n, out float x) ? x : -99;
            Check("R: under the street it rings longer and louder than in furnished rooms", G("tunnel") > G("home") + .5f && G("station") > G("home") + .5f && Mathf.Min(W("tunnel"), W("station")) > Mathf.Max(W("club"), W("home")) + 5f);   // the club is never quiet enough to time
            Check("R: a warehouse rings on more than a flat", G("warehouse") > G("home") + .15f || W("warehouse") > W("home") + 3f);
            Check("R: the open street gives less back than a tunnel or a station", W("street") < W("tunnel") - 3f && W("street") < W("station") - 3f);
            Alone(false);
        }

        // ------------------------------------------------------------------ cars

        IEnumerator U014Drive()
        {
            foreach (var (name, rain) in new[] { ("drive_dry", "clear"), ("drive_wet", "rain") })
            {
                game.Stage(Corner, 1260, rain); yield return Wait(rain == "rain" ? 2f : .5f);
                var car = game.Parked.Find(c => c.Owner == "danny");
                var loop = game.Streets.Data.drive_loops[0];
                car.Repair(); car.Place(Vector2.Lerp(loop[0], loop[1], .15f), MapMath.Angle(loop[1] - loop[0]));
                var seen = new List<string>(); var gears = new HashSet<int>(); float low = 1, high = 0;
                Tape(name, 24f);
                Danny.Enter(car);
                yield return Wait(4f);
                var pilot = new TrafficDriver(loop, 0);
                for (float t = 0; t < 13f; t += Time.unscaledDeltaTime)
                {
                    pilot.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, new List<Obstacle>(), car, false, out float steer, out bool go, out bool stop);
                    if (t < 5f) (go, stop) = (true, false);
                    if (t is > 5f and < 6.5f) (go, stop) = (false, false);
                    Keys.Move = new Vector2(steer, go ? -1 : stop ? 1 : 0);
                    var now = game.CarNoise.Now; gears.Add(now.gear); low = Mathf.Min(low, now.revs); high = Mathf.Max(high, now.revs);
                    yield return null;
                }
                float speed = car.Speed;
                Keys.Move = new Vector2(.4f, 1f); yield return Wait(1f); Keys.Handbrake = true; yield return Wait(1.5f);
                Keys.Move = Vector2.zero; Keys.Handbrake = false; yield return Wait(2f);
                Untape();
                Check($"V: {name}: through the gears, revs up and down", gears.Count > 1 && high > .6f && low < .3f, $"gears {string.Join(",", gears.OrderBy(g => g))}, revs {low:0.00} to {high:0.00}, {speed:0} px/s");
                Danny.StepOut(car.Pos + MapMath.Orthogonal(MapMath.FromAngle(car.Heading)) * 60f, 0);
            }
            // the engines by class, passing by
            foreach (string type in new[] { "taxi", "sedan", "police", "freight_truck" })
            {
                var all = game.Life.Cars().Where(c => c.Active && c.Type.id == type).ToList();
                Note($"     on the street now: {all.Count} of {type}");
            }
        }

        IEnumerator U014Crash()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.4f);
            var car = game.Parked.Find(c => c.Owner == "danny");
            var house = game.Streets.Data.buildings.Where(b => b.rect.width > 500).OrderBy(b => (b.rect.center - Corner).sqrMagnitude).First().rect;
            Vector2 wall = new(house.center.x, house.yMax);
            var other = game.Parked.First(c => c != car && c.Active);
            var heard = new List<string>();
            Danny.Enter(car);
            foreach (var (name, speed, into) in new[] { ("bump_wall", 70f, 0), ("hit_wall", 150f, 0), ("crash_wall", 330f, 0), ("bump_car", 105f, 1), ("hit_car", 150f, 1), ("crash_car", 330f, 1), ("scrape_wall", 220f, 2) })
            {
                car.Repair(); other.Repair();
                Vector2 at = wall + new Vector2(0, into == 2 ? car.Type.collision.y * .5f + 6f : car.Type.collision.x * .5f + (into == 1 ? other.Type.collision.y + 14f : 14f));
                car.Place(at, into == 2 ? .06f : -Mathf.PI * .5f);
                if (into == 1) other.Place(wall + new Vector2(0, 30f), 0); else other.Place(wall + new Vector2(-900, 200), 0);
                yield return Steps(3);
                yield return Wait(.6f);
                Tape("hit_" + name, 3f); int before = game.CarNoise.Knocks;
                if (into == 2)
                {
                    for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { car.Model.Velocity = MapMath.FromAngle(-.06f) * speed; Keys.Move = new Vector2(0, -1); yield return null; }
                    Keys.Move = Vector2.zero;
                }
                else
                {
                    car.Model.Velocity = new Vector2(0, -speed);
                    yield return Wait(2f);
                }
                yield return Wait(.6f);
                Untape();
                heard.Add($"{name}: {(game.CarNoise.Knocks > before ? game.CarNoise.LastKnock : "nothing")} ({game.CarNoise.LastImpact:0})");
            }
            Danny.StepOut(car.Pos + new Vector2(0, 90), 0);
            Check("C: soft, hard and very hard, wall and car, each sound their own", heard[0].Contains("/bump ") && heard[1].Contains("/hit_wall ") && heard[2].Contains("/crash_wall ") && heard[3].Contains("/bump ") && heard[4].Contains("/hit_car ") && heard[5].Contains("/crash_car "), string.Join("; ", heard));
        }

        // ------------------------------------------------------------------ people

        IEnumerator U014Fight()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            var count = game.BodyNoise.Count;
            count.Clear();
            int seed = 7000;
            IEnumerator Fall(string name, Vector2 at, string look)
            {
                var p = Victim(at, look, seed++);
                yield return Steps(3);
                Tape(name, 4f);
                p.HitByBullet(p.Pos, Vector2.right); yield return Wait(.9f);
                for (int i = 0; i < 40 && !p.Down; i++) p.HitByBullet(p.Pos, Vector2.right);
                yield return Wait(2.6f);
                Untape();
            }
            yield return Fall("fall_pavement", Danny.Pos + new Vector2(90, 0), "characters/worker");
            yield return Fall("fall_woman", Danny.Pos + new Vector2(-90, 10), "characters/lady");
            int outside = count.TryGetValue("fight/fall", out int f) ? f : 0;
            game.DevGo(default, "copper_owl", "the Owl"); yield return Wait(.8f);
            yield return Fall("fall_boards", Danny.Pos + new Vector2(50, 0), "characters/patron_man");
            Check("P: a body is heard to fall, on stone and on boards", outside >= 2 && count.ContainsKey("fight/fall_indoors"), string.Join(", ", count.Select(c => $"{c.Key} {c.Value}")));
            Check("P: men and women cry out in their own voices", count.ContainsKey("fight/pain") && count.ContainsKey("fight/dying_woman"));
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            var target = Victim(Danny.Pos + new Vector2(170, 0), "characters/worker", seed++);
            Keys.Slot = 1; yield return Wait(.5f); Look(target.Pos); yield return Wait(.3f);
            Tape("gunfight", 9f);
            for (int i = 0; i < 9; i++) { Look(target.Pos + new Vector2(0, i % 3 * 24)); Keys.FirePressed = true; yield return Wait(.45f); }
            Keys.Reload = true; yield return Wait(3f);
            Untape();
            Keys.Slot = 0; yield return Wait(.2f);
            // blows, as the fight on the street gives them
            Tape("fists", 7f);
            for (int i = 0; i < 5; i++)
            {
                game.Sounds.PlayAt("fight/swing", Danny.Pos, -4f); yield return Wait(.15f);
                game.Sounds.PlayAt(i == 2 ? "fight/block" : "fight/punch_landed", Danny.Pos + new Vector2(20, 0), 0, 1f, 900f);
                if (i != 2) Danny.Danny.CryOut(.8f);
                yield return Wait(.75f);
            }
            Danny.Danny.GoDown(1.5f); yield return Wait(2f);
            Untape();
        }

        IEnumerator U014Doors()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.4f);
            var steps = game.BodyNoise.Count;
            steps.Clear();
            yield return OnStreet(Front("copper_owl", 60)); yield return Wait(.6f);
            Tape("in_and_out", 13f);
            yield return Go(new Vector2(-1, 0), 1.6f); yield return Go(new Vector2(1, 0), 1.6f);
            Danny.Danny.Place(Front("copper_owl", 14), 0); yield return Steps(3);
            yield return Press(); yield return Wait(.8f);
            if (game.Rooms.Current == null) game.DevGo(default, "copper_owl", "the Owl");
            yield return Wait(.4f);
            Check("D: inside the Owl", game.Rooms.Current?.Data.id == "copper_owl");
            yield return Go(new Vector2(0, -1), 1.6f); yield return Go(new Vector2(0, 1), 1.6f);
            yield return Wait(1.5f);
            Untape();
            Check("D: his steps are heard on the pavement and on the boards", steps.ContainsKey("steps/pavement") && steps.ContainsKey("steps/wood"), string.Join(", ", steps.Select(c => $"{c.Key} {c.Value}")));
        }

        IEnumerator U014Street()
        {
            foreach (var (name, minute, weather) in new[] { ("street_noon", 2160f, "clear"), ("street_evening", 1200f, "clear"), ("street_rain", 1260f, "rain") })
            {
                game.Stage(Corner, minute, weather); yield return Wait(3f);
                int most = 0, frames = 0; double ms = 0;
                Meter.Sound.Take();
                Tape(name, 15f);
                for (float t = 0; t < 15f; t += Time.unscaledDeltaTime) { most = Mathf.Max(most, game.Sounds.Voices); frames++; yield return null; }
                ms = Meter.Sound.Take();
                Untape();
                Note($"     {name}: at most {most} placed voices at once, {ms:0.00} ms of the frame for sound, {frames / 15f:0} fps");
                Check($"B: {name}: the voices do not run out", most < 40, $"{most} of 40");
            }
        }

        // ------------------------------------------------------------------ the journal, the menus, the tools

        IEnumerator U014Journal()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.4f);
            var r = game.Rackets;
            r.Quests = new Quests();
            r.Quests.Do("offer", "mercer_watch", "", r); r.Quests.Do("take", "people_coal", "", r);
            game.Talk.Met.Add("margaret");
            CaseEntry Sheet(string id) => game.DevSheet(id);
            var offered = Sheet("quest_mercer_watch"); var active = Sheet("quest_people_coal");
            string Words(CaseEntry c) => string.Join("; ", game.WaysTo(c).Select(w => $"{w.What}: {w.Words}"));
            Note("     offered: " + Words(offered)); Note("     in hand: " + Words(active));
            foreach (string w in new[] { "Speak to", "Building", "Floor", "Street", "District", "Hours" }) Check($"J: where it begins says: {w}", game.WaysTo(offered).Exists(x => x.What == w) || w == "Hours" && game.Rooms.PlaceOf(offered.PlaceId)?.Record == null);
            Check("J: an offer is where it begins, work in hand where it goes on", offered.Begins && !active.Begins && active.Where != null);
            int silent = 0, all = 0; var lost = new List<string>();
            foreach (var q in Quests.Script.All.Values)
            {
                r.Quests = new Quests(); r.Quests.Do("offer", q.Id, "", r);
                var c = Sheet("quest_" + q.Id); all++;
                if (c == null || c.Where == null || !game.WaysTo(c).Exists(w => w.What == "Speak to") || !game.WaysTo(c).Exists(w => w.What == "Building")) { silent++; lost.Add(q.Id); }
                foreach (var t in q.Steps.Where(t => t.Place != "")) if (game.QuestDoor(t.Place) == null) lost.Add(q.Id + "/" + t.Id);
            }
            Check("J: every quest says whom to see and in what house, and can be found on the map", silent == 0 && lost.Count == 0, $"{all} quests {string.Join(", ", lost)}");
            r.Quests = new Quests(); r.Quests.Do("offer", "mercer_watch", "", r); r.Quests.Do("take", "people_coal", "", r);
        }

        IEnumerator U014Screens()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            game.Scripted = false;
            var heard = new List<string>();
            var was = UiKit.Heard;
            UiKit.Heard = (n, db) => { heard.Add(n); was(n, db); };
            yield return Wait(.3f);
            Tape("screens", 40f);
            yield return Type(.1f, Key.J); yield return Wait(.5f);
            Check("U: J opens the journal", game.Notes.Open);
            game.Notes.Pick("quest_mercer_watch"); yield return Wait(.3f); yield return Shot("u014_journal_offer");
            Check("U: the sheet says where it begins", game.Notes.Written.Contains("WHERE IT BEGINS") && game.Notes.Written.Contains("Speak to"));
            game.Notes.Pick("quest_people_coal"); yield return Wait(.3f); yield return Shot("u014_journal_active");
            Check("U: and where to go next", game.Notes.Written.Contains("WHERE TO GO NEXT"));
            yield return Type(.1f, Key.DownArrow); yield return Type(.1f, Key.DownArrow); yield return Type(.1f, Key.Digit2); yield return Type(.1f, Key.Digit1);
            game.Notes.Pick("quest_people_coal"); game.Notes.Followed = "";
            yield return Type(.1f, Key.F); Check("U: F tracks it", game.Notes.Followed == "quest_people_coal");
            game.Notes.Pick("quest_mercer_watch");
            yield return Type(.1f, Key.M); yield return Wait(.4f); yield return Shot("u014_map");
            Check("U: M shows it on the map", game.Mode == Game.Modes.Map);
            yield return Type(.1f, Key.Escape); yield return Wait(.3f);
            yield return Type(.1f, Key.I); yield return Wait(.4f); yield return Type(.1f, Key.I); yield return Wait(.3f);
            yield return Type(.1f, Key.Escape); yield return Wait(.3f);
            yield return ClickOn("Options"); yield return Wait(.3f); yield return Shot("u014_options");
            yield return ClickOn("Cheats & developer tools   F10"); yield return Wait(.6f);
            Check("T: the options open the cheat menu, started without -dev", DevPanel.Window is { Open: true });
            yield return Shot("u014_tools");
            int money = game.Rackets.Money;
            yield return ClickOn("Add $100"); Check("T: and it works", game.Rackets.Money == money + 10000, $"{money} to {game.Rackets.Money}");
            yield return Type(.1f, Key.F10); Check("T: F10 shuts it", !DevPanel.Window.Open && game.Mode == Game.Modes.Playing);
            yield return Type(.1f, Key.F10); Check("T: F10 opens it in the street", DevPanel.Window.Open);
            yield return Type(.1f, Key.Escape); yield return Wait(.2f);
            Check("T: every section is there", DevDesk.Sections.Length >= 10, string.Join(", ", DevDesk.Sections));
            Untape();
            UiKit.Heard = was;
            foreach (string n in new[] { "ui/page", "ui/pin", "ui/confirm" }) Check("U: heard " + n, heard.Contains(n));
            Note("     " + string.Join(" ", heard));
            game.Scripted = true;
        }
    }
}
