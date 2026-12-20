using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>A kind of cloth: what its preset sets (all of it can be changed afterwards), and how its sheen behaves.</summary>
    public sealed class Fabric
    {
        public string Id, Title, Texture = "";
        /// <summary>Opacity: how much the cloth hides by itself; a garment's own opacity comes on top of it.</summary>
        public float Smoothness, Sheen, Opacity = 1;
        /// <summary>Where its sheen goes: along the threads (silk), at grazing angles (velvet), into a clear reflection (satin).</summary>
        public float Thread, Pile, Gloss;
    }

    public static class Fabrics
    {
        static readonly Fabric plain = new() { Id = "", Title = "As made", Thread = .4f, Pile = .4f, Gloss = .2f };

        /// <summary>The presets there are: these nine, or what a designer's file says (Use).</summary>
        public static IReadOnlyList<Fabric> All { get; private set; }
        public static void Use(IReadOnlyList<Fabric> presets) => All = presets is { Count: > 0 } ? presets : BuiltIn;
        static Fabrics() => All = BuiltIn;

        public static readonly Fabric[] BuiltIn =
        {
            new() { Id = "cotton", Title = "Cotton", Smoothness = .15f, Sheen = .08f, Texture = "fine", Pile = .5f },
            new() { Id = "wool", Title = "Wool", Smoothness = .04f, Sheen = .34f, Texture = "felt", Pile = 1 },
            new() { Id = "linen", Title = "Linen", Smoothness = .28f, Sheen = .1f, Texture = "linen", Pile = .2f, Gloss = .3f },
            new() { Id = "silk", Title = "Silk", Smoothness = .5f, Sheen = .6f, Thread = 1, Pile = .25f },
            new() { Id = "satin", Title = "Satin", Smoothness = .74f, Sheen = .85f, Thread = .45f, Gloss = 1 },
            new() { Id = "lace", Title = "Lace", Smoothness = .2f, Sheen = .1f, Texture = "lace", Pile = .4f },
            new() { Id = "chiffon", Title = "Sheer", Smoothness = .35f, Sheen = .25f, Opacity = .45f, Texture = "crepe", Thread = .5f, Pile = .5f },
            new() { Id = "velvet", Title = "Velvet", Smoothness = .05f, Sheen = .85f, Texture = "pile", Pile = 1.5f },
            new() { Id = "leather", Title = "Leather", Smoothness = .72f, Sheen = .5f, Texture = "grain", Gloss = .8f }
        };

        public static Fabric Of(string id)
        {
            foreach (var f in All)
                if (f.Id == id) return f;
            return plain;
        }

        public static bool Exists(string id) => string.IsNullOrEmpty(id) || Of(id) != plain;
    }

    /// <summary>The surface of a cloth close by: how it catches the light (red, half grey: flat) and where there is thread at all (alpha).</summary>
    public static class Grain
    {
        public static readonly string[] Names = { "", "fine", "coarse", "linen", "felt", "crepe", "ribbed", "pile", "fur", "grain", "lace" };
        static readonly Dictionary<string, Texture2D> made = new();

        /// <summary>Repeats in a metre, how much lighter and darker, how high in metres, and whether it has holes.</summary>
        public static Vector4 At(string g) => g switch
        {
            "fine" => new(26, .16f, .00012f, 0), "coarse" => new(13, .3f, .0004f, 0), "linen" => new(9, .5f, .0004f, 0), "felt" => new(12, .34f, .0005f, 0),
            "crepe" => new(14, .2f, .0004f, 0), "ribbed" => new(16, .3f, .0007f, 0), "pile" => new(10, .22f, .0002f, 0), "fur" => new(6, .62f, .0016f, 0),
            "grain" => new(9, .36f, .001f, 0), "lace" => new(13, .2f, .0003f, 1), _ => Vector4.zero
        };

        const int N = 64;

        public static Texture2D Of(string name)
        {
            name ??= "";
            if (made.TryGetValue(name, out var t) && t != null) return t;
            var rng = new System.Random(32);
            float R() => (float)rng.NextDouble();
            // noise that repeats: a wrapped grid, smoothed
            float[,] Cloud(int cells)
            {
                var g = new float[cells, cells];
                for (int y = 0; y < cells; y++)
                for (int x = 0; x < cells; x++) g[y, x] = R();
                var c = new float[N, N];
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x * cells / (float)N, v = y * cells / (float)N;
                    int i = (int)u, j = (int)v;
                    float a = Mathf.SmoothStep(0, 1, u - i), b = Mathf.SmoothStep(0, 1, v - j);
                    c[y, x] = Mathf.Lerp(Mathf.Lerp(g[j, i], g[j, (i + 1) % cells], a), Mathf.Lerp(g[(j + 1) % cells, i], g[(j + 1) % cells, (i + 1) % cells], a), b);
                }
                return c;
            }
            float[,] big = Cloud(8), mid = Cloud(16), small = Cloud(32), h = new float[N, N], thread = new float[N, N];
            float mean = 0;
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                thread[y, x] = name == "lace" ? Lace(x, y) : 1;
                h[y, x] = name switch
                {
                    "fine" => .5f + ((x / 2 + y / 2) % 2 == 0 ? .3f : -.3f) * (.7f + small[y, x] * .6f),
                    "coarse" => (x / 4 + y / 4) % 2 == 0 ? .5f + .5f * Mathf.Sin(Mathf.PI * (x % 4 + .5f) / 4) : .45f * Mathf.Sin(Mathf.PI * (y % 4 + .5f) / 4),
                    "linen" => ((x + y) % 2 == 0 ? mid[y, x / 8 * 8] : mid[x, y / 8 * 8]) * .6f + small[y, x] * .4f,
                    "felt" => mid[y, x] * .15f + small[y, x] * .5f + R() * .35f,
                    "crepe" => Mathf.Abs(mid[y, x] - .5f) * 1.1f + small[y, x] * .45f,
                    "ribbed" => .5f + .5f * Mathf.Sin(x / (float)N * Mathf.PI * 16),
                    "pile" => small[y, x] * .5f + R() * .5f,
                    "fur" => big[y, x] * .25f + mid[y / 2, x] * .3f + small[y / 4, x] * .45f,   // hairs lie down it
                    "grain" => Mathf.Clamp01(Mathf.Min(Mathf.Abs(mid[y, x] - .5f), Mathf.Abs(small[y, x] - .5f) * 1.3f) * 5),
                    "lace" => thread[y, x] > .9f ? .75f : .4f,
                    _ => .5f
                };
                mean += h[y, x] / (N * N);
            }
            t = new Texture2D(N, N, TextureFormat.RGBA32, true, true)
            {
                name = "grain " + name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float v = Mathf.Clamp01(h[y, x] - mean + .5f);   // half grey on the whole: a texture does not change the colour asked for
                t.SetPixel(x, y, new Color(v, v, v, thread[y, x]));
            }
            t.Apply();
            return made[name] = t;
        }

        /// <summary>A net with flowers worked solid in it: how much thread there is.</summary>
        static float Lace(int x, int y)
        {
            bool Flower(int cx, int cy, float r)
            {
                float dx = Mathf.Repeat(x - cx + N / 2, N) - N / 2, dy = Mathf.Repeat(y - cy + N / 2, N) - N / 2, d = Mathf.Sqrt(dx * dx + dy * dy);
                return d < r * (.64f + .36f * Mathf.Cos(6 * Mathf.Atan2(dy, dx))) && (d < r * .16f || d > r * .24f);
            }
            if (Flower(16, 16, 15) || Flower(48, 48, 15) || Flower(48, 16, 7) || Flower(16, 48, 7)) return 1;
            float net = Mathf.Min(Mathf.Abs((x + y) % 8 - 4), Mathf.Abs((x - y + N) % 8 - 4));
            return net < 1.2f ? .85f : .12f;
        }
    }
}
