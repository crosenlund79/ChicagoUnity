using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// What the hour and the weather look like: light on street and roofs, fog, rain, lamp streaks on the wet road,
    /// steam, chimney smoke and drifting mist. Reads the clock and the weather; changes neither.
    /// </summary>
    public class SkyView
    {
        struct Puff { public Vector2 Pos, Vel; public float Age, Life, Size, Rot, Spin, Height; }

        static readonly int ViewId = Shader.PropertyToID("_ChView"), EyeId = Shader.PropertyToID("_ChEye"), RoofId = Shader.PropertyToID("_ChRoof"),
            HoleId = Shader.PropertyToID("_ChHole"), FogId = Shader.PropertyToID("_ChFog"), FogTimeId = Shader.PropertyToID("_ChFogTime"),
            NoirId = Shader.PropertyToID("_ChNoir"), RainId = Shader.PropertyToID("_ChRain"), ScreenId = Shader.PropertyToID("_ChScreen"),
            NearId = Shader.PropertyToID("_ChNear"), FarId = Shader.PropertyToID("_ChFar"), VignetteId = Shader.PropertyToID("_ChVignette");
        static readonly float[] Near = { 1f, .72f, .5f }, Parallax = { 1.22f, 1.1f, 1f };
        static readonly Vector2 RainPeriod = new Vector2(12f, 110f) * 1024f;
        const float SplashCell = 34f;

        readonly CityView city;
        readonly GameClock clock;
        readonly Weather weather;
        readonly DynamicQuads reflections, steam, smoke, mist;
        readonly List<Puff> steamPuffs = new(), smokePuffs = new();
        readonly Vector2[] anchors = new Vector2[3];
        readonly System.Random rng = new(1932);
        float splash, flash, time, steamDue, smokeDue;
        Vector2? lastEye;

        /// <summary>The room Danny is in: no rain or fog falls there.</summary>
        public Rect? Indoors;
        /// <summary>How strongly the noir grade works, 0 to 1 (an option).</summary>
        public float Noir = 1f;
        public float Brightness = 1f;
        public float Daylight { get; private set; }
        public float Lamps { get; private set; }
        public Color Tint { get; private set; }
        /// <summary>What falls on everything: the hour's tint and the moon.</summary>
        public Color Ambient => Tint + DayLight.Moon(Daylight);

        public SkyView(CityView city, GameClock clock, Weather weather, Transform parent)
        {
            this.city = city;
            this.clock = clock;
            this.weather = weather;
            reflections = new DynamicQuads(parent, "Lamp streaks", Art.World("fx/reflection", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.Reflection));
            steam = new DynamicQuads(parent, "Steam", Art.World("fx/steam", Lit.Street), Z.Order(Z.Steam));
            smoke = new DynamicQuads(parent, "Chimney smoke", Art.World("fx/steam", Lit.Roof), Z.Order(Z.Smoke));
            mist = new DynamicQuads(parent, "Mist", Art.World("fx/glow", Lit.Unlit), Z.Order(Z.Mist));
        }

        public void Lightning(bool near) => flash = near ? 1f : .55f;

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Update(CityCamera cam, float dt)
        {
            Daylight = clock.Daylight;
            Lamps = DayLight.LampFactor(Daylight);
            float cloud = Mathf.Max(weather.Rain, weather.Fog);
            Tint = DayLight.Tint(Daylight, clock.Warmth, cloud);
            Color roof = Ambient;
            Rect view = cam.View;
            Vector4 b = Map.Bounds(view);
            Shader.SetGlobalVector(ViewId, new Vector4(b.x, b.y, 1f / (b.z - b.x), 1f / (b.w - b.y)));
            Vector2 eye = Map.ToUnity(cam.Eye);
            Shader.SetGlobalVector(EyeId, new Vector4(eye.x, eye.y, cam.Height * Map.Unit, Lamps));
            Shader.SetGlobalVector(RoofId, new Vector4(roof.r, roof.g, roof.b, Daylight));
            Shader.SetGlobalVector(HoleId, Indoors == null ? Vector4.zero : Map.Bounds(Indoors.Value));

            time += dt;
            Color fog = Color.Lerp(new Color(.66f, .7f, .78f), new Color(.88f, .89f, .9f), Daylight);
            Shader.SetGlobalVector(FogId, new Vector4(fog.r, fog.g, fog.b, weather.Fog));
            Shader.SetGlobalFloat(FogTimeId, time);
            city.SetFog(weather.Fog > .01f);
            CityView.SetShade(DayLight.ShadowAlpha(Daylight, cloud));

            Rain(cam, dt);
            float keep = Mathf.Lerp(.1f, .9f, MapMath.Smooth(0, 1, Daylight));
            Shader.SetGlobalVector(NoirId, new Vector4(keep, Noir, 1f - MapMath.Smooth(0, .6f, Daylight), Brightness));
            Shader.SetGlobalFloat(VignetteId, 1f - .8f * Daylight);

            Reflections(cam, view);
            if (city.Jumped)
            {
                // elsewhere at once: the chimneys there have been smoking all along
                city.Jumped = false;
                steamPuffs.Clear();
                smokePuffs.Clear();
                for (int i = 0; i < 40; i++) Puffs(.15f);
            }
            Puffs(dt);
            DrawPuffs(cam, view);
            Mist(cam.Eye);
        }

        void Rain(CityCamera cam, float dt)
        {
            float heavy = weather.Downpour;
            flash = Mathf.MoveTowards(flash, 0, dt / .35f);
            Vector2 moved = lastEye != null && (cam.Eye - lastEye.Value).magnitude < 1500f ? (cam.Eye - lastEye.Value) * cam.Zoom : Vector2.zero;
            lastEye = cam.Eye;
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = anchors[i] + moved * Parallax[i] / Near[i] - new Vector2(0, (980f + 420f * heavy) * dt);
                anchors[i] = new Vector2(Mathf.Repeat(a.x, RainPeriod.x), Mathf.Repeat(a.y, RainPeriod.y));
            }
            splash = Mathf.Repeat(splash + dt * (1.4f + .8f * heavy), 1f);
            Shader.SetGlobalVector(RainId, new Vector4(weather.RainStrength, heavy, weather.Wind, flash * (Indoors == null ? 1f : .35f)));
            Shader.SetGlobalVector(ScreenId, new Vector4(720f * cam.Camera.aspect, 720f, SplashCell * cam.Zoom, splash));
            Shader.SetGlobalVector(NearId, new Vector4(anchors[0].x, anchors[0].y, anchors[1].x, anchors[1].y));
            Shader.SetGlobalVector(FarId, new Vector4(anchors[2].x, anchors[2].y, Mathf.Repeat(cam.Eye.x / SplashCell, 1024f), Mathf.Repeat(cam.Eye.y / SplashCell, 1024f)));
        }

        /// <summary>The wet street smears each lamp's mirror image into a streak towards the viewer.</summary>
        void Reflections(CityCamera cam, Rect view)
        {
            Rect near = Map.Grow(view, 120f);
            float alpha = .5f + .35f * weather.Rain;
            foreach (var cell in city.Standing)
            foreach (var p in cell.Lamps)
            {
                if (!near.Contains(p)) continue;
                Vector2 mirror = cam.Project(p, -CityView.LampHeight * 2.2f), d = mirror - p;
                float span = d.magnitude;
                if (span <= 4f) continue;
                float length = Mathf.Max(span + 26f, 30f);
                reflections.Add(p + d / span * length * .5f, new Vector2(27f, length), MapMath.Angle(d) - Mathf.PI * .5f, new Color(1, .8f, .55f, alpha));
            }
            reflections.Flush();
        }

        void Puffs(float dt)
        {
            int vents = 0;
            float stacks = 0;
            foreach (var c in city.Standing) { vents += c.Vents.Count; foreach (var k in c.Smoke) stacks += k.Rate; }
            steamDue += dt * 4f * vents;
            while (steamDue > 1f)
            {
                steamDue--;
                int n = rng.Next(vents);
                foreach (var c in city.Standing)
                {
                    if (n >= c.Vents.Count) { n -= c.Vents.Count; continue; }
                    steamPuffs.Add(New(c.Vents[n] + MapMath.FromAngle(R(0, 6.28f)) * R(0, 7), new Vector2(1, -.35f), R(10, 22), 4.5f, R(.3f, .55f), 0));
                    break;
                }
            }
            smokeDue += dt * stacks;
            while (smokeDue > 1f)
            {
                smokeDue--;
                float n = R(0, stacks);
                foreach (var c in city.Standing)
                    foreach (var k in c.Smoke)
                    {
                        if (n >= 0 && n < k.Rate) smokePuffs.Add(New(k.Pos + MapMath.FromAngle(R(0, 6.28f)) * R(0, 7), new Vector2(1, -.2f), R(4, 9), 6f, R(.3f, .5f) * k.Size, k.Height));
                        n -= k.Rate;
                    }
            }
            Age(steamPuffs, dt);
            Age(smokePuffs, dt);
        }

        Puff New(Vector2 at, Vector2 dir, float speed, float life, float size, float height) => new()
        {
            Pos = at, Vel = MapMath.Rotate(dir.normalized, R(-.49f, .49f)) * speed, Life = life, Size = size, Height = height, Rot = R(0, 6.28f), Spin = R(-.2f, .2f)
        };

        static void Age(List<Puff> list, float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                p.Age += dt;
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;
                if (p.Age < p.Life) list[i] = p;
                else { list[i] = list[^1]; list.RemoveAt(list.Count - 1); }
            }
        }

        void DrawPuffs(CityCamera cam, Rect view)
        {
            Rect near = Map.Grow(view, 200f);
            Draw(steam, steamPuffs, new Color(.86f, .89f, .94f), .075f);
            Draw(smoke, smokePuffs, new Color(.5f, .52f, .58f), .5f);

            void Draw(DynamicQuads quads, List<Puff> list, Color color, float alpha)
            {
                foreach (var p in list)
                {
                    if (!near.Contains(p.Pos)) continue;
                    float t = p.Age / p.Life;
                    color.a = alpha * (t < .2f ? t / .2f : (1f - t) / .8f);
                    quads.Add(p.Pos, Vector2.one * (64f * p.Size * Mathf.Lerp(.35f, 1f, t)), p.Rot, color, p.Height);
                }
                quads.Flush();
            }
        }

        void Mist(Vector2 eye)
        {
            Color c = new Color(.62f, .68f, .8f) * Tint;
            c.a = .16f * (1f - .85f * Daylight);
            if (Indoors == null)
                for (int k = 0; k < 4; k++)
                {
                    Vector2 rel = new Vector2(k * 523f % 1600f - 800f + time * (9f + k), k * 311f % 900f - 450f + Mathf.Sin(time * .05f + k) * 30f) - eye;
                    rel = new Vector2(Mathf.Repeat(rel.x + 900f, 1800f) - 900f, Mathf.Repeat(rel.y + 520f, 1040f) - 520f);
                    mist.Add(eye + rel, new Vector2(7f, 4.2f) * (128f * (.85f + .12f * k)), 0, c);
                }
            mist.Flush();
        }
    }
}
