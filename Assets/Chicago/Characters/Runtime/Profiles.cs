using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Characters.Designer;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chicago.Characters
{
    /// <summary>
    /// U012: the roles a citizen made in the Character Studio may have in the city, and what each wears there. A citizen in a
    /// role with a uniform wears it over their own build, face and hair; in the others they wear their own clothes.
    /// </summary>
    public static class Roles
    {
        public sealed class Role
        {
            public string Id, Title, Uniform, UniformW;
            public string UniformFor(BodyTypes body) => body == BodyTypes.Woman ? UniformW : Uniform;
            /// <summary>The game's looks (appearances.json) this role stands in for.</summary>
            public string[] Looks;
            /// <summary>Who may take it: a woman's look wants a woman, a man's a man; a trade anybody the player chose.</summary>
            public BodyTypes Body = BodyTypes.Both;
        }

        public static readonly Role[] All =
        {
            new() { Id = "pedestrian", Title = "Pedestrian", Looks = new[] { "characters/patron_man" }, Body = BodyTypes.Man },
            new() { Id = "pedestrian_w", Title = "Pedestrian (woman)", Looks = new[] { "characters/lady", "characters/patron_woman" }, Body = BodyTypes.Woman },
            new() { Id = "worker", Title = "Worker", Uniform = "workman", Looks = new[] { "characters/worker", "characters/foreman" } },
            new() { Id = "dockworker", Title = "Dockworker", Uniform = "shirt_and_suspenders", Looks = new[] { "characters/docker" } },
            new() { Id = "clerk", Title = "Clerk", UniformW = "office", Looks = new[] { "characters/clerk", "characters/dispatcher" } },
            new() { Id = "shopkeeper", Title = "Shopkeeper", Looks = new[] { "characters/grocer", "characters/dutch", "characters/barber" } },
            new() { Id = "bartender", Title = "Bartender", Uniform = "waistcoat_rolled", Looks = new[] { "characters/bartender" } },
            new() { Id = "croupier", Title = "Croupier", Uniform = "formal", Looks = new[] { "characters/croupier", "characters/dealer" } },
            new() { Id = "criminal", Title = "Criminal", Looks = new[] { "characters/rival", "characters/gangster", "characters/gangster_armed" } },
            new() { Id = "police", Title = "Police officer", Uniform = "policeman", Looks = new[] { "characters/police", "characters/police_armed" } },
            new() { Id = "singer", Title = "Singer", Looks = new[] { "characters/singer" }, Body = BodyTypes.Woman },
            new() { Id = "attendant", Title = "Doctor or attendant", Looks = new[] { "characters/vet", "characters/attendant" } },
        };

        public static Role Of(string id) => All.FirstOrDefault(r => r.Id == id);
        public static Role ForLook(string look) => All.FirstOrDefault(r => r.Looks.Contains(look));
    }

    /// <summary>U012: ready-made people to begin a citizen from, beyond the five characters of the catalogue.</summary>
    public static class CitizenBases
    {
        public sealed class Base
        {
            public string Id, Title, Character, Hair, Facial, Outfit, Skin, HairColour;
            public SavedPhysique Shape = new();
        }

        static SavedPhysique P(float height, float girth, float shoulders = 1, float legs = 1, float head = 1, float jaw = 1, float nose = 1, float noseLength = 1, float ears = 1, float brow = 0) =>
            new() { Height = height, Girth = girth, Shoulders = shoulders, Legs = legs, Head = head, Jaw = jaw, Nose = nose, NoseLength = noseLength, Ears = ears, Brow = brow };

        public static readonly Base[] All =
        {
            new() { Id = "man", Title = "A man in the street", Character = "man" },
            new() { Id = "woman", Title = "A woman in the street", Character = "woman" },
            new() { Id = "young_man", Title = "Young man", Character = "man", Hair = "hair_short", Outfit = "casual", Skin = "e7c3a4", HairColour = "6b4a2b", Shape = P(1.03f, .9f, .98f, 1.03f, .98f, .92f, .95f, .95f) },
            new() { Id = "office_man", Title = "Office man", Character = "man", Hair = "hair_slick", Outfit = "business_suit", Skin = "e3bfa2", HairColour = "2a1d14", Shape = P(1f, 1f, .97f, 1f, 1f, 1f, 1.05f, 1.05f, 1f, .3f) },
            new() { Id = "stout_man", Title = "Stout man", Character = "man", Hair = "hair_bald", Facial = "moustache", Outfit = "business_suit", Skin = "e8b89a", HairColour = "4a3a2c", Shape = P(.97f, 1.32f, 1.08f, .95f, 1.05f, 1.18f, 1.15f, .95f, 1.1f, -.2f) },
            new() { Id = "lanky_man", Title = "Tall, thin man", Character = "man", Hair = "hair_short", Outfit = "overcoat_fedora", Skin = "d9b293", HairColour = "8a6a43", Shape = P(1.13f, .84f, .93f, 1.07f, .97f, .88f, 1.2f, 1.28f, 1.15f, .4f) },
            new() { Id = "old_man", Title = "Old man", Character = "man", Hair = "hair_bald", Facial = "beard", Outfit = "trench_men", Skin = "e2c1ad", HairColour = "c9c4bb", Shape = P(.95f, 1.06f, .9f, .97f, 1.02f, .95f, 1.25f, 1.15f, 1.3f, -.4f) },
            new() { Id = "dock_hand", Title = "Broad-shouldered labourer", Character = "man", Hair = "hair_short", Outfit = "workman", Skin = "c8946e", HairColour = "1b130d", Shape = P(1.05f, 1.15f, 1.14f, 1f, 1.03f, 1.2f, 1.1f, 1f, 1.05f, -.5f) },
            new() { Id = "dark_man", Title = "Man of the South Side", Character = "man", Hair = "hair_short", Outfit = "business_suit", Skin = "6e4a33", HairColour = "120c08", Shape = P(1.04f, .98f, 1.04f, 1.02f, 1f, 1.05f, 1.15f, .9f) },
            new() { Id = "young_woman", Title = "Young woman", Character = "woman", Hair = "hair_bob", Outfit = "day_dress", Skin = "efd2bd", HairColour = "a9743f", Shape = P(.98f, .9f, .97f, 1.03f, .98f, .9f, .9f, .92f, .95f, .3f) },
            new() { Id = "matron", Title = "Matron", Character = "woman", Hair = "hair_bun", Outfit = "blouse_and_skirt", Skin = "e6c2a8", HairColour = "5a4634", Shape = P(.96f, 1.28f, 1.03f, .96f, 1.03f, 1.1f, 1.08f, 1f, 1f, -.2f) },
            new() { Id = "society_woman", Title = "Society woman", Character = "woman", Hair = "hair_waves", Outfit = "evening_dress", Skin = "f1d8c6", HairColour = "2b1b12", Shape = P(1.04f, .9f, .95f, 1.05f, .97f, .9f, .9f, 1f, .9f, .5f) },
            new() { Id = "working_woman", Title = "Working woman", Character = "woman", Hair = "hair_bun", Outfit = "blouse_and_skirt", Skin = "d7ab8a", HairColour = "3b2a1c", Shape = P(1f, 1.02f, 1.02f, 1f, 1f, 1f, 1.02f, 1f) },
            new() { Id = "old_woman", Title = "Old woman", Character = "woman", Hair = "hair_bun", Outfit = "winter_coat", Skin = "e7cdbf", HairColour = "d8d4cc", Shape = P(.93f, 1.1f, .93f, .96f, 1.02f, .95f, 1.15f, 1.1f, 1.15f, -.3f) },
            new() { Id = "dark_woman", Title = "Woman of the South Side", Character = "woman", Hair = "hair_waves", Outfit = "day_dress", Skin = "6a4632", HairColour = "100a06", Shape = P(1f, .98f, 1f, 1.02f, 1f, 1f, 1.1f, .92f) },
            new() { Id = "mercer", Title = "Danny Mercer's build", Character = "mercer" },
            new() { Id = "rourke", Title = "Rourke's build", Character = "rourke" },
            new() { Id = "bird", Title = "The Bird's build", Character = "bird" },
        };

        public static Base Of(string id) => All.FirstOrDefault(b => b.Id == id) ?? All[0];
    }

    /// <summary>
    /// U012: a saved character made into a figure: the catalogue's character they are based on, with their own build and face
    /// (a copy of the definition, never the asset), then their person (hair, skin, beard) and their clothes; in a role with a
    /// uniform, the uniform over them.
    /// </summary>
    public static class Profiles
    {
        static readonly Dictionary<ModularCharacter, CharacterDefinition> made = new();

        public static CharacterDefinition Definition(WardrobeCatalog cat, string basedOn, SavedPhysique shape)
        {
            var basis = cat.Character(basedOn) ?? cat.Character("man") ?? cat.characters[0];
            var d = Object.Instantiate(basis);
            d.name = basis.name;
            d.hideFlags = HideFlags.DontSave;
            shape?.ApplyTo(d);
            return d;
        }

        /// <summary>Sets the figure up anew as this character; what could not be put on is named in the list.</summary>
        public static List<string> Dress(ModularCharacter who, WardrobeCatalog cat, SavedCharacter c, string uniform = null)
        {
            var d = Definition(cat, c.BasedOn, c.Physique);
            if (made.TryGetValue(who, out var old) && old != null) Object.Destroy(old);
            made[who] = d;
            who.Setup(cat, d);
            var left = new List<string>();
            who.Batch(() =>
            {
                if (c.Person.Count > 0) left.AddRange(DesignFiles.Dress(who, c.Person, Slots.IsIdentity));
                if (c.Garments.Count > 0) left.AddRange(DesignFiles.Dress(who, c.Garments, s => !Slots.IsIdentity(s)));
                if (!string.IsNullOrEmpty(uniform) && cat.Outfit(uniform) is { } u && (u.fits & d.body) != 0) who.Apply(u);
            });
            return left;
        }

        /// <summary>A figure dressed as a ready-made person: build, face, hair, skin and an outfit of the period.</summary>
        public static void Begin(ModularCharacter who, WardrobeCatalog cat, CitizenBases.Base b)
        {
            var basis = cat.Character(b.Character) ?? cat.Character("man");
            var d = Definition(cat, basis.id, b.Hair == null && b.Outfit == null ? null : b.Shape);
            if (made.TryGetValue(who, out var old) && old != null) Object.Destroy(old);
            made[who] = d;
            who.Setup(cat, d);
            who.Batch(() =>
            {
                if (b.Hair != null && cat.Item(b.Hair) != null) who.Equip(b.Hair);
                if (b.Facial != null && cat.Item(b.Facial) != null) who.Equip(b.Facial);
                if (b.Outfit != null && cat.Outfit(b.Outfit) is { } o && (o.fits & d.body) != 0) who.Apply(o);
                if (b.Skin != null) foreach (var w in who.WornItems.Where(w => Slots.IsIdentity(w.Slot) && w.Item.Channel("skin") != null).ToList()) who.SetColour(w.Item.id, "skin", Hex(b.Skin));
                if (b.HairColour != null) foreach (var w in who.WornItems.Where(w => Slots.IsIdentity(w.Slot) && w.Item.Channel("hair") != null).ToList()) who.SetColour(w.Item.id, "hair", Hex(b.HairColour));
            });
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.grey;

        /// <summary>What the figure is now, written as a file has it (the files' own fields are kept from `notes`).</summary>
        public static SavedCharacter Capture(ModularCharacter who, SavedCharacter notes)
        {
            var c = new SavedCharacter
            {
                Id = notes?.Id ?? "", Name = notes?.Name ?? who.Definition.Title, Description = notes?.Description ?? "", BasedOn = who.Definition.id,
                Occupations = notes?.Occupations?.ToList() ?? new List<string>(), MaySpawn = notes?.MaySpawn ?? false, SpawnWeight = notes?.SpawnWeight ?? 1,
                Purpose = notes?.Purpose ?? "citizen", Target = notes?.Target ?? "", Enabled = notes?.Enabled ?? true, Base = notes?.Base ?? "",
                Physique = SavedPhysique.Of(who.Definition),
                Person = DesignFiles.Worn(who, Slots.IsIdentity), Garments = DesignFiles.Worn(who, s => !Slots.IsIdentity(s))
            };
            return c;
        }

        /// <summary>A short, stable fingerprint of a character as drawn (for the cache of baked sheets).</summary>
        public static string Print(SavedCharacter c, string variant)
        {
            var shape = new { c.BasedOn, c.Physique, c.Person, c.Garments, variant, PixelFigure.Version };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(shape);
            unchecked
            {
                ulong h = 14695981039346656037;
                foreach (char ch in json) { h ^= ch; h *= 1099511628211; }
                return h.ToString("x16");
            }
        }
    }
}
