using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U003: Rosie's Cafe on Marlowe Avenue (the original's CafeScene and EmergencyResponse, M010): Vince Duggan's green
    /// Packard at the kerb from ten till two, the blast and the fire, the burnt-out wreck and the scorch on the road for two
    /// nights, and the police car, the fire engine and the ambulance that come one after the other and stay the night.
    /// Pictures and sound only; the job's course is the pure CafeJob.
    /// </summary>
    public class CafeScene
    {
        public static readonly Vector2 Car = Widening.Point(-4300, 508), Door = Widening.Point(-4240, 447), Bench = Widening.Point(-3920, 451);
        static readonly Vector2 Approach = Widening.Point(-1740, 555);
        const float FireMinutes = 120f, HoseMinutes = 8f, Speed = 240f, Creep = 70f, CreepDistance = 90f;
        static readonly Vector2 CarSize = new(80, 36);

        class Unit
        {
            public string Look, Sound;
            public Vector2 Size, Stop;
            public float Delay, Along, Length;
            public string State = "waiting";
            public float StoppedAt;
            public SpriteRenderer Sprite;
        }

        readonly SpriteRenderer packard, wreck, scorch, fireball;
        readonly SpriteRenderer[] flames = new SpriteRenderer[5];
        readonly List<Unit> units = new();
        readonly Sounds sounds;
        float since = -1f, ball = -1f, fireFrom = -1f, fireSound;
        bool fireOut;
        int night = -1;

        public CafeScene(Transform parent, Sounds sounds)
        {
            this.sounds = sounds;
            var root = new GameObject("Rosie's Cafe").transform;
            root.SetParent(parent, false);
            scorch = Make(root, "Scorch", "decals/scorch", Car, new Vector2(150, 120), Z.Order(Z.Decal, 3), .4f);
            packard = Make(root, "Packard", "props/packard", Car, CarSize * Widening.Cars, Z.Order(Z.Prop, 2), 0);
            wreck = Make(root, "Wreck", "props/car_wreck", Car, CarSize * Widening.Cars, Z.Order(Z.Prop, 2), .05f);
            for (int k = 0; k < flames.Length; k++)
            {
                flames[k] = Make(root, "Flame", "fx/flame", Car + new Vector2(-26 + k * 13, -4 + (k % 2) * 6), new Vector2(20, 30), Z.Order(Z.Steam, 1), 0, false);
            }
            fireball = Make(root, "Fireball", "fx/fireball", Car, new Vector2(260, 260), Z.Order(Z.Smoke), 0, false);
            (string look, Vector2 size, float delay, string sound, Vector2 stop)[] specs =
            {
                ("cars/police", new Vector2(80, 36), 1.2f, "emergency/siren", Widening.Point(-4130, 528)),
                ("cars/fire_engine", new Vector2(130, 45), 2.6f, "emergency/bell", Widening.Point(-3955, 536)),
                ("cars/ambulance", new Vector2(92, 37), 3.8f, "emergency/bell", Widening.Point(-3785, 532))
            };
            foreach (var s in specs)
            {
                var u = new Unit { Look = s.look, Size = s.size * Widening.Cars, Delay = s.delay, Sound = s.sound, Stop = s.stop, Length = (s.stop - Approach).magnitude };
                u.Sprite = Make(root, s.look, s.look, Approach, u.Size, Z.Order(Z.Prop, 3), 0);
                units.Add(u);
            }
            Hide();
        }

        static SpriteRenderer Make(Transform root, string name, string art, Vector2 at, Vector2 size, int order, float rot, bool lit = true)
        {
            if (!Art.Has(art) || Art.Texture(art) == null) { Debug.LogWarning($"[cafe] no art for {art}"); return null; }
            var r = Art.MakeSprite(root, name, Art.Whole(art), size, order, lit);
            r.transform.position = Map.ToUnity(at, 0);
            r.transform.rotation = Map.Rotation(rot);
            return r;
        }

        static void Show(SpriteRenderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        void Hide()
        {
            Show(packard, false); Show(wreck, false); Show(scorch, false); Show(fireball, false);
            foreach (var f in flames) Show(f, false);
            foreach (var u in units) Show(u.Sprite, false);
        }

        /// <summary>A new night: the street is cleared by morning (the wreck and the scorch keep to the job's nights).</summary>
        public void NewNight()
        {
            units.ForEach(u => { u.State = "waiting"; u.Along = 0; });
            since = -1f;
            ball = -1f;
            fireFrom = -1f;
            fireOut = false;
        }

        /// <summary>It goes: the boom, the ball of fire, the flames; the emergency sets off.</summary>
        public void Blast(int night, float minute)
        {
            this.night = night;
            since = minute;
            fireFrom = minute;
            ball = 0;
            fireOut = false;
            foreach (var u in units) { u.State = "waiting"; u.Along = 0; }
            sounds.PlayAt("fx/blast", Car, 4f, 1f, 3200f);
        }

        public bool Burning(float minute) => fireFrom >= 0 && !fireOut && minute < fireFrom + FireMinutes;

        public void Tick(CafeJob job, int tonight, float minute, float dt)
        {
            Show(packard, job.CarThere(tonight, minute));
            Show(wreck, job.WreckThere(tonight));
            Show(scorch, job.Scorched);
            bool burning = Burning(minute) && night == tonight;
            foreach (var f in flames)
            {
                Show(f, burning);
                if (burning && f != null) f.transform.localScale = new Vector3(f.transform.localScale.x, Mathf.Abs(f.transform.localScale.x) * (1.2f + .35f * Mathf.Sin(Time.time * 9f + f.GetHashCode())), 1);
            }
            if (burning && (fireSound -= dt) <= 0) { fireSound = 3f; sounds.PlayAt("fx/fire", Car, -6f, 1f, 700f); }
            if (ball >= 0)
            {
                ball += dt;
                Show(fireball, ball < 1.2f);
                if (fireball != null && ball < 1.2f) Art.Scale(fireball, Vector2.one * Mathf.Lerp(80f, 300f, ball / 1.2f));
                if (ball >= 1.2f) ball = -1f;
            }
            // the police car, then the fire engine, then the ambulance, along Marlowe Avenue to their places
            if (since < 0 || night != tonight) { foreach (var u in units) Show(u.Sprite, false); return; }
            foreach (var u in units)
            {
                if (u.State == "waiting" && minute >= since + u.Delay) { u.State = "driving"; sounds.PlayAt(u.Sound, Approach, -2f, 1f, 2600f); }
                if (u.State == "driving")
                {
                    float left = u.Length - u.Along;
                    u.Along = Mathf.Min(u.Length, u.Along + (left < CreepDistance ? Creep : Speed) * dt);
                    if (u.Along >= u.Length) { u.State = "stopped"; u.StoppedAt = minute; }
                }
                if (u.State == "stopped" && u.Look == "cars/fire_engine" && !fireOut && minute >= u.StoppedAt + HoseMinutes) fireOut = true;
                Show(u.Sprite, u.State != "waiting");
                if (u.Sprite != null && u.State != "waiting")
                {
                    Vector2 dir = (u.Stop - Approach).normalized;
                    u.Sprite.transform.position = Map.ToUnity(Approach + dir * u.Along, 0);
                    u.Sprite.transform.rotation = Map.Rotation(MapMath.Angle(dir));
                }
            }
        }

        public void Draw(LightField light, float minute)
        {
            if (ball >= 0) light.Add(Car, 1400f * (1f - ball / 1.2f) + 200f, new Color(1f, .85f, .6f), 1.6f * (1f - ball / 1.2f));
            if (Burning(minute)) light.Add(Car, 520f, new Color(1f, .55f, .22f), .9f + .2f * Mathf.Sin(Time.time * 7f));
        }
    }
}
