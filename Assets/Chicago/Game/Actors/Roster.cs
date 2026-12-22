using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Characters;
using Chicago.Characters.Designer;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U012: the people made in the Character Studio, in the city. Each enabled citizen and each changed look of a named
    /// character becomes pixel sheets like the shipped ones (main, aim, tommy, down), drawn once from its modular figure by
    /// PixelFigure and kept as pictures in the studio's Cache folder, so the next start only reads them. Nothing of it is drawn
    /// in 3D while playing. A citizen in a role with a uniform has a second set of sheets in it.
    ///
    /// Who appears where: a passer-by, a guest or an occupant of a place whose look is one of a citizen's roles is now and then
    /// that citizen instead of a figure of the crowd's (how often: the citizen's frequency), always the same one for the same
    /// person of the crowd, and never two of the same citizen at once. Named people keep everything of theirs but the picture.
    /// </summary>
    public static class Roster
    {
        public const string CitizenPrefix = "cz_", NamedPrefix = "nm_";
        /// <summary>Per spawn of a role, the chance one citizen of frequency 1 is chosen.</summary>
        const float PerWeight = .035f, MostShare = .8f;

        public sealed class Figure
        {
            public string Key, Profile, Print, Uniform = "";
            public SavedCharacter Character;
            public bool Ready;
        }

        static WardrobeCatalog catalog;
        static DesignFiles files;
        static readonly Dictionary<string, Figure> figures = new();
        static readonly Dictionary<string, Dictionary<string, Texture2D>> sheets = new();
        static readonly Queue<Figure> waiting = new();
        static readonly HashSet<Person> tracked = new();
        static List<SavedCharacter> profiles = new();
        static ModularCharacter sculptor;
        static PixelFigure camera;
        static MonoBehaviour host;
        static bool baking;

        public static IReadOnlyList<SavedCharacter> Profiles => profiles;
        public static IReadOnlyDictionary<string, Figure> Figures => figures;
        public static DesignFiles Files => files ??= DesignFiles.ForGame();
        public static WardrobeCatalog Catalog => catalog ??= Resources.Load<WardrobeCatalog>("Wardrobe");
        public static bool Busy => waiting.Count > 0;
        public static event Action Changed;

        /// <summary>At the game's start, after Art.Load: reads the profiles and puts their sheets in place (baking what is missing).</summary>
        public static void Begin(MonoBehaviour by)
        {
            host = by;
            Art.Reloaded -= Register;
            Art.Reloaded += Register;
            try { Reload(); }
            catch (Exception e) { Debug.LogWarning("[Roster] the Character Studio's people could not be read: " + e.Message); }
        }

        /// <summary>For the smoke checks: the studio's files elsewhere (nothing of the player's is touched), read from there.</summary>
        public static void UseFolder(string root)
        {
            files = new DesignFiles(root);
            Reload(true);
        }

        /// <summary>For the smoke checks: everything made forgotten (the cache on disk stays), so the next Reload reads it back.</summary>
        public static void ForgetMade()
        {
            foreach (var key in figures.Keys.ToList()) Art.RemoveFigure(key);
            figures.Clear();
            sheets.Clear();
        }

        /// <summary>How many sheets the last Reload drew, and how many it read from the cache.</summary>
        public static int Drawn, Read;

        /// <summary>The profiles read again: what changed is made anew, what is gone is taken away, named people re-dressed.</summary>
        public static void Reload(bool now = false)
        {
            if (Catalog == null) { Debug.LogWarning("[Roster] no wardrobe in Resources: custom characters are left out"); return; }
            profiles = Files.AllCharacters();
            var wanted = new Dictionary<string, Figure>();
            foreach (var c in profiles.Where(c => c.Enabled))
            {
                if (c.Purpose == "named")
                {
                    if (string.IsNullOrEmpty(c.Target)) continue;
                    Want(NamedPrefix + c.Target, c, "");
                    continue;
                }
                Want(CitizenPrefix + c.Id, c, "");
                var body = BodyOf(c);
                foreach (var role in c.Occupations.Select(Roles.Of).Where(r => r != null))
                    if (role.UniformFor(body) is { } u && Catalog.Outfit(u) != null) Want(CitizenPrefix + c.Id + "@" + u, c, u);
            }
            void Want(string key, SavedCharacter c, string uniform) => wanted[key] = new Figure { Key = key, Profile = c.Id, Character = c, Uniform = uniform, Print = Characters.Profiles.Print(c, uniform) };

            foreach (var key in figures.Keys.Where(k => !wanted.ContainsKey(k)).ToList())
            {
                Art.RemoveFigure(key);
                figures.Remove(key);
                sheets.Remove(key);
            }
            waiting.Clear();
            Drawn = Read = 0;
            foreach (var (key, f) in wanted)
            {
                if (figures.TryGetValue(key, out var had) && had.Print == f.Print && had.Ready) { had.Character = f.Character; continue; }
                figures[key] = f;
                if (Cached(f)) Read++;
                else waiting.Enqueue(f);
            }
            if (now) while (waiting.Count > 0) Bake(waiting.Dequeue());
            else if (waiting.Count > 0 && host != null && !baking) host.StartCoroutine(Baking());
            Restyle();
            Changed?.Invoke();
        }

        static BodyTypes BodyOf(SavedCharacter c) => Catalog.Character(c.BasedOn)?.body ?? BodyTypes.Man;

        static IEnumerator Baking()
        {
            baking = true;
            try
            {
                while (waiting.Count > 0)
                {
                    yield return null;
                    var f = waiting.Dequeue();
                    if (figures.TryGetValue(f.Key, out var now) && now == f) Bake(f);
                }
            }
            finally { baking = false; }
            Restyle();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ sheets

        static string CacheFolder => Path.Combine(Files.Root, "Cache");
        static string FileOf(Figure f, string kind) => Path.Combine(CacheFolder, $"{f.Key.Replace('@', '-')}_{f.Print}_{kind}.png");
        static readonly string[] Kinds = { "main", "aim", "tommy", "down" };

        static bool Cached(Figure f)
        {
            if (Kinds.Any(k => !File.Exists(FileOf(f, k)))) return false;
            var got = new Dictionary<string, Texture2D>();
            try
            {
                foreach (var k in Kinds)
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = f.Key + "_" + k };
                    if (!t.LoadImage(File.ReadAllBytes(FileOf(f, k)))) return false;
                    got[k] = t;
                }
            }
            catch (IOException e) { Debug.LogWarning($"[Roster] {f.Key}: {e.Message}"); return false; }
            Use(f, got);
            return true;
        }

        /// <summary>Draws a figure's four sheets from its modular figure (about a second), keeps them, and gives them to Art.</summary>
        public static bool Bake(Figure f)
        {
            try
            {
                if (sculptor == null)
                {
                    var go = new GameObject("Roster figure (bakes the Character Studio's people)") { hideFlags = HideFlags.DontSave, layer = 31 };
                    go.transform.position = new Vector3(-40000, -40000, 0);   // nowhere any camera looks
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    sculptor = go.AddComponent<ModularCharacter>();
                    camera = new PixelFigure(Catalog);
                }
                sculptor.gameObject.SetActive(true);
                Characters.Profiles.Dress(sculptor, Catalog, f.Character, f.Uniform);
                foreach (var t in sculptor.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;   // seen by no camera of the game's
                foreach (var c in Camera.allCameras) c.cullingMask &= ~(1 << 31);
                var got = new Dictionary<string, Texture2D>
                {
                    ["main"] = camera.Bake(sculptor, PixelFigure.Main), ["aim"] = camera.Bake(sculptor, PixelFigure.Aim),
                    ["tommy"] = camera.Bake(sculptor, PixelFigure.Tommy), ["down"] = camera.Bake(sculptor, PixelFigure.Down)
                };
                try
                {
                    Directory.CreateDirectory(CacheFolder);
                    foreach (var old in Directory.GetFiles(CacheFolder, f.Key.Replace('@', '-') + "_*.png")) File.Delete(old);
                    foreach (var (k, t) in got) File.WriteAllBytes(FileOf(f, k), t.EncodeToPNG());
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning($"[Roster] {f.Key} not kept: {e.Message}"); }
                Use(f, got);
                Drawn++;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Roster] {f.Key} could not be made: {e}");
                return false;
            }
            finally { if (sculptor != null) sculptor.gameObject.SetActive(false); }
        }

        static void Use(Figure f, Dictionary<string, Texture2D> got)
        {
            if (sheets.TryGetValue(f.Key, out var old)) foreach (var t in old.Values) if (t != null && !got.ContainsValue(t)) UnityEngine.Object.Destroy(t);
            sheets[f.Key] = got;
            f.Ready = true;
            if (Art.Ready && Visuals.Pixel) Art.AddFigure(f.Key, got);
        }

        /// <summary>Art read its pictures again: the ones made here go back in.</summary>
        static void Register()
        {
            if (!Visuals.Pixel) return;
            foreach (var (key, got) in sheets) Art.AddFigure(key, got);
        }

        /// <summary>Every made figure's sheets, for the smoke checks: key, then "main", "aim", "tommy", "down".</summary>
        public static IReadOnlyDictionary<string, Texture2D> SheetsOf(string key) => sheets.TryGetValue(key, out var s) ? s : null;

        // ------------------------------------------------------------------ who wears what

        static bool Usable(string key) => figures.TryGetValue(key, out var f) && f.Ready && Visuals.Pixel && Art.HasFigure(key);

        /// <summary>A named character's look of the player's, if there is one.</summary>
        public static string Named(string person) => person != null && Usable(NamedPrefix + person) ? NamedPrefix + person : null;

        /// <summary>
        /// Now and then, for a person of the crowd of this look and seed, one of the player's citizens; else null. Always the same
        /// answer for the same seed while the profiles stay as they are; none who is already about.
        /// </summary>
        public static string Citizen(string look, int seed)
        {
            if (figures.Count == 0) return null;
            var role = Roles.ForLook(look);
            if (role == null) return null;
            var all = profiles.Where(c => c.Enabled && c.Purpose != "named" && c.SpawnWeight > 0 && c.Occupations.Contains(role.Id) && (role.Body & BodyOf(c)) != 0).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
            if (all.Count == 0) return null;
            float total = all.Sum(c => c.SpawnWeight * PerWeight), scale = total > MostShare ? MostShare / total : 1f;
            double roll = new System.Random(seed * 7919 ^ 0x51f15e).NextDouble(), at = 0;
            foreach (var c in all)
            {
                at += c.SpawnWeight * PerWeight * scale;
                if (roll >= at) continue;
                string uniform = role.UniformFor(BodyOf(c));
                string key = CitizenPrefix + c.Id + (uniform != null && Usable(CitizenPrefix + c.Id + "@" + uniform) ? "@" + uniform : "");
                return Usable(key) && !InUse(c.Id) ? key : null;
            }
            return null;
        }

        /// <summary>The citizen a figure belongs to ("" for none).</summary>
        public static string ProfileOf(string appearance) =>
            appearance != null && appearance.StartsWith(CitizenPrefix) ? appearance.Substring(CitizenPrefix.Length).Split('@')[0] : "";

        public static bool IsMade(string appearance) => appearance != null && (appearance.StartsWith(CitizenPrefix) || appearance.StartsWith(NamedPrefix));

        /// <summary>The figure to draw for an appearance kept in a save: a citizen deleted since is somebody of the crowd's look.</summary>
        public static string Resolve(string appearance, string look, int seed) =>
            !IsMade(appearance) || Usable(appearance) ? appearance : Appearances.Shipped(look, seed);

        public static string NameOf(string profile) => profiles.FirstOrDefault(c => c.Id == profile)?.Name ?? "";

        // ------------------------------------------------------------------ who is about

        public static void Track(Person p)
        {
            if (IsMade(p.Appearance) || Appearances.IsNamed(p.Id)) tracked.Add(p);
        }

        static bool InUse(string profile)
        {
            tracked.RemoveWhere(p => p.Root == null);
            foreach (var p in tracked)
                if (p.Active && !p.Down && p.Profile == profile) return true;
            return false;
        }

        /// <summary>Named people about now take the look the player gave them (or their own again).</summary>
        static void Restyle()
        {
            tracked.RemoveWhere(p => p.Root == null);
            foreach (var p in tracked.ToList())
            {
                if (!Appearances.IsNamed(p.Id)) continue;
                string want = Appearances.Pick(p.Look, p.Id, 0);
                if (want != p.Appearance) p.Restyle(want);
            }
        }

        // ------------------------------------------------------------------ the named

        /// <summary>The story's people whose look can be changed: id, name, whether a woman.</summary>
        public static readonly (string id, string name, bool woman)[] NamedPeople =
        {
            ("danny", "Danny \"Dimes\" Mercer", false), ("rourke", "Rourke", false), ("bird", "The Bird", true), ("augie", "Augie, the Copper Owl's barman", false),
            ("gus", "Gus, the barman", false), ("sal", "Sal, the barber", false), ("pettibone", "Doc Pettibone", false), ("novak", "Novak, the grocer", false),
            ("hrabal", "Hrabal", false), ("lindqvist", "Lindqvist, the hardware man", false), ("eddie", "Eddie", false), ("chu", "Chu", false),
            ("irv", "Irv", false), ("pratt", "Pratt", false), ("leon", "Leon", false), ("moe", "Moe", false), ("frankie", "Frankie", false),
            ("feld", "Feld", false), ("walt", "Walt", false), ("red", "Red", false), ("croupier", "The croupier", false), ("quilty", "Alderman Quilty", false),
            ("kaz", "Kaz", false), ("malloy", "Malloy", false), ("pete", "Pete", false), ("nell", "Nell", true), ("odette", "Odette", true),
            ("lottie", "Lottie", true), ("clara", "Clara", true), ("dvorak", "Mrs. Dvorak", true), ("ruby", "Ruby", true), ("mae", "Mae", true)
        };
    }
}
