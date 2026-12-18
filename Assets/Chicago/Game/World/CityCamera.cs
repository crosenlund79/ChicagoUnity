using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Straight down, 720 map pixels high at zoom 1: closer on foot, further back as a car gathers speed. U008.5: framed as
    /// the visual lab's zoom 0.9 (on foot 800 map pixels high where it was 600), the player's own zoom on top, and a look
    /// ahead toward the mouse while a key is held.
    /// </summary>
    public class CityCamera
    {
        const float EyeHeight = 950f, Follow = 7f, LookTime = .32f, MaxLook = 190f, ZoomRate = 1.6f;
        /// <summary>The original's zooms: on foot, a car standing, a car at full speed. U008.5: all of them times Framing.</summary>
        const float OldFoot = 1.2f, OldSlow = 1.12f, OldFast = .9f;
        /// <summary>U008.5: the lab's zoom 0.9 against the original's 1.2 on foot; the car zooms keep their proportions to it.</summary>
        static float Framing => Visuals.Pixel ? .75f : 1f;
        static float FootZoom => OldFoot * Framing;
        /// <summary>U008.5: the player's zoom: a notch is a tenth nearer or further; the card's own zoom stays the middle.</summary>
        public const float BiasStep = 1.1f, BiasMin = .7f, BiasMax = 1.45f;
        /// <summary>U008.5: the look ahead: how much of the screen's middle does nothing, how far it goes (of the view's height), how fast.</summary>
        const float DeadZone = .14f, AheadReach = .36f, AheadIn = 3.2f, AheadOut = 2.6f;

        /// <summary>North-west of this nothing is built: no district has ground there.</summary>
        static readonly Vector2 Corner = Widening.Point(-1700f, -1300f);

        public readonly Camera Camera;
        Rect bounds;
        readonly Rect city;
        Vector2 look, at, ahead;
        float shake;
        /// <summary>U008.5: the player's own zoom, times the game's; kept in the options.</summary>
        public float Bias = 1f;
        /// <summary>U008.5: where the mouse is on the screen while the look-ahead key is held (-1..1 each way, y up), else zero.</summary>
        public Vector2 Ahead;
        /// <summary>U008.5: indoors the look ahead keeps close, to the room and what is round it.</summary>
        public float AheadScale = 1f;
        public float Zoom { get; private set; } = FootZoom;
        public Vector2 Eye { get; private set; }

        public CityCamera(Camera camera, Rect limits) { Camera = camera; bounds = city = limits; }

        /// <summary>U007: under the street the view keeps to the network Danny is in; null for the city again.</summary>
        public void Within(Rect? limits) => bounds = limits ?? city;

        /// <summary>U007: the same view, somewhere else: up or down a flight that leads under the street.</summary>
        public void Move(Vector2 by) { at += by; Place(); }

        Vector2 Size => new Vector2(720f * Camera.aspect, 720f) / Zoom;
        public Rect View { get { Vector2 s = Size; return new Rect(Eye - s * .5f, s); } }
        public float Height => EyeHeight / Zoom;

        public void Snap(Vector2 p) { at = p; look = ahead = Vector2.zero; Zoom = FootZoom * Bias; Place(); }

        /// <summary>Looks exactly here, for the front page and the opening (zoom as the original had it: it is framed anew here).</summary>
        public void Film(Vector2 p, float zoom) { at = p; look = ahead = Vector2.zero; Zoom = zoom * Framing; Place(); }

        /// <summary>U008.5: the player's zoom, by notches (in +, out -).</summary>
        public void ZoomBy(int notches) => Bias = Mathf.Clamp(Bias * Mathf.Pow(BiasStep, notches), BiasMin, BiasMax);

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        public void Track(Vector2 target, Vector2 velocity, float? speedRatio, float dt)
        {
            look = Vector2.Lerp(look, Vector2.ClampMagnitude(velocity * LookTime, MaxLook), 1f - Mathf.Exp(-dt * 2.2f));
            // U008.5: held, the view leans the way the mouse points (nothing near the middle, then more the further out); let go, it comes back
            Vector2 lean = Vector2.zero;
            float m = Ahead.magnitude;
            if (m > DeadZone) lean = new Vector2(Ahead.x, -Ahead.y) / m * (Mathf.Min(m, 1f) - DeadZone) / (1f - DeadZone) * (720f / Zoom * AheadReach * AheadScale);
            ahead = Vector2.Lerp(ahead, lean, 1f - Mathf.Exp(-dt * (lean == Vector2.zero ? AheadOut : AheadIn)));
            at = Vector2.Lerp(at, target + look + ahead, 1f - Mathf.Exp(-dt * Follow));
            float want = (speedRatio == null ? FootZoom : Mathf.Lerp(OldSlow, OldFast, Mathf.Clamp01(speedRatio.Value)) * Framing) * Bias;
            Zoom = Mathf.Lerp(Zoom, want, 1f - Mathf.Exp(-dt * ZoomRate));
            shake = Mathf.MoveTowards(shake, 0, dt * 14f);
            Place();
        }

        void Place()
        {
            Vector2 half = Size * .5f, p = at;
            p.x = Mathf.Clamp(p.x, bounds.xMin + half.x, Mathf.Max(bounds.xMin + half.x, bounds.xMax - half.x));
            p.y = Mathf.Clamp(p.y, bounds.yMin + half.y, Mathf.Max(bounds.yMin + half.y, bounds.yMax - half.y));
            // the one corner of the city's rectangle where there is no city: the view slides off it
            Vector2 into = Corner - (p - half);
            if (into.x > 0 && into.y > 0) p.y += Mathf.Min(into.x * 2f, into.y);
            if (shake > 0) p += new Vector2(Mathf.PerlinNoise(Time.time * 31f, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 31f) - .5f) * shake;
            Eye = p;
            Camera.orthographicSize = half.y * Map.Unit;
            Camera.transform.position = Map.ToUnity(p, -10f);
        }

        public Vector2 ScreenToMap(Vector2 screen) => Map.FromUnity(Camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f)));

        /// <summary>Where a point some height above the street appears, in map space.</summary>
        public Vector2 Project(Vector2 p, float h) => Eye + (p - Eye) * (Height / (Height - Mathf.Min(h, Height * .8f)));
    }
}
