using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U009: the Riverfront Yards become a harbor. Laid out where things stand in the finished city, after the streets were
    /// widened: two new buildings on the empty lots by the quay (Union Transit, the Harbor Office), the works at the foot of
    /// Foundry Street rebuilt as the bonded warehouse, and floors inside two warehouses that were only fronts (Keeler's and
    /// Solberg's); cranes, bollards, freight and lamps along the water. Buildings and rooms go on the Yards' lists under the
    /// ids they had or new ones after them; what saves count by number (lamps, props) goes on the end of the last quarter's.
    /// </summary>
    public static class HarborMap
    {
#pragma warning disable 0649
        class File { public Building[] buildings; }
        class Building { public int index; public Rect rect; public string name, sign; public Doorway[] doors; public InteriorData[] floors; }
        class Doorway { public Vector2 side; public float at, width; public bool lit; }
#pragma warning restore 0649

        /// <summary>Company ground on the quay: the men who work there, and whoever they know.</summary>
        public static readonly Rect[] Yards = { Rect.MinMaxRect(4490, 4418, 4645, 5060), Rect.MinMaxRect(4486, 5640, 4645, 6216) };
        /// <summary>The quay's cranes: where the tip of each jib hangs over the ship, and the berth it serves.</summary>
        public static readonly (Vector2 at, string berth)[] Cranes =
        { (new(4604, 4640), "union"), (new(4604, 4930), "union"), (new(4604, 5790), "customs"), (new(4604, 6050), "customs"), (new(4604, 3990), "coal") };
        /// <summary>Where freight is set down on the dock, by berth; filled from what the ships have landed.</summary>
        public static readonly Dictionary<string, Vector2[]> Slots = new()
        {
            ["union"] = new Vector2[] { new(4530, 4560), new(4530, 4620), new(4530, 4790), new(4530, 4850), new(4530, 5010) },
            ["customs"] = new Vector2[] { new(4528, 5720), new(4528, 5780), new(4528, 5990), new(4528, 6050), new(4528, 6150) },
            ["coal"] = new Vector2[] { new(4570, 4110), new(4570, 4220) },
            ["basin"] = new Vector2[] { new(4560, 6480), new(4560, 6420) }
        };
        public static bool On { get; private set; }

        public static void Apply(DistrictData[] districts)
        {
            On = false;
            var d = districts.FirstOrDefault(x => x.id == "yards");
            var last = districts[^1];
            if (d == null || !Widening.On) return;
            var file = CityFiles.Load<File>("harbor");
            if (file?.buildings == null) return;
            foreach (var b in file.buildings)
            {
                BuildingData made;
                if (b.index >= d.buildings.Length)
                {
                    made = Shed(b, "warehouse", b.index == 31 ? 3 : 2, b.index == 31 ? "roofs/tin" : "roofs/tar");
                    d.buildings = d.buildings.Append(made).ToArray();
                }
                else if (b.index == 15) { made = Shed(b, "factory", 3, "roofs/gravel"); d.buildings[b.index] = made; }
                else made = d.buildings[b.index];
                made.name = made.label = b.name;
                made.doorways = b.doors.Select(w => Door(b.rect, w)).ToArray();
                if (b.sign != "" && made.items.All(i => i.tex != b.sign)) made.items = made.items.Append(Sign(b)).ToArray();
                // the ordinary doors these had, and what was behind them
                string id = "yards/" + b.index;
                if (d.rooms != null) d.rooms = d.rooms.Where(r => r.id != id).ToArray();
                foreach (var f in b.floors) { f.building = b.index; f.building_rect = b.rect; }
                d.interiors = d.interiors.Concat(b.floors).ToArray();
            }
            Ground(d, last);
            Things(last);
            d.landmarks = d.landmarks.Concat(new[]
            {
                new LandmarkData { pos = new(4340, 4750), label = "Union Transit" }, new LandmarkData { pos = new(4338, 5900), label = "U.S. Customs" },
                new LandmarkData { pos = new(4335, 6380), label = "Harbor Office" }, new LandmarkData { pos = new(3327, 5900), label = "Keeler Cold Storage" },
                new LandmarkData { pos = new(2458, 5900), label = "Solberg Storage" }, new LandmarkData { pos = new(4895, 5345), label = "The Harbor" }
            }).ToArray();
            On = true;
        }

        static DoorwayData Door(Rect r, Doorway w)
        {
            float h = w.width / 2;
            return w.side.y != 0
                ? new DoorwayData { a = new(w.at - h * w.side.y * -1, w.side.y < 0 ? r.yMin : r.yMax), b = new(w.at + h * w.side.y * -1, w.side.y < 0 ? r.yMin : r.yMax), n = w.side, lit = w.lit }
                : new DoorwayData { a = new(w.side.x < 0 ? r.xMin : r.xMax, w.at - h), b = new(w.side.x < 0 ? r.xMin : r.xMax, w.at + h), n = w.side, lit = w.lit };
        }

        static RoofItemData Sign(Building b) => new() { tex = b.sign, lit = "", pos = b.rect.center + new Vector2(0, -60), size = Art.Size(b.sign) * 1.1f, rot = 0, lift = 0 };

        static BuildingData Shed(Building b, string facade, int storeys, string roof)
        {
            var r = b.rect;
            FaceData F(Vector2 p, Vector2 q, Vector2 n, float u) => new() { a = p, b = q, n = n, tex = "facades/" + facade, lit = "facades/" + facade + "_lit", u0 = u, escapes = new float[0] };
            var items = new List<RoofItemData> { new() { tex = "roof/stair_hut", lit = "", pos = new(r.xMax - 50, r.yMin + 60), size = new(50, 50), lift = 18 } };
            for (float y = r.yMin + 120; y < r.yMax - 60; y += 130)
                foreach (float x in new[] { r.xMin + 70, r.xMax - 80 }) items.Add(new RoofItemData { tex = "roof/skylight", lit = "roof/skylight_lit", pos = new(x, y), size = new(54, 36), lift = 3 });
            items.Add(new RoofItemData { tex = "roof/vent", lit = "", pos = new(r.xMin + 40, r.yMax - 40), size = new(17, 17), lift = 3 });
            items.Add(new RoofItemData { tex = "roof/chimney", lit = "", pos = new(r.xMin + 20, r.yMin + 24), size = new(27, 27), lift = 14 });
            return new BuildingData
            {
                rect = r, storeys = storeys, facade = facade, roof = roof, front = Vector2.left, parapet = true, tint = new Color(.97f, .96f, .95f), window_t = .6f,
                faces = new[]
                {
                    F(new(r.xMin, r.yMin), new(r.xMax, r.yMin), Vector2.down, .25f), F(new(r.xMax, r.yMin), new(r.xMax, r.yMax), Vector2.right, .1f),
                    F(new(r.xMax, r.yMax), new(r.xMin, r.yMax), Vector2.up, .6f), F(new(r.xMin, r.yMax), new(r.xMin, r.yMin), Vector2.left, .4f)
                },
                items = items.ToArray()
            };
        }

        static void Ground(DistrictData d, DistrictData last)
        {
            var slabs = new List<Rect> { Rect.MinMaxRect(4176, 4416, 4645, 5067), Rect.MinMaxRect(4176, 5627, 4645, 6544) };
            d.ground = d.ground.Append(Cemetery.Mesh("city/lot", -95, slabs)).ToArray();
            d.lots = d.lots.Concat(slabs.Select(r => new LotData { rect = r, kind = "concrete" })).ToArray();
            Cemetery.Shadow(d, new Rect(4190, 4470, 300, 560), 3);
            Cemetery.Shadow(d, new Rect(4190, 6230, 290, 300), 2);
        }

        static void Things(DistrictData d)
        {
            var props = d.props.ToList();
            void Put(string kind, float x, float y, float rot = 0, Vector2? box = null, float? radius = null, float height = 0) =>
                props.Add(new PropData { kind = "props/" + kind, pos = new Vector2(x, y), rot = rot, box = box, radius = radius, height = height });
            for (float y = 3830; y < 6540; y += 118)
                if (y < 5180 || y > 5510) Put("mooring_post", 4633, y, 0, null, 6);
            foreach (var (at, _) in Cranes) Put("quay_crane", at.x, at.y, 0, new Vector2(66, 76));
            // Union Transit's side
            Put("guard_hut", 4216, 4443, 0, new Vector2(44, 38));
            Put("cable_drum", 4508, 4490, 0, null, 13); Put("cable_drum", 4508, 4462, 0, null, 13); Put("oil_drums", 4516, 4960, 0, new Vector2(36, 26));
            Put("rope_coil", 4618, 4560); Put("rope_coil", 4618, 4780); Put("rope_coil", 4616, 5830); Put("rope_coil", 4618, 6130); Put("rope_coil", 4616, 5440);
            Put("timber_pile", 4340, 5050, 0, new Vector2(104, 30));
            // the coal dock
            Put("coal_heap", 4568, 3850, .2f, new Vector2(84, 64));
            // the customs side and the south landing
            Put("guard_hut", 4216, 5600, 0, new Vector2(44, 38));
            Put("oil_drums", 4600, 6190, .4f, new Vector2(36, 26)); Put("cable_drum", 4512, 5680, 0, null, 13);
            Put("timber_pile", 4564, 6300, 0, new Vector2(104, 42)); Put("timber_pile", 4564, 6352, 0, new Vector2(104, 42));
            Put("cargo_tarp", 4600, 6240, 0, new Vector2(60, 42));
            // Keeler's and Solberg's yards, behind
            Put("truck", 3168, 6330, Mathf.PI * .5f, new Vector2(150, 62) * Widening.VehicleScale); Put("cargo_stack", 3300, 6240, 0, new Vector2(56, 40)); Put("oil_drums", 3440, 6230, 0, new Vector2(36, 26));
            Put("truck_b", 2558, 6330, Mathf.PI * .5f, new Vector2(150, 62) * Widening.VehicleScale); Put("barrel", 2400, 6220, 0, null, 10); Put("barrel", 2424, 6226, 0, null, 10); Put("cargo_tarp", 2330, 6240, .1f, new Vector2(60, 42));
            // the chains that mark company ground
            foreach (var (x, y) in new[] { (4492f, 4424f), (4492f, 4462f), (4490f, 5060f), (4540f, 5060f), (4590f, 5060f), (4636f, 5060f), (4490f, 5640f), (4540f, 5640f), (4590f, 5640f), (4636f, 5640f) }) Put("chain_post", x, y, 0, null, 4);
            d.props = props.ToArray();
            d.lamps = d.lamps.Concat(new Vector2[] { new(4520, 4434), new(4506, 4720), new(4506, 5044), new(4506, 5560), new(4506, 5880), new(4506, 6214), new(4520, 6400), new(4560, 3930), new(3400, 6300), new(2700, 6300) }).ToArray();
        }
    }
}
