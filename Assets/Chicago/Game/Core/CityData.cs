using System;
using System.Collections.Generic;
using Chicago.Simulation;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Chicago
{
    // The district as data, exported from the original game (Data/*.json). Field names match the files.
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
        public CrowdDoorData[] crowd_doors;
    }

    public class StreetData { public string name; public bool avenue; public Rect rect; }
    public class AlleyData { public string name; public Rect rect; }
    public class LotData { public Rect rect; public string kind; }
    public class ExitData { public string to; public Rect rect; }
    public class PropData { public string kind; public Vector2 pos; public float rot, height; public Vector2? box; public float? radius; public Color? light; }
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
        public string facade, name, roof;
        public Vector2 front;
        public bool parapet;
        public Color tint;
        public FaceData[] faces;
        public RoofItemData[] items;
        public DoorwayData[] doorways;
        public float window_t;
    }
    public class GroundData { public string tex; public int z, mask; public Color color; public float[] v, uv; public int[] i; }
    public class ShadedMesh { public float[] v, a; }
    public class LaneData { public Vector2[] points, inward; public bool alley; }
    public class ChunkData { public int lane, from, to; public Vector2 mid; public Dictionary<string, float> mix; public string zone; public bool alley; public float length; }
    public class CrowdDoorData { public Vector2 pos; public string template, name; public float[] hours; }

    public class InteriorData
    {
        public string id, name, marker, floor;
        public int building;
        public Rect building_rect, room;
        public bool is_home;
        public DoorData[] doors;
        public PartitionData[] partitions;
        public FurnitureData[] furniture;
        public RoomLampData[] lamps;
        public OccupantData[] people;
        public SpotData[] spots;
    }
    public class DoorData { public Vector2 side; public float at, width; public bool inner; }
    public class PartitionData { public Vector2 a, b; public float? door_at, shut_at; public float door_width = 28f; }
    public class FurnitureData { public string kind; public Vector2 pos; public float rot; public Vector2? box; public float? radius; public int z; }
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

    public static class CityFiles
    {
        static readonly JsonSerializerSettings Settings = new() { Converters = { new ArrayConverter() } };

        public static T Load<T>(string name)
        {
            var text = Resources.Load<TextAsset>("Data/" + name);
            if (text == null) throw new InvalidOperationException("Missing game data: " + name);
            T data = JsonConvert.DeserializeObject<T>(text.text, Settings);
            Resources.UnloadAsset(text);
            return data;
        }

        /// <summary>Vectors, rectangles and colours are stored as number arrays; polylines of points sometimes flat.</summary>
        class ArrayConverter : JsonConverter
        {
            public override bool CanWrite => false;
            public override bool CanConvert(Type t)
            {
                t = Nullable.GetUnderlyingType(t) ?? t;
                return t == typeof(Vector2) || t == typeof(Rect) || t == typeof(Color) || t == typeof(Vector2[]);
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
                if (type == typeof(Vector2)) return new Vector2((float)a[0], (float)a[1]);
                if (type == typeof(Rect)) return new Rect((float)a[0], (float)a[1], (float)a[2], (float)a[3]);
                return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f);
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
        }
    }
}
