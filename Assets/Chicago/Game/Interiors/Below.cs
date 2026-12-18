using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: the city under the streets - the Riverside sewers, the old freight tunnel under Garrity Street, and the subway
    /// from Marlowe Avenue to Market Street. Set out, checked and written by Tools/map/below.py (Data/below.json).
    ///
    /// Each network is a building of its own with no street floor (its index from Base on), its tunnels its rooms; the same
    /// floors, flights and doors as U006's buildings. The game keeps them Offset further south than where they lie, so that
    /// nothing in the street - walls, cars, people, lamps - touches them, and nothing up there is drawn while Danny is below;
    /// Up gives back where under the city a place really is, for the map, the street's life and the police.
    /// </summary>
    public static class Below
    {
        public const int Base = 100000;

#pragma warning disable 0649
        public class Network
        {
            public string id, name, kind, rock;
            public Dictionary<string, string> levels;
            public Rect rect;
            public InteriorData[] rooms;
            public Hatch[] hatches;
            [Newtonsoft.Json.JsonIgnore] public int Index;
            [Newtonsoft.Json.JsonIgnore] public BuildingData Building;
        }
        /// <summary>A manhole: its cover in the street (pos), the ladder's foot below (out) in room.</summary>
        public class Hatch { public string id, prompt, room; public Vector2 pos, @out; public float face; }
        public class Track { public string id; public Vector2[] points; }
        public class Station { public string id, name, hall, platform; public Vector2[] stops; }
        class File { public Vector2 offset; public Network[] networks; public string[][] doors; public Track[] tracks; public Station[] stations; }
#pragma warning restore 0649

        public static Vector2 Offset { get; private set; } = new(0, 16000f);
        public static Network[] Networks { get; private set; } = new Network[0];
        public static Track[] Tracks { get; private set; } = new Track[0];
        public static Station[] Stations { get; private set; } = new Station[0];
        static readonly Dictionary<string, string> partner = new();
        static readonly Dictionary<string, Network> byRoom = new();

        /// <summary>Read once; a missing file leaves the city with no underground and nothing else changed.</summary>
        public static void Load()
        {
            if (Networks.Length > 0) return;
            File file;
            try { file = CityFiles.Load<File>("below"); }
            catch (System.Exception e) { Debug.LogWarning("No underground: " + e.Message); return; }
            if (file?.networks == null) return;
            Offset = file.offset;
            for (int i = 0; i < file.networks.Length; i++)
            {
                var n = file.networks[i];
                n.Index = Base + i;
                n.Building = new BuildingData
                {
                    rect = n.rect, name = n.name, roof = n.rock, tint = Color.white, facade = "", label = "",
                    faces = new FaceData[0], items = new RoofItemData[0], doorways = new DoorwayData[0]
                };
                foreach (var r in n.rooms) { r.building = n.Index; r.building_rect = n.rect; byRoom[r.id] = n; }
                n.hatches ??= new Hatch[0];
            }
            Networks = file.networks;
            Tracks = file.tracks ?? new Track[0];
            Stations = file.stations ?? new Station[0];
            foreach (var d in file.doors ?? new string[0][]) { partner[d[0]] = d[1]; partner[d[1]] = d[0]; }
        }

        public static bool Is(int building) => building >= Base && building - Base < Networks.Length;
        public static Network Of(int building) => Is(building) ? Networks[building - Base] : null;
        public static Network OfRoom(string id) => id != null && byRoom.TryGetValue(id, out var n) ? n : null;
        /// <summary>The link on the other side of a wall from this one, or null.</summary>
        public static string Partner(string link) => partner.TryGetValue(link, out var p) ? p : null;

        /// <summary>Somewhere the game keeps under the street.</summary>
        public static bool Deep(Vector2 p) => Networks.Length > 0 && p.y > Offset.y * .5f;
        /// <summary>Where under the city a place really is (the same place, for one in the street).</summary>
        public static Vector2 Up(Vector2 p) => Deep(p) ? p - Offset : p;
        public static Rect Up(Rect r) => Deep(r.center) ? new Rect(r.position - Offset, r.size) : r;
        /// <summary>How far a room is kept from where it lies: Offset under the street, nothing up in it.</summary>
        public static Vector2 Shift(InteriorData d) => d != null && Is(d.building) ? Offset : Vector2.zero;

        /// <summary>A network's name for one of its levels ("Platforms"), or null for a building's.</summary>
        public static string LevelName(int building, int level) => Of(building) is { } n && n.levels != null && n.levels.TryGetValue(level.ToString(), out var s) ? s : null;

        public static Station StationOf(string room)
        {
            foreach (var s in Stations) if (s.platform == room || s.hall == room) return s;
            return null;
        }
    }
}
