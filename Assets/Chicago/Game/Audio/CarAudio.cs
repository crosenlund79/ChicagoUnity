using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U014: motor cars. There are four engines (a four, a six, a V8, a truck), each recorded ticking over, pulling, cruising, running
    /// fast and shut off; how fast it turns follows the road speed through its gears, and the recordings are faded and bent from
    /// one to the next. Danny's car is heard in full from the seat; the five nearest others from where they are.
    ///
    /// A knock sounds for how hard it was and what it was against (a car, masonry, an iron post): a bump, a hit, a crash, with bent
    /// metal and falling glass after the worst. A car that stays pressed to a wall grinds along it instead of knocking again and again.
    /// </summary>
    public class CarAudio
    {
        /// <summary>One car's engine, tyres and temper.</summary>
        class Motor
        {
            public AudioSource[] Bands;
            public float Revs, Load, Volume, Pitch = 1f, SinceGear = 9f;
            public int Gear;
        }

        class Other { public Engine Engine; public Motor Motor; public Vector2 Was, Way, Nose; public float Away, Bend, Passed, Held, Horn; }

        static readonly string[] Band = { "idle", "pull", "cruise", "fast", "coast" };
        /// <summary>Kind of engine, its own pitch, and the share of top speed each gear reaches.</summary>
        static readonly Dictionary<string, (string kind, float pitch, float[] gears)> Under = new()
        {
            ["sedan"] = ("six", 1f, Three), ["taxi"] = ("four", .96f, Three), ["police"] = ("eight", 1.04f, Three), ["coupe"] = ("four", 1.08f, Three), ["lefty"] = ("eight", .96f, Three), ["cabriolet"] = ("eight", 1.1f, Three),
            ["bakery_van"] = ("four", .88f, Three), ["dump_truck"] = ("truck", .92f, Four), ["school_bus"] = ("truck", 1.06f, Four), ["tow_truck"] = ("truck", 1f, Four), ["works_truck"] = ("truck", 1.03f, Four),
            ["fire_engine"] = ("truck", 1.12f, Four), ["freight_truck"] = ("truck", .88f, Four)
        };
        static float[] Three => new[] { .34f, .63f, 1.04f };
        static float[] Four => new[] { .22f, .42f, .68f, 1.04f };

        public const float Reach = 1100f;

        readonly Sounds sounds;
        readonly Motor mineMotor;
        readonly AudioSource squeal, wetSkid, rough, roll, wetRoll, scrape, scrapeCar, blaze;
        readonly Other[] others = new Other[5];
        readonly Dictionary<object, Vector2> places = new();
        readonly System.Random rng = new(7);
        float skid, time, starting, dragged, draggedCar, sinceBrake = 9f, ruined = -9f, sincePass = 9f;
        bool braked, wasDead, wasPulling;
        Car mine;
        // one collision at a time: how hard the last was, where and when
        float lastHit = -9f, lastHard;
        Vector2 lastAt;

        public CarAudio(Sounds sounds)
        {
            this.sounds = sounds;
            mineMotor = new Motor { Bands = Make("Engine", 5, false) };
            squeal = sounds.Flat("Tyres");
            wetSkid = sounds.Flat("Tyres, wet");
            rough = sounds.Flat("Engine, hit");
            roll = sounds.Flat("Road");
            wetRoll = sounds.Flat("Wet road");
            scrape = sounds.Flat("Scrape");
            scrapeCar = sounds.Flat("Scrape, a car");
            blaze = sounds.Placed("Car fire");
            for (int i = 0; i < others.Length; i++) others[i] = new Other { Motor = new Motor { Bands = Make("Engine " + i, 2, true) } };
        }

        AudioSource[] Make(string name, int n, bool placed)
        {
            var s = new AudioSource[n];
            for (int i = 0; i < n; i++) s[i] = placed ? sounds.Placed(name + (i == 0 ? ", low" : ", high")) : sounds.Flat(name + ", " + Band[i]);
            return s;
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        static float Db(float k) => k <= .002f ? -80f : 20f * Mathf.Log10(k);
        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static (string kind, float pitch, float[] gears) EngineOf(VehicleData t) => t != null && Under.TryGetValue(t.id ?? "", out var u) ? u : ("six", t?.engine_pitch ?? 1f, Three);
        /// <summary>For the smoke run: how fast Danny's engine turns (0 to 1), its gear, how loud each recording is.</summary>
        internal (float revs, int gear, float[] bands) Now => (mineMotor.Revs, mineMotor.Gear, Array.ConvertAll(mineMotor.Bands, b => b.isPlaying ? b.volume : 0));
        internal string LastKnock { get; private set; } = "";
        internal float LastImpact { get; private set; }
        internal int Knocks { get; private set; }

        public void Update(Car danny, List<Engine> traffic, float dt, float rain = 0, Car fire = null)
        {
            time += dt;
            sounds.Keep(blaze, "fx/fire", fire == null ? -80f : -5f, Bus.Effects);
            if (fire != null) sounds.Put(blaze, fire.Pos, 750f);
            if (danny != mine)
            {
                // in behind the wheel: the starter; a dead engine only turns over
                if (danny != null && time > 2f && danny.Speed < 30f)
                {
                    bool dead = danny.Damage.EngineDead;
                    sounds.Play(dead ? "vehicles/starter_fail" : "vehicles/starter", -6f, 1f, Bus.Vehicles);
                    starting = dead ? 0 : 1.35f;
                }
                mine = danny;
                wasDead = danny?.Damage.EngineDead ?? false;
                mineMotor.Gear = 0;
                mineMotor.Revs = 0;
                wasPulling = false;
            }
            if (danny != null) Mine(danny, dt, rain); else Still(dt);
            Theirs(traffic, dt, rain, danny == null || danny.Speed < 60f);
        }

        void Still(float dt)
        {
            foreach (var b in mineMotor.Bands) sounds.Keep(b, b.clip != null ? NameOf(b) : "vehicles/engine/six_idle", -80, Bus.Vehicles);
            foreach (var (s, n) in new[] { (squeal, "vehicles/tire_squeal"), (wetSkid, "vehicles/skid_wet"), (rough, "vehicles/engine_rough"), (roll, "vehicles/roll"), (wetRoll, "vehicles/roll_wet"), (scrape, "vehicles/scrape"), (scrapeCar, "vehicles/scrape_car") }) sounds.Keep(s, n, -80, Bus.Vehicles);
            dragged = draggedCar = skid = 0;
            mineMotor.Volume = 0;
        }

        readonly Dictionary<AudioSource, string> names = new();
        string NameOf(AudioSource s) => names.TryGetValue(s, out var n) ? n : "vehicles/engine/six_idle";
        void Keep(AudioSource s, string name, float db) { names[s] = name; sounds.Keep(s, name, db, Bus.Vehicles); }

        /// <summary>How fast the engine turns (0 ticking over, 1 flat out) for this road speed and foot.</summary>
        void Turn(Motor m, float[] gears, float share, bool pulling, float dt, out int shifted)
        {
            shifted = 0;
            m.SinceGear += dt;
            int g = m.Gear = Mathf.Min(m.Gear, gears.Length - 1);
            if (m.SinceGear > .8f)
            {
                if (g < gears.Length - 1 && share > gears[g] * (pulling ? .95f : .8f)) shifted = 1;
                else if (g > 0 && share < gears[g - 1] * (pulling ? .74f : .55f)) shifted = -1;
                if (shifted != 0) { m.Gear += shifted; m.SinceGear = 0; g = m.Gear; }
            }
            float turning = share / gears[g];
            if (pulling && g == 0) turning = Mathf.Max(turning, .34f);   // the clutch slips as it moves off
            float want = Mathf.Clamp01(turning * .92f), k = m.SinceGear < .28f ? 9f : want > m.Revs ? 5.5f : 3.6f;
            bool changing = m.SinceGear < .28f && shifted == 0;
            m.Load = Mathf.Lerp(m.Load, changing ? 0 : pulling ? Mathf.Lerp(1f, .45f, share * share) : 0, 1f - Mathf.Exp(-dt / .13f));
            m.Revs = Mathf.Lerp(m.Revs, want, 1f - Mathf.Exp(-dt * k));
        }

        void Mine(Car c, float dt, float rain)
        {
            var m = mineMotor;
            var (kind, own, gears) = EngineOf(c.Type);
            float speed = Mathf.Abs(c.Model.ForwardSpeed), share = Mathf.Clamp01(speed / c.Type.@params.max_speed);
            bool pulling = (c.Throttle || c.Brake && c.Model.ForwardSpeed < -5f) && !c.Handbrake && !(c.Brake && c.Model.ForwardSpeed > 5f), dead = c.Damage.EngineDead;
            int hurt = c.Damage.Level[CarDamage.Front];
            Turn(m, gears, share, pulling, dt, out int shifted);
            if (shifted != 0 && !dead && share > .06f)
                sounds.Play(hurt > 0 && rng.Next(3) == 0 || shifted < 0 && rng.Next(14) == 0 ? "vehicles/gear_grind" : "vehicles/gear", shifted > 0 ? -13f : -16f, 1f, Bus.Vehicles);
            if (dead && !wasDead) sounds.Play("vehicles/engine_die", -3f, 1f, Bus.Vehicles);
            wasDead = dead;
            // foot off at speed: now and then an old exhaust, or a hurt engine, bangs
            if (wasPulling && !pulling && m.Revs > .62f && !dead && rng.Next(hurt > 0 ? 4 : 16) == 0) sounds.Later(.18f, () => sounds.Play("vehicles/backfire", -7f, 1f, Bus.Vehicles));
            wasPulling = pulling;

            starting -= dt;
            bool runs = !dead && starting <= 0;
            m.Volume = Mathf.MoveTowards(m.Volume, runs ? 1f : 0, dt * (runs ? 2.2f : 5f));
            float r = m.Revs, load = m.Load, waver = 1f + .008f * Mathf.Sin(time * 1.7f) + (hurt > 0 ? .02f * hurt * Mathf.Sin(time * 9.3f) * Mathf.Sin(time * 2.1f) : 0);
            float slow = 1f - Step(.1f, .36f, r), fast = Step(.6f, .88f, r), mid = Mathf.Max(0, 1f - slow - fast), coasting = pulling ? 0 : Step(.22f, .4f, r) * (1f - load);
            float loud = -7f + 5f * r + 2.5f * load - (hurt > 1 ? 4f : 0);
            float[] share5 = { slow, (mid + fast * .35f) * load, mid * (1f - load) * (1f - coasting * .75f) + slow * load * .4f, fast * (.45f + .55f * load), (mid + fast * .5f) * coasting };
            float[] bend = { Mathf.Lerp(.94f, 1.5f, r / .36f), Mathf.Lerp(.74f, 1.3f, (r - .2f) / .65f), Mathf.Lerp(.76f, 1.28f, (r - .2f) / .65f), Mathf.Lerp(.84f, 1.12f, (r - .6f) / .4f), Mathf.Lerp(.78f, 1.25f, (r - .2f) / .7f) };
            for (int i = 0; i < 5; i++)
            {
                m.Bands[i].pitch = bend[i] * own * waver;
                Keep(m.Bands[i], $"vehicles/engine/{kind}_{Band[i]}", loud + Db(Mathf.Sqrt(Mathf.Clamp01(share5[i])) * m.Volume));
            }
            rough.pitch = Mathf.Lerp(.85f, 1.5f, r) * own;
            Keep(rough, "vehicles/engine_rough", !runs || hurt < 1 ? -80f : loud - (hurt > 1 ? 1f : 8f));

            // the road
            float road = Mathf.Clamp01(c.Speed / c.Type.@params.max_speed), wet = Mathf.Clamp01(rain * 1.6f), under = road < .03f ? -80f : -11f + 1.2f * Db(road);
            roll.pitch = .72f + .5f * road;
            wetRoll.pitch = .78f + .4f * road;
            Keep(roll, "vehicles/roll", under - 14f * wet);
            Keep(wetRoll, "vehicles/roll_wet", wet < .05f ? -80f : under - 1f + Db(wet));
            float slip = Mathf.Abs(c.Model.Slip), want = slip > 70f || (c.Handbrake && c.Speed > 60f) ? Mathf.Clamp(Mathf.Max(slip, c.Speed * .5f) / 300f, .15f, .8f) : 0;
            skid = Mathf.MoveTowards(skid, want, dt * (want > skid ? 6f : 3.5f));
            squeal.pitch = .9f + .18f * Mathf.Clamp01(c.Speed / 400f);
            wetSkid.pitch = .88f + .2f * Mathf.Clamp01(c.Speed / 400f);
            Keep(squeal, "vehicles/tire_squeal", Db(skid) - 6f - 13f * wet);
            Keep(wetSkid, "vehicles/skid_wet", wet < .05f ? -80f : Db(skid) - 5f + Db(wet));
            dragged = Mathf.MoveTowards(dragged, 0, dt * 3.2f);
            draggedCar = Mathf.MoveTowards(draggedCar, 0, dt * 3.2f);
            scrape.pitch = scrapeCar.pitch = .82f + .32f * road;
            Keep(scrape, "vehicles/scrape", Db(dragged) - 5f);
            Keep(scrapeCar, "vehicles/scrape_car", Db(draggedCar) - 6f);
            sinceBrake += dt;
            bool braking = c.Brake && c.Model.ForwardSpeed > 150f && !c.Handbrake;
            if (braking && !braked && sinceBrake > 1.6f) { sinceBrake = 0; sounds.Play("vehicles/brakes", -19f + 9f * share - 5f * wet, 1f, Bus.Vehicles); }
            braked = braking;
        }

        void Theirs(List<Engine> near, float dt, float rain, bool listening)
        {
            Vector2 ear = sounds.Ear;
            places.Clear();
            foreach (var e in near) places[e.Key] = e.Pos;
            near.Sort((a, b) => (a.Pos - ear).sqrMagnitude.CompareTo((b.Pos - ear).sqrMagnitude));
            sincePass += dt;
            if (near.Count > others.Length) near.RemoveRange(others.Length, near.Count - others.Length);
            foreach (var v in others)   // who is heard already keeps their voice
            {
                int i = near.Count - 1;
                while (i >= 0 && near[i].Key != v.Engine.Key) i--;
                v.Engine = i >= 0 ? near[i] : default;
                if (i >= 0) near.RemoveAt(i);
            }
            foreach (var v in others)
            {
                bool fresh = false;
                if (v.Engine.Key == null && near.Count > 0) { v.Engine = near[^1]; near.RemoveAt(near.Count - 1); fresh = true; }
                var e = v.Engine;
                var m = v.Motor;
                if (e.Key == null) { m.Volume = 0; foreach (var b in m.Bands) sounds.Keep(b, NameOf(b), -80, Bus.Vehicles); continue; }
                var (kind, own, gears) = EngineOf(e.Type);
                float share = Mathf.Clamp01(e.Speed / e.Type.@params.max_speed), away = (e.Pos - ear).magnitude;
                if (fresh) { v.Was = e.Pos; v.Way = v.Nose = Vector2.zero; v.Held = 0; v.Horn = 3f; v.Away = away; v.Bend = 1f; m.Gear = 0; m.Volume = 0; m.Revs = share; }
                Turn(m, gears, share, share > .05f, dt, out _);
                // what comes on sounds a little higher than what goes away
                if (dt > 0) v.Bend = Mathf.Lerp(v.Bend, 1f - Mathf.Clamp((away - v.Away) / dt * Acoustics.Metre / 343f, -.09f, .09f), 1f - Mathf.Exp(-dt / .12f));
                v.Away = away;
                if (dt > 0) { v.Way = Vector2.Lerp(v.Way, (e.Pos - v.Was) / dt, 1f - Mathf.Exp(-dt / .1f)); v.Was = e.Pos; }
                if (e.Speed > 40f && v.Way.sqrMagnitude > 900f) v.Nose = v.Way.normalized;
                // kept standing by Danny right before it, a driver leans on the horn after a while
                bool inTheWay = e.Speed < 8f && v.Nose != Vector2.zero && away < 190f && Vector2.Dot(ear - e.Pos, v.Nose) > away * .75f;
                v.Held = inTheWay ? v.Held + dt : 0;
                if (v.Held > v.Horn) { v.Held = 0; v.Horn = R(3.5f, 9f); sounds.PlayAt("vehicles/horn", e.Pos, -7f, R(.96f, 1.04f), 1300f, Bus.Vehicles); }
                m.Volume = Mathf.MoveTowards(m.Volume, 1f, dt * 2.5f);
                float r = m.Revs, high = Step(.12f, .42f, r), loud = -9f + 5f * r;
                m.Bands[0].pitch = Mathf.Lerp(.92f, 1.45f, r / .4f) * own * v.Bend;
                m.Bands[1].pitch = Mathf.Lerp(.76f, 1.4f, (r - .15f) / .85f) * own * v.Bend;
                foreach (var b in m.Bands) sounds.Put(b, e.Pos, Reach);
                Keep(m.Bands[0], $"vehicles/engine/{kind}_idle", loud + Db(Mathf.Sqrt(1f - high) * m.Volume));
                Keep(m.Bands[1], $"vehicles/engine/{kind}_cruise", loud + Db(Mathf.Sqrt(high) * m.Volume));
            }
            if (listening && sincePass > 1.1f) Passing(ear, rain);
        }

        /// <summary>A car about to go by close to Danny: the rush of it, timed to be loudest as it passes, and carried along with it.</summary>
        void Passing(Vector2 ear, float rain)
        {
            foreach (var v in others)
            {
                if (v.Engine.Key == null || v.Engine.Speed < 105f || time - v.Passed < 4f || !places.TryGetValue(v.Engine.Key, out var at)) continue;
                Vector2 way = v.Way;
                float speed = way.magnitude;
                if (speed < 90f || speed > 700f) continue;
                float left = Vector2.Dot(ear - at, way) / (speed * speed), miss = (at + way * left - ear).magnitude;
                if (left < .7f || left > 1.25f || miss > 210f) continue;
                v.Passed = time;
                sincePass = 0;
                object key = v.Engine.Key;
                Vector2 seen = at;
                sounds.PlayAt(rain > .25f ? "vehicles/passby_wet" : "vehicles/passby", at, -9f + 5f * Mathf.Clamp01(speed / 330f), 1f, 900f, Bus.Vehicles, null, () => seen = places.TryGetValue(key, out var p) ? p : seen);
                return;
            }
        }

        public enum Against { Wall, Car, Post }

        /// <summary>How hard (closing speed, pixels a second) a knock must be to be a bump, a hit, a crash.</summary>
        const float Bump = 38f, Hit = 95f, Crash = 200f;

        public void Knock(Car car, float impact, Against what)
        {
            Vector2 at = car.Pos;
            if (car == mine && impact < 110f && car.Speed > 45f)
            {
                float grind = Mathf.Clamp(car.Speed / 320f, .2f, .95f);
                if (what == Against.Car) draggedCar = Mathf.Max(draggedCar, grind); else dragged = Mathf.Max(dragged, grind);
            }
            if (impact < Bump) return;
            // one blow is told by both cars and by many steps: the same again, near by and no harder, is still the same
            float since = time - lastHit;
            if ((at - lastAt).sqrMagnitude < 200f * 200f && (since < .12f && impact < lastHard * 1.6f || since < .9f && impact < lastHard * .8f)) return;
            lastHit = time;
            lastHard = impact;
            lastAt = at;
            float within = impact < Hit ? Mathf.InverseLerp(Bump, Hit, impact) : impact < Crash ? Mathf.InverseLerp(Hit, Crash, impact) : Mathf.InverseLerp(Crash, 360f, impact);
            string name = impact < Hit && what != Against.Post ? "vehicles/bump" : impact < Crash || what == Against.Post
                ? what switch { Against.Car => "vehicles/hit_car", Against.Post => "vehicles/hit_post", _ => "vehicles/hit_wall" } : what == Against.Car ? "vehicles/crash_car" : "vehicles/crash_wall";
            float loud = impact < Hit ? Mathf.Lerp(-1f, 1f, within) : impact < Crash ? Mathf.Lerp(0, 2f, within) : Mathf.Lerp(1f, 3.5f, within);
            LastKnock = name;
            LastImpact = impact;
            Knocks++;
            sounds.PlayAt(name, at, loud, R(.95f, 1.05f) * (car.Type.size.x > 120f ? .9f : 1f), impact < Hit ? 900f : 1900f, Bus.Vehicles);
            if (impact < Hit * 1.25f) return;
            sounds.Later(.07f, () => sounds.PlayAt("vehicles/metal", at, loud - 8f, R(.9f, 1.1f), 1200f, Bus.Vehicles));
            if (impact > Crash) sounds.Later(R(.35f, .5f), () => sounds.PlayAt("vehicles/debris", at, loud - 7f, 1f, 1200f, Bus.Vehicles));
        }

        /// <summary>A car that will not go again.</summary>
        public void Wrecked(Car car)
        {
            if (time - ruined < .3f) return;
            ruined = time;
            sounds.PlayAt("vehicles/wreck", car.Pos, 3f, R(.94f, 1.04f), 2400f, Bus.Vehicles);
        }

        public void Struck(Person who, float impact) => sounds.PlayAt("vehicles/struck", who.Pos, Mathf.Lerp(-6f, 3f, Mathf.InverseLerp(60f, 260f, impact)), R(.9f, 1.05f), 1200f, Bus.Vehicles);
    }
}
