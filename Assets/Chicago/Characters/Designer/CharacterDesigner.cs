using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Characters.Room;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Random = System.Random;

namespace Chicago.Characters.Designer
{
    public enum BodyView { Full, Upper, Lower }

    /// <summary>
    /// The costume designer: the testing room's stage with every garment's material to be changed by itself, and designs kept in
    /// files. A scene of its own, like the room: it starts nothing of the game and touches no save.
    /// </summary>
    public class CharacterDesigner : CharacterRoom
    {
        public DesignFiles Files { get; private set; }
        public DesignerUi Ui { get; private set; }
        /// <summary>What was said last, for the line at the bottom.</summary>
        public string Said { get; private set; } = "";
        public bool Trouble { get; private set; }
        /// <summary>How high the camera looks.</summary>
        public float At = .93f;

        /// <summary>What a saved character says besides how they look; kept while they are worked on.</summary>
        sealed class Card
        {
            public SavedCharacter Saved;
            public string File = "", OutfitFile = "";
            public readonly Dictionary<string, float?> Prices = new();
            /// <summary>How each garment last looked when it was worn: taken off or changed for another, it comes back as it was.</summary>
            public readonly Dictionary<string, List<ChannelOverride>> Looks = new();
        }

        readonly Dictionary<ModularCharacter, Card> cards = new();
        readonly Random chance = new();
        bool panning;

        Card Now => cards[Who];
        /// <summary>The name, description and notes the character on the stage was saved or loaded with.</summary>
        public SavedCharacter Notes => Now.Saved;

        protected override void Begin()
        {
            Files = StudioLink.FromGame ? DesignFiles.ForGame() : DesignFiles.Open();   // U012: the game's studio keeps them where the game reads them
            string wrong = Files.LoadFabrics();
            foreach (var p in People)
            {
                p.FreeUnderlayers = true;
                cards[p] = new Card { Saved = Blank(p) };
                p.Changed += () => Keep(p);
            }
            Ui = gameObject.AddComponent<DesignerUi>();
            Ui.Make(this);
            if (StudioLink.FromGame) gameObject.AddComponent<Studio>().Make(this, Ui);   // U012
            if (wrong != "") Say(wrong, true);
            else Say("Designs are kept in " + Files.Root);
            RoomChecks.StartIfAsked<DesignerChecks>(this);
        }

        /// <summary>U012: what the character on the stage is to be saved as, from now on.</summary>
        public void Take(SavedCharacter notes, string file) => cards[Who] = new Card { Saved = notes, File = file ?? "" };

        static SavedCharacter Blank(ModularCharacter p) => new() { Name = p.Definition.Title, BasedOn = p.Definition.id };

        public void Say(string text, bool trouble = false)
        {
            (Said, Trouble) = (text, trouble);
            if (trouble) Debug.Log("[Designer] " + text);
        }

        // ------------------------------------------------------------------ the camera

        protected override float Middle(float near) => At;

        public void See(BodyView view)
        {
            (At, Zoom, Height) = view switch { BodyView.Upper => (1.36f, 1.75f, 6f), BodyView.Lower => (.46f, 1.9f, 4f), _ => (.93f, 3.3f, 8f) };
        }

        public void ResetCamera()
        {
            See(BodyView.Full);
            Turn = 0;
            Face();
        }

        protected override void Update()
        {
            base.Update();
            var mouse = Mouse.current;
            if (mouse == null || EventSystem.current == null) return;
            if (mouse.rightButton.wasPressedThisFrame) panning = !EventSystem.current.IsPointerOverGameObject();
            if (!mouse.rightButton.isPressed) panning = false;
            if (panning) At = Mathf.Clamp(At - mouse.delta.ReadValue().y * .0011f * Zoom, 0, 1.8f);
        }

        protected override void Keys(Keyboard keys)
        {
            for (int i = 0; i < People.Count && i < 5; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) Select(i);
            if (keys.spaceKey.wasPressedThisFrame) Paused = !Paused;
            if (keys.f5Key.wasPressedThisFrame) Reload();
        }

