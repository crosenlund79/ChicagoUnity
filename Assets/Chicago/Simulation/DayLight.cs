using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>What the hour and the sky do to everything that shines or is lit.</summary>
    public static class DayLight
    {
        static readonly Color NightTint = new(.27f, .30f, .45f);

        public static float LampFactor(float daylight) => 1f - MapMath.Smooth(.3f, .65f, daylight);
        public static float ShadowAlpha(float daylight, float cloud) => 1f - .45f * cloud * daylight;
        public static Color Moon(float daylight) => new Color(.62f, .72f, 1f) * (.3f * (1f - daylight));

        public static Color Tint(float daylight, float warmth, float cloud)
        {
            Color day = Color.Lerp(new Color(1.1f, 1.07f, 1.01f), new Color(.84f, .86f, .9f), cloud);
            Color c = Color.LerpUnclamped(NightTint, day, MapMath.Smooth(0, 1, daylight));
            float w = warmth * (1f - cloud * .6f);
            Color warm = daylight > .35f ? new Color(1f, .8f, .58f) : new Color(.95f, .66f, .62f);
            return Color.LerpUnclamped(c, c * warm * 1.08f, w * .7f);
        }
    }
}
