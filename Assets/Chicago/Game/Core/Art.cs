using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
    public enum Lit { Street, Roof, Unlit }
    public enum Glow { Always, Lamps, Windows }

    /// <summary>What a static piece is drawn with, by name: can be put together on any thread, unlike a Material.</summary>
    public readonly struct Look : System.IEquatable<Look>
    {
        public readonly string Texture, Own;
        public readonly Lit Lit;
        public readonly Glow Glow;
        public readonly bool Additive, Cull;

        /// <param name="own">Set apart from other pieces with the same picture: a room's name, or shadow, fog or feet.</param>
        public Look(string texture, Lit lit, Glow glow = Glow.Always, bool additive = false, bool cull = false, string own = "")
        {
            Texture = texture ?? "";
            Lit = lit;
            Glow = glow;
            Additive = additive;
            Cull = cull;
            Own = own;
        }

        public bool Equals(Look o) => Lit == o.Lit && Glow == o.Glow && Additive == o.Additive && Cull == o.Cull && Texture == o.Texture && Own == o.Own;
        public override bool Equals(object o) => o is Look l && Equals(l);
        public override int GetHashCode() => System.HashCode.Combine(Texture, Own, Lit, Glow, Additive, Cull);
    }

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
        static Material spriteLit, spriteUnlit, pixelLit, pixelUnlit;
        /// <summary>U008.5: furniture and props drawn as pixel art: logical name -> the pixel picture's size in its own pixels.</summary>
        static Dictionary<string, Vector2> pixelProps = new();
        /// <summary>U008.5: which pixel figures have which sheets ("main", "aim", "tommy", "down").</summary>
        static Dictionary<string, HashSet<string>> pixelFigures = new();
        static readonly HashSet<Texture> pixelTextures = new();
        static Texture2D softShadow, beam;

        public static string CustomFolder => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "custom");

        public static void Load()
        {
            textures.Clear();
            sprites.Clear();
            materials.Clear();
            looks.Clear();
            trunks.Clear();
            softShadow = beam = null;
            specs = CityFiles.Load<Dictionary<string, SpriteSpec>>("specs");
            // U002.5: every picture of a vehicle at the vehicles' new size (bodies, tyres, scenery cars, a parking bay)
            foreach (var (name, spec) in specs)
                if (Widening.IsVehicleProp(name) || name == "decals/parking_bay") spec.display_size *= Widening.Cars;
            worldShader = Shader.Find("Chicago/World");
            spriteShader = Shader.Find("Chicago/Sprite");
            spriteLit = new Material(spriteShader);
            spriteUnlit = new Material(spriteShader);
            spriteUnlit.SetFloat("_Lit", 0);
            pixelLit = new Material(spriteShader) { name = "pixel" };
            pixelLit.SetFloat("_Pixel", 1);
            pixelUnlit = new Material(pixelLit);
            pixelUnlit.SetFloat("_Lit", 0);
            LoadPixels();
            Reloaded?.Invoke();
        }

        /// <summary>U012: the pictures were read anew (the figures made at run time are given again).</summary>
        public static event System.Action Reloaded;
        /// <summary>U012: Load has been called.</summary>
        public static bool Ready => specs != null;

        /// <summary>
        /// U012: a figure made at run time (the Character Studio's), as if its sheets were among the shipped ones: "main", "aim",
        /// "tommy", "down", laid out as Resources/Art/px/people has them. Anything of the same name before goes.
        /// </summary>
        public static void AddFigure(string who, IReadOnlyDictionary<string, Texture2D> sheets)
        {
            foreach (var kind in new[] { "main", "aim", "tommy", "down" })
            {
                string name = "px/people/" + who + (kind == "main" ? "" : "_" + kind);
                Forget(name);
                if (!sheets.TryGetValue(kind, out var t) || t == null) continue;
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                pixelTextures.Add(t);
                textures[name] = t;
            }
            pixelFigures[who] = new HashSet<string>(sheets.Keys);
        }

        /// <summary>U012: a figure made at run time, no more.</summary>
        public static void RemoveFigure(string who)
        {
            foreach (var kind in new[] { "", "_aim", "_tommy", "_down" }) Forget("px/people/" + who + kind);
            pixelFigures.Remove(who);
        }

        /// <summary>U008.5: what there is in pixel art (nothing with the old look).</summary>
        static void LoadPixels()
        {
            pixelProps = new Dictionary<string, Vector2>();
            pixelFigures = new Dictionary<string, HashSet<string>>();
            pixelTextures.Clear();
            if (!Visuals.Pixel) return;
            try
            {
                var props = CityFiles.Load<PixelProps>("px_props");
                if (props?.kinds != null) foreach (var (name, size) in props.kinds) if (size is { Length: 2 }) pixelProps[name] = new Vector2(size[0], size[1]);
            }
            catch (System.Exception e) { Debug.LogWarning("No pixel props: " + e.Message); }
            try
            {
                var people = CityFiles.Load<PixelPeople>("px_people");
                if (people?.figures != null) foreach (var (who, sheets) in people.figures) pixelFigures[who] = new HashSet<string>(sheets);
            }
            catch (System.Exception e) { Debug.LogWarning("No pixel people: " + e.Message); }
        }

