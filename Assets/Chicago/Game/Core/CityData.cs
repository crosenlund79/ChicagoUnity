using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Chicago.Simulation;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Chicago
{
    // A district as data, exported from the original game (Data/*.json). Field names match the files.
    // The game plays on one of these too: the whole city, its five districts laid together (City.Join).
#pragma warning disable 0649
    public class DistrictData
    {
        public string name, id;
        public float lamp_energy = 1f;
        public Rect bounds, play_area;
        public StreetData[] streets;
        public AlleyData[] alleys;
        public Rect[] water, junctions, blocks;
        public LotData[] lots;
        public Vector2[][] quays, rails, walk_routes, drive_loops;
        public ExitData[] exits;
        public PropData[] props;
        public Vector2[] lamps, alley_lamps, steam_vents, crowd_keep_clear;
        public DecalData[] decals;
        public GrimeData[] grime;
        public WalkerData[] walkers, locals, day_locals;
        public DeliveryData[] deliveries, day_deliveries;
        public TrafficData[] traffic, extra_traffic, day_traffic;
        public ParkedData[] cars;
        public Vector2 spawn;
        public float spawn_facing;
        public InteriorData[] interiors;
        public BuildingData[] buildings;
        public GroundData[] ground;
        public ShadedMesh shadow_mesh, fog_feet;
        public float[] fog_cover;
        public LaneData[] crowd_lanes;
        public ChunkData[] crowd_chunks;
        /// <summary>For every point of every lane, laid end to end: the point of another quarter's lane one can cross over to, or -1.</summary>
        [JsonIgnore] public int[] crowd_turns;
        public CrowdDoorData[] crowd_doors;
        public FenceData[] fences;
        public LandmarkData[] landmarks;
        public SmokeData[] smoke;
        public LockedDoorData[] locked_doors;
        public RoomRecord[] rooms;
        public string[] local_talk;
        public Vector2[] el_line;
        /// <summary>U003: the beat cop's two ends of his beat, and the posts he keeps at their hours.</summary>
        public Vector2[] police_beat;
        public PostData[] police_posts;
    }

    /// <summary>A copper's post at an hour (game minutes): where he stands, what he faces, what he says to passers-by.</summary>
    public class PostData { public Vector2 pos, face; public float from, until; public string line; }

    /// <summary>A fence from a to b; boards unless it says chain or iron.</summary>
    public class FenceData { public Vector2 A, B; public string Kind = "boards"; }
    public class LandmarkData { public Vector2 pos; public string label; }
    public class SmokeData { public Vector2 pos; public float height; }
    public class LockedDoorData { public Vector2 pos; public string prompt, text, talk; }

    /// <summary>A street door of an ordinary building: who may go in and when, who is there, and the room behind it.</summary>
    public class RoomRecord
    {
        public string id, name, kind, template, access, day_access, closed, read, read_name, place;
        public int index, seed;
        public float[] hours, day;
        public Vector2 entrance;
        public PersonRecord[] occupants;
        public InteriorData plan;
        [JsonIgnore] public DistrictData District;

        static bool Within(float[] span, float minute)
        {
            if (span is not { Length: 2 }) return false;
            return (minute >= span[0] && minute < span[1]) || (minute + 1440f >= span[0] && minute + 1440f < span[1]) || (minute - 1440f >= span[0] && minute - 1440f < span[1]);
        }

        public bool ByDay(float minute) => Within(day, minute);

        /// <summary>Does this door open to Danny at this minute?</summary>
        public bool Opens(float minute)
        {
            if (string.IsNullOrEmpty(template) || plan == null) return false;
            if (ByDay(minute)) return day_access != "locked";
            return access != "locked" && (hours is not { Length: 2 } || Within(hours, minute));
        }
    }
    public class PersonRecord { public string name, role, hello; }

    public class StreetData { public string name; public bool avenue; public Rect rect; }
    public class AlleyData { public string name; public Rect rect; }
    public class LotData { public Rect rect; public string kind; }
    public class ExitData { public string to; public Rect rect; }
    public class PropData
    {
        public string kind;
        public Vector2 pos;
        public float rot, height;
        public Vector2? box;
        public float? radius;
        public Color? light;
        /// <summary>How large it is drawn, if not as its picture is (the railway's pieces, laid to fit the wider streets).</summary>
        public Vector2? size;
        public Vector2 Size => size ?? Art.Size(kind);
        /// <summary>Hangs over the street: Danny, or his car, can be under it.</summary>
        public bool Overhead => height > 0;
    }
    public class DecalData { public string kind; public Vector2 pos; public float rot, scale = 1f; }
    public class GrimeData { public int frame; public Vector2 pos; public float rot, scale; }
    public class WalkerData
    {
        public string look, kind, group;
        public int? route;
        public float at = .5f;
        public Vector2? pos;
        public float? face;
        public float[] hours;
        public string[] lines;
        public int? with;
    }
    public class DeliveryData { public string vehicle; public int paint; public Vector2 pos, door; public float rot; public float[] hours; public string[] looks, lines; }
    public class TrafficData { public string type; public int paint, loop, segment; public float at; public float[] hours; }
    public class ParkedData { public string type, owner; public int paint; public Vector2 pos; public float rot; }
    public class FaceData { public Vector2 a, b, n; public string tex, lit; public float u0; public float[] escapes; }
    public class RoofItemData { public string tex, lit; public Vector2 pos, size; public float rot, lift; }
    public class DoorwayData { public Vector2 a, b, n; public bool lit; }
    public class BuildingData
    {
        public Rect rect;
        public int storeys;
        public string facade, name, roof, label;
        public Vector2 front;
        public bool parapet;
        public Color tint;
        public FaceData[] faces;
        public RoofItemData[] items;
        public DoorwayData[] doorways;
        public float window_t;
    }
    public class GroundData { public string tex; public int z, mask, sub; public Color color; public float[] v, uv; public int[] i; }
    public class ShadedMesh { public float[] v, a; }
    public class LaneData { public Vector2[] points, inward; public bool alley; }
    public class ChunkData { public int lane, from, to; public Vector2 mid; public Dictionary<string, float> mix; public string zone; public bool alley; public float length; }
    public class CrowdDoorData { public Vector2 pos; public string template, name; public float[] hours; }

    public class InteriorData
    {
        public string id, name, marker, floor;
        public int building, level;
        public Rect building_rect, room;
        public bool is_home, stacked;
        public DoorData[] doors;
        public PartitionData[] partitions;
        public FurnitureData[] furniture;
        public RoomLampData[] lamps;
        public OccupantData[] people;
        public SpotData[] spots;
        // U006: buildings with floors in them (Storeys)
        /// <summary>Parts of the floor that are not this room's: a flat of its own, or walled off.</summary>
        public Rect[] voids = new Rect[0];
        /// <summary>The flights of stairs that begin or end here.</summary>
        public FlightData[] flights = new FlightData[0];
        /// <summary>Doors of people who do not ask Danny in: light under them, a voice behind.</summary>
        public QuietData[] quiet = new QuietData[0];
        /// <summary>Ways on that are shut for now: a tunnel, a steam main, a bricked-up arch.</summary>
        public LinkData[] links = new LinkData[0];
        public WindowData[] windows = new WindowData[0];
        /// <summary>What it sounds like: a bed of the Soundscape, or nothing.</summary>
        public string sound = "";
        /// <summary>U007: under the street, water running in a channel, a platform's edge.</summary>
        public ChannelData[] channels = new ChannelData[0];
        /// <summary>U007: the rails of an old freight tunnel, in pairs of ends.</summary>
        public Vector2[] rails = new Vector2[0];
    }
    public class ChannelData { public Rect rect; public string kind; }
    /// <summary>One flight, in the same place on the two floors it joins. Rise points the way that goes up.</summary>
    public class FlightData
    {
        public Rect rect;
        public Vector2 rise;
        public string lower, upper, style;
        public float Length => Mathf.Abs(rise.x) > .5f ? rect.width : rect.height;
        public Vector2 Foot => rect.center - rise * (Length * .5f);
        public Vector2 Head => rect.center + rise * (Length * .5f);
        /// <summary>How far up it somebody is: 0 at the foot, 1 at the head.</summary>
        public float Along(Vector2 p) => Vector2.Dot(p - Foot, rise) / Length;
    }
    public class QuietData { public string id, name; public Vector2 pos, side; public float width = 26f; public bool lit; public string[] lines, sounds; }
    /// <summary>Kind says what it belongs to (maintenance, freight, smuggling ...); to is the room beyond, once there is one.</summary>
    public class LinkData
    {
        public string id, kind, to, prompt, text; public Vector2 pos, side;
        /// <summary>U007: a ladder's other end, up in the street (to is "street"), and which way he faces there.</summary>
        public Vector2? @out; public float face;
    }
    public class WindowData { public Vector2 side; public float at, width; }
    /// <summary>Arch (U007): a way between two tunnels, with no door in it.</summary>
    public class DoorData { public Vector2 side; public float at, width; public bool inner, arch; }
    public class PartitionData { public Vector2 a, b; public float? door_at, shut_at; public float door_width = 28f; }
    public class FurnitureData { public string kind; public Vector2 pos; public float rot; public Vector2? box; public float? radius; public int z; public float scale = 1f; public Vector2 Size => Art.Size(kind) * scale; }
    public class RoomLampData { public Vector2 pos; public Color color; public float energy, radius; }
    public class OccupantData { public string id, name, look; public Vector2 pos; public float facing; }
    public class SpotData { public string id, prompt; public Vector2 pos; public float radius; }

    public class VehicleData
    {
        public string id;
        public string[] paints;
        public Vector2 size, collision, wheel_size;
        public Vector2[] headlights, taillights;
        public float front_axle_x, wheel_half_track, engine_pitch, collision_chamfer;
        public DrivingParams @params;
    }
    public class SpriteSpec { public string kind; public Vector2 template_size, display_size; public float tile_world_size, strip_width, cell_world; public int frames, cols; }
    public class AppearanceData { public Dictionary<string, string[]> by_look; }
#pragma warning restore 0649

    /// <summary>The five districts as one city. Riverside comes first, so that its cars and people keep their old numbers.</summary>
    public class City
    {
        public static readonly string[] Order = { "riverside", "halloran", "yards", "market", "terrace" };

        public DistrictData[] Districts;
        /// <summary>Everything together, every index pointing into the joined lists.</summary>
        public DistrictData All;
        /// <summary>For every lamp and building of the joined lists, the district it stands in.</summary>
        public int[] LampOf, BuildingOf;

        public DistrictData Riverside => Districts[0];

        public DistrictData At(Vector2 p)
        {
            foreach (var d in Districts) if (d.play_area.Contains(p)) return d;
            DistrictData best = null;
            float bestD = float.MaxValue;
            foreach (var d in Districts)
            {
                float far = MapMath.Distance(d.bounds, p);
                if (far < bestD) { bestD = far; best = d; }
            }
            return best;
        }

        public static City Load()
        {
            // the files are read here, taken apart on other threads
            var tasks = new Task<DistrictData>[Order.Length];
            for (int i = 0; i < Order.Length; i++)
            {
                string text = CityFiles.Text(Order[i]);
                tasks[i] = Task.Run(() => CityFiles.Parse<DistrictData>(text));
            }
            Task.WaitAll(tasks);
            var districts = Array.ConvertAll(tasks, t => t.Result);
            // U002.5: wider streets and pavements, worked on the original layout before anything else reads it
            Storeys.Apply(districts);   // U006: the buildings with floors in them
            Refit.Apply(districts);
            Speakeasies.Apply(districts);   // U010.5: behind, under and over other businesses
            Venues.Apply(districts);   // U011: the new places, in houses that had nothing much in them
            Cemetery.Apply(districts);   // U008: Greenlawn, at the Terrace's western edge
            Viaducts.Apply(districts);   // U008: Dorsey and Kessler Streets go under the railway, as Wharf Street does
            Widening.Prepare(districts);
            Parallel.ForEach(districts, Widening.Apply);
            Cemetery.Placed();
            HarborMap.Apply(districts);   // U009: the harbor, where the finished streets left room for it
            return new City(districts);
        }

        City(DistrictData[] districts)
        {
            Districts = districts;
            var a = All = new DistrictData { id = "chicago", name = CityIdentity.City, spawn = Riverside.spawn, spawn_facing = Riverside.spawn_facing };
            int buildings = 0, loops = 0, routes = 0, lanes = 0, locals = 0, dayLocals = 0;
            var lampOf = new List<int>();
            var buildingOf = new List<int>();
            for (int i = 0; i < districts.Length; i++)
            {
                var d = districts[i];
                a.bounds = i == 0 ? d.bounds : Join(a.bounds, d.bounds);
                a.play_area = i == 0 ? d.play_area : Join(a.play_area, d.play_area);
                for (int k = 0; k < d.ground.Length; k++) d.ground[k].sub = k;
                // a quarter's fog reaches a little past its border: two layers there would show as a band
                for (int k = 0; k < d.fog_cover.Length; k += 2)
                {
                    d.fog_cover[k] = Mathf.Clamp(d.fog_cover[k], d.bounds.xMin, d.bounds.xMax);
                    d.fog_cover[k + 1] = Mathf.Clamp(d.fog_cover[k + 1], d.bounds.yMin, d.bounds.yMax);
                }
                foreach (var r in d.interiors) r.building += buildings;
                foreach (var r in d.rooms ?? new RoomRecord[0])
                {
                    r.index += buildings;
                    r.District = d;
                    if (r.plan != null) r.plan.building += buildings;
                }
                foreach (var set in new[] { d.traffic, d.extra_traffic, d.day_traffic }) foreach (var t in set ?? new TrafficData[0]) t.loop += loops;
                foreach (var set in new[] { d.walkers, d.locals, d.day_locals }) foreach (var w in set ?? new WalkerData[0]) if (w.route != null) w.route += routes;
                foreach (var w in d.locals) if (w.with != null) w.with += locals;
                foreach (var w in d.day_locals) if (w.with != null) w.with += dayLocals;
                foreach (var c in d.crowd_chunks) c.lane += lanes;
                foreach (var _ in d.lamps) lampOf.Add(i);
                foreach (var _ in d.buildings) buildingOf.Add(i);
                buildings += d.buildings.Length;
                loops += d.drive_loops.Length;
                routes += d.walk_routes.Length;
                lanes += d.crowd_lanes.Length;
                locals += d.locals.Length;
                dayLocals += d.day_locals.Length;
            }
            LampOf = lampOf.ToArray();
            BuildingOf = buildingOf.ToArray();
            T[] Of<T>(Func<DistrictData, T[]> list)
            {
                var all = new List<T>();
                foreach (var d in districts) { var l = list(d); if (l != null) all.AddRange(l); }
                return all.ToArray();
            }
            a.streets = Of(d => d.streets); a.alleys = Of(d => d.alleys); a.water = Of(d => d.water); a.junctions = Of(d => d.junctions); a.blocks = Of(d => d.blocks);
            a.lots = Of(d => d.lots); a.quays = Of(d => d.quays); a.rails = Of(d => d.rails); a.walk_routes = Of(d => d.walk_routes); a.drive_loops = Of(d => d.drive_loops);
            a.exits = Of(d => d.exits); a.props = Of(d => d.props); a.lamps = Of(d => d.lamps); a.alley_lamps = Of(d => d.alley_lamps); a.steam_vents = Of(d => d.steam_vents);
            a.crowd_keep_clear = Of(d => d.crowd_keep_clear); a.decals = Of(d => d.decals); a.grime = Of(d => d.grime); a.walkers = Of(d => d.walkers);
            a.locals = Of(d => d.locals); a.day_locals = Of(d => d.day_locals); a.deliveries = Of(d => d.deliveries); a.day_deliveries = Of(d => d.day_deliveries);
            a.traffic = Of(d => d.traffic); a.extra_traffic = Of(d => d.extra_traffic); a.day_traffic = Of(d => d.day_traffic); a.cars = Of(d => d.cars);
            a.interiors = Of(d => d.interiors); a.buildings = Of(d => d.buildings); a.ground = Of(d => d.ground); a.fog_cover = Of(d => d.fog_cover);
            a.shadow_mesh = new ShadedMesh { v = Of(d => d.shadow_mesh.v), a = Of(d => d.shadow_mesh.a) };
            a.fog_feet = new ShadedMesh { v = Of(d => d.fog_feet.v), a = Of(d => d.fog_feet.a) };
            a.crowd_lanes = Of(d => d.crowd_lanes); a.crowd_chunks = Of(d => d.crowd_chunks); a.crowd_doors = Of(d => d.crowd_doors);
            a.fences = Of(d => d.fences); a.landmarks = Of(d => d.landmarks); a.smoke = Of(d => d.smoke); a.locked_doors = Of(d => d.locked_doors); a.rooms = Of(d => d.rooms);
            foreach (var d in districts) if (d.el_line is { Length: 2 }) a.el_line = d.el_line;
            a.props = a.props.Concat(Phones.Street(a)).Concat(Speakeasies.Lanterns(a)).ToArray();   // U010.5: last, so nothing else is counted differently
            Phones.Indoors(a);
            AddThroughTraffic(a);
            a.crowd_turns = Crossings(a, LaneOf(districts));
        }

        static int[] LaneOf(DistrictData[] districts)
        {
            var of = new List<int>();
            for (int i = 0; i < districts.Length; i++) foreach (var _ in districts[i].crowd_lanes) of.Add(i);
            return of.ToArray();
        }

        /// <summary>
        /// Each quarter's pavements end at its border. Where one ends and another's passes just across the street,
        /// people may cross over, either way; and under the railroad on Wharf Street, between Riverside and the Terrace.
        /// </summary>
        static int[] Crossings(DistrictData a, int[] of)
        {
            float across = 260f + (Widening.On ? Widening.StreetWidth - 170f + 2 * (Widening.PavementWidth - 46f) : 0);
            var lanes = a.crowd_lanes;
            var start = new int[lanes.Length + 1];
            for (int i = 0; i < lanes.Length; i++) start[i + 1] = start[i] + lanes[i].points.Length;
            var turns = new int[start[^1]];
            Array.Fill(turns, -1);
            (int point, float far) Nearest(Vector2 p, Predicate<int> lane)
            {
                int best = -1;
                float bestD = float.MaxValue;
                for (int l = 0; l < lanes.Length; l++)
                {
                    if (lanes[l].alley || !lane(l)) continue;
                    for (int k = 0; k < lanes[l].points.Length; k++)
                    {
                        float d = (lanes[l].points[k] - p).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = start[l] + k; }
                    }
                }
                return (best, Mathf.Sqrt(bestD));
            }
            void Pair(int x, int y)
            {
                if (turns[x] < 0) turns[x] = y;
                if (turns[y] < 0) turns[y] = x;
            }
            for (int l = 0; l < lanes.Length; l++)
            {
                var p = lanes[l].points;
                if (lanes[l].alley || (p[0] - p[^1]).sqrMagnitude < 900f) continue;
                for (int e = 0; e < 2; e++)
                {
                    var (there, far) = Nearest(e == 0 ? p[0] : p[^1], o => of[o] != of[l]);
                    if (far < across) Pair(e == 0 ? start[l] : start[l + 1] - 1, there);
                }
            }
            int terrace = Array.IndexOf(Order, "terrace");
            foreach (float x in new[] { 3192f, 3408f }) Pair(Nearest(Widening.Point(x, -927), o => of[o] == 0).point, Nearest(Widening.Point(x, -1548), o => of[o] == terrace).point);
            return turns;
        }

        static Rect Join(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        /// <summary>
        /// Rounds that cross from district to district. The original's drivers keep to their own quarter; these use the
        /// same lanes (28 px from the middle of a street, 45 on an avenue) and go right through the borders.
        /// </summary>
        static (Vector2[] loop, string[] types)[] Through => Array.ConvertAll(Original, t => (Widening.Points(t.loop), t.types));

        static readonly (Vector2[] loop, string[] types)[] Original =
        {
            // Riverside and the yards: Marlowe, Wharf, Foundry, Dorsey
            (new Vector2[] { new(28, 645), new(3272, 645), new(3272, 3972), new(28, 3972) }, new[] { "dump_truck", "sedan", "coupe" }),
            // Halloran Square and Riverside: Marlowe, Kessler, Pruitt, Halloran Avenue
            (new Vector2[] { new(-3472, 645), new(1622, 645), new(1622, 1472), new(-3472, 1472) }, new[] { "taxi", "sedan", "coupe" }),
            // four districts: Marlowe westward, down Garrity, Front eastward, up Wharf
            (new Vector2[] { new(3328, 555), new(-2678, 555), new(-2678, 2690), new(-2595, 2813), new(3328, 2813) }, new[] { "sedan", "taxi", "bakery_van", "coupe" }),
            // the market and the yards: Front, Kessler, Foundry, Halloran Avenue
            (new Vector2[] { new(-3472, 2813), new(1622, 2813), new(1622, 3972), new(-3472, 3972) }, new[] { "dump_truck", "bakery_van", "sedan" }),
            // Riverside and the Terrace: Wharf, Lincoln, Astor, Lake and back
            (new Vector2[] { new(3328, 645), new(3328, -2545), new(1622, -2545), new(1622, -1412), new(3272, -1412), new(3272, 1472), new(1678, 1472), new(1678, 645) }, new[] { "taxi", "sedan", "coupe" })
        };

        /// <summary>
        /// A driver waits for a car within 38 px of the line they drive, or a person within 33, and never goes round: a lane
        /// laid closer to a parked car (two in the original's Terrace) or to somebody who stands in the road all evening
        /// (the workman on Kessler Street) would be shut. It moves over.
        /// </summary>
        static void Skirt(Vector2[] loop, Vector2 car, float tight, float room)
        {
            for (int i = 0; i < loop.Length; i++)
            {
                int j = (i + 1) % loop.Length;
                for (int k = 0; k < 2; k++)   // a lane along x, then one along y
                {
                    int l = 1 - k;
                    if (loop[i][l] != loop[j][l] || car[k] <= Mathf.Min(loop[i][k], loop[j][k]) || car[k] >= Mathf.Max(loop[i][k], loop[j][k])) continue;
                    float off = loop[i][l] - car[l];
                    if (Mathf.Abs(off) >= tight) continue;
                    loop[i][l] = loop[j][l] = car[l] + Mathf.Sign(off) * room;
                }
            }
        }

        static void AddThroughTraffic(DistrictData a)
        {
            var loops = new List<Vector2[]>(a.drive_loops);
            var cars = new List<TrafficData>(a.extra_traffic);
            var through = Through;
            for (int i = 0; i < through.Length; i++)
            {
                var (loop, types) = through[i];
                for (int k = 0; k < types.Length; k++)
                    cars.Add(new TrafficData { type = types[k], paint = i + k * 3, loop = loops.Count, segment = k * loop.Length / types.Length, at = .25f + .17f * k });
                loops.Add(loop);
            }
            foreach (var loop in loops)
            {
                float k = Widening.Cars;   // the lanes keep clear of the wider cars by as much more
                foreach (var c in a.cars) Skirt(loop, c.pos, 39f * k, 42f * k);
                foreach (var set in new[] { a.locals, a.day_locals }) foreach (var w in set) if (w.route == null && w.pos is { } at) Skirt(loop, at, 16f + 18f * k, 19f + 18f * k);
            }
            a.drive_loops = loops.ToArray();
            a.extra_traffic = cars.ToArray();
        }
    }

    public static class CityFiles
    {
        static readonly JsonSerializerSettings Settings = new() { Converters = { new ArrayConverter() } };

        public static string Text(string name)
        {
            var asset = Resources.Load<TextAsset>("Data/" + name);
            if (asset == null) throw new InvalidOperationException("Missing game data: " + name);
            string text = asset.text;
            Resources.UnloadAsset(asset);
            return text;
        }

        public static T Parse<T>(string text) => JsonConvert.DeserializeObject<T>(text, Settings);
        public static T Load<T>(string name) => Parse<T>(Text(name));

        /// <summary>Vectors, rectangles and colours are stored as number arrays; polylines of points sometimes flat.</summary>
        class ArrayConverter : JsonConverter
        {
            public override bool CanWrite => false;
            public override bool CanConvert(Type t)
            {
                t = Nullable.GetUnderlyingType(t) ?? t;
                return t == typeof(Vector2) || t == typeof(Rect) || t == typeof(Color) || t == typeof(Vector2[]) || t == typeof(FenceData);
            }

            public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
            {
                var token = JToken.Load(reader);
                if (token.Type != JTokenType.Array) return null;
                var a = (JArray)token;
                type = Nullable.GetUnderlyingType(type) ?? type;
                if (type == typeof(Vector2[]))
                {
                    bool flat = a.Count > 0 && a[0].Type != JTokenType.Array;
                    var points = new Vector2[flat ? a.Count / 2 : a.Count];
                    for (int i = 0; i < points.Length; i++)
                        points[i] = flat ? new Vector2((float)a[i * 2], (float)a[i * 2 + 1]) : new Vector2((float)a[i][0], (float)a[i][1]);
                    return points;
                }
                if (type == typeof(FenceData))
                    return new FenceData { A = new Vector2((float)a[0][0], (float)a[0][1]), B = new Vector2((float)a[1][0], (float)a[1][1]), Kind = a.Count > 2 ? (string)a[2] : "boards" };
                if (type == typeof(Vector2)) return new Vector2((float)a[0], (float)a[1]);
                if (type == typeof(Rect)) return new Rect((float)a[0], (float)a[1], (float)a[2], (float)a[3]);
                return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f);
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
        }
    }
}
