using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;

namespace Chicago.Characters.Designer
{
    /// <summary>One material of a garment as a file has it. Whatever a file leaves out stays as the garment has it.</summary>
    public sealed class SavedMaterial
    {
        public string Channel;
        /// <summary>Red, green, blue and opacity, 0 to 255. What the fabric lets through by itself is not in it.</summary>
        public int[] Rgba;
        /// <summary>0 to 100.</summary>
        public int? Smoothness, Sheen;
        public string Fabric, Texture, Pattern;
    }

    public sealed class SavedGarment
    {
        public string Garment;
        public bool Visible = true;
        /// <summary>For later; nothing reads it.</summary>
        public float? Price;
        public List<SavedMaterial> Materials = new();
    }

    public sealed class SavedOutfit
    {
        public const string Kind = "chicago1932.outfit";
        public string Format = Kind;
        public int Version = DesignFiles.Version;
        public string Id = "", Name = "", Description = "";
        /// <summary>Whom it fits: man or woman.</summary>
        public string Body = "";
        public List<SavedGarment> Garments = new();
    }

    public sealed class SavedCharacter
    {
        public const string Kind = "chicago1932.character";
        public string Format = Kind;
        public int Version = DesignFiles.Version;
        public string Id = "", Name = "", Description = "";
        /// <summary>Whose build they have: a character of the catalogue.</summary>
        public string BasedOn = "";
        /// <summary>U012: the roles a citizen may have in the city (Roles.All), how often they turn up (0 to 10) and whether at all.</summary>
        public List<string> Occupations = new();
        public bool MaySpawn;
        public float SpawnWeight = 1;
        /// <summary>U012: "citizen" (somebody new for the city's crowds) or "named" (how one of the story's people looks).</summary>
        public string Purpose = "citizen";
        /// <summary>U012, for "named": whose look this is (the game's id: danny, rourke, augie...).</summary>
        public string Target = "";
        /// <summary>U012: switched on (a citizen turns up, a look is worn). Older files: as MaySpawn said.</summary>
        public bool Enabled = true;
        /// <summary>U012: the ready-made person this one was begun from (CitizenBases), for people to read.</summary>
        public string Base = "";
        /// <summary>U012: build and face (null: as the character they are based on).</summary>
        public SavedPhysique Physique;
        /// <summary>Body, head and hair.</summary>
        public List<SavedGarment> Person = new();
        public List<SavedGarment> Garments = new();
    }

    /// <summary>U012: a body's build and face; 1 is the figure as it is (brow: 0).</summary>
    public sealed class SavedPhysique
    {
        public float Height = 1, Girth = 1, Shoulders = 1, Legs = 1, Head = 1, Jaw = 1, Nose = 1, NoseLength = 1, Ears = 1, Brow;

        public static SavedPhysique Of(CharacterDefinition d) => new()
        {
            Height = d.height, Girth = d.girth, Shoulders = d.shoulders, Legs = d.legs, Head = d.headSize, Jaw = d.jaw, Nose = d.nose, NoseLength = d.noseLength, Ears = d.ears, Brow = d.brow
        };

        public void ApplyTo(CharacterDefinition d)
        {
            d.height = Mathf.Clamp(Height, .8f, 1.2f); d.girth = Mathf.Clamp(Girth, .8f, 1.4f); d.shoulders = Mathf.Clamp(Shoulders, .85f, 1.15f); d.legs = Mathf.Clamp(Legs, .9f, 1.1f);
            d.headSize = Mathf.Clamp(Head, .9f, 1.12f); d.jaw = Mathf.Clamp(Jaw, .8f, 1.25f); d.nose = Mathf.Clamp(Nose, .7f, 1.4f); d.noseLength = Mathf.Clamp(NoseLength, .7f, 1.4f);
            d.ears = Mathf.Clamp(Ears, .7f, 1.4f); d.brow = Mathf.Clamp(Brow, -1, 1);
        }

        public SavedPhysique Copy() => (SavedPhysique)MemberwiseClone();
    }

    public sealed class SavedCollection
    {
        public const string Kind = "chicago1932.collection";
        public string Format = Kind;
        public int Version = DesignFiles.Version;
        public List<SavedCharacter> Characters = new();
        public List<SavedOutfit> Outfits = new();
    }

    /// <summary>The fabric presets as a file has them; 0 to 100, except the three that shape the sheen (0 to 2).</summary>
    public sealed class SavedFabric
    {
        public string Id = "", Name = "", Texture = "";
        public int Smoothness = 15, Sheen, Opacity = 100;
        public float AlongThreads, AtGrazingAngles, AsReflection;
    }

