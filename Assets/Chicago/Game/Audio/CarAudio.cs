using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Engines, tyres and knocks: Danny's car in full, and the three nearest others.</summary>
    public class CarAudio
    {
        class Voice { public AudioSource Source; public AudioLowPassFilter Filter; public Engine Engine; }

        public const float Reach = 1100f;

        readonly Sounds sounds;
        readonly AudioSource idle, load, squeal;
        readonly Voice[] others = new Voice[3];
        readonly System.Random rng = new(7);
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
                s.maxDistance = Reach * Map.Unit;
                others[i] = new Voice { Source = s, Filter = Sounds.Filter(s) };
            }
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Update(Car danny, List<Engine> traffic, float dt)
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
            if (impact < 40f || time - lastKnock < .12f) return;
            lastKnock = time;
            sounds.PlayAt(onCar ? "vehicles/impact_car" : "vehicles/impact_wall", car.Pos, 20f * Mathf.Log10(Mathf.Clamp(impact / 350f, .2f, 1f)), R(.92f, 1.06f));
        }

        public void Struck(Person who) => sounds.PlayAt("fight/punch_landed", who.Pos, 0, R(.62f, .74f));
    }
}
