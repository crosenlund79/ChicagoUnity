using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Chicago.Characters.EditorTools
{
    /// <summary>Keeps the catalogue's lists complete: whatever is saved or deleted under Data is in them, or out, at once. Says what is wrong with an asset.</summary>
    public class CatalogKeeper : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] from)
        {
            bool Ours(string p) => p.StartsWith(WardrobeSeed.Root + "/") && p.EndsWith(".asset") && p != WardrobeSeed.CatalogPath;
            if (Application.isBatchMode || !imported.Concat(deleted).Concat(moved).Concat(from).Any(Ours)) return;
            EditorApplication.delayCall -= Rebuild;
            EditorApplication.delayCall += Rebuild;
        }

        static List<T> All<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { WardrobeSeed.Root }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null).ToList();

        [MenuItem("Chicago/Characters/Rebuild the catalogue")]
        public static void Rebuild()
        {
            var c = AssetDatabase.LoadAssetAtPath<WardrobeCatalog>(WardrobeSeed.CatalogPath);
            if (c == null) AssetDatabase.CreateAsset(c = ScriptableObject.CreateInstance<WardrobeCatalog>(), WardrobeSeed.CatalogPath);
            var items = All<ClothingItem>().OrderBy(i => i.slot).ToList();   // stable: by slot, then by name
            var outfits = All<OutfitPreset>();
            var people = All<CharacterDefinition>();
            Shader S(string n) => Shader.Find(n);
            Shader a = S("Chicago/Character"), b = S("Hidden/Chicago/CharacterData"), d = S("Chicago/CharacterShadow");
            if (!c.items.SequenceEqual(items) || !c.outfits.SequenceEqual(outfits) || !c.characters.SequenceEqual(people) || c.characterShader != a || c.dataShader != b || c.shadowShader != d)
            {
                c.items = items;
                c.outfits = outfits;
                c.characters = people;
                c.characterShader = a;
                c.dataShader = b;
                c.shadowShader = d;
                EditorUtility.SetDirty(c);
                AssetDatabase.SaveAssets();
            }
            foreach (var problem in Problems(c)) Debug.LogWarning("[Characters] " + problem);
        }

        /// <summary>What would go wrong later: ids missing or used twice, outfits with holes, channels that do not exist.</summary>
        public static List<string> Problems(WardrobeCatalog c)
        {
            var all = new List<string>();
            void Ids(string kind, IEnumerable<(string id, string name)> of)
            {
                foreach (var g in of.GroupBy(i => i.id ?? ""))
                    if (g.Key == "") all.AddRange(g.Select(i => $"{kind} {i.name} has no id"));
                    else if (g.Count() > 1) all.Add($"{kind} id \"{g.Key}\" is used by {string.Join(" and ", g.Select(i => i.name))}");
            }
            Ids("item", c.items.Select(i => (i.id, i.name)));
            Ids("outfit", c.outfits.Select(i => (i.id, i.name)));
            Ids("character", c.characters.Select(i => (i.id, i.name)));
            if (c.characterShader == null || c.dataShader == null || c.shadowShader == null) all.Add("the catalogue lacks one of its shaders");
            foreach (var i in c.items)
            {
                if (i.cut == Cut.None && i.parts.Count == 0 && i.prefabs.Count == 0) all.Add($"item {i.name} is made of nothing: no cut, no parts, no models");
                foreach (var p in i.parts)
                    if (i.Channel(p.channel) == null) all.Add($"item {i.name}: the part {p.name} wants the channel \"{p.channel}\", which it has not");
                foreach (var p in i.prefabs)
                    if (p.prefab == null) all.Add($"item {i.name}: a model is missing");
                    else if (!string.IsNullOrEmpty(p.channel) && i.Channel(p.channel) == null) all.Add($"item {i.name}: the model {p.prefab.name} wants the channel \"{p.channel}\", which it has not");
            }
            foreach (var o in c.outfits)
            foreach (var e in o.items)
            {
                if (e.item == null) { all.Add($"outfit {o.name}: an item is missing"); continue; }
                if ((e.item.fits & o.fits) != o.fits) all.Add($"outfit {o.name}: {e.item.name} does not fit everybody the outfit fits");
                foreach (var v in e.overrides)
                    if (e.item.Channel(v.channel) == null) all.Add($"outfit {o.name}: {e.item.name} has no channel \"{v.channel}\"");
            }
            foreach (var p in c.characters)
                if (p.baseBody == null || p.head == null || p.defaultOutfit == null) all.Add($"character {p.name} lacks a body, a head or an outfit");
            return all;
        }
    }
}