    /// <summary>
    /// The folder with the designer's own files: Characters, Outfits, Import, Export and Fabrics.json. Plain JSON, read when it
    /// is asked for, so a file changed by hand counts without building anything.
    /// </summary>
    public sealed class DesignFiles
    {
        /// <summary>
        /// 1: the first designer's. 2: what everybody has on under everything is a garment like the others (before, it was part of
        /// the body), and the opacity is the garment's own, whatever its fabric lets through. A file that does not say is taken for a 1.
        /// </summary>
        public const int Version = 3;   // U012: citizens, roles, named looks, build and face

        public readonly string Root;
        public string Characters => Path.Combine(Root, "Characters");
        public string Outfits => Path.Combine(Root, "Outfits");
        public string Import => Path.Combine(Root, "Import");
        public string Export => Path.Combine(Root, "Export");
        public string FabricFile => Path.Combine(Root, "Fabrics.json");

        static readonly JsonSerializerSettings how = new()
        {
            Formatting = Formatting.Indented, NullValueHandling = NullValueHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace,
            ContractResolver = new CamelCasePropertyNamesContractResolver(), Culture = System.Globalization.CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None   // a name may look like a date
        };

        public DesignFiles(string root)
        {
            Root = Path.GetFullPath(root);
            foreach (string d in new[] { Characters, Outfits, Import, Export }) Directory.CreateDirectory(d);
        }

        /// <summary>Beside the program, or among the user's own data where that cannot be written to.</summary>
        public static DesignFiles Open()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-designs");
            if (i >= 0 && i + 1 < args.Length) return new DesignFiles(args[i + 1]);
            if (!Application.isEditor)
                try
                {
                    var files = new DesignFiles(Path.Combine(Application.dataPath, "..", "Configurations"));
                    string probe = Path.Combine(files.Root, ".probe");
                    File.WriteAllText(probe, "");
                    File.Delete(probe);
                    return files;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return new DesignFiles(Path.Combine(Application.persistentDataPath, "Configurations"));
        }

        // ------------------------------------------------------------------ text

        public static string Json(object o) => Regex.Replace(JsonConvert.SerializeObject(o, how), @"\[\r?\n\s*(\d+),\s*(\d+),\s*(\d+),\s*(\d+)\s*\]", "[$1, $2, $3, $4]");   // a colour on one line

        /// <summary>A character, an outfit or a collection, as its "format" says. What is wrong with it comes as a FormatException with words for the screen.</summary>
        public static object Read(string text)
        {
            JObject all;
            try { all = JsonConvert.DeserializeObject<JObject>(text, how) ?? throw new FormatException("The file is empty"); }
            catch (JsonException e) { throw new FormatException("This is not valid JSON: " + e.Message, e); }
            string kind = all["format"]?.ToString() ?? "";
            foreach (var one in all.DescendantsAndSelf().OfType<JObject>().Where(o => o["format"] != null && o["version"] == null).ToList()) one["version"] = 1;
            text = all.ToString(Formatting.None);
            try
            {
                return kind switch
                {
                    SavedCharacter.Kind => Whole(JsonConvert.DeserializeObject<SavedCharacter>(text, how)),
                    SavedOutfit.Kind => Whole(JsonConvert.DeserializeObject<SavedOutfit>(text, how)),
                    SavedCollection.Kind => Whole(JsonConvert.DeserializeObject<SavedCollection>(text, how)),
                    _ => throw new FormatException(kind == "" ? "The file has no \"format\"" : $"The format \"{kind}\" is not one of this designer's")
                };
            }
            catch (JsonException e) { throw new FormatException("Something in the file has the wrong kind of value: " + e.Message, e); }
        }

        static SavedCharacter Whole(SavedCharacter c)
        {
            if (c.Version < 3) c.Enabled = c.MaySpawn;   // U012: what an older file asked for, nothing more
            c.Purpose = c.Purpose is "named" ? "named" : "citizen";
            c.Target ??= "";
            c.Base ??= "";
            c.Person = Whole(c.Person);
            c.Garments = Whole(c.Garments);
            Newer(c.Garments, ref c.Version);
            c.Occupations ??= new List<string>();
            return c;
        }

        static SavedOutfit Whole(SavedOutfit o)
        {
            o.Garments = Whole(o.Garments);
            Newer(o.Garments, ref o.Version);
            return o;
        }

