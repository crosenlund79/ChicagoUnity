using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>
    /// U013: the quests' other half, at the desk: the validator, and Docs/QUEST_CATALOGUE.md with its diagrams, written from the
    /// data every time the data is imported. A build with a fault in its quests isn't made.
    /// </summary>
    public class QuestTools : AssetPostprocessor, IPreprocessBuildWithReport
    {
        const string Catalogue = "Docs/QUEST_CATALOGUE.md";
        static readonly string[] Sources = { "Assets/Chicago/Resources/Data/quests.txt", "Assets/Chicago/Resources/Data/affairs.txt" };

        public int callbackOrder => 0;

        /// <summary>Reads the data anew (City.Load reads the quests too) and looks it through.</summary>
        static (QuestCheck check, Dictionary<string, string> places) Read()
        {
            if (!Art.Ready) Art.Load();   // the rooms are laid out by the size of their furniture
            var places = new Dictionary<string, string>();
            foreach (var d in City.Load().Districts) foreach (var i in d.interiors) if (!string.IsNullOrEmpty(i.id)) places[i.id] = i.name;
            return (QuestCheck.Run(places), places);
        }

        [MenuItem("Chicago/Quests/Check the quests")]
        public static void Check()
        {
            var (c, _) = Read();
            foreach (var f in c.Faults) { if (f.Error) Debug.LogError("[quests] " + f); else Debug.LogWarning("[quests] " + f); }
            Debug.Log($"[quests] {Quests.Script.All.Count} quests, {c.Errors.Count()} errors, {c.Faults.Count - c.Errors.Count()} warnings.");
        }

        /// <summary>Also for the command line: -executeMethod Chicago.EditorTools.QuestTools.Write.</summary>
        [MenuItem("Chicago/Quests/Write the catalogue")]
        public static void Write()
        {
            var (c, places) = Read();
            string text = new QuestBook(places).Catalogue(c);
            if (!File.Exists(Catalogue) || File.ReadAllText(Catalogue).Replace("\r\n", "\n") != text) { File.WriteAllText(Catalogue, text); Debug.Log($"[quests] {Catalogue} written."); }
            foreach (var f in c.Errors) Debug.LogError("[quests] " + f);
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] from)
        {
            if (!imported.Any(Sources.Contains)) return;
            if (Application.isBatchMode) return;   // the build and the command line write it themselves
            EditorApplication.delayCall += () => { try { Write(); } catch (Exception e) { Debug.LogException(e); } };
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            QuestCheck c;
            // Unity logs any other exception from here and builds all the same
            try { Write(); (c, _) = Read(); } catch (Exception e) { throw new BuildFailedException("The quests could not be checked: " + e); }
            if (c.Errors.Any()) throw new BuildFailedException("The quests have faults: " + string.Join(" | ", c.Errors.Take(5)));
        }
    }
}
