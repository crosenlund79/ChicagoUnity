using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Chicago.Characters
{
    /// <summary>
    /// Draws a ModularCharacter as the game draws people: pixel art seen straight down. The Editor's PixelBaker and
    /// Tools/art/pixel_people.py, put together for a running game, so any appearance can have the game's own sheets:
    ///   var sheets = new PixelFigure(catalogue);
    ///   Texture2D main = sheets.Bake(character, PixelFigure.Main);   // 16 directions x 10 poses, as Art/px/people/mercer.png
    /// </summary>
    public sealed class PixelFigure : IDisposable
    {
        public const int Dirs = 16, Over = 6;
        /// <summary>U012: changes when the sheets come out differently, so cached ones are made again.</summary>
        public const int Version = 1;
        // PixelBaker's scale: art pixels a metre
        public const float ArtPerMetre = 128f / 2.5f * (91f / 128f * .9f) / (600f / 540f);

        /// <summary>A kind of sheet: the pose kind, columns, rows, cell size in art pixels.</summary>
        public sealed class Sheet
        {
            public readonly string Suffix, Kind;
            public readonly int Cols, Rows, W, H;
            public Sheet(string suffix, string kind, int cols, int rows, int w, int h) { Suffix = suffix; Kind = kind; Cols = cols; Rows = rows; W = w; H = h; }
        }

        public static readonly Sheet Main = new("", "", 10, Dirs, 48, 54), Aim = new("_aim", "aim", 9, Dirs, 60, 60),
            Tommy = new("_tommy", "tommy", 9, Dirs, 60, 60), Down = new("_down", "down", 1, 1, 72, 72);

        static readonly int Data = Shader.PropertyToID("_Data");
        readonly Material material;
        readonly CommandBuffer cmd = new() { name = "Chicago pixel figure" };
        readonly List<Mesh> baked = new();
        RenderTexture target;
        Texture2D back;

        public PixelFigure(WardrobeCatalog catalog) => material = new Material(catalog.dataShader) { hideFlags = HideFlags.HideAndDontSave };

        public void Dispose()
        {
            cmd.Release();
            Object.Destroy(material);
            if (target != null) target.Release();
            Object.Destroy(target);
            Object.Destroy(back);
            foreach (var m in baked) Object.Destroy(m);
        }

        // ------------------------------------------------------------------ the figure's data, straight down

        /// <summary>Draws the figure as it stands now into the target: R the material's number, G the light, B the height, over the centre of a cell.</summary>
        void Draw(ModularCharacter who, Matrix4x4 toCell, int w, int h)
        {
            var view = Matrix4x4.identity;   // from 10 m up, the picture's up is +Z (north)
            view.SetRow(0, new Vector4(1, 0, 0, 0));
            view.SetRow(1, new Vector4(0, 0, 1, 0));
            view.SetRow(2, new Vector4(0, 1, 0, -10));
            float x = w / ArtPerMetre / 2, y = h / ArtPerMetre / 2;
            cmd.Clear();
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-x, x, -y, y, .05f, 30));
            int skins = 0;
            foreach (var p in who.Visible())
            {
                var mesh = p.Mesh;
                if (p.Renderer is SkinnedMeshRenderer skin)
                {
                    if (skins == baked.Count) baked.Add(new Mesh { hideFlags = HideFlags.HideAndDontSave });
                    skin.BakeMesh(mesh = baked[skins++], true);
                }
                cmd.SetGlobalVector(Data, new Vector4(p.Cloth.Number / 255f, 0, 0, 0));
                var at = toCell * p.Renderer.transform.localToWorldMatrix;
                for (int s = 0; s < mesh.subMeshCount; s++) cmd.DrawMesh(mesh, at, material, s, 0);
            }
            Graphics.ExecuteCommandBuffer(cmd);
        }

        Color32[] Read(int w, int h)
        {
            var was = RenderTexture.active;
            RenderTexture.active = target;
            back.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            RenderTexture.active = was;
            return back.GetPixels32();
        }

        void Size(int w, int h)
        {
            if (target != null && target.width == w && target.height == h) return;
            if (target != null) target.Release();
            Object.Destroy(target);
            Object.Destroy(back);
            target = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { sRGB = false, msaaSamples = 1 }) { hideFlags = HideFlags.HideAndDontSave };
            target.Create();
            back = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave };
        }

        static readonly FigurePose work = new(), kept = new();

        static Matrix4x4 Facing(ModularCharacter who, float angle) =>
            Matrix4x4.Rotate(Quaternion.Euler(0, angle * Mathf.Rad2Deg + 90, 0)) * who.transform.worldToLocalMatrix;

        // ------------------------------------------------------------------ whole sheets

        /// <summary>The raw cells of a sheet, the figure posed for each as the baker does it, then left as it stood.</summary>
        List<Color32[]> Cells(ModularCharacter who, Sheet sheet, IEnumerable<(int d, int c)> which)
        {
            int w = sheet.W * Over, h = sheet.H * Over;
            Size(w, h);
            var all = new List<Color32[]>();
            FigurePose.Blend(who.Pose, who.Pose, 0, kept);
            try
            {
                foreach (var (d, c) in which)
                {
                    Poses.Sheet(work, who.PoseBody, sheet.Kind, c);
                    who.SetPose(work);
                    Draw(who, Facing(who, sheet.Kind == "down" ? -Mathf.PI * .5f : Mathf.PI * 2 * d / Dirs), sheet.W, sheet.H);
                    all.Add(Read(w, h));
                }
            }
            finally { who.SetPose(kept); }
            return all;
        }

        /// <summary>One of the game's sheets for this figure as it is dressed now. Takes about a second for the main one; the texture is yours.</summary>
        public Texture2D Bake(ModularCharacter who, Sheet sheet)
        {
            var which = new List<(int, int)>();
            for (int d = 0; d < sheet.Rows; d++)
            for (int c = 0; c < sheet.Cols; c++) which.Add((d, c));
            var cells = Cells(who, sheet, which);
            var finish = new Finisher(who.Cloths, cells);
            int W = sheet.Cols * sheet.W, H = sheet.Rows * sheet.H;
            var all = new Color32[W * H];
            for (int n = 0; n < cells.Count; n++)
            {
                var (d, c) = which[n];
                var px = finish.Cell(cells[n], sheet.W, sheet.H, c * sheet.W, d * sheet.H);
                for (int y = 0; y < sheet.H; y++)   // a texture's first row is its lowest
                    Array.Copy(px, y * sheet.W, all, (H - 1 - d * sheet.H - y) * W + c * sheet.W, sheet.W);
            }
            return Picture(all, W, H, "pixel figure");
        }

        static Texture2D Picture(Color32[] px, int w, int h, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ the figure as it stands now

        Finisher live;
        ModularCharacter liveOf;

        /// <summary>Call when the appearance has changed: the next Live works out its materials' weights again.</summary>
        public void Forget() => live = null;

        /// <summary>The figure as it stands and faces now, one cell of w by h art pixels, into a texture (made if null). turn: degrees the view is turned by; 0 has world +Z at the top.</summary>
        public void Live(ModularCharacter who, ref Texture2D into, float turn = 0, int w = 60, int h = 60)
        {
            if (live == null || liveOf != who)
            {
                // the weights go by how much of a whole sheet is of each material: a few of its cells say it well enough
                live = new Finisher(who.Cloths, Cells(who, Main, new[] { (0, 0), (4, 2), (8, 5), (12, 0), (2, 7) }));
                liveOf = who;
            }
            Size(w * Over, h * Over);
            Draw(who, Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0)) * Matrix4x4.Translate(-who.transform.position), w, h);
            var px = live.Cell(Read(w * Over, h * Over), w, h, 0, 0);
            var up = new Color32[px.Length];
            for (int y = 0; y < h; y++) Array.Copy(px, y * w, up, (h - 1 - y) * w, w);
            if (into == null || into.width != w || into.height != h)
            {
                Object.Destroy(into);
                into = Picture(up, w, h, "pixel figure, now");
                return;
            }
            into.SetPixels32(up);
            into.Apply();
        }

        // ------------------------------------------------------------------ the finisher

        /// <summary>
        /// pixel_people.py's pixels(), one cell at a time: which material fills most of an art pixel's 6 x 6 samples (small
        /// telling things count for more), which step of its ramp the light falls on, whether something above throws a shadow on
        /// it, and the dark outline.
        /// </summary>
        sealed class Finisher
        {
            readonly double[] weights = new double[256];
            readonly Color[][] ramps = new Color[256][];   // 0 to 255
            readonly bool[] sequins = new bool[256];

            public Finisher(IReadOnlyList<Cloth> cloths, List<Color32[]> raw)
            {
                var counts = new long[256];
                foreach (var cell in raw)
                    foreach (var p in cell)
                        if (p.a > 127) counts[p.r]++;
                double total = Math.Max(1, counts.Skip(1).Sum());
                var lifts = Lifts(cloths);
                foreach (var c in cloths)
                {
                    if (c.Number > 255) continue;
                    weights[c.Number] = Weight(c, counts[c.Number] / total);
                    ramps[c.Number] = Ramp(lifts.TryGetValue(c, out var l) ? l : c.Hex, c.Metal);
                    sequins[c.Number] = c.Pattern == "sequin";
                }
            }

            static Color Rgb(string hex)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out var c);
                return c;
            }

            static float Value(string hex) => Rgb(hex).maxColorComponent;

            static double Weight(Cloth c, double share)
            {
                float light = Value(c.Hex);
                if (c.Metal > .5f) return 1.9;
                if (share < .03 && light > .55f) return 1.9;
                if (share < .012 && c.Rough >= .89f && c.Tag != "fur") return .35;
                return light > .75f && share < .2 ? 1.3 : 1;
            }

            /// <summary>Five steps from shadow to light: shadows lean to blue, lights to amber.</summary>
            static Color[] Ramp(string hex, float metal)
            {
                Color.RGBToHSV(Rgb(hex), out float h, out float s, out float v);
                v = Mathf.Max(v, .13f);
                var steps = new Color[5];
                var ks = metal < .5f ? new[] { .44f, .56f, .82f, 1, 1.2f } : new[] { .40f, .60f, .90f, 1.25f, 1.6f };
                for (int i = 0; i < 5; i++)
                {
                    float k = ks[i], cold = Mathf.Max(0, 1 - k) * .42f, warm = Mathf.Max(0, k - 1) * .5f;
                    var c = Color.HSVToRGB(h, Mathf.Min(1, s * (1 + cold * .35f)), Mathf.Min(1, v * k + (k < 1 ? .02f : .03f)));
                    float r = c.r * (1 - cold * .55f) + warm * .10f, g = c.g * (1 - cold * .28f) + warm * .06f, b = c.b * (1 - cold * .05f) + cold * .05f;
                    steps[i] = new Color(Mathf.Min(1, r) * 255, Mathf.Min(1, g) * 255, Mathf.Min(1, b) * 255);
                }
                return steps;
            }

            /// <summary>A very dark hat on a dark coat is lifted, so the two can be told apart.</summary>
            static Dictionary<Cloth, string> Lifts(IReadOnlyList<Cloth> cloths)
            {
                var lifts = new Dictionary<Cloth, string>();
                foreach (var c in cloths)
                    if (c.Hex == "111529") lifts[c] = "40434f";   // the policeman's cap
                if (lifts.Count > 0) return lifts;
                Cloth hat = null, coat = cloths.FirstOrDefault(c => c.Tag == "coat");
                foreach (var c in cloths)
                    if (c.Tag == "hat" && c.Metal < .5f && (hat == null || Value(c.Hex) < Value(hat.Hex))) hat = c;
                if (hat == null || coat == null || Value(hat.Hex) >= .20f || Value(coat.Hex) >= .30f) return lifts;
                Color[] a = Ramp(hat.Hex, 0), b = Ramp(coat.Hex, 0);
                float close = 0;
                for (int i = 0; i < 5; i++) close += new Vector3(a[i].r - b[i].r, a[i].g - b[i].g, a[i].b - b[i].b).magnitude / 5;
                if (close >= 30) return lifts;
                float factor = Mathf.Max(1.94f, .30f / Mathf.Max(Value(hat.Hex), 1e-3f));
                foreach (var c in cloths)
                    if (c.Tag is "hat" or "hatshade" && c.Metal < .5f)
                    {
                        Color.RGBToHSV(Rgb(c.Hex), out float h, out float s, out float v);
                        lifts[c] = Cloth.HexOf(Color.HSVToRGB(h, s * .32f, Mathf.Min(1, v * factor)));
                    }
                return lifts;
            }

            /// <param name="raw">the samples, the lowest row first, as ReadPixels gives them</param>
            /// <param name="ox">the cell's place in its sheet, for the sequins</param>
            /// <returns>the art pixels, the top row first</returns>
            public Color32[] Cell(Color32[] raw, int w, int h, int ox, int oy)
            {
                var m = new int[w * h];
                var l = new double[w * h];
                var z = new double[w * h];
                var score = new double[256];
                var sumL = new double[256];
                var sumZ = new double[256];
                var count = new int[256];
                var seen = new List<int>(36);
                int rw = w * Over, rh = h * Over;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int solid = 0;
                    seen.Clear();
                    for (int j = 0; j < Over; j++)
                    {
                        int at = (rh - 1 - (y * Over + j)) * rw + x * Over;
                        for (int i = 0; i < Over; i++)
                        {
                            var p = raw[at + i];
                            if (p.a <= 127 || p.r == 0) continue;
                            solid++;
                            if (count[p.r]++ == 0) seen.Add(p.r);
                            sumL[p.r] += p.g / 255.0;
                            sumZ[p.r] += p.b / 255.0 * 2;
                        }
                    }
                    if (solid == 0) continue;
                    int best = 0;
                    double most = 0;
                    seen.Sort();
                    foreach (int k in seen)
                        if (count[k] * weights[k] > most) { best = k; most = count[k] * weights[k]; }
                    int o = y * w + x;
                    if (solid >= Over * Over * .42 && best > 0)
                    {
                        m[o] = best;
                        l[o] = sumL[best] / count[best];
                        z[o] = sumZ[best] / count[best];
                    }
                    foreach (int k in seen) { count[k] = 0; sumL[k] = sumZ[k] = score[k] = 0; }
                }
                // a neighbour's value, 0 beyond the cell: At(a, o, 1, 0) is the one to the left, as shift(a, 1, 0) has it
                int M(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : m[y * w + x];
                double Z(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : z[y * w + x];

                var step = new int[w * h];
                for (int o = 0; o < step.Length; o++) step[o] = 1 + (l[o] >= .40 ? 1 : 0) + (l[o] >= .60 ? 1 : 0) + (l[o] >= .84 ? 1 : 0);
                // whatever stands well above its upper-left neighbour throws a one pixel shadow on the lower right
                for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * w + x, dx = pass == 0 ? 1 : 0;
                    if (m[o] > 0 && M(x - dx, y - 1) > 0 && Z(x - dx, y - 1) - z[o] > .12) step[o] = Math.Max(step[o] - (dx == 1 ? 2 : 1), 1);
                }
                // raised edges: lit towards the light, a step darker away from it
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * w + x;
                    if (m[o] == 0) continue;
                    if (z[o] - Z(x - 1, y - 1) > .12 && z[o] > .9 && step[o] >= 2) step[o] = Math.Min(step[o] + 1, 4);
                    else if (z[o] - Z(x + 1, y + 1) > .12 && z[o] > 1.2) step[o] = Math.Max(step[o] - 1, 1);
                }
                // lone pixels of cloth join their neighbours' step
                var was = (int[])step.Clone();
                int S(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : was[y * w + x];
                var four = new int[4];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * w + x, k = m[o];
                    if (k == 0 || M(x - 1, y) != k || M(x + 1, y) != k) continue;
                    bool Same(int a, int b) => S(a, b) == was[o] && M(a, b) == k;
                    if (Same(x - 1, y) || Same(x + 1, y) || Same(x, y - 1) || Same(x, y + 1)) continue;
                    four[0] = S(x - 1, y); four[1] = S(x + 1, y); four[2] = S(x, y - 1); four[3] = S(x, y + 1);
                    Array.Sort(four);
                    step[o] = Mathf.Clamp((four[1] + four[2]) / 2, 1, 4);
                }
                var spot = Sparkles(m, step, w, h, ox, oy);
                var result = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * w + x;
                    if (m[o] > 0)
                    {
                        result[o] = spot != null && spot[o] ? new Color32(226, 222, 178, 255) : Px(ramps[m[o]][step[o]]);
                        continue;
                    }
                    // the outline: the neighbour's darkest step pushed towards night blue
                    int near = M(x - 1, y);
                    if (near == 0) near = M(x, y - 1);
                    if (near == 0) near = M(x + 1, y);
                    if (near == 0) near = M(x, y + 1);
                    if (near == 0) continue;
                    var d = ramps[near][0];
                    result[o] = Px(new Color(d.r * .42f + 9, d.g * .42f + 9, d.b * .42f + 17));
                }
                return result;
            }

            static Color32 Px(Color c) => new((byte)Mathf.Clamp(c.r, 0, 255), (byte)Mathf.Clamp(c.g, 0, 255), (byte)Mathf.Clamp(c.b, 0, 255), 255);

            /// <summary>A few sequins catch the light: scattered, never two side by side, not in the deepest shadow.</summary>
            bool[] Sparkles(int[] m, int[] step, int w, int h, int ox, int oy)
            {
                if (!sequins.Contains(true)) return null;
                var spot = new bool[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * w + x;
                    uint hash = unchecked((uint)(x + ox) * 73856093u ^ (uint)(y + oy) * 19349663u);
                    spot[o] = hash % 23 == 0 && sequins[m[o]] && step[o] >= 2;
                }
                var all = (bool[])spot.Clone();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (x > 0 && all[y * w + x - 1] || y > 0 && all[(y - 1) * w + x]) spot[y * w + x] = false;
                return spot;
            }
        }
    }
}
