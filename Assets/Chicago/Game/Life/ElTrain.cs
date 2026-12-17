using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>The elevated over Canal Market: out from the terminal and back, with a wait at either end.</summary>
    public class ElTrain
    {
        const float Speed = 240f, AtTerminal = 26f, Beyond = 34f, Height = 64f;
        static readonly Vector2 Size = new Vector2(300f, 48f) * (Widening.On ? Widening.ElScale : 1f);

        readonly Vector2 a, b;
        readonly Sounds sounds;
        readonly DynamicQuads cars, windows;
        float at, was, wait = AtTerminal;
        int dir = 1;

        public ElTrain(Transform parent, Vector2[] line, Sounds sounds)
        {
            this.sounds = sounds;
            if (line is not { Length: 2 }) return;
            (a, b) = (line[0], line[1]);
            cars = new DynamicQuads(parent, "El train", Art.World("props/el_train", Lit.Roof), Z.Order(Z.Raised + 1));
            windows = new DynamicQuads(parent, "El train windows", Art.World("props/el_train_lit", Lit.Unlit, Glow.Lamps, true), Z.Order(Z.RaisedGlow, 1));
        }

        public void Tick(float dt, Vector2 ear, bool indoors)
        {
            if (cars == null) return;
            was = at;
            if (wait > 0)
            {
                if ((wait -= dt) > 0) return;
                // it is heard along the whole line: from the nearest point of it
                sounds.PlayAt("fx/el_train", MapMath.ClosestOnSegment(ear, a, b), indoors ? -16f : -6f, 1f, 1800f, Bus.Street);
            }
            float length = (b - a).magnitude;
            at = Mathf.Clamp(at + dir * Speed * dt, 0, length);
            if (at > 0 && at < length) return;
            wait = dir > 0 ? Beyond : AtTerminal;
            dir = -dir;
        }

        public void Draw(CityCamera camera, float lamps, Color ambient)
        {
            if (cars == null) return;
            Vector2 along = (b - a).normalized, p = a + along * Mathf.Lerp(was, at, Game.Between);
            if (Map.Grow(camera.View, 320f).Contains(p))
            {
                cars.Add(p, Size, MapMath.Angle(along), Color.white, Height, CityView.Overhead);
                windows.Add(p, Size, MapMath.Angle(along), Color.white, Height, CityView.Overhead);
            }
            cars.Flush();
            windows.Flush();
        }
    }
}
