using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// The people of the ward and their hours. Everyone exists all night: on the pavements, as many and of such kinds
    /// as the street and the hour call for, or indoors. They go in and come out only out of sight, or through a door.
    /// Who they are stays with them; where they walk while nobody looks is Population's business.
    /// </summary>
    public sealed class Residents : IDisposable
    {
        public const float Hide = 90f;
        const float Cell = 1000f, Clear = 46f;
        static readonly float[] Pace = { 46f, 70f, 30f, 58f, 0f };

        public readonly Population People;
        /// <summary>Somebody steps out of a door: give them a body if that is near Danny.</summary>
        public Action<int, Vector2> CameOut;
        /// <summary>The street is too full: may this one, who has a body, leave it? Answers whether they did.</summary>
        public Func<int, bool> Dismiss;
        /// <summary>How many times the ward's natural crowd (1 in the game).</summary>
        public float Scale = 1f;
        public int OnStreet { get; private set; }

        readonly DistrictData data;
        readonly System.Random rng = new(13524);
        readonly Dictionary<int, BodyCondition> hurt = new();
        readonly List<int>[] indoors = new List<int>[CrowdPlan.AllLooks.Length];
        readonly List<ChunkData>[] cells;
        readonly float[] dither;
        readonly int[] have, target;
        readonly int cols;
        readonly float peak;
        string[][] lines = new string[0][];
        int[] seeds = new int[0];

        public Residents(DistrictData data)
        {
            this.data = data;
            People = new Population(Array.ConvertAll(data.crowd_lanes, l => l.points), data.crowd_turns);
            for (int i = 0; i < indoors.Length; i++) indoors[i] = new List<int>();
            cols = Mathf.CeilToInt(data.bounds.width / Cell);
            int n = cols * Mathf.CeilToInt(data.bounds.height / Cell);
            cells = new List<ChunkData>[n];
            dither = new float[n];
            have = new int[n];
            target = new int[n];
            for (int i = 0; i < n; i++) cells[i] = new List<ChunkData>();
            foreach (var c in data.crowd_chunks) cells[CellOf(c.mid)].Add(c);
            for (int h = 0; h < 24; h++) peak = Mathf.Max(peak, Natural(data.bounds, h * 60f, 0));
        }

        int CellOf(Vector2 p) => Mathf.Clamp((int)((p.y - data.bounds.yMin) / Cell), 0, cells.Length / cols - 1) * cols + Mathf.Clamp((int)((p.x - data.bounds.xMin) / Cell), 0, cols - 1);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        static float Weight(ChunkData c, float minute, float rain) => CrowdPlan.PeopleOn(c.length, CrowdPlan.Busy(c.mix, minute, c.alley), rain);

        /// <summary>How many people this part of the map calls for at this hour, at the ward's natural density.</summary>
        public float Natural(Rect area, float minute, float rain)
        {
            float n = 0;
            foreach (var c in data.crowd_chunks) if (area.Contains(c.mid)) n += Weight(c, minute, rain);
            return n;
        }

        public string[] LinesOf(int who) => lines[who];
        public int SeedOf(int who) => seeds[who];
        public BodyCondition HurtOf(int who) => hurt.TryGetValue(who, out var c) ? c : null;

        // ------------------------------------------------------------------ the night

        /// <summary>A night begins: everybody somewhere sensible for the hour.</summary>
        public void Begin(Rect view, float minute, float rain, Vector2 danny)
        {
            int n = Mathf.CeilToInt(peak * Scale * 1.5f) + 60;
            People.Resize(n);
            var all = People.All;
            lines = new string[n][];
            seeds = new int[n];
            hurt.Clear();
            foreach (var l in indoors) l.Clear();
            for (int i = 0; i < n; i++)
            {
                var c = data.crowd_chunks[rng.Next(data.crowd_chunks.Length)];
                int look = Mathf.Max(0, Array.IndexOf(CrowdPlan.AllLooks, CrowdPlan.LookFor(rng, c.zone, c.alley, rng.Next(24) * 60f)));
                all[i] = new Citizen { Pos = c.mid, Look = (byte)look, Partner = -1, Door = -1, Dice = (uint)rng.Next(1, int.MaxValue) };
                seeds[i] = 9000 + rng.Next(100000);
                indoors[look].Add(i);
            }
            for (int i = 0; i < dither.Length; i++) dither[i] = (float)rng.NextDouble();
            Balance(view, minute, rain, danny, true);
        }

        /// <summary>The hour moves on: some go in, others come out, street by street.</summary>
        public void Balance(Rect view, float minute, float rain, Vector2 danny, bool anywhere = false)
        {
            var all = People.All;
            Array.Clear(have, 0, have.Length);
            OnStreet = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var c = all[i];
                if (!c.OnStreet) continue;
                have[CellOf(c.Pos)]++;
                OnStreet++;
            }
            bool crowded = false;
            for (int k = 0; k < cells.Length; k++)
            {
                float want = 0;
                foreach (var c in cells[k]) want += Weight(c, minute, rain);
                target[k] = Mathf.FloorToInt(want * Scale + dither[k]);
                crowded |= TooMany(k);
            }
            if (crowded) SendIn(view);
            for (int k = 0; k < cells.Length; k++)
            {
                int missing = target[k] - have[k];
                if (missing <= 0 || cells[k].Count == 0) continue;
                if (!anywhere) missing = Mathf.Min(missing, 5 + missing / 4);
                for (int tries = missing * 4 + 8; tries > 0 && missing > 0; tries--)
                {
                    int came = ComeOut(k, view, minute, rain, danny, anywhere);
                    missing -= came;
                    OnStreet += came;
                }
            }
        }

        bool TooMany(int k) => have[k] > target[k] + Mathf.Max(3, target[k] / 8);

        void SendIn(Rect view)
        {
            Rect sight = Map.Grow(view, Hide);
            int n = People.Count, from = rng.Next(n);
            Span<bool> full = stackalloc bool[have.Length];
            for (int k = 0; k < have.Length; k++) full[k] = TooMany(k);
            for (int j = 0; j < n; j++)
            {
                int i = (from + j) % n;
                var c = People.All[i];
                if (!c.OnStreet) continue;
                int k = CellOf(c.Pos), gone = c.Partner >= 0 ? 2 : 1;
                if (!full[k] || have[k] <= target[k]) continue;
                if (c.Doing == Doing.Near) { if (!Dismiss(i)) continue; }
                else if (sight.Contains(c.Pos)) continue;
                else if (c.Partner >= 0 && People.All[c.Partner].Doing == Doing.Near) continue;
                else GoIn(i);
                have[k] -= gone;
                OnStreet -= gone;
            }
        }

        /// <summary>Off the street, with whoever is on their arm.</summary>
        public void GoIn(int i)
        {
            var all = People.All;
            var c = all[i];
            if (!c.OnStreet) return;
            int other = c.Partner;
            c.Doing = Doing.Indoors;
            c.Partner = c.Door = -1;
            c.Rest = 0;
            all[i] = c;
            indoors[c.Look].Add(i);
            if (other >= 0) GoIn(other);
        }

        /// <summary>Carried off; nobody sees them again tonight.</summary>
        public void Lose(int i)
        {
            var all = People.All;
            var c = all[i];
            int other = c.Partner;
            c.Doing = Doing.Gone;
            c.Partner = -1;
            all[i] = c;
            if (other < 0) return;
            var o = all[other];
            o.Partner = -1;
            if (o.Doing == Doing.ArmInArm) o.Doing = Doing.Walking;
            all[other] = o;
        }

        /// <summary>Their wounds, for when they are met again.</summary>
        public void Remember(int i, BodyCondition c)
        {
            if (c.Total == 0) { hurt.Remove(i); return; }
            if (!hurt.TryGetValue(i, out var mine)) hurt[i] = mine = new BodyCondition();
            mine.CopyFrom(c);
        }

        // ------------------------------------------------------------------ coming out

        /// <summary>Somebody of this kind who is at home, the nearest of a few.</summary>
        int Take(string look, Vector2 near)
        {
            int first = Mathf.Max(0, Array.IndexOf(CrowdPlan.AllLooks, look));
            for (int k = 0; k < indoors.Length; k++)
            {
                var list = indoors[(first + k) % indoors.Length];
                if (list.Count == 0) continue;
                int best = 0;
                float bestD = float.MaxValue;
                for (int t = 0; t < 6; t++)
                {
                    int at = rng.Next(list.Count);
                    float d = (People.All[list[at]].Pos - near).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = at; }
                }
                int who = list[best];
                list[best] = list[^1];
                list.RemoveAt(list.Count - 1);
                return who;
            }
            return -1;
        }

        int Put(string look, Vector2 pos, Doing doing, Gait gait, string[] says, ChunkData chunk, int lo, int hi, int at, int dir)
        {
            int i = Take(look, pos);
            if (i < 0) return -1;
            var all = People.All;
            var c = all[i];
            c.Pos = pos;
            c.Doing = doing;
            c.Gait = gait;
            c.Speed = Pace[(int)gait];
            c.Lane = chunk.lane;
            c.Lo = lo;
            c.Hi = hi;
            c.At = at;
            c.Dir = (sbyte)dir;
            c.Rest = 0;
            c.Partner = c.Door = -1;
            c.Carrying = false;
            all[i] = c;
            lines[i] = says;
            return i;
        }

        int ComeOut(int cell, Rect view, float minute, float rain, Vector2 danny, bool anywhere)
        {
            ChunkData chunk = null;
            float total = 0;
            foreach (var c in cells[cell])
            {
                float w = Weight(c, minute, rain);
                total += w;
                if (w > 0 && rng.NextDouble() * total < w) chunk = c;   // one pass, each by its weight
            }
            if (chunk == null) return 0;
            var all = People.All;
            var lane = data.crowd_lanes[chunk.lane];
            var pts = lane.points;
            int i = rng.Next(chunk.from, chunk.to + 1), last = pts.Length - 1;
            Vector2 at = pts[i];
            bool seen = !anywhere && Map.Grow(view, Hide).Contains(at);
            string kind = CrowdPlan.Pick(rng, CrowdPlan.KindWeights(chunk.zone, minute, chunk.alley, rain));
            int way = rng.Next(2) == 0 ? 1 : -1, door = -1;
            if (kind == "visit")
            {
                door = DoorNear(at, minute, 260f);
                if (door < 0) return 0;
                if (seen || rng.Next(2) == 0) return FromDoor(door, chunk, minute);
                kind = "stroll";   // on their way to it
            }
            if (seen || (at - danny).magnitude < 120f) return 0;
            string look = CrowdPlan.LookFor(rng, chunk.zone, chunk.alley, minute);
            string[] says = CrowdPlan.LinesFor(rng, chunk.zone, chunk.alley, rain);
            switch (kind)
            {
                case "couple":
                    int him = Put(look is "characters/patron_woman" or "characters/lady" ? "characters/patron_man" : look, at, Doing.Walking, Gait.Stroll, null, chunk, 0, last, i, way);
                    if (him < 0) return 0;
                    int her = Put(chunk.zone == "nightlife" || CrowdPlan.HourOf(minute) >= 19 ? "characters/patron_woman" : "characters/lady", at, Doing.ArmInArm, Gait.Stroll, says, chunk, 0, last, i, way);
                    if (her < 0) return 1;
                    var x = all[him];
                    var y = all[her];
                    x.Partner = her;
                    y.Partner = him;
                    all[him] = x;
                    all[her] = y;
                    return 2;
                case "group":
                case "wait":
                case "lean":
                    Vector2 inward = lane.inward[i], along = (pts[Mathf.Min(i + 1, last)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                    if (along == Vector2.zero) return 0;
                    Vector2 spot = inward != Vector2.zero ? at + inward * CrowdPlan.ToWall : at + MapMath.Orthogonal(along) * 8f;
                    if (!IsClear(spot)) return 0;
                    Vector2 outTo = inward != Vector2.zero ? -inward : MapMath.Orthogonal(along);
                    if (kind != "group")
                    {
                        Vector2 face = kind == "wait" ? MapMath.Rotate(outTo, R(-.5f, .5f)) : MapMath.Rotate(along, R(-.3f, .3f)) * way;
                        return Stand(look, spot, MapMath.Angle(face), says, chunk, i);
                    }
                    Vector2 centre = spot + outTo * 4f;
                    bool two = rng.NextDouble() < .65;
                    int made = 0;
                    for (int k = 0; k < (two ? 2 : 3); k++)
                    {
                        Vector2 s = k == 2 ? spot + outTo * 15f : spot + along * ((two ? 11f : 15f) * (k * 2 - 1));
                        made += Stand(k == 0 ? look : CrowdPlan.LookFor(rng, chunk.zone, chunk.alley, minute), s, MapMath.Angle(centre - s), says, chunk, i);
                    }
                    return made;
                case "queue":
                {
                    // a line along the wall by an open door, facing it: the Owl at ten, the grocer's at six
                    int open = DoorNear(at, minute, 220f);
                    Vector2 wall = lane.inward[i];
                    if (open < 0 || wall == Vector2.zero) return 0;
                    Vector2 entrance = data.crowd_doors[open].pos, line = MapMath.Orthogonal(wall);
                    float side = Vector2.Dot(at - entrance, line) >= 0 ? 1f : -1f;
                    Vector2 first = MapMath.ClosestOnSegment(entrance, at - line * 400f, at + line * 400f) + wall * CrowdPlan.ToWall + line * side * 30f;
                    int n = rng.Next(3, 6), lined = 0;
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 s = first + line * side * (22f * k) + wall * R(-2f, 2f);
                        if (!IsClear(s)) break;
                        lined += Stand(CrowdPlan.LookFor(rng, chunk.zone, false, minute), s, MapMath.Angle(-line * side + wall * .3f), k == 0 ? says : null, chunk, i);
                    }
                    return lined;
                }
                case "kerb":
                {
                    // at the kerb, looking along the street or across it: a news vendor by day, a smoker after dark
                    Vector2 wall = lane.inward[i], kerb = wall != Vector2.zero ? -wall : Vector2.zero;
                    if (kerb == Vector2.zero) return 0;
                    Vector2 s = at + kerb * (CrowdPlan.ToWall * .8f);
                    if (!IsClear(s)) return 0;
                    bool vendor = CrowdPlan.HourOf(minute) is >= 7 and < 19 && rng.NextDouble() < .5;
                    return Stand(vendor ? "characters/grocer" : look, s, MapMath.Angle(vendor ? wall : MapMath.Rotate(kerb, R(-1.2f, 1.2f))), says, chunk, i);
                }
                case "carry":
                    int j = Mathf.Clamp(i + rng.Next(3, 7) * way, 0, last);
                    if (j == i) return 0;
                    int carrier = Put("characters/worker", at, Doing.Walking, Gait.Carry, null, chunk, Mathf.Min(i, j), Mathf.Max(i, j), i, way);
                    if (carrier < 0) return 0;
                    var c = all[carrier];
                    c.Carrying = rng.Next(2) == 0;
                    all[carrier] = c;
                    return 1;
                default:
                    var gait = kind == "brisk" ? Gait.Brisk : kind == "drunk" ? Gait.Drunk : Gait.Stroll;
                    int who = Put(look, at, Doing.Walking, gait, kind == "brisk" ? null : says, chunk, 0, last, i, way);
                    if (who < 0) return 0;
                    var v = all[who];
                    v.Door = door;
                    all[who] = v;
                    return 1;
            }
        }

        int Stand(string look, Vector2 spot, float face, string[] says, ChunkData chunk, int at)
        {
            int i = Put(look, spot, Doing.Standing, Gait.Stand, says, chunk, 0, data.crowd_lanes[chunk.lane].points.Length - 1, at, 1);
            if (i < 0) return 0;
            var all = People.All;
            var c = all[i];
            c.Face = face;
            all[i] = c;
            return 1;
        }

        /// <summary>The nearest business that is open, or -1.</summary>
        public int DoorNear(Vector2 at, float minute, float reach)
        {
            int best = -1;
            for (int d = 0; d < data.crowd_doors.Length; d++)
            {
                var door = data.crowd_doors[d];
                if (door.hours is { Length: 2 } && (minute < door.hours[0] || minute >= door.hours[1])) continue;
                float dist = (door.pos - at).magnitude;
                if (dist < reach) { reach = dist; best = d; }
            }
            return best;
        }

        int FromDoor(int door, ChunkData chunk, float minute)
        {
            Vector2 pos = data.crowd_doors[door].pos;
            int last = data.crowd_lanes[chunk.lane].points.Length - 1, at = Mathf.RoundToInt(People.Nearest(chunk.lane, pos)), way = rng.Next(2) == 0 ? 1 : -1;
            if (at + way < 1 || at + way > last - 1) return 0;
            int i = Put(CrowdPlan.LookFor(rng, chunk.zone, false, minute), pos, Doing.Walking, Gait.Stroll, null, chunk, 0, last, at, way);
            if (i < 0) return 0;
            CameOut(i, pos);
            return 1;
        }

        bool IsClear(Vector2 p)
        {
            foreach (var c in data.crowd_keep_clear) if ((c - p).sqrMagnitude < Clear * Clear) return false;
            foreach (var o in People.All) if (o.Gait == Gait.Stand && o.OnStreet && (o.Pos - p).sqrMagnitude < 14f * 14f) return false;
            return true;
        }

        public void Dispose() => People.Dispose();
    }
}
