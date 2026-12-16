using System.Collections.Generic;
using Chicago.Simulation;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
#pragma warning disable 0649
    /// <summary>The original's layered 1932 sedan (Data/layered_sedan.json, its layers.json): field names match.</summary>
    public class LayeredManifest
    {
        public float[] canvas, centre, level_at;
        public Dictionary<string, Dictionary<string, float[]>> zones;
        public LayerDef[] layers;
    }

    public class LayerDef
    {
        public string name, zone, side;
        public string[] images, wheel;
        public float[] at;
        public bool shadow, glass, steer;
        public DetachDef detach;
    }

    public class DetachDef
    {
        public string debris, rolling;
        public float[] anchor;
        [JsonProperty("throw")] public float[] toss;
        public float turn;
        /// <summary>The level at which the part comes off (wheels: when the wheel goes).</summary>
        public int at;
    }
#pragma warning restore 0649

    /// <summary>
    /// The sedan as a stack of separately painted parts that follow its damage, ported from the original's layered sedan:
    /// each part follows its zone's level, corner parts feel both their zones, the glass cracks under hard side hits, the
    /// cabin caves when the car is totalled. Parts that come off are thrown from where they sat. Presentation only.
    /// </summary>
    public class LayeredSedan
    {
        /// <summary>The original's sedan is 86 px long where its plain cars were 80.</summary>
        public const float Length = 86f;
        static LayeredManifest manifest;
        static readonly HashSet<string> Painted = new()
        {
            "side_l", "side_r", "door_l", "door_r", "hood_l", "hood_r", "trunk", "cabin", "fender_rear_l", "fender_rear_r", "fender_front_l", "fender_front_r"
        };

        public static LayeredManifest Manifest => manifest ??= CityFiles.Load<LayeredManifest>("layered_sedan");

        readonly Transform root;
        readonly List<(LayerDef def, SpriteRenderer sprite)> parts = new();
        readonly HashSet<string> thrown = new();
        readonly int paint;
        public readonly float Scale;
        readonly Vector2 centre;

        public LayeredSedan(Transform view, int paint, int order)
        {
            var m = Manifest;
            this.paint = paint;
            Scale = Length * Widening.Cars / m.canvas[0];
            centre = new Vector2(m.centre[0], m.centre[1]);
            root = new GameObject("Layered").transform;
            root.SetParent(view, false);
            var group = root.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = order;
            int k = 0;
            foreach (var def in m.layers)
            {
                if (def.shadow) continue;   // the game's own soft shadow lies under every car
                string first = def.wheel != null ? "wheel" : System.Array.Find(def.images, i => i != null) ?? def.images[0];
                var s = Art.MakeSprite(root, def.name, Art.Whole(Image(def, first)), Vector2.one, k++);
                if (def.at != null) s.transform.localPosition = Map.ToUnity((new Vector2(def.at[0], def.at[1]) - centre) * Scale, 0);
                parts.Add((def, s));
            }
        }

        public float DisplayLength => Length * Widening.Cars;

        string Image(LayerDef def, string image) =>
            "cars/layered/" + image + (paint > 0 && Painted.Contains(def.name) ? "_p" + paint : "");

        /// <summary>The picture a part shows now, or null when it is gone.</summary>
        static string PartImage(LayerDef def, CarDamage d) => PartImage(def, d, out _);

        static string PartImage(LayerDef def, CarDamage d, out int level)
        {
            level = 0;
            if (def.wheel != null)
            {
                int a = d.Level[Zone(def.wheel[0])], b = d.Level[Zone(def.wheel[1])];
                level = Mathf.Max(a, b) == 3 && Mathf.Min(a, b) >= 2 ? 3 : 0;
                return level == 3 ? null : "wheel";
            }
            switch (def.zone)
            {
                case "none": level = 0; break;
                case "overall": level = d.Stage; break;
                case "cabin":
                    int worst = 0;
                    for (int z = 0; z < 4; z++) worst = Mathf.Max(worst, d.Level[z]);
                    level = d.Stage == CarDamage.Totalled ? 2 : worst >= 2 ? 1 : 0;
                    break;
                default:
                    level = d.Level[Zone(def.zone)];
                    if (def.side != null) level = Mathf.Max(level, d.Level[Zone(def.side)] - 1);
                    if (def.glass && Mathf.Max(d.Level[CarDamage.Left], d.Level[CarDamage.Right]) >= 2) level = Mathf.Max(level, 1);
                    break;
            }
            return def.images[Mathf.Min(level, def.images.Length - 1)];
        }

        public static int Zone(string name) => System.Array.IndexOf(CarDamage.ZoneNames, name);

        /// <summary>Every part as the damage stands; what has come off is thrown (animate) or laid beside the car.</summary>
        public void Refresh(CarDamage d, Vector2 pos, float heading, Vector2 velocity, bool animate, CarFx fx)
        {
            foreach (var (def, s) in parts)
            {
                string image = PartImage(def, d, out int level);
                bool show = image != null;
                bool off = def.detach != null && (def.wheel != null ? !show : level >= def.detach.at);
                if (s.enabled != show) s.enabled = show;
                if (show)
                {
                    var sprite = Art.Whole(Image(def, image));
                    if (s.sprite != sprite) s.sprite = sprite;
                    Art.Scale(s, s.sprite.rect.size * Scale);
                }
                if (off && thrown.Add(def.name) && fx != null)
                {
                    var t = def.detach;
                    Vector2 anchor = t.anchor != null ? new Vector2(t.anchor[0], t.anchor[1]) : def.at != null ? new Vector2(def.at[0], def.at[1]) : centre;
                    Vector2 at = pos + MapMath.Rotate((anchor - centre) * Scale, heading);
                    Vector2 toss = MapMath.Rotate(new Vector2(t.toss[0], t.toss[1]).normalized, heading);
                    fx.Throw("cars/layered/" + t.debris, t.rolling != null ? "cars/layered/" + t.rolling : null, Scale, at, heading + t.turn * Mathf.Deg2Rad, toss,
                        velocity, animate, d.Stage == CarDamage.Totalled);
                }
            }
        }

        /// <summary>Back to new (a repaired car): the pieces on the road stay where they lie.</summary>
        public void Mend() => thrown.Clear();

        public void Steer(float angle)
        {
            foreach (var (def, s) in parts) if (def.steer) s.transform.localRotation = Map.Rotation(angle);
        }

        /// <summary>Where a zone's smoke, fire or blow sits, in the car's own frame.</summary>
        public Vector2 Spot(int zone, string what)
        {
            var p = Manifest.zones[CarDamage.ZoneNames[zone]][what];
            return (new Vector2(p[0], p[1]) - centre) * Scale;
        }
    }
}