        /// <summary>The garments of an older file as they are written now; it looks as it did.</summary>
        static void Newer(List<SavedGarment> all, ref int version)
        {
            if (version < 2)
            {
                if (all.All(g => !g.Garment.StartsWith("base_", StringComparison.Ordinal))) all.Insert(0, new SavedGarment { Garment = ModularCharacter.BaseLayerId });
                foreach (var m in all.SelectMany(g => g.Materials))
                    if (m.Rgba is { Length: > 3 } && !string.IsNullOrEmpty(m.Fabric) && Fabrics.Of(m.Fabric).Opacity is > 0 and < 1 and var lets) m.Rgba[3] = Mathf.Clamp(Mathf.RoundToInt(m.Rgba[3] / lets), 0, 255);
            }
            version = Math.Max(version, Version);
        }

        static SavedCollection Whole(SavedCollection c)
        {
            c.Characters = (c.Characters ?? new()).Where(x => x != null).Select(Whole).ToList();
            c.Outfits = (c.Outfits ?? new()).Where(x => x != null).Select(Whole).ToList();
            return c;
        }

        static List<SavedGarment> Whole(List<SavedGarment> all)
        {
            all = (all ?? new()).Where(g => !string.IsNullOrEmpty(g?.Garment)).ToList();
            foreach (var g in all) g.Materials = (g.Materials ?? new()).Where(m => !string.IsNullOrEmpty(m?.Channel)).ToList();
            return all;
        }

        // ------------------------------------------------------------------ files

        /// <summary>A name made fit for a file and for referring to it: "Miss Cole, evening" is miss-cole-evening.</summary>
        public static string Id(string name)
        {
            var b = new StringBuilder();
            foreach (char c in (name ?? "").Trim().ToLowerInvariant())
                if (char.IsLetterOrDigit(c)) b.Append(c);
                else if (b.Length > 0 && b[^1] != '-') b.Append('-');
            string id = b.ToString().Trim('-');
            if (id.Length > 60) id = id[..60].Trim('-');
            // Windows keeps a few names to itself
            return id == "" ? "unnamed" : id is "con" or "prn" or "aux" or "nul" || id.Length == 4 && (id.StartsWith("com") || id.StartsWith("lpt")) && char.IsDigit(id[3]) ? id + "-1" : id;
        }

        static void Write(string path, string text)
        {
            // whole or not at all
            string half = path + ".part";
            File.WriteAllText(half, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(half, path, null);
            else File.Move(half, path);
        }

        /// <summary>The id a name gets in a folder: its own if it is saved there already, and never somebody else's.</summary>
        string Free(string folder, string name)
        {
            string id = Id(name);
            for (int n = 1;; n++)
            {
                string at = n == 1 ? id : $"{id}-{n}", path = Path.Combine(folder, at + ".json");
                if (!File.Exists(path) || NameIn(path) == name) return at;
            }
        }

        static string NameIn(string path)
        {
            try { return JsonConvert.DeserializeObject<JObject>(File.ReadAllText(path), how)?["name"]?.ToString() ?? ""; }
            catch (Exception e) when (e is JsonException or IOException) { return ""; }
        }

        public string Save(SavedCharacter c) { c.Id = Free(Characters, c.Name); return Put(Characters, c.Id, c); }
        /// <summary>U012: written again under its own id (a new one if it has none yet).</summary>
        public string Keep(SavedCharacter c) { if (string.IsNullOrEmpty(c.Id)) c.Id = Free(Characters, c.Name); c.Version = Version; return Put(Characters, c.Id, c); }
        /// <summary>U012: a saved character, gone.</summary>
        public bool Delete(string id)
        {
            string path = Path.Combine(Characters, id + ".json");
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        /// <summary>U012: every character saved, read; what cannot be read is left out (and said in the log).</summary>
        public List<SavedCharacter> AllCharacters()
        {
            var all = new List<SavedCharacter>();
            foreach (var (path, _) in List(Characters))
                try { if (ReadFile(path) is SavedCharacter c) { c.Id = Path.GetFileNameWithoutExtension(path); all.Add(c); } }
                catch (Exception e) when (e is FormatException or IOException) { Debug.LogWarning($"[Characters] {path} left out: {e.Message}"); }
            return all;
        }

        /// <summary>
        /// U012: where the game keeps its Character Studio's files: among the player's own data, so a new build of the game
        /// finds them. -designs FOLDER puts them elsewhere.
        /// </summary>
        public static DesignFiles ForGame()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-designs");
            if (i >= 0 && i + 1 < args.Length) return new DesignFiles(args[i + 1]);
            return new DesignFiles(Path.Combine(Application.persistentDataPath, "Characters"));
        }
        public string Save(SavedOutfit o) { o.Id = Free(Outfits, o.Name); return Put(Outfits, o.Id, o); }

        static string Put(string folder, string id, object o)
        {
            string path = Path.Combine(folder, id + ".json");
            Write(path, Json(o));
            return path;
        }

        /// <summary>The files of a folder with the names in them; one that cannot be read goes by its file name.</summary>
        public static List<(string path, string name)> List(string folder) => Directory.GetFiles(folder, "*.json")
            .Select(p => (p, NameIn(p) is { Length: > 0 } n ? n : Path.GetFileName(p))).OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).ToList();

