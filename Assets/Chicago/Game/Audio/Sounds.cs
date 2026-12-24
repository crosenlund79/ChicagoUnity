using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Networking;

namespace Chicago
{
    /// <summary>What a sound belongs to: a volume in the options and a group of the mixer (Resources/Audio/City.mixer) each.</summary>
    public enum Bus { Effects, Street, Music, Voice, Vehicles, Weather, Interface }

    /// <summary>
    /// Every sound by logical name ("weapons/pistol_shot"). A recording in custom/audio beside the game with the
    /// same name replaces the shipped one; a missing sound is silence.
    ///
    /// U014: most sounds are several recordings (name, name_2, name_3 ...; Data/sounds.txt says how many), and no two in a row are
    /// the same. What happens in the world is placed in Acoustics' world and goes through Steam Audio: where it is, how far, what
    /// stands between, and the reverb of the place. The voices are shared; when they run out the faintest gives way.
    /// </summary>
    public class Sounds
    {
        class Voice3D
        {
            public float Known = float.MaxValue;   // since when Steam Audio knows it
            public AudioSource Source;
            public SteamAudio.SteamAudioSource Steam;
            public string Name = "";
            public float Weight, Began;
            public Vector2 Was;
            public Func<Vector2> Follow;
            public Vector2 Breathed;   // where it last breathed
        }

        const int Pool = 40, OfOne = 5;
        const float HeadUp = 1.7f, StreetEar = 4.2f;
        static readonly Dictionary<string, AudioType> Kinds = new() { [".wav"] = AudioType.WAV, [".ogg"] = AudioType.OGGVORBIS, [".mp3"] = AudioType.MPEG };
        /// <summary>Recordings somebody made for a sound that U014 took apart: they now stand for what came of it.</summary>
        static readonly Dictionary<string, string[]> Heirs = new()
        {
            ["vehicles/impact_car"] = new[] { "vehicles/hit_car" }, ["vehicles/impact_wall"] = new[] { "vehicles/hit_wall" },
            ["vehicles/knock_1"] = new[] { "vehicles/bump" }, ["vehicles/knock_2"] = new[] { "vehicles/bump_2" }, ["vehicles/knock_3"] = new[] { "vehicles/bump_3" },
            ["vehicles/crash_1"] = new[] { "vehicles/crash_car", "vehicles/crash_wall" }, ["vehicles/crash_2"] = new[] { "vehicles/crash_car_2", "vehicles/crash_wall_2" }, ["vehicles/crash_3"] = new[] { "vehicles/crash_car_3", "vehicles/crash_wall_3" },
            ["vehicles/engine_loop"] = new[] { "vehicles/engine/four_idle", "vehicles/engine/six_idle", "vehicles/engine/eight_idle", "vehicles/engine/truck_idle", "vehicles/engine/four_cruise", "vehicles/engine/six_cruise", "vehicles/engine/eight_cruise", "vehicles/engine/truck_cruise" },
            ["vehicles/engine_load"] = new[] { "vehicles/engine/four_pull", "vehicles/engine/six_pull", "vehicles/engine/eight_pull", "vehicles/engine/truck_pull" }
        };

