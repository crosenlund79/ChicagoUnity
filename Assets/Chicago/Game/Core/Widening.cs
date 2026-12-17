using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U002.5: the streets made wider and the cars their proper size, worked on the original's layout as it loads.
    ///
    /// Every street is a band across the city: its roadway and the pavement on either side. A roadway is stretched
    /// evenly (its lanes and the cars parked at its kerbs keep their places in it, further apart); a pavement gets new
    /// width in its middle, so the lamps, hydrants and trees stay at the kerb and the awnings, doors and steps stay on the
    /// buildings. Between the bands the city only moves: no building is made larger or smaller.
    ///
    /// A street that one district has and its neighbour has not (Wenceslas Street, Market Street and Canal Street run
    /// through the Canal Market alone) gets its new width on the other side of the border too, in a strip with no
    /// buildings in it, so that the streets both districts share still meet. Each point is moved with its own district's
    /// rule; a mesh stays whole, as each corner of it moves once.
    ///
    /// "-narrow" on the command line leaves the city and the cars as the original had them (the comparison pictures).
    /// </summary>
    public static class Widening
    {
        public static readonly bool On = !Environment.GetCommandLineArgs().Contains("-narrow");

        /// <summary>The cars against the people: the original's cars were about two thirds of their size beside its figures.</summary>
        public const float VehicleScale = 1.5f;
        /// <summary>Their speeds grow less than their size: a larger, heavier car on a city a fifth larger.</summary>
        public const float VehicleSpeed = 1.2f;

        public const float StreetWidth = 320f, AvenueWidth = 420f, PavementWidth = 120f;
        const float OldStreet = 170f, OldAvenue = 230f, OldPavement = 46f;
        /// <summary>A pavement's strip by the wall and its strip by the kerb keep with what they belong to; the rest grows.</summary>
        const float Keep = 20f;

        public static float Cars => On ? VehicleScale : 1f;
        public static float Speed => On ? VehicleSpeed : 1f;
        /// <summary>How much wider a pavement is now.</summary>
        public static float Pavement => On ? PavementWidth / OldPavement : 1f;

        /// <summary>One axis: old place to new, in pieces.</summary>
        class Axis
        {
            float[] from = { 0 }, to = { 0 };

            public Axis(IEnumerable<(float at, float length, float grown)> pieces)
            {
                var list = pieces.OrderBy(p => p.at).ToList();
                var f = new List<float>();
                var t = new List<float>();
                float shift = 0;
                foreach (var (at, length, grown) in list)
                {
                    if (f.Count > 0 && at < f[^1] - .01f) throw new InvalidOperationException($"Overlapping street bands at {at}");
                    f.Add(at); t.Add(at + shift);
                    shift += grown - length;
                    f.Add(at + length); t.Add(at + length + shift);
                }
                from = f.ToArray();
                to = t.ToArray();
                // the middle of Dorsey Street and of Calloway's crossing stays where it was: (0, 0) is (0, 0)
                float zero = Map(0);
                for (int i = 0; i < to.Length; i++) to[i] -= zero;
            }

            public float Map(float v)
            {
                if (from.Length == 0) return v;
                if (v <= from[0]) return v + (to[0] - from[0]);
                if (v >= from[^1]) return v + (to[^1] - from[^1]);
                int lo = 0, hi = from.Length - 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (from[mid] <= v) lo = mid; else hi = mid;
                }
                float span = from[hi] - from[lo];
                return span < 1e-4f ? to[lo] : Mathf.Lerp(to[lo], to[hi], (v - from[lo]) / span);
            }
        }

        /// <summary>One district's rule: x by x, and y by y in strips of x (the yards make room in different places).</summary>
        class Rule
        {
            public Axis X;
            public (float x0, float x1, Axis y)[] Y;

            public Vector2 Map(Vector2 p)
            {
                var y = Y[0].y;
                foreach (var s in Y) if (p.x >= s.x0 && p.x < s.x1) { y = s.y; break; }
                return new Vector2(X.Map(p.x), y.Map(p.y));
            }
        }

        struct Band { public string Street; public float A, B; public bool Avenue, Before, After; }

        static readonly Dictionary<string, Rule> rules = new();
        static (Rect area, Rule rule)[] places = Array.Empty<(Rect, Rule)>();
        static Rule standard;

        /// <summary>The streets each district's rule leaves out, and the room made for them instead.</summary>
        static readonly Dictionary<string, (string[] without, (float a, float b)[] room)> XOnly = new()
        {
            // Wenceslas Street runs through the Canal Market; Halloran Square has buildings there. Its width goes in at
            // Halloran's far west edge, out of bounds, so that Front Street's north side meets.
            ["halloran"] = (new[] { "Wenceslas Street" }, new[] { (-4900f, -4880f) })
        };

        static readonly Dictionary<string, (float x0, float x1, (string street, float a, float b)[] room)[]> YardsRoom = new()
        {
            // Market Street and Canal Street are the Canal Market's. The yards take the same width between the rows of
            // works: west of Dorsey in the gap between them, east of it in the gap and the lane behind the works (a broad
            // freight lane), past Wharf Street below the coal yard; and the same for Canal Street south of the works.
            ["yards"] = new[]
            {
                (float.MinValue, 0f, new[] { ("Market Street", 3400f, 3430f), ("Canal Street", 4705f, 4750f) }),
                (0f, 3300f, new[] { ("Market Street", 3400f, 3493f), ("Canal Street", 4705f, 4750f) }),
                (3300f, float.MaxValue, new[] { ("Market Street", 3560f, 3860f), ("Canal Street", 4705f, 4750f) })
            }
        };
        /// <summary>Builds every district's rule from the original layout (before any of it is moved).</summary>
        public static void Prepare(DistrictData[] districts)
        {
            rules.Clear();
            if (!On) return;
            var vertical = new Dictionary<string, Band>();
            var horizontal = new Dictionary<string, Band>();
            foreach (var d in districts)
                foreach (var s in d.streets)
                {
                    bool upright = s.rect.height > s.rect.width;
                    var r = s.rect;
                    // the bridge's stretch of Marlowe Avenue beyond the river is the same band as the rest of it
                    var band = new Band { Street = s.name, A = upright ? r.xMin : r.yMin, B = upright ? r.xMax : r.yMax, Avenue = s.avenue, Before = true, After = true };
                    // two pavements are not there: the backs of Riverside's houses stand on Ashby Street's east kerb and on Front Street's north one
                    if (s.name == "Ashby Street") band.After = false;
                    if (s.name == "Front Street") band.Before = false;
                    // the same band may go by another name in another district (Dorsey Street is Dearing Street in the Terrace)
                    var list = upright ? vertical : horizontal;
                    string key = $"{band.A:0}:{band.B:0}";
                    if (list.TryGetValue(key, out var known)) { known.Street += "|" + s.name; list[key] = known; }
                    else list[key] = band;
                }
            var xs = vertical.Values.ToList();
            var ys = horizontal.Values.ToList();
            standard = new Rule { X = new Axis(Pieces(xs, null)), Y = new[] { (float.MinValue, float.MaxValue, new Axis(Pieces(ys, null))) } };
            foreach (var d in districts)
            {
                var rule = new Rule { X = standard.X, Y = standard.Y };
                if (XOnly.TryGetValue(d.id, out var x))
                    rule.X = new Axis(Pieces(xs.Where(b => !Named(b, x.without)), Room(xs.Where(b => Named(b, x.without)), x.room)));
                if (YardsRoom.TryGetValue(d.id, out var strips))
                {
                    var without = strips[0].room.Select(r => r.street).ToArray();
                    var kept = ys.Where(b => !Named(b, without)).ToList();
                    rule.Y = strips.Select(s =>
                    {
                        var room = new List<(float, float, float)>();
                        foreach (var (street, a, b) in s.room) room.AddRange(Room(ys.Where(x => Named(x, new[] { street })), new[] { (a, b) }));
                        return (s.x0, s.x1, new Axis(Pieces(kept, room)));
                    }).ToArray();
                }
                rules[d.id] = rule;
            }
            places = districts.Select(d => (d.play_area, rules[d.id])).ToArray();
        }

        static bool Named(Band b, string[] names) => b.Street.Split('|').Any(names.Contains);

        static float Roadway(Band b) => b.Avenue ? AvenueWidth : StreetWidth;
        static float Grown(Band b) => Roadway(b) - (b.B - b.A) + (b.Before ? PavementWidth - OldPavement : 0) + (b.After ? PavementWidth - OldPavement : 0);

        /// <summary>A band in pieces: pavement (wall strip, the growing middle, kerb strip), roadway, pavement.</summary>
        static IEnumerable<(float, float, float)> Pieces(IEnumerable<Band> bands, IEnumerable<(float, float, float)> extra)
        {
            var all = new List<(float, float, float)>();
            foreach (var b in bands)
            {
                float middle = OldPavement - 2 * Keep, grows = PavementWidth - 2 * Keep;
                if (b.Before) all.Add((b.A - OldPavement + Keep, middle, grows));
                all.Add((b.A, b.B - b.A, Roadway(b)));
                if (b.After) all.Add((b.B + Keep, middle, grows));
            }
            if (extra != null) all.AddRange(extra);
            return all;
        }

        /// <summary>The width these bands gain, spread over the given strips in proportion to their length.</summary>
        static IEnumerable<(float, float, float)> Room(IEnumerable<Band> bands, (float a, float b)[] strips)
        {
            float gain = bands.Sum(Grown), total = strips.Sum(s => s.b - s.a);
            return strips.Select(s => (s.a, s.b - s.a, (s.b - s.a) + gain * (s.b - s.a) / total));
        }

        // ------------------------------------------------------------------ moving points

        /// <summary>Where a point of the original layout lies now, whichever district it is in.</summary>
        public static Vector2 Point(Vector2 old)
        {
            if (!On || standard == null) return old;
            foreach (var (area, rule) in places) if (area.Contains(old)) return rule.Map(old);
            Rule best = standard;
            float bestD = float.MaxValue;
            foreach (var (area, rule) in places)
            {
                float d = MapMath.Distance(area, old);
                if (d < bestD) { bestD = d; best = rule; }
            }
            return best.Map(old);
        }

        public static Vector2 Point(float x, float y) => Point(new Vector2(x, y));

        public static Vector2[] Points(params Vector2[] old) => Array.ConvertAll(old, Point);

        /// <summary>The whole of one district, in place.</summary>
        public static void Apply(DistrictData d)
        {
            if (!On || !rules.TryGetValue(d.id, out var rule)) { ScaleVehicleProps(d); return; }
            Vector2 P(Vector2 p) => rule.Map(p);
            Rect R(Rect r)
            {
                Vector2 a = P(r.min), b = P(r.max);
                return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            }
            void Ps(Vector2[] list) { if (list != null) for (int i = 0; i < list.Length; i++) list[i] = P(list[i]); }
            void Flat(float[] v) { if (v != null) for (int i = 0; i + 1 < v.Length; i += 2) { var q = P(new Vector2(v[i], v[i + 1])); v[i] = q.x; v[i + 1] = q.y; } }
            void Rs(Rect[] list) { if (list != null) for (int i = 0; i < list.Length; i++) list[i] = R(list[i]); }

            d.bounds = R(d.bounds);
            d.play_area = R(d.play_area);
            foreach (var s in d.streets) s.rect = R(s.rect);
            foreach (var a in d.alleys) a.rect = R(a.rect);
            var corners = new List<(Vector2 at, Vector2 into, Vector2 by)>();
            foreach (var b in d.blocks)
                for (int k = 0; k < 4; k++)
                {
                    var c = new Vector2(k % 2 == 0 ? b.xMin : b.xMax, k < 2 ? b.yMin : b.yMax);
                    corners.Add((c, new Vector2(k % 2 == 0 ? 1 : -1, k < 2 ? 1 : -1), P(c) - c));
                }
            var blocks = (Rect[])d.blocks.Clone();
            Rs(d.water); Rs(d.junctions); Rs(d.blocks);
            foreach (var l in d.lots) l.rect = R(l.rect);
            foreach (var e in d.exits) e.rect = R(e.rect);
            foreach (var set in new[] { d.quays, d.rails, d.walk_routes, d.drive_loops }) if (set != null) foreach (var line in set) Ps(line);
            foreach (var p in d.props) p.pos = P(p.pos);
            Ps(d.lamps); Ps(d.alley_lamps); Ps(d.steam_vents); Ps(d.crowd_keep_clear); Ps(d.el_line); Ps(d.police_beat);
            if (d.police_posts != null) foreach (var pp in d.police_posts) { pp.pos = P(pp.pos); pp.face = P(pp.face); }
            foreach (var x in d.decals) x.pos = P(x.pos);
            foreach (var g in d.grime) g.pos = P(g.pos);
            foreach (var set in new[] { d.walkers, d.locals, d.day_locals }) if (set != null) foreach (var w in set) if (w.pos is { } at) w.pos = P(at);
            foreach (var set in new[] { d.deliveries, d.day_deliveries }) if (set != null) foreach (var x in set) { x.pos = P(x.pos); x.door = P(x.door); }
            foreach (var c in d.cars) c.pos = P(c.pos);
            d.spawn = P(d.spawn);
            foreach (var r in d.interiors) Rigid(r, rule);
            foreach (var b in d.buildings)
            {
                b.rect = R(b.rect);
                foreach (var f in b.faces) { f.a = P(f.a); f.b = P(f.b); }
                if (b.items != null) foreach (var i in b.items) i.pos = P(i.pos);
                if (b.doorways != null) foreach (var w in b.doorways) { w.a = P(w.a); w.b = P(w.b); }
            }
            foreach (var g in d.ground)
            {
                // a picture laid over the ground at a fixed size keeps that size; one painted along a strip (kerbs, rails, quays) goes with it
                float tile = TileOf(g);
                bool kerb = g.tex == "city/curb", pavement = g.tex == "city/sidewalk" && g.z == -98;
                float[] before = kerb ? (float[])g.v.Clone() : null;
                for (int i = 0; i + 1 < g.v.Length; i += 2)
                {
                    var old = new Vector2(g.v[i], g.v[i + 1]);
                    var now = (kerb || pavement) && Rounded(corners, old, kerb, out var by) ? old + by : kerb ? Beside(blocks, old, P) : P(old);
                    g.v[i] = now.x; g.v[i + 1] = now.y;
                }
                if (kerb) Along(g, before);
                if (tile > 0 && g.uv != null) for (int i = 0; i + 1 < g.uv.Length && i + 1 < g.v.Length; i += 2) { g.uv[i] = g.v[i] / tile; g.uv[i + 1] = g.v[i + 1] / tile; }
            }
            Flat(d.shadow_mesh?.v); Flat(d.fog_feet?.v); Flat(d.fog_cover);
            foreach (var l in d.crowd_lanes) Ps(l.points);
            foreach (var c in d.crowd_chunks)
            {
                c.mid = P(c.mid);
                var pts = d.crowd_lanes[c.lane].points;
                float length = 0;
                for (int k = c.from; k < c.to && k + 1 < pts.Length; k++) length += (pts[k + 1] - pts[k]).magnitude;
                if (length > 0) c.length = length;
            }
            foreach (var c in d.crowd_doors) c.pos = P(c.pos);
            foreach (var f in d.fences) { f.A = P(f.A); f.B = P(f.B); }
            foreach (var l in d.landmarks) l.pos = P(l.pos);
            foreach (var s in d.smoke) s.pos = P(s.pos);
            foreach (var l in d.locked_doors) l.pos = P(l.pos);
            if (d.rooms != null)
                foreach (var r in d.rooms)
                {
                    r.entrance = P(r.entrance);
                    if (r.plan != null) Rigid(r.plan, rule);
                }
            Railway(d);
            ScaleVehicleProps(d);
        }

        /// <summary>The radius of a block's rounded corner, and how far the kerb reaches either side of it.</summary>
        const float CornerRadius = 26f, KerbReach = 5f;

        /// <summary>
        /// U005: a corner is an arc, and its last few pixels lie where the pavement grows: moved point by point it was drawn
        /// out into a long slant. Whatever lies on the arc moves in one piece with the corner it belongs to.
        /// </summary>
        static bool Rounded(List<(Vector2 at, Vector2 into, Vector2 by)> corners, Vector2 p, bool kerb, out Vector2 by)
        {
            by = default;
            float slack = kerb ? KerbReach : 1f, most = CornerRadius + (kerb ? 1f : .1f);
            foreach (var c in corners)
            {
                Vector2 q = Vector2.Scale(p - c.at, c.into);
                if (q.x < -slack || q.y < -slack || q.x > most || q.y > most) continue;
                if (Mathf.Abs((q - Vector2.one * CornerRadius).magnitude - CornerRadius) > slack) continue;
                by = c.by;
                return true;
            }
            return false;
        }

        /// <summary>A kerb lies half on the pavement and half in the road: it keeps its width, and goes with the pavement's edge.</summary>
        static Vector2 Beside(Rect[] blocks, Vector2 p, Func<Vector2, Vector2> map)
        {
            foreach (var b in blocks)
            {
                if (!Map.Grow(b, KerbReach).Contains(p)) continue;
                Vector2 edge = new(Mathf.Clamp(p.x, b.xMin, b.xMax), Mathf.Clamp(p.y, b.yMin, b.yMax));
                return map(edge) + (p - edge);
            }
            return map(p);
        }

        /// <summary>The kerb's stones keep their length along a strip that has grown.</summary>
        static void Along(GroundData g, float[] before)
        {
            if (g.uv == null) return;
            float Length(float[] v, int i) => new Vector2(v[i + 4] - v[i], v[i + 5] - v[i + 1]).magnitude;
            float was = 0, now = 0;
            for (int i = 0; i + 3 < g.v.Length; i += 4)
            {
                float u = g.uv[i];
                if (i > 0 && u > was + 1e-4f) now += (u - was) * Length(g.v, i - 4) / Mathf.Max(.01f, Length(before, i - 4));
                else now = u;
                was = u;
                g.uv[i] = g.uv[i + 2] = now;
            }
        }

        /// <summary>The elevated over the Canal Market is this much larger than the original's: it spans its columns again.</summary>
        public const float ElScale = 1.68f;

        /// <summary>
        /// U005: the elevated's deck is laid again from end to end. The original's twelve pieces stood 256 px apart; on the
        /// wider streets they came apart, and the columns stood outside them. The columns stand in pairs under the deck's
        /// girders, and leave the cross streets open. The bridge over Wharf Street reaches from bank to bank.
        /// </summary>
        static void Railway(DistrictData d)
        {
            var props = new List<PropData>(d.props);
            foreach (var b in props)
                if (b.kind == "props/rail_bridge")
                {
                    float west = float.MinValue, east = float.MaxValue, height = b.height;
                    Rect bank = default;
                    foreach (var e in d.buildings)
                    {
                        if (e.roof != "roofs/ballast" || b.pos.y < e.rect.yMin || b.pos.y > e.rect.yMax) continue;
                        if (e.rect.xMax <= b.pos.x && e.rect.xMax > west) { west = e.rect.xMax; bank = e.rect; height = e.storeys * Map.Storey; }
                        if (e.rect.xMin >= b.pos.x) east = Mathf.Min(east, e.rect.xMin);
                    }
                    if (bank.width <= 0 || east == float.MaxValue) continue;
                    b.pos = new Vector2((west + east) * .5f, bank.center.y);
                    b.size = new Vector2(east - west, bank.height);
                    b.height = height;
                }
            if (d.el_line is { Length: 2 })
            {
                Vector2 size = Art.Size("props/el_deck") * ElScale, post = Art.Size("props/el_column") * 1.35f;
                float height = 0, end = d.el_line[0].x, y = d.el_line[0].y;
                foreach (var p in props) if (p.kind == "props/el_deck") { height = p.height; end = Mathf.Max(end, p.pos.x + Art.Size(p.kind).x * .5f); }
                end = Mathf.Min(end, d.play_area.xMax);
                float start = d.el_line[0].x;
                props.RemoveAll(p => p.kind is "props/el_deck" or "props/el_column");
                int n = Mathf.Max(1, Mathf.RoundToInt((end - start) / size.x));
                float piece = (end - start) / n, off = size.y * .5f - 10f;
                for (int k = 0; k < n; k++)
                    props.Add(new PropData { kind = "props/el_deck", pos = new Vector2(start + (k + .5f) * piece, y), height = height, size = new Vector2(piece + .6f, size.y) });
                for (int k = 0; k <= 2 * n; k++)
                {
                    float x = Mathf.Clamp(start + k * piece * .5f, start + 14f, end - 14f);
                    bool open = true;
                    foreach (var s in d.streets) if (s.rect.height > s.rect.width && x > s.rect.xMin - 40f && x < s.rect.xMax + 40f) open = false;
                    foreach (var p in props) if ((p.box != null || p.radius != null) && p.kind != "props/el_column" && Mathf.Abs(p.pos.x - x) < 70f && Mathf.Abs(p.pos.y - y) < off + 30f) open = false;
                    if (!open) continue;
                    foreach (float side in new[] { -off, off })
                        props.Add(new PropData { kind = "props/el_column", pos = new Vector2(x, y + side), radius = 8f, size = post });
                }
            }
            d.props = props.ToArray();
        }

        /// <summary>A room stands inside its building: it moves as one piece with it.</summary>
        static void Rigid(InteriorData r, Rule rule)
        {
            Vector2 by = rule.Map(r.building_rect.center) - r.building_rect.center;
            r.building_rect.position += by;
            r.room.position += by;
            foreach (var x in r.doors) x.at += x.side.y != 0 ? by.x : by.y;
            foreach (var p in r.partitions)
            {
                bool across = Mathf.Abs(p.a.y - p.b.y) < .01f;
                p.a += by; p.b += by;
                if (p.door_at != null) p.door_at += across ? by.x : by.y;
                if (p.shut_at != null) p.shut_at += across ? by.x : by.y;
            }
            foreach (var f in r.furniture) f.pos += by;
            foreach (var l in r.lamps) l.pos += by;
            foreach (var o in r.people) o.pos += by;
            foreach (var s in r.spots) s.pos += by;
            for (int i = 0; i < r.voids.Length; i++) r.voids[i].position += by;
            foreach (var f in r.flights) f.rect.position += by;
            foreach (var q in r.quiet) q.pos += by;
            foreach (var l in r.links) l.pos += by;
            foreach (var w in r.windows) w.at += w.side.y != 0 ? by.x : by.y;
        }

        /// <summary>The size of a ground picture laid by world position (uv = position / size), or 0 for a strip.</summary>
        static float TileOf(GroundData g)
        {
            if (g.uv == null || g.v == null) return 0;
            // U005: from the furthest corner, and to a whole number: the file's uv have four decimals, and a guess from a near
            // one was out by enough to take three districts' pavements for strips (their slabs were drawn out with the streets)
            float tile = 0, far = 0;
            for (int i = 0; i + 1 < g.v.Length; i += 2)
                if (Mathf.Abs(g.uv[i]) > far) { far = Mathf.Abs(g.uv[i]); tile = Mathf.Round(g.v[i] / g.uv[i]); }
            if (tile <= 1f) return 0;
            for (int i = 0; i + 1 < g.v.Length; i += 2)
                if (Mathf.Abs(g.uv[i] * tile - g.v[i]) > .5f || Mathf.Abs(g.uv[i + 1] * tile - g.v[i + 1]) > .5f) return 0;
            return tile;
        }

        /// <summary>Cars and lorries that stand about as scenery are the size of the ones that drive.</summary>
        public static bool IsVehicleProp(string kind) => kind.StartsWith("cars/") || kind is "props/truck" or "props/truck_b";

        static void ScaleVehicleProps(DistrictData d)
        {
            if (!On) return;
            foreach (var p in d.props)
            {
                if (!IsVehicleProp(p.kind)) continue;
                if (p.box is { } box) p.box = box * VehicleScale;
                if (p.radius is { } r) p.radius = r * VehicleScale;
            }
        }

        // ------------------------------------------------------------------ the cars

        /// <summary>Every kind of vehicle at its new size, its handling scaled with it: lengths with the body, speeds less.</summary>
        public static void Scale(Dictionary<string, VehicleData> vehicles)
        {
            if (!On) return;
            float s = VehicleScale, v = VehicleSpeed;
            foreach (var t in vehicles.Values)
            {
                t.size *= s; t.collision *= s; t.wheel_size *= s;
                t.front_axle_x *= s; t.wheel_half_track *= s;
                if (t.collision_chamfer > 0) t.collision_chamfer *= s;
                for (int i = 0; i < t.headlights.Length; i++) t.headlights[i] *= s;
                for (int i = 0; i < t.taillights.Length; i++) t.taillights[i] *= s;
                var p = t.@params;
                p.wheelbase *= s; p.rear_axle *= s; p.min_turn_radius *= s; p.car_half_length *= s;
                p.max_speed *= v; p.acceleration *= v; p.coast_deceleration *= v; p.brake_deceleration *= v;
                p.reverse_max_speed *= v; p.reverse_acceleration *= v; p.full_steer_speed *= v;
                p.handbrake_deceleration *= v; p.parked_friction *= v; p.tyre_grip *= v; p.crawl_lock_speed *= v;
                p.cornering_grip *= v * v / s;
            }
        }

        /// <summary>A picture of a vehicle (body, tyre, scenery car) at its new size.</summary>
        public static Vector2 VehicleSize(string art) => Art.Size(art) * Cars;
    }
}
