using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008.5: the look, as the visual lab settled it: people as pixel art seen straight down, furniture and small props as
    /// pixel art, the cars' small hard parts as pixel art over their painted bodies; buildings, roads and floors painted.
    /// The painted look as it was stays for developers: start with -oldlook, or switch it on the developer panel (F4,
    /// from the next start).
    /// </summary>
    public static class Visuals
    {
        const string OldPref = "dev_oldlook";

        static bool? pixel;

        /// <summary>The new look. Read once, at the start: everything is built for one look or the other.</summary>
        public static bool Pixel => pixel ??= !(Environment.GetCommandLineArgs().Contains("-oldlook") || PlayerPrefs.GetInt(OldPref, 0) == 1);

        /// <summary>Developers: the look the next start will have.</summary>
        public static bool OldNextTime
        {
            get => PlayerPrefs.GetInt(OldPref, 0) == 1;
            set { PlayerPrefs.SetInt(OldPref, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>One art pixel in map pixels: the lab's (600 map pixels on 540 screen pixels at 1080p and the old foot zoom).</summary>
        public const float ArtPixel = 600f / 540f;

        /// <summary>The car sizes there are art for, in % of the lab's baseline (the vehicles' own sizes); 150 is the game's.</summary>
        public static readonly int[] CarSizes = { 130, 140, 150, 160, 170, 180 };

        static int carSize = 150;

        /// <summary>How large the cars are drawn. Only the picture: the car's body in the world, its driving and its collisions stay as they are.</summary>
        public static int CarSize
        {
            get => carSize;
            set
            {
                int v = CarSizes.Contains(value) ? value : 150;
                if (v == carSize) return;
                carSize = v;
                CarSizeChanged?.Invoke();
            }
        }

        public static event Action CarSizeChanged;

        /// <summary>The cars' pictures against the game's own size.</summary>
        public static float CarDrawn => carSize / 150f;

        /// <summary>The next car size up or down the list, round at the ends.</summary>
        public static int NextCarSize(int by)
        {
            int i = Array.IndexOf(CarSizes, carSize);
            return CarSizes[((i < 0 ? 2 : i) + by + CarSizes.Length) % CarSizes.Length];
        }

        // ------------------------------------------------------------------ the pixel art's own data

        public class PeopleSheets
        {
            public float art_pixel = ArtPixel;
            public Dictionary<string, Cell> sheets = new();
        }

        public class Cell
        {
            public int w, h, cols = 10, rows = 16;
            public float cx, cy;
        }

        static Dictionary<string, Cell> people;

        /// <summary>A pose's cell in the pixel people's sheets: "main", "aim", "tommy", "down".</summary>
        public static Cell People(string pose)
        {
            if (people == null)
            {
                people = new Dictionary<string, Cell>();
                try
                {
                    var raw = CityFiles.Load<Dictionary<string, Newtonsoft.Json.Linq.JToken>>("px_people");
                    foreach (var (k, v) in raw)
                        if (v is Newtonsoft.Json.Linq.JObject o && o["w"] != null) people[k] = o.ToObject<Cell>();
                }
                catch (Exception e) { Debug.LogWarning("No pixel people's data: " + e.Message); }
                if (!people.ContainsKey("main")) people["main"] = new Cell { w = 48, h = 54, cx = 24, cy = 27 };
                if (!people.ContainsKey("aim")) people["aim"] = new Cell { w = 60, h = 60, cx = 30, cy = 30, cols = 9 };
                if (!people.ContainsKey("tommy")) people["tommy"] = new Cell { w = 60, h = 60, cx = 30, cy = 30, cols = 9 };
                if (!people.ContainsKey("down")) people["down"] = new Cell { w = 64, h = 64, cx = 32, cy = 32, cols = 1, rows = 1 };
                people["aim"].cols = people["tommy"].cols = 9;
                people["down"].cols = people["down"].rows = 1;
            }
            return people.TryGetValue(pose, out var c) ? c : people["main"];
        }
    }
}
