using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// The people on the pavements round the view, as many and of such kinds as the street and the hour call for.
    /// They come and go only out of sight, or through a door.
    /// </summary>
    public class Crowd
    {
        const int Most = 34, PerStep = 5;
        const float Near = 300f, Gone = 780f, Hide = 90f, Clear = 46f;

        public readonly List<Pedestrian> People = new();
        readonly DistrictData data;
        readonly Transform parent;
        readonly System.Random rng = new(13524);
        Vector2? last;

        public Crowd(DistrictData data, Transform parent) { this.data = data; this.parent = parent; }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        Rect Area(Rect view) => Stress.Ward > 0 ? data.bounds : Map.Grow(view, Near);

        public int Wanted(Rect view, float minute, float rain)
        {
            if (Stress.People + Stress.Ward > 0) return Stress.People + Stress.Ward;
            Rect area = Map.Grow(view, Near);
            float n = 0;
            foreach (var c in data.crowd_chunks)
                if (area.Contains(c.mid)) n += CrowdPlan.PeopleOn(c.length, CrowdPlan.Busy(c.mix, minute, c.alley), rain);
            return Mathf.Min(Most, Mathf.RoundToInt(n));
        }

        public void Update(Rect view, float minute, float rain, Vector2 danny)
        {
            bool jumped = last == null || (last.Value - view.center).magnitude > 1300f;
            if (jumped) Release();
            last = view.center;
            Rect far = Stress.Ward > 0 ? data.bounds : Map.Grow(view, Gone), sight = Map.Grow(view, Hide);
            foreach (var p in People.ToArray())
                if (!sight.Contains(p.Body.Pos) && (!far.Contains(p.Body.Pos) || !p.Body.Active)) Release(p);
            int want = Wanted(view, minute, rain);
            if (People.Count > want + 3)
                foreach (var p in People.ToArray())
                {
                    if (People.Count <= want) break;
                    if (!sight.Contains(p.Body.Pos) && p.Companion == null) Release(p);
                }
            int budget = jumped ? 9999 : PerStep;
            for (int tries = 0; People.Count < want && budget > 0 && tries < (jumped ? 200 + (Stress.People + Stress.Ward) * 10 : 40); tries++)
                budget -= Mathf.Max(1, Spawn(view, minute, rain, jumped, danny));
        }

        int Spawn(Rect view, float minute, float rain, bool anywhere, Vector2 danny)
        {
            Rect area = Area(view), sight = Map.Grow(view, Hide);
            ChunkData chunk = null;
            float total = 0;
            foreach (var c in data.crowd_chunks)
            {
                if (!area.Contains(c.mid)) continue;
                float w = CrowdPlan.PeopleOn(c.length, CrowdPlan.Busy(c.mix, minute, c.alley), rain);
                total += w;
                if (w > 0 && rng.NextDouble() * total < w) chunk = c;   // one pass, each by its weight
            }
            if (chunk == null) return 0;
            var lane = data.crowd_lanes[chunk.lane];
            var pts = lane.points;
            int i = rng.Next(chunk.from, chunk.to + 1);
            Vector2 at = pts[i];
            string kind = CrowdPlan.Pick(rng, CrowdPlan.KindWeights(chunk.zone, minute, chunk.alley, rain));
            if (kind == "visit") return VisitDoor(view, minute, chunk, at);
            if ((!anywhere && sight.Contains(at)) || (at - danny).magnitude < 120f) return 0;
            string look = CrowdPlan.LookFor(rng, chunk.zone, chunk.alley, minute);
            string[] lines = CrowdPlan.LinesFor(rng, chunk.zone, chunk.alley, rain);
            int way = rng.Next(2) == 0 ? 1 : -1;
            switch (kind)
            {
                case "couple":
                    var him = Make(look is "characters/patron_woman" or "characters/lady" ? "characters/patron_man" : look, pts, at, "stroll", 0, null);
                    var her = Make(chunk.zone == "nightlife" || CrowdPlan.HourOf(minute) >= 19 ? "characters/patron_woman" : "characters/lady", pts, at + new Vector2(10, 6), "stroll", 0, lines);
                    her.Companion = him;
                    him.Pair = her;
                    her.Pair = him;
                    him.Brain.Dir = way;
                    return 2;
                case "group":
                case "wait":
                case "lean":
                    Vector2 inward = lane.inward[i], along = (pts[Mathf.Min(i + 1, pts.Length - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                    if (along == Vector2.zero) return 0;
                    Vector2 spot = inward != Vector2.zero ? at + inward * (CrowdPlan.WallInset - CrowdPlan.Inset) : at + MapMath.Orthogonal(along) * 8f;
                    if (!IsClear(spot)) return 0;
                    Vector2 outTo = inward != Vector2.zero ? -inward : MapMath.Orthogonal(along);
                    if (kind != "group")
                    {
                        Vector2 face = kind == "wait" ? MapMath.Rotate(outTo, R(-.5f, .5f)) : MapMath.Rotate(along, R(-.3f, .3f)) * way;
                        Make(look, new[] { spot }, spot, "stand", MapMath.Angle(face), lines);
                        return 1;
                    }
                    var spots = rng.NextDouble() < .65 ? new[] { spot - along * 11f, spot + along * 11f } : new[] { spot - along * 15f, spot + along * 15f, spot + outTo * 15f };
                    Vector2 centre = spot + outTo * 4f;
                    int made = 0;
                    foreach (var s in spots)
                        Make(made++ == 0 ? look : CrowdPlan.LookFor(rng, chunk.zone, chunk.alley, minute), new[] { s }, s, "stand", MapMath.Angle(centre - s), lines);
                    return made;
                case "carry":
                    int j = Mathf.Clamp(i + rng.Next(3, 7) * way, 0, pts.Length - 1);
                    if (j == i) return 0;
                    Make("characters/worker", new[] { pts[i], pts[j] }, at, "carry", 0, null).Brain.Carrying = rng.Next(2) == 0;
                    return 1;
                default:
                    var p = Make(look, pts, at, kind, 0, kind == "brisk" ? null : lines);
                    p.Brain.Dir = way;
                    p.Brain.Index = Mathf.Clamp(i + way, 0, pts.Length - 1);
                    return 1;
            }
        }

        /// <summary>Going in or coming out at a business that is open.</summary>
        int VisitDoor(Rect view, float minute, ChunkData chunk, Vector2 at)
        {
            CrowdDoorData best = null;
            float bestD = 260f;
            foreach (var d in data.crowd_doors)
            {
                if (d.hours is { Length: 2 } && (minute < d.hours[0] || minute >= d.hours[1])) continue;
                float dist = (d.pos - at).magnitude;
                if (dist < bestD) { bestD = dist; best = d; }
            }
            if (best == null) return 0;
            string look = CrowdPlan.LookFor(rng, chunk.zone, false, minute);
            if (rng.Next(2) == 0 && !Map.Grow(view, Hide).Contains(at))
            {
                var p = Make(look, new[] { at, best.pos }, at, "stroll", 0, null);
                p.Brain.Index = 1;
                p.Visit = best.pos;
                return 1;
            }
            var pts = data.crowd_lanes[chunk.lane].points;
            int nearest = 0;
            for (int k = 1; k < pts.Length; k++) if ((pts[k] - best.pos).sqrMagnitude < (pts[nearest] - best.pos).sqrMagnitude) nearest = k;
            var route = new List<Vector2> { best.pos };
            int step = rng.Next(2) == 0 ? 1 : -1;
            for (int k = nearest; k >= 0 && k < pts.Length; k += step) route.Add(pts[k]);
            if (route.Count < 3) return 0;
            Make(look, route.ToArray(), best.pos, "stroll", 0, null).Brain.Index = 1;
            return 1;
        }

        bool IsClear(Vector2 p)
        {
            foreach (var c in data.crowd_keep_clear) if ((c - p).sqrMagnitude < Clear * Clear) return false;
            foreach (var o in People) if (o.Brain.Kind == "stand" && (o.Body.Pos - p).sqrMagnitude < 14f * 14f) return false;
            return true;
        }

        Pedestrian Make(string look, Vector2[] route, Vector2 at, string kind, float face, string[] lines)
        {
            var p = new Pedestrian(parent, new WalkerData { look = look, kind = kind, face = face, lines = lines }, route, at, 9000 + rng.Next(100000));
            People.Add(p);
            return p;
        }

        public void Tick()
        {
            foreach (var p in People)
                if (p.Visit != null && p.Body.Active && !p.Body.Down && (p.Body.Pos - p.Visit.Value).magnitude < 9f) p.Body.Active = false;   // gone in
        }

        void Release(Pedestrian p)
        {
            if (!People.Remove(p)) return;
            p.Body.Destroy();
            if (p.Pair != null) Release(p.Pair);
        }

        public void Release()
        {
            foreach (var p in People) p.Body.Destroy();
            People.Clear();
            last = null;
        }
    }
}
