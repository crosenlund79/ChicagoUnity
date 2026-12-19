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
    /// (U006: the Bohemia, once the third of them, has floors now: Storeys.)
    ///
    /// Places are given from the building's north-west corner.
    /// </summary>
    public static class Refit
    {
        public const string RopedStairs = "stairs/roped";

        public static void Apply(DistrictData[] districts)
        {
            foreach (var d in districts)
            {
                foreach (var r in d.interiors)
                    switch (r.id)
                    {
                        case "back_room": BackRoom(r); break;
                        case "copper_owl": Owl(r); break;
                    }
                foreach (var r in d.interiors) if (r.id == "paradise") Ballroom(r);   // U010.5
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
            /// <summary>U010.5: one of the band.</summary>
            public void Player(string id, string look, float x, float y, float facing) => r.people = r.people.Append(new OccupantData { id = id, name = "", look = "characters/" + look, pos = At(x, y), facing = facing }).ToArray();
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
            p.Put("piano", 246, 84, North, new Vector2(50, 34), z: 1);   // U010.5: its keys toward the room, for the man who plays it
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
            p.Player("band/owl_piano", "patron_man", 246, 119, North);
            p.Player("band/owl_bass", "worker", 264, 150, West);
            p.Player("band/owl_trumpet", "clerk", 224, 108, West);
            p.Spot("augie", 89, 84, 34);
            p.Spot("rourke", 190, 214, 26);
            p.Spot("bird", 192, 168, 22);
            p.Done();
        }

        /// <summary>U010.5: the Paradise's band on its stand, round the leader who was there alone.</summary>
        static void Ballroom(InteriorData r)
        {
            Vector2 c = r.building_rect.position;
            var band = new (string id, string look, float x, float y, float facing)[]
            {
                ("band/par_piano", "patron_man", 195, 40, 0), ("band/par_bass", "worker", 262, 34, South), ("band/par_sax", "clerk", 278, 66, South),
                ("band/par_trumpet", "patron_man", 340, 66, South), ("band/par_drums", "clerk", 352, 24, South)
            };
            r.people = r.people.Concat(band.Select(b => new OccupantData { id = b.id, name = "", look = "characters/" + b.look, pos = c + new Vector2(b.x, b.y), facing = b.facing })).ToArray();
            r.furniture = r.furniture.Append(new FurnitureData { kind = "interiors/drum_kit", pos = c + new Vector2(352, 50), rot = South, z = 1 }).ToArray();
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
