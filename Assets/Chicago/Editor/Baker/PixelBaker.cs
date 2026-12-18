using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Chicago.EditorTools
{
    /// <summary>
    /// U008.5: bakes every figure the game draws (Outfit.All) as raw data for pixel art seen straight down (0 degrees) into
    /// Library/ChicagoBake; Tools/art/pixel_people.py finishes them into the game's sheets. Ported from the visual lab's
    /// FigureBaker (its p0 sheets). Per figure ID:
    ///   p0_ID.png        16 directions (rows) x 10 poses: 0 standing, 1-8 walking, 9 seated; 48 x 54 art-pixel cells
    ///   p0_ID_aim.png    (armed) 16 x 9: the .45 held out, 0 standing, 1-8 walking; 60 x 60 cells
    ///   p0_ID_tommy.png  (Mercer) 16 x 9: the Thompson at the hip, the same poses; 60 x 60 cells
    ///   p0_ID_down.png   one 72 x 72 cell: lying on the ground, head to the top of the picture (bake.gd's raw_ID_down; the game turns it)
    ///   px_ID.json       the materials by number: hex, roughness, metal, pattern, part
    /// and bake.json, the cells. Row d faces 2 pi d / 16 (the game's angle: 0 east, clockwise on screen). Every cell is drawn at
    /// Over x Over samples per art pixel, the person's position (the feet; the hips when seated; the body lying down) at its
    /// centre. A sample holds R: material number / 255, G: 0.5 + N.L / 2 for the key light, B: height above the ground / 2 m.
    /// Batch, with graphics (it draws): Unity -batchmode -projectPath . -executeMethod Chicago.EditorTools.PixelBaker.Bake -quit
    /// -logFile bake.log [-bakeOnly mercer,cop]
    /// </summary>
    public static class PixelBaker
    {
        public const string ShaderPath = "Assets/Chicago/Editor/Baker/ChicagoBake.shader", OutDir = "Library/ChicagoBake";
        const int Dirs = 16, Over = 6, DataPass = 1;
        // the lab's scale: the game drew a 128 px, 2.5 m cell at 91/128 * .9 map pixels a texel; an art pixel is 600/540 map pixels
        const float Span = 2.5f, MapPerMetre = 128f / Span * (91f / 128f * .9f), ArtPerMetre = MapPerMetre / (600f / 540f);

        /// <summary>A kind of sheet: name, file suffix, pose kind, columns, rows, cell size in art pixels.</summary>
        public sealed class Sheet
        {
            public readonly string Name, Suffix, Kind;
            public readonly int Cols, Rows, W, H;

            public Sheet(string name, string suffix, string kind, int cols, int rows, int w, int h)
            {
                Name = name; Suffix = suffix; Kind = kind; Cols = cols; Rows = rows; W = w; H = h;
            }
        }

        public static readonly Sheet Main = new("main", "", "", 10, Dirs, 48, 54),
            Aim = new("aim", "_aim", "aim", 9, Dirs, 60, 60),
            Tommy = new("tommy", "_tommy", "tommy", 9, Dirs, 60, 60),
            Down = new("down", "_down", "down", 1, 1, 72, 72);
        static readonly Sheet[] AllSheets = { Main, Aim, Tommy, Down };

        [MenuItem("Chicago/Art/Bake pixel people (raw)")]
        public static void Bake()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) throw new Exception($"[ChicagoBake] the bake shader is missing: {ShaderPath}");
            if (!shader.isSupported) throw new Exception("[ChicagoBake] the bake shader cannot run here: no graphics device (not with -nographics)");
            string dir = Path.GetFullPath(OutDir);
            Directory.CreateDirectory(dir);
            var only = Only();
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var failed = new List<string>();
            int done = 0, total = only?.Count ?? Outfit.All.Count;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                File.WriteAllText(Path.Combine(dir, "bake.json"), Manifest());
                foreach (var (id, outfit) in Outfit.All)
                {
                    if (only != null && !only.Contains(id)) continue;
                    if (!Application.isBatchMode && EditorUtility.DisplayCancelableProgressBar("Baking pixel people", id, (float)(done + failed.Count) / total)) break;
                    try
                    {
                        BakeOne(id, outfit, material, dir);
                        done++;
                    }
                    catch (Exception e)
                    {
                        failed.Add(id);
                        Debug.LogError($"[ChicagoBake] {id} failed, going on with the others: {e}");
                    }
                }
            }
            finally
            {
                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                Object.DestroyImmediate(material);
                Solid.Clear();
                Weave.Clear();
            }
            if (only != null)
                foreach (var id in only.Where(i => !Outfit.All.ContainsKey(i))) Debug.LogWarning($"[ChicagoBake] no figure called {id}");
            Debug.Log($"[ChicagoBake] {done} figures baked in {clock.Elapsed.TotalSeconds:0} s -> {dir}" + (failed.Count > 0 ? $"; FAILED: {string.Join(", ", failed)}" : ""));
            if (failed.Count > 0) throw new Exception($"[ChicagoBake] {failed.Count} figure(s) failed: {string.Join(", ", failed)} (the others were written)");
        }

        /// <summary>-bakeOnly a,b,c on the command line: only those figures.</summary>
        static HashSet<string> Only()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bakeOnly");
            if (i < 0 || i + 1 >= args.Length) return null;
            return new HashSet<string>(args[i + 1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()));
        }

        /// <summary>The sheets a figure has: the main poses and lying down always, aiming when armed, the Thompson for Mercer.</summary>
        public static IEnumerable<Sheet> SheetsOf(Outfit o)
        {
            yield return Main;
            if (o.Armed) yield return Aim;
            if (o.Tommy) yield return Tommy;
            yield return Down;
        }

        static void BakeOne(string id, Outfit outfit, Material material, string dir)
        {
            var rig = new FigureRig(outfit);
            var sheets = SheetsOf(outfit).ToList();
            foreach (var s in AllSheets.Except(sheets))
            {
                string stale = Path.Combine(dir, $"p0_{id}{s.Suffix}.png");
                if (File.Exists(stale)) File.Delete(stale);
            }
            foreach (var s in sheets) Render(rig, material, s, Path.Combine(dir, $"p0_{id}{s.Suffix}.png"));
            File.WriteAllText(Path.Combine(dir, $"px_{id}.json"), Materials(rig));
            Debug.Log($"[ChicagoBake] {id}: {string.Join(", ", sheets.Select(s => s.Name))}; {rig.Cloths.Count} materials");
        }

        static string F(float f) => f.ToString(CultureInfo.InvariantCulture);

        static string Materials(FigureRig rig) =>
            "{" + string.Join(",", rig.Cloths.Select(c =>
                $"\"{c.Number}\":{{\"hex\":\"{c.Hex}\",\"rough\":{F(c.Rough)},\"metal\":{F(c.Metal)},\"pattern\":\"{c.Pattern}\",\"part\":\"{c.Part ?? ""}\"}}")) + "}";

        /// <summary>The cells, for the finisher: sizes in art pixels and where the person's position is in them.</summary>
        static string Manifest() =>
            $"{{\"over\":{Over},\"art_per_metre\":{F(ArtPerMetre)},\"sheets\":{{" + string.Join(",", AllSheets.Select(s =>
                $"\"{s.Name}\":{{\"suffix\":\"{s.Suffix}\",\"cols\":{s.Cols},\"rows\":{s.Rows},\"w\":{s.W},\"h\":{s.H},\"cx\":{F(s.W / 2f)},\"cy\":{F(s.H / 2f)}}}")) + "}}";

        static RenderTexture Target(int w, int h)
        {
            var t = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { sRGB = false, msaaSamples = 1 })
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            if (!t.Create()) throw new Exception($"[ChicagoBake] no {w} x {h} render target");
            return t;
        }

        static void Render(FigureRig rig, Material material, Sheet sheet, string path)
        {
            int w = sheet.W * Over, h = sheet.H * Over;
            var target = Target(w * sheet.Cols, h * sheet.Rows);
            // straight down from 10 m: the picture's up is north (-Z), its right east (+X)
            Vector3 up = new(0, 0, -1), back = new(0, 1, 0), from = back * 10f;
            var view = Matrix4x4.identity;
            view.SetRow(0, new Vector4(1, 0, 0, -from.x));
            view.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, from)));
            view.SetRow(2, new Vector4(back.x, back.y, back.z, -Vector3.Dot(back, from)));
            float spanX = sheet.W / ArtPerMetre, spanY = sheet.H / ArtPerMetre;
            var proj = Matrix4x4.Ortho(-spanX / 2, spanX / 2, -spanY / 2, spanY / 2, .05f, 30f);
            var cmd = new CommandBuffer { name = "Chicago bake" };
            var props = new MaterialPropertyBlock();
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                for (int d = 0; d < sheet.Rows; d++)
                {
                    for (int c = 0; c < sheet.Cols; c++)
                    {
                        rig.Pose(sheet.Kind, c);
                        // bake.gd: each row faces its direction; lying down is turned to -90 degrees, the head to the top
                        rig.Face(sheet.Kind == "down" ? -Mathf.PI * .5f : Mathf.PI * 2 * d / Dirs);
                        cmd.SetViewport(new Rect(c * w, (sheet.Rows - 1 - d) * h, w, h));
                        cmd.SetViewProjectionMatrices(view, proj);
                        foreach (var (part, at) in rig.Parts())
                        {
                            var cloth = part.Cloth;
                            props.SetVector("_C", new Vector4(cloth.Color.r, cloth.Color.g, cloth.Color.b, 1));
                            props.SetVector("_M", new Vector4(cloth.Rough, cloth.Metal, Weave.Scale(cloth.Pattern), cloth.Number / 255f));
                            props.SetVector("_ToEye", back);
                            props.SetTexture("_Weave", Weave.Of(cloth.Pattern));
                            cmd.DrawMesh(part.Mesh, at, material, 0, DataPass, props);
                        }
                    }
                    Graphics.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                    cmd.SetRenderTarget(target);
                }
                Save(target, path);
            }
            finally
            {
                cmd.Release();
                Object.DestroyImmediate(target);
            }
        }

        static void Save(RenderTexture target, string path)
        {
            var was = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = was;
                Object.DestroyImmediate(image);
            }
        }
    }

    /// <summary>
    /// Small cloth patterns, bake.gd's Weave (how much lighter or darker the thread is; half grey: unchanged), mapped over the
    /// figures in the shader's painted pass. The pixel pass does not use them; they stay so the materials are bake.gd's.
    /// "sequin" is the game's own (the Bird's gown): a few bright points.
    /// </summary>
    static class Weave
    {
        static readonly Dictionary<string, Texture2D> made = new();

        public static float Scale(string p) => p switch
        {
            "tweed" => 9, "pinstripe" => 5, "chalk" => 4, "check" => 5, "knit" => 10, "herringbone" => 8, "sequin" => 12, _ => 0
        };

        public static void Clear()
        {
            foreach (var t in made.Values)
                if (t != null) Object.DestroyImmediate(t);
            made.Clear();
        }

        public static Texture2D Of(string pattern)
        {
            pattern ??= "";
            if (made.TryGetValue(pattern, out var t) && t != null) return t;
            const int n = 32;
            t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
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
