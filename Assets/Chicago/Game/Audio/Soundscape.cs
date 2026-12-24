using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// What the city sounds like from where Danny stands: the club's band through its walls, the street, the alley,
    /// the river, the rain and the beds of each neighbourhood, with single sounds far off now and then.
    /// </summary>
    public class Soundscape
    {
        class Bed { public AudioSource Source; public AudioLowPassFilter Filter; public string Name; public Bus Bus; public float Db = Silent, Cutoff = Open, Pan; }

        const float Silent = -80f, Open = 20500f;
        static readonly Dictionary<string, string[]> Emitters = new()
        {
            ["residential"] = new[] { "zone/dog_barking_#", "zone/windows_slam_#", "zone/radio_playing_#" },
            ["commercial"] = new[] { "zone/commercial_shutter", "zone/commercial_cart" },
            ["industrial"] = new[] { "zone/industrial_clank", "zone/industrial_steam", "zone/industrial_whistle" },
            ["waterfront"] = new[] { "zone/waterfront_horn", "zone/waterfront_splash" },
            ["nightlife"] = new[] { "zone/nightlife_laugh", "zone/nightlife_taxi" },
            ["railway"] = new[] { "zone/railway_whistle", "zone/railway_couplings" }
        };

        class ZoneBeds { public string Night, Day, DayKey; }

        static readonly Dictionary<string, ZoneBeds> Beds = new();
        readonly Sounds sounds;
        readonly DistrictData data;
        readonly Dictionary<string, Bed> beds = new();
        readonly Dictionary<string, float> zones = new();
        readonly System.Random rng = new(1932);
        readonly Rect club, paradise, bohemia;
        /// <summary>U010.5: where the bands stand, so that the music comes from them.</summary>
        readonly Vector2 clubStage, paradiseStage;
        readonly Rooms rooms;
        float horn = 12f, foghorn = 30f, clatter = 20f, emit = 8f, look, duck;
        /// <summary>The Bird's number was stopped: the record is off the turntable for a while.</summary>
        float quiet;

        public bool SongPlaying => quiet <= 0;
        /// <summary>For the smoke run: how loud a bed is now (0 to 1).</summary>
        internal float Loud(string key) => beds.TryGetValue(key, out var b) && b.Source.isPlaying ? b.Source.volume : 0;

        public Soundscape(Sounds sounds, DistrictData data, Rooms rooms)
        {
            this.sounds = sounds;
            this.data = data;
            club = rooms.PlaceOf("copper_owl").Plan.building_rect;
            paradise = rooms.PlaceOf("paradise").Plan.building_rect;
            bohemia = rooms.PlaceOf("bohemia").Plan.building_rect;
            this.rooms = rooms;
            static Vector2 StageIn(InteriorData r) { foreach (var f in r.furniture) if (f.kind == "interiors/bandstand") return f.pos; return r.room.center; }
            clubStage = StageIn(rooms.PlaceOf("copper_owl").Plan);
            paradiseStage = StageIn(rooms.PlaceOf("paradise").Plan);
            foreach (var z in Emitters.Keys) Beds[z] = new ZoneBeds { Night = $"ambience/zone_{z}_night", Day = $"ambience/zone_{z}_day", DayKey = z + " day" };
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void StopSong()
        {
            quiet = 14f;
            sounds.Play("music/record_scratch", -4f, 1f, Bus.Music);
            if (beds.TryGetValue("music", out var m)) m.Db = Silent;
        }

        static float Distance(Rect r, Vector2 p) => MapMath.Distance(r, p);

        static float Db(float full, float linear) => linear <= .001f ? Silent : full + 20f * Mathf.Log10(linear);

        public void Update(Vector2 p, Room room, bool driving, GameClock clock, Weather weather, float dt)
        {
            quiet = Mathf.Max(0, quiet - dt);
            duck = Mathf.MoveTowards(duck, sounds.Talking ? -10f : 0, dt * 25f);
            string id = room?.Data.id;
            bool indoors = room != null, inClub = id is "copper_owl" or "paradise" || bedOf(id);
            float act = clock.Activity, alley = 0, river = float.MaxValue;
            static bool bedOf(string room) => Speakeasies.Of(room)?.Hall == room && room != null;
            foreach (var a in data.alleys) alley = Mathf.Max(alley, 1f - Distance(a.rect, p) / 70f);
            foreach (var w in data.water) river = Mathf.Min(river, Distance(w, p));
            float nearRiver = Mathf.Pow(Mathf.Clamp01(1f - (river - 60f) / 840f), 1.5f);
            float streetCut = room != null && room.Data.level < 0 ? 240f : indoors ? 650f : driving ? 2800f : Open;

            Band("", club, "music/copper_owl_jazz", p, id == "copper_owl", indoors, driving, act, quiet > 0, dt, clubStage);
            Band("paradise ", paradise, "music/paradise_band", p, id == "paradise", indoors, driving, act, clock.Hour is >= 4f and < 19f, dt, paradiseStage);
            foreach (var h in Speakeasies.All) Hidden(h, p, room, driving, act, clock.Hour, dt);
            // Madame Lavigne's phonograph: low, a little slow, and heard from the pavement
            string bed = room?.Data.sound ?? "";
            bool inHouse = bed.StartsWith("bohemia"), below = room != null && room.Data.level < 0;
            if (below) { act *= .35f; nearRiver *= .3f; alley = 0; }   // little of the street comes down here
            float away = Distance(bohemia, p);
            Set("phonograph", "music/copper_owl_jazz", Bus.Music, inHouse ? (id == "bohemia" ? -19f : -27f) : away < 520f && !indoors ? -31f - away * .03f : Silent, inHouse ? 5200f : 500f, dt);
            beds["phonograph"].Source.pitch = .92f;
            Set("tables", "ambience/gaming_room", Bus.Street, id is "back_room" or "gaming_room" ? -12f : Silent, Open, dt);
            Set("street", "ambience/street_night", Bus.Street, Db(-12, (.45f + .55f * act) * (1f - .6f * alley) * (indoors ? .5f : 1f)), streetCut, dt);
            Set("alley", "ambience/alley", Bus.Street, Db(-11, alley * (indoors ? .4f : 1f)), streetCut, dt);
            Set("river", "ambience/river", Bus.Street, Db(-10, nearRiver * (driving ? .5f : 1f) * (indoors ? .4f : 1f)), streetCut, dt);
            Set("rain", "ambience/rain", Bus.Weather, Db(-8, weather.RainStrength * (indoors ? .45f : driving ? .7f : 1f)), streetCut, dt);
            Set("downpour", "ambience/downpour", Bus.Weather, Db(-7, weather.Downpour * (indoors ? .35f : driving ? .7f : 1f)), streetCut, dt);
            Houses(bed, dt);
            // U008: Greenlawn: wind in its trees, a bird late or early, the city further off than it is
            float graves = Cemetery.Grounds.width > 0 ? Distance(Cemetery.Grounds, p) : float.MaxValue;
            Set("cemetery", "ambience/cemetery", Bus.Street, Db(-12, Mathf.Clamp01(1f - graves / 380f) * (indoors ? .25f : driving ? .5f : 1f)), streetCut, dt);
            Zones(p, room, clock, weather, streetCut, dt);
            FarOff(p, inClub, act, nearRiver, alley, dt);
        }

        /// <summary>U009: how much of the working dock is heard where Danny stands (0..1), by how near it is and whether a ship is being worked.</summary>
        public float DockWork;

        /// <summary>U006: what a floor sounds like, its own or what comes through the ceiling (InteriorData.sound).</summary>
        void Houses(string bed, float dt)
        {
            Set("press", "ambience/press", Bus.Street, bed == "press" ? -13f : bed == "press_below" ? -19f : bed is "typing" ? -31f : bed == "office" ? -38f : Silent, bed == "press" ? Open : bed == "press_below" ? 700f : 320f, dt);
            Set("typing", "ambience/typing", Bus.Street, bed == "typing" ? -15f : bed == "office" ? -29f : bed == "press" ? -36f : Silent, bed == "typing" ? Open : 1100f, dt);
            Set("boiler", "ambience/boiler", Bus.Street, bed == "boiler" ? -14f : bed == "press_below" ? -22f : bed == "steam" ? -15f : Silent, Open, dt);
            // U007: under the streets (Tools/audio/u007_beds.py)
            Set("sewer", "ambience/sewer", Bus.Street, bed is "sewer" or "chamber" ? -13f : bed == "outfall" ? -17f : bed == "steam" ? -25f : Silent, Open, dt);
            Set("tunnel", "ambience/tunnel", Bus.Street, bed is "tunnel" or "vault" ? -14f : bed is "platform" or "mezzanine" ? -23f : bed == "steam" ? -27f : Silent, Open, dt);
            Set("station", "ambience/station", Bus.Street, bed == "platform" ? -15f : bed == "mezzanine" ? -18f : Silent, Open, dt);
            Set("outfall", "ambience/river", Bus.Street, bed == "outfall" ? -11f : Silent, 1400f, dt);
            Set("landing", "ambience/zone_apartment", Bus.Street, bed == "house" ? -21f : bed == "bohemia_up" ? -27f : Silent, 2600f, dt);
            // U009: a shed's big quiet, the Anchor's murmur, and the dock itself from the street
            Set("warehouse", "ambience/warehouse", Bus.Street, bed == "warehouse" ? -15f : bed == "cellar" ? -23f : Silent, bed == "cellar" ? 900f : Open, dt);
            Set("anchor", "ambience/club_crowd", Bus.Street, bed == "bar_low" ? -21f : Silent, 2200f, dt);
            Set("dock", "ambience/dock", Bus.Street, DockWork > .02f ? -13f + 20f * Mathf.Log10(DockWork) : Silent, Open, dt);
            Set("chapel", "ambience/chapel", Bus.Street, bed == "chapel" ? -15f : Silent, Open, dt);   // U008
        }

        /// <summary>A house with a band: full inside, through its walls from the street.</summary>
        void Band(string key, Rect house, string song, Vector2 p, bool inside, bool indoors, bool driving, float act, bool silent, float dt, Vector2 stage)
        {
            float music = -3f, crowd = -9f + 20f * Mathf.Log10(.6f + .4f * act), cut = Open, pan = 0;
            if (!inside)
            {
                float d = Distance(house, p), through = -9f - 20f * Mathf.Log10(1f + d / 60f) - d * .02f;
                cut = 240f + 460f * Mathf.Exp(-d / 250f);
                if (indoors) { through -= 10f; cut = Mathf.Min(cut, 320f); }
                if (driving) { through -= 8f; cut *= .8f; }
                music += through;
                crowd += through - 6f;
                pan = .75f * Mathf.Clamp((house.center.x - p.x) / 260f, -1, 1) * Mathf.Clamp01((d + 20f) / 140f);
            }
            else Near(p, stage, 300f, ref music, ref pan);
            Set(key + "music", song, Bus.Music, silent ? Silent : music, cut, dt, pan);
            Set(key + "crowd", "ambience/club_crowd", Bus.Music, crowd, cut, dt, pan);
        }

        /// <summary>U010.5: inside, the band is loudest before the stand, and it is over there rather than everywhere.</summary>
        static void Near(Vector2 p, Vector2 stage, float across, ref float music, ref float pan)
        {
            Vector2 d = stage - p;
            music -= 7.5f * Mathf.Clamp01(d.magnitude / across);
            pan = .55f * Mathf.Clamp(d.x / 220f, -1, 1);
        }

        /// <summary>
        /// U010.5: a place nobody admits to: on the street a thump and a murmur that stop a few steps from the door, more of it on
        /// the stair, and the whole of it in the room.
        /// </summary>
        void Hidden(Speakeasies.House h, Vector2 p, Room room, bool driving, float act, float hour, float dt)
        {
            if (rooms.PlaceOf(h.Hall) is not { } hall) return;
            string id = room?.Data.id;
            float d = (p - h.Entrance).magnitude, music = Silent, crowd = Silent, cut = Open, pan = 0;
            bool plays = Speakeasies.Plays(hour), open = Speakeasies.OpenAt(hour);
            if (id == h.Hall) { music = -4.5f; crowd = -12f + 20f * Mathf.Log10(.6f + .4f * act); Near(p, h.Stage, 420f, ref music, ref pan); }
            else if (id == h.Stair) { music = -13f; crowd = -24f; cut = 950f; }
            else if (id == h.Door || id == h.Front) { music = id == h.Door ? -18f : -25f; crowd = -32f; cut = 420f; }
            else if (room == null && d < 420f)
            {
                music = -19f - 20f * Mathf.Log10(1f + d / 55f) - d * .03f - (driving ? 8f : 0);
                crowd = music - 12f;
                cut = 230f + 190f * Mathf.Exp(-d / 120f);
                pan = .7f * Mathf.Clamp((h.Entrance.x - p.x) / 200f, -1, 1);
            }
            Set(h.Id, h.Song, Bus.Music, plays ? music : Silent, cut, dt, pan);
            Set(h.Id + " crowd", "ambience/club_crowd", Bus.Music, open ? crowd : Silent, cut, dt, pan);
        }

        void Set(string key, string name, Bus bus, float db, float cutoff, float dt, float pan = 0, float tau = .35f)
        {
            if (!beds.TryGetValue(key, out var b))
            {
                var s = sounds.Flat("Bed " + key);
                beds[key] = b = new Bed { Source = s, Filter = Sounds.Filter(s), Cutoff = cutoff };
            }
            if (b.Name != name) b.Name = name;
            float k = 1f - Mathf.Exp(-dt / tau);
            if (db <= -60f) db = Silent;
            else if (b.Db <= Silent) b.Db = -60f;
            b.Db = db <= Silent && b.Db < -60f ? Silent : Mathf.Lerp(b.Db, db, k);
            b.Cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(b.Cutoff), Mathf.Log(cutoff), k));
            b.Pan = Mathf.Lerp(b.Pan, pan, k);
            b.Source.panStereo = b.Pan;
            b.Filter.cutoffFrequency = b.Cutoff;
            sounds.Keep(b.Source, name, b.Db + duck, bus);
        }

        /// <summary>The user's neighbourhood beds, weighted by what stands round Danny.</summary>
        void Zones(Vector2 p, Room room, GameClock clock, Weather weather, float cutoff, float dt)
        {
            look -= dt;
            if (look <= 0)
            {
                look = .5f;
                foreach (var z in Emitters.Keys) zones[z] = 0;
                float total = 0;
                foreach (var c in data.crowd_chunks)
                {
                    if (string.IsNullOrEmpty(c.zone) || !zones.ContainsKey(c.zone)) continue;
                    float w = Mathf.Exp(-(c.mid - p).sqrMagnitude / (2f * 320f * 320f));
                    zones[c.zone] += w;
                    total += w;
                }
                foreach (var z in Emitters.Keys) zones[z] = total > .01f ? zones[z] / total : 0;
            }
            float day = clock.Daylight;
            foreach (var z in Emitters.Keys)
            {
                float w = zones.TryGetValue(z, out var v) ? v : 0, db = w < .05f ? Silent : Mathf.Lerp(-32f, -14f, w) - 4f * weather.Rain - (room != null ? 12f : 0);
                if (z == "railway") Set(z, "ambience/zone_railway", Bus.Street, db, cutoff, dt, 0, 1.2f);
                else
                {
                    Set(z, Beds[z].Night, Bus.Street, db + (z == "nightlife" ? 0 : Fade(1f - day)), cutoff, dt, 0, 1.2f);
                    if (z != "nightlife") Set(Beds[z].DayKey, Beds[z].Day, Bus.Street, db + Fade(day), cutoff, dt, 0, 1.2f);
                }
            }
            bool shop = room != null && !room.Data.is_home && room.Data.sound == "" && !inClubs(room.Data.id);
            static bool inClubs(string id) => Speakeasies.Of(id) != null || id is "copper_owl" or "paradise" or "back_room" or "gaming_room";
            Set("shop", "ambience/zone_room_business", Bus.Street, shop ? -18f : Silent, Open, dt);
            Set("flat", "ambience/zone_apartment", Bus.Street, room != null && room.Data.is_home ? -18f : Silent, Open, dt);

            static float Fade(float k) => k <= .01f ? Silent : 10f * Mathf.Log10(k);
        }

        void FarOff(Vector2 p, bool inClub, float act, float river, float alley, float dt)
        {
            if (Due(ref horn, 24f / Mathf.Max(act, .2f), dt) && !inClub) Away("ambience/horn", -9f, 700f);
            if (Due(ref foghorn, 55f, dt) && !inClub && river > .15f) Away("ambience/foghorn", -7f, 900f);
            if (Due(ref clatter, 38f, dt) && !inClub && alley > .3f) Away("ambience/clatter", -11f, 420f);
            emit -= dt;
            if (emit > 0) return;
            emit = R(14f, 32f);
            if (inClub) return;
            float u = (float)rng.NextDouble();
            foreach (var z in zones)
            {
                if ((u -= z.Value) > 0 || z.Value < .25f) continue;
                var list = Emitters[z.Key];
                Away(list[rng.Next(list.Length)].Replace("#", (1 + rng.Next(4)).ToString()), -8f, R(180f, 520f));
                break;
            }

            void Away(string name, float db, float distance) =>
                sounds.PlayAt(name, p + MapMath.FromAngle(R(0, 6.28f)) * distance, db, R(.95f, 1.05f), 1800f, Bus.Street);
        }

        bool Due(ref float left, float gap, float dt)
        {
            left -= dt;
            if (left > 0) return false;
            left = gap * R(.6f, 1.4f);
            return true;
        }
    }
}