        public readonly float[] Volumes = { 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        /// <summary>Is there a wall between this place and the ear? (Only a first guess, until Steam Audio has traced it.)</summary>
        public Func<Vector2, bool> Walled = _ => false;
        /// <summary>The floor of a place, in metres over the street.</summary>
        public Func<Vector2, float> FloorAt = _ => 0;
        /// <summary>Danny is under a roof: the ear is at his head, not over the street.</summary>
        public bool Indoors;

        readonly Dictionary<string, AudioClip> clips = new();
        readonly Dictionary<string, int> counts = new();
        readonly Dictionary<string, AudioClip[]> sets = new();
        readonly Dictionary<string, int> last = new();
        readonly Dictionary<string, float> played = new();
        readonly HashSet<string> own = new();
        readonly Transform root, ear;
        readonly List<Voice3D> pool = new();
        readonly List<(float due, Action play)> later = new();
        readonly AudioSource speech, desk;
        readonly AudioSource[] flat = new AudioSource[7];
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[7];
        readonly System.Random rng = new(1932);
        readonly bool steam;
        static AnimationCurve falloff;
        Vector2 heardFrom;
        readonly AudioMixer mixer;
        float duck, told, echo;
        /// <summary>
        /// Idle voices kept ready at Danny's side. Steam Audio lets a voice glide from where it last sounded, so one that comes from far off,
        /// or has never sounded, swallows 9 to 30 dB of the attack of a shot or a blow near by (measured: -smoke folder u014onset). The
        /// ready ones therefore breathe a fifth of a second of noise nobody can hear where Danny is, and again when he has moved on.
        /// </summary>
        const int Ready = 8;
        /// <summary>For the smoke run's measurements: nothing else is let through.</summary>
        internal static string Only;

        public Sounds(Transform parent, MonoBehaviour host)
        {
            steam = Acoustics.Running;
            if (!steam) Debug.LogWarning("Steam Audio is not running: sounds are placed by Unity alone.");
            mixer = Resources.Load<AudioMixer>("Audio/City");
            if (mixer != null)
                foreach (Bus b in Enum.GetValues(typeof(Bus))) { var found = mixer.FindMatchingGroups(b.ToString()); if (found.Length > 0) groups[(int)b] = found[0]; }
            else Debug.LogWarning("No Resources/Audio/City.mixer: the sounds go out unmixed and without reverb.");
            root = new GameObject("Sounds").transform;
            root.SetParent(parent, false);
            var head = new GameObject("Ear");
            head.SetActive(false);
            ear = head.transform;
            ear.SetParent(parent, false);
            head.AddComponent<AudioListener>();
            if (steam) head.AddComponent<SteamAudio.SteamAudioListener>().applyReverb = true;
            head.AddComponent<Ear>();
            head.SetActive(true);
            foreach (var line in (Resources.Load<TextAsset>("Data/sounds")?.text ?? "").Split('\n'))
                if (line.Split(' ') is { Length: 2 } w && int.TryParse(w[1], out int n)) counts[w[0]] = n;
            for (int i = 0; i < Pool; i++) { var s = Placed("Sound " + i); pool.Add(new Voice3D { Source = s, Steam = s.GetComponent<SteamAudio.SteamAudioSource>() }); }
            for (int i = 0; i < flat.Length; i++) { flat[i] = Flat("Flat " + (Bus)i); flat[i].outputAudioMixerGroup = groups[i]; }
            desk = Flat("Interface");
            desk.ignoreListenerPause = true;
            desk.outputAudioMixerGroup = groups[(int)Bus.Interface];
            speech = Flat("Speech");
            speech.ignoreListenerPause = true;
            speech.outputAudioMixerGroup = groups[(int)Bus.Voice];
            host.StartCoroutine(LoadCustom());
            host.StartCoroutine(Warm());
        }

        /// <summary>A source goes no higher than its recording; so that a crash can be louder than a knock, these two start lower and the mixer makes it up.</summary>
        public const float Headroom = 4f;
        float Under(Bus bus) => mixer != null && bus is Bus.Effects or Bus.Vehicles ? Gain(-Headroom) : 1f;
        public static float Gain(float db) => db <= -60f ? 0 : Mathf.Pow(10f, db / 20f);
        public Vector2 Ear => heardFrom;
        /// <summary>For the smoke run: voices sounding now, and whether Steam Audio places them.</summary>
        internal int Voices { get { int n = 0; foreach (var v in pool) if (v.Name != "" && v.Source.isPlaying) n++; return n; } }
        internal bool Steam => steam;
        internal Transform Head => ear;
        /// <summary>For the smoke run: how much of the last sound of this name comes straight here (1 open, 0 hidden), and its name.</summary>
        internal float Open(string name) { Voice3D best = null; foreach (var v in pool) if (v.Name == name && v.Source.isPlaying && (best == null || v.Began > best.Began)) best = v; return best?.Steam == null ? -1f : best.Steam.occlusionValue; }

        /// <summary>
        /// Where the ear is, each frame. In the street it hangs a few metres over Danny's head, as the eye does: what goes by at his
        /// feet passes under it instead of leaping from one side to the other. In a room it is at his head, under the ceiling.
        /// </summary>
        public void Listen(Vector2 p, float echoes = 0)
        {
            if (mixer != null) mixer.SetFloat("Echo", echo = Mathf.MoveTowards(echo, echoes, Time.unscaledDeltaTime * 30f));
            heardFrom = p;
            float floor = FloorAt(p);
            ear.position = Acoustics.At(p, floor + (Indoors ? HeadUp + .5f : StreetEar));
            if (steam && (told -= Time.unscaledDeltaTime) <= 0) { told = 1f; SteamAudio.SteamAudioManager.NotifyAudioListenerChangedTo(ear); }
            float dt = Time.deltaTime;
            duck = Mathf.MoveTowards(duck, Talking ? -5f : 0, dt * 18f);
            for (int i = later.Count - 1; i >= 0; i--) { if (Time.time < later[i].due) continue; var play = later[i].play; later.RemoveAt(i); play(); }
            foreach (var v in pool)
            {
                if (v.Name == "") continue;
                if (!v.Source.isPlaying && !AudioListener.pause) { Free(v); continue; }
                if (v.Follow == null) continue;
                var at = v.Follow();
                Put(v.Source, at);
            }
            Spare();
        }

        static void Free(Voice3D v)
        {
            v.Name = "";
            v.Follow = null;
            v.Breathed = Nowhere;
        }

        static void Know(Voice3D v, bool on)
        {
            if (v.Steam.enabled == on) return;
            v.Steam.enabled = on;
            v.Known = on ? Time.unscaledTime : float.MaxValue;
        }

        static readonly Vector2 Nowhere = new(1e9f, 1e9f);
        AudioClip breath;

        AudioClip Breath()
        {
            if (breath != null) return breath;
            var noise = new float[9600];
            for (int i = 0; i < noise.Length; i++) noise[i] = ((float)rng.NextDouble() - .5f) * .01f;
            breath = AudioClip.Create("breath", noise.Length, 1, 48000, false);
            breath.SetData(noise, 0);
            return breath;
        }

        /// <summary>A few idle voices stand ready; the rest cost nothing.</summary>
        void Spare()
        {
            if (!steam) return;
            int ready = 0;
            foreach (var v in pool) if (v.Name == "" && v.Steam.enabled && ++ready > Ready) { Know(v, false); ready--; }
            foreach (var v in pool) { if (ready >= Ready) break; if (v.Name == "" && !v.Steam.enabled) { Know(v, true); v.Breathed = Nowhere; ready++; } }
            foreach (var v in pool)
            {
                if (v.Name != "" || !v.Steam.enabled || (v.Breathed - heardFrom).sqrMagnitude < 90f * 90f || v.Source.isPlaying) continue;
                v.Breathed = heardFrom;
                Put(v.Source, heardFrom + new Vector2(20f, 0), 1400f);
                v.Source.clip = Breath();
                v.Source.time = 0;
                v.Source.pitch = 1f;
                v.Source.volume = Gain(-50f);
                v.Source.outputAudioMixerGroup = groups[(int)Bus.Effects];
                v.Source.Play();
            }
        }

        // ------------------------------------------------------------------ recordings

        public AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            return clips[name] = Resources.Load<AudioClip>("Audio/" + name);
        }

