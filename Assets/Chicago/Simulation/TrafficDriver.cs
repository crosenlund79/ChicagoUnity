using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>Something a driver must not run into.</summary>
    public struct Obstacle { public Vector2 Pos; public float Radius; public object Owner; }

    /// <summary>Drives a car round a loop of streets: keeps its lane, slows for corners, stops for what is ahead.</summary>
    public class TrafficDriver
    {
        public const float PlanBrake = 170f;
        const float Cruise = 155f, TurnSpeed = 72f, CornerSlowdown = 150f, Clearance = 21f, StopGap = 26f, Nose = 38f;

        public readonly Vector2[] Route;
        public int Next;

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
            float look = 90f + speed * speed / (2f * PlanBrake), best = float.MaxValue;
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
            if (Vector2.Dot(p - a, seg) / Mathf.Max(seg.sqrMagnitude, 1f) >= 1f || (p - b).magnitude < 46f) Next = (Next + 1) % Route.Length;
            float diff = MapMath.AngleDifference(heading, MapMath.Angle(LookAhead(p, 55f + speed * .3f) - p));
            steer = Mathf.Clamp(diff * 2.6f, -1f, 1f);
            float corner = (p - Route[Next]).magnitude;
            float want = corner >= CornerSlowdown ? Cruise : Mathf.Lerp(TurnSpeed, Cruise, corner / CornerSlowdown);
            want = crossingBusy ? 0 : Mathf.Min(want, ClearSpeed(p, heading, speed, obstacles, self));
            throttle = speed < want - 8f;
            brake = speed > want + 12f || (want < 5f && speed > 1f);
        }
    }
}
