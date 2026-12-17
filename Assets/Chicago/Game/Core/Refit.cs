using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U005: rooms given more floor, worked on the original's plans as they load and before Widening moves anything. The wider
    /// streets and larger cars left the original's smallest rooms looking like cupboards, and two of them used little more
    /// than half of the building they stand in. Those two take the whole depth of their buildings; the Copper Owl, which
    /// fills its building already, is set out again round an open floor. No building, door or person is added or taken
    /// away: every spot and everybody in a room keeps their name, so talk, missions and saves go on as they were.
    ///
    /// Places are given from the building's north-west corner.
    /// </summary>
    public static class Refit
    {
        public const string RopedStairs = "stairs/roped";
        /// <summary>Where Danny stands when he has gone up or come down the Bohemia's stairs, from the room's corner.</summary>
        public static readonly Vector2 Landing = new(76, 206), Foot = new(76, 80);

        public static void Apply(DistrictData[] districts)
        {
            foreach (var d in districts)
            {
                foreach (var r in d.interiors)
                    switch (r.id)
                    {
                        case "back_room": BackRoom(r); break;
                        case "copper_owl": Owl(r); break;
                        case "bohemia": Bohemia(r); break;
                        case "bohemia_upstairs": BohemiaUpstairs(r); break;
                    }
                foreach (var r in d.interiors) Roped(r);
                if (d.rooms != null) foreach (var r in d.rooms) if (r.plan != null) Roped(r.plan);
            }
        }

        /// <summary>A plan being set out: places from its own corner.</summary>
        class Plan
        {
            readonly InteriorData r;
            readonly List<FurnitureData> things = new();
            readonly List<RoomLampData> lamps = new();
            readonly List<PartitionData> walls = new();
            public Plan(InteriorData r) => this.r = r;
            Vector2 At(float x, float y) => r.building_rect.position + new Vector2(x, y);

            public void Put(string kind, float x, float y, float rot = 0, Vector2? box = null, float? radius = null, int z = 0, float scale = 1f) =>
                things.Add(new FurnitureData { kind = "interiors/" + kind, pos = At(x, y), rot = rot, box = box, radius = radius, z = z, scale = scale });
            public void Lamp(float x, float y, string color, float energy, float radius) => lamps.Add(new RoomLampData { pos = At(x, y), color = UiKit.Hex(color), energy = energy, radius = radius });
            public void Wall(float ax, float ay, float bx, float by, float? door = null, float width = 30f, float? shut = null)
            {
                bool across = Mathf.Abs(ay - by) < .01f;
                float from = across ? r.building_rect.x : r.building_rect.y;
                walls.Add(new PartitionData { a = At(ax, ay), b = At(bx, by), door_at = door + from, shut_at = shut + from, door_width = width });
            }
            public void Person(string id, float x, float y, float facing) { var p = r.people.First(o => o.id == id); p.pos = At(x, y); p.facing = facing; }
            public void Spot(string id, float x, float y, float radius) { var s = r.spots.First(o => o.id == id); s.pos = At(x, y); s.radius = radius; }
            public void Done()
            {
                r.room = r.building_rect;
                r.furniture = things.ToArray();
                r.lamps = lamps.ToArray();
                r.partitions = walls.ToArray();
            }
        }

        const float North = -Mathf.PI * .5f, South = Mathf.PI * .5f, West = Mathf.PI;

        /// <summary>170 x 271 in place of 170 x 150: the game has the south half to itself, two more tables stand by the north wall, and the way from the Owl to the gaming room runs clear between them.</summary>
        static void BackRoom(InteriorData r)
        {
            var p = new Plan(r);
            p.Put("poker_table", 84, 192, radius: 28f);
            p.Put("chair", 84, 236, West);
            p.Put("chair", 40, 192, North);
            p.Put("chair", 84, 148);
            p.Put("chair", 128, 192, South);
            p.Put("card_table", 46, 42, radius: 18f, scale: 1.35f);
            p.Put("card_table", 124, 42, radius: 18f, scale: 1.35f);
            p.Put("sideboard", 36, 252, 0, new Vector2(50, 18), scale: .9f);
            p.Put("coat_rack", 154, 132, radius: 6f);
            p.Put("palm", 154, 252, radius: 8f);
            p.Put("spittoon", 22, 130);
            p.Put("smoke", 90, 188, z: 11);
            p.Lamp(84, 192, "dbffb8", 1.2f, 135f);
            p.Lamp(46, 42, "ffd9a0", .85f, 80f);
            p.Lamp(124, 42, "ffd9a0", .85f, 80f);
            p.Lamp(84, 105, "ffad6b", .4f, 90f);
            p.Person("irv", 40, 192, 0);
            p.Person("pete", 128, 192, West);
            foreach (var id in new[] { "red", "moe", "frankie" }) p.Person(id, 84, 148, South);
            p.Spot("poker", 84, 244, 26);
            p.Done();
        }

        /// <summary>The tables go to the walls: from the street door to the bar, the bandstand and the back room the floor is open.</summary>
        static void Owl(InteriorData r)
        {
            var p = new Plan(r);
            p.Put("back_bar", 98, 18, box: new Vector2(180, 18));
            p.Put("bar_counter", 98, 52, box: new Vector2(180, 24));
            for (int i = 0; i < 6; i++) p.Put("stool", 29 + 30 * i, 74);
            p.Put("bandstand", 242, 112);
            p.Put("piano", 246, 83, West, new Vector2(50, 34), z: 1);
            p.Put("microphone", 215, 140, z: 1);
            p.Put("table_club", 36, 152, radius: 17f);
            p.Put("table_club", 36, 226, .6f, radius: 17f);
            p.Put("table_club", 92, 232, 1.2f, radius: 17f);
            p.Put("table_club", 218, 226, 2.1f, radius: 17f);
            p.Put("palm", 14, 190, radius: 8f);
            p.Put("palm", 264, 178, radius: 8f);
            p.Lamp(98, 44, "ffc77a", 1.25f, 175f);
            p.Lamp(62, 190, "ffbd80", 1.05f, 160f);
            p.Lamp(165, 178, "ffbd80", .95f, 160f);
            p.Lamp(241, 132, "ff9e8c", 1f, 115f);
            p.Lamp(229, 165, "ffdbb3", 1.1f, 75f);
            p.Person("augie", 89, 34, South);
            p.Person("patron_a", 15, 156, 0);
            p.Person("patron_b", 57, 156, West);
            p.Person("rourke", 242, 238, 3.5416f);
            p.Person("bird", 233, 165, West);
            p.Spot("augie", 89, 84, 34);
            p.Spot("rourke", 190, 214, 26);
            p.Spot("bird", 192, 168, 22);
            p.Done();
        }

        /// <summary>340 x 248 in place of 340 x 170: a lobby with the stairs in sight of the door, a parlour with room to cross, Madame's office behind it.</summary>
        static void Bohemia(InteriorData r)
        {
            var p = new Plan(r);
            p.Wall(158, 0, 158, 248, 98, 36);
            p.Wall(206, 156, 340, 156);
            p.Wall(206, 156, 206, 248, 200, 32);
            // the lobby
            p.Put("stair_flight", 40, 146, West, new Vector2(42, 86), scale: 1.5f);
            p.Put("rug", 100, 76, South, z: -1);
            p.Put("desk", 112, 196, 0, new Vector2(68, 24));
            p.Put("bench", 120, 20, West, new Vector2(62, 12));
            p.Put("coat_rack", 20, 22, radius: 6f);
            p.Put("palm", 142, 46, radius: 8f);
            // the parlour
            p.Put("couch", 206, 22, 0, new Vector2(50, 14), scale: 1.1f);
            p.Put("side_table", 246, 22, radius: 10f);
            p.Put("piano", 300, 34, 0, new Vector2(40, 30));
            p.Put("rug", 236, 72, z: -1, scale: 1.25f);
            p.Put("table_club", 262, 118, radius: 17f);
            p.Put("chair", 240, 118, South);
            p.Put("chair", 284, 118, North);
            p.Put("armchair", 318, 84, North, radius: 9f);
            p.Put("radio", 180, 150, 0, new Vector2(14, 12));
            p.Put("palm", 178, 228, radius: 8f);
            p.Put("smoke", 264, 112, z: 11);
            // the office
            p.Put("desk", 282, 202, 0, new Vector2(64, 26));
            p.Put("safe", 320, 172, 0, new Vector2(18, 18));
            p.Put("filing_cabinet", 224, 172, 0, new Vector2(18, 14));
            p.Put("portrait", 282, 238);
            p.Lamp(90, 96, "ffc78c", .95f, 165f);
            p.Lamp(40, 92, "ffd9a0", .8f, 80f);
            p.Lamp(240, 84, "ff8f78", .95f, 165f);
            p.Lamp(282, 196, "ffd999", .75f, 95f);
            p.Lamp(182, 200, "ffa070", .45f, 70f);
            p.Person("gus", 112, 222, North);
            p.Person("odette", 282, 226, North);
            p.Person("lottie", 206, 24, South);
            p.Person("mae", 262, 36, 0);
            p.Person("clara", 240, 118, 0);
            p.Person("malloy", 284, 118, West);
            p.Spot("gus", 112, 168, 22);
            p.Spot("bohemia_up", 40, 82, 22);
            p.Spot("odette", 282, 176, 20);
            p.Spot("lottie", 206, 50, 18);
            p.Spot("mae", 258, 60, 16);
            p.Spot("clara", 232, 94, 18);
            p.Spot("malloy", 292, 94, 18);
            p.Done();
        }

        /// <summary>The stairs come up on a landing, and a corridor wide enough to pass somebody runs the length of the house.</summary>
        static void BohemiaUpstairs(InteriorData r)
        {
            var p = new Plan(r);
            foreach (float x in new[] { 104f, 182f, 260f }) { p.Wall(x, 0, x, 100); p.Wall(x, 144, x, 248); }
            p.Wall(104, 100, 182, 100, shut: 143);
            p.Wall(182, 100, 260, 100, shut: 221);
            p.Wall(260, 100, 340, 100, shut: 300);
            p.Wall(104, 144, 182, 144, 143, 28);
            p.Wall(182, 144, 260, 144, 221, 28);
            p.Wall(260, 144, 340, 144, shut: 300);
            p.Put("stair_flight", 40, 146, West, new Vector2(42, 86), scale: 1.5f);
            p.Put("palm", 18, 24, radius: 7f);
            p.Put("bench", 60, 20, West, new Vector2(56, 12), scale: .85f);
            p.Put("wall_prints", 221, 108);
            p.Put("bed", 130, 44, 0, new Vector2(32, 56)); p.Put("armchair", 164, 28); p.Put("side_table", 158, 64);
            p.Put("bed", 208, 44, 0, new Vector2(32, 56)); p.Put("rug", 236, 58, South, z: -1, scale: .8f); p.Put("wardrobe", 238, 18);
            p.Put("bed", 286, 44, 0, new Vector2(32, 56)); p.Put("wardrobe", 314, 18);
            p.Put("rug", 138, 196, z: -1, scale: .9f); p.Put("bed", 162, 206, 0, new Vector2(32, 56)); p.Put("wardrobe", 118, 226, South, new Vector2(24, 44)); p.Put("chair", 120, 176, South);
            p.Put("cabinet", 242, 226, 0, new Vector2(30, 24)); p.Put("sacks", 200, 226, radius: 11f); p.Put("stool", 220, 206);
            p.Put("bed", 318, 206, 0, new Vector2(32, 56)); p.Put("couch", 284, 230); p.Put("portrait", 300, 242);
            p.Lamp(56, 70, "ffae78", .7f, 115f);
            p.Lamp(52, 214, "ffd9a0", .75f, 80f);
            p.Lamp(150, 122, "ffae78", .6f, 90f);
            p.Lamp(270, 122, "ffae78", .6f, 90f);
            p.Lamp(143, 196, "ffcc99", .4f, 70f);
            p.Lamp(221, 196, "ffcc99", .35f, 65f);
            p.Spot("bohemia_room_1", 143, 116, 15);
            p.Spot("bohemia_room_2", 221, 116, 15);
            p.Spot("bohemia_room_3", 300, 113, 13);
            p.Spot("bohemia_room_6", 300, 131, 13);
            p.Spot("bohemia_down", 40, 212, 20);
            p.Done();
        }

        /// <summary>The wide stairs of a hallway have a rope across their foot. Danny can ask: he is told why not, instead of nothing.</summary>
        static void Roped(InteriorData r)
        {
            foreach (var f in r.furniture)
            {
                if (f.kind != "interiors/staircase" || r.spots.Any(s => (s.pos - f.pos).magnitude < 70f && s.prompt.Contains("stairs"))) continue;
                Vector2 foot = f.pos + Simulation.MapMath.Rotate(new Vector2(0, 46f), f.rot);
                if (!Map.Grow(r.room, -14f).Contains(foot)) foot = f.pos - Simulation.MapMath.Rotate(new Vector2(0, 46f), f.rot);
                if (!Map.Grow(r.room, -14f).Contains(foot)) foot = f.pos + new Vector2(f.pos.x < r.room.center.x ? 42f : -42f, 0);
                r.spots = r.spots.Append(new SpotData { id = RopedStairs, pos = foot, radius = 20f, prompt = "The stairs" }).ToArray();
                return;
            }
        }
    }
}
