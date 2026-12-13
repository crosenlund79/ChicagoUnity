using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>The night's weather as two levels on the clock. The same night always has the same course.</summary>
    public class Weather
    {
        readonly struct Step
        {
            public readonly float After;
            public readonly string State;
            public Step(float after, string state) { After = after; State = state; }
        }

        public struct Thunder { public float Minute; public bool Near; }

        const float ChangeMinutes = 18f, DawnAfterDusk = 600f, ThunderStep = 14f;

        static Step[] S(params object[] v)
        {
            var o = new Step[v.Length / 2];
            for (int i = 0; i < o.Length; i++) o[i] = new Step(Convert.ToSingle(v[i * 2]), (string)v[i * 2 + 1]);
            return o;
        }

        static readonly Step[][] FirstNights =
        {
            S(0, "rain", 150, "rain_fog", 330, "fog"), S(0, "clear", 200, "fog", 420, "clear"), S(0, "clear", 260, "rain", 380, "clear")
        };
        static readonly Step[][] Nights =
        {
            S(0, "clear"), S(0, "rain", 240, "clear"), S(0, "clear", 180, "fog"),
            S(0, "fog", 120, "rain_fog", 300, "rain", 420, "clear"), S(0, "clear", 220, "rain")
        };
        static readonly Step[][] Days =
        {
            S(0, "fog", 150, "clear"), S(0, "clear"), S(0, "clear", 400, "rain", 520, "clear"), S(0, "rain", 210, "clear"),
            S(0, "clear"), S(0, "clear", 690, "fog"), S(60, "clear", 300, "rain", 360, "rain_fog", 480, "clear")
        };

        public float Rain, Fog, Minute;
        public int Night;
        string forced = "";
        Step[] course = Nights[0], day = Days[1];

        static Vector2 Level(string s) => s switch
        {
            "rain" => new Vector2(1, 0),
            "fog" => new Vector2(0, 1),
            "rain_fog" => new Vector2(.85f, .8f),
            _ => Vector2.zero
        };

        public void BeginNight(int n, float minute, bool keep = false)
        {
            Night = n;
            Minute = minute;
            course = n >= 1 && n <= 3 ? FirstNights[n - 1] : Nights[new System.Random(1932010 + n * 104729).Next(Nights.Length)];
            day = Days[new System.Random(1932777 + n * 7919).Next(Days.Length)];
            if (!keep) Snap();
        }

        public void Snap() { Vector2 l = Level(Target); Rain = l.x; Fog = l.y; }

        /// <summary>Force a state at once (screenshots, tests); empty goes back to the night's course.</summary>
        public void Force(string state) { forced = state; if (state != "") Snap(); }

        string Target
        {
            get
            {
                if (forced != "") return forced;
                float since = Minute - GameClock.StartMinute;
                var list = since >= DawnAfterDusk ? day : course;
                if (since >= DawnAfterDusk) since -= DawnAfterDusk;
                string s = "clear";
                foreach (var step in list) if (since >= step.After) s = step.State;
                return s;
            }
        }

        public void Advance(float minute)
        {
            float dt = Mathf.Max(0, minute - Minute);
            Minute = minute;
            Vector2 l = Level(Target);
            Rain = Mathf.MoveTowards(Rain, l.x, dt / ChangeMinutes);
            Fog = Mathf.MoveTowards(Fog, l.y, dt / ChangeMinutes);
        }

        public float Downpour => DownpourAt(Minute);
        float DownpourAt(float m) => Rain <= 0 ? 0 : MapMath.Smooth(.55f, .95f, Mathf.Sin(m * .045f + Night * 2.1f)) * Rain;

        public float RainStrength
        {
            get
            {
                float t = Minute * .35f + Night * 13f;
                return Mathf.Clamp01(Rain * (.66f + .12f * Mathf.Sin(t) + .06f * Mathf.Sin(t * 2.7f + 1.3f)) + .36f * Downpour);
            }
        }

        public float Wind => .16f + .18f * Mathf.Sin(Minute * .05f + Night * .7f) + .12f * Downpour;

        readonly List<Thunder> claps = new();

        /// <summary>Claps of thunder after one minute and up to another; only in a downpour.</summary>
        public List<Thunder> ThunderBetween(float from, float to)
        {
            var o = claps;
            o.Clear();
            if (to <= from || Rain <= 0) return o;
            int k0 = Mathf.FloorToInt((from - GameClock.StartMinute) / ThunderStep), k1 = Mathf.FloorToInt((to - GameClock.StartMinute) / ThunderStep);
            for (int k = k0; k <= k1; k++)
            {
                float m = GameClock.StartMinute + k * ThunderStep + Hash(Night, k) * ThunderStep * .7f;
                if (m <= from || m > to || DownpourAt(m) < .35f || Hash(Night + 77, k) < .4f) continue;
                o.Add(new Thunder { Minute = m, Near = Hash(Night + 151, k) < .3f });
            }
            return o;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint x = (uint)(a * 374761393L + b * 668265263L);
                x = (uint)((x ^ (x >> 13)) * 1274126177UL);
                x ^= x >> 16;
                return (x & 0xFFFF) / 65535f;
            }
        }
    }
}