        // ------------------------------------------------------------------ garments

        public static bool IsClothing(Slot s) => !Slots.IsIdentity(s);

        /// <summary>Skin and hair are one colour on the whole person, whichever part was picked; anything else is the garment's own.</summary>
        IEnumerable<WornItem> Meant(WornItem w, string channel) =>
            Slots.IsIdentity(w.Slot) && channel is "skin" or "hair" ? Who.WornItems.Where(o => Slots.IsIdentity(o.Slot) && o.Item.Channel(channel) != null).ToList() : new[] { w };

        public void Change(string item, string channel, Action<string> how)
        {
            var w = Who.Worn(item);
            if (w == null || channel == "") return;
            Who.Batch(() => { foreach (var o in Meant(w, channel)) how(o.Item.id); });
        }

        public void SetColour(string item, string channel, Color c) => Change(item, channel, i => Who.SetColour(i, channel, c));
        public void SetOpacity(string item, string channel, float v) => Change(item, channel, i => Who.SetOpacity(i, channel, v));
        public void SetSmoothness(string item, string channel, float v) => Change(item, channel, i => Who.SetSmoothness(i, channel, v));
        public void SetSheen(string item, string channel, float v) => Change(item, channel, i => Who.SetSheen(i, channel, v));
        public void SetTexture(string item, string channel, string t) => Change(item, channel, i => Who.SetTexture(i, channel, t));
        public void SetPattern(string item, string channel, string p) => Change(item, channel, i => Who.SetPattern(i, channel, p));
        public void SetFabric(string item, string channel, string f) => Change(item, channel, i => Who.SetFabric(i, channel, f));

        void Keep(ModularCharacter p)
        {
            var looks = cards[p].Looks;
            foreach (var w in p.WornItems)
                if (!IsClothing(w.Slot)) continue;
                else if (w.Overrides.Count > 0) looks[w.Item.id] = w.Overrides.Select(o => o.Copy()).ToList();
                else looks.Remove(w.Item.id);
        }

        /// <summary>Puts a garment on as it looked when it was last worn.</summary>
        public bool PutOn(ClothingItem item) => Who.Equip(item, Now.Looks.TryGetValue(item.id, out var look) ? look.ToList() : null);

        /// <summary>What can be worn in place of something: what goes in the same slot; of small things, which are worn side by side, the same kind.</summary>
        public List<ClothingItem> Styles(ClothingItem of) => catalog.items
            .Where(i => i != null && i.slot == of.slot && i.Fits(Who.Definition.body) && (!Slots.TakesMany(of.slot) || i == of || i.cut == of.cut && of.cut != Cut.None)).OrderBy(i => i.Title, StringComparer.Ordinal).ToList();

        /// <summary>Another style in place of one that is worn; nothing else changes.</summary>
        public bool Restyle(string from, ClothingItem to)
        {
            if (Who.Worn(from) is not { } w || to == null || to == w.Item) return false;
            bool done = false;
            Who.Batch(() =>
            {
                if (Slots.TakesMany(w.Slot)) Who.Unequip(from);
                done = PutOn(to);
            });
            return done;
        }

        /// <summary>As the wardrobe has it, and to be seen.</summary>
        public void ResetGarment(string item) => Who.Batch(() =>
        {
            if (Who.Worn(item) is not { } w) return;
            foreach (var o in w.Item.channels.SelectMany(c => Meant(w, c.name)).Distinct().ToList()) Who.ClearChanges(o.Item.id);
            Who.SetVisible(item, true);
        });

        /// <summary>Hides everything that lies over this one, to see it; or, with nothing named, shows everything again.</summary>
        public void Uncover(string item) => Who.Batch(() =>
        {
            int layer = Who.Worn(item)?.Layer ?? int.MaxValue;
            foreach (var w in Who.WornItems)
                if (IsClothing(w.Slot) && w.Slot != Slot.Accessories) Who.SetVisible(w.Item.id, w.Layer <= layer);
        });

