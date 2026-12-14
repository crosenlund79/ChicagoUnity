using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Chicago
{
    public enum Bus { Effects, Street, Music, Voice }

    /// <summary>
    /// Every sound by logical name ("weapons/pistol_shot"). A recording in custom/audio beside the game with the
    /// same name replaces the shipped one; a missing sound is silence. Sounds in the world come from where they
    /// happen and are dulled when a wall stands between.
    /// </summary>
    public class Sounds
    {
        class Voice3D { public AudioSource Source; public AudioLowPassFilter Filter; }

        const int Pool = 24;
        static readonly Dictionary<string, AudioType> Kinds = new() { [".wav"] = AudioType.WAV, [".ogg"] = AudioType.OGGVORBIS, [".mp3"] = AudioType.MPEG };

        public readonly float[] Volumes = { 1f, 1f, 1f, 1f };
        /// <summary>Is there a wall between this place and the ear?</summary>
        public Func<Vector2, bool> Walled = _ => false;
        readonly Dictionary<string, AudioClip> clips = new();
        readonly Transform root, ear;
        readonly List<Voice3D> pool = new();
        readonly AudioSource flat, speech;
        int next;

        public Sounds(Transform parent, MonoBehaviour host)
        {
            root = new GameObject("Sounds").transform;
            root.SetParent(parent, false);
            ear = new GameObject("Ear").transform;
            ear.SetParent(parent, false);
            ear.gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < Pool; i++)
            {
                var s = Placed("Sound " + i);
                pool.Add(new Voice3D { Source = s, Filter = Filter(s) });
            }
            flat = Flat("Flat");
            speech = Flat("Speech");
            speech.ignoreListenerPause = true;
            host.StartCoroutine(LoadCustom());
            host.StartCoroutine(Warm());
        }

        public static float Gain(float db) => db <= -60f ? 0 : Mathf.Pow(10f, db / 20f);
        public void Listen(Vector2 p) => ear.position = Map.ToUnity(p, 0);
        public Vector2 Ear => Map.FromUnity(ear.position);

        public AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            return clips[name] = Resources.Load<AudioClip>("Audio/" + name);
        }

        static readonly string[] Short =
        {
            "cues/light_switch", "fight/punch_landed", "fx/el_train", "house/footsteps", "places/bottles", "places/crate_down", "places/door", "places/register", "places/shop_bell",
            "vehicles/door", "vehicles/engine_load", "vehicles/engine_loop", "vehicles/impact_car", "vehicles/impact_wall", "vehicles/tire_squeal", "weather/thunder_near", "weather/thunder_far",
            "ambience/horn", "ambience/foghorn", "ambience/clatter", "ambience/alley", "ambience/river", "ambience/downpour", "ambience/gaming_room", "music/paradise_band", "music/copper_owl_jazz",
            "zone/commercial_shutter", "zone/commercial_cart", "zone/industrial_clank", "zone/industrial_steam", "zone/industrial_whistle", "zone/waterfront_horn", "zone/waterfront_splash",
            "zone/nightlife_laugh", "zone/nightlife_taxi", "zone/railway_whistle", "zone/railway_couplings"
        };

        /// <summary>The sounds of the street, read ahead while the front page is up.</summary>
        IEnumerator Warm()
        {
            var names = new List<string>(Short);
            foreach (var z in new[] { "residential", "commercial", "industrial", "waterfront", "nightlife" }) { names.Add($"ambience/zone_{z}_night"); if (z != "nightlife") names.Add($"ambience/zone_{z}_day"); }
            foreach (var z in new[] { "dog_barking", "windows_slam", "radio_playing" }) for (int i = 1; i <= 4; i++) names.Add($"zone/{z}_{i}");
            names.AddRange(new[] { "ambience/zone_railway", "ambience/zone_room_business", "ambience/zone_apartment" });
            foreach (var n in names)
            {
                if (clips.ContainsKey(n)) continue;
                var request = Resources.LoadAsync<AudioClip>("Audio/" + n);
                yield return request;
                var clip = request.asset as AudioClip;
                if (clip == null) continue;
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                if (!clips.ContainsKey(n)) clips[n] = clip;
            }
        }

        /// <summary>The user's own recordings, read once at the start.</summary>
        IEnumerator LoadCustom()
        {
            string folder = Path.Combine(Art.CustomFolder, "audio");
            if (!Directory.Exists(folder)) yield break;
            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                if (!Kinds.TryGetValue(Path.GetExtension(file).ToLowerInvariant(), out var kind)) continue;
                string name = Path.ChangeExtension(Path.GetRelativePath(folder, file), null).Replace('\\', '/');
                using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri, kind);
                yield return request.SendWebRequest();
                AudioClip clip = null;
                try { if (request.result == UnityWebRequest.Result.Success) clip = DownloadHandlerAudioClip.GetContent(request); }
                catch (Exception e) { Debug.LogWarning($"Cannot play {file}: {e.Message}"); }
                if (clip != null) clips[name] = clip;
                else Debug.LogWarning("Cannot play " + file + "; the shipped sound stays.");
            }
        }

        // ------------------------------------------------------------------ sources

        AudioSource New(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0;
            return s;
        }

        public AudioSource Flat(string name) => New(name);

        public AudioSource Placed(string name)
        {
            var s = New(name);
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = .5f;
            s.spread = 70f;
            return s;
        }

        public static AudioLowPassFilter Filter(AudioSource s)
        {
            var f = s.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            return f;
        }

        /// <summary>A bed that runs on; its clip follows the user's own recording once that is loaded.</summary>
        public void Keep(AudioSource s, string name, float db, Bus bus)
        {
            float gain = Gain(db) * Volumes[(int)bus];
            var clip = gain > 0 || s.isPlaying ? Clip(name) : s.clip;
            if (s.clip != clip) { s.Stop(); s.clip = clip; }
            s.volume = gain;
            if (gain <= 0) { if (s.isPlaying) s.Pause(); return; }
            if (s.isPlaying || clip == null) return;
            s.loop = true;
            s.Play();
        }

        // ------------------------------------------------------------------ one at a time

        public void Play(string name, float db = 0, float pitch = 1f, Bus bus = Bus.Effects)
        {
            var clip = Clip(name);
            if (clip == null) return;
            flat.pitch = pitch;
            flat.PlayOneShot(clip, Gain(db) * Volumes[(int)bus]);
        }

        public void PlayAt(string name, Vector2 pos, float db = 0, float pitch = 1f, float reach = 1400f, Bus bus = Bus.Effects)
        {
            var clip = Clip(name);
            if (clip == null || (pos - Ear).magnitude > reach) return;
            var v = pool[next];
            for (int i = 0; i < Pool; i++)
            {
                var candidate = pool[(next + i) % Pool];
                if (candidate.Source.isPlaying) continue;
                v = candidate;
                break;
            }
            next = (pool.IndexOf(v) + 1) % Pool;
            bool walled = Walled(pos);
            v.Source.transform.position = Map.ToUnity(pos, 0);
            v.Source.clip = clip;
            v.Source.pitch = pitch;
            v.Source.maxDistance = reach * Map.Unit;
            v.Source.volume = Gain(walled ? db - 7f : db) * Volumes[(int)bus];
            v.Filter.cutoffFrequency = walled ? 650f : 22000f;
            v.Source.Play();
        }

        // ------------------------------------------------------------------ speech

        public bool Talking => speech.isPlaying;
        public float SpeechTime => speech.time;

        /// <summary>Says a recording; returns its length, or 0 when there is none.</summary>
        public float Say(string name)
        {
            speech.Stop();
            var clip = string.IsNullOrEmpty(name) ? null : Clip(name);
            if (clip == null) return 0;
            speech.clip = clip;
            speech.volume = Volumes[(int)Bus.Voice];
            speech.Play();
            return clip.length;
        }

        public void Hush() => speech.Stop();
    }
}
