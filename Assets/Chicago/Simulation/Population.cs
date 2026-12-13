using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>What a resident is doing. Near: they have a body on the street and the crowd moves them.</summary>
    public enum Doing : byte { Indoors, Walking, Standing, ArmInArm, Near, Gone }

    public enum Gait : byte { Stroll, Brisk, Drunk, Carry, Stand }

    /// <summary>One resident as a few plain numbers: enough to carry on their evening while nobody looks.</summary>
    public struct Citizen
    {
        public Vector2 Pos;
        public float At, Speed, Rest, Face;   // At: how far along the lane, in its points
        public int Lane, Lo, Hi, Partner, Door;
        public uint Dice;
        public sbyte Dir;
        public Doing Doing;
        public Gait Gait;
        public byte Look;
        public bool Carrying;

        public bool OnStreet => Doing is not (Doing.Indoors or Doing.Gone);
    }

    /// <summary>A vehicle of the ward's traffic out of sight: how far round its loop, and how fast.</summary>
    public struct Vehicle
    {
        public Vector2 Pos;
        public float S, Speed, Heading;
        public int Loop, Ahead;   // Ahead: the next one round the same loop; they never overtake
        public bool On, Near, Held;
    }

    /// <summary>Lines of points laid end to end, for jobs.</summary>
    public struct Paths : IDisposable
    {
        public NativeArray<Vector2> Points;
        public NativeArray<float> Along;   // distance from the line's start
        public NativeArray<int> Start;     // one more than there are lines

        public Paths(IReadOnlyList<Vector2[]> lines, bool closed)
        {
            int n = 0;
            foreach (var l in lines) n += l.Length + (closed ? 1 : 0);
            Points = new NativeArray<Vector2>(n, Allocator.Persistent);
            Along = new NativeArray<float>(n, Allocator.Persistent);
            Start = new NativeArray<int>(lines.Count + 1, Allocator.Persistent);
            int k = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                Start[i] = k;
                int count = lines[i].Length + (closed ? 1 : 0);
                for (int j = 0; j < count; j++, k++)
                {
                    Points[k] = lines[i][j % lines[i].Length];
                    Along[k] = j == 0 ? 0 : Along[k - 1] + (Points[k] - Points[k - 1]).magnitude;
                }
            }
            Start[lines.Count] = k;
        }

        public int Count(int line) => Start[line + 1] - Start[line];
        public float Length(int line) => Along[Start[line + 1] - 1];

        public void Dispose() { Points.Dispose(); Along.Dispose(); Start.Dispose(); }
    }

    /// <summary>
    /// The people of a district who are out of sight, however many: plain arrays walked by Burst a few times a second.
    /// No scene objects, no physics. A slice goes forward on every step, so the cost is even.
    /// </summary>
    public sealed class Population : IDisposable
    {
        /// <summary>Everyone is brought up to date once in this many steps (a quarter of a second).</summary>
        public const int Slices = 15;
        /// <summary>The same jobs as Burst code, or as ordinary C# to compare.</summary>
        public static bool UseBurst = true;

        public NativeArray<Citizen> All;
        public readonly Paths Lanes;
        NativeArray<int> found, counted;
        int slice;

        public Population(IReadOnlyList<Vector2[]> lanes) { Lanes = new Paths(lanes, false); counted = new NativeArray<int>(1, Allocator.Persistent); }

        public int Count => All.IsCreated ? All.Length : 0;

        public void Resize(int people)
        {
            if (All.IsCreated) { All.Dispose(); found.Dispose(); }
            All = new NativeArray<Citizen>(people, Allocator.Persistent);
            found = new NativeArray<int>(people, Allocator.Persistent);
        }

        public Vector2 PointAt(int lane, float at)
        {
            int s = Lanes.Start[lane], i = Mathf.Clamp((int)at, 0, Lanes.Count(lane) - 2);
            return Vector2.Lerp(Lanes.Points[s + i], Lanes.Points[s + i + 1], at - i);
        }

        /// <summary>Where along a lane a point lies nearest, in lane points.</summary>
        public float Nearest(int lane, Vector2 p)
        {
            int s = Lanes.Start[lane], n = Lanes.Count(lane);
            float best = float.MaxValue, at = 0;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = Lanes.Points[s + i], ab = Lanes.Points[s + i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)), d = (a + ab * t - p).sqrMagnitude;
                if (d < best) { best = d; at = i + t; }
            }
            return at;
        }

        /// <summary>One step of the simulation: the next slice of people lives a quarter of a second.</summary>
        public void Step(float dt)
        {
            if (Count == 0) return;
            int from = (int)((long)Count * slice / Slices), to = (int)((long)Count * (slice + 1) / Slices);
            slice = (slice + 1) % Slices;
            var job = new WalkJob { People = All, Points = Lanes.Points, Along = Lanes.Along, Start = Lanes.Start, From = from, To = to, Dt = dt * Slices };
            // straight away on this thread: handing so little work to another would cost more than doing it
            if (UseBurst) job.Run();
            else job.Execute();
        }

        /// <summary>Everyone out of sight who is inside this part of the map but not inside the other.</summary>
        public NativeSlice<int> Within(Rect area, Rect but)
        {
            if (Count == 0) return default;
            var job = new FindJob { People = All, Area = area, But = but, Found = found, Counted = counted };
            if (UseBurst) job.Run();
            else job.Execute();
            return new NativeSlice<int>(found, 0, counted[0]);
        }

        public void Dispose()
        {
            if (All.IsCreated) { All.Dispose(); found.Dispose(); }
            Lanes.Dispose();
            counted.Dispose();
        }

        [BurstCompile]
        struct WalkJob : IJob
        {
            public NativeArray<Citizen> People;
            [ReadOnly] public NativeArray<Vector2> Points;
            [ReadOnly] public NativeArray<float> Along;
            [ReadOnly] public NativeArray<int> Start;
            public int From, To;
            public float Dt;

            public void Execute()
            {
                for (int i = From; i < To; i++)
                {
                    var c = People[i];
                    if (c.Doing == Doing.Walking) Walk(ref c);
                    else if (c.Doing == Doing.ArmInArm) { var p = People[c.Partner]; c.Pos = p.Pos; c.Lane = p.Lane; c.At = p.At; c.Dir = p.Dir; }
                    else continue;
                    People[i] = c;
                }
            }

            void Walk(ref Citizen c)
            {
                if (c.Rest > 0) { c.Rest -= Dt; return; }
                int s = Start[c.Lane], k = s + Mathf.Clamp((int)c.At, c.Lo, c.Hi - 1);
                float piece = Mathf.Max(Along[k + 1] - Along[k], 1f);
                c.At += c.Dir * c.Speed * Dt / piece;
                c.Dice = c.Dice * 1664525u + 1013904223u;
                float roll = (c.Dice >> 8) / 16777216f;
                if (c.At <= c.Lo || c.At >= c.Hi)
                {
                    bool first = c.At <= c.Lo;
                    c.At = Mathf.Clamp(c.At, c.Lo, c.Hi);
                    c.Dir = (sbyte)(first ? 1 : -1);
                    if (c.Gait == Gait.Carry) c.Carrying = first;
                    c.Rest = c.Gait == Gait.Carry ? 2f + 1.5f * roll : 1f + 1.5f * roll;
                }
                else if (roll < (c.Gait == Gait.Drunk ? .36f : c.Gait == Gait.Carry ? 0 : .09f) * Dt) c.Rest = 1.5f + roll * 10f;   // as often as they stop in sight
                int j = s + Mathf.Clamp((int)c.At, c.Lo, c.Hi - 1);
                c.Pos = Vector2.Lerp(Points[j], Points[j + 1], c.At - (j - s));
            }
        }

        [BurstCompile]
        struct FindJob : IJob
        {
            [ReadOnly] public NativeArray<Citizen> People;
            public Rect Area, But;
            [WriteOnly] public NativeArray<int> Found;
            public NativeArray<int> Counted;

            public void Execute()
            {
                int n = 0;
                for (int i = 0; i < People.Length; i++)
                {
                    var c = People[i];
                    if (c.Doing is not (Doing.Walking or Doing.Standing)) continue;
                    if (Area.Contains(c.Pos) && !But.Contains(c.Pos)) Found[n++] = i;
                }
                Counted[0] = n;
            }
        }
    }

    /// <summary>The traffic out of sight: cars keep their order and their distance round the ward's loops.</summary>
    public sealed class Roads : IDisposable
    {
        const float Cruise = 155f, TurnSpeed = 72f, CornerSlowdown = 150f, Gap = 112f;   // as TrafficDriver drives in sight
        public NativeArray<Vehicle> All;
        public readonly Paths Loops;

        public Roads(IReadOnlyList<Vector2[]> loops) => Loops = new Paths(loops, true);

        public void Resize(int cars)
        {
            if (All.IsCreated) All.Dispose();
            All = new NativeArray<Vehicle>(cars, Allocator.Persistent);
        }

        /// <summary>Who drives behind whom, once their places are set.</summary>
        public void Order()
        {
            for (int loop = 0; loop < Loops.Start.Length - 1; loop++)
            {
                var on = new List<int>();
                for (int i = 0; i < All.Length; i++) if (All[i].Loop == loop) on.Add(i);
                on.Sort((a, b) => All[a].S.CompareTo(All[b].S));
                for (int k = 0; k < on.Count; k++) { var v = All[on[k]]; v.Ahead = on[(k + 1) % on.Count]; All[on[k]] = v; }
            }
        }

        public void Step(float dt)
        {
            if (!All.IsCreated || All.Length == 0) return;
            var job = new DriveJob { Cars = All, Points = Loops.Points, Along = Loops.Along, Start = Loops.Start, Dt = dt };
            if (Population.UseBurst) job.Run();
            else job.Execute();
        }

        /// <summary>The piece of a loop a distance falls on.</summary>
        public int Piece(int loop, float s)
        {
            int from = Loops.Start[loop], n = Loops.Count(loop), k = 0;
            while (k < n - 2 && Loops.Along[from + k + 1] <= s) k++;
            return k;
        }

        public float Distance(int loop, int piece, Vector2 p)
        {
            int k = Loops.Start[loop] + piece;
            return Loops.Along[k] + (MapMath.ClosestOnSegment(p, Loops.Points[k], Loops.Points[k + 1]) - Loops.Points[k]).magnitude;
        }

        public void Dispose() { if (All.IsCreated) All.Dispose(); Loops.Dispose(); }

        [BurstCompile]
        struct DriveJob : IJob
        {
            public NativeArray<Vehicle> Cars;
            [ReadOnly] public NativeArray<Vector2> Points;
            [ReadOnly] public NativeArray<float> Along;
            [ReadOnly] public NativeArray<int> Start;
            public float Dt;

            public void Execute()
            {
                for (int i = 0; i < Cars.Length; i++)
                {
                    var v = Cars[i];
                    if (!v.On || v.Near) continue;
                    int from = Start[v.Loop], last = Start[v.Loop + 1] - 1, k = from;
                    float length = Along[last];
                    while (k < last - 1 && Along[k + 1] <= v.S) k++;
                    float corner = Along[k + 1] - v.S, want = Mathf.Lerp(TurnSpeed, Cruise, Mathf.Clamp01(corner / CornerSlowdown));
                    int a = v.Ahead;
                    for (int tries = 0; tries < Cars.Length && a != i && !Cars[a].On; tries++) a = Cars[a].Ahead;
                    if (a != i)
                    {
                        float gap = Mathf.Repeat(Cars[a].S - v.S, length) - Gap;
                        want = Mathf.Min(want, Mathf.Sqrt(Mathf.Max(0, 2f * TrafficDriver.PlanBrake * gap)));
                        want = Mathf.Min(want, Mathf.Max(0, gap) / Dt);
                    }
                    if (v.Held) want = 0;
                    v.Speed = want < v.Speed ? want : Mathf.MoveTowards(v.Speed, want, 95f * Dt);
                    v.S = Mathf.Repeat(v.S + v.Speed * Dt, length);
                    while (k < last - 1 && Along[k + 1] <= v.S) k++;
                    if (v.S < Along[k]) k = from;
                    Vector2 d = Points[k + 1] - Points[k];
                    v.Pos = Points[k] + d * ((v.S - Along[k]) / Mathf.Max(Along[k + 1] - Along[k], 1f));
                    v.Heading = Mathf.Atan2(d.y, d.x);
                    Cars[i] = v;
                }
            }
        }
    }
}
