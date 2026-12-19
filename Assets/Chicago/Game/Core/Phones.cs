using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: the public telephones. The booths stand against walls on the pavements, found as the finished city loads: near
    /// each chosen corner the nearest length of wall with nothing before it. They come last in the joined list of props, so
    /// nothing that counts props (a hydrant's job in a save) counts differently. Indoors a wall telephone hangs on the first
    /// free length of wall by the door, in places that would have one.
    /// </summary>
    public static class Phones
    {
        public const string Booth = "props/phone_booth", Wall = "interiors/wall_phone", Desk = "interiors/telephone";

        /// <summary>Corners, on the original's layout: Marlowe Avenue, Pruitt Street by Doyle's, the hotels, the stations, the theatre, the market, the Yards.</summary>
        static readonly Vector2[] Corners =
        {
            new(1180, 745), new(2560, 745), new(1180, 1400), new(120, 745), new(1180, -190),      // Riverside
            new(-2300, 480), new(-4100, 480), new(-2900, 1640),                                   // Halloran Square
            new(-2300, 3560), new(-3700, 3560),                                                   // the Market
            new(900, -1560), new(2100, -2560), new(2900, -1560),                                  // the Terrace
            new(1300, 3640), new(2400, 3000)                                                      // the Yards
        };
        /// <summary>And on the harbor's, which was set out after the streets were widened.</summary>
        static readonly Vector2[] Harbor = { new(4330, 5560), new(4300, 4420) };

        static readonly string[] Rooms =
        {
            "copper_owl", "belvedere", "paradise", "bohemia", "golden_lantern", "dispatch_office", "market_hall", "regulars_club", "city_hall",
            "bld/riverside/34", "bld/riverside/28", "bld/riverside/22", "bld/riverside/29", "bld/riverside/92", "bld/riverside/11", "bld/riverside/58",
            "bld/terrace/5", "bld/terrace/9", "bld/terrace/11", "bld/terrace/16", "bld/terrace/17", "bld/terrace/18", "bld/terrace/19", "bld/market/26", "bld/market/29", "bld/halloran/16"
        };
        static readonly string[] Stations = { "subway_marlowe_mezz", "subway_halloran_mezz", "subway_market_mezz" };

        /// <summary>Where the booths stand, and which way their doors open.</summary>
        public static readonly List<(Vector2 pos, Vector2 side)> Booths = new();

        public static PropData[] Street(DistrictData a)
        {
            Booths.Clear();
            var near = new Dictionary<int, List<Vector2>>();
            foreach (var c in Corners.Select(Widening.Point).Concat(HarborMap.On ? Harbor : Array.Empty<Vector2>()))
                if (Place(a, c) is { } b) Booths.Add(b);
            return Booths.Select(b => new PropData { kind = Booth, pos = b.pos, rot = Facing(b.side), box = new Vector2(27, 27), light = new Color(1f, .86f, .6f) }).ToArray();
        }

        /// <summary>The picture has its door (or the wall phone its room) at the bottom, +y.</summary>
        static float Facing(Vector2 side) => MapMath.Angle(side) - Mathf.PI * .5f;

        static (Vector2, Vector2)? Place(DistrictData a, Vector2 near)
        {
            (Vector2, Vector2)? best = null;
            float bestD = 620f;
            foreach (var b in a.buildings)
            {
                if (MapMath.Distance(b.rect, near) > bestD) continue;
                foreach (var side in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                {
                    bool flat = side.y != 0;
                    float length = flat ? b.rect.width : b.rect.height;
                    for (float t = 26f; t < length - 25f; t += 13f)
                    {
                        Vector2 wall = flat ? new Vector2(b.rect.xMin + t, side.y > 0 ? b.rect.yMax : b.rect.yMin) : new Vector2(side.x > 0 ? b.rect.xMax : b.rect.xMin, b.rect.yMin + t), p = wall + side * 17f;
                        float d = (p - near).magnitude;
                        if (d < bestD && Free(a, b, p, side)) { bestD = d; best = (p, side); }
                    }
                }
            }
            return best;
        }

        static bool Free(DistrictData a, BuildingData own, Vector2 p, Vector2 side)
        {
            // a pavement of a street: the kerb a few steps before it, not an alley or a yard
            Vector2 door = p + side * 32f;
            bool street = false;
            foreach (var s in a.streets)
            {
                if (Map.Grow(s.rect, 14f).Contains(p)) return false;
                if (s.rect.Contains(p + side * 60f) || s.rect.Contains(p + side * 110f)) street = true;
            }
            if (!street) return false;
            foreach (var x in a.alleys) if (Map.Grow(x.rect, 20f).Contains(p)) return false;
            foreach (var b in a.buildings) if (b != own && Map.Grow(b.rect, 18f).Contains(p) || Map.Grow(b.rect, 8f).Contains(door)) return false;
            foreach (var w in a.water) if (Map.Grow(w, 20f).Contains(p)) return false;
            foreach (var d in own.doorways ?? Array.Empty<DoorwayData>()) if (((d.a + d.b) * .5f - p).magnitude < 58f) return false;
            foreach (var r in a.rooms) if ((r.entrance - p).sqrMagnitude < 62f * 62f) return false;
            foreach (var r in a.interiors) foreach (var d in r.doors) if (r.level == 0 && (Room.Outside(r, d, 10f) - p).sqrMagnitude < 62f * 62f) return false;
            foreach (var d in a.crowd_doors) if ((d.pos - p).sqrMagnitude < 50f * 50f) return false;
            foreach (var d in a.locked_doors) if ((d.pos - p).sqrMagnitude < 50f * 50f) return false;
            foreach (var l in a.lamps) if ((l - p).sqrMagnitude < 34f * 34f || (l - door).sqrMagnitude < 22f * 22f) return false;
            foreach (var x in a.props) if (!x.Overhead && ((x.pos - p).magnitude < 24f + Mathf.Max(x.Size.x, x.Size.y) * .5f || (x.pos - door).magnitude < 14f + Mathf.Min(x.Size.x, x.Size.y) * .5f)) return false;
            foreach (var w in a.locals) if (w.pos is { } q && (q - p).sqrMagnitude < 36f * 36f) return false;
            foreach (var f in a.fences) if ((MapMath.ClosestOnSegment(p, f.A, f.B) - p).magnitude < 30f) return false;
            foreach (var t in Booths) if ((t.pos - p).sqrMagnitude < 300f * 300f) return false;
            return true;
        }

        // ------------------------------------------------------------------ indoors

        public static void Indoors(DistrictData a)
        {
            foreach (string id in Rooms)
            {
                var plan = a.interiors.FirstOrDefault(r => r.id == id) ?? a.rooms.FirstOrDefault(r => r.plan != null && r.plan.id == id)?.plan;
                if (plan != null) Hang(plan);
            }
        }

        /// <summary>And in the stations, once the tunnels are read.</summary>
        public static void Underground()
        {
            foreach (var n in Below.Networks) foreach (var r in n.rooms) if (Stations.Contains(r.id)) Hang(r);
        }

        internal static void Hang(InteriorData r)
        {
            if (r.furniture.Any(f => f.kind == Wall)) return;
            Vector2 door = r.doors.Length > 0 ? Room.DoorCentre(r, r.doors[0]) : r.room.center;
            Vector2 at = default, side = default;
            float best = float.MaxValue;
            foreach (var inward in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                bool flat = inward.y != 0;
                float length = flat ? r.room.width : r.room.height;
                for (float t = 20f; t < length - 19f; t += 7f)
                {
                    Vector2 wall = flat ? new Vector2(r.room.xMin + t, inward.y > 0 ? r.room.yMin : r.room.yMax) : new Vector2(inward.x > 0 ? r.room.xMin : r.room.xMax, r.room.yMin + t);
                    Vector2 p = wall + inward * 11f, stand = wall + inward * 30f;
                    float d = (p - door).magnitude;
                    if (d < 46f || d >= best || !Clear(r, p, stand)) continue;
                    best = d;
                    at = p;
                    side = inward;
                }
            }
            if (best < float.MaxValue) r.furniture = r.furniture.Append(new FurnitureData { kind = Wall, pos = at, rot = Facing(side), z = 2 }).ToArray();
        }

        static bool Clear(InteriorData r, Vector2 p, Vector2 stand)
        {
            foreach (var v in r.voids) if (Map.Grow(v, 12f).Contains(p) || Map.Grow(v, 8f).Contains(stand)) return false;
            foreach (var d in r.doors) if ((Room.DoorCentre(r, d) - p).magnitude < d.width * .5f + 16f) return false;
            foreach (var w in r.windows) if ((Room.DoorCentre(r, new DoorData { side = w.side, at = w.at }) - p).magnitude < w.width * .5f + 12f) return false;
            foreach (var q in r.quiet) if ((q.pos - p).magnitude < 34f) return false;
            foreach (var l in r.links) if ((l.pos - p).magnitude < 40f) return false;
            foreach (var f in r.flights) if (Map.Grow(f.rect, 12f).Contains(p) || Map.Grow(f.rect, 6f).Contains(stand)) return false;
            foreach (var c in r.channels) if (c.kind == "water" && Map.Grow(c.rect, 14f).Contains(stand)) return false;
            foreach (var w in r.partitions)
                if ((MapMath.ClosestOnSegment(p, w.a, w.b) - p).magnitude < 16f || (MapMath.ClosestOnSegment(stand, w.a, w.b) - stand).magnitude < 15f) return false;
            foreach (var f in r.furniture)
            {
                if (f.z < 0 || f.kind.EndsWith("smoke")) continue;
                Vector2 half = (f.box ?? (f.radius is { } rad ? Vector2.one * rad * 2 : f.Size)) * .5f;
                Vector2 a = MapMath.Rotate(p - f.pos, -f.rot), b = MapMath.Rotate(stand - f.pos, -f.rot);
                if (Mathf.Abs(a.x) < half.x + 11f && Mathf.Abs(a.y) < half.y + 8f) return false;
                if ((f.box != null || f.radius != null) && Mathf.Abs(b.x) < half.x + 12f && Mathf.Abs(b.y) < half.y + 12f) return false;
            }
            foreach (var o in r.people) if ((o.pos - p).magnitude < 26f || (o.pos - stand).magnitude < 22f) return false;
            foreach (var s in r.spots) if ((s.pos - stand).magnitude < 16f) return false;
            return true;
        }
    }
}