        /// <summary>The recordings of one sound. The user's own ones, if there are any, stand alone.</summary>
        AudioClip[] Set(string name)
        {
            if (sets.TryGetValue(name, out var set)) return set;
            var list = new List<AudioClip>();
            int n = counts.TryGetValue(name, out int k) ? k : 1;
            bool mine = own.Contains(name);
            for (int i = 2; i <= 9 && !mine; i++) mine = own.Contains(name + "_" + i);
            for (int i = 1; i <= (mine ? 9 : n); i++)
            {
                string full = i == 1 ? name : name + "_" + i;
                if (mine && !own.Contains(full)) continue;
                if (Clip(full) is { } c && c != null) list.Add(c);
            }
            return sets[name] = list.ToArray();
        }

        /// <summary>One of them, and not the one before.</summary>
        AudioClip Any(string name)
        {
            var set = Set(name);
            if (set.Length < 2) return set.Length == 0 ? null : set[0];
            int was = last.TryGetValue(name, out int w) ? w : -1, i = was < 0 ? rng.Next(set.Length) : (was + 1 + rng.Next(set.Length - 1)) % set.Length;
            last[name] = i;
            return set[i];
        }

        public bool Has(string name) => Set(name).Length > 0;
        /// <summary>How long the one played last lasts.</summary>
        public float Length(string name) => Set(name) is { Length: > 0 } s ? s[last.TryGetValue(name, out int i) ? Mathf.Clamp(i, 0, s.Length - 1) : 0].length : 0;

