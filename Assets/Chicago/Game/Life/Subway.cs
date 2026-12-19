using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: the Marlowe-Market subway's two trains, one on each track, each running from one end to the other and back:
    /// Marlowe Avenue, Halloran Square, Market Street. They stop at each platform for a while, people get off and on, and so
    /// may Danny (E by an open door), riding in the car and getting off at any stop. A moving train is a ton of steel: what it
    /// meets on the track it knocks down. Everything here is kept where the game keeps the tunnels (Below.Offset).
    /// </summary>
    public class Subway
    {
        const float Cruise = 300f, Accel = 85f, Dwell = 15f, Car = 262f, Gauge = 30f;

        internal class Line
        {
            public Vector2[] P;
            public float[] L;
            public float Length;
            public Line(Vector2[] p)
            {
                P = p;
                L = new float[p.Length];
                for (int i = 1; i < p.Length; i++) L[i] = L[i - 1] + (p[i] - p[i - 1]).magnitude;
                Length = L[^1];
            }
            public Vector2 At(float s, out float heading)
            {
                s = Mathf.Clamp(s, 0, Length);
                int i = 1;
                while (i < P.Length - 1 && L[i] < s) i++;
                Vector2 a = P[i - 1], b = P[i];
                heading = MapMath.Angle(b - a);
                float seg = L[i] - L[i - 1];
                return seg <= 0 ? a : Vector2.Lerp(a, b, (s - L[i - 1]) / seg);
            }
            public float Nearest(Vector2 p)
            {
                float best = 0, bestD = float.MaxValue;
                for (int i = 1; i < P.Length; i++)
                {
                    Vector2 q = MapMath.ClosestOnSegment(p, P[i - 1], P[i]);
                    float d = (q - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = L[i - 1] + (q - P[i - 1]).magnitude; }
                }
                return best;
            }
        }

        public class Train
        {
            public string Id;
            internal Line Line;
            /// <summary>Where along its line, how fast, which way (+1 toward Market Street).</summary>
            public float S, Speed, Wait;
            public int Dir = 1, At = -1, Next;
            internal float[] Stops;
            public bool Moving => At < 0;
            public Vector2 Pos;
            public float Heading;
            public bool Rumbled;
            /// <summary>The point of its track nearest to p.</summary>
            public Vector2 Closest(Vector2 p) => Line.At(Line.Nearest(p), out _);
        }

        class Rider { public Person Body; public Vector2 To; public int Mode; public float Wait; }

        public readonly List<Train> Trains = new();
        public Train Riding { get; private set; }
        public float RideAt;
        /// <summary>A token bought at a ticket booth and not yet through a turnstile.</summary>
        public bool Token;
        /// <summary>Somebody went through a turnstile without paying (where).</summary>
        public System.Action<string> Dodged = _ => { };
        /// <summary>A train knocked somebody down.</summary>
        public System.Action<Person> Struck = _ => { };
        /// <summary>The ground trembles: a train going by near Danny under the street, or the one he rides.</summary>
        public System.Action<float> Rumble = _ => { };

        readonly Below.Station[] stations;
        readonly Transform root;
        readonly Sounds sounds;
        readonly DynamicQuads cars, windows;
        readonly List<Rider> riders = new();
        readonly List<MeshRenderer> rails = new();
        bool railsShown = true, ridersShown;
        readonly System.Random rng = new(1932);
        int riderCount;
        string riderStation;
        float riderClock;

        public Subway(Transform parent, Sounds sounds)
        {
            this.sounds = sounds;
            stations = Below.Stations;
            root = new GameObject("Subway").transform;
            root.SetParent(parent, false);
            cars = new DynamicQuads(root, "Subway cars", Art.World(new Look("props/subway_car", Lit.Street)), Z.Order(Z.Prop, 9));
            windows = new DynamicQuads(root, "Subway windows", Art.World("props/subway_car_lit", Lit.Unlit, additive: true), Z.Order(Z.Prop, 10));
            var batch = new MeshBatch();
            for (int k = 0; k < Below.Tracks.Length && k < 2; k++)
            {
                var t = Below.Tracks[k];
                for (int i = 1; i < t.points.Length; i++) Room.Track(t.points[i - 1], t.points[i], Gauge, batch);
                var line = new Line(t.points);
                var stops = new float[stations.Length];
                for (int s = 0; s < stations.Length; s++) stops[s] = line.Nearest(stations[s].stops[k]);
                System.Array.Sort(stops);
                // one starts at Marlowe Avenue going west, the other at Market Street coming east
                var train = new Train { Id = t.id, Line = line, Stops = stops, Dir = k == 0 ? 1 : -1, At = k == 0 ? 0 : stops.Length - 1, Wait = k == 0 ? 4f : 11f };
                train.S = stops[train.At];
                train.Pos = line.At(train.S, out train.Heading);
                Trains.Add(train);
            }
            rails.AddRange(batch.Build(root));
        }

        public Below.Station StationAt(Train t) => t.At >= 0 && t.At < stations.Length ? StationOf(t, t.At) : null;
        Below.Station StationOf(Train t, int stop)
        {
            foreach (var s in stations) if (Mathf.Abs(t.Line.Nearest(s.stops[Trains.IndexOf(t)]) - t.Stops[stop]) < 2f) return s;
            return null;
        }

        /// <summary>The stop the train goes to next from where it is standing.</summary>
        public Below.Station NextStop(Train t)
        {
            int dir = t.Dir, next = t.At + dir;
            if (next < 0 || next >= t.Stops.Length) next = t.At - dir;
            return StationOf(t, Mathf.Clamp(next, 0, t.Stops.Length - 1));
        }

        // ------------------------------------------------------------------ running

        public void Tick(float dt, Person danny, IEnumerable<Person> others, Room room)
        {
            foreach (var t in Trains) Run(t, dt, danny);
            if (Riding != null)
            {
                var p = Riding.Line.At(Riding.S + RideAt, out _);
                danny.Pos = p;
            }
            else
            {
                Strike(danny);
                foreach (var o in others) Strike(o);
            }
            Riders(dt, room);
            if (!Below.Deep(danny.Pos)) return;
            float most = 0;
            foreach (var t in Trains)
            {
                if (t.Speed < 20f) continue;
                float near = Riding == t ? .35f : Mathf.Clamp01(1f - (t.Pos - danny.Pos).magnitude / 520f) * 1.8f;
                most = Mathf.Max(most, near * t.Speed / Cruise);
            }
            if (most > .05f) Rumble(most);
        }

        void Run(Train t, float dt, Person danny)
        {
            if (!t.Moving)
            {
                if ((t.Wait -= dt) > 0) return;
                if (t.At + t.Dir < 0 || t.At + t.Dir >= t.Stops.Length) t.Dir = -t.Dir;
                t.Next = t.At + t.Dir;
                t.At = -1;
                t.Rumbled = false;
                Noise(t, danny, "fx/el_train", -9f, .78f);
            }
            float goal = t.Stops[t.Next], left = Mathf.Abs(goal - t.S);
            float want = Mathf.Min(Cruise, Mathf.Sqrt(2f * Accel * left) + 4f);
            t.Speed = Mathf.MoveTowards(t.Speed, want, Accel * 1.4f * dt);
            float step = t.Speed * dt;
            if (step >= left)
            {
                t.S = goal;
                t.Speed = 0;
                t.At = t.Next;
                t.Wait = Dwell;
                Noise(t, danny, "zone/railway_couplings", -12f, .9f);
            }
            else t.S += Mathf.Sign(goal - t.S) * step;
            t.Pos = t.Line.At(t.S, out t.Heading);
            if (!t.Rumbled && t.Speed > Cruise * .8f) { t.Rumbled = true; Noise(t, danny, "fx/el_train", -12f, .7f); }
        }

        /// <summary>Heard under the street: loud on its platform, a rumble through the brick from the sewers next door.</summary>
        void Noise(Train t, Person danny, string clip, float db, float pitch)
        {
            if (!Below.Deep(danny.Pos)) return;
            sounds.PlayAt(clip, t.Pos, db, pitch, 2600f, Bus.Street);
        }

        /// <summary>A moving train knocks down whoever is on its track.</summary>
        void Strike(Person p)
        {
            if (p == null || p.Down || !p.Active || !Below.Deep(p.Pos)) return;
            foreach (var t in Trains)
            {
                if (t.Speed < 25f || (t.Pos - p.Pos).sqrMagnitude > (Car * 1.3f) * (Car * 1.3f)) continue;
                float along = t.Line.Nearest(p.Pos);
                if (Mathf.Abs(along - t.S) > Car) continue;
                Vector2 on = t.Line.At(along, out float heading);
                if ((on - p.Pos).sqrMagnitude > 24f * 24f) continue;
                Vector2 v = MapMath.FromAngle(heading) * (t.Speed * Mathf.Sign(t.Stops[t.Next] - t.S));
                p.HitByCar(v, t.Speed * 1.6f, on);
                Struck(p);
            }
        }

        // ------------------------------------------------------------------ Danny aboard

        /// <summary>A train standing at this platform with its doors open, and Danny by one of them.</summary>
        public Train Boardable(Vector2 p, Room room)
        {
            if (Riding != null || room == null) return null;
            foreach (var t in Trains)
            {
                if (t.Moving || StationAt(t)?.platform != room.Data.id) continue;
                float along = t.Line.Nearest(p);
                if (Mathf.Abs(along - t.S) > Car * 1.9f) continue;
                Vector2 on = t.Line.At(along, out _);
                if ((on - p).sqrMagnitude < 46f * 46f) return t;
            }
            return null;
        }

        public void Board(Train t, Person danny)
        {
            Riding = t;
            RideAt = Mathf.Clamp(t.Line.Nearest(danny.Pos) - t.S, -Car * 1.6f, Car * 1.6f);
            danny.Active = false;
            sounds.Play("places/door", -14f, .8f);
        }

        /// <summary>U010.5: he is somewhere else altogether.</summary>
        public void StepOff(Person danny) { if (Riding == null) return; Riding = null; danny.Active = true; }

        /// <summary>Off at the platform the train stands at, by the door he got on at.</summary>
        public Vector2? Alight(Person danny, Room platform)
        {
            var t = Riding;
            if (t == null || t.Moving || platform == null) return null;
            Vector2 door = t.Line.At(t.S + RideAt, out _);
            Rect island = default;
            foreach (var c in platform.Data.channels) if (c.kind == "platform") island = Map.Grow(c.rect, -14f);
            if (island.width <= 0) return null;
            Vector2 to = new(Mathf.Clamp(door.x, island.xMin, island.xMax), Mathf.Clamp(door.y, island.yMin, island.yMax));
            Riding = null;
            danny.Active = true;
            danny.Place(to, MapMath.Angle(island.center - door));
            sounds.Play("places/door", -14f, .8f);
            return to;
        }

        // ------------------------------------------------------------------ the people on the platforms

        /// <summary>Only on the platform Danny is on: a few waiting, getting off, getting on. Nobody anywhere else.</summary>
        void Riders(float dt, Room room)
        {
            var station = room == null ? null : Below.StationOf(room.Data.id) ?? StationByPlatform(room.Data.id);
            string here = station?.platform;
            if (here != riderStation) { Clear(); riderStation = here; riderClock = 0; }
            ridersShown = here != null && room.Data.id == here;
            if (!ridersShown) { foreach (var r in riders) r.Body.Show(false); if (here == null) return; }
            var plan = Platform(here);
            if (plan == null) return;
            Rect island = default;
            foreach (var c in plan.channels) if (c.kind == "platform") island = Map.Grow(c.rect, -16f);
            if (island.width <= 0) return;
            Vector2 stairs = plan.flights.Length > 0 ? plan.flights[0].Foot - plan.flights[0].rise * 14f : island.center;
            riderClock -= dt;
            if (riderClock <= 0 && riders.Count < 7)
            {
                riderClock = 5f + (float)rng.NextDouble() * 9f;
                var r = Spawn(riders.Count < 3 ? Spot(island) : stairs);
                r.To = Spot(island);
                r.Mode = 0;
            }
            foreach (var t in Trains)
            {
                if (t.Moving || StationAt(t)?.platform != here || t.Wait < Dwell - .2f) continue;
                // the doors open: some get off, the ones waiting get on
                for (int i = 0; i < 1 + rng.Next(3) && riders.Count < 10; i++)
                {
                    var r = Spawn(t.Line.At(t.S + (float)(rng.NextDouble() * 2 - 1) * Car * 1.4f, out _));
                    r.To = stairs; r.Mode = 2;
                }
                foreach (var r in riders)
                    if (r.Mode == 0 && rng.NextDouble() < .7) { r.Mode = 1; r.To = t.Line.At(t.Line.Nearest(r.Body.Pos), out _); r.Wait = (float)rng.NextDouble() * 3f; }
            }
            for (int i = riders.Count - 1; i >= 0; i--)
            {
                var r = riders[i];
                if ((r.Wait -= dt) > 0) continue;
                Vector2 d = r.To - r.Body.Pos;
                if (d.magnitude < 4f)
                {
                    if (r.Mode == 0) continue;
                    r.Body.Destroy();
                    riders.RemoveAt(i);
                    continue;
                }
                Vector2 next = r.Body.Pos + Vector2.ClampMagnitude(d, 64f * dt);
                r.Body.Guide(next, MapMath.Angle(d), dt);
            }
        }

        Below.Station StationByPlatform(string id)
        {
            foreach (var s in stations) if (id == s.platform || id == s.platform + "_mezz") return s;
            return null;
        }

        InteriorData Platform(string id)
        {
            foreach (var n in Below.Networks) foreach (var r in n.rooms) if (r.id == id) return r;
            return null;
        }

        Vector2 Spot(Rect r) => new(r.xMin + (float)rng.NextDouble() * r.width, r.yMin + (float)rng.NextDouble() * r.height);

        static readonly string[] Looks = { "characters/worker", "characters/patron_man", "characters/clerk", "characters/lady", "characters/patron_woman" };

        Rider Spawn(Vector2 at)
        {
            int n = riderCount++;
            string look = Looks[rng.Next(Looks.Length)];
            var p = new Person(root, "rider" + n, look, Appearances.Pick(look, "rider" + n, n * 7919), n * 31 + 5) { Indoors = true, Solid = false };
            p.Place(at, (float)rng.NextDouble() * 6.28f);
            var r = new Rider { Body = p, To = at };
            riders.Add(r);
            return r;
        }

        void Clear()
        {
            foreach (var r in riders) r.Body.Destroy();
            riders.Clear();
        }

        // ------------------------------------------------------------------ looks

        public void Draw(CityView city, CityCamera camera, LightField light, bool below)
        {
            if (railsShown != below) { railsShown = below; foreach (var m in rails) if (m != null) m.enabled = below; }
            if (below)
            {
                Rect view = Map.Grow(camera.View, Car * 2f);
                foreach (var t in Trains)
                    foreach (float side in new[] { -.5f, .5f })
                    {
                        Vector2 c = t.Line.At(t.S + side * Car * 1.01f, out float heading);
                        if (!view.Contains(c)) continue;
                        cars.Add(c, new Vector2(Car - 2f, 44f), heading, Color.white);
                        windows.Add(c, new Vector2(Car - 2f, 44f), heading, new Color(1, 1, 1, .9f));
                        light.Add(c, 170f, new Color(1f, .9f, .7f), .55f);
                    }
                if (ridersShown) foreach (var r in riders) { r.Body.Show(true); r.Body.Draw(city, camera, light); }
            }
            cars.Flush();
            windows.Flush();
        }
    }
}
