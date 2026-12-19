using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: four places that are not on any sign. Each has a business in front that is what it says it is, an unmarked door
    /// round the back or the side, a man on a chair inside it, a stair, and a room at the end of the stair that nobody would
    /// guess from the pavement. Set out on the original's layout, before Widening moves anything; places from a building's
    /// north-west corner. The buildings were there: these use what the shops in them left over, their cellars, and the floor
    /// above one of them.
    /// </summary>
    public static class Speakeasies
    {
        public class House
        {
            public string Id, Name, District, Door, Stair, Hall, Doorman, Front, Song;
            public int Building;
            /// <summary>Where the band plays, from the building's corner; once the city stands, in the city.</summary>
            public Vector2 Stage;
            /// <summary>The unmarked door: where a lamp hangs by it.</summary>
            public Vector2 Entrance, Out;
        }

        /// <summary>The doors open at six and shut at five in the morning.</summary>
        public static bool OpenAt(float hour) => hour >= 18f || hour < 5f;
        /// <summary>The band plays from eight till four.</summary>
        public static bool Plays(float hour) => hour >= 20f || hour < 4f;

        public static readonly House[] All =
        {
            new() { Id = "backnumber", Name = "The Back Number", District = "riverside", Building = 22, Door = "backnumber_door", Stair = "backnumber_stair", Hall = "backnumber", Doorman = "bn_door", Front = "bld/riverside/22", Song = "music/back_number", Stage = new(176, 152) },
            new() { Id = "starchroom", Name = "The Starch Room", District = "riverside", Building = 73, Door = "starchroom_door", Stair = "starchroom_stair", Hall = "starchroom", Doorman = "sr_door", Front = "bld/riverside/73", Song = "music/starch_room", Stage = new(270, 130) },
            new() { Id = "topcushion", Name = "The Top Cushion", District = "riverside", Building = 58, Door = "topcushion_door", Stair = "topcushion_stair", Hall = "topcushion", Doorman = "tc_door", Front = "bld/riverside/58", Song = "music/top_cushion", Stage = new(474, 130) },
            new() { Id = "hothouse", Name = "The Hothouse", District = "terrace", Building = 21, Door = "hothouse_door", Stair = "hothouse_stair", Hall = "hothouse", Doorman = "hh_door", Front = "bld/terrace/21", Song = "music/hothouse", Stage = new(306, 190) },
        };

        public static House Of(string room) => room == null ? null : System.Array.Find(All, h => h.Hall == room || h.Door == room || h.Stair == room);
        public static House ByDoorman(string id) => System.Array.Find(All, h => h.Doorman == id);

        const float North = -Mathf.PI * .5f, South = Mathf.PI * .5f, West = Mathf.PI, East = 0;

        class Plan
        {
            readonly InteriorData r;
            readonly Rect b;
            readonly List<FurnitureData> things = new();
            readonly List<RoomLampData> lamps = new();
            readonly List<OccupantData> people = new();
            readonly List<SpotData> spots = new();
            readonly List<LinkData> links = new();
            readonly List<DoorData> doors = new();
            readonly List<FlightData> flights = new();

            public Plan(int building, Rect b, string id, string name, int level, string floor, Rect room, string sound)
            {
                this.b = b;
                room.position += b.position;
                r = new InteriorData { id = id, name = name, marker = "", building = building, level = level, building_rect = b, room = room, floor = "interiors/" + floor, sound = sound };
            }

            Vector2 At(float x, float y) => b.position + new Vector2(x, y);
            public Plan Put(string kind, float x, float y, float rot = 0, Vector2? box = null, float? radius = null, int z = 0, float scale = 1f) { things.Add(new FurnitureData { kind = "interiors/" + kind, pos = At(x, y), rot = rot, box = box, radius = radius, z = z, scale = scale }); return this; }
            public Plan Lamp(float x, float y, string color, float energy, float radius) { lamps.Add(new RoomLampData { pos = At(x, y), color = UiKit.Hex(color), energy = energy, radius = radius }); return this; }
            public Plan Person(string id, string name, string look, float x, float y, float facing) { people.Add(new OccupantData { id = id, name = name, look = "characters/" + look, pos = At(x, y), facing = facing }); return this; }
            public Plan Spot(string id, string prompt, float x, float y, float radius) { spots.Add(new SpotData { id = id, prompt = prompt, pos = At(x, y), radius = radius }); return this; }
            public Plan Door(Vector2 side, float at, float width = 28f) { doors.Add(new DoorData { side = side, at = at + (side.y != 0 ? b.x : b.y), width = width }); return this; }
            public Plan Link(string id, string to, float x, float y, Vector2 side, string prompt, string text = "") { links.Add(new LinkData { id = id, kind = "speakeasy", to = to, prompt = prompt, text = text, pos = At(x, y), side = side }); return this; }
            public Plan Flight(Rect at, Vector2 rise, string lower, string upper, string style) { at.position += b.position; flights.Add(new FlightData { rect = at, rise = rise, lower = lower, upper = upper, style = style }); return this; }
            public Plan Table(float x, float y, float turn = 0) => Put("table_club", x, y, turn, radius: 17f);
            /// <summary>A bar along a wall: the bottles, the counter before them, stools (the bar's own side is north).</summary>
            public Plan Bar(float x, float y, int stools, string bartender, string name, string look = "bartender")
            {
                Put("back_bar", x, y - 33, box: new Vector2(180, 18));
                Put("bar_counter", x, y, box: new Vector2(180, 24));
                for (int i = 0; i < stools; i++) Put("stool", x - 69 + 138f * i / (stools - 1), y + 23);
                return Person(bartender, name, look, x - 9, y - 18, South).Spot(bartender, "Talk to the barman", x - 9, y + 33, 30);
            }
            public InteriorData Done()
            {
                r.doors = doors.ToArray(); r.partitions = new PartitionData[0]; r.furniture = things.ToArray(); r.lamps = lamps.ToArray(); r.people = people.ToArray(); r.spots = spots.ToArray();
                r.links = links.ToArray(); r.flights = flights.ToArray();
                return r;
            }
        }

        public static void Apply(DistrictData[] districts)
        {
            foreach (var h in All)
            {
                var d = districts.First(x => x.id == h.District);
                var b = d.buildings[h.Building];
                var front = d.rooms.FirstOrDefault(r => r.plan != null && r.plan.id == h.Front);
                if (front == null) { h.Hall = "-"; continue; }
                Rect r = b.rect;
                InteriorData P(string id, string name, int level, string floor, Rect room, string sound, System.Action<Plan> set) { var p = new Plan(h.Building, r, id, name, level, floor, room, sound); set(p); return p.Done(); }
                void Into(string id, string to, float x, float y, Vector2 side, string prompt) =>
                    front.plan.links = front.plan.links.Append(new LinkData { id = id, kind = "speakeasy", to = to, prompt = prompt, text = "", pos = r.position + new Vector2(x, y), side = side }).ToArray();
                void Way(Vector2 a, Vector2 c, Vector2 n)
                {
                    b.doorways = (b.doorways ?? new DoorwayData[0]).Append(new DoorwayData { a = r.position + a, b = r.position + c, n = n, lit = false }).ToArray();
                    h.Entrance = (a + c) * .5f; h.Out = n;
                }
                Vector2 N = Vector2.down, S = Vector2.up, W = Vector2.left, E = Vector2.right;   // y runs south
                InteriorData[] rooms = h.Id switch
                {
                    // ------------------------------ behind and under the cigar store on Marlowe Avenue, from the alley
                    "backnumber" => new[]
                    {
                        P(h.Door, "A back door", 0, "floor_concrete", new Rect(150, 170, 60, 101), "", p =>
                        {
                            Way(new(194, 271), new(166, 271), S);
                            p.Door(S, 180).Link("sp/bn_a", h.Stair, 154, 236, W, "Through the door behind him")
                             .Person(h.Doorman, "Knuckles", "rival", 194, 194, South).Spot(h.Doorman, "Talk to the man on the door", 186, 212, 24)
                             .Put("crate_stack", 168, 190, 0, new Vector2(24, 24), scale: .85f).Lamp(180, 220, "ffb070", .7f, 70);
                        }),
                        P(h.Stair, "A stair going down", 0, "floor_boards", new Rect(0, 170, 150, 101), "", p =>
                            p.Link("sp/bn_b", h.Door, 146, 236, E, "Back to the alley door").Link("sp/bn_d", h.Front, 30, 174, N, "Through to the cigar store")
                             .Flight(new Rect(28, 222, 84, 38), E, h.Hall, h.Stair, "wood")
                             .Put("barrels", 118, 190, 0, new Vector2(44, 26), scale: .8f).Put("wine_rack", 76, 184, 0, new Vector2(60, 14), scale: .8f).Lamp(124, 236, "ff9a5c", .7f, 80).Lamp(40, 200, "ffc27a", .5f, 70)),
                        P(h.Hall, h.Name, -1, "floor_brick", new Rect(0, 0, 210, 271), "speakeasy", p =>
                        {
                            p.Flight(new Rect(28, 222, 84, 38), E, h.Hall, h.Stair, "wood").Bar(98, 50, 5, "bn_bar", "Whitey Novotny")
                             .Put("bandstand", 176, 152).Put("piano", 181, 132, South, new Vector2(50, 34), z: 1).Table(34, 122).Table(34, 184, .7f).Table(98, 130, 1.4f).Table(98, 190, 2.2f)
                             .Put("palm", 194, 18, radius: 8f).Put("photo_wall", 150, 262, West).Put("curtain", 60, 8, 0, scale: .8f).Put("spittoon", 12, 92).Put("smoke", 70, 150, z: 11)
                             .Lamp(98, 42, "ffc77a", 1.1f, 150).Lamp(62, 160, "ffad6b", .85f, 130).Lamp(170, 150, "ff8f7c", 1f, 105).Lamp(16, 240, "ffb070", .5f, 60)
                             .Person("band/bn_piano", "", "patron_man", 181, 97, South).Person("bn_band", "Ollie Crewe", "clerk", 158, 192, West).Person("band/bn_bass", "", "worker", 190, 184, West)
                             .Spot("bn_band", "Talk to the clarinet", 138, 198, 22);
                        })
                    },
                    // ------------------------------ behind the hand laundry on Pruitt Street, from Kessler Street
                    "starchroom" => new[]
                    {
                        P(h.Door, "The laundry's side door", 0, "floor_tile", new Rect(0, 170, 64, 149), "", p =>
                        {
                            Way(new(0, 266), new(0, 238), W);
                            p.Door(W, 252).Link("sp/sr_a", h.Stair, 60, 214, E, "Through the hanging sheets")
                             .Person(h.Doorman, "Tiny", "rival", 44, 284, North).Spot(h.Doorman, "Talk to the man on the door", 40, 264, 24)
                             .Put("sacks", 20, 192, radius: 12f).Put("laundry_line", 36, 178, scale: .45f, z: 1).Lamp(32, 232, "fff0cf", .7f, 85);
                        }),
                        P(h.Stair, "The drying room", 0, "floor_boards", new Rect(64, 170, 256, 149), "boiler", p =>
                            p.Link("sp/sr_b", h.Door, 68, 214, W, "Back to the side door").Link("sp/sr_d", h.Front, 290, 174, N, "Through to the laundry")
                             .Flight(new Rect(100, 262, 110, 38), E, h.Hall, h.Stair, "wood")
                             .Put("laundry_line", 150, 196, z: 1).Put("laundry_line", 170, 226, West, z: 1).Put("wash_tubs", 284, 298, West, new Vector2(56, 20)).Put("sacks", 250, 196, radius: 12f)
                             .Lamp(120, 214, "ffd9a0", .6f, 95).Lamp(236, 280, "ffb070", .8f, 90)),
                        P(h.Hall, h.Name, -1, "floor_parquet", new Rect(0, 0, 320, 319), "speakeasy", p =>
                        {
                            p.Flight(new Rect(100, 262, 110, 38), E, h.Hall, h.Stair, "wood").Bar(106, 50, 6, "sr_bar", "Dot Lacey", "patron_woman")
                             .Put("bandstand", 270, 130, scale: 1.35f).Put("piano", 277, 88, South, new Vector2(50, 34), z: 1).Put("drum_kit", 272, 166, West, radius: 15f, z: 1)
                             .Table(32, 122).Table(32, 178, .5f).Table(30, 234, 1.1f).Table(84, 226, 2f).Table(252, 284, .4f).Table(296, 240, 1.6f).Put("palm", 302, 300, radius: 8f).Put("palm", 18, 90, radius: 8f)
                             .Put("curtain", 250, 8).Put("curtain", 296, 8, scale: .7f).Put("wall_prints", 18, 150, North, scale: .8f).Put("smoke", 70, 180, z: 11).Put("smoke", 210, 230, z: 11)
                             .Lamp(106, 42, "ffc77a", 1.15f, 160).Lamp(50, 190, "ffbd80", .9f, 140).Lamp(170, 150, "ffd9b0", .8f, 150).Lamp(262, 130, "ff9e8c", 1.1f, 130).Lamp(270, 262, "ffbd80", .8f, 110)
                             .Person("band/sr_piano", "", "clerk", 277, 53, South).Person("band/sr_drums", "", "patron_man", 298, 166, West).Person("band/sr_bass", "", "worker", 262, 128, West)
                             .Person("sr_band", "Cass Whitlow", "patron_man", 240, 168, West).Person("band/sr_sax", "", "clerk", 240, 98, West).Spot("sr_band", "Talk to the trumpet", 218, 170, 22);
                        })
                    },
                    // ------------------------------ over the billiard parlor on Marlowe Avenue, from Dorsey Street
                    "topcushion" => new[]
                    {
                        P(h.Door, "A side door", 0, "floor_boards", new Rect(440, 200, 89, 104), "", p =>
                        {
                            Way(new(529, 238), new(529, 266), E);
                            p.Door(E, 252).Link("sp/tc_a", h.Stair, 444, 236, W, "The door at the end of the hall")
                             .Person(h.Doorman, "Mickey the Cue", "rival", 462, 284, North).Spot(h.Doorman, "Talk to the man on the door", 470, 264, 24)
                             .Put("cue_rack", 486, 210, scale: .8f).Put("radiator", 504, 292, West).Lamp(486, 250, "ffc890", .75f, 90);
                        }),
                        P(h.Stair, "The back stairs", 0, "floor_boards", new Rect(54, 200, 386, 104), "house", p =>
                            p.Link("sp/tc_b", h.Door, 436, 236, E, "Back to the side door").Link("sp/tc_d", h.Front, 90, 204, N, "Through to the billiard parlor")
                             .Flight(new Rect(150, 248, 110, 38), E, h.Stair, h.Hall, "carpet")
                             .Put("billiard_table", 350, 272, 0, new Vector2(96, 56), scale: .8f).Put("photo_wall", 300, 210).Put("spittoon", 72, 290).Put("steamer_trunk", 76, 280, 0, new Vector2(30, 18))
                             .Lamp(390, 232, "ffc890", .6f, 90).Lamp(220, 222, "ffb070", .5f, 90).Lamp(110, 256, "ffd0a0", .7f, 85)),
                        P(h.Hall, h.Name, 1, "floor_parquet", new Rect(0, 0, 529, 304), "speakeasy", p =>
                        {
                            p.Flight(new Rect(150, 248, 110, 38), E, h.Stair, h.Hall, "carpet").Bar(112, 50, 6, "tc_bar", "Hal Brandt")
                             .Put("bandstand", 474, 130, scale: 1.5f).Put("piano", 482, 84, South, new Vector2(50, 34), z: 1).Put("drum_kit", 476, 178, West, radius: 15f, z: 1)
                             .Table(36, 122).Table(36, 182, .6f).Table(36, 246, 1.2f).Table(104, 134, 1.8f).Table(104, 200, 2.4f).Table(172, 162, .9f).Table(240, 40, .3f).Table(306, 40, 1.5f)
                             .Table(322, 268, .8f).Table(384, 268, 2.1f).Table(446, 268, 1.1f).Put("palm", 510, 286, radius: 8f).Put("palm", 18, 286, radius: 8f).Put("palm", 388, 22, radius: 8f)
                             .Put("curtain", 250, 8).Put("curtain", 330, 8).Put("curtain", 450, 8).Put("rug", 104, 168, z: -1).Put("smoke", 150, 130, z: 11).Put("smoke", 330, 210, z: 11)
                             .Lamp(112, 42, "ffc77a", 1.15f, 165).Lamp(70, 180, "ffbd80", .95f, 150).Lamp(250, 110, "ffd9b0", .8f, 170).Lamp(370, 150, "d8b8ff", .8f, 170).Lamp(466, 130, "ff9e8c", 1.15f, 150).Lamp(390, 262, "ffbd80", .85f, 130).Lamp(210, 226, "ffbd80", .5f, 90)
                             .Person("band/tc_piano", "", "clerk", 482, 49, South).Person("band/tc_drums", "", "patron_man", 502, 178, West).Person("band/tc_bass", "", "worker", 466, 130, West)
                             .Person("tc_band", "Lester Boone", "croupier", 430, 130, West).Person("band/tc_trumpet", "", "patron_man", 436, 176, West).Person("band/tc_sax", "", "clerk", 436, 88, West).Spot("tc_band", "Talk to the bandleader", 408, 132, 22);
                        })
                    },
                    // ------------------------------ under the florist's on Lake Street, from Wharf Street
                    _ => new[]
                    {
                        P(h.Door, "The florist's side door", 0, "floor_tile", new Rect(0, 0, 70, 176), "", p =>
                        {
                            Way(new(0, 104), new(0, 76), W);
                            p.Door(W, 90).Link("sp/hh_a", h.Stair, 66, 130, E, "Through the cold-room door")
                             .Person(h.Doorman, "Mr. Pym", "croupier", 48, 56, South).Spot(h.Doorman, "Talk to the gentleman", 42, 78, 24)
                             .Put("palm", 18, 22, radius: 8f).Put("palm", 18, 156, radius: 8f).Lamp(36, 96, "e0ffe0", .7f, 95);
                        }),
                        P(h.Stair, "The cold room", 0, "floor_tile", new Rect(70, 0, 279, 176), "", p =>
                            p.Link("sp/hh_b", h.Door, 74, 130, W, "Back to the side door").Link("sp/hh_d", h.Front, 300, 172, S, "Through to the flower shop")
                             .Flight(new Rect(120, 20, 110, 38), E, h.Hall, h.Stair, "carpet")
                             .Put("palm", 100, 162, radius: 8f).Put("palm", 140, 162, radius: 8f).Put("palm", 180, 162, radius: 8f).Put("palm", 328, 24, radius: 8f).Put("produce", 250, 160, West, new Vector2(60, 22)).Put("sideboard", 320, 90, South, new Vector2(52, 18))
                             .Lamp(130, 110, "d8ffe8", .6f, 110).Lamp(260, 60, "ffd9a0", .7f, 100)),
                        P(h.Hall, h.Name, -1, "floor_carpet", new Rect(0, 0, 349, 346), "speakeasy", p =>
                        {
                            p.Flight(new Rect(120, 20, 110, 38), E, h.Hall, h.Stair, "carpet")
                             .Put("back_bar", 112, 330, West, new Vector2(180, 18)).Put("bar_counter", 112, 296, West, new Vector2(180, 24))
                             .Person("hh_bar", "Marcel", "bartender", 104, 313, North).Spot("hh_bar", "Talk to the barman", 104, 262, 30)
                             .Put("bandstand", 306, 190, scale: 1.2f).Put("piano", 312, 158, South, new Vector2(50, 34), z: 1)
                             .Table(40, 96).Table(40, 158, .6f).Table(40, 220, 1.2f).Table(112, 112, 1.8f).Table(112, 186, 2.4f).Table(184, 92, .3f).Table(250, 86, 1.5f).Table(316, 60, .9f).Table(234, 296, .8f).Table(300, 300, 2.1f)
                             .Put("palm", 22, 30, radius: 8f).Put("palm", 90, 24, radius: 8f).Put("palm", 252, 24, radius: 8f).Put("palm", 330, 268, radius: 8f).Put("palm", 18, 258, radius: 8f).Put("palm", 214, 326, radius: 8f)
                             .Put("curtain", 290, 8).Put("rug", 76, 148, z: -1, scale: 1.4f).Put("smoke", 80, 190, z: 11)
                             .Lamp(112, 290, "ffd9a0", 1.05f, 150).Lamp(70, 150, "ffc890", .9f, 150).Lamp(200, 110, "c8ffd8", .6f, 140).Lamp(296, 190, "ffb8a8", 1.05f, 125).Lamp(280, 80, "ffc890", .8f, 120).Lamp(270, 290, "ffc890", .75f, 110).Lamp(84, 46, "ffd9a0", .6f, 80)
                             .Person("band/hh_piano", "", "patron_man", 312, 123, South).Person("band/hh_bass", "", "clerk", 304, 212, West).Person("hh_band", "Vera Lund", "singer", 270, 182, West).Person("band/hh_sax", "", "clerk", 282, 232, West)
                             .Spot("hh_band", "Talk to the singer", 246, 186, 22);
                            for (int i = 0; i < 6; i++) p.Put("stool", 43 + 27.6f * i, 273);
                        })
                    }
                };
                // and by the business in front, for those who know it
                switch (h.Id)
                {
                    case "backnumber": Into("sp/bn_c", h.Stair, 30, 166, S, "The door marked STOCK"); break;
                    case "starchroom": Into("sp/sr_c", h.Stair, 290, 166, S, "Behind the counter, through the sheets"); break;
                    case "topcushion": Into("sp/tc_c", h.Stair, 90, 196, S, "The door marked NO ADMITTANCE"); break;
                    default: Into("sp/hh_c", h.Stair, 300, 180, N, "The cold-room door"); break;
                }
                d.interiors = d.interiors.Concat(rooms).ToArray();
            }
        }

        /// <summary>Once the streets lie where they will: a small lamp by each door, last in the city's list of props.</summary>
        public static PropData[] Lanterns(DistrictData a)
        {
            var list = new List<PropData>();
            foreach (var h in All)
            {
                var hall = a.interiors.FirstOrDefault(r => r.id == h.Hall);
                if (hall == null) continue;
                Vector2 corner = hall.building_rect.position;
                h.Stage += corner; h.Entrance += corner;
                Vector2 along = Simulation.MapMath.Orthogonal(h.Out);
                list.Add(new PropData { kind = "props/lantern", pos = h.Entrance + h.Out * 7f + along * 24f, rot = 0, light = new Color(1f, .5f, .28f) });
            }
            return list.ToArray();
        }
    }
}
