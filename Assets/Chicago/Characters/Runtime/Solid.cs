using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>
    /// The simple solids the figures are made of, the same sizes and axes as Godot's primitive meshes
    /// (the same shapes as the Editor baker's Solid, for use in a running game; they are symmetrical front to back).
    /// </summary>
    public static class Solid
    {
        static readonly Dictionary<string, Mesh> made = new();

        internal static Mesh Cached(string key, Func<Mesh> make)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.name = key;
            m.hideFlags = HideFlags.HideAndDontSave;
            return made[key] = m;
        }

        /// <summary>Frees the meshes (after a bake).</summary>
        public static void Clear()
        {
            foreach (var m in made.Values)
                if (m != null) UnityEngine.Object.Destroy(m);
            made.Clear();
        }

        static Mesh Finish(List<Vector3> v, List<Vector3> n, List<int> t)
        {
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            return m;
        }

        /// <summary>A surface of revolution round Y from (radius, y, normal outwards, normal up), top first.</summary>
        static Mesh Lathe(IList<Vector4> profile, int segs, bool top, bool bottom)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r < profile.Count; r++)
            for (int s = 0; s <= segs; s++)
            {
                float a = Mathf.PI * 2 * s / segs, c = Mathf.Cos(a), d = Mathf.Sin(a);
                var p = profile[r];
                v.Add(new Vector3(c * p.x, p.y, d * p.x));
                n.Add(new Vector3(c * p.z, p.w, d * p.z).normalized);
            }
            for (int r = 0; r < profile.Count - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int i = r * (segs + 1) + s, j = i + segs + 1;
                t.AddRange(new[] { i, j, i + 1, i + 1, j, j + 1 });
            }
            void Cap(Vector4 p, float up)
            {
                int m = v.Count;
                v.Add(new Vector3(0, p.y, 0)); n.Add(new Vector3(0, up, 0));
                for (int s = 0; s <= segs; s++)
                {
                    float a = Mathf.PI * 2 * s / segs;
                    v.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x)); n.Add(new Vector3(0, up, 0));
                    if (s < segs) t.AddRange(new[] { m, m + 1 + s, m + 2 + s });
                }
            }
            if (top) Cap(profile[0], 1);
            if (bottom) Cap(profile[^1], -1);
            return Finish(v, n, t);
        }

        public static Mesh Cyl(float top, float bottom, float h, int segs = 22) => Cached($"cyl {top} {bottom} {h} {segs}", () =>
        {
            float slope = (bottom - top) / h;
            return Lathe(new[] { new Vector4(top, h / 2, 1, slope), new Vector4(bottom, -h / 2, 1, slope) }, segs, true, true);
        });

        /// <summary>A ball of radius r and height h (its own diameter by default); a half one stands on its flat side.</summary>
        public static Mesh Ball(float r, float h = -1, bool half = false) => Cached($"ball {r} {h} {half}", () =>
        {
            const int rings = 14;
            if (h < 0) h = r * 2;
            float up = half ? h : h / 2;
            var p = new Vector4[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * (half ? .5f : 1f) * i / rings, s = Mathf.Sin(a), c = Mathf.Cos(a);
                p[i] = new Vector4(s * r, c * up, s / r, c / up);
            }
            return Lathe(p, 24, false, half);
        });

        public static Mesh Cap(float r, float h) => Cached($"cap {r} {h}", () =>
        {
            float half = Mathf.Max(h, r * 2) / 2 - r;
            var p = new List<Vector4>();
            for (int i = 0; i <= 17; i++)
            {
                float a = Mathf.PI * .5f * (i <= 8 ? i / 8f : 1 + (i - 9) / 8f), s = Mathf.Sin(a), c = Mathf.Cos(a);
                p.Add(new Vector4(s * r, (i <= 8 ? half : -half) + c * r, s, c));
            }
            return Lathe(p, 18, false, false);
        });

        /// <summary>A limb: a capsule that tapers, as long as a capsule of height length + top would be.</summary>
        public static Mesh Limb(float top, float bottom, float length) => Cached($"limb {top} {bottom} {length}", () =>
        {
            float half = length / 2 - (top + bottom) / 4;
            var p = new List<Vector4>();
            for (int i = 0; i <= 17; i++)
            {
                float a = Mathf.PI * .5f * (i <= 8 ? i / 8f : 1 + (i - 9) / 8f), s = Mathf.Sin(a), c = Mathf.Cos(a), r = i <= 8 ? top : bottom;
                p.Add(new Vector4(s * r, (i <= 8 ? half : -half) + c * r, s, c));
            }
            return Lathe(p, 20, false, false);
        });

        public static Mesh Ring(float inner, float outer) => Cached($"ring {inner} {outer}", () =>
        {
            float tube = (outer - inner) / 2, mid = (outer + inner) / 2;
            var p = new Vector4[13];
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI * 2 * i / 12;
                p[i] = new Vector4(mid + Mathf.Cos(a) * tube, Mathf.Sin(a) * tube, Mathf.Cos(a), Mathf.Sin(a));
            }
            return Lathe(p, 26, false, false);
        });

        public static Mesh Box(float x, float y, float z) => Cached($"box {x} {y} {z}", () =>
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            Vector3 half = new Vector3(x, y, z) / 2;
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 nn = axis * s, a = new(axis.y, axis.z, axis.x), b = new(axis.z, axis.x, axis.y);
                int i = v.Count;
                foreach (var c in new[] { -a - b, a - b, a + b, b - a }) { v.Add(Vector3.Scale(nn + c, half)); n.Add(nn); }
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            return Finish(v, n, t);
        });
    }
}