        public static object ReadFile(string path) => Read(File.ReadAllText(path));

        public string Out(object o, string name)
        {
            string path = Path.Combine(Export, name + ".json");
            Write(path, Json(o));
            return path;
        }

        public SavedCollection Everything()
        {
            var all = new SavedCollection();
            foreach (string folder in new[] { Characters, Outfits })
            foreach (var (path, _) in List(folder))
                try { Add(all, ReadFile(path)); }
                catch (FormatException e) { Debug.LogWarning($"[Designer] {path} left out: {e.Message}"); }
            return all;
        }

        static void Add(SavedCollection to, object o)
        {
            switch (o)
            {
                case SavedCharacter c: to.Characters.Add(c); break;
                case SavedOutfit f: to.Outfits.Add(f); break;
                case SavedCollection all: to.Characters.AddRange(all.Characters); to.Outfits.AddRange(all.Outfits); break;
            }
        }

        /// <summary>Takes what a text holds in among the saved ones. One with the same id and other contents is kept beside the one that was there.</summary>
        public (List<string> paths, int kept) TakeIn(string text)
        {
            var all = new SavedCollection();
            Add(all, Read(text));
            var paths = new List<string>();
            int kept = 0;
            string Take(string folder, string wanted, Func<string, object> with)
            {
                string id = Id(wanted);
                for (int n = 1;; n++)
                {
                    string at = n == 1 ? id : $"{id}-{n}", path = Path.Combine(folder, at + ".json"), json = Json(with(at));
                    if (File.Exists(path) && !Same(path, json)) continue;
                    if (n > 1) kept++;
                    Write(path, json);
                    return path;
                }
            }
            foreach (var c in all.Characters) paths.Add(Take(Characters, string.IsNullOrEmpty(c.Id) ? c.Name : c.Id, id => { c.Id = id; return c; }));
            foreach (var o in all.Outfits) paths.Add(Take(Outfits, string.IsNullOrEmpty(o.Id) ? o.Name : o.Id, id => { o.Id = id; return o; }));
            return (paths, kept);
        }

        /// <summary>A file that says the same, be it in an older way.</summary>
        static bool Same(string path, string json)
        {
            string text = File.ReadAllText(path);
            if (text == json) return true;
            try { return Json(Read(text)) == json; }
            catch (FormatException) { return false; }
        }

        // ------------------------------------------------------------------ fabrics

        /// <summary>The presets of Fabrics.json; the file is written with the built-in ones if it is not there. Returns what is wrong, or "".</summary>
        public string LoadFabrics()
        {
            if (!File.Exists(FabricFile))
                Write(FabricFile, Json(Fabrics.BuiltIn.Select(f => new SavedFabric
                {
                    Id = f.Id, Name = f.Title, Texture = f.Texture, Smoothness = Percent(f.Smoothness), Sheen = Percent(f.Sheen), Opacity = Percent(f.Opacity),
                    AlongThreads = f.Thread, AtGrazingAngles = f.Pile, AsReflection = f.Gloss
                })));
            try
            {
                var all = JsonConvert.DeserializeObject<List<SavedFabric>>(File.ReadAllText(FabricFile), how) ?? new();
                var made = all.Where(f => !string.IsNullOrEmpty(f?.Id)).GroupBy(f => f.Id).Select(g => g.First()).Select(f => new Fabric
                {
                    Id = f.Id, Title = string.IsNullOrEmpty(f.Name) ? f.Id : f.Name, Texture = Array.IndexOf(Grain.Names, f.Texture) >= 0 ? f.Texture : "",
                    Smoothness = Part(f.Smoothness), Sheen = Part(f.Sheen), Opacity = Part(f.Opacity),
                    Thread = Mathf.Clamp(f.AlongThreads, 0, 2), Pile = Mathf.Clamp(f.AtGrazingAngles, 0, 2), Gloss = Mathf.Clamp(f.AsReflection, 0, 2)
                }).ToList();
                // one a garment is made of may not be missing
                made.AddRange(Fabrics.BuiltIn.Where(b => made.All(f => f.Id != b.Id)));
                Fabrics.Use(made);
                return "";
            }
            catch (Exception e) when (e is JsonException or IOException)
            {
                Fabrics.Use(null);
                return "Fabrics.json cannot be read, the built-in fabrics are used: " + e.Message;
            }
        }

