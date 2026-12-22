using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Chicago.EditorTools
{
    /// <summary>Puts the project settings and the one scene in the state the game needs. Safe to run again.</summary>
    public static class ChicagoSetup
    {
        public const string Scene = "Assets/Chicago/Scenes/Riverside.unity";
        /// <summary>U012: the Character Studio, opened from the title over the game.</summary>
        public const string Studio = "Assets/Chicago/Characters/Scenes/CharacterDesigner.unity";
        static readonly string[] Shaders = { "Chicago/World", "Chicago/Sprite", "Chicago/Fog", "Hidden/Chicago/Light", "Hidden/Chicago/Noir" };

        [MenuItem("Chicago/Set up project")]
        public static void Run()
        {
            PlayerSettings.colorSpace = ColorSpace.Gamma;   // the original blends and lights in sRGB
            PlayerSettings.productName = "Chicago 1932";
            PlayerSettings.companyName = "Chicago 1932";
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            Layers();
            IncludeShaders();
            Pipeline();
            MakeScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Chicago: project is set up.");
        }

        static void Layers()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(PhysicsLayers.World).stringValue = "World";
            layers.GetArrayElementAtIndex(PhysicsLayers.Cars).stringValue = "Cars";
            layers.GetArrayElementAtIndex(PhysicsLayers.People).stringValue = "People";
            tags.ApplyModifiedPropertiesWithoutUndo();
            var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            Time.fixedDeltaTime = 1f / 60f;
            time.Update();
        }

        static void IncludeShaders()
        {
            var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list = graphics.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in Shaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) throw new System.Exception("Missing shader " + name);
                bool there = Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == shader);
                if (there) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            graphics.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Pipeline()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            urp.supportsHDR = false;
            urp.msaaSampleCount = 1;
            EditorUtility.SetDirty(urp);
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/Renderer2D.asset");
            if (renderer.rendererFeatures.Any(f => f is NoirFeature)) return;
            var feature = ScriptableObject.CreateInstance<NoirFeature>();
            feature.name = "Noir";
            feature.shader = Shader.Find("Hidden/Chicago/Noir");
            AssetDatabase.AddObjectToAsset(feature, renderer);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
            var so = new SerializedObject(renderer);
            var features = so.FindProperty("m_RendererFeatures");
            features.InsertArrayElementAtIndex(features.arraySize);
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            var map = so.FindProperty("m_RendererFeatureMap");
            map.InsertArrayElementAtIndex(map.arraySize);
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        static void MakeScene()
        {
            if (!System.IO.File.Exists(Scene))
            {
                System.IO.Directory.CreateDirectory("Assets/Chicago/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.02f, .02f, .03f);
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 50f;
                camera.transform.position = new Vector3(0, 0, -10);
                var extra = camera.GetUniversalAdditionalCameraData();
                extra.renderPostProcessing = false;
                new GameObject("Game").AddComponent<Game>();
                EditorSceneManager.SaveScene(scene, Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true), new EditorBuildSettingsScene(Studio, true) };
        }
    }
}
