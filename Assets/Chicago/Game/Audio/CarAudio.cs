using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Engines, tyres and knocks: Danny's car in full, and the three nearest others. U010.5: it starts, it changes gear, the
    /// road runs under it (wet or dry), its brakes are heard, one that has been hit runs rough and a dead one not at all; knocks
    /// are as hard as they were and no two in a row alike; bodywork drags along a wall; a car going is a wreck, not a low note;
    /// and the nearest fire crackles.
    /// </summary>
    public class CarAudio
    {
        class Voice { public AudioSource Source; public AudioLowPassFilter Filter; public Engine Engine; }

        public const float Reach = 1100f;

        readonly Sounds sounds;
        readonly AudioSource idle, load, squeal, rough, roll, wetRoll, scrape, blaze;
        readonly Voice[] others = new Voice[3];
        readonly System.Random rng = new(7);
        float pitch = .78f, volume = -6f, working, skid, time, lastKnock, starting, dragged, sinceBrake = 9f, sinceGear, ruined;
        int gear, lastSample = -1;
        Car mine;
        bool braked;

        public CarAudio(Sounds sounds)
        {
            this.sounds = sounds;
            idle = sounds.Flat("Engine");
            load = sounds.Flat("Engine load");
            squeal = sounds.Flat("Tyres");
            rough = sounds.Flat("Engine, hit");
            roll = sounds.Flat("Road");
            wetRoll = sounds.Flat("Wet road");
            scrape = sounds.Flat("Scrape");
            blaze = sounds.Placed("Car fire");
            blaze.maxDistance = 750f * Map.Unit;
            for (int i = 0; i < others.Length; i++)
            {
                var s = sounds.Placed("Engine " + i);
                s.maxDistance = Reach * Map.Unit;
                others[i] = new Voice { Source = s, Filter = Sounds.Filter(s) };
            }
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Update(Car danny, List<Engine> traffic, float dt, float rain = 0, Car fire = null)
        {
            time += dt;
            sounds.Keep(blaze, "fx/fire", fire == null ? -80f : -7f, Bus.Effects);
            if (fire != null) blaze.transform.position = Map.ToUnity(fire.Pos, 0);
            if (danny != mine)
            {
                // in behind the wheel: the starter; a dead engine only turns over
                if (danny != null && time > 2f && danny.Speed < 30f) { bool dead = danny.Damage.EngineDead; sounds.Play("vehicles/starter", dead ? -8f : -5f, dead ? .72f : R(.95f, 1.04f)); starting = dead ? 0 : .95f; }
                mine = danny;
                gear = 0;
            }
            if (danny != null) Mine(danny, dt, rain);
            else
            {
                sounds.Keep(idle, "vehicles/engine_loop", -80, Bus.Effects);
                sounds.Keep(load, "vehicles/engine_load", -80, Bus.Effects);
                sounds.Keep(squeal, "vehicles/tire_squeal", -80, Bus.Effects);
                sounds.Keep(rough, "vehicles/engine_rough", -80, Bus.Effects);
                sounds.Keep(roll, "vehicles/roll", -80, Bus.Effects);
                sounds.Keep(wetRoll, "vehicles/roll_wet", -80, Bus.Effects);
                sounds.Keep(scrape, "vehicles/scrape", -80, Bus.Effects);
                dragged = 0;
                pitch = .78f;
                volume = -14f;
                working = skid = 0;
            }
            Theirs(traffic);
        }

        void Mine(Car c, float dt, float rain)
        {
            float speed = Mathf.Abs(c.Model.ForwardSpeed), frac = Mathf.Clamp01(speed / c.Type.@params.max_speed);
            bool pulling = c.Throttle && !c.Brake && !c.Handbrake;
            float wanted = pulling ? Mathf.Lerp(1f, .3f, frac * frac) : 0;
            working = Mathf.Lerp(working, wanted, 1f - Mathf.Exp(-dt / .18f));
            float p = Mathf.Lerp(.78f, 1.3f, Mathf.Pow(frac, .75f)) + .06f * working - (c.Brake && speed > 20f ? .07f : 0);
            p += .007f * Mathf.Sin(time * .27f * Mathf.PI * 2f);
            // three gears: each change lets the engine drop back and climb again
            sinceGear += dt;
            int g = frac > (gear > 1 ? .56f : .64f) ? 2 : frac > (gear > 0 ? .24f : .32f) ? 1 : 0;
            if (g != gear && sinceGear > .7f) { if (g > gear || frac > .12f) sounds.Play("vehicles/gear", -15f, R(.92f, 1.08f)); gear = g; sinceGear = 0; }
            if (pulling && sinceGear < .55f && gear > 0) p -= .13f * (1f - sinceGear / .55f);
            pitch = Mathf.Lerp(pitch, p * c.Type.engine_pitch, 1f - Mathf.Exp(-dt / .12f));
            volume = Mathf.Lerp(volume, Mathf.Lerp(-6f, -1f, frac), 1f - Mathf.Exp(-dt / .15f));
            idle.pitch = load.pitch = pitch;
            bool runs = !c.Damage.EngineDead && (starting -= dt) <= 0;
            int hurt = c.Damage.Level[CarDamage.Front];
            rough.pitch = pitch * 1.05f;
            sounds.Keep(rough, "vehicles/engine_rough", !runs || hurt < 1 ? -80f : volume - (hurt > 1 ? 4f : 11f), Bus.Effects);
            sounds.Keep(idle, "vehicles/engine_loop", runs ? volume - (hurt > 1 ? 8f : 4f) : -80f, Bus.Effects);
            sounds.Keep(load, "vehicles/engine_load", !runs || working < .05f ? -80f : volume - 7f + 20f * Mathf.Log10(Mathf.Clamp01((working - .05f) / .6f) + .001f), Bus.Effects);

            float slip = Mathf.Abs(c.Model.Slip);
            float want = slip > 70f || (c.Handbrake && c.Speed > 60f) ? Mathf.Clamp(Mathf.Max(slip, c.Speed * .5f) / 300f, .15f, .8f) : 0;
            skid = Mathf.MoveTowards(skid, want, dt * (want > skid ? 6f : 3.5f));
            squeal.pitch = .92f + .16f * Mathf.Clamp01(c.Speed / 400f);
            float road = Mathf.Clamp01(c.Speed / c.Type.@params.max_speed), wet = Mathf.Clamp01(rain * 1.6f);
            float under = road < .04f ? -80f : -11f + 20f * Mathf.Log10(road);
            roll.pitch = .7f + .5f * road;
            wetRoll.pitch = .75f + .4f * road;
            sounds.Keep(roll, "vehicles/roll", under - 14f * wet, Bus.Effects);
            sounds.Keep(wetRoll, "vehicles/roll_wet", wet < .05f ? -80f : under - 2f + 20f * Mathf.Log10(wet), Bus.Effects);
            dragged = Mathf.MoveTowards(dragged, 0, dt * 3.5f);
            scrape.pitch = .85f + .3f * road;
            sounds.Keep(scrape, "vehicles/scrape", dragged < .02f ? -80f : -7f + 20f * Mathf.Log10(dragged), Bus.Effects);
            sinceBrake += dt;
            bool braking = c.Brake && c.Model.ForwardSpeed > 150f && !c.Handbrake;
            if (braking && !braked && sinceBrake > 1.4f) { sinceBrake = 0; sounds.Play("vehicles/brakes", -20f + 9f * frac, R(.92f, 1.06f)); }
            braked = braking;
            sounds.Keep(squeal, "vehicles/tire_squeal", skid <= .01f ? -80f : 20f * Mathf.Log10(skid) - 3f, Bus.Effects);
        }

        void Theirs(List<Engine> near)
        {
            Vector2 ear = sounds.Ear;
            while (near.Count > others.Length)
            {
                int far = 0;
                for (int i = 1; i < near.Count; i++) if ((near[i].Pos - ear).sqrMagnitude > (near[far].Pos - ear).sqrMagnitude) far = i;
                near.RemoveAt(far);
            }
            foreach (var v in others)   // who is heard already keeps their voice
            {
                int i = near.Count - 1;
                while (i >= 0 && near[i].Key != v.Engine.Key) i--;
                v.Engine = i >= 0 ? near[i] : default;
                if (i >= 0) near.RemoveAt(i);
            }
            foreach (var v in others)
            {
                if (v.Engine.Key == null && near.Count > 0) { v.Engine = near[^1]; near.RemoveAt(near.Count - 1); }
                var e = v.Engine;
                if (e.Key == null) { sounds.Keep(v.Source, "vehicles/engine_loop", -80, Bus.Street); continue; }
                float frac = Mathf.Clamp01(e.Speed / e.Type.@params.max_speed);
                v.Source.transform.position = Map.ToUnity(e.Pos, 0);
                v.Source.pitch = (.62f + .55f * frac) * e.Type.engine_pitch;
                bool walled = sounds.Walled(e.Pos);
                v.Filter.cutoffFrequency = walled ? 650f : 22000f;
                sounds.Keep(v.Source, "vehicles/engine_loop", -15f + 6f * frac - (walled ? 6f : 0), Bus.Street);
            }
        }

        public void Knock(Car car, float impact, bool onCar)
        {
            if (!onCar && impact < 110f && car == mine && car.Speed > 45f) dragged = Mathf.Max(dragged, Mathf.Clamp(car.Speed / 320f, .2f, .9f));
            if (impact < 40f || time - lastKnock < .12f) return;
            lastKnock = time;
            float loud = 20f * Mathf.Log10(Mathf.Clamp(impact / 350f, .2f, 1f));
            sounds.PlayAt(onCar ? "vehicles/impact_car" : "vehicles/impact_wall", car.Pos, loud - (impact > 170f ? 3f : 1f), R(.9f, 1.08f));
            sounds.PlayAt($"vehicles/{(impact > 170f ? "crash" : "knock")}_{Another()}", car.Pos, loud + (impact > 170f ? 2f : 0), R(.9f, 1.1f));
        }

        /// <summary>One of three, and not the one before.</summary>
        int Another()
        {
            int n = lastSample < 0 ? rng.Next(3) : (lastSample + 1 + rng.Next(2)) % 3;
            lastSample = n;
            return n + 1;
        }

        /// <summary>A car that will not go again.</summary>
        public void Wrecked(Car car)
        {
            if (time - ruined < .3f) return;
            ruined = time;
            sounds.PlayAt("vehicles/wreck", car.Pos, 4f, R(.92f, 1.05f), 1700f);
        }

        public void Struck(Person who) => sounds.PlayAt("fight/punch_landed", who.Pos, 0, R(.62f, .74f));
    }
}