        /// <summary>The sounds of the city, read ahead while the front page is up, the ones wanted first first.</summary>
        IEnumerator Warm()
        {
            var names = new List<string>();
            foreach (var c in counts) for (int i = 1; i <= c.Value; i++) names.Add(i == 1 ? c.Key : c.Key + "_" + i);
            names.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            foreach (var z in new[] { "residential", "commercial", "industrial", "waterfront", "nightlife" }) { names.Add($"ambience/zone_{z}_night"); if (z != "nightlife") names.Add($"ambience/zone_{z}_day"); }
            foreach (var z in new[] { "dog_barking", "windows_slam", "radio_playing" }) for (int i = 1; i <= 4; i++) names.Add($"zone/{z}_{i}");
            names.AddRange(new[] { "weather/thunder_near", "weather/thunder_far", "ambience/zone_railway", "ambience/zone_room_business", "ambience/zone_apartment", "ambience/alley", "ambience/river", "ambience/downpour", "ambience/gaming_room", "music/paradise_band", "music/copper_owl_jazz", "zone/nightlife_laugh" });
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
            static int Rank(string n) => n.StartsWith("ui/") ? 0 : n.StartsWith("vehicles/") ? 1 : n.StartsWith("steps/") || n.StartsWith("fight/") || n.StartsWith("weapons/") ? 2 : 3;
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
                if (clip == null) { Debug.LogWarning("Cannot play " + file + "; the shipped sound stays."); continue; }
                Own(name, clip);
                if (Heirs.TryGetValue(name, out var heirs)) foreach (var h in heirs) if (!own.Contains(h)) Own(h, clip);
            }
        }

        internal void Own(string name, AudioClip clip)
        {
            clips[name] = clip;
            own.Add(name);
            sets.Remove(name);
            if (name.Length > 2 && name[^2] == '_' && char.IsDigit(name[^1])) sets.Remove(name[..^2]);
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

        /// <summary>A source with a place in the world (Put says where, and how far it carries).</summary>
        public AudioSource Placed(string name)
        {
            var s = New(name);
            s.spatialBlend = 1f;
            s.minDistance = 1f;
            s.rolloffMode = AudioRolloffMode.Custom;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, falloff ??= Falloff());
            if (!steam) { s.spread = 60f; return s; }
            s.spatialize = true;
            s.spatializePostEffects = true;
            s.gameObject.SetActive(false);
            var a = s.gameObject.AddComponent<SteamAudio.SteamAudioSource>();
            a.distanceAttenuation = a.airAbsorption = a.occlusion = a.transmission = true;
            a.occlusionType = SteamAudio.OcclusionType.Volumetric;
            a.occlusionRadius = .9f;
            a.occlusionSamples = 12;
            a.transmissionType = SteamAudio.TransmissionType.FrequencyDependent;
            a.enabled = false;   // only while it sounds is it traced
            s.gameObject.SetActive(true);
            return s;
        }

        /// <summary>Loudness by distance: falls as sound does near by, and is gone at the end of its reach.</summary>
        static AnimationCurve Falloff()
        {
            const float K = 11f;
            var keys = new Keyframe[18];
            float end = 1f / (1f + K);
            for (int i = 0; i < keys.Length; i++)
            {
                float x = Mathf.Pow(i / (keys.Length - 1f), 2f);
                keys[i] = new Keyframe(x, (1f / (1f + K * x) - end) / (1f - end), -K / ((1f + K * x) * (1f + K * x)) / (1f - end), -K / ((1f + K * x) * (1f + K * x)) / (1f - end));
            }
            return new AnimationCurve(keys);
        }

        public void Put(AudioSource s, Vector2 p, float reach = 0, float up = 1.1f)
        {
            s.transform.position = Acoustics.At(p, FloorAt(p) + up);
            if (reach > 0) s.maxDistance = reach * Acoustics.Metre;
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
            float gain = Gain(bus == Bus.Vehicles && db > -60f ? db + duck : db) * Under(bus) * Volumes[(int)bus];
            var clip = gain > 0 || s.isPlaying ? Clip(name) : s.clip;
            if (s.clip != clip) { s.Stop(); s.clip = clip; }
            s.volume = gain;
            if (gain <= 0) { if (s.isPlaying) { s.Pause(); Trace(s, false); } return; }
            if (s.isPlaying || clip == null) return;
            s.outputAudioMixerGroup = groups[(int)bus];
            s.loop = true;
            if (bus == Bus.Vehicles && s.time <= 0 && clip.length > 3f) s.time = (float)rng.NextDouble() * clip.length * .9f;   // two of a kind never run together
            s.Play();
            Trace(s, true);
        }