#pragma warning disable 0649
        class PixelProps { public Dictionary<string, float[]> kinds; }
        class PixelPeople { public Dictionary<string, string[]> figures; }
#pragma warning restore 0649

        /// <summary>U008.5: this furniture or prop is drawn in pixel art.</summary>
        public static bool IsPixel(string name) => name != null && (pixelProps.ContainsKey(name) || name.StartsWith("px/"));

        /// <summary>U008.5: a pixel figure and its sheet ("main", "aim", "tommy", "down"), if there is one.</summary>
        public static bool HasFigure(string who, string sheet = "main") => pixelFigures.TryGetValue(who, out var s) && s.Contains(sheet);

        /// <summary>
        /// U008.5: how large a picture is drawn that stands for something this large: a pixel one keeps its art pixels square and
        /// the lab's size, so its outline falls just outside the thing (whose place, collision and seats are as they were).
        /// </summary>
        public static Vector2 Drawn(string name, Vector2 size)
        {
            if (name == null || !pixelProps.TryGetValue(name, out var px)) return size;
            Vector2 display = Size(name);
            if (display.x <= 0 || display.y <= 0) return size;
            return Vector2.Scale(size, new Vector2(px.x * Visuals.ArtPixel / display.x, px.y * Visuals.ArtPixel / display.y));
        }

        /// <summary>The file a picture is read from: U008.5's pixel version where there is one.</summary>
        static string FileOf(string name) => pixelProps.ContainsKey(name) ? "px/" + name : name;

        public static SpriteSpec Spec(string name) => specs.TryGetValue(name, out var s) ? s : null;
        public static bool Has(string name) => specs.ContainsKey(name);
        public static Vector2 Size(string name) => Spec(name)?.display_size ?? new Vector2(32, 32);
        public static Material SpriteLit => spriteLit;
        public static Material SpriteUnlit => spriteUnlit;

        /// <summary>How many pictures are in memory.</summary>
        public static int Loaded => textures.Count;

        /// <summary>
        /// Every picture read ahead on Unity's loading thread, a few at a time, from the front page on: otherwise the
        /// first time somebody in a new coat comes round the corner the game would wait for the disk.
        /// </summary>
        public static IEnumerator Warm(DistrictData data)
        {
            // each takes as long to paint as a frame lasts, and the first is wanted in the middle of a fight
            for (int k = 0; k < splats.Length; k++) { Splat(k); yield return null; }
            var names = new HashSet<string>(specs.Keys);
            foreach (var b in data.buildings) foreach (var f in b.faces) { names.Add(f.tex); names.Add(f.lit); }
            foreach (var who in Appearances.All())
                foreach (var (pose, sheet) in new[] { ("", "main"), ("_down", "down"), ("_aim", "aim"), ("_tommy", "tommy") })
                    if (!Visuals.Pixel) names.Add("people/" + who + pose);
                    else if (HasFigure(who, sheet)) names.Add("px/people/" + who + pose);
            var going = new List<(string name, ResourceRequest request)>();
            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name) || textures.ContainsKey(name)) continue;
                going.Add((name, Resources.LoadAsync<Texture2D>("Art/" + FileOf(name))));
                while (going.Count >= 4)
                {
                    yield return null;
                    Take();
                }
            }
            while (going.Count > 0) { yield return null; Take(); }

            void Take()
            {
                for (int i = going.Count - 1; i >= 0; i--)
                {
                    if (!going[i].request.isDone) continue;
                    if (going[i].request.asset != null) Texture(going[i].name);   // in memory now: this only looks it up
                    going.RemoveAt(i);
                }
            }
        }

        public static Texture2D Texture(string name)
        {
            if (string.IsNullOrEmpty(name)) return Texture2D.whiteTexture;
            if (textures.TryGetValue(name, out var t)) return t;
            string file = FileOf(name);
            t = Custom(file);
            if (t == null) t = Resources.Load<Texture2D>("Art/" + file);
            if (t == null)
            {
                Debug.LogWarning("No picture for " + name);
                t = Texture2D.grayTexture;
            }
            string kind = Spec(name)?.kind;
            t.wrapMode = kind is "tile" or "strip" || name.StartsWith("facades/") || name.StartsWith("fences/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (file.StartsWith("px/"))
            {
                // the pixel art's even pixels come from the shader, which wants the texture filtered: only its seams blend
                pixelTextures.Add(t);
                t.filterMode = FilterMode.Bilinear;
            }
            return textures[name] = t;
        }

        /// <summary>
        /// U008.5: lets go of a picture nobody draws any more (the cars' parts at another size): its sprites go now, the
        /// texture when Resources.UnloadUnusedAssets next runs (unloading it by hand left a dead texture to be read again).
        /// </summary>
        public static void Forget(string name)
        {
            if (!textures.TryGetValue(name, out var t)) return;
            textures.Remove(name);
            pixelTextures.Remove(t);
            var gone = new List<(string, int)>();
            foreach (var (key, s) in sprites) if (s != null && s.texture == t) gone.Add(key);
            foreach (var key in gone) { UnityEngine.Object.DestroyImmediate(sprites[key]); sprites.Remove(key); }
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

        static readonly Dictionary<(string, int), Sprite> trunks = new();
        static readonly ushort[] Fan = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6, 0, 6, 7, 0, 7, 8, 0, 8, 9, 0, 9, 10, 0, 10, 11 };

        /// <summary>
        /// U005: the same cell, of which only the round middle is drawn: a figure's trunk and head without what reaches out
        /// from it. Measured in the baker's pixels (a cell is that many wide and high): how far above the cell's middle, and the radius.
        /// </summary>
        public static Sprite Trunk(string name, int cols, int rows, int frame, float cell, float up, float radius)
        {
            if (trunks.TryGetValue((name, frame), out var s) && s != null) return s;
            var t = Texture(name);
            float w = t.width / (float)cols, h = t.height / (float)rows;
            s = Sprite.Create(t, new Rect(frame % cols * w, t.height - (frame / cols + 1) * h, w, h), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
            var v = new Vector2[12];
            // in the cell's own pixels across, so a cell taller than it is wide keeps the circle round (U008.5)
            for (int k = 0; k < 12; k++) v[k] = new Vector2(w * (.5f + Mathf.Cos(k * Mathf.PI / 6f) * radius / cell), h * .5f + w * (up + Mathf.Sin(k * Mathf.PI / 6f) * radius) / cell);
            s.OverrideGeometry(v, Fan);
            return trunks[(name, frame)] = s;
        }

        /// <summary>A sprite object of the given size in map pixels.</summary>
        public static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Vector2 size, int order, bool lit = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = SpriteMaterial(sprite, lit);
            r.sortingOrder = order;
            Scale(r, size);
            return r;
        }

        /// <summary>U008.5: the material a sprite of this picture is drawn with: pixel art keeps its pixels even.</summary>
        public static Material SpriteMaterial(Sprite sprite, bool lit = true) =>
            sprite != null && pixelTextures.Contains(sprite.texture) ? lit ? pixelLit : pixelUnlit : lit ? spriteLit : spriteUnlit;

        public static bool IsPixelTexture(Texture t) => t != null && pixelTextures.Contains(t);

        public static void Scale(SpriteRenderer r, Vector2 size)
        {
            Vector2 px = r.sprite.rect.size;
            r.transform.localScale = new Vector3(size.x / px.x * Map.Unit, size.y / px.y * Map.Unit, 1f);
        }

        static readonly Dictionary<Look, Material> looks = new();

        public static Material World(Look l)
        {
            if (looks.TryGetValue(l, out var m) && m != null) return m;
            if (l.Own is "fog" or "feet")
            {
                m = new Material(Shader.Find("Chicago/Fog")) { name = l.Own, mainTexture = Texture("fx/fog") };
                if (l.Own == "feet") m.SetFloat("_Feet", 1);
            }
            else if (l.Texture == "soft_shadow") m = World(l.Texture, SoftShadow, l.Lit, l.Glow, l.Additive, l.Cull, l.Own);
            else m = World(l.Texture, l.Texture == "" ? Texture2D.whiteTexture : Texture(l.Texture), l.Lit, l.Glow, l.Additive, l.Cull, l.Own);
            return looks[l] = m;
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
            if (IsPixelTexture(texture)) m.SetFloat("_Pixel", 1);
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

        /// <summary>U004: a soft white dot, to be tinted (an ember, a puff of smoke).</summary>
        public static Texture2D SoftDot
        {
            get
            {
                if (softDot != null) return softDot;
                return softDot = Make("soft_dot", 32, (x, y) =>
                {
                    float a = Mathf.Clamp01(1f - new Vector2(x - .5f, y - .5f).magnitude * 2f);
                    return new Color(1, 1, 1, a * a);
                });
            }
        }
        static Texture2D softDot;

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
