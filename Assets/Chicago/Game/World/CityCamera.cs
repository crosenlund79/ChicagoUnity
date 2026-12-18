using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Straight down, 720 map pixels high at zoom 1: closer on foot, further back as a car gathers speed.</summary>
    public class CityCamera
    {
        const float EyeHeight = 950f, FootZoom = 1.2f, CarSlow = 1.12f, CarFast = .9f, Follow = 7f, LookTime = .32f, MaxLook = 190f, ZoomRate = 1.6f;

        /// <summary>North-west of this nothing is built: no district has ground there.</summary>
        static readonly Vector2 Corner = Widening.Point(-1700f, -1300f);

        public readonly Camera Camera;
        Rect bounds;
        readonly Rect city;
        Vector2 look, at;
        float shake;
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

        public void Snap(Vector2 p) { at = p; look = Vector2.zero; Zoom = FootZoom; Place(); }

        /// <summary>Looks exactly here, for the front page and the opening.</summary>
        public void Film(Vector2 p, float zoom) { at = p; look = Vector2.zero; Zoom = zoom; Place(); }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        public void Track(Vector2 target, Vector2 velocity, float? speedRatio, float dt)
        {
            look = Vector2.Lerp(look, Vector2.ClampMagnitude(velocity * LookTime, MaxLook), 1f - Mathf.Exp(-dt * 2.2f));
            at = Vector2.Lerp(at, target + look, 1f - Mathf.Exp(-dt * Follow));
            float want = speedRatio == null ? FootZoom : Mathf.Lerp(CarSlow, CarFast, Mathf.Clamp01(speedRatio.Value));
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
