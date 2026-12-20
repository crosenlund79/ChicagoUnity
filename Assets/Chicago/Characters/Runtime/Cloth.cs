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

        public float Alpha = 1, Sheen;
        /// <summary>Ids of Fabrics and Grain.</summary>
        public string Fabric = "", Texture = "";
        /// <summary>See-through cloth only: its garment's layer, and what writes its depth before it is drawn.</summary>
        public int Layer;
        public Material Depth;
        public bool Sheer => Alpha < .995f || Texture == "lace";

        static readonly int BaseColour = Shader.PropertyToID("_BaseColor"), Surface = Shader.PropertyToID("_Surface"), WeaveTex = Shader.PropertyToID("_Weave"),
            FinishAt = Shader.PropertyToID("_Finish"), GrainTex = Shader.PropertyToID("_Grain"), GrainAt = Shader.PropertyToID("_GrainAt"),
            Src = Shader.PropertyToID("_Src"), Dst = Shader.PropertyToID("_Dst"), ZWrite = Shader.PropertyToID("_ZWrite"), Mask = Shader.PropertyToID("_Mask");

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
            Material.SetColor(BaseColour, new Color(Colour.r, Colour.g, Colour.b, Alpha));
            Material.SetVector(Surface, new Vector4(Rough, Metal, Weave.Scale(Pattern), 0));
            Material.SetTexture(WeaveTex, Weave.Of(Pattern));
            TakeSheen();
            Material.SetTexture(GrainTex, Grain.Of(Texture));
            Material.SetVector(GrainAt, Grain.At(Texture));
            if (!Sheer) return;
            // From the innermost layer out, each garment first writes its depth and is then drawn where it is nearest: one
            // layer of cloth, however many pieces it is sewn from, over whatever is under it.
            Depth = new Material(Material) { name = Material.name + " depth", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 + Layer * 2 };
            Depth.SetFloat(Mask, 0);
            Material.renderQueue = 3001 + Layer * 2;
            Material.SetFloat(Src, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            Material.SetFloat(Dst, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            Material.SetFloat(ZWrite, 0);
        }

        /// <summary>How its fabric shines, as the presets have it now.</summary>
        public void TakeSheen()
        {
            if (Foreign) return;
            var f = Fabrics.Of(Fabric);
            Material.SetVector(FinishAt, new Vector4(Sheen, f.Thread, f.Pile, f.Gloss));
        }

        /// <summary>What a renderer needs to draw a mesh of one piece in it.</summary>
        public Material[] Materials => Depth != null ? new[] { Depth, Material } : new[] { Material };

        public void Destroy()
        {
            if (Foreign) return;
            if (Material != null) Object.Destroy(Material);
            if (Depth != null) Object.Destroy(Depth);
        }
    }

    /// <summary>Small cloth patterns, the baker's Weave (how much lighter or darker the thread is; half grey: unchanged).</summary>
    public static class Weave
    {
        public static readonly string[] Names = { "", "tweed", "pinstripe", "chalk", "check", "knit", "herringbone", "sequin", "stripe", "dots", "floral", "houndstooth" };
        static readonly Dictionary<string, Texture2D> made = new();

        public static float Scale(string p) => p switch
        {
            "tweed" => 9, "pinstripe" => 5, "chalk" => 4, "check" => 5, "knit" => 10, "herringbone" => 8, "sequin" => 12, "stripe" => 5, "dots" => 9, "floral" => 5, "houndstooth" => 9, _ => 0
        };

        static bool Spot(int x, int y, int cx, int cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r;
        static bool Flower(int x, int y, int cx, int cy, float r)
        {
            float dx = x - cx, dy = y - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
            return d > 1.2f && d < r * (.62f + .38f * Mathf.Cos(5 * Mathf.Atan2(dy, dx)));
        }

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
                    "stripe" => x % 16 < 6 ? 1.55f : .92f,
                    "dots" => Spot(x, y, 8, 8, 3.2f) || Spot(x, y, 24, 24, 3.2f) ? 1.8f : .94f,
                    "floral" => Flower(x, y, 9, 10, 5.5f) ? 1.75f : Flower(x, y, 25, 24, 4.2f) ? 1.45f : Spot(x, y, 24, 8, 1.6f) || Spot(x, y, 8, 25, 1.6f) ? .6f : .95f,
                    "houndstooth" => (x / 8 + y / 8) % 2 == 0 ? x / 8 % 2 == 0 ? 1.5f : .8f : (x + y) % 8 < 4 ? 1.5f : .8f,
                    _ => 1
                };
                t.SetPixel(x, y, new Color(k / 2, k / 2, k / 2, 1));
            }
            t.Apply();
            return made[pattern] = t;
        }
    }
}
