using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>A new game's first half minute: Danny tells how things stand while the camera drifts up Marlowe Avenue to his door.</summary>
    public class Opening
    {
        const float Tail = .7f, Outro = .9f, FadeIn = 1.6f;

        static readonly (float from, float to, string text)[] Cues =
        {
            (0f, 2.4f, "Chicago. 1932."), (2.84f, 5.4f, "Everybody's broke. Nobody's honest."), (5.74f, 8.9f, "And somehow everybody's got money for booze."),
            (9.46f, 12.2f, "Name's Danny Mercer. They call me Dimes."), (12.58f, 14.2f, "I work for a fella named Rourke."),
            (14.44f, 17f, "He gets his cut. I get what's left."), (17.94f, 20.9f, "Funny thing is, there ain't usually much left."), (21.48f, 23.4f, "Well... better get to work.")
        };

        readonly Sounds sounds;
        readonly Hud hud;
        readonly CityCamera camera;
        readonly (float t, Vector2 pos, float zoom)[] keys;
        float length, time, leaving;
        bool ending;
        public bool Running { get; private set; }

        public Opening(Sounds sounds, Hud hud, CityCamera camera, DistrictData data, Vector2 club)
        {
            this.sounds = sounds;
            this.hud = hud;
            this.camera = camera;
            Vector2 home = data.spawn;
            float avenue = home.y + 200f, junction = home.x - 800f, river = data.water.Length > 0 ? data.water[0].xMin : home.x + 1200f;
            foreach (var s in data.streets)
            {
                if (s.name == "Marlowe Avenue") avenue = s.rect.center.y;
                if (s.name == "Kessler Street") junction = s.rect.center.x;
            }
            keys = new (float, Vector2, float)[]
            {
                (0f, new(river - 260f, avenue - 40f), .78f), (.23f, new(river - 820f, avenue), .8f), (.41f, club + new Vector2(0, 120f), .92f),
                (.62f, new(junction + 60f, avenue + 20f), .84f), (.84f, new((junction + home.x) * .5f + 250f, avenue - 50f), .95f), (1f, home, 1.2f)
            };
        }

        /// <summary>False when there is no recording: then the game simply begins.</summary>
        public bool Start()
        {
            length = sounds.Say("voice/danny_opening");
            if (length <= 0) return false;
            Running = true;
            time = 0;
            ending = false;
            Update(0);
            return true;
        }

        public void Skip()
        {
            if (!Running || ending) return;
            End();
            sounds.Hush();
        }

        void End() { ending = true; leaving = Outro; }

        public void Update(float dt)
        {
            if (!Running) return;
            time = sounds.Talking ? Mathf.Max(time + dt * .5f, sounds.SpeechTime) : time + dt;
            if (!ending && time >= length + Tail) End();
            if (ending) leaving -= dt;
            float away = ending ? Mathf.Clamp01(1f - leaving / Outro) : 0;
            string words = "";
            if (away <= 0) foreach (var c in Cues) if (time >= c.from && time < c.to) words = c.text;
            Look(time / length);
            hud.Film(true, words, away, 1f - Mathf.Clamp01(time / FadeIn));
            if (away < 1f) return;
            Running = false;
            hud.Film(false);
        }

        void Look(float t)
        {
            int i = 0;
            while (i < keys.Length - 2 && t >= keys[i + 1].t) i++;
            var (t0, a, za) = keys[i];
            var (t1, b, zb) = keys[i + 1];
            float u = Mathf.Clamp01((t - t0) / (t1 - t0)), u2 = u * u, u3 = u2 * u;
            Vector2 p0 = keys[Mathf.Max(i - 1, 0)].pos, p3 = keys[Mathf.Min(i + 2, keys.Length - 1)].pos;
            Vector2 at = .5f * (2f * a + (b - p0) * u + (2f * p0 - 5f * a + 4f * b - p3) * u2 + (3f * a - p0 - 3f * b + p3) * u3);
            camera.Film(at, Mathf.Lerp(za, zb, MapMath.Smooth(0, 1, u)));
        }
    }
}