        public void ResetCharacter()
        {
            Who.ResetAppearance();
            cards[Who] = new Card { Saved = Blank(Who) };
            Say($"{Who.Definition.Title} as they are known");
        }

        // ------------------------------------------------------------------ by chance

        static readonly string[] Suits = { "28282f", "3d3e46", "6c7078", "4a3527", "6a5c46", "2c3a4a", "5a5040", "3f4a3a" }, SuitCloth = { "", "", "pinstripe", "chalk", "herringbone", "tweed", "check", "houndstooth" },
            Pale = { "e8e4d8", "ebe6d6", "c8d2de", "d8ccb4", "c9c0a6", "e4cfc8", "cfdccf" }, Bright = { "9e1f19", "2f4a7a", "c89b28", "2c6062", "5c3a62", "1f5a3c", "b5622a", "6a2433", "3a4a66" },
            Leathers = { "1a120c", "33221a", "4a2f1e", "0d0b0b" }, DressCloth = { "", "", "floral", "dots", "check", "stripe" };

        /// <summary>A whole outfit that could have walked down State Street: dressed from the inside out, nothing see-through, nothing left out.</summary>
        public void Randomize() => Randomize(chance);

        public void Randomize(Random r)
        {
            string One(params string[] of) => of[r.Next(of.Length)];
            bool May(double p) => r.NextDouble() < p;
            void On(string item, string channel = "", string hex = "", string pattern = null)
            {
                Who.Equip(item);
                if (hex != "") Who.SetColour(item, channel, UiKit.Hex(hex));
                if (pattern != null) Who.SetPattern(item, channel, pattern);
            }
            Who.Batch(() =>
            {
                foreach (var w in Who.WornItems.ToList())
                    if (IsClothing(w.Slot)) Who.Unequip(w.Item.id);
            });   // nobody has an outfit on any more
            Who.Batch(() =>
            {
                On(ModularCharacter.BaseLayerId);
                if (Who.Definition.body == BodyTypes.Man)
                {
                    On(One("union_suit", "undershirt", "undershirt_button", "vest", "long_underwear"));
                    if (!Who.Wears("union_suit") && !Who.Wears("long_underwear")) On(One("boxers", "briefs_men", "long_drawers"));
                    On("socks", "cloth", One(Suits));
                    if (May(.5)) On("sock_garters");
                    string suit = One(Suits), cloth = One(SuitCloth);
                    if (May(.3))
                    {
                        On(One("shirt_casual", "shirt_rolled"), "cloth", One(Pale));
                        On("trousers_belted", "cloth", suit);
                        if (May(.5)) On(One("work_jacket", "cardigan"), "cloth", One(Suits));
                        if (May(.6)) On(One("flat_cap", "newsboy_cap"), "cloth", One(Suits));
                        On(One("boots", "oxfords"), "leather", One(Leathers));
                    }
                    else
                    {
                        On("shirt", "cloth", One(Pale));
                        On(One("tie", "tie", "bow_tie"), "cloth", One(Bright), One("", "", "stripe", "dots"));
                        On("trousers", "cloth", suit, cloth);
                        if (May(.45)) On(One("waistcoat", "waistcoat", "waistcoat_double"), "cloth", suit, cloth);
                        else if (May(.5)) On("braces", "cloth", One(Bright));
                        if (May(.85)) On(One("jacket", "jacket_long", "jacket_double"), "cloth", suit, cloth);
                        if (May(.35)) On(One("overcoat", "trench_men", "overcoat_belted"), "cloth", One(Suits));
                        if (May(.75)) On(One("fedora", "fedora_wide", "homburg", "bowler"), "cloth", One(Suits));
                        if (May(.25)) On("gloves", "cloth", One(Leathers));
                        On(One("oxfords", "oxfords", "spectators"), "leather", One(Leathers));
                    }
                }
                else
                {
                    On(One("slip", "silk_slip", "chemise", "combinations"), "cloth", One(Pale));
                    if (!Who.Wears("combinations")) On(One("briefs", "briefs_high", "bloomers", "french_knickers"), "cloth", One(Pale));
                    On(One("stockings", "stockings_welt"));
                    string main = One(Bright);
                    if (May(.6)) On(One("day_dress", "wool_dress", "cocktail_dress", "evening_gown"), "cloth", main);
                    else
                    {
                        On(One("blouse", "blouse_short", "shirt_women"), "cloth", One(Pale));
                        On(One("skirt", "skirt_flared"), "cloth", One(Suits), One(SuitCloth));
                        if (May(.35)) On("cardigan", "cloth", One(Bright));
                    }
                    if (Who.Wears("day_dress")) Who.SetPattern("day_dress", "cloth", One(DressCloth));
                    if (May(.4)) On(One("ladies_coat", "ladies_coat_belted", "trench_women", "wool_overcoat_women", "fur_coat"));
                    if (May(.7)) On(One("cloche", "beret", "small_hat"), "cloth", One(Suits));
                    if (May(.4)) On("gloves", "cloth", One(Leathers));
                    if (May(.5)) On(One("pearls", "necklace"));
                    if (May(.5)) On(One("earrings", "earrings_pearl"));
                    if (May(.4)) On("handbag", "leather", One(Leathers));
                    On(One("heels", "heels", "boots_women"), "leather", One(Leathers));
                }
            });
            Say("Dressed by chance");
        }

