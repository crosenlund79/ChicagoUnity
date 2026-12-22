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
        /// <summary>U008: Towed: a parked car the tow truck took tonight (it is home again in the morning).</summary>
        public class CarState { public float X, Y, Heading; public float[] Damage; public bool Towed; }
        /// <summary>U008: Job, the tow job it waits for (0 before U008); Out, its fire is out.</summary>
        public class WreckState { public string Type; public int Paint; public float X, Y, Heading; public float[] Damage; public int Job; public bool Out; }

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
        /// <summary>U002.5: 1 for the wide streets. An older save's places are moved onto them as it is read.</summary>
        public int Layout;
        /// <summary>U006: 1 since Danny's house has floors (his flat is on the second, further along). An older save's place in it is moved with it.</summary>
        public int Floors;
        /// <summary>U002.5: the cars wrecked on the street tonight, and the night's incidents.</summary>
        public List<WreckState> Wrecks = new();
        public List<Incident> Incidents = new();
        /// <summary>U003: whether the police were after Danny, where, and which gun was in his hand (null in older saves).</summary>
        public LawState Law;
        public class LawState { public bool Hunted; public float X, Y; public string Holding = "", Followed = ""; }
        /// <summary>U004: nights his wounds have waited for the Doc, and a hurried dressing (0 and false in older saves).</summary>
        public int Untreated;
        public bool Dressed;
        /// <summary>U005: the place picked on the map (null in older saves, and when he is going nowhere).</summary>
        public Guide.Target Destination;
        /// <summary>U010.5: the developer tools changed this game (false in older saves and in ordinary play).</summary>
        public bool Dev;
        /// <summary>U012: the dead the city still has: lying, hidden, in a trunk (null in older saves).</summary>
        public List<Bodies.Body> Bodies;

        static string folder;
        public static string Folder { get => folder ?? Path.Combine(Application.persistentDataPath, "saves"); set => folder = value; }
        static string File(int slot) => Path.Combine(Folder, slot == 0 ? "auto.json" : slot > Slots ? $"dev{slot}.json" : $"slot{slot}.json");

        public string Title => $"Night {Rackets.Night}, {GameClock.TextOf(Minute)}   ·   {Rackets.Dollars(Rackets.Money)}{(Dev ? "   ·   developer tools" : "")}";

        public bool Write(int slot)
        {
            try
            {
                When = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                Layout = Widening.On ? 1 : 0;
                Floors = 1;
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
                if (s?.Rackets == null || s.Version != Current) return null;
                if (s.Layout == 0 && Widening.On) s.Widen();
                if (s.Floors == 0 && s.Room == "home") s.X += Storeys.HomeMoved;
                if (s.Destination?.Id == "home") s.Destination.Id = "home_hall";   // the house's street door is the lobby's now
                return s;
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Cannot read {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>A save from before U002.5: Danny and the cars, from the narrow streets onto the wide ones.</summary>
        void Widen()
        {
            var at = Widening.Point(X, Y);
            (X, Y) = (at.x, at.y);
            foreach (var c in Cars) { var p = Widening.Point(c.X, c.Y); (c.X, c.Y) = (p.x, p.y); }
            Layout = 1;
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
