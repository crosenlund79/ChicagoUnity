using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008.5, the visual lab's hybrid car: the painted body turns smoothly as before, and over it a pixel-art sheet of the
    /// car's small hard parts (chrome, glass, lamps, tyres, signs) in 32 directions. The nearest direction is shown, kept a
    /// little past the half-way point so it doesn't flicker, and turned by what is left over, about the same middle as the
    /// body. One sheet per car size; only the size in use is in memory.
    /// </summary>
    public class CarDetails
    {
#pragma warning disable 0649
        class Sheets
        {
            public int dirs = 32, cols = 8;
            public Dictionary<string, string> paints;
            public Dictionary<string, Dictionary<string, int[]>> cells;
        }
#pragma warning restore 0649

        static Sheets data;
        static bool read;
        static int loadedSize = -1;

        static Sheets Data
        {
            get
            {
                if (read) return data;
                read = true;
                try { data = CityFiles.Load<Sheets>("px_cars"); }
                catch (Exception e) { Debug.LogWarning("No hybrid car sheets: " + e.Message); }
                if (data != null && (data.paints == null || data.cells == null || data.dirs <= 0 || data.cols <= 0)) data = null;
                if (data != null) Visuals.CarSizeChanged += Unload;
                return data;
            }
        }

        /// <summary>The sheet of details for a car of this type in this paint, or null (the old look, or none drawn for it).</summary>
        public static string For(VehicleData type, string paint)
        {
            if (!Visuals.Pixel || Data == null || string.IsNullOrEmpty(paint)) return null;
            // every sedan is the layered sedan, whatever its coat
            string key = type.id == "sedan" ? "sedan" : paint.Substring(paint.LastIndexOf('/') + 1);
            return data.paints.TryGetValue(key, out var o) && data.cells.ContainsKey(o) ? o : null;
        }

        static string Sheet(string overlay, int size) => $"px/cars/{overlay}_{size}";

        /// <summary>Another car size: the old size's sheets go; the new are read as the cars come into view.</summary>
        static void Unload()
        {
            if (loadedSize > 0 && loadedSize != Visuals.CarSize)
            {
                foreach (var o in data.cells.Keys) Art.Forget(Sheet(o, loadedSize));
                Resources.UnloadUnusedAssets();   // the size is chosen in the options, with the game paused: a moment's work
            }
            loadedSize = Visuals.CarSize;
        }

        readonly SpriteRenderer sprite;
        readonly string overlay;
        int dir = -1, size = -1;

        /// <summary>The direction shown, of Dirs.</summary>
        public int Shown => dir;
        public static int Dirs => Data?.dirs ?? 32;

        public CarDetails(Transform view, string overlay, int order)
        {
            this.overlay = overlay;
            var go = new GameObject("Details");
            go.transform.SetParent(view, false);
            sprite = go.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = order;
            sprite.enabled = false;
        }

        /// <param name="heading">The car's drawn heading (map angle).</param>
        /// <param name="drawn">How much larger the car's view is drawn than its own size.</param>
        public void Draw(float heading, float drawn, CarDamage damage)
        {
            int pct = Visuals.CarSize;
            if (!data.cells[overlay].TryGetValue(pct.ToString(), out var cell) || cell is not { Length: 2 })
            {
                sprite.enabled = false;
                return;
            }
            if (loadedSize < 0) loadedSize = pct;
            int dirs = data.dirs;
            float step = Mathf.PI * 2f / dirs;
            int near = ((Mathf.RoundToInt(heading / step) % dirs) + dirs) % dirs;
            // the lab's turning: the frame shown stays until the car has turned past it by more than half a step and a bit
            bool keep = dir >= 0 && size == pct && Mathf.Abs(Mathf.DeltaAngle(heading * Mathf.Rad2Deg, dir * step * Mathf.Rad2Deg)) <= step * Mathf.Rad2Deg * .55f;
            if (!keep || size != pct)
            {
                bool resized = size != pct;
                dir = keep ? dir : near;
                sprite.sprite = Art.Frame(Sheet(overlay, pct), data.cols, Mathf.Max(1, dirs / data.cols), dir);
                if (sprite.sprite == null)
                {
                    // no sheet to be had: the painted body alone, as with the old look
                    sprite.enabled = false;
                    size = -1;
                    return;
                }
                if (resized || sprite.sharedMaterial == null)
                {
                    sprite.sharedMaterial = Art.SpriteMaterial(sprite.sprite);
                    size = pct;
                }
            }
            if (sprite.sprite == null) { sprite.enabled = false; size = -1; return; }
            // its own art pixels whatever the car's size: the view is scaled, this is not
            Vector2 want = new Vector2(cell[0], cell[1]) * Visuals.ArtPixel / Mathf.Max(drawn, .01f);
            Vector3 scale = new(want.x / sprite.sprite.rect.width * Map.Unit, want.y / sprite.sprite.rect.height * Map.Unit, 1f);
            if (sprite.transform.localScale != scale) sprite.transform.localScale = scale;
            // the frame shows the car turned dir steps; the view is turned the whole heading: this turns back the difference
            sprite.transform.localRotation = Map.Rotation(-dir * step);
            // a burnt-out car has no chrome left to shine; a wrecked one is as grimy as its paint
            bool on = damage.Stage != CarDamage.Totalled;
            if (sprite.enabled != on) sprite.enabled = on;
            sprite.color = damage.Stage == CarDamage.Wrecked ? new Color(.78f, .76f, .74f) : damage.Stage == CarDamage.Damaged ? new Color(.94f, .93f, .92f) : Color.white;
        }
    }
}
