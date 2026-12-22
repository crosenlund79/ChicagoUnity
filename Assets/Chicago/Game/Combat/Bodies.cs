using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U012: the city's dead. Whoever dies (but Danny) is kept here from the moment they fall, with a figure of their own, so the
    /// body stays where it lies when the person's own figure goes back to the crowd or is cleared away. A body leaves only when
    /// somebody moves it: Danny (dragged, a car's trunk, the river, an ash can, a grave) or the coroner's men, who come once the
    /// police have seen it. Hidden ones can be found later.
    /// </summary>
    public class Bodies
    {
        public const string Open = "", Dragged = "dragged", Trunk = "trunk", River = "river", Bin = "bin", Grave = "grave", Carried = "carried", Collected = "collected";
        const int Most = 80;

        public class Loot { public string Name = "", Kind = ""; public int Value; }

        /// <summary>One body, and what is known of it. Saved as it is (map pixels, game seconds).</summary>
        public class Body
        {
            public int Id, Seed, Night;
            public string Who = "", Name = "", Appearance = "", Look = "", Profile = "";
            public float X, Y, Facing;
            /// <summary>Open, Dragged, Trunk, River, Bin, Grave, Carried (by the coroner's men), Collected.</summary>
            public string Where = Open;
            public bool Officer, ByDanny, Searched, Found, Investigated, Reported, Indoors;
            public int Cash;
            public List<Loot> Loot = new();
            /// <summary>In a trunk: which of the parked cars (-1: a car of the street's, which keeps it as long as it is about).</summary>
            public int CarIndex = -1;
            /// <summary>Seconds of play until the coroner's men come (-1: nobody has sent for them).</summary>
            public float CollectIn = -1f;
            [Newtonsoft.Json.JsonIgnore] public Car Car;
            [Newtonsoft.Json.JsonIgnore] public SpriteRenderer Sprite;
            [Newtonsoft.Json.JsonIgnore] public string Shown;
            [Newtonsoft.Json.JsonIgnore] public Vector2 Pos { get => new(X, Y); set { X = value.x; Y = value.y; } }
            [Newtonsoft.Json.JsonIgnore] public Vector2 Torso => Person.TorsoOf(Pos, Facing);
            [Newtonsoft.Json.JsonIgnore] public bool Lying => Where == Open;
            [Newtonsoft.Json.JsonIgnore] public bool Seen => Where is Open or Dragged or Carried;
        }

        public readonly List<Body> All = new();
        readonly Transform root;
        int next = 1;

        public Bodies(Transform parent)
        {
            root = new GameObject("Bodies").transform;
            root.SetParent(parent, false);
        }

        public Body Add(Person p, string name, bool officer, bool byDanny, bool indoors, int night)
        {
            var b = new Body
            {
                Id = next++, Seed = p.Seed(), Night = night, Who = p.Id, Name = name, Appearance = p.Appearance ?? "", Look = p.Look ?? "", Profile = p.Profile ?? "",
                Pos = p.Pos, Facing = p.Facing, Officer = officer, ByDanny = byDanny, Indoors = indoors
            };
            Pockets(b);
            All.Add(b);
            p.Corpsed = true;
            if (All.Count > Most)
            {
                // the oldest in the open have long been taken away
                var old = All.Find(x => x.Where == Open && x != b);
                if (old != null) Remove(old);
            }
            return b;
        }

        /// <summary>What a body has on it, always the same for the same person.</summary>
        static void Pockets(Body b)
        {
            var r = new System.Random(b.Seed ^ 0x2d5a);
            bool well = b.Look.Contains("patron") || b.Look.Contains("boss") || b.Look.Contains("alderman") || b.Look.Contains("feeney");
            bool hood = b.Look.Contains("rival") || b.Look.Contains("gangster") || b.Who.StartsWith("crew");
            b.Cash = r.Next(well ? 400 : 20, well ? 4500 : hood ? 3000 : 900) / 5 * 5;
            if (b.Officer)
            {
                b.Loot.Add(new Loot { Name = "a police revolver", Kind = "gun", Value = 1800 });
                b.Loot.Add(new Loot { Name = "six .38 cartridges", Kind = "ammo", Value = 0 });
                b.Loot.Add(new Loot { Name = "a policeman's whistle", Kind = "trinket", Value = 60 });
                return;
            }
            string[][] table =
            {
                new[] { "a pocket watch", "watch", "1400" }, new[] { "a cigarette case", "silver", "450" }, new[] { "a fountain pen", "pen", "300" },
                new[] { "a wedding ring", "jewel", "1600" }, new[] { "a pocketknife", "tool", "80" }, new[] { "a lighter", "trinket", "120" },
                new[] { "a ring of keys", "keys", "0" }, new[] { "a pawn ticket", "paper", "0" }, new[] { "a rosary", "trinket", "90" }
            };
            if (b.Look.Contains("lady") || b.Look.Contains("woman") || b.Look.Contains("singer"))
                table = new[] { new[] { "a compact", "silver", "500" }, new[] { "a pearl brooch", "jewel", "2200" }, new[] { "a wristwatch", "watch", "1200" }, new[] { "a lipstick case", "trinket", "150" }, new[] { "a ring of keys", "keys", "0" } };
            int n = r.Next(well ? 1 : 0, 3);
            for (int i = 0; i < n; i++)
            {
                var t = table[r.Next(table.Length)];
                if (b.Loot.Exists(l => l.Name == t[0])) continue;
                b.Loot.Add(new Loot { Name = t[0], Kind = t[1], Value = int.Parse(t[2]) });
            }
            if (hood || r.Next(14) == 0)
            {
                b.Loot.Add(new Loot { Name = "a .38 revolver", Kind = "gun", Value = 1500 });
                b.Loot.Add(new Loot { Name = "a few .45 cartridges", Kind = "ammo", Value = 0 });
            }
        }

        public void Remove(Body b)
        {
            if (b.Sprite != null) Object.Destroy(b.Sprite.gameObject);
            b.Sprite = null;
            All.Remove(b);
        }

        public void Clear()
        {
            foreach (var b in All) if (b.Sprite != null) Object.Destroy(b.Sprite.gameObject);
            All.Clear();
        }

        public void Restore(List<Body> saved)
        {
            Clear();
            if (saved == null) return;
            foreach (var b in saved)
            {
                b.Loot ??= new List<Loot>();
                b.Name ??= ""; b.Appearance ??= ""; b.Look ??= ""; b.Who ??= ""; b.Profile ??= ""; b.Where ??= Open;
                if (b.Where is Dragged or Carried) b.Where = Open;   // a hand that let go when the game was saved
                All.Add(b);
                next = Mathf.Max(next, b.Id + 1);
            }
        }

        // ------------------------------------------------------------------ the picture

        /// <summary>The lying figure: the same sheet and the same place a fallen person of the crowd has (Person.Baked).</summary>
        public void Draw(Body b, bool shown, CityCamera camera, LightField light)
        {
            bool seen = shown && b.Seen && Map.Grow(camera.View, 80f).Contains(b.Pos);
            if (!seen) { if (b.Sprite != null && b.Sprite.enabled) b.Sprite.enabled = false; return; }
            string app = Roster.Resolve(b.Appearance, b.Look, b.Seed);
            bool px = Visuals.Pixel && Art.HasFigure(app, "down");
            string sheet = px ? "px/people/" + app + "_down" : "people/" + (Art.Has("people/" + app + "_down") ? app : "worker_a") + "_down";
            if (b.Sprite == null)
            {
                b.Sprite = Art.MakeSprite(root, "Body " + b.Id, Art.Frame(sheet, 1, 1, 0), Vector2.one * 40f, Z.Order(Z.Actor, -2));
                b.Shown = null;
            }
            if (b.Shown != sheet)
            {
                b.Shown = sheet;
                b.Sprite.sprite = Art.Frame(sheet, 1, 1, 0);
                b.Sprite.sharedMaterial = Art.SpriteMaterial(b.Sprite.sprite);
                var cell = Visuals.People("down");
                Art.Scale(b.Sprite, (px ? new Vector2(cell.w, cell.h) * Visuals.ArtPixel : Vector2.one * (128f * 91f / 128f * Person.Size)) * Person.DownScale);
            }
            b.Sprite.enabled = true;
            Vector2 at = b.Pos - MapMath.FromAngle(b.Facing) * 5f;
            b.Sprite.transform.SetLocalPositionAndRotation(Map.ToUnity(at, -at.y * 1e-5f), Map.Rotation(b.Facing - Mathf.PI * .5f));
            b.Sprite.color = new Color(.6f, .56f, .54f);
            light.Keep(b.Torso, new Vector2(36, 50) * Person.Size, 0, .38f);
        }
    }
}
