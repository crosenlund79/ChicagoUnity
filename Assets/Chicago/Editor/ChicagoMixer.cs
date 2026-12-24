using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Chicago.EditorTools
{
    /// <summary>
    /// U014: makes Resources/Audio/City.mixer, one group for each volume in the options, and a Reverb group that gets a share of
    /// everything that happens in the world and runs it through Steam Audio's reverb (the room or street round the ear, as
    /// traced). Unity has no public way to make a mixer, hence the reflection; it is run once, and again when the groups change:
    /// -executeMethod Chicago.EditorTools.ChicagoMixer.Make
    /// </summary>
    public static class ChicagoMixer
    {
        public const string Path = "Assets/Chicago/Resources/Audio/City.mixer";
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        /// <summary>The groups (the names of Bus), and how much of each goes to the reverb in dB (-80: none).</summary>
        static readonly (string name, float send)[] Groups =
        {
            ("Effects", -9f), ("Street", -80f), ("Music", -80f), ("Voice", -80f), ("Vehicles", -13f), ("Weather", -80f), ("Interface", -80f)
        };

        static Type T(string name) => typeof(Editor).Assembly.GetType("UnityEditor.Audio." + name) ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Audio." + name)).First(t => t != null);

        static object Call(object on, string method, params object[] args)
        {
            var m = on.GetType().GetMethods(Any).Where(x => x.Name == method && x.GetParameters().Length == args.Length).FirstOrDefault(x => x.GetParameters().Select((p, i) => args[i] == null || p.ParameterType.IsInstanceOfType(args[i])).All(ok => ok));
            if (m == null) throw new MissingMethodException(on.GetType().Name, method + "(" + string.Join(", ", args.Select(a => a?.GetType().Name)) + ")");
            return m.Invoke(on, args);
        }

        static object Get(object on, string name) => on.GetType().GetProperty(name, Any)?.GetValue(on) ?? on.GetType().GetField(name, Any)?.GetValue(on);

        [MenuItem("Chicago/Make the audio mixer")]
        public static void Make()
        {
            AssetDatabase.DeleteAsset(Path);
            Type controller = T("AudioMixerController"), effect = T("AudioMixerEffectController");
            var mixer = (AudioMixer)controller.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { Path });
            object master = Get(mixer, "masterGroup"), snapshot = Get(mixer, "TargetSnapshot");

            object Group(string name)
            {
                var g = Call(mixer, "CreateNewGroup", name, false);
                Call(mixer, "AddChildToParent", g, master);
                return g;
            }

            object Effect(object group, string kind, int at)
            {
                var e = Activator.CreateInstance(effect, kind);
                Call(e, "PreallocateGUIDs");
                AssetDatabase.AddObjectToAsset((UnityEngine.Object)e, mixer);
                ((UnityEngine.Object)e).hideFlags = HideFlags.HideInHierarchy;
                Call(group, "InsertEffect", e, at);
                return e;
            }

            var reverb = Group("Reverb");
            var receive = Effect(reverb, "Receive", 0);
            Effect(reverb, "Steam Audio Reverb", 1);
            // how much of it is heard is the place's (Acoustics.Echo), set by the game under this name
            var volume = Call(reverb, "GetGUIDForVolume");
            Call(mixer, "AddExposedParameter", Activator.CreateInstance(T("AudioGroupParameterPath"), reverb, volume));
            var shown = mixer.GetType().GetProperty("exposedParameters", Any);
            var list = (Array)shown.GetValue(mixer);
            for (int i = 0; i < list.Length; i++) { var x = list.GetValue(i); x.GetType().GetField("name", Any).SetValue(x, "Echo"); list.SetValue(x, i); }
            shown.SetValue(mixer, list);
            foreach (var (name, send) in Groups)
            {
                var g = Group(name);
                if (name is "Effects" or "Vehicles") Call(g, "SetValueForVolume", mixer, snapshot, Sounds.Headroom);
                if (send <= -80f) continue;
                var e = Effect(g, "Send", 1);
                effect.GetProperty("sendTarget", Any).SetValue(e, receive);
                Call(e, "SetValueForMixLevel", mixer, snapshot, send);
            }
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            var made = AssetDatabase.LoadAssetAtPath<AudioMixer>(Path);
            Debug.Log("Chicago mixer: " + string.Join(", ", made.FindMatchingGroups("").Select(g => g.name)));
        }
    }
}
