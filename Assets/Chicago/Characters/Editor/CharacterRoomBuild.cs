using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Chicago.Characters.Designer;
using Chicago.Characters.Room;

namespace Chicago.Characters.EditorTools
{
    /// <summary>
    /// The testing room's scene and its own Windows build. Neither is in the game's build settings: the campaign's build does
    /// not change. Batch: -executeMethod Chicago.Characters.EditorTools.CharacterRoomBuild.Prepare, then .Windows with
    /// -roomOut FOLDER (default Builds/ModularCharacters).
    /// </summary>
    public static class CharacterRoomBuild
    {
        public const string Scene = "Assets/Chicago/Characters/Scenes/CharacterRoom.unity", DesignerScene = "Assets/Chicago/Characters/Scenes/CharacterDesigner.unity";
        const string Product = "Chicago 1932 - Modular Characters MC001", Exe = "Chicago1932-ModularCharacters.exe",
            DesignerProduct = "Chicago 1932 - Character Designer MC001", DesignerExe = "Chicago1932-CharacterDesigner.exe";

        /// <summary>Whatever of the wardrobe and the scene is missing, made; the assets checked.</summary>
        [MenuItem("Chicago/Characters/Prepare the testing room")]
        public static void Prepare()
        {
            WardrobeSeed.Run();
            MakeScene<CharacterRoom>(Scene, "Character room");
            MakeScene<CharacterDesigner>(DesignerScene, "Character designer");
            var catalog = AssetDatabase.LoadAssetAtPath<WardrobeCatalog>(WardrobeSeed.CatalogPath);
            var problems = CatalogKeeper.Problems(catalog);
            Debug.Log($"[Characters] prepared: {catalog.items.Count} items, {catalog.outfits.Count} outfits, {catalog.characters.Count} characters; {problems.Count} problems");
            if (problems.Count > 0 && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>The same with MC001's values put back into the assets it made.</summary>
        public static void PrepareAgain()
        {
            WardrobeSeed.Run(true);
            Prepare();
        }

        /// <summary>Batch: the first values put back, then the build, in one start of the Editor.</summary>
        public static void PrepareAgainAndBuild()
        {
            PrepareAgain();
            Windows();
        }

        public static void PrepareAgainAndBuildDesigner()
        {
            PrepareAgain();
            DesignerWindows();
        }

        [MenuItem("Chicago/Characters/Open the testing room")]
        static void Open() => Open(Scene);

        [MenuItem("Chicago/Characters/Open the costume designer")]
        static void OpenDesigner() => Open(DesignerScene);

        static void Open(string path)
        {
            if (!File.Exists(path)) Prepare();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }

        static void MakeScene<T>(string path, string name) where T : CharacterRoom
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var eye = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            eye.fieldOfView = 38;
            eye.nearClipPlane = .05f;
            eye.farClipPlane = 40;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            eye.gameObject.AddComponent<AudioListener>();
            var room = new GameObject(name).AddComponent<T>();
            room.catalog = AssetDatabase.LoadAssetAtPath<WardrobeCatalog>(WardrobeSeed.CatalogPath);
            room.eye = eye;
            EditorSceneManager.SaveScene(scene, path);
        }

        [MenuItem("Chicago/Characters/Build the testing room for Windows")]
        public static void Windows() => Build(Scene, Product, Exe, "Builds/ModularCharacters");

        [MenuItem("Chicago/Characters/Build the costume designer for Windows")]
        public static void DesignerWindows() => Build(DesignerScene, DesignerProduct, DesignerExe, "Builds/CharacterDesigner");

        static void Build(string path, string called, string exe, string into)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-roomOut");
            string folder = i >= 0 && i + 1 < args.Length ? args[i + 1] : into;
            string product = PlayerSettings.productName;
            var mode = PlayerSettings.fullScreenMode;
            BuildSummary s;
            try
            {
                // a name of its own: its settings and log do not land among the game's
                PlayerSettings.productName = called;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { path }, locationPathName = folder + "/" + exe, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
                }).summary;
            }
            finally
            {
                PlayerSettings.productName = product;
                PlayerSettings.fullScreenMode = mode;
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[Characters] build: {s.result}, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors -> {folder}");
            if (s.result == BuildResult.Succeeded) return;
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw new Exception("The build failed; see the console.");
        }
    }
}
