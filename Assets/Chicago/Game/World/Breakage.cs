using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: what the street's damage looks like while it waits for the crews. A hydrant knocked off its stand throws a
    /// jet of water across the pavement in a mist, and the street round it goes wet; a lamp hit by a car or a bullet
    /// spits sparks, flickers and goes dark over a scatter of glass. And the crews' work: the hoses from the engine and the
    /// water they play on a fire, the steam coming off it, the chain from a tow truck, the repair gang's ladder.
    /// Nothing here is saved: it is drawn from the jobs that stand open.
    /// </summary>
    public class Breakage
    {
        struct Drop { public Vector2 Pos, Vel; public float Age, Life, Size, Grow; public Color Color; public int Kind; }

        const int Water = 0, Spark = 1, Mist = 2;
        readonly DynamicQuads water, sparks, stumps, wet, glass, lines, ladders;
        readonly List<Drop> drops = new();
        readonly Dictionary<int, float> flicker = new();   // lamp -> seconds of flickering left (going out, or coming back on)
        readonly List<(Vector2 pos, float size, float left)> drying = new();
        readonly System.Random rng = new(1871);
        readonly Sounds sounds;
        readonly AudioSource[] loops = new AudioSource[2];

        public Breakage(Transform parent, Sounds sounds)
        {
            this.sounds = sounds;
            water = new DynamicQuads(parent, "Water", Art.World("fx/steam", Lit.Street), Z.Order(Z.Steam, 1));
            sparks = new DynamicQuads(parent, "Sparks", Art.World("fx/spark", Lit.Unlit, additive: true), Z.Order(Z.RaisedGlow, 3));
            stumps = new DynamicQuads(parent, "Broken hydrants", Art.World(Art.Has("props/hydrant_broken") ? "props/hydrant_broken" : "props/hydrant", Lit.Street), Z.Order(Z.Prop, 1));
            wet = new DynamicQuads(parent, "Wet street", Art.World("decals/puddle", Lit.Street), Z.Order(Z.Decal, 3));
            glass = new DynamicQuads(parent, "Broken glass", Art.World(Art.Has("decals/glass") ? "decals/glass" : "fx/spark", Lit.Street), Z.Order(Z.Decal, 4));
            lines = new DynamicQuads(parent, "Hoses and chains", Art.World(null, Lit.Street), Z.Order(Z.Actor, -2));
            ladders = new DynamicQuads(parent, "Ladders", Art.World(Art.Has("props/works_ladder") ? "props/works_ladder" : "props/barricade", Lit.Street), Z.Order(Z.Raised, 2));
            for (int i = 0; i < loops.Length; i++) loops[i] = sounds.Placed("works/spray");
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Clear()
        {
            drops.Clear();
            flicker.Clear();
            drying.Clear();
        }

        // ------------------------------------------------------------------ the moment it happens

        /// <summary>A lamp's glass goes: sparks fall, it flickers a while, then it is dark.</summary>
        public void Smash(int lamp, Vector2 at)
        {
            flicker[lamp] = R(3f, 6f);
            sounds.PlayAt("works/glass", at, -2f, R(.9f, 1.1f), 1300f);
            for (int k = 0; k < 16; k++)
                drops.Add(new Drop { Kind = Spark, Pos = at + Vector2.up * -2f, Vel = MapMath.FromAngle(R(0, 6.28f)) * R(40f, 150f), Life = R(.35f, .8f), Size = R(5f, 10f), Color = new Color(1f, .85f, .5f) });
        }

        /// <summary>A mended lamp comes back on with a flutter.</summary>
        public void Relit(int lamp) => flicker[lamp] = 1.4f;

        /// <summary>A hydrant goes: a crack, a gush.</summary>
        public void Burst(Vector2 at)
        {
            sounds.PlayAt("works/hydrant", at, 0f, R(.95f, 1.05f), 1400f);
            for (int k = 0; k < 24; k++)
                drops.Add(new Drop { Kind = Water, Pos = at, Vel = MapMath.FromAngle(R(0, 6.28f)) * R(60f, 200f), Life = R(.4f, .9f), Size = R(8f, 16f), Grow = 1.6f, Color = new Color(.85f, .92f, 1f, .6f) });
        }

        /// <summary>The water is off: the street dries in a while.</summary>
        public void Dry(Vector2 at) { for (int k = 0; k < 3; k++) drying.Add((at + Jet(at) * (26f + k * 30f), 1f + k * .25f, 200f)); }

        /// <summary>How brightly a street lamp burns just now: 1 whole, 0 dark, between while it flickers.</summary>
        public float LampOn(int lamp, bool dark)
        {
            if (flicker.TryGetValue(lamp, out float left) && left > 0)
            {
                float t = Time.time * 13f + lamp;
                float on = Mathf.PerlinNoise(t, lamp * .37f) > (dark ? .62f : .38f) ? 1f : .1f;
                return on;
            }
            return dark ? 0 : 1;
        }

        /// <summary>Each broken hydrant throws its water one way, always the same for the same hydrant.</summary>
        static Vector2 Jet(Vector2 at) => MapMath.FromAngle(Mathf.Repeat(at.x * .013f + at.y * .029f, 6.283f));

        // ------------------------------------------------------------------ every frame

        public void Draw(Works works, StreetWorks crews, CityView city, LightField light, Rect view, Vector2 ear, float dt)
        {
            Rect near = Map.Grow(view, 200f);
            foreach (var k in new List<int>(flicker.Keys)) { flicker[k] -= dt; if (flicker[k] <= 0) flicker.Remove(k); }
            // the jobs that show: hydrants spraying, glass under dark lamps
            var spraying = new List<(Vector2 at, float flow)>();
            if (works != null)
                foreach (var j in works.Jobs)
                {
                    Vector2 at = j.At();
                    if (!near.Contains(at)) continue;
                    if (j.Kind == "hydrant")
                    {
                        float flow = crews.Flow.TryGetValue(j.Id, out float f) ? f : 1f;
                        stumps.Add(at, Art.Size("props/hydrant") * .9f, 0, Color.white);
                        float wetness = Mathf.Clamp01((float)(crews.Now() - j.Found) / 18f) * .9f + .3f;
                        for (int k = 0; k < 3; k++) wet.Add(at + Jet(at) * (26f + k * 30f), Art.Size("decals/puddle") * wetness * (1f + k * .25f), (at.x + k) * .7f, new Color(1, 1, 1, .8f));
                        if (flow > .02f) spraying.Add((at, flow));
                    }
                    else if (j.Kind == "lamp" && j.Note != "went out")
                        for (int k = 0; k < 4; k++) glass.Add(at + MapMath.FromAngle(k * 1.7f + at.x) * (6f + k * 5f), Vector2.one * (7f - k), k * 1.1f, new Color(.85f, .9f, .95f, .8f));
                }
            for (int i = drying.Count - 1; i >= 0; i--)
            {
                var d = drying[i];
                d.left -= dt;
                if (d.left <= 0) { drying.RemoveAt(i); continue; }
                drying[i] = d;
                if (near.Contains(d.pos)) wet.Add(d.pos, Art.Size("decals/puddle") * d.size, d.pos.x * .7f, new Color(1, 1, 1, .8f * Mathf.Clamp01(d.left / 120f)));
            }
            foreach (var (at, flow) in spraying) Spray(at, flow, dt, light);
            Crews(crews, dt);
            Step(dt, light);
            Sound(spraying, crews, ear);
            water.Flush(); sparks.Flush(); stumps.Flush(); wet.Flush(); glass.Flush(); lines.Flush(); ladders.Flush();
        }

        void Spray(Vector2 at, float flow, float dt, LightField light)
        {
            Vector2 jet = Jet(at);
            int n = Mathf.RoundToInt(55f * flow * dt + (float)rng.NextDouble());
            for (int k = 0; k < n; k++)
                drops.Add(new Drop
                {
                    Kind = Water, Pos = at + jet * 4f, Vel = MapMath.Rotate(jet, R(-.3f, .3f)) * R(110f, 230f) * (.4f + .6f * flow), Life = R(.45f, .8f),
                    Size = R(7f, 12f), Grow = 1.3f, Color = new Color(.84f, .9f, 1f, .55f)
                });
            if (rng.NextDouble() < 8f * dt * flow)
                drops.Add(new Drop { Kind = Mist, Pos = at + jet * R(20f, 70f), Vel = jet * R(10f, 30f), Life = R(1.2f, 2f), Size = R(26f, 40f), Grow = .8f, Color = new Color(.9f, .94f, 1f, .22f) });
            // the column at the stand
            water.Add(at, Vector2.one * (14f + 3f * Mathf.Sin(Time.time * 17f)) * flow, Time.time * 4f, new Color(.9f, .95f, 1f, .7f * flow));
        }

        void Crews(StreetWorks crews, float dt)
        {
            foreach (var u in crews.Units)
            {
                var t = u.Truck;
                Vector2 f = MapMath.FromAngle(t.Heading);
                if (u.Crew.Service == Works.Fire && u.Phase == "work")
                {
                    Vector2 pump = t.Pos - f * (t.Type.size.x * .15f) + RoadGraph.Right(f) * -(t.Type.size.y * .5f);
                    for (int k = 0; k < u.Men.Count && k < 2; k++)
                    {
                        var m = u.Men[k];
                        Line(pump, m.Pos, 2.4f, new Color(.55f, .46f, .3f));   // canvas hose along the road
                        if (!crews.Hosing(u, k)) continue;
                        Vector2 aim = m.AimPoint, from = m.Pos + (aim - m.Pos).normalized * 10f;
                        int n = Mathf.RoundToInt(40f * dt + (float)rng.NextDouble());
                        for (int q = 0; q < n; q++)
                            drops.Add(new Drop { Kind = Water, Pos = from, Vel = MapMath.Rotate((aim - from).normalized, R(-.08f, .08f)) * R(220f, 300f), Life = (aim - from).magnitude / 260f, Size = R(6f, 9f), Grow = 1.2f, Color = new Color(.82f, .88f, 1f, .6f) });
                        if (rng.NextDouble() < 5f * dt)   // steam off the fire
                            drops.Add(new Drop { Kind = Mist, Pos = aim + MapMath.FromAngle(R(0, 6.28f)) * 8f, Vel = new Vector2(R(-15f, 15f), R(-40f, -20f)), Life = R(1.2f, 2.2f), Size = R(20f, 34f), Grow = 1.4f, Color = new Color(.92f, .92f, .94f, .35f) });
                    }
                }
                if (u.Crew.Service == Works.Tow && u.Load != null || (u.Crew.Service == Works.Tow && u.Phase == "work" && u.Step >= 1))
                {
                    Vector2 hitch = t.Pos - f * (t.Type.size.x * .5f - 4f);
                    Vector2 to = u.Load != null ? u.Load.Pos + (hitch - u.Load.Pos).normalized * (u.Load.Type.size.x * .5f - 2f) : u.Hook;
                    if (u.Load == null && u.Men.Count > 0 && u.Step == 1) to = u.Men[0].Pos;
                    Line(hitch, to, 1.6f, new Color(.2f, .2f, .22f));
                }
                if (u.Crew.Service == Works.Repair && u.Phase == "work" && u.Step == 1 && u.Job is { Kind: "lamp" } lamp)
                {
                    Vector2 at = lamp.At(), out_ = (u.Truck.Pos - at).normalized;
                    ladders.Add(at + out_ * 14f, Art.Has("props/works_ladder") ? Art.Size("props/works_ladder") : new Vector2(30, 9), MapMath.Angle(out_), Color.white, 30f);
                }
            }
        }

        void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 4f) return;
            lines.Add((a + b) * .5f, new Vector2(d.magnitude, width), MapMath.Angle(d), c);
        }

        void Step(float dt, LightField light)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Age += dt;
                if (d.Age >= d.Life) { drops.RemoveAt(i); continue; }
                d.Pos += d.Vel * dt;
                d.Vel *= Mathf.Exp(-(d.Kind == Spark ? 2.5f : 1.2f) * dt);
                drops[i] = d;
                float k = d.Age / d.Life, size = d.Size * (1f + d.Grow * k);
                var c = d.Color;
                c.a *= 1f - k * k;
                if (d.Kind == Spark) { sparks.Add(d.Pos, Vector2.one * size, 0, c); if (i % 4 == 0) light.Add(d.Pos, 40f, new Color(1f, .7f, .35f), .6f * (1 - k)); }
                else water.Add(d.Pos, Vector2.one * size, d.Age * 2f + i, c);
            }
            if (drops.Count > 900) drops.RemoveRange(0, drops.Count - 900);
        }

        /// <summary>The hiss of water: the two nearest sprays (a hydrant, or the hoses at a fire).</summary>
        void Sound(List<(Vector2 at, float flow)> spraying, StreetWorks crews, Vector2 ear)
        {
            var heard = new List<(Vector2 at, float db)>();
            foreach (var (at, flow) in spraying) heard.Add((at, Mathf.Lerp(-30f, -6f, flow)));
            foreach (var u in crews.Units) for (int k = 0; k < 2; k++) if (crews.Hosing(u, k)) heard.Add((u.Men[k].AimPoint, -10f));
            heard.Sort((a, b) => (a.at - ear).sqrMagnitude.CompareTo((b.at - ear).sqrMagnitude));
            for (int i = 0; i < loops.Length; i++)
            {
                var s = loops[i];
                if (i < heard.Count && (heard[i].at - ear).magnitude < 900f)
                {
                    s.transform.position = Map.ToUnity(heard[i].at, 0);
                    s.maxDistance = 900f * Map.Unit;
                    sounds.Keep(s, "works/spray", heard[i].db, Bus.Effects);
                }
                else if (s.isPlaying) s.Stop();
            }
        }
    }
}