        public static int Percent(float part) => Mathf.RoundToInt(part * 100);
        public static float Part(int percent) => Mathf.Clamp(percent, 0, 100) / 100f;

        // ------------------------------------------------------------------ between a figure and a file

        /// <summary>Everything about what somebody wears, spelled out (not only what was changed): a file says by itself what it looks like.</summary>
        public static List<SavedGarment> Worn(ModularCharacter who, Predicate<Slot> which, Func<string, float?> price = null)
        {
            var all = new List<SavedGarment>();
            foreach (var w in who.WornItems)
            {
                if (!which(w.Slot)) continue;
                var g = new SavedGarment { Garment = w.Item.id, Visible = !w.Hidden, Price = price?.Invoke(w.Item.id) };
                foreach (var c in w.Item.channels)
                {
                    var l = who.LookOf(w, c.name);
                    Color32 rgba = l.Colour;
                    g.Materials.Add(new SavedMaterial
                    {
                        Channel = c.name, Rgba = new int[] { rgba.r, rgba.g, rgba.b, rgba.a }, Smoothness = Percent(l.Smoothness), Sheen = Percent(l.Sheen), Fabric = l.Fabric, Texture = l.Texture, Pattern = l.Pattern
                    });
                }
                all.Add(g);
            }
            return all;
        }

        /// <summary>Puts a file's garments on, after those of the same slots are off. Returns what had to be left out.</summary>
        public static List<string> Dress(ModularCharacter who, List<SavedGarment> garments, Predicate<Slot> which)
        {
            var left = new List<string>();
            who.Batch(() =>
            {
                foreach (var w in who.WornItems.ToList())
                    if (which(w.Slot)) who.Unequip(w.Item.id);
                foreach (var g in garments)
                {
                    var item = who.Catalog.Item(g.Garment);
                    if (item == null) { left.Add($"{g.Garment} (not in the wardrobe)"); continue; }
                    if (!which(item.slot)) { left.Add($"{g.Garment} (belongs elsewhere)"); continue; }
                    if (!who.Equip(item)) { left.Add($"{item.Title} (does not fit)"); continue; }
                    var changes = new List<ChannelOverride>();
                    // one after the other, as the garment has them: trimmings take the opacity of the cloth if theirs is the same
                    foreach (var c in item.channels)
                    {
                        var m = g.Materials.Find(x => x.Channel == c.name);
                        if (m == null || Change(who.LookOf(who.Worn(item.id), c.name), m) is not { } change) continue;
                        changes.Add(change);
                        who.Equip(item, changes);
                    }
                    if (!g.Visible) who.SetVisible(item.id, false);
                }
            });
            return left;
        }

        /// <summary>How a saved material differs from what the garment has by itself; null: not at all.</summary>
        static ChannelOverride Change(ClothLook own, SavedMaterial m)
        {
            var o = new ChannelOverride { channel = m.Channel, changeColour = false };
            if (m.Rgba is { Length: >= 3 })
            {
                byte At(int i) => (byte)Mathf.Clamp(m.Rgba[i], 0, 255);
                Color32 now = own.Colour, to = new(At(0), At(1), At(2), m.Rgba.Length > 3 ? At(3) : now.a);
                if ((to.r, to.g, to.b) != (now.r, now.g, now.b)) (o.changeColour, o.colour) = (true, new Color32(to.r, to.g, to.b, 255));
                if (to.a != now.a) (o.changeOpacity, o.opacity) = (true, to.a / 255f);
            }
            if (m.Smoothness is { } s && Percent(Part(s)) != Percent(own.Smoothness)) (o.changeSmoothness, o.smoothness) = (true, Part(s));
            if (m.Sheen is { } h && Percent(Part(h)) != Percent(own.Sheen)) (o.changeSheen, o.sheen) = (true, Part(h));
            if (m.Texture != null && m.Texture != own.Texture && Array.IndexOf(Grain.Names, m.Texture) >= 0) (o.changeTexture, o.texture) = (true, m.Texture);
            if (m.Pattern != null && m.Pattern != own.Pattern && Array.IndexOf(Weave.Names, m.Pattern) >= 0) (o.changePattern, o.pattern) = (true, m.Pattern);
            if (!string.IsNullOrEmpty(m.Fabric) && m.Fabric != own.Fabric && Fabrics.Exists(m.Fabric)) o.fabric = m.Fabric;
            return o.changeColour || o.changeOpacity || o.changeSmoothness || o.changeSheen || o.changeTexture || o.changePattern || o.fabric != "" ? o : null;
        }
    }
}