        // ------------------------------------------------------------------ files

        float? Price(string item) => Now.Prices.TryGetValue(item, out var p) ? p : null;

        /// <summary>The character on the stage as a file has them.</summary>
        public SavedCharacter Character()
        {
            var n = Now.Saved;
            return new SavedCharacter
            {
                Id = n.Id, Name = n.Name, Description = n.Description, BasedOn = Who.Definition.id, Occupations = n.Occupations.ToList(), MaySpawn = n.MaySpawn, SpawnWeight = n.SpawnWeight,
                Purpose = n.Purpose, Target = n.Target, Enabled = n.Enabled, Base = n.Base, Physique = SavedPhysique.Of(Who.Definition),   // U012
                Person = DesignFiles.Worn(Who, Slots.IsIdentity), Garments = DesignFiles.Worn(Who, IsClothing, Price)
            };
        }

        public SavedOutfit Clothes(string name, string description = "") => new()
        {
            Name = name, Description = description, Body = Who.Definition.body == BodyTypes.Woman ? "woman" : "man", Garments = DesignFiles.Worn(Who, IsClothing, Price)
        };

        /// <summary>Whatever goes wrong with a file is said, not thrown.</summary>
        bool Try(string what, Action how)
        {
            try { how(); return true; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
            {
                Say($"{what}: {e.Message}", true);
                return false;
            }
        }

        public bool SaveCharacter(string name, string description, string occupations, bool maySpawn, float weight) => Try("Not saved", () =>
        {
            if (string.IsNullOrWhiteSpace(name)) throw new FormatException("a character needs a name");
            var c = Character();
            (c.Name, c.Description, c.MaySpawn, c.SpawnWeight) = (name.Trim(), description.Trim(), maySpawn, Mathf.Max(0, weight));
            c.Occupations = occupations.Split(',').Select(o => o.Trim()).Where(o => o != "").Distinct().ToList();
            Now.File = Files.Save(c);
            Now.Saved = c;
            Say("Saved as " + Now.File);
        });

        public bool SaveOutfit(string name, string description) => Try("Not saved", () =>
        {
            if (string.IsNullOrWhiteSpace(name)) throw new FormatException("an outfit needs a name");
            Now.OutfitFile = Files.Save(Clothes(name.Trim(), description.Trim()));
            Say("Saved as " + Now.OutfitFile);
        });

        public bool LoadCharacter(string path) => Try("Not loaded", () =>
        {
            if (DesignFiles.ReadFile(path) is not SavedCharacter c) throw new FormatException("the file is not a character");
            int i = People.FindIndex(p => p.Definition.id == c.BasedOn);
            if (i < 0) throw new FormatException($"it is based on \"{c.BasedOn}\", who is not here; one of {string.Join(", ", People.Select(p => p.Definition.id))} is needed");
            if (i != Selected || LineUp) Select(i);
            var left = new List<string>();
            if (c.Physique != null) left = Profiles.Dress(Who, catalog, c);   // U012: their own build and face, then what they wear
            else
                Who.Batch(() =>
                {
                    Who.ResetAppearance();
                    if (c.Person.Count > 0) left.AddRange(DesignFiles.Dress(Who, c.Person, Slots.IsIdentity));
                    left.AddRange(DesignFiles.Dress(Who, c.Garments, IsClothing));
                });
            cards[Who] = new Card { Saved = c, File = path };
            Prices(c.Garments);
            Loaded(c.Name, left);
        });

        public bool LoadOutfit(string path) => Try("Not loaded", () =>
        {
            if (DesignFiles.ReadFile(path) is not SavedOutfit o) throw new FormatException("the file is not an outfit");
            string body = Who.Definition.body == BodyTypes.Woman ? "woman" : "man";
            if (!string.IsNullOrEmpty(o.Body) && o.Body != body) throw new FormatException($"\"{o.Name}\" is cut for a {o.Body}");
            var left = DesignFiles.Dress(Who, o.Garments, IsClothing);
            Now.OutfitFile = path;
            Prices(o.Garments);
            Loaded(o.Name, left);
        });

        void Prices(List<SavedGarment> garments)
        {
            Now.Prices.Clear();
            foreach (var g in garments) Now.Prices[g.Garment] = g.Price;
        }

        void Loaded(string name, List<string> left) => Say($"Loaded \"{name}\"" + (left.Count > 0 ? "; left out: " + string.Join(", ", left) : ""), left.Count > 0);

        /// <summary>Reads Fabrics.json again, and the file the character on the stage came from.</summary>
        public void Reload()
        {
            string wrong = Files.LoadFabrics();
            foreach (var p in People) p.Renew();   // how each fabric shines, and what it lets through, may have changed
            string from = Now.File;
            bool loaded = from != "" && File.Exists(from);
            if (loaded && !LoadCharacter(from)) return;
            if (wrong != "") Say(wrong, true);
            else if (!Trouble || !loaded) Say(loaded ? $"Fabrics and \"{Notes.Name}\" read again from their files" : "Fabrics read again; this character has no file yet");
        }

        public bool ExportCharacter() => Try("Not exported", () => Exported(Character(), "character-" + DesignFiles.Id(Notes.Name)));
        public bool ExportOutfit() => Try("Not exported", () => Exported(Clothes(Notes.Name + ", outfit"), "outfit-" + DesignFiles.Id(Notes.Name)));
        public bool ExportEverything() => Try("Not exported", () =>
        {
            var all = Files.Everything();
            if (all.Characters.Count + all.Outfits.Count == 0) throw new FormatException("nothing has been saved yet");
            Exported(all, "everything");
        });

        void Exported(object o, string name)
        {
            string path = Files.Out(o, name);
            GUIUtility.systemCopyBuffer = DesignFiles.Json(o);
            Say($"Exported, and copied to the clipboard: {path}");
        }

        public bool ImportFile(string path) => Try("Not imported", () => Import(File.ReadAllText(path)));
        public bool ImportClipboard() => Try("Not imported", () => Import(GUIUtility.systemCopyBuffer ?? ""));

        void Import(string text)
        {
            var (paths, kept) = Files.TakeIn(text);
            if (paths.Count == 0) throw new FormatException("there is nothing in it");
            // one alone is put on straight away
            if (paths.Count == 1 && !(Path.GetDirectoryName(paths[0]) == Files.Characters ? LoadCharacter(paths[0]) : LoadOutfit(paths[0]))) return;
            Say($"Imported {paths.Count}" + (kept > 0 ? $"; {kept} under a new id, beside what was there" : "") + (Trouble ? "; " + Said : ""));
        }
    }
}
