using System;
using System.Collections.Generic;
using System.IO;
using Chicago.Simulation;
using Newtonsoft.Json;
using UnityEngine;

namespace Chicago
{
    /// <summary>One night as it stands, written as readable JSON. Slot 0 is the game's own save.</summary>
    public class SaveGame
    {
        public class CarState { public float X, Y, Heading; }

        public const int Slots = 3, Current = 1;
        static readonly JsonSerializerSettings Settings = new() { ObjectCreationHandling = ObjectCreationHandling.Replace, Formatting = Formatting.Indented };

        public int Version = Current;
        public string When;
        public Rackets Rackets;
        public float Minute, Awake, X, Y, Facing;
        public int Ammo, Spare, Driving = -1;
        public Dictionary<string, int> Hurt;
        public List<CarState> Cars = new();
        public List<string> Met = new(), Away = new();
        // since U002, the whole city; a save from before has none of these
        public string District, Room;
        public float? Rain, Fog;
        /// <summary>Rooms whose lights are off, and the streets' own people who fell tonight.</summary>
        public List<string> Dark = new(), Fallen = new();

        static string folder;
        public static string Folder { get => folder ?? Path.Combine(Application.persistentDataPath, "saves"); set => folder = value; }
        static string File(int slot) => Path.Combine(Folder, slot == 0 ? "auto.json" : $"slot{slot}.json");

        public string Title => $"Night {Rackets.Night}, {GameClock.TextOf(Minute)}   ·   {Rackets.Dollars(Rackets.Money)}";

        public bool Write(int slot)
        {
            try
            {
                When = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                Directory.CreateDirectory(Folder);
                string path = File(slot), fresh = path + ".new";
                System.IO.File.WriteAllText(fresh, JsonConvert.SerializeObject(this, Settings));
                // the old save goes only once the new one is whole
                if (System.IO.File.Exists(path)) System.IO.File.Replace(fresh, path, null);
                else System.IO.File.Move(fresh, path);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save: " + e.Message);
                return false;
            }
        }

        public static SaveGame Read(int slot)
        {
            string path = File(slot);
            if (!System.IO.File.Exists(path)) return null;
            try
            {
                var s = JsonConvert.DeserializeObject<SaveGame>(System.IO.File.ReadAllText(path), Settings);
                return s?.Rackets != null && s.Version == Current ? s : null;
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Cannot read {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>The save written last, or null.</summary>
        public static SaveGame Latest()
        {
            SaveGame best = null;
            var at = DateTime.MinValue;
            for (int i = 0; i <= Slots; i++)
            {
                if (!System.IO.File.Exists(File(i))) continue;
                var t = System.IO.File.GetLastWriteTimeUtc(File(i));
                if (t <= at) continue;
                var s = Read(i);
                if (s == null) continue;
                best = s;
                at = t;
            }
            return best;
        }
    }
}
