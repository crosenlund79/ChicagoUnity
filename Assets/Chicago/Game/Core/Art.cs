using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
    public enum Lit { Street, Roof, Unlit }
    public enum Glow { Always, Lamps, Windows }

    /// <summary>
    /// Pictures by logical name ("cars/sedan"). A PNG in custom/graphics beside the game replaces the shipped
    /// one, whatever its resolution; anything missing is drawn as a plain square and never stops the game.
    /// </summary>
    public static class Art
    {
        static Dictionary<string, SpriteSpec> specs;
        static readonly Dictionary<string, Texture2D> textures = new();
        static readonly Dictionary<(string, int), Sprite> sprites = new();
        static readonly Dictionary<string, Material> materials = new();
        static Shader worldShader, spriteShader;
        static Material spriteLit, spriteUnlit;
        static Texture2D softShadow, beam;

        public static string CustomFolder => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "custom");

        public static void Load()
        {
            textures.Clear();
            sprites.Clear();
            materials.Clear();
            softShadow = beam = null;
            specs = CityFiles.Load<Dictionary<string, SpriteSpec>>("specs");
            worldShader = Shader.Find("Chicago/World");
            spriteShader = Shader.Find("Chicago/Sprite");
            spriteLit = new Material(spriteShader);
            spriteUnlit = new Material(spriteShader);
            spriteUnlit.SetFloat("_Lit", 0);
        }

        public static SpriteSpec Spec(string name) => specs.TryGetValue(name, out var s) ? s : null;
        public static bool Has(string name) => specs.ContainsKey(name);
        public static Vector2 Size(string name) => Spec(name)?.display_size ?? new Vector2(32, 32);
        public static Material SpriteLit => spriteLit;
        public static Material SpriteUnlit => spriteUnlit;

        public static Texture2D Texture(string name)
        {
            if (string.IsNullOrEmpty(name)) return Texture2D.whiteTexture;
            if (textures.TryGetValue(name, out var t)) return t;
            t = Custom(name);
            if (t == null) t = Resources.Load<Texture2D>("Art/" + name);
            if (t == null)
            {
                Debug.LogWarning("No picture for " + name);
                t = Texture2D.grayTexture;
            }
            string kind = Spec(name)?.kind;
            t.wrapMode = kind is "tile" or "strip" || name.StartsWith("facades/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            return textures[name] = t;
        }

        static Texture2D Custom(string name)
        {
            string path = Path.Combine(CustomFolder, "graphics", name + ".png");
            if (!File.Exists(path)) return null;
            try
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear };
                return t.LoadImage(File.ReadAllBytes(path)) ? t : null;
            }
            catch (IOException e) { Debug.LogWarning($"Could not read {path}: {e.Message}"); return null; }
        }

        /// <summary>The whole picture as a sprite one unit wide and high; scale it to its display size.</summary>
        public static Sprite Whole(string name) => Whole(name, Texture(name));

        public static Sprite Whole(string key, Texture2D t)
        {
            if (sprites.TryGetValue((key, -1), out var s)) return s;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
            return sprites[(key, -1)] = s;
        }

        /// <summary>One cell of a sheet, counted from the top left.</summary>
        public static Sprite Frame(string name, int cols, int rows, int frame)
        {
            if (sprites.TryGetValue((name, frame), out var s)) return s;
            var t = Texture(name);
            float w = t.width / (float)cols, h = t.height / (float)rows;
            s = Sprite.Create(t, new Rect(frame % cols * w, t.height - (frame / cols + 1) * h, w, h), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
            return sprites[(name, frame)] = s;
        }

        /// <summary>A sprite object of the given size in map pixels.</summary>
        public static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Vector2 size, int order, bool lit = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = lit ? spriteLit : spriteUnlit;
            r.sortingOrder = order;
            Scale(r, size);
            return r;
        }

        public static void Scale(SpriteRenderer r, Vector2 size)
        {
            Vector2 px = r.sprite.rect.size;
            r.transform.localScale = new Vector3(size.x / px.x * Map.Unit, size.y / px.y * Map.Unit, 1f);
        }

        public static Material World(string texture, Lit lit, Glow glow = Glow.Always, bool additive = false, bool cull = false) =>
            World(texture, texture == null ? Texture2D.whiteTexture : Texture(texture), lit, glow, additive, cull);

        public static Material World(string key, Texture2D texture, Lit lit, Glow glow = Glow.Always, bool additive = false, bool cull = false, string own = "")
        {
            string id = $"{key}|{lit}|{glow}|{additive}|{cull}|{own}";
            if (materials.TryGetValue(id, out var m)) return m;
            m = new Material(worldShader) { name = id, mainTexture = texture };
            m.SetFloat("_Lit", (float)lit);
            m.SetFloat("_Glow", (float)glow);
            m.SetFloat("_Dst", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Cull", (float)(cull ? CullMode.Back : CullMode.Off));
            return materials[id] = m;
        }

        public static Texture2D SoftShadow
        {
            get
            {
                if (softShadow != null) return softShadow;
                return softShadow = Make("soft_shadow", 64, (x, y) =>
                {
                    float a = Mathf.Clamp01(1f - new Vector2(x - .5f, y - .5f).magnitude * 2f);
                    return new Color(.02f, .02f, .04f, a * a * .85f);
                });
            }
        }

        /// <summary>A car's two headlamp beams on the road: lamps at the left edge, 320 px ahead and across.</summary>
        public static Texture2D Beam
        {
            get
            {
                if (beam != null) return beam;
                const float reach = 320f, spacing = 7.3f, half = .38f;
                return beam = Make("beam", 256, (u, v) =>
                {
                    float x = u * reach, y = v * reach - reach * .5f, a = 0;
                    float fall = Mathf.Pow(Mathf.Max(1f - u, 0), 1.3f) * Mathf.Clamp01(x / 14f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float lobe = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Atan2(y - s * spacing, x)) / half);
                        a += lobe * lobe * fall;
                    }
                    return new Color(1, 1, 1, Mathf.Clamp01(a * 1.1f));
                });
            }
        }

        static readonly Texture2D[] splats = new Texture2D[8];

        /// <summary>Blood on the ground: five splats thrown to the right, three pools.</summary>
        public static Texture2D Splat(int k)
        {
            if (splats[k] != null) return splats[k];
            var rng = new System.Random(1932 + k);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            var blobs = new List<Vector3>();
            if (k >= 5) for (int i = 0; i < 7; i++) blobs.Add(new Vector3(R(-.18f, .18f), R(-.14f, .14f), R(.2f, .32f)));
            else
            {
                blobs.Add(new Vector3(-.12f, 0, .2f));
                for (int i = 0; i < 9; i++) { float t = R(0, 1); blobs.Add(new Vector3(-.1f + t * .55f, R(-.2f, .2f) * t, Mathf.Lerp(.13f, .03f, t))); }
            }
            return splats[k] = Make("splat" + k, 128, (u, v) =>
            {
                float f = 0;
                foreach (var b in blobs) f += Mathf.Exp(-(new Vector2(u - .5f - b.x, v - .5f - b.y)).sqrMagnitude / (b.z * b.z));
                float inside = Simulation.MapMath.Smooth(.3f, .42f, f), rim = 1f - Simulation.MapMath.Smooth(.42f, .85f, f);
                Color c = Color.Lerp(new Color(.48f, .02f, .02f) * (1f - .35f * rim), new Color(.62f, .06f, .05f), .2f * Simulation.MapMath.Smooth(1.2f, 2.2f, f));
                c.a = inside * .95f;
                return c;
            });
        }

        delegate Color Pixel(float u, float v);

        static Texture2D Make(string name, int n, Pixel f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f((x + .5f) / n, (y + .5f) / n);
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }
    }
}
