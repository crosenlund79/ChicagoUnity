using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Characters.Room;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago.Characters.Designer
{
    /// <summary>The designer looks itself over: -roomtest FOLDER, as the room does. Its files go into that folder, not among the user's.</summary>
    public class DesignerChecks : RoomChecks
    {
        CharacterDesigner it;
        DesignerUi ui;

        protected override (string name, Func<IEnumerator> run)[] Steps()
        {
            it = (CharacterDesigner)room;
            ui = it.Ui;
            room.Select(0);
            return new (string, Func<IEnumerator>)[]
            {
                ("the wardrobe asked for", () => Plain(Asked)), ("who is on the stage", () => Plain(Switching)), ("one garment at a time", () => Plain(Apart)), ("layers", () => Plain(Under)),
                ("the form under the clothes", () => Plain(Form)), ("by chance", () => Plain(Chance)), ("moving", () => Plain(Moving)), ("files", () => Plain(Saving)), ("controls", Controls), ("pictures", Pictures)
            };
        }

        static List<string> Seen(ModularCharacter who, string item) => who.Worn(item)?.Parts.Where(p => p.Visible).Select(p => p.Name).ToList() ?? new List<string>();
        static string Looks(ModularCharacter who, WornItem w) => w.Item.id + w.Hidden + string.Join(";", w.Item.channels.Select(c => who.LookOf(w, c.name)).Select(l => $"{Cloth.HexOf(l.Colour)} {DesignFiles.Percent(l.Colour.a)} {DesignFiles.Percent(l.Smoothness)} {DesignFiles.Percent(l.Sheen)} {l.Pattern} {l.Texture} {l.Fabric}"));
        static string Looks(ModularCharacter who, string but = "") => string.Join("\n", who.WornItems.Where(w => w.Item.id != but).Select(w => Looks(who, w)));
        string Assets() => string.Join("\n", room.catalog.items.Cast<UnityEngine.Object>().Concat(room.catalog.outfits).Concat(room.catalog.characters).Select(JsonUtility.ToJson));

        // ------------------------------------------------------------------ what was asked for

        static readonly (string body, string kind, string[] ids)[] brief =
        {
            ("woman", "outerwear", new[] { "fur_coat", "trench_women", "wool_overcoat_women" }), ("woman", "main", new[] { "evening_gown", "cocktail_dress", "day_dress" }),
            ("woman", "upper", new[] { "blouse", "shirt_women", "camisole" }), ("woman", "foundation", new[] { "corset", "girdle", "brassiere" }),
            ("woman", "underlayers", new[] { "silk_slip", "chemise", "teddy", "combinations" }), ("woman", "lower underlayers", new[] { "briefs", "bloomers", "french_knickers" }),
            ("woman", "legwear", new[] { "stockings", "garter_belt", "socks_women" }), ("woman", "footwear", new[] { "heels", "boots_women", "slippers" }),
            ("woman", "accessories", new[] { "cloche", "beret", "gloves", "gloves_long", "pearls", "necklace", "earrings", "earrings_pearl" }),
            ("man", "outerwear", new[] { "overcoat", "trench_men" }), ("man", "main", new[] { "jacket", "waistcoat", "trousers" }), ("man", "upper", new[] { "shirt", "shirt_casual", "shirt_rolled" }),
            ("man", "underlayers", new[] { "undershirt", "vest", "long_underwear", "boxers", "union_suit", "briefs_men" }), ("man", "legwear", new[] { "socks", "sock_garters" }),
            ("man", "footwear", new[] { "oxfords", "boots", "slippers" }), ("man", "accessories", new[] { "fedora", "flat_cap", "tie", "bow_tie", "braces", "gloves" })
        };

        void Asked()
        {
            var bad = new List<string>();
            foreach (var (body, kind, ids) in brief)
            {
                var who = Person(body);
                foreach (string id in ids)
                {
                    room.Select(room.People.IndexOf(who));
                    Strip(who);
                    if (!who.Equip(id) || Seen(who, id).Count == 0) { bad.Add($"{body}, {kind}: {id}"); continue; }
                    it.SetColour(id, who.Worn(id).Item.channels[0].name, Color.blue);
                    if (who.LookOf(who.Worn(id), who.Worn(id).Item.channels[0].name).Colour != Color.blue) bad.Add($"{id} takes no colour");
                    if (!who.Unequip(id)) bad.Add($"{id} does not come off");
                }
                who.ResetAppearance();
            }
            Check("every garment of the brief is there, can be put on, coloured and taken off", bad.Count == 0, bad.Count == 0 ? $"{brief.Sum(b => b.ids.Length)}" : string.Join("; ", bad));
        }

        void Switching()
        {
            var bad = new List<string>();
            var before = new List<string>();
            for (int i = 0; i < room.People.Count; i++)
            {
                room.Select(i);
                it.Randomize(new System.Random(i));
                before.Add(Looks(room.Who));
            }
            for (int i = 0; i < room.People.Count; i++)
            {
                room.Select(i);
                if (room.People.Count(p => p.gameObject.activeSelf) != 1 || !room.Who.Visible().Any()) bad.Add($"{i}: not alone on the stage");
                if (Looks(room.Who) != before[i]) bad.Add($"{room.Who.Definition.id} changed clothes behind the scenes");
                it.ResetCharacter();
            }
            Check("Mercer, Rourke, the man, the woman and the Bird take turns and keep what they wear", room.People.Count == 5 && bad.Count == 0, string.Join("; ", bad));
        }

        static void Strip(ModularCharacter who) => who.Batch(() =>
        {
            foreach (var w in who.WornItems.ToList())
                if (CharacterDesigner.IsClothing(w.Slot)) who.Unequip(w.Item.id);
        });

        void Apart()
        {
            string assets = Assets();
            var bad = new List<string>();
            foreach (string id in new[] { "mercer", "woman" })
            {
                var who = Person(id);
                room.Select(room.People.IndexOf(who));
                var others = room.People.Where(p => p != who).Select(p => Looks(p)).ToList();
                foreach (var w in who.WornItems.ToList()) it.ResetGarment(w.Item.id);   // an outfit has colours of its own
                foreach (string item in who.WornItems.Where(w => CharacterDesigner.IsClothing(w.Slot)).Select(w => w.Item.id).ToList())
                {
                    string rest = Looks(who, item), own = Looks(who, who.Worn(item)), channel = who.Worn(item).Item.channels[0].name;
                    it.SetColour(item, channel, new Color32(12, 200, 77, 255));
                    it.SetOpacity(item, channel, .5f);
                    it.SetSmoothness(item, channel, .9f);
                    it.SetSheen(item, channel, .7f);
                    it.SetTexture(item, channel, "ribbed");
                    it.SetPattern(item, channel, "dots");
                    who.SetVisible(item, false);
                    var l = who.LookOf(who.Worn(item), channel);
                    var cloth = who.Worn(item).Parts.Select(p => p.Cloth).FirstOrDefault(c => c.Hex == "0cc84d" && c.Pattern == "dots");
                    if (cloth == null || Mathf.Abs(cloth.Alpha - .5f) > .01f || Mathf.Abs(cloth.Rough - .1f) > .01f || Mathf.Abs(cloth.Sheen - .7f) > .01f || cloth.Texture != "ribbed" || l.Pattern != "dots") bad.Add($"{item}: not as set");
                    if (Looks(who, item) != rest) bad.Add($"{item}: others of {id}'s garments changed with it");
                    if (cloth != null && who.WornItems.Any(w => w.Item.id != item && w.Parts.Any(p => p.Cloth == cloth))) bad.Add($"{item}: shares its material");
                    it.ResetGarment(item);
                    if (Looks(who, who.Worn(item)) != own) bad.Add($"{item}: not as it was after a reset");
                }
                if (!others.SequenceEqual(room.People.Where(p => p != who).Select(p => Looks(p)))) bad.Add($"somebody else changed with {id}");
                who.ResetAppearance();
            }
            Check("colour, opacity, smoothness, sheen, texture, pattern and visibility belong to one garment", bad.Count == 0, string.Join("; ", bad.Take(6)));

            bad.Clear();
            var lady = Person("woman");
            room.Select(room.People.IndexOf(lady));
            foreach (var f in Fabrics.All)
            {
                it.SetFabric("wool_dress", "cloth", f.Id);
                var l = lady.LookOf(lady.Worn("wool_dress"), "cloth");
                if (l.Fabric != f.Id || Mathf.Abs(l.Sheen - f.Sheen) + Mathf.Abs(l.Smoothness - f.Smoothness) + Mathf.Abs(l.Colour.a - f.Opacity) > .01f) bad.Add(f.Id);
            }
            Check("the nine fabrics can be put on a garment", bad.Count == 0 && Fabrics.All.Count >= 9, string.Join(", ", bad));
            lady.ResetAppearance();
            // skin and hair are one on the whole person
            it.SetColour("head", "skin", new Color32(150, 100, 70, 255));
            Check("a skin colour is the whole person's", lady.LookOf(lady.Worn("body"), "skin").Colour == lady.LookOf(lady.Worn("head"), "skin").Colour);
            lady.ResetAppearance();
            Check("the wardrobe's assets are as they were", Assets() == assets);
        }

        // ------------------------------------------------------------------ what lies over what

        void Under()
        {
            var man = Person("man");
            room.Select(room.People.IndexOf(man));
            man.ResetAppearance();
            bool Vest() => Seen(man, "union_suit").Count > 0;
            int shirt = Seen(man, "shirt").Count;
            Check("under an opaque shirt the underlayer is not drawn", !Vest());
            it.SetOpacity("shirt", "cloth", .4f);
            Check("under a jacket a thin shirt shows no more than before", Seen(man, "shirt").Count == shirt, $"{Seen(man, "shirt").Count} of {shirt} parts");
            it.SetOpacity("jacket", "cloth", .4f);
            int more = Seen(man, "shirt").Count;
            Check("through a thin jacket the shirt shows, and through it what is under that", more > shirt && Vest(), $"{shirt} parts, then {more}");
            it.SetOpacity("jacket", "cloth", 1);
            it.SetOpacity("shirt", "cloth", 1);
            Check("opaque again, they are covered again", Seen(man, "shirt").Count == shirt && !Vest());
            man.SetVisible("jacket", false);
            Check("a hidden jacket shows the shirt", Seen(man, "shirt").Count == more && Seen(man, "jacket").Count == 0);
            man.SetVisible("jacket", true);
            man.Unequip("jacket");
            Check("so does one taken off", Seen(man, "shirt").Count == more);
            string above = string.Join(",", Seen(man, "shirt"));
            man.Unequip("trousers");
            Check("above and below are apart: the trousers come off and the shirt stays", man.Wears("shirt") && Seen(man, "shirt").Count >= more && Seen(man, "union_suit").Count > 0, above);
            it.Uncover("union_suit");
            Check("a garment can be uncovered, and covered again", Vest() && man.Worn("shirt").Hidden);
            it.Uncover("");
            Check("nothing stays hidden after Show all", man.WornItems.All(w => !w.Hidden));
            man.ResetAppearance();

            // see-through cloth is drawn from the inside out
            var lady = Person("woman");
            room.Select(room.People.IndexOf(lady));
            lady.Apply("blouse_and_skirt");
            lady.Equip("corset");
            it.SetOpacity("blouse", "cloth", .4f);
            it.SetFabric("slip", "cloth", "lace");
            int Queue(string id) => lady.Worn(id).Parts.Max(p => p.Cloth.Material.renderQueue);
            Check("thin layers are drawn from the inside out", Queue("corset") < Queue("slip") && Queue("slip") < Queue("blouse"), $"{Queue("corset")}, {Queue("slip")}, {Queue("blouse")}");
            Check("thin cloth has its depth drawn first, opaque cloth has not", lady.Worn("blouse").Parts.Where(p => p.Cloth.Sheer).All(p => p.Renderer.sharedMaterials.Length == 2) && lady.Worn("corset").Parts.All(p => p.Renderer.sharedMaterials.Length == 1));
            lady.ResetAppearance();
        }

        /// <summary>The figures are dressmaker's forms: linen from the neck to the hips, whatever is done to the clothes.</summary>
        void Form()
        {
            var bad = new List<string>();
            foreach (var who in room.People)
            {
                room.Select(room.People.IndexOf(who));
                void Look(string when)
                {
                    var linen = who.Worn(Slot.Base).Parts.Where(p => p.Region is Region.Torso or Region.Seat).ToList();
                    if (linen.Count < 2) bad.Add($"{who.Definition.id}, {when}: no linen");
                    foreach (var p in linen)
                    {
                        if (p.Cloth.Sheer || p.Cloth.Hex != "cfc6b4") bad.Add($"{who.Definition.id}, {when}: {p.Name} is {p.Cloth.Hex}, {p.Cloth.Alpha}");
                        // drawn, unless something opaque lies over it
                        if (!p.Visible && !who.WornItems.Any(w => w.Slot != Slot.Base && !w.Hidden && !w.Sheer && (w.Item.covers & p.Region) != 0)) bad.Add($"{who.Definition.id}, {when}: {p.Name} is missing");
                    }
                }
                Look("dressed");
                foreach (var w in who.WornItems.ToList()) it.SetOpacity(w.Item.id, w.Item.channels[0].name, 0);
                Look("all at 0 %");
                foreach (var w in who.WornItems.ToList()) it.SetFabric(w.Item.id, w.Item.channels[0].name, "lace");
                Look("all of lace");
                foreach (var w in who.WornItems.ToList()) who.SetVisible(w.Item.id, false);
                Look("all hidden");
                who.SetColour("body", "linen", who.Definition.skin);
                who.SetOpacity("body", "linen", 0);
                who.SetOpacity("body", "skin", 0);
                Strip(who);
                Look("all off");
                if (who.Unequip("body") || who.WornItems.Any(w => CharacterDesigner.IsClothing(w.Slot))) bad.Add("the wrong things came off");
                who.ResetAppearance();
            }
            Check("under the clothes there is always the linen form, opaque", bad.Count == 0, string.Join("; ", bad.Distinct().Take(5)));
        }

        void Chance()
        {
            var bad = new List<string>();
            var seen = new HashSet<string>();
            int cloths = 0;
            foreach (var who in room.People)
            {
                room.Select(room.People.IndexOf(who));
                for (int n = 0; n < 60; n++)
                {
                    it.Randomize(new System.Random(n * 31 + 7));
                    bool Has(params Slot[] s) => s.Any(x => who.Worn(x) != null);
                    if (!Has(Slot.Underlayers) || !Has(Slot.Shoes) || !(Has(Slot.Dress) || Has(Slot.Shirt) && Has(Slot.Trousers, Slot.Skirt))) bad.Add($"{who.Definition.id} {n}: not dressed: {string.Join(", ", who.WornItems.Select(w => w.Item.id))}");
                    if (who.WornItems.Any(w => w.Hidden || w.Sheer)) bad.Add($"{who.Definition.id} {n}: see-through");
                    seen.Add(string.Join(",", who.WornItems.Select(w => w.Item.id)));
                    cloths = Mathf.Max(cloths, who.Cloths.Count);
                }
                who.ResetAppearance();
            }
            Check("an outfit by chance is a whole one", bad.Count == 0, bad.Count == 0 ? $"300 tries, {seen.Count} combinations, at most {cloths} materials at once" : string.Join("; ", bad.Take(3)));
        }

        /// <summary>The new garments with a hem, over the widest underneath, in the three motions of the preview.</summary>
        void Moving()
        {
            float worst = float.MinValue;
            string where = "";
            int tried = 0;
            foreach (var (body, item, under) in new[] { ("woman", "cocktail_dress", "bloomers"), ("woman", "skirt", "french_knickers"), ("woman", "chemise", "briefs"), ("woman", "silk_slip", "bloomers"), ("bird", "evening_gown", "french_knickers"),
                         ("woman", "fur_coat", ""), ("woman", "trench_women", ""), ("woman", "wool_overcoat_women", ""), ("rourke", "trench_men", "boxers"), ("man", "trench_men", "boxers") })
            {
                var who = Person(body);
                room.Select(room.People.IndexOf(who));
                Strip(who);
                if (under != "") who.Equip(under);
                who.Equip(item);
                var motion = who.GetComponent<FigureMotion>();
                foreach (var m in new[] { Movement.Idle, Movement.Walking, Movement.Sitting })
                    for (int i = 0; i < 12; i++)
                    {
                        motion.Snap(m, i * .13f);
                        tried++;
                        var legs = who.LegsNow();
                        foreach (var d in who.DrapesShown)
                        foreach (var (hip, knee, side) in new[] { (legs.HipL, legs.KneeL, Mathf.Sign(legs.HipL.x)), (legs.HipR, legs.KneeR, Mathf.Sign(legs.HipR.x)) })
                            for (int k = 1; k <= 10 && k / 10f * legs.Upper < d.Length - .03f; k++)
                            {
                                Vector3 p = Vector3.Lerp(hip, knee, k / 10f), n = Vector3.Cross(knee - hip, Vector3.right).normalized;
                                foreach (var way in new[] { n, -n, Vector3.right * side })
                                    if (d.Outside(p + way * legs.Thigh) is { } far && far > worst) { worst = far; where = $"{item} over {under}, {m}"; }
                            }
                    }
                motion.Snap(Movement.Idle, 0);
                who.ResetAppearance();
            }
            Check("legs stay inside the new coats, dresses and slips: idle, walking, sitting", worst < .004f, $"{tried} poses; furthest out {worst * 1000:0.0} mm: {where}");
        }

        // ------------------------------------------------------------------ files

        void Saving()
        {
            var bad = new List<string>();
            foreach (var who in room.People)
            {
                room.Select(room.People.IndexOf(who));
                it.Randomize(new System.Random(5));
                var some = who.WornItems.Where(w => CharacterDesigner.IsClothing(w.Slot)).Select(w => (w.Item.id, w.Item.channels[0].name)).ToList();
                it.SetOpacity(some[^1].id, some[^1].name, .42f);
                it.SetFabric(some[0].id, some[0].name, "chiffon");
                it.SetFabric(some[1].id, some[1].name, "velvet");
                it.SetPattern(some[2].id, some[2].name, "floral");
                it.SetSmoothness(some[2].id, some[2].name, .33f);
                who.SetVisible(some[3].id, false);
                it.SetColour("head", "hair", new Color32(200, 160, 90, 255));
                string name = "Test of " + who.Definition.Title, looks = Looks(who);
                if (!it.SaveCharacter(name, "A description, \"quoted\"", "singer, waiter", true, 2.5f)) bad.Add("not saved: " + it.Said);
                string path = Path.Combine(it.Files.Characters, it.Notes.Id + ".json");
                it.SaveOutfit(name + " outfit", "");
                it.ResetCharacter();
                room.Select((room.Selected + 1) % 5);
                if (!it.LoadCharacter(path) || room.Who != who) bad.Add($"{who.Definition.id}: not loaded: {it.Said}");
                if (Looks(who) != looks) bad.Add($"{who.Definition.id}: other looks:\n{Looks(who)}\nthan\n{looks}");
                var n = it.Notes;
                if (n.Name != name || n.Description != "A description, \"quoted\"" || !n.Occupations.SequenceEqual(new[] { "singer", "waiter" }) || !n.MaySpawn || n.SpawnWeight != 2.5f) bad.Add("the notes were lost");
                it.ResetCharacter();
                string Clothes() => string.Join("\n", who.WornItems.Where(w => CharacterDesigner.IsClothing(w.Slot)).Select(w => Looks(who, w)));
                if (!it.LoadOutfit(Path.Combine(it.Files.Outfits, DesignFiles.Id(name + " outfit") + ".json")) || !looks.EndsWith(Clothes())) bad.Add($"{who.Definition.id}: the outfit is another");
                if (who.LookOf(who.Worn("head"), "hair").Colour != who.Definition.hairColour) bad.Add("an outfit changed the hair");
                it.ResetCharacter();
            }
            Check("five characters and five outfits saved, and loaded as they were", bad.Count == 0 && DesignFiles.List(it.Files.Characters).Count == 5 && DesignFiles.List(it.Files.Outfits).Count == 5, string.Join("; ", bad.Take(3)));

            // by hand
            var man = Person("man");
            string hand = Path.Combine(it.Files.Characters, "by-hand.json");
            File.WriteAllText(hand, @"{ ""format"": ""chicago1932.character"", ""name"": ""By hand"", ""basedOn"": ""man"",
                ""garments"": [ { ""garment"": ""shirt"", ""materials"": [ { ""channel"": ""cloth"", ""rgba"": [10, 20, 300], ""fabric"": ""no such"" } ] },
                { ""garment"": ""trousers"", ""price"": 12.5 }, { ""garment"": ""heels"" }, { ""garment"": ""jetpack"" } ] }");
            bool ok = it.LoadCharacter(hand);
            var shirt = man.Worn("shirt") != null ? man.LookOf(man.Worn("shirt"), "cloth") : default;
            Check("a short file written by hand is enough; what does not fit is left out and named", ok && room.Who == man && Cloth.HexOf(shirt.Colour) == "0a14ff" && shirt.Colour.a == 1 && man.Wears("trousers") && man.Wears("hair_slick")
                && it.Said.Contains("heels", StringComparison.OrdinalIgnoreCase) && it.Said.Contains("jetpack"), it.Said);
            Check("a price is kept for later", it.Character().Garments.Find(g => g.Garment == "trousers").Price == 12.5f);
            File.WriteAllText(hand, File.ReadAllText(hand).Replace("10, 20, 300", "200, 20, 30"));
            it.Reload();
            Check("a file changed while the designer runs is read again", Cloth.HexOf(man.LookOf(man.Worn("shirt"), "cloth").Colour) == "c8141e", it.Said);
            File.Delete(hand);
            string before = Looks(man);
            var wrong = new List<string>();
            foreach (string text in new[] { "", "null", "[1]", "{", "{}", @"{""format"":""x""}", @"{""format"":""chicago1932.character"",""basedOn"":""nobody""}", @"{""format"":""chicago1932.character"",""garments"":7}", @"{""format"":""chicago1932.outfit"",""body"":""woman""}" })
            {
                string path = Path.Combine(it.Files.Import, "broken.json");
                File.WriteAllText(path, text);
                bool character = !text.Contains("outfit");
                if ((character ? it.LoadCharacter(path) : it.LoadOutfit(path)) || !it.Trouble || Looks(man) != before) wrong.Add(text);
                File.Delete(path);
            }
            Check("a broken file is refused in words, and nobody changes", wrong.Count == 0, string.Join(" | ", wrong));

            // out and in
            string there = File.ReadAllText(Path.Combine(it.Files.Characters, "test-of-danny-mercer.json"));
            bool went = it.ExportEverything();
            string all = Path.Combine(it.Files.Export, "everything.json");
            foreach (string f in Directory.GetFiles(it.Files.Characters).Concat(Directory.GetFiles(it.Files.Outfits))) File.Delete(f);
            bool came = it.ImportFile(all);
            Check("everything exported and imported again is the same", went && came && DesignFiles.List(it.Files.Characters).Count == 5 && DesignFiles.List(it.Files.Outfits).Count == 5
                && File.ReadAllText(Path.Combine(it.Files.Characters, "test-of-danny-mercer.json")) == there, it.Said);
            var other = (SavedCharacter)DesignFiles.Read(there);
            other.Description = "another";
            string import = Path.Combine(it.Files.Import, "other.json");
            File.WriteAllText(import, DesignFiles.Json(other));
            it.ImportFile(import);
            Check("an import never replaces another of the same id", File.ReadAllText(Path.Combine(it.Files.Characters, "test-of-danny-mercer.json")) == there && File.Exists(Path.Combine(it.Files.Characters, "test-of-danny-mercer-2.json")), it.Said);
            Check("the same name is saved over itself, another name beside it", it.SaveCharacter("Twice", "", "", false, 1) && it.SaveCharacter("Twice", "again", "", false, 1) && it.SaveCharacter("twice!", "", "", false, 1)
                && File.ReadAllText(Path.Combine(it.Files.Characters, "twice.json")).Contains("again") && File.Exists(Path.Combine(it.Files.Characters, "twice-2.json")));

            // fabrics
            string fabrics = File.ReadAllText(it.Files.FabricFile);
            File.WriteAllText(it.Files.FabricFile, fabrics.TrimEnd().TrimEnd(']').TrimEnd() + @", { ""id"": ""oilcloth"", ""name"": ""Oilcloth"", ""smoothness"": 90, ""sheen"": 60, ""opacity"": 80, ""asReflection"": 1 } ]");
            it.Reload();
            bool added = Fabrics.All.Count == 10 && Fabrics.Of("oilcloth").Opacity == .8f;
            File.WriteAllText(it.Files.FabricFile, "nonsense");
            it.Reload();
            bool kept = Fabrics.All.Count == 9 && it.Trouble;
            File.WriteAllText(it.Files.FabricFile, fabrics);
            it.Reload();
            Check("fabrics are read from their file, also while the designer runs; a broken one is said", added && kept && Fabrics.All.Count == 9);
            foreach (string f in Directory.GetFiles(it.Files.Characters).Concat(Directory.GetFiles(it.Files.Outfits))) File.Delete(f);
            for (int i = 0; i < 5; i++) { room.Select(i); it.ResetCharacter(); }
        }

        // ------------------------------------------------------------------ the buttons themselves

        Button Named(string name) => ui.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name);
        Slider Sliding(string name) => ui.GetComponentsInChildren<Slider>().FirstOrDefault(b => b.name == name);
        InputField Typing(string name) => ui.GetComponentsInChildren<InputField>().FirstOrDefault(b => b.name == name);

        IEnumerator Controls()
        {
            var bad = new List<string>();
            int tried = 0;
            IEnumerator Try(string button, Func<bool> worked)
            {
                yield return null;
                ui.Bring(true);
                tried++;
                var b = Named(button);
                if (b == null || !b.interactable) { bad.Add($"{button}: not there"); yield break; }
                b.onClick.Invoke();
                yield return null;
                ui.Bring(true);
                if (!worked()) bad.Add(button);
            }
            room.Select(0);
            yield return Try("A man in the street", () => room.Selected == 2);
            yield return Try("A woman in the street", () => room.Selected == 3);
            var who = room.Who;
            string garment = "cocktail_dress";
            ClothLook Now() => who.LookOf(who.Worn(garment), "cloth");
            yield return Try("Main", () => Named("Cocktail dress") != null && Named("Suit jacket") == null);
            yield return Try("Cocktail dress", () => who.Wears("cocktail_dress") && ui.Item == "cocktail_dress" && !who.Wears("wool_dress"));
            foreach (var f in Fabrics.All) yield return Try(f.Title, () => Now().Fabric == f.Id);
            yield return Try("ribbed", () => Now().Texture == "ribbed");
            yield return Try("smooth", () => Now().Texture == "");
            yield return Try("floral", () => Now().Pattern == "floral");
            yield return Try("Colour 9e1f19", () => Cloth.HexOf(Now().Colour) == "9e1f19");
            foreach (var (name, get) in new (string, Func<float>)[] { ("Opacity", () => Now().Colour.a), ("Smoothness", () => Now().Smoothness), ("Sheen", () => Now().Sheen) })
            {
                tried++;
                Sliding(name).value = 37;
                yield return null;
                if (Mathf.Abs(get() - .37f) > .005f) bad.Add(name);
            }
            foreach (var (name, value) in new[] { ("R", "12"), ("G", "0"), ("B", "255"), ("A", "128") })
            {
                tried++;
                Typing(name).text = value;
                yield return null;
            }
            if ((Color32)Now().Colour is var typed && (typed.r, typed.g, typed.b, typed.a) != (12, 0, 255, 128)) bad.Add($"typed colour: {typed}");
            Typing("R").text = "999";
            yield return null;
            if (((Color32)Now().Colour).r != 12) bad.Add("999 was taken for a colour");
            foreach (var p in ui.GetComponentsInChildren<Picked>())
            {
                tried++;
                p.At(p.name == "Hue" ? new Vector2(.5f, .333f) : new Vector2(1, 1));
                yield return null;
                ui.Bring(true);
            }
            if (Cloth.HexOf(Now().Colour) is var green && green is not ("02ff00" or "00ff00" or "01ff00")) bad.Add("the colour picker: " + green);
            yield return Try("Shown", () => who.Worn(garment).Hidden);
            yield return Try("Hidden", () => !who.Worn(garment).Hidden);
            yield return Try("Show cocktail_dress", () => who.Worn(garment).Hidden);
            yield return Try("Reset garment", () => Cloth.HexOf(Now().Colour) == "6e1a2c" && Now().Colour.a == 1 && !who.Worn(garment).Hidden);
            yield return Try("trim", () => ui.Channel == "trim");
            yield return Try("Take off", () => !who.Wears(garment));
            yield return Try("Foundation", () => Named("Corset") != null);
            yield return Try("Corset", () => who.Wears("corset"));
            yield return Try("Ready-made", () => Named("Fur coat") != null);
            yield return Try("Fur coat", () => who.Wears("fur_coat") && !who.Wears("corset"));
            yield return Try("Walk", () => room.Movement == Movement.Walking);
            yield return Try("Sit", () => room.Movement == Movement.Sitting);
            yield return Try("Idle", () => room.Movement == Movement.Idle);
            yield return Try("Warm interior", () => room.Light == RoomLight.WarmRoom);
            yield return Try("Night", () => room.Light == RoomLight.NightStreet);
            yield return Try("Neutral", () => room.Light == RoomLight.Neutral);
            yield return Try("Upper body", () => it.At > 1.2f);
            yield return Try("Lower body", () => it.At < .6f);
            foreach (var (name, get) in new (string, Func<float>)[] { ("Turn", () => room.Turn), ("Elevation", () => room.Height), ("Distance", () => room.Zoom) })
            {
                tried++;
                Sliding(name).value = 5;
                yield return null;
                if (Mathf.Abs(get() - 5) > .01f) bad.Add(name);
            }
            yield return Try("Reset camera", () => room.Turn == 0 && it.At > .9f && room.Zoom == 3.3f);
            yield return Try("Random outfit", () => !who.Wears("fur_coat") || who.Outfit == null);
            string chance = Looks(who);
            yield return Try("Save character", () => ui.DialogOpen);
            Typing("Name").text = "Saved by a button";
            yield return Try("Save", () => !ui.DialogOpen && File.Exists(Path.Combine(it.Files.Characters, "saved-by-a-button.json")));
            yield return Try("Save outfit", () => ui.DialogOpen);
            Typing("Name").text = "Worn by a button";
            yield return Try("Save", () => !ui.DialogOpen && File.Exists(Path.Combine(it.Files.Outfits, "worn-by-a-button.json")));
            yield return Try("Reset", () => who.Outfit == who.Definition.defaultOutfit && Looks(who) != chance);
            yield return Try("Load outfit", () => ui.DialogOpen);
            yield return Try("Worn by a button", () => !ui.DialogOpen && Looks(who) == chance);
            it.ResetCharacter();
            yield return Try("Mr. Rourke", () => room.Selected == 1);
            yield return Try("Load character", () => ui.DialogOpen);
            yield return Try("Saved by a button", () => !ui.DialogOpen && room.Selected == 3 && Looks(who) == chance);
            yield return Try("Export", () => ui.DialogOpen);
            yield return Try("This character, with what is worn", () => !ui.DialogOpen && File.Exists(Path.Combine(it.Files.Export, "character-saved-by-a-button.json")));
            yield return Try("Import", () => ui.DialogOpen);
            yield return Try("Cancel", () => !ui.DialogOpen);
            yield return Try("Reload files", () => !it.Trouble);
            foreach (string f in Directory.GetFiles(it.Files.Characters).Concat(Directory.GetFiles(it.Files.Outfits))) File.Delete(f);
            it.ResetCharacter();
            Check("the buttons, sliders, fields and the colour picker do what they say", bad.Count == 0, bad.Count == 0 ? $"{tried} tried" : string.Join("; ", bad));
        }

        // ------------------------------------------------------------------ pictures

        IEnumerator Pictures()
        {
            float below = room.Below;
            room.Below = 0;
            foreach (var p in room.People) p.GetComponent<FigureMotion>().enabled = false;
            ui.enabled = false;
            void Look(string who, float turn, BodyView view, Movement m = Movement.Idle, float at = 0)
            {
                int i = room.People.IndexOf(Person(who));
                if (room.Selected != i) room.Select(i);
                it.See(view);
                room.Turn = turn;
                room.Play(m);
                room.Face();
                room.Who.GetComponent<FigureMotion>().Snap(m, at);
            }
            void Put(string who, params string[] items)
            {
                var p = Person(who);
                p.Batch(() =>
                {
                    Strip(p);
                    foreach (string i in items) p.Equip(i);
                });
            }
            room.SetLight(RoomLight.Neutral);
            var shots = new List<Action>();

            // each fabric on one dress, in the three lights
            for (int l = 0; l < 3; l++)
                foreach (var f in Fabrics.BuiltIn)
                {
                    var light = (RoomLight)l;
                    shots.Add(() =>
                    {
                        room.SetLight(light);
                        Put("woman", "slip", "stockings", "wool_dress", "heels");
                        Look("woman", 24, BodyView.Full);
                        room.Zoom = 2.5f;
                        it.SetColour("wool_dress", "cloth", UiKit.Hex("8a2c3a"));
                        it.SetFabric("wool_dress", "cloth", f.Id);
                    });
                }
            yield return Contact("fabrics", 9, 200, 300, shots);
            room.SetLight(RoomLight.Neutral);

            // the new garments, as they are worn
            shots.Clear();
            foreach (string o in new[] { "fur_coat", "trench_women", "cocktail" }) shots.Add(() => { Person("woman").Apply(o); Look("woman", 24, BodyView.Full); });
            shots.Add(() => { Put("woman", "slip", "stockings", "shirt_women", "skirt", "wool_overcoat_women", "boots_women"); Look("woman", 24, BodyView.Full); });
            shots.Add(() => { Person("man").Apply("trench_men"); Look("man", 24, BodyView.Full); });
            shots.Add(() => { Person("man").Apply("trench_men"); Look("man", 190, BodyView.Full); });
            shots.Add(() => { Put("man", "undershirt", "socks", "shirt_casual", "trousers_belted", "boots"); Look("man", 24, BodyView.Full); });
            shots.Add(() => { Person("bird").Apply("cocktail"); Look("bird", 24, BodyView.Upper); room.Zoom = 1.1f; it.At = 1.5f; });
            yield return Contact("garments", 8, 220, 360, shots);

            // what goes under them, on the linen forms, front and back
            shots.Clear();
            foreach (float turn in new[] { 20f, 200f })
            {
                foreach (string[] set in new[]
                         {
                             new[] { "brassiere", "girdle", "briefs", "stockings" }, new[] { "chemise", "corset", "stockings", "heels" }, new[] { "camisole", "french_knickers", "socks_women" }, new[] { "teddy", "stockings" },
                             new[] { "combinations", "socks_women" }, new[] { "brassiere", "bloomers", "garter_belt", "stockings" }, new[] { "silk_slip", "stockings", "heels" }
                         })
                    shots.Add(() => { Put("woman", set); Look("woman", turn, BodyView.Full); });
                foreach (string[] set in new[] { new[] { "undershirt", "boxers", "socks", "sock_garters" }, new[] { "vest", "briefs_men", "socks" }, new[] { "long_underwear", "socks" } })
                    shots.Add(() => { Put("man", set); Look("man", turn, BodyView.Full); });
            }
            yield return Contact("underlayers", 10, 180, 330, shots);

            // near by
            shots.Clear();
            foreach (var (who, set, view) in new[]
                     {
                         ("woman", new[] { "camisole", "french_knickers", "garter_belt", "stockings" }, BodyView.Upper), ("woman", new[] { "chemise", "corset", "stockings" }, BodyView.Upper), ("woman", new[] { "combinations", "girdle", "brassiere" }, BodyView.Upper),
                         ("man", new[] { "vest", "boxers", "socks", "sock_garters" }, BodyView.Upper), ("man", new[] { "long_underwear", "socks" }, BodyView.Lower), ("man", new[] { "undershirt", "shirt", "trousers", "trench_men" }, BodyView.Upper),
                         ("woman", new[] { "slip", "shirt_women", "skirt", "trench_women" }, BodyView.Upper), ("woman", new[] { "slip", "wool_dress", "fur_coat" }, BodyView.Upper)
                     })
                shots.Add(() => { Put(who, set); Look(who, 28, view); room.Zoom = 1.6f; if (view == BodyView.Upper) it.At = 1.2f; });
            shots.Add(() => { Put("woman", "slip", "stockings", "wool_dress"); Look("woman", 28, BodyView.Upper); room.Zoom = 1.6f; it.At = 1.2f; it.SetFabric("wool_dress", "cloth", "lace"); });
            shots.Add(() => { Put("woman", "slip", "stockings", "wool_dress"); Look("woman", 28, BodyView.Upper); room.Zoom = 1.6f; it.At = 1.2f; it.SetFabric("wool_dress", "cloth", "chiffon"); });
            yield return Contact("close", 5, 400, 480, shots);

            // thin cloth over cloth, and what moves
            shots.Clear();
            foreach (float a in new[] { 1f, .7f, .35f, 0f })
                shots.Add(() =>
                {
                    Person("woman").Apply("blouse_and_skirt");
                    Look("woman", 20, BodyView.Full);
                    it.SetOpacity("blouse", "cloth", a);
                    it.SetOpacity("skirt", "cloth", a);
                });
            shots.Add(() => { Person("woman").Apply("evening_dress"); Look("woman", 20, BodyView.Full); it.SetFabric("evening_gown", "cloth", "lace"); });
            shots.Add(() => { Person("man").Apply("business_suit"); Look("man", 20, BodyView.Full); foreach (string i in new[] { "jacket", "trousers", "shirt" }) it.SetFabric(i, "cloth", "chiffon"); });
            foreach (var m in new[] { Movement.Walking, Movement.Sitting })
            {
                shots.Add(() => { Person("woman").Apply("trench_women"); Look("woman", 50, BodyView.Full, m, .4f); });
                shots.Add(() => { Person("bird").Apply("cocktail"); Look("bird", 50, BodyView.Full, m, .4f); });
                shots.Add(() => { Person("rourke").Apply("trench_men"); Look("rourke", 50, BodyView.Full, m, .4f); });
            }
            yield return Contact("thin_and_moving", 12, 180, 330, shots);

            shots.Clear();
            foreach (string who in new[] { "mercer", "rourke", "man", "woman", "bird" })
                for (int n = 0; n < 2; n++)
                {
                    int seed = n;
                    shots.Add(() => { Look(who, 22, BodyView.Full); it.Randomize(new System.Random(seed * 17 + 3)); Look(who, 22, BodyView.Full); });
                }
            yield return Contact("by_chance", 10, 180, 330, shots);
            foreach (var p in room.People) p.ResetAppearance();

            // two to ship as examples
            room.Select(0);
            room.Who.Apply("trench_men");
            it.SaveCharacter("Mercer in a trench coat", "An example: copy it, change it, press Reload files", "", false, 1);
            room.Select(4);
            room.Who.Apply("cocktail");
            it.SetFabric("cocktail_dress", "cloth", "velvet");
            it.SetColour("cocktail_dress", "cloth", UiKit.Hex("1f3a5c"));
            it.SaveOutfit("Blue velvet", "An example outfit");
            it.ResetCharacter();
            room.Select(0);
            it.ResetCharacter();

            foreach (var p in room.People) p.GetComponent<FigureMotion>().enabled = true;
            ui.enabled = true;
            room.Below = below;
            if (!Application.isBatchMode)
            {
                it.ResetCamera();
                room.Turn = 18;
                room.Face();
                it.SetOpacity("overcoat_belted", "cloth", .5f);
                for (int i = 0; i < 20; i++) yield return null;
                yield return new WaitForEndOfFrame();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, "window.png"), t.EncodeToPNG());
                Destroy(t);
                it.ResetCharacter();
            }
            yield return Screens(() => ui.Bring(true),
                ("designer", () => { room.Select(0); it.ResetCamera(); room.Turn = 18; ui.Open(1); ui.Pick("overcoat_belted"); }),
                ("designer_dress", () => { room.Select(4); room.SetLight(RoomLight.WarmRoom); room.Who.Apply("cocktail"); it.See(BodyView.Upper); room.Turn = -20; ui.Open(2); ui.Pick("cocktail_dress"); it.SetFabric("cocktail_dress", "cloth", "satin"); }),
                ("designer_save", () => { room.Select(1); room.SetLight(RoomLight.NightStreet); it.See(BodyView.Full); ui.Open(0); ui.Pick("jacket_long"); Named("Save character").onClick.Invoke(); }),
                ("designer_load", () => { room.SetLight(RoomLight.Neutral); ui.Open(5); ui.Pick("union_suit"); Named("Load character").onClick.Invoke(); }));
            ui.Close();
        }
    }
}
