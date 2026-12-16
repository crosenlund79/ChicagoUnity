using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>Something a driver must not run into.</summary>
    public struct Obstacle { public Vector2 Pos; public float Radius; public object Owner; }

    /// <summary>Drives a car round a loop of streets: keeps its lane, slows for corners, stops for what is ahead.</summary>
    public class TrafficDriver
    {
        /// <summary>U002.5: how much larger the cars are than the original's, and how much faster they go.</summary>
        public static float Size = 1f, Pace = 1f;
        public static float PlanBrake => 170f * Pace;
        static float Cruise => 155f * Pace;
        static float TurnSpeed => 72f * Pace;
        static float CornerSlowdown => 150f * Size;
        public static float Clearance => 21f * Size;
        static float StopGap => 26f * Size;
        static float Nose => 38f * Size;
        /// <summary>How far ahead a driver looks at a standstill.</summary>
        public static float Look => 90f * Size;

        public readonly Vector2[] Route;
        public int Next;
        /// <summary>U002.5: how far left of the lane the driver steers for now (going round a car that stands), in px.</summary>
        public float Shift;
        /// <summary>U002.5: how far ahead on the lane the driver steers for at a crawl; a long vehicle with a wide turning
        /// circle looks further, so it starts its turns early instead of swinging into the other lane.</summary>
        public float Reach;
        /// <summary>From one lane into the other: the lanes' distance apart.</summary>
        public static float Overtake = 56f;

        public TrafficDriver(Vector2[] route, int startSegment) { Route = route; Next = (startSegment + 1) % route.Length; }

        Vector2 From => Route[(Next - 1 + Route.Length) % Route.Length];

        Vector2 LookAhead(Vector2 p, float left)
        {
            Vector2 from = MapMath.ClosestOnSegment(p, From, Route[Next]);
            int i = Next;
            for (int k = 0; k <= Route.Length; k++)
            {
                Vector2 to = Route[i];
                float d = (to - from).magnitude;
                if (d >= left) return from + (to - from).normalized * left;
                left -= d;
                from = to;
                i = (i + 1) % Route.Length;
            }
            return from;
        }

        static float ClearSpeed(Vector2 p, float heading, float speed, List<Obstacle> obstacles, object self)
        {
            Vector2 fwd = MapMath.FromAngle(heading), side = MapMath.Orthogonal(fwd);
            float look = Look + speed * speed / (2f * PlanBrake), best = float.MaxValue;
            foreach (var o in obstacles)
            {
                Vector2 rel = o.Pos - p;
                float along = Vector2.Dot(rel, fwd);
                if (along <= 0 || along > look || Mathf.Abs(Vector2.Dot(rel, side)) > o.Radius + Clearance || o.Owner == self) continue;
                float room = along - o.Radius - StopGap - Nose;
                best = Mathf.Min(best, Mathf.Sqrt(Mathf.Max(0, 2f * PlanBrake * room)));
            }
            return best;
        }

        public void Decide(Vector2 p, float heading, float speed, List<Obstacle> obstacles, object self, bool crossingBusy,
            out float steer, out bool throttle, out bool brake)
        {
            Vector2 a = From, b = Route[Next], seg = b - a;
            if (Vector2.Dot(p - a, seg) / Mathf.Max(seg.sqrMagnitude, 1f) >= 1f || (p - b).magnitude < 46f * Size) Next = (Next + 1) % Route.Length;
            Vector2 look = LookAhead(p, Mathf.Max(55f * Size, Reach) + speed * .3f);
            if (Shift != 0) { Vector2 d = seg.normalized; look += new Vector2(d.y, -d.x) * Shift; }
            float diff = MapMath.AngleDifference(heading, MapMath.Angle(look - p));
            steer = Mathf.Clamp(diff * 2.6f, -1f, 1f);
            float corner = (p - Route[Next]).magnitude;
            float want = corner >= CornerSlowdown ? Cruise : Mathf.Lerp(TurnSpeed, Cruise, corner / CornerSlowdown);
            want = crossingBusy ? 0 : Mathf.Min(want, ClearSpeed(p, heading, speed, obstacles, self));
            throttle = speed < want - 8f;
            brake = speed > want + 12f || (want < 5f && speed > 1f);
        }
    }
}
