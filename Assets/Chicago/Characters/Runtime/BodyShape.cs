using System;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>
    /// The surface of a figure's trunk and head, and pieces of cloth cut to lie on it: a lapel, a tie or a hairline is a patch
    /// of the body's own surface, a few millimetres out, so it neither floats nor sinks in. In Unity's space (forward +Z), from
    /// the chest's or the head's joint. Angles run round the body from its front, towards +X.
    /// </summary>
    public sealed class BodyShape
    {
        readonly Measures m;
        readonly string key;
        readonly float bend, top, yoke, yokeAt;

        public BodyShape(Measures measures)
        {
            m = measures;
            key = $"{m.Woman} {m.Girth} {m.Shoulders} {m.Legs}";
            bend = m.Neck - .1f;
            top = m.Neck + .012f;
            yoke = m.Woman ? .058f : .075f;
            yokeAt = m.Neck - .03f;
        }

        // ------------------------------------------------------------------ the trunk

        const float Collar = .052f;
        float T(float y) => Mathf.Clamp01((y - bend) / (top - bend));

        /// <summary>Half the trunk's width at this height over the hips: straight from the waist to the chest, then round to the neck.</summary>
        public float Radius(float y)
        {
            if (y < .01f) return m.TrunkBottom * Mathf.Lerp(.92f, 1, (y + .06f) / .07f);
            if (y < bend) return Mathf.Lerp(m.TrunkBottom, m.TrunkTop, (y - .01f) / (bend - .01f));
            float t = T(y);
            return Collar + (m.TrunkTop - Collar) * Mathf.Sqrt(1 - t * t);
        }

        float Deep(float y) => Mathf.Lerp(m.Depth, 1, T(y) * T(y));

        /// <summary>How much a heavy man's front stands out, as a part of its depth.</summary>
        public float Belly(float y)
        {
            if (m.Woman || m.Girth <= 1.12f) return 0;
            float d = (y - .1f) / (y < .1f ? .075f : .14f);
            return .36f * Mathf.Clamp01((m.Girth - 1) / .3f) * Mathf.Exp(-d * d);
        }

        Vector3 Bare(float a, float y)
        {
            float r = Radius(y), c = Mathf.Cos(a);
            return new Vector3(r * Mathf.Sin(a), y, r * Deep(y) * c * (c > 0 ? 1 + Belly(y) * c : 1));
        }

        static Vector3 Normal(Func<float, float, Vector3> f, float a, float y, float lo, float hi)
        {
            float y0 = Mathf.Max(lo, y - .002f), y1 = Mathf.Min(hi, y + .002f);
            return Vector3.Cross(f(a + .02f, y) - f(a - .02f, y), f(a, y1) - f(a, y0)).normalized;
        }

        public Vector3 TrunkNormal(float a, float y) => Normal(Bare, a, Mathf.Min(y, top - .001f), -.06f, top - .0002f);
        public Vector3 TrunkAt(float a, float y, float off) => Bare(a, Mathf.Min(y, top - .0002f)) + TrunkNormal(a, y) * off;
        /// <summary>The angle this far to the side of the middle, on the front.</summary>
        public float Angle(float x, float y) => Mathf.Asin(Mathf.Clamp(x / Radius(y), -1, 1));

        /// <summary>The whole trunk, from inside the waistband to the neck.</summary>
        public Mesh Trunk(float ease) => Solid.Cached($"trunk {key} {ease}", () =>
        {
            const int low = 14, high = 10;
            return Sheet(low + high, 36, (r, c) =>
            {
                float y = r <= low ? Mathf.Lerp(-.06f, bend, r / (float)low) : bend + (top - bend) * Mathf.Sin(Mathf.PI * .5f * (r - low) / high), a = Mathf.PI * 2 * c / 36;
                return (TrunkAt(a, y, ease), TrunkNormal(a, y));
            });
        });

        /// <summary>A piece of cloth on the trunk between two heights; span gives its two edges, as angles, at each height.</summary>
        public Mesh Patch(string name, float from, float to, Func<float, (float a, float b)> span, float off, int rows = 14, int cols = 8) =>
            Solid.Cached($"{name} {key} {from} {to} {off}", () => Sheet(rows, cols, (r, c) =>
            {
                float y = Mathf.Lerp(from, to, r / (float)rows);
                var (a, b) = span(y);
                float at = Mathf.Lerp(a, b, c / (float)cols);
                return (TrunkAt(at, y, off), TrunkNormal(at, y));
            }));

        /// <summary>The same with its edges given as distances from the middle of the front, or of the back.</summary>
        public Mesh PatchX(string name, float from, float to, Func<float, (float a, float b)> span, float off, bool back = false, int rows = 14, int cols = 8) =>
            Patch(name + (back ? " back" : ""), from, to, y =>
            {
                var (a, b) = span(y);
                return back ? (Mathf.PI - Angle(a, y), Mathf.PI - Angle(b, y)) : (Angle(a, y), Angle(b, y));
            }, off, rows, cols);

        public Mesh Band(string name, float from, float to, float off) => Patch(name, from, to, _ => (-Mathf.PI, Mathf.PI), off, 2, 36);

        /// <summary>
        /// Over the shoulder, this far to the side: the outside of trunk and yoke in a direction from inside them (-90 the
        /// front, 0 straight up, 90 the back).
        /// </summary>
        public (Vector3 at, Vector3 outward) Over(float x, float degrees, float off)
        {
            float a = degrees * Mathf.Deg2Rad;
            Vector3 from = new(x, bend, 0), way = new(0, Mathf.Cos(a), -Mathf.Sin(a));
            for (float d = .3f; d > 0; d -= .002f)
            {
                Vector3 p = from + way * d;
                float r = Radius(p.y), deep = p.z / Deep(p.y), side = (p.y - yokeAt) / yoke, ahead = p.z / (yoke * .86f);
                if (p.y < top && p.x * p.x + deep * deep < r * r || side * side + ahead * ahead < 1) return (p + way * off, way);
            }
            return (from, way);
        }

        // ------------------------------------------------------------------ the head

        const float HeadMid = .005f, HeadHalf = .1175f;

        static Vector3 Skull(float a, float y, bool woman, float jaw)
        {
            float up = Mathf.Clamp((y - HeadMid) / HeadHalf, -1, 1), s = Mathf.Sqrt(1 - up * up), d = Mathf.Max(0, -.01f - y), c = Mathf.Cos(a);
            float wide = .095f * s * (1 + (woman ? -14 : 18) * d * d + (jaw - 1) * Mathf.Min(1, d / .05f));
            float deep = .104f * s * (c > 0 ? 1 + 85 * d * d : 1 - 60 * d * d);
            return new Vector3(wide * Mathf.Sin(a), y, deep * c);
        }

        public static Vector3 HeadAt(float a, float y, float off, bool woman, float jaw = 1)
        {
            Vector3 F(float b, float h) => Skull(b, h, woman, jaw);
            float lo = HeadMid - HeadHalf, hi = HeadMid + HeadHalf;
            Vector3 n = y > hi - .0015f ? Vector3.up : y < lo + .0015f ? Vector3.down : Normal(F, a, y, lo, hi);
            return F(a, y) + n * off;
        }

        static Vector3 HeadNormal(float a, float y, bool woman, float jaw) => (HeadAt(a, y, 1, woman, jaw) - HeadAt(a, y, 0, woman, jaw)).normalized;
        /// <summary>Even steps over the crown, from a height as an angle.</summary>
        static float Down(float y) => Mathf.Acos(Mathf.Clamp((y - HeadMid) / HeadHalf, -1, 1));
        public const float Crown = HeadMid + HeadHalf, Chin = HeadMid - HeadHalf;

        /// <summary>A part of the head's surface: for every angle from its upper to its lower edge, as far out as off says. Closed: its lower edge turns in to the skin.</summary>
        public static Mesh HeadPatch(string name, bool woman, float jaw, float from, float to, Func<float, (float upper, float lower)> span, Func<float, float, float> off, bool closed = false, int rows = 18, int cols = 40) =>
            Solid.Cached($"{name} {woman} {jaw}", () => Sheet(rows + (closed ? 1 : 0), cols, (r, c) =>
            {
                float a = Mathf.Lerp(from, to, c / (float)cols);
                var (upper, lower) = span(a);
                float y = HeadMid + HeadHalf * Mathf.Cos(Mathf.Lerp(Down(upper), Down(lower), Mathf.Min(1, r / (float)rows)));
                var n = HeadNormal(a, y, woman, jaw);
                return r > rows ? (HeadAt(a, y, -.002f, woman, jaw), (n + Vector3.down).normalized) : (HeadAt(a, y, off(a, y), woman, jaw), n);
            }));

        public static Mesh Head(bool woman, float jaw) => HeadPatch("head", woman, jaw, -Mathf.PI, Mathf.PI, _ => (Crown, Chin), (_, _) => 0, false, 30, 36);

        // ------------------------------------------------------------------ sheets

        static Mesh Sheet(int rows, int cols, Func<int, int, (Vector3 at, Vector3 normal)> point)
        {
            var v = new Vector3[(rows + 1) * (cols + 1)];
            var n = new Vector3[v.Length];
            var t = new int[rows * cols * 6];
            for (int r = 0, i = 0, o = 0; r <= rows; r++)
            for (int c = 0; c <= cols; c++, i++)
            {
                (v[i], n[i]) = point(r, c);
                if (r == rows || c == cols) continue;
                int j = i + cols + 1;
                (t[o], t[o + 1], t[o + 2], t[o + 3], t[o + 4], t[o + 5]) = (i, j, i + 1, i + 1, j, j + 1);
                o += 6;
            }
            return new Mesh { vertices = v, normals = n, triangles = t };
        }

        /// <summary>A closed shape of oval rings (height, half width, half depth), from the top down, rounded between them.</summary>
        public static Mesh Loft(string name, Vector3[] rings) => Solid.Cached($"{name} {string.Join(" ", rings)}", () =>
        {
            const int steps = 5, cols = 28;
            int rows = (rings.Length - 1) * steps;
            Vector3 Ring(float s)
            {
                s = Mathf.Clamp(s, 0, rings.Length - 1);
                int i = Mathf.Min(rings.Length - 2, (int)s);
                float k = s - i;
                Vector3 p0 = rings[Mathf.Max(0, i - 1)], p1 = rings[i], p2 = rings[i + 1], p3 = rings[Mathf.Min(rings.Length - 1, i + 2)];
                return .5f * (2 * p1 + (p2 - p0) * k + (2 * p0 - 5 * p1 + 4 * p2 - p3) * k * k + (3 * p1 - p0 - 3 * p2 + p3) * k * k * k);
            }
            Vector3 At(float a, float s)
            {
                var q = Ring(s);
                return new Vector3(q.y * Mathf.Sin(a), q.x, q.z * Mathf.Cos(a));
            }
            return Sheet(rows, cols, (r, c) =>
            {
                float a = Mathf.PI * 2 * c / cols, s = r / (float)steps;
                Vector3 n = Vector3.Cross(At(a + .02f, s) - At(a - .02f, s), At(a, s - .05f) - At(a, s + .05f));
                return (At(a, s), n.sqrMagnitude < 1e-14f ? Vector3.down : (n * 1e4f).normalized);   // (Unity takes a vector this short for none)
            });
        });
    }
}
