using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// Map space is the original game's: pixels (1 px is about 7 cm), x east, y SOUTH, angles clockwise
    /// from east. All rules and simulation work in it; only presentation converts to Unity units.
    /// </summary>
    public static class MapMath
    {
        public const float Step = 1f / 60f;

        public static Vector2 FromAngle(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        public static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x);
        public static Vector2 Orthogonal(Vector2 v) => new Vector2(v.y, -v.x);
        public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        public static Vector2 Rotate(Vector2 v, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
        public static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
        public static float AngleDifference(float from, float to) => Wrap(to - from);
        public static float LerpAngle(float from, float to, float t) => from + AngleDifference(from, to) * t;
        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
        /// <summary>From a place to the nearest edge, 0 inside. (Mathf.Max of three makes an array; these do not.)</summary>
        public static float Distance(Rect r, Vector2 p) =>
            new Vector2(Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), 0f), Mathf.Max(Mathf.Max(r.yMin - p.y, p.y - r.yMax), 0f)).magnitude;
        public static Vector2 Slide(Vector2 v, Vector2 n) => v - n * Vector2.Dot(v, n);
        public static Vector2 ClosestOnSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l = ab.sqrMagnitude;
            return l < 1e-6f ? a : a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
        }
    }
}
