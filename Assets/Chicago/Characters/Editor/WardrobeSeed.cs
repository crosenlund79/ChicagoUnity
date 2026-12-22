using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Chicago.Characters.EditorTools
{
    /// <summary>
    /// The wardrobe MC001 starts with, written out as assets. After that the assets are what counts: edit them in the
    /// Inspector. Running it again only adds what is missing; "start over" puts this table's values back (the assets keep
    /// their GUIDs, so nothing that refers to them breaks).
    /// </summary>
    public static class WardrobeSeed
    {
        public const string Root = "Assets/Chicago/Characters/Data", CatalogPath = "Assets/Chicago/Characters/Resources/Wardrobe.asset";   // U012: in Resources, so the game can load it
        const BodyTypes Man = BodyTypes.Man, Woman = BodyTypes.Woman, Both = BodyTypes.Both;
        const Region Arms = Region.UpperArms | Region.Forearms, Upper = Region.Torso | Region.Shoulders | Arms,
            JacketCovers = Upper | Region.Belt | Region.Seat | Region.Braces, CoatCovers = JacketCovers | Region.Lapels | Region.Waist | Region.JacketSkirt | Region.Thighs,
            DressCovers = Region.Torso | Region.Seat | Region.Skirts | Region.Braces | Region.Belt | Region.Thighs;

        static bool force;
        static readonly Dictionary<string, ClothingItem> items = new();
        static readonly Dictionary<string, OutfitPreset> outfits = new();

        [MenuItem("Chicago/Characters/Add missing wardrobe assets")]
        public static void Run() => Run(false);

        [MenuItem("Chicago/Characters/Start the wardrobe over (puts MC001's values back)")]
        static void StartOver()
        {
            if (EditorUtility.DisplayDialog("Start the wardrobe over?", "Every asset MC001 made gets its first values back. Assets you added stay as they are.", "Start over", "Cancel")) Run(true);
        }

        public static void Run(bool again)
        {
            force = again;
            items.Clear();
            outfits.Clear();
            foreach (var d in new[] { "Items", "Outfits", "Characters" }) Directory.CreateDirectory($"{Root}/{d}");
            AssetDatabase.Refresh();
            Items();
            Outfits();
            People();
            AssetDatabase.SaveAssets();
            CatalogKeeper.Rebuild();
            Debug.Log($"[Characters] the wardrobe: {items.Count} items, {outfits.Count} outfits");
        }

        static T Asset<T>(string folder, string id, Action<T> fill) where T : ScriptableObject
        {
            string path = $"{Root}/{folder}/{id}.asset";
            var there = AssetDatabase.LoadAssetAtPath<T>(path);
            if (there != null && !force) return there;
            var made = there != null ? there : ScriptableObject.CreateInstance<T>();
            if (there != null)
            {
                var blank = ScriptableObject.CreateInstance<T>();
                EditorUtility.CopySerialized(blank, made);
                UnityEngine.Object.DestroyImmediate(blank);
            }
            made.name = id;
            fill(made);
            if (there == null) AssetDatabase.CreateAsset(made, path);
            EditorUtility.SetDirty(made);
            return made;
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : throw new ArgumentException("not a colour: " + h);

        static ColourChannel Ch(string name, string hex, float rough = .85f, float metal = 0, string pattern = "") =>
            new() { name = name, colour = Hex(hex), roughness = rough, metal = metal, pattern = pattern };

        /// <summary>A channel of one of the fabrics: its smoothness, sheen and texture.</summary>
        static ColourChannel Of(string fabric, ColourChannel c, string texture = null)
        {
            var f = Fabrics.BuiltIn.First(x => x.Id == fabric);
            (c.fabric, c.roughness, c.sheen, c.texture, c.transparency) = (f.Id, 1 - f.Smoothness, f.Sheen, texture ?? f.Texture, 0);
            return c;
        }

        static ColourChannel Fur(string name, string hex)
        {
            var c = Ch(name, hex, .9f);
            (c.fabric, c.texture, c.sheen) = ("velvet", "fur", .3f);
            return c;
        }

        static void Item(string id, string title, Slot slot, BodyTypes fits, Cut cut, Region covers, CutSettings settings, ColourChannel[] channels, params Slot[] displaces) =>
            items[id] = Asset<ClothingItem>("Items", id, i =>
            {
                i.id = id; i.title = title; i.slot = slot; i.fits = fits; i.cut = cut; i.covers = covers;
                i.settings = settings ?? new CutSettings();
                i.channels = channels.ToList();
                i.displaces = displaces.ToList();
                i.awayWhenHandsFull = cut == Cut.Handbag;
                i.layer = cut is Cut.Slip or Cut.Camisole ? 14 : 0;   // over a corset
            });

        static ColourChannel[] C(params ColourChannel[] c) => c;

        static void Items()
        {
            // ------------------------------------------------ who somebody is (skin and hair take the character's own colours)
            Item("body", "Body", Slot.Base, Both, Cut.Body, 0, null, C(Ch("skin", "d9a88a", .7f), Ch("form", "cfc6b4", .9f)));
            Item("head", "Head", Slot.Head, Both, Cut.Head, 0, null, C(Ch("skin", "d9a88a", .7f), Ch("hair", "2e1f14", .65f)));
            Item("head_square", "Head, square jaw", Slot.Head, Both, Cut.Head, 0, new CutSettings { size = 1.14f }, C(Ch("skin", "d9a88a", .7f), Ch("hair", "2e1f14", .65f)));
            foreach (var (id, title, cut, fits) in new[]
                     {
                         ("hair_short", "Short hair", Cut.HairShort, Man), ("hair_slick", "Slicked back", Cut.HairSlick, Man), ("hair_bald", "Bald", Cut.HairBald, Man),
                         ("hair_bob", "Bob", Cut.HairBob, Woman), ("hair_waves", "Finger waves", Cut.HairWaves, Woman), ("hair_bun", "Worn up", Cut.HairBun, Woman)
                     })
                Item(id, title, Slot.Hair, fits, cut, 0, null, C(Ch("hair", "2e1f14", .65f)));
            Item("moustache", "Moustache", Slot.FacialHair, Man, Cut.Moustache, 0, null, C(Ch("hair", "2e1f14", .7f)));
            Item("beard", "Full beard", Slot.FacialHair, Man, Cut.Beard, 0, null, C(Ch("hair", "2e1f14", .9f)));

            // ------------------------------------------------ underneath
            Item("union_suit", "Union suit", Slot.Underlayers, Man, Cut.UnionSuit, Region.Torso | Region.Shoulders | Region.Seat, null, C(Ch("cloth", "d8d0bc", .92f)), Slot.Drawers);
            Item("slip", "Cotton slip", Slot.Underlayers, Woman, Cut.Slip, Region.Torso | Region.Seat, new CutSettings { length = .46f }, C(Ch("cloth", "e0d6c8", .8f)));
            Item("socks", "Wool socks", Slot.Legwear, Man, Cut.Socks, Region.Feet, null, C(Ch("cloth", "2a2a30", .95f)));
            Item("stockings", "Silk stockings", Slot.Legwear, Woman, Cut.Stockings, Region.Thighs | Region.Shins | Region.Feet, null, C(Ch("cloth", "b18c78", .6f)));

            // ------------------------------------------------ shirts
            Item("shirt", "Dress shirt", Slot.Shirt, Man, Cut.Shirt, Upper, null, C(Ch("cloth", "e8e4d8", .8f), Ch("buttons", "c9c2b0", .5f)), Slot.Dress);
            Item("shirt_rolled", "Shirt, sleeves rolled up", Slot.Shirt, Man, Cut.Shirt, Region.Torso | Region.Shoulders | Region.UpperArms, new CutSettings { sleeves = Sleeves.Rolled },
                C(Ch("cloth", "e4dfd0", .8f), Ch("buttons", "c9c2b0", .5f)), Slot.Dress);
            Item("pyjama_jacket", "Pyjama jacket", Slot.Shirt, Man, Cut.Shirt, Upper, null, C(Ch("cloth", "8fa0b8", .85f, 0, "pinstripe"), Ch("buttons", "e8e4d8", .5f)), Slot.Dress);
            Item("blouse", "Blouse", Slot.Shirt, Woman, Cut.Shirt, Upper | Region.Braces, null, C(Ch("cloth", "ece2d0", .7f), Ch("buttons", "b8a888", .4f)), Slot.Dress);
            Item("blouse_short", "Blouse, short sleeves", Slot.Shirt, Woman, Cut.Shirt, Region.Torso | Region.Shoulders | Region.Braces, new CutSettings { sleeves = Sleeves.Short },
                C(Ch("cloth", "c8d4cc", .7f), Ch("buttons", "8a9a90", .4f)), Slot.Dress);

            // ------------------------------------------------ from the waist down
            const Region legs = Region.Seat | Region.Thighs | Region.Shins;
            Item("trousers", "Suit trousers", Slot.Trousers, Man, Cut.Trousers, legs, null, C(Ch("cloth", "28282f", .88f)), Slot.Skirt, Slot.Dress);
            Item("trousers_belted", "Casual trousers with a belt", Slot.Trousers, Man, Cut.Trousers, legs, new CutSettings { belt = true }, C(Ch("cloth", "6a5c46", .88f, 0, "tweed"), Ch("belt", "1b1714", .5f), Ch("buckle", "b59a5a", .35f, .6f)), Slot.Skirt, Slot.Dress);
            Item("pyjama_trousers", "Pyjama trousers", Slot.Trousers, Man, Cut.PyjamaTrousers, legs, null, C(Ch("cloth", "8fa0b8", .85f, 0, "pinstripe")), Slot.Skirt, Slot.Dress);
            Item("skirt", "Day skirt", Slot.Skirt, Woman, Cut.Skirt, Region.Seat | Region.Skirts | Region.Thighs, new CutSettings { length = .66f, flare = .25f }, C(Ch("cloth", "4a4238", .88f, 0, "tweed")), Slot.Trousers, Slot.Dress);
            Slot[] instead = { Slot.Shirt, Slot.Skirt, Slot.Trousers, Slot.Waistcoat };
            Item("evening_gown", "Evening gown", Slot.Dress, Woman, Cut.Dress, DressCovers, new CutSettings { length = .9f, sleeves = Sleeves.None, collar = Collar.Plain },
                C(Ch("cloth", "1f5a3c", .5f, 0, "sequin"), Ch("trim", "d8c07a", .4f)), instead);
            Item("day_dress", "Day dress", Slot.Dress, Woman, Cut.Dress, DressCovers | Region.Shoulders, new CutSettings { length = .66f, sleeves = Sleeves.Short, belt = true },
                C(Ch("cloth", "6a7f9a", .8f, 0, "check"), Ch("trim", "ece6d8", .7f)), instead);
            Item("wool_dress", "Wool dress, long sleeves", Slot.Dress, Woman, Cut.Dress, DressCovers | Upper, new CutSettings { length = .54f, belt = true },
                C(Ch("cloth", "6a2f3a", .9f), Ch("trim", "d8ccb4", .7f)), instead);
            Item("nightgown", "Nightgown", Slot.Dress, Woman, Cut.Dress, DressCovers | Upper, new CutSettings { length = .84f, flare = .27f },
                C(Ch("cloth", "dfe0e6", .85f), Ch("trim", "f2efe8", .8f)), instead);

            // ------------------------------------------------ at the neck, and over the shirt
            Item("tie", "Necktie", Slot.Neckwear, Man, Cut.Tie, 0, null, C(Ch("cloth", "9e1f19", .55f)));
            Item("bow_tie", "Bow tie", Slot.Neckwear, Man, Cut.BowTie, 0, null, C(Ch("cloth", "1a1a22", .55f)));
            Item("waistcoat", "Waistcoat", Slot.Waistcoat, Man, Cut.Waistcoat, Region.Braces, null, C(Ch("cloth", "4f4a42", .88f), Ch("buttons", "c9b06a", .35f, .6f)), Slot.Dress);
            Item("jacket", "Suit jacket", Slot.Jacket, Man, Cut.Jacket, JacketCovers, null, C(Ch("cloth", "6c7078", .88f)));
            Item("jacket_long", "Suit jacket, cut long", Slot.Jacket, Man, Cut.Jacket, JacketCovers, new CutSettings { length = .27f }, C(Ch("cloth", "3d3e46", .88f, 0, "chalk")));
            Item("jacket_double", "Double-breasted jacket", Slot.Jacket, Man, Cut.Jacket, JacketCovers, new CutSettings { doubleBreasted = true }, C(Ch("cloth", "4a3527", .88f, 0, "chalk")));
            Item("work_jacket", "Work jacket", Slot.Jacket, Man, Cut.Jacket, JacketCovers, new CutSettings { length = .18f }, C(Ch("cloth", "6b5138", .88f, 0, "tweed")));
            Item("cardigan", "Cardigan", Slot.Jacket, Both, Cut.Cardigan, JacketCovers, new CutSettings { length = .12f }, C(Ch("cloth", "6f6a60", .88f, 0, "knit")));

            // ------------------------------------------------ coats and robes
            Item("overcoat_belted", "Belted overcoat, collar up", Slot.Coat, Man, Cut.LongCoat, CoatCovers | Region.Front,
                new CutSettings { length = .62f, belt = true, doubleBreasted = true, collar = Collar.TurnedUp }, C(Ch("cloth", "3f4d66", .88f, 0, "herringbone"), Ch("buckle", "b59a5a", .35f, .6f)));
            Item("overcoat", "Overcoat", Slot.Coat, Man, Cut.LongCoat, CoatCovers, new CutSettings { length = .6f }, C(Ch("cloth", "2c2b31", .88f, 0, "herringbone")));
            Item("overcoat_fur", "Overcoat with a fur collar", Slot.Coat, Man, Cut.LongCoat, CoatCovers, new CutSettings { length = .6f, collar = Collar.Fur }, C(Ch("cloth", "a8875c", .88f), Ch("fur", "4d3726", 1)));
            Item("police_coat", "Policeman's greatcoat", Slot.Coat, Man, Cut.LongCoat, CoatCovers | Region.Front,
                new CutSettings { length = .6f, doubleBreasted = true, brassButtons = true, collar = Collar.TurnedUp }, C(Ch("cloth", "1f2a52", .88f), Ch("buttons", "d9b04a", .3f, .75f)));
            Item("ladies_coat", "Coat with a fur collar", Slot.Coat, Woman, Cut.LongCoat, CoatCovers | Region.Front, new CutSettings { length = .62f, collar = Collar.Fur, furCuffs = true },
                C(Ch("cloth", "2f4a36", .88f), Ch("fur", "5a4532", 1)));
            Item("ladies_coat_belted", "Belted coat", Slot.Coat, Woman, Cut.LongCoat, CoatCovers | Region.Front, new CutSettings { length = .6f, belt = true }, C(Ch("cloth", "7e1f26", .88f), Ch("buckle", "b59a5a", .35f, .6f)));
            Item("bathrobe", "Bathrobe", Slot.Coat, Man, Cut.Robe, CoatCovers, new CutSettings { length = .64f }, C(Ch("cloth", "5a2a30", .95f), Ch("trim", "c9a86a", .8f)));
            Item("dressing_gown", "Dressing gown", Slot.Coat, Woman, Cut.Robe, CoatCovers, new CutSettings { length = .82f }, C(Ch("cloth", "4a5f86", .6f), Ch("trim", "d8ccb0", .6f)));

            // ------------------------------------------------ feet and hands
            Item("oxfords", "Oxfords", Slot.Shoes, Man, Cut.Oxfords, Region.Feet, null, C(Ch("leather", "1a120c", .35f)));
            Item("boots", "Boots", Slot.Shoes, Man, Cut.Boots, Region.Feet, null, C(Ch("leather", "33221a", .55f)));
            Item("spectators", "Two-tone spectators", Slot.Shoes, Man, Cut.Spectators, Region.Feet, null, C(Ch("leather", "2a1a10", .35f), Ch("white", "ece6d6", .4f)));
            Item("heels", "Heels", Slot.Shoes, Woman, Cut.Heels, Region.Feet, null, C(Ch("leather", "1b1512", .35f)));
            Item("slippers", "House slippers", Slot.Shoes, Both, Cut.Slippers, Region.Feet, null, C(Ch("leather", "5a3a2a", .9f), Ch("trim", "c8b490", 1)));
            Item("gloves", "Gloves", Slot.Gloves, Both, Cut.Gloves, Region.Hands, null, C(Ch("cloth", "5a4532", .55f)));
            Item("gloves_long", "Evening gloves", Slot.Gloves, Woman, Cut.LongGloves, Region.Hands | Region.Forearms, null, C(Ch("cloth", "ece8e0", .55f)));

            // ------------------------------------------------ hats and glasses
            Item("fedora", "Fedora", Slot.Hat, Man, Cut.Fedora, 0, null, C(Ch("cloth", "74787d"), Ch("band", "222226", .7f)));
            Item("fedora_wide", "Fedora, wide brim", Slot.Hat, Man, Cut.Fedora, 0, new CutSettings { size = 1.12f }, C(Ch("cloth", "5c3f29"), Ch("band", "17110c", .7f)));
            Item("homburg", "Homburg", Slot.Hat, Man, Cut.Homburg, 0, null, C(Ch("cloth", "1d1c20"), Ch("band", "0d0d0f", .7f)));
            Item("bowler", "Bowler", Slot.Hat, Man, Cut.Bowler, 0, null, C(Ch("cloth", "17161a")));
            Item("flat_cap", "Flat cap", Slot.Hat, Man, Cut.FlatCap, 0, null, C(Ch("cloth", "4f4b42")));
            Item("newsboy_cap", "Newsboy cap", Slot.Hat, Man, Cut.NewsboyCap, 0, null, C(Ch("cloth", "5a5040")));
            Item("police_cap", "Policeman's cap", Slot.Hat, Man, Cut.PoliceCap, 0, null, C(Ch("cloth", "1a213f"), Ch("band", "0c0c10", .4f), Ch("visor", "08080a", .2f), Ch("badge", "e0c060", .25f, .8f), Ch("cord", "d9b04a", .3f, .75f)));
            Item("cloche", "Cloche", Slot.Hat, Woman, Cut.Cloche, 0, null, C(Ch("cloth", "2f3a2c"), Ch("band", "8a6c3a", .7f)));
            Item("beret", "Beret", Slot.Hat, Woman, Cut.Beret, 0, null, C(Ch("cloth", "6a2433")));
            Item("small_hat", "Tilted hat with a feather", Slot.Hat, Woman, Cut.SmallHat, 0, null, C(Ch("cloth", "1a1416"), Ch("band", "d6ab4c", .8f)));
            Item("headband", "Jewelled headband", Slot.Hat, Woman, Cut.Headband, 0, null, C(Ch("cloth", "1a1a1a"), Ch("band", "d8c07a", .3f, .6f)));
            Item("spectacles", "Wire spectacles", Slot.Eyewear, Both, Cut.Spectacles, 0, null, C(Ch("frame", "c9a85a", .3f, .7f)));
            Item("dark_glasses", "Dark glasses", Slot.Eyewear, Both, Cut.DarkGlasses, 0, null, C(Ch("frame", "2a1a12", .4f), Ch("lens", "15181a", .12f)));

            // ------------------------------------------------ accessories
            Item("braces", "Suspenders", Slot.Accessories, Man, Cut.Braces, 0, null, C(Ch("cloth", "6a2420", .8f), Ch("clips", "c9b06a", .3f, .7f)));
            Item("watch_chain", "Watch chain", Slot.Accessories, Man, Cut.WatchChain, 0, null, C(Ch("metal", "d4b35a", .3f, .8f)));
            Item("pocket_square", "Pocket square", Slot.Accessories, Man, Cut.PocketSquare, 0, null, C(Ch("cloth", "f0ece0", .6f)));
            Item("scarf", "Scarf", Slot.Accessories, Both, Cut.Scarf, 0, null, C(Ch("cloth", "d8cfb4", .95f, 0, "knit")));
            Item("handbag", "Handbag", Slot.Accessories, Woman, Cut.Handbag, 0, null, C(Ch("leather", "3a2a1c", .45f), Ch("clasp", "c9a85a", .35f, .6f)));
            Item("pearls", "Pearls", Slot.Accessories, Woman, Cut.Pearls, 0, null, C(Ch("cloth", "f2efe6", .25f)));
            Item("stole", "Fur stole", Slot.Accessories, Woman, Cut.Stole, 0, null, C(Ch("cloth", "e2d8c4", 1)));
            Item("wrap", "Evening wrap", Slot.Accessories, Woman, Cut.Wrap, 0, null, C(Ch("cloth", "2a2433", .9f)));
            Item("police_star", "Police star", Slot.Accessories, Man, Cut.PoliceStar, 0, null, C(Ch("metal", "ead27a", .25f, .85f)));
            Item("sam_browne", "Sam Browne belt and holster", Slot.Accessories, Man, Cut.SamBrowne, 0, null, C(Ch("leather", "4a2a14", .45f), Ch("buckle", "d9b04a", .3f, .75f), Ch("revolver", "1a1a1c", .35f, .5f)));
            Item("nightstick", "Nightstick", Slot.Accessories, Man, Cut.Nightstick, 0, null, C(Ch("wood", "3a2412", .35f), Ch("ring", "1a1a1a", .5f)));

            // ------------------------------------------------ the costume designer's: cloth by fabric
            const Region under = Region.Torso | Region.Seat;
            Item("silk_slip", "Silk slip", Slot.Underlayers, Woman, Cut.Slip, under, new CutSettings { length = .5f, vNeck = true }, C(Of("silk", Ch("cloth", "e6cdbd")), Ch("trim", "c9a593", .6f)));
            Item("chemise", "Chemise", Slot.Underlayers, Woman, Cut.Chemise, 0, new CutSettings { length = .34f }, C(Of("cotton", Ch("cloth", "efe8dc")), Ch("trim", "d9c7b0", .7f)));
            Item("teddy", "Teddy (step-in)", Slot.Underlayers, Woman, Cut.Teddy, Region.Seat, null, C(Of("silk", Ch("cloth", "d9b8ae")), Ch("trim", "efe4d4", .7f)), Slot.Drawers);
            Item("combinations", "Cotton combinations", Slot.Underlayers, Woman, Cut.Combinations, under | Region.Shoulders, null, C(Of("cotton", Ch("cloth", "ece6d8")), Ch("trim", "cfc0a6", .8f)), Slot.Drawers);
            Item("camisole", "Camisole", Slot.Underlayers, Woman, Cut.Camisole, 0, null, C(Of("satin", Ch("cloth", "e9dcc8")), Ch("trim", "c8b08c", .6f)));
            Item("corset", "Corset", Slot.Foundation, Woman, Cut.Corset, 0, null, C(Of("satin", Ch("cloth", "c9a79b")), Ch("trim", "efe6da", .6f)));
            Item("girdle", "Girdle", Slot.Foundation, Woman, Cut.Girdle, 0, null, C(Of("satin", Ch("cloth", "d3b7a6")), Ch("trim", "b4937f", .6f)));
            Item("brassiere", "Brassiere", Slot.Bust, Woman, Cut.Brassiere, 0, new CutSettings { length = .135f, straps = .018f }, C(Of("cotton", Ch("cloth", "e8dccd")), Ch("trim", "cdb89f", .7f)));
            Item("briefs", "Cotton briefs", Slot.Drawers, Woman, Cut.Briefs, Region.Seat, null, C(Of("cotton", Ch("cloth", "e9e2d4")), Ch("trim", "c7b79e", .8f)));
            Item("bloomers", "Bloomers", Slot.Drawers, Woman, Cut.Bloomers, Region.Seat, null, C(Of("cotton", Ch("cloth", "c9d2d6")), Ch("trim", "eef0ee", .8f)));
            Item("french_knickers", "French knickers", Slot.Drawers, Woman, Cut.FrenchKnickers, Region.Seat, null, C(Of("silk", Ch("cloth", "c6b3c4")), Ch("trim", "efe6ea", .7f)));
            Item("garter_belt", "Garter belt", Slot.Garters, Woman, Cut.GarterBelt, 0, null, C(Of("satin", Ch("cloth", "d8bfae")), Ch("trim", "efe6da", .6f), Ch("clips", "c8c8c4", .3f, .8f)));
            Item("socks_women", "Ankle socks", Slot.Legwear, Woman, Cut.Socks, Region.Feet, null, C(Of("cotton", Ch("cloth", "f0ece0"))));
            Item("undershirt", "Undershirt, short sleeves", Slot.Underlayers, Man, Cut.Undershirt, Region.Torso | Region.Shoulders, new CutSettings { sleeves = Sleeves.Short }, C(Of("cotton", Ch("cloth", "ece8dc"))));
            Item("vest", "Sleeveless undershirt", Slot.Underlayers, Man, Cut.Undershirt, 0, new CutSettings { sleeves = Sleeves.None }, C(Of("cotton", Ch("cloth", "f0ece2"), "ribbed")));
            Item("long_underwear", "Long underwear", Slot.Underlayers, Man, Cut.LongUnderwear, Upper | legs, null, C(Of("wool", Ch("cloth", "c9b79c"))), Slot.Drawers);
            Item("boxers", "Boxer shorts", Slot.Drawers, Man, Cut.BoxerShorts, Region.Seat, null, C(Of("cotton", Ch("cloth", "b9c4d2", .85f, 0, "stripe")), Ch("trim", "efeae0", .5f)));
            Item("briefs_men", "Knitted short drawers", Slot.Drawers, Man, Cut.Briefs, Region.Seat, null, C(Of("cotton", Ch("cloth", "e4dfd0")), Ch("trim", "b8ad96", .8f)));
            Item("sock_garters", "Sock suspenders", Slot.Garters, Man, Cut.SockGarters, 0, null, C(Ch("cloth", "3a3f55", .8f), Ch("clips", "c9b06a", .3f, .7f)));

            Item("shirt_casual", "Casual shirt, checked", Slot.Shirt, Man, Cut.Shirt, Upper, null, C(Of("cotton", Ch("cloth", "8a5a46", .85f, 0, "check")), Ch("buttons", "d8d0bc", .5f)), Slot.Dress);
            Item("shirt_women", "Tailored shirt", Slot.Shirt, Woman, Cut.Shirt, Upper | Region.Braces, null, C(Of("cotton", Ch("cloth", "dfe4ea", .85f, 0, "pinstripe")), Ch("buttons", "8a8f98", .4f)), Slot.Dress);
            Item("cocktail_dress", "Cocktail dress", Slot.Dress, Woman, Cut.Dress, DressCovers, new CutSettings { length = .6f, sleeves = Sleeves.None, collar = Collar.Plain, belt = true },
                C(Of("satin", Ch("cloth", "6e1a2c")), Of("satin", Ch("trim", "1c1418"))), instead);
            Item("trench_men", "Trench coat", Slot.Coat, Man, Cut.LongCoat, CoatCovers, new CutSettings { length = .62f, belt = true, doubleBreasted = true, trench = true }, C(Of("cotton", Ch("cloth", "a8916a")), Ch("buckle", "b59a5a", .35f, .6f)));
            Item("trench_women", "Trench coat", Slot.Coat, Woman, Cut.LongCoat, CoatCovers, new CutSettings { length = .6f, belt = true, doubleBreasted = true, trench = true }, C(Of("cotton", Ch("cloth", "b59c74")), Ch("buckle", "b59a5a", .35f, .6f)));
            Item("wool_overcoat_women", "Wool overcoat", Slot.Coat, Woman, Cut.LongCoat, CoatCovers, new CutSettings { length = .62f, doubleBreasted = true }, C(Of("wool", Ch("cloth", "4b5568", .9f, 0, "herringbone"))));
            Item("fur_coat", "Fur coat", Slot.Coat, Woman, Cut.LongCoat, CoatCovers | Region.Front, new CutSettings { length = .6f, collar = Collar.Fur, furCuffs = true }, C(Fur("cloth", "5b4030"), Fur("fur", "6b4d38")));
            Item("boots_women", "Laced boots", Slot.Shoes, Woman, Cut.AnkleBoots, Region.Feet, null, C(Of("leather", Ch("leather", "3a241a")), Ch("laces", "15100d", .8f)));
            Item("necklace", "Necklace with a pendant", Slot.Accessories, Woman, Cut.Necklace, 0, null, C(Ch("cloth", "d8b860", .25f, .85f), Ch("stone", "2a6a52", .12f)));
            Item("earrings", "Drop earrings", Slot.Accessories, Woman, Cut.Earrings, 0, new CutSettings { length = .016f }, C(Ch("cloth", "d8b860", .25f, .85f), Ch("stone", "2a6a52", .12f)));
            Item("earrings_pearl", "Pearl earrings", Slot.Accessories, Woman, Cut.Earrings, 0, new CutSettings { length = 0 }, C(Ch("cloth", "f2efe6", .25f)));

            // ------------------------------------------------ the layer under everything, and more ways to dress underneath
            Item("base_fitted", "Fitted base layer", Slot.BaseLayer, Both, Cut.BaseLayer, under, new CutSettings { sleeves = Sleeves.None }, C(Of("cotton", Ch("cloth", "cfc6b4")), Ch("trim", "b5aa95", .8f)));
            Item("base_singlet", "Singlet base layer", Slot.BaseLayer, Both, Cut.BaseLayer, under, new CutSettings { sleeves = Sleeves.None, straps = .042f }, C(Of("cotton", Ch("cloth", "e4dfd2"), "ribbed"), Ch("trim", "c2b8a4", .8f)));
            Item("base_high", "High-necked base layer", Slot.BaseLayer, Both, Cut.BaseLayer, under | Region.Shoulders, new CutSettings { sleeves = Sleeves.Short, collar = Collar.Plain }, C(Of("wool", Ch("cloth", "b9ab92")), Ch("trim", "8f836d", .8f)));
            Item("camisole_v", "Camisole, V-neck", Slot.Underlayers, Woman, Cut.Camisole, 0, new CutSettings { vNeck = true }, C(Of("silk", Ch("cloth", "cfd8dc")), Ch("trim", "efe9dd", .7f)));
            Item("bandeau", "Bandeau brassiere", Slot.Bust, Woman, Cut.Brassiere, 0, new CutSettings { length = .105f }, C(Of("satin", Ch("cloth", "dfc4b8")), Ch("trim", "b89684", .7f)));
            Item("brassiere_long", "Long-line brassiere", Slot.Bust, Woman, Cut.Brassiere, 0, new CutSettings { length = .25f, straps = .024f }, C(Of("cotton", Ch("cloth", "e6d3c4")), Ch("trim", "c4a791", .7f)));
            Item("briefs_high", "High-waisted briefs", Slot.Drawers, Woman, Cut.HighBriefs, Region.Seat, null, C(Of("satin", Ch("cloth", "e2cdbf")), Ch("trim", "c3a593", .7f)));
            Item("stockings_welt", "Stockings with welts", Slot.Legwear, Woman, Cut.ThighStockings, Region.Shins | Region.Feet, null, C(Of("silk", Ch("cloth", "a98570")), Ch("trim", "7d5f4e", .6f)));
            Item("stockings_rolled", "Rolled stockings", Slot.Legwear, Woman, Cut.RolledStockings, Region.Feet, null, C(Of("cotton", Ch("cloth", "8f7a6a"))));
            Item("undershirt_button", "Button-front undershirt", Slot.Underlayers, Man, Cut.ButtonUndershirt, Region.Torso | Region.Shoulders, new CutSettings { sleeves = Sleeves.Short }, C(Of("cotton", Ch("cloth", "e6dfcd")), Ch("buttons", "a89a80", .5f)));
            Item("undershirt_long", "Button-front undershirt, long sleeves", Slot.Underlayers, Man, Cut.ButtonUndershirt, Upper, new CutSettings { sleeves = Sleeves.Long }, C(Of("wool", Ch("cloth", "b5a284")), Ch("buttons", "e0d8c4", .5f)));
            Item("long_drawers", "Long drawers", Slot.Drawers, Man, Cut.LongDrawers, legs, null, C(Of("wool", Ch("cloth", "b5a284")), Ch("trim", "8f7f64", .8f)));
            Item("waistcoat_double", "Double-breasted waistcoat", Slot.Waistcoat, Man, Cut.Waistcoat, Region.Braces, new CutSettings { doubleBreasted = true }, C(Ch("cloth", "5a5348", .88f), Ch("buttons", "c9b06a", .35f, .6f)), Slot.Dress);
            Item("skirt_flared", "Flared skirt", Slot.Skirt, Woman, Cut.Skirt, Region.Seat | Region.Skirts | Region.Thighs, new CutSettings { length = .56f, flare = .33f }, C(Of("wool", Ch("cloth", "6a2433"))), Slot.Trousers, Slot.Dress);

            // made of parts in the Inspector only, and of a model made outside Unity: the two ways that need no code
            items["carnation"] = Asset<ClothingItem>("Items", "carnation", i =>
            {
                i.id = "carnation"; i.title = "Buttonhole carnation (parts only)"; i.slot = Slot.Accessories; i.fits = Both; i.cut = Cut.None;
                i.channels = new List<ColourChannel> { Ch("petals", "c8202a", .8f), Ch("leaf", "2f5a34", .8f) };
                i.parts = new List<PartSpec>
                {
                    new() { name = "flower", shape = PartShape.Ball, size = new Vector3(.022f, .03f, 0), position = new Vector3(-.078f, .385f, .135f), channel = "petals", region = Region.Lapels },
                    new() { name = "leaf", shape = PartShape.Box, size = new Vector3(.008f, .04f, .004f), position = new Vector3(-.07f, .36f, .137f), rotation = new Vector3(10, 0, 20), channel = "leaf", region = Region.Lapels }
                };
            });
            items["top_hat"] = Asset<ClothingItem>("Items", "top_hat", i =>
            {
                i.id = "top_hat"; i.title = "Top hat (imported model)"; i.slot = Slot.Hat; i.fits = Man; i.cut = Cut.None;
                i.channels = new List<ColourChannel> { Ch("cloth", "18171b", .4f) };
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/External/top_hat.obj");
                if (model == null) Debug.LogWarning("[Characters] External/top_hat.obj is missing: the top hat has no model");
                i.prefabs = new List<PrefabSpec> { new() { prefab = model, joint = FigureJoint.Head, position = new Vector3(0, .07f, 0), channel = "cloth" } };
            });
        }

        // ------------------------------------------------------------------ outfits

        /// <summary>"item" or "item channel=hex channel=hex/pattern"</summary>
        static void Outfit(string id, string title, BodyTypes fits, params string[] lines) =>
            outfits[id] = Asset<OutfitPreset>("Outfits", id, o =>
            {
                o.id = id; o.title = title; o.fits = fits;
                o.items = lines.Select(line =>
                {
                    var words = line.Split(' ');
                    if (!items.TryGetValue(words[0], out var item)) throw new ArgumentException($"{id}: no item \"{words[0]}\"");
                    var e = new OutfitEntry { item = item };
                    foreach (var w in words.Skip(1))
                    {
                        string[] kv = w.Split('='), look = kv[1].Split('/');
                        if (item.Channel(kv[0]) == null) throw new ArgumentException($"{id}: {words[0]} has no channel \"{kv[0]}\"");
                        e.overrides.Add(new ChannelOverride { channel = kv[0], colour = Hex(look[0]), changePattern = look.Length > 1, pattern = look.Length > 1 ? look[1] : "" });
                    }
                    return e;
                }).ToList();
            });

        static void Outfits()
        {
            // as the shipped sheets have them
            Outfit("mercer_overcoat", "Mercer: overcoat and fedora", Man, "union_suit", "socks", "shirt cloth=ebe6d6", "tie cloth=9e1f19", "trousers cloth=28282f", "jacket cloth=28282f",
                "overcoat_belted", "oxfords leather=1a120c", "fedora_wide", "scarf");
            Outfit("rourke_suit", "Rourke: chalk-stripe suit", Man, "union_suit", "socks", "shirt cloth=ece8dc", "tie cloth=5a1a1a", "trousers cloth=3d3e46/chalk", "waistcoat cloth=3d3e46/",
                "jacket_long", "oxfords leather=0d0b0b", "homburg", "pocket_square cloth=a3201a", "watch_chain");
            Outfit("business_suit", "Business suit", Man, "union_suit", "socks", "shirt cloth=eae8e0", "tie cloth=2f4a7a", "trousers cloth=6c7078", "jacket", "oxfords leather=17110d",
                "fedora", "pocket_square");
            Outfit("winter_coat", "Winter coat and cloche", Woman, "slip", "stockings cloth=c49e88", "wool_dress", "ladies_coat", "heels", "gloves", "cloche", "handbag");
            Outfit("bird_stage", "The Bird: on stage", Woman, "slip", "stockings cloth=1f5a3c", "evening_gown", "heels leather=1f5a3c", "gloves cloth=ece8e0", "pearls");
            // men
            Outfit("shirt_and_suspenders", "Shirt and suspenders", Man, "union_suit", "socks", "shirt", "tie cloth=263a5e", "trousers cloth=45433f", "braces", "oxfords");
            Outfit("waistcoat_rolled", "Waistcoat, sleeves rolled up", Man, "union_suit", "socks", "shirt_rolled", "bow_tie", "trousers cloth=1e1d22", "waistcoat cloth=5e1d24", "watch_chain", "oxfords");
            Outfit("casual", "Cardigan and flat cap", Man, "union_suit", "socks cloth=5a4a3a", "shirt cloth=c8bfa4", "trousers_belted", "cardigan", "boots", "flat_cap");
            Outfit("workman", "Workman", Man, "union_suit", "socks", "shirt cloth=c9c0a6", "trousers_belted cloth=5e5e62/", "work_jacket", "boots", "newsboy_cap", "scarf cloth=8a3426");
            Outfit("overcoat_fedora", "Dark overcoat and fedora", Man, "union_suit", "socks", "shirt", "tie cloth=2a2a33", "trousers cloth=1f1f24", "jacket cloth=1f1f24", "overcoat", "oxfords", "fedora cloth=1c1b1d band=0b0b0c");
            Outfit("formal", "Top hat and carnation", Man, "union_suit", "socks cloth=141418", "shirt cloth=f2efe6", "bow_tie", "trousers cloth=17161a", "waistcoat cloth=ece8dc buttons=d8d0b8", "jacket_long cloth=17161a/", "oxfords leather=0d0b0b", "top_hat", "carnation");
            Outfit("trench_men", "Trench coat", Man, "undershirt", "boxers", "socks", "shirt", "tie cloth=3a2a22", "trousers cloth=3a3630", "jacket cloth=3a3630", "trench_men", "oxfords leather=2a1a10", "fedora cloth=5a4a38 band=2a1f16");
            Outfit("pyjamas", "Pyjamas", Man, "union_suit", "pyjama_jacket", "pyjama_trousers", "slippers");
            Outfit("bathrobe", "Pyjamas and bathrobe", Man, "union_suit", "pyjama_jacket", "pyjama_trousers", "bathrobe", "slippers");
            Outfit("policeman", "Disguise: policeman", Man, "union_suit", "socks", "shirt cloth=8a93a8", "trousers cloth=171d38", "police_coat", "boots leather=0f0d0c", "police_cap", "police_star", "sam_browne", "nightstick");
            // women
            Outfit("evening_dress", "Evening dress and wrap", Woman, "slip", "stockings", "evening_gown cloth=8a2436/", "heels leather=2a0f0f", "gloves_long", "pearls", "wrap");
            Outfit("day_dress", "Day dress", Woman, "slip", "stockings", "day_dress", "heels leather=5a3a26", "beret cloth=3a4a66", "handbag");
            Outfit("blouse_and_skirt", "Blouse and skirt", Woman, "slip", "stockings", "blouse", "skirt", "heels");
            Outfit("office", "Blouse, skirt and cardigan", Woman, "slip", "stockings", "blouse_short", "skirt cloth=3a3a44/", "cardigan cloth=7a3a3a", "heels", "spectacles");
            Outfit("red_coat", "Red coat and stole", Woman, "slip", "stockings", "wool_dress cloth=3a2a2e/", "ladies_coat_belted", "heels leather=2a0f0f", "gloves cloth=1f1919", "small_hat", "stole", "handbag leather=1f1919");
            Outfit("cocktail", "Cocktail dress", Woman, "silk_slip", "stockings", "cocktail_dress", "heels leather=1a1014", "gloves_long cloth=1c1418", "necklace", "earrings", "small_hat");
            Outfit("fur_coat", "Fur coat", Woman, "silk_slip", "stockings", "wool_dress cloth=2c2a30/", "fur_coat", "heels", "gloves cloth=1f1919", "cloche cloth=2a2226", "earrings_pearl");
            Outfit("trench_women", "Trench coat and beret", Woman, "slip", "stockings", "shirt_women", "skirt cloth=3a3a44/", "trench_women", "boots_women", "beret cloth=2a3a52", "handbag");
            Outfit("nightgown", "Nightgown", Woman, "slip", "nightgown", "slippers leather=8a6a7a");
            Outfit("dressing_gown", "Nightgown and dressing gown", Woman, "slip", "nightgown", "dressing_gown", "slippers leather=8a6a7a");
        }

        // ------------------------------------------------------------------ people

        static void Person(string id, string title, BodyTypes body, float height, float girth, string skin, string hairColour, string hair, string outfit, string sheet) =>
            Asset<CharacterDefinition>("Characters", id, c =>
            {
                c.id = id; c.title = title; c.body = body; c.height = height; c.girth = girth; c.skin = Hex(skin); c.hairColour = Hex(hairColour);
                c.baseBody = items["body"]; c.head = items["head"]; c.hair = items[hair]; c.defaultOutfit = outfits[outfit]; c.shippedSheet = sheet;
            });

        static void People()
        {
            Person("mercer", "Danny Mercer", Man, 1.03f, .98f, "d9a88a", "2e1f14", "hair_short", "mercer_overcoat", "mercer");
            Person("rourke", "Mr. Rourke", Man, 1.02f, 1.3f, "e2a88c", "7a7470", "hair_short", "rourke_suit", "boss");
            Person("man", "A man in the street", Man, 1.02f, .96f, "e2b394", "5a3b22", "hair_slick", "business_suit", "gent_a");
            Person("woman", "A woman in the street", Woman, 1.01f, .94f, "f0c7ae", "b88a4e", "hair_waves", "winter_coat", "lady_b");
            Person("bird", "The Bird", Woman, 1.01f, .94f, "f0c8b0", "6a2f1a", "hair_bun", "bird_stage", "bird");
        }
    }
}
