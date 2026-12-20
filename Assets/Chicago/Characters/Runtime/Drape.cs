using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>How coats' skirts and dresses move.</summary>
    public enum DrapeMode
    {
        /// <summary>Cloth: each ring is drawn round its own cut and both legs, so no knee comes through it, and it folds over the lap of somebody seated.</summary>
        Follow,
        /// <summary>A stiff cone turned with the pose, exactly as the shipped sheets were baked.</summary>
        AsBaked
    }

    /// <summary>The baker works right-handed with forward -Z, Unity left-handed with +Z: the same figure, mirrored front to back.</summary>
    public static class Baker
    {
        public static Vector3 Point(Vector3 p) => new(p.x, p.y, -p.z);
        public static Quaternion Rotation(Vector3 degrees) => Quaternion.Euler(-degrees.x, -degrees.y, degrees.z);
    }

    /// <summary>
    /// Whatever hangs from the waist: a coat's skirt, a dress, a bathrobe. A tube of rings in the hips' space (Unity's: forward
    /// +Z), made anew for every pose, with its hem, its seams and what is pinned on it (pockets, buttons).
    /// </summary>
    public sealed class Drape
    {
        const int Rows = 16, Around = 36;
        public readonly float Top, RTop, RBottom, Depth, Length, Pivot, TopDepth;
        public readonly int Layer;
        public readonly Mesh Cloth = new() { name = "drape" }, Hem = new() { name = "hem" }, Seams = new() { name = "seams" };
        /// <summary>Drawn at all (nothing over it hides it).</summary>
        public bool Shown = true;
        readonly float hemWidth;
        readonly List<(float x, bool front, float from, float to)> strips = new();
        readonly List<(Transform t, float x, bool front, float s, float off)> pins = new();
        readonly Vector3[] points = new Vector3[(Rows + 1) * (Around + 1)], normals = new Vector3[(Rows + 1) * (Around + 1)];
        readonly Vector3[] centre = new Vector3[Rows + 1], soft = new Vector3[Rows + 1];
        Vector3[] hemP, hemN, seamP, seamN;

        /// <param name="top">height over the hips where it begins</param>
        /// <param name="pivot">height over the hips about which a stiff one turns</param>
        public Drape(float top, float pivot, float rTop, float rBottom, float depth, float length, int layer, float hem, float topDepth)
        {
            TopDepth = topDepth;
            Top = top; Pivot = pivot; RTop = rTop; RBottom = rBottom; Depth = depth; Length = length; Layer = layer; hemWidth = hem;
            foreach (var m in new[] { Cloth, Hem, Seams })
            {
                m.MarkDynamic();
                m.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        /// <summary>A line down the cloth: an opening, a vent.</summary>
        public void Strip(float x, bool front, float from, float to) => strips.Add((x, front, from, to));
        /// <summary>Keeps something on the cloth: this far to the side, front or back, this far down, this far off it.</summary>
        public void Pin(Transform t, float x, bool front, float s, float off) => pins.Add((t, x, front, s, off));

        /// <summary>At the waist it fits whom it hangs on; a hand's breadth lower it has its own cut.</summary>
        float Deep(float s) => Mathf.Lerp(TopDepth, Depth, Mathf.SmoothStep(0, 1, s / Mathf.Min(.2f, Length * .5f)));
        float Wide(float s) => Mathf.Lerp(RTop, RBottom, Mathf.Clamp01(s / Length));

        public struct Legs
        {
            public Vector3 HipL, KneeL, AnkleL, HipR, KneeR, AnkleR;
            public float Thigh, Shin, Upper;
            /// <summary>What wide short legs worn under it take up.</summary>
            public float Room;
        }

        static Vector3 Along(Vector3 hip, Vector3 knee, Vector3 ankle, float upper, float s) =>
            s <= 0 ? hip : s <= upper ? Vector3.Lerp(hip, knee, s / upper) : knee + (ankle - knee).normalized * (s - upper);

        public void Update(in Legs legs, FigurePose pose, DrapeMode mode, List<Drape> all)
        {
            bool stiff = mode == DrapeMode.AsBaked;
            var turn = Baker.Rotation(pose.SkirtRot);
            if (!stiff) Hang(legs);
            float slope = (RBottom - RTop) / Length, margin = .006f + Layer * .0004f;
            for (int r = 0; r <= Rows; r++)
            {
                float s = Length * r / Rows, a = Wide(s), b = a * Deep(s);
                if (r == 0) { a *= .96f; b *= .96f; }   // its upper edge drawn in to the waist: nobody looks down inside
                // inside whatever is worn over it, and free again below that one's hem
                foreach (var o in all)
                {
                    if (o == this || o.Layer <= Layer) continue;
                    float so = s + o.Top - Top, below = Mathf.Max(0, so - o.Length), wide = o.Wide(so);
                    a = Mathf.Min(a, wide - .01f + below * .8f);
                    b = Mathf.Min(b, wide * o.Deep(so) - .01f + below * .8f);
                }
                Vector3 c = Vector3.zero, x = Vector3.right, n = Vector3.forward, down = Vector3.down;
                Vector2 l = default, k = default;
                float legR = 0, longL = 1, longR = 1;
                if (!stiff)
                {
                    c = centre[r];
                    if (r > 0) down = (centre[Mathf.Min(Rows, r + 1)] - centre[r - 1]).normalized;
                    n = Vector3.Cross(down, x).normalized;
                    float sl = s - Top;
                    Vector3 pl = Along(legs.HipL, legs.KneeL, legs.AnkleL, legs.Upper, sl) - c, pr = Along(legs.HipR, legs.KneeR, legs.AnkleR, legs.Upper, sl) - c;
                    l = new Vector2(Vector3.Dot(pl, x), Within(Vector3.Dot(pl, n), Vector3.Dot(legs.KneeL - c, n), sl > legs.Upper));
                    k = new Vector2(Vector3.Dot(pr, x), Within(Vector3.Dot(pr, n), Vector3.Dot(legs.KneeR - c, n), sl > legs.Upper));
                    // a thigh that leans is longer where this ring cuts it
                    longL = 1 / Mathf.Max(.5f, Vector3.Dot((legs.KneeL - legs.HipL).normalized, down));
                    longR = 1 / Mathf.Max(.5f, Vector3.Dot((legs.KneeR - legs.HipR).normalized, down));
                    if (sl > legs.Upper) longL = longR = 1;
                    // from the waist the hips swell into the thighs
                    if (r > 0) legR = (Mathf.Lerp(legs.Thigh, legs.Shin, Mathf.Clamp01((sl - legs.Upper + .04f) / .12f)) + margin + legs.Room * Mathf.Clamp01((legs.Upper - sl) / .1f)) * Mathf.SmoothStep(0, 1, (sl + .04f) / .075f);
                }
                for (int i = 0; i <= Around; i++)
                {
                    float f = Mathf.PI * 2 * i / Around;
                    var u = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
                    float h = Mathf.Sqrt(a * a * u.x * u.x + b * b * u.y * u.y);
                    var q = new Vector2(a * a * u.x / h, b * b * u.y / h);
                    if (legR > 0)
                    {
                        // the outermost of the cut and the two legs in this direction: together the hull of all three
                        float wl = Mathf.Sqrt(u.x * u.x + longL * longL * u.y * u.y), wr = Mathf.Sqrt(u.x * u.x + longR * longR * u.y * u.y),
                            hl = Vector2.Dot(l, u) + legR * wl, hr = Vector2.Dot(k, u) + legR * wr;
                        if (hl > h && hl >= hr) q = l + new Vector2(u.x, longL * longL * u.y) * (legR / wl);
                        else if (hr > h) q = k + new Vector2(u.x, longR * longR * u.y) * (legR / wr);
                    }
                    Vector3 at = c + x * q.x + n * q.y, nn = (x * u.x + n * u.y - down * slope).normalized;
                    if (stiff)
                    {
                        at.y = (Top - Pivot - s) * pose.SkirtScale;
                        at = turn * at + new Vector3(0, Pivot, 0);
                        nn = turn * nn;
                    }
                    int v = r * (Around + 1) + i;
                    points[v] = at;
                    normals[v] = nn;
                }
            }
            Fill();
            Trim();
            foreach (var (t, px, front, ps, off) in pins)
            {
                var (at, nn) = On(px, front, ps);
                var (under, _) = On(px, front, Mathf.Min(Length, ps + .04f));
                t.localPosition = at + nn * off;
                t.localRotation = Quaternion.LookRotation(nn, at - under);
            }
        }

        /// <summary>Below the knee the cloth follows a shin only so far, but never less than the knee itself.</summary>
        static float Within(float at, float knee, bool below) => below ? Mathf.Clamp(at, Mathf.Min(-.24f, knee), Mathf.Max(.32f, knee)) : at;

        /// <summary>The line the cloth hangs along: with the thighs to the knees, then straight down; it bends there, it does not break.</summary>
        void Hang(in Legs legs)
        {
            Vector3 knee = (legs.KneeL + legs.KneeR) * .5f, hip = (legs.HipL + legs.HipR) * .5f;
            for (int r = 0; r <= Rows; r++)
            {
                float s = Length * r / Rows - Top;
                centre[r] = s <= 0 ? hip + new Vector3(0, -s, 0) : s <= legs.Upper ? Vector3.Lerp(hip, knee, s / legs.Upper) : knee + Vector3.down * (s - legs.Upper);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int r = 0; r <= Rows; r++) soft[r] = r == 0 || r == Rows ? centre[r] : centre[r - 1] * .25f + centre[r] * .5f + centre[r + 1] * .25f;
                soft.CopyTo(centre, 0);
            }
        }

        static int[] Grid(int rows, int cols)
        {
            var t = new int[rows * cols * 6];
            for (int r = 0, o = 0; r < rows; r++)
            for (int i = 0; i < cols; i++)
            {
                int v = r * (cols + 1) + i, w = v + cols + 1;
                t[o++] = v; t[o++] = w; t[o++] = v + 1;
                t[o++] = v + 1; t[o++] = w; t[o++] = w + 1;
            }
            return t;
        }

        void Fill()
        {
            bool first = Cloth.vertexCount == 0;
            Cloth.SetVertices(points);
            Cloth.SetNormals(normals);
            if (first) Cloth.SetTriangles(Grid(Rows, Around), 0);
            Cloth.RecalculateBounds();
        }

        void Trim()
        {
            if (hemWidth > 0)
            {
                bool first = hemP == null;
                hemP ??= new Vector3[2 * (Around + 1)];
                hemN ??= new Vector3[2 * (Around + 1)];
                float k = Mathf.Min(1, hemWidth / (Length / Rows));
                for (int i = 0; i <= Around; i++)
                {
                    int e = Rows * (Around + 1) + i, u = e - Around - 1;
                    hemP[i] = Vector3.Lerp(points[e], points[u], k) + normals[e] * .0025f;
                    hemP[i + Around + 1] = points[e] + normals[e] * .0025f;
                    hemN[i] = hemN[i + Around + 1] = normals[e];
                }
                Hem.SetVertices(hemP);
                Hem.SetNormals(hemN);
                if (first) Hem.SetTriangles(Grid(1, Around), 0);
                Hem.RecalculateBounds();
            }
            if (strips.Count == 0) return;
            bool made = seamP == null;
            seamP ??= new Vector3[strips.Count * (Rows + 1) * 2];
            seamN ??= new Vector3[seamP.Length];
            int n = 0;
            foreach (var (x, front, from, to) in strips)
                for (int r = 0; r <= Rows; r++)
                {
                    var (p, nn) = On(x, front, Mathf.Lerp(from, to, r / (float)Rows));
                    seamP[n] = p + nn * .005f + Vector3.left * .005f;
                    seamN[n++] = nn;
                    seamP[n] = p + nn * .005f + Vector3.right * .005f;
                    seamN[n++] = nn;
                }
            Seams.SetVertices(seamP);
            Seams.SetNormals(seamN);
            if (made)
            {
                var t = new List<int>();
                for (int g = 0; g < strips.Count; g++)
                for (int r = 0; r < Rows; r++)
                {
                    int v = (g * (Rows + 1) + r) * 2;
                    t.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
                }
                Seams.SetTriangles(t, 0);
            }
            Seams.RecalculateBounds();
        }

        /// <summary>The place on the cloth this far to the side and down, and which way is out.</summary>
        (Vector3 at, Vector3 normal) On(float x, bool front, float s)
        {
            float row = Mathf.Clamp(s / Length * Rows, 0, Rows - .001f);
            int r = (int)row;
            var (p0, n0) = OnRow(r, x, front);
            var (p1, n1) = OnRow(r + 1, x, front);
            return (Vector3.Lerp(p0, p1, row - r), Vector3.Slerp(n0, n1, row - r).normalized);
        }

        (Vector3, Vector3) OnRow(int r, float x, bool front)
        {
            // a ring runs from the right side over the front to the left side, and back behind
            int o = r * (Around + 1), half = Around / 2, from = front ? 0 : half;
            for (int i = from; i < from + half; i++)
            {
                Vector3 p = points[o + i], q = points[o + i + 1];
                if ((p.x - x) * (q.x - x) > 0) continue;
                float k = Mathf.Abs(q.x - p.x) < 1e-6f ? 0 : (x - p.x) / (q.x - p.x);
                return (Vector3.Lerp(p, q, k), Vector3.Slerp(normals[o + i], normals[o + i + 1], k));
            }
            int m = o + from + half / 2;
            return (points[m], normals[m]);
        }

        /// <summary>How far a point in the hips' space is outside the cloth (below zero: inside; null: above or below it). For the checks, in Follow.</summary>
        public float? Outside(Vector3 p)
        {
            float? least = null;
            for (int r = 1; r < Rows; r++)
            {
                Vector3 c0 = centre[r], d = centre[r + 1] - c0;
                float k = Vector3.Dot(p - c0, d) / d.sqrMagnitude;
                if (k is < 0 or > 1) continue;
                float most = float.MinValue;
                for (int i = 0; i < Around; i++)
                {
                    int v = r * (Around + 1) + i, w = v + Around + 1;
                    most = Mathf.Max(most, Vector3.Dot(p - Vector3.Lerp(points[v], points[w], k), Vector3.Lerp(normals[v], normals[w], k)));
                }
                if (least == null || most < least) least = most;
            }
            return least;
        }

        public void Destroy()
        {
            Object.Destroy(Cloth);
            Object.Destroy(Hem);
            Object.Destroy(Seams);
        }
    }
}
