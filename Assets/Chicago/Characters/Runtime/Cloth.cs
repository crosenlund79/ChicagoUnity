using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>What a part is made of, shared by every part of one figure with the same colour, gloss and weave. Tag names what the pixel finisher treats specially.</summary>
    public sealed class Cloth
    {
        public string Hex, Pattern = "", Tag;
        public Color Colour;
        public float Rough, Metal;
        /// <summary>1 to 255: how the pixel finisher tells the materials apart.</summary>
        public int Number;
        public Material Material;
        /// <summary>The material belongs to somebody else (an asset): never destroyed, never changed.</summary>
        public bool Foreign;

        static readonly int BaseColour = Shader.PropertyToID("_BaseColor"), Surface = Shader.PropertyToID("_Surface"), WeaveTex = Shader.PropertyToID("_Weave");

        public static string HexOf(Color c) => ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();

        /// <summary>Darker by k, as the baker does it.</summary>
        public static string Shade(string hex, float k)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            k = 1 - Mathf.Abs(k);
            return HexOf(new Color(c.r * k, c.g * k, c.b * k));
        }

        public void Make(Shader shader)
        {
            Material = new Material(shader) { name = $"{(string.IsNullOrEmpty(Tag) ? "cloth" : Tag)} {Hex} {Pattern}".Trim(), hideFlags = HideFlags.HideAndDontSave };
            Material.SetColor(BaseColour, Colour);
            Material.SetVector(Surface, new Vector4(Rough, Metal, Weave.Scale(Pattern), 0));
            Material.SetTexture(WeaveTex, Weave.Of(Pattern));
        }
    }

    /// <summary>Small cloth patterns, the baker's Weave (how much lighter or darker the thread is; half grey: unchanged).</summary>
    public static class Weave
    {
        public static readonly string[] Names = { "", "tweed", "pinstripe", "chalk", "check", "knit", "herringbone", "sequin" };
        static readonly Dictionary<string, Texture2D> made = new();

        public static float Scale(string p) => p switch
        {
            "tweed" => 9, "pinstripe" => 5, "chalk" => 4, "check" => 5, "knit" => 10, "herringbone" => 8, "sequin" => 12, _ => 0
        };

        public static Texture2D Of(string pattern)
        {
            pattern ??= "";
            if (made.TryGetValue(pattern, out var t) && t != null) return t;
            const int n = 32;
            t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "weave " + pattern, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var rng = new System.Random(1932);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float k = pattern switch
                {
                    "tweed" => .84f + (float)rng.NextDouble() * .32f + ((x + y * 3) % 7 == 0 ? .08f : 0),
                    "pinstripe" => x % 8 == 0 ? 1.32f : 1,
                    "chalk" => x % 11 < 2 ? 1.22f : 1,
                    "check" => 1 + (x % 8 < 2 ? .12f : 0) + (y % 8 < 2 ? .12f : 0),
                    "knit" => 1 + (x % 4 < 2 == (y % 3 == 0) ? .1f : -.04f),
                    "herringbone" => 1 + (((x + (x / 4 % 2 == 0 ? y : -y)) % 6 + 6) % 6 < 3 ? .08f : -.05f),
                    "sequin" => rng.Next(23) == 0 ? 1.9f : 1,
                    _ => 1
                };
                t.SetPixel(x, y, new Color(k / 2, k / 2, k / 2, 1));
            }
            t.Apply();
            return made[pattern] = t;
        }
    }
}
