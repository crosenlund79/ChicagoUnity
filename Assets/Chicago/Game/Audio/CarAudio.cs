using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Engines, tyres and knocks: Danny's car in full, and the three nearest others.</summary>
    public class CarAudio
    {
        class Voice { public AudioSource Source; public AudioLowPassFilter Filter; public Car Car; }

        readonly Sounds sounds;
        readonly AudioSource idle, load, squeal;
        readonly Voice[] others = new Voice[3];
        readonly System.Random rng = new(7);
        readonly List<Car> near = new();
        float pitch = .78f, volume = -6f, working, skid, time, lastKnock;

        public CarAudio(Sounds sounds)
        {
            this.sounds = sounds;
            idle = sounds.Flat("Engine");
            load = sounds.Flat("Engine load");
            squeal = sounds.Flat("Tyres");
            for (int i = 0; i < others.Length; i++)
            {
                var s = sounds.Placed("Engine " + i);
                s.maxDistance = 1100f * Map.Unit;
                others[i] = new Voice { Source = s, Filter = Sounds.Filter(s) };
            }
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Update(Car danny, IEnumerable<Car> traffic, float dt)
        {
            time += dt;
            if (danny != null) Mine(danny, dt);
            else
            {
                sounds.Keep(idle, "vehicles/engine_loop", -80, Bus.Effects);
                sounds.Keep(load, "vehicles/engine_load", -80, Bus.Effects);
                sounds.Keep(squeal, "vehicles/tire_squeal", -80, Bus.Effects);
                pitch = .78f;
                volume = -14f;
                working = skid = 0;
            }
            Theirs(traffic);
        }

        void Mine(Car c, float dt)
        {
            float speed = Mathf.Abs(c.Model.ForwardSpeed), frac = Mathf.Clamp01(speed / c.Type.@params.max_speed);
            bool pulling = c.Throttle && !c.Brake && !c.Handbrake;
            float wanted = pulling ? Mathf.Lerp(1f, .3f, frac * frac) : 0;
            working = Mathf.Lerp(working, wanted, 1f - Mathf.Exp(-dt / .18f));
            float p = Mathf.Lerp(.78f, 1.3f, Mathf.Pow(frac, .75f)) + .06f * working - (c.Brake && speed > 20f ? .07f : 0);
            p += .007f * Mathf.Sin(time * .27f * Mathf.PI * 2f);
            pitch = Mathf.Lerp(pitch, p * c.Type.engine_pitch, 1f - Mathf.Exp(-dt / .12f));
            volume = Mathf.Lerp(volume, Mathf.Lerp(-6f, -1f, frac), 1f - Mathf.Exp(-dt / .15f));
            idle.pitch = load.pitch = pitch;
            sounds.Keep(idle, "vehicles/engine_loop", volume - 4f, Bus.Effects);
            sounds.Keep(load, "vehicles/engine_load", working < .05f ? -80f : volume - 7f + 20f * Mathf.Log10(Mathf.Clamp01((working - .05f) / .6f) + .001f), Bus.Effects);

            float slip = Mathf.Abs(c.Model.Slip);
            float want = slip > 70f || (c.Handbrake && c.Speed > 60f) ? Mathf.Clamp(Mathf.Max(slip, c.Speed * .5f) / 300f, .15f, .8f) : 0;
            skid = Mathf.MoveTowards(skid, want, dt * (want > skid ? 6f : 3.5f));
            squeal.pitch = .92f + .16f * Mathf.Clamp01(c.Speed / 400f);
            sounds.Keep(squeal, "vehicles/tire_squeal", skid <= .01f ? -80f : 20f * Mathf.Log10(skid) - 3f, Bus.Effects);
        }

        void Theirs(IEnumerable<Car> traffic)
        {
            Vector2 ear = sounds.Ear;
            near.Clear();
            foreach (var c in traffic) if (c.Active && c.Driven && (c.Pos - ear).sqrMagnitude < 1100f * 1100f) near.Add(c);
            near.Sort((a, b) => (a.Pos - ear).sqrMagnitude.CompareTo((b.Pos - ear).sqrMagnitude));
            if (near.Count > others.Length) near.RemoveRange(others.Length, near.Count - others.Length);
            foreach (var v in others) if (v.Car != null && !near.Contains(v.Car)) v.Car = null;
            foreach (var c in near)
            {
                bool heard = false;
                foreach (var v in others) heard |= v.Car == c;
                if (heard) continue;
                foreach (var v in others) if (v.Car == null) { v.Car = c; break; }
            }
            foreach (var v in others)
            {
                if (v.Car == null) { sounds.Keep(v.Source, "vehicles/engine_loop", -80, Bus.Street); continue; }
                float frac = Mathf.Clamp01(v.Car.Speed / v.Car.Type.@params.max_speed);
                v.Source.transform.position = Map.ToUnity(v.Car.Pos, 0);
                v.Source.pitch = (.62f + .55f * frac) * v.Car.Type.engine_pitch;
                bool walled = sounds.Walled(v.Car.Pos);
                v.Filter.cutoffFrequency = walled ? 650f : 22000f;
                sounds.Keep(v.Source, "vehicles/engine_loop", -15f + 6f * frac - (walled ? 6f : 0), Bus.Street);
            }
        }

        public void Knock(Car car, float impact, bool onCar)
        {
            if (impact < 40f || time - lastKnock < .12f) return;
            lastKnock = time;
            sounds.PlayAt(onCar ? "vehicles/impact_car" : "vehicles/impact_wall", car.Pos, 20f * Mathf.Log10(Mathf.Clamp(impact / 350f, .2f, 1f)), R(.92f, 1.06f));
        }

        public void Struck(Person who) => sounds.PlayAt("fight/punch_landed", who.Pos, 0, R(.62f, .74f));
    }
}
