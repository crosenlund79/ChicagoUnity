using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U011: the new places, read from Data/venues.txt (its head says how): where each is, how it is furnished, who is in it
    /// and when, what it is for and how Danny comes to know of it. They take the ground floors of houses the city had, in
    /// place of the ordinary room there; each on the original's layout, before Widening moves anything.
    /// Tools/city/venues.py reads the same file, checks it and draws it.
    /// </summary>
    public static class Venues
    {
        public class Who { public string Id, Look, When; public Vector2 At; public string Face; public float Reach = 34f; public float From, To = 24; }
        public class Venue
        {
            public string Id, Name, Quarter, Floor, Sound, Icon, Found, Kind, About = "", Shut = "", For = "", Links = "", Pocket = "", Light = "ffd9a0";
            public int Building, Door, Line;
            public int? New;
            public Vector2 Size;
            public float From, To, Glow = .8f;
            public List<string[]> Things = new(), Walls = new(), Spots = new();
            public List<Who> People = new();
            /// <summary>Is the door open at this hour of the day?</summary>
            public bool Open(float hour) => Within(hour, From, To);
        }

        public static readonly List<Venue> All = new();
        static readonly Dictionary<string, Venue> byId = new();
        static readonly Dictionary<string, Who> whos = new();
        public static Venue Of(string id) => id != null && byId.TryGetValue(id, out var v) ? v : null;

        static bool Within(float hour, float from, float to) => hour >= from && hour < to || hour + 24 >= from && hour + 24 < to;

        /// <summary>Is this one of the people of the new places, and not in this room at this minute?</summary>
        public static bool Out(string id, float minute, Rackets r) => whos.TryGetValue(id, out var w) && !(Within(minute / 60f % 24f, w.From, w.To) && Affairs.Holds(w.When, r, minute));

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector2 V(string s) { var p = s.Split(','); return new Vector2(F(p[0]), F(p[1])); }
        static (float, float) Span(string s) { var p = s.Split('-'); return (F(p[0]), F(p[1])); }

        static void Read(string text)
        {
            All.Clear(); byId.Clear(); whos.Clear();
            Venue v = null;
            int n = 0;
            foreach (var raw in text.Split('\n'))
            {
                n++;
                string line = raw.Trim();
                if (line.Length < 2 || line[0] == '#') continue;
                string rest = line.Substring(1).Trim();
                switch (line[0])
                {
                    case '&':
                    {
                        var c = rest.Split('|').Select(x => x.Trim()).ToArray();
                        string[] where = c[2].Split(' '), size = c[3].Split(' ', 'x');
                        var (from, to) = Span(c[7]);
                        All.Add(v = new Venue
                        {
                            Id = c[0], Name = c[1], Quarter = where[0], Building = int.Parse(where[1]), New = where.Length > 3 ? int.Parse(where[3]) : null, Size = new Vector2(F(size[0]), F(size[1])), Door = int.Parse(size[2]),
                            Floor = c[4], Sound = c[5] == "-" ? "" : c[5], Icon = c[6], From = from, To = to, Found = c[8], Kind = c[9], Line = n
                        });
                        byId[v.Id] = v;
                        break;
                    }
                    case 'd': v.About = rest; break;
                    case 'x': v.Shut = rest; break;
                    case 'w': v.For = rest; break;
                    case 'c': v.Links = rest; break;
                    case 'i': v.Pocket = rest; break;
                    case 't': { var c = rest.Split(' '); v.Light = c[0]; v.Glow = F(c[1]); break; }
                    case 'f': v.Things.AddRange(rest.Split(';').Select(x => x.Trim().Split(' '))); break;
                    case 'v': v.Walls.Add(rest.Split(' ')); break;
                    case 's': v.Spots.Add(rest.Split(new[] { ' ' }, 4)); break;
                    case 'p':
                    {
                        var c = rest.Split('|').Select(x => x.Trim()).ToArray();
                        var a = c[0].Split(' ');
                        var w = new Who { Id = a[0], Look = a[1], At = V(a[2]), Face = a[3], When = c.Length > 2 ? c[2] : "" };
                        if (a.Length > 4) w.Reach = F(a[4]);
                        if (c.Length > 1 && c[1] != "") (w.From, w.To) = Span(c[1]); else (w.From, w.To) = (0, 24);
                        v.People.Add(w);
                        whos[w.Id] = w;
                        break;
                    }
                }
            }
        }

        // what can be walked over or past, and what is round; everything else is a box of its own size (Tools/city/venues.py has the same lists)
        static readonly HashSet<string> Flat = new(("chair stool rug portrait photo_wall wall_prints noticeboard coat_rack spittoon curtain tall_clock telephone typewriter wall_map smoke chandelier clocks charter paper_stack radiator "
            + "radio microphone mailboxes cue_rack hand_truck backdrop chalkboard candles").Split(' '));
        static readonly Dictionary<string, float> Round = new()
        {
            ["table_club"] = 17, ["card_table"] = 18, ["poker_table"] = 28, ["chess_table"] = 14, ["crystal_table"] = 17, ["mannequin"] = 7, ["punch_bag"] = 8, ["vat"] = 24, ["pump"] = 10, ["side_table"] = 10, ["palm"] = 8, ["flowers"] = 10,
            ["camera_stand"] = 8, ["column"] = 11, ["potbelly"] = 11, ["barber_chair"] = 11, ["flag_stand"] = 6, ["mop_bucket"] = 6, ["water_cooler"] = 8, ["lectern"] = 12, ["armchair"] = 9, ["sacks"] = 13, ["drum_kit"] = 15
        };

        static int Height(string kind) => kind switch { "smoke" or "chandelier" => 11, "rug" => -1, "typewriter" or "telephone" or "paper_stack" or "radio" => 1, _ => 0 };

        public static void Apply(DistrictData[] districts)
        {
            Read(CityFiles.Text("venues"));
            foreach (var v in All)
            {
                var d = districts.First(x => x.id == v.Quarter);
                Affairs.Script.PlaceNames[v.Id] = (v.Name, d.name);
                d.interiors = d.interiors.Append(Build(v, d)).ToArray();
            }
            Affairs.Script.Read(CityFiles.Text("affairs"));
            Quests.Script.Read(CityFiles.Text("quests"));   // U013
            foreach (var id in whos.Keys) if (Conversations.Names.TryGetValue(Conversations.Self(id), out var self)) Conversations.Names[id] = self;
            foreach (var d in districts) foreach (var r in d.interiors) foreach (var s in r.spots)
                if (s.prompt == "" && Conversations.Names.TryGetValue(Conversations.Self(s.id), out var name)) s.prompt = "Talk to " + (name.StartsWith("A ") || name.StartsWith("The ") ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name);
        }

        static InteriorData Build(Venue v, DistrictData d)
        {
            var b = d.buildings[v.Building];
            Rect house = b.rect;
            bool south = b.front.y > 0;
            float way;
            if (v.New is { } at)
            {
                way = at;
                float y = south ? house.yMax : house.yMin;
                b.doorways = (b.doorways ?? new DoorwayData[0]).Append(new DoorwayData { a = new Vector2(house.x + way - 14, y), b = new Vector2(house.x + way + 14, y), n = b.front, lit = true }).ToArray();
            }
            else
            {
                var old = b.doorways.First(w => w.n.x == 0);
                way = (old.a.x + old.b.x) * .5f - house.x;
            }
            // the room stands with its street wall in the street's: for a house that looks north it is turned about
            float left = house.x + (south ? way - v.Door : way - v.Size.x + v.Door);
            var room = new Rect(left, south ? house.yMax - v.Size.y : house.yMin, v.Size.x, v.Size.y);
            Vector2 At(Vector2 p) => south ? room.position + p : room.position + v.Size - p;
            float turned = south ? 0 : Mathf.PI;
            static float Side(string s) => s switch { "e" => Mathf.PI * .5f, "s" => Mathf.PI, "w" => -Mathf.PI * .5f, _ => 0 };
            static Vector2 Dir(string s) => s switch { "e" => Vector2.right, "s" => Vector2.up, "w" => Vector2.left, _ => Vector2.down };

            var things = new List<FurnitureData>();
            foreach (var t in v.Things)
            {
                var f = new FurnitureData { kind = "interiors/" + t[0], pos = At(V(t[1])), rot = turned + (t.Length > 2 ? Side(t[2]) : 0), z = Height(t[0]) };
                if (Round.TryGetValue(t[0], out float r)) f.radius = r;
                else if (!Flat.Contains(t[0])) f.box = Vector2.Max(f.Size - Vector2.one * 2f, Vector2.one * 4f);
                things.Add(f);
            }
            var people = new List<OccupantData>();
            var spots = new List<SpotData>();
            foreach (var w in v.People)
            {
                Vector2 pos = At(w.At), dir = Dir(w.Face) * (south ? 1 : -1);
                people.Add(new OccupantData { id = w.Id, name = "", look = "characters/" + w.Look, pos = pos, facing = Mathf.Atan2(dir.y, dir.x) });
                spots.Add(new SpotData { id = w.Id, prompt = "", pos = pos + dir * w.Reach, radius = 28f });
            }
            foreach (var s in v.Spots) spots.Add(new SpotData { id = s[0], prompt = s[3], pos = At(V(s[1])), radius = F(s[2]) });
            // the light: as many lamps as the floor wants
            var lamps = new List<RoomLampData>();
            int nx = Mathf.Max(1, Mathf.RoundToInt(v.Size.x / 150f)), ny = Mathf.Max(1, Mathf.RoundToInt(v.Size.y / 130f));
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
                lamps.Add(new RoomLampData { pos = room.position + new Vector2((i + .5f) / nx * v.Size.x, (j + .5f) / ny * v.Size.y), color = UiKit.Hex(v.Light), energy = v.Glow, radius = Mathf.Max(v.Size.x / nx, v.Size.y / ny) * .95f });

            // the ordinary room that was here is gone; one with no room behind it, if this is its door
            d.rooms = d.rooms.Where(r => r.index != v.Building || (r.plan != null ? !r.plan.room.Overlaps(room) : v.New != null && Mathf.Abs(r.entrance.x - house.x - way) > 30f)).ToArray();
            // its name over the street, for those who want to be found
            string sign = "signs/v_" + v.Id;
            if (Art.Has(sign))
            {
                Vector2 size = Art.Size(sign);
                var over = new Vector2(Mathf.Clamp(house.x + way, house.xMin + size.x * .5f + 12f, house.xMax - size.x * .5f - 12f), south ? house.yMax - 42f : house.yMin + 42f);
                var lie = new Rect(over - size * .5f, size);
                b.items = (b.items ?? new RoofItemData[0]).Where(i => !Map.Grow(lie, 2f).Overlaps(new Rect(i.pos - i.size * .5f, i.size))).Append(new RoofItemData { tex = sign, lit = "", pos = over, size = size }).ToArray();
            }
            return new InteriorData
            {
                id = v.Id, name = v.Name, marker = "", building = v.Building, level = 0, building_rect = house, room = room, floor = "interiors/floor_" + v.Floor, sound = v.Sound,
                doors = new[] { new DoorData { side = new Vector2(0, south ? 1 : -1), at = house.x + way, width = 28f } },
                partitions = v.Walls.Select(w =>
                {
                    Vector2 a = V(w[0]), c = V(w[1]), g = a.y == c.y ? new Vector2(F(w[2]), a.y) : new Vector2(a.x, F(w[2]));
                    Vector2 p = Vector2.Min(At(a), At(c)), q = Vector2.Max(At(a), At(c));
                    return new PartitionData { a = p, b = q, door_at = a.y == c.y ? At(g).x : At(g).y };
                }).ToArray(),
                furniture = things.ToArray(), lamps = lamps.ToArray(), people = people.ToArray(), spots = spots.ToArray()
            };
        }
    }
}