        void Trace(AudioSource s, bool on)
        {
            if (!steam || !s.spatialize || !s.TryGetComponent(out SteamAudio.SteamAudioSource a) || a.enabled == on) return;
            if (on) Guess(a, Walled(Acoustics.Back(s.transform.position)));
            a.enabled = on;
        }

        /// <summary>What Steam Audio will find is guessed for the first instant, so that nothing behind a wall begins with a bang.</summary>
        static void Guess(SteamAudio.SteamAudioSource a, bool walled)
        {
            a.occlusionValue = walled ? 0 : 1f;
            a.transmissionLow = .24f;
            a.transmissionMid = .085f;
            a.transmissionHigh = .03f;
        }

        // ------------------------------------------------------------------ one at a time

        /// <summary>A sound with no place of its own: Danny's, or everywhere.</summary>
        public void Play(string name, float db = 0, float pitch = 1f, Bus bus = Bus.Effects)
        {
            var clip = Any(name);
            if (clip == null) return;
            if (bus is Bus.Effects or Bus.Vehicles) { PlayAt(name, heardFrom, db + 1f, pitch, 1400f, bus, clip); return; }   // his own place, with its reverb
            flat[(int)bus].pitch = pitch;
            flat[(int)bus].PlayOneShot(clip, Gain(db) * Volumes[(int)bus]);
        }

        /// <summary>The menus and papers: heard while the world stands still.</summary>
        public void Tap(string name, float db = -8f)
        {
            if (played.TryGetValue(name, out float t) && Time.unscaledTime - t < .05f) return;
            played[name] = Time.unscaledTime;
            var clip = Any(name);
            if (clip != null) desk.PlayOneShot(clip, Gain(db) * Volumes[(int)Bus.Interface]);
        }

        /// <summary>In a moment (a body reaches the ground, a case falls).</summary>
        public void Later(float seconds, Action play) => later.Add((Time.time + seconds, play));
        public void Forget() => later.Clear();

        public AudioSource PlayAt(string name, Vector2 pos, float db = 0, float pitch = 1f, float reach = 1400f, Bus bus = Bus.Effects, AudioClip clip = null, Func<Vector2> follow = null, float up = 1.1f)
        {
            float far = (pos - heardFrom).magnitude;
            if (far > reach || db <= -60f) return null;
            if (Only != null && !name.StartsWith(Only)) return null;
            if (clip == null && (clip = Any(name)) == null) return null;
            // the same sound in the same instant is one sound; many of one kind at once are a few
            if (played.TryGetValue(name, out float t) && Time.unscaledTime - t < .03f) return null;
            float weight = Gain(db) * falloff.Evaluate(far / reach);
            Voice3D v = null, faint = null, twin = null;
            int same = 0;
            float least = float.MaxValue;
            foreach (var c in pool)
            {
                if (c.Name == "") { if (v == null || c.Known < v.Known) v = c; continue; }   // the one known longest
                float left = c.Weight * (c.Source.clip == null ? 0 : 1f - Mathf.Clamp01(c.Source.time / c.Source.clip.length));
                if (left < least) { least = left; faint = c; }
                if (c.Name != name) continue;
                same++;
                if (twin == null || c.Began < twin.Began) twin = c;
            }
            if (same >= OfOne) v = twin;
            else if (v == null) { if (least > weight * 1.2f) return null; v = faint; }
            played[name] = Time.unscaledTime;
            var s = v.Source;
            s.Stop();
            Free(v);
            v.Name = name;
            v.Weight = weight;
            v.Began = Time.time;
            v.Follow = follow;
            Put(s, pos, reach, up);
            s.clip = clip;
            s.time = 0;
            s.outputAudioMixerGroup = groups[(int)bus];
            s.pitch = pitch * (bus is Bus.Voice or Bus.Music ? 1f : 1f + ((float)rng.NextDouble() - .5f) * .06f);
            bool walled = far > 1f && Walled(pos);
            s.volume = Gain(walled && !steam ? db - 9f : db) * Under(bus) * Volumes[(int)bus];
            if (v.Steam != null) { Guess(v.Steam, walled); Know(v, true); }
            s.Play();
            return s;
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
