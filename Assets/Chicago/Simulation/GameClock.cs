using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// The night's clock: one game minute a second, from 7:30 PM through the whole next day.
    /// Minutes count past 1440 (5:30 AM is 1770, the next evening 2610).
    /// </summary>
    public class GameClock
    {
        public const float StartMinute = 19 * 60 + 30, DayMinutes = 1440f, AwakeDrowsy = 13 * 60;
        static readonly string[] Weekdays = { "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY", "SATURDAY", "SUNDAY" };
        static readonly Vector2[] ActivityCurve =
        {
            new(0, .84f), new(4, .2f), new(5.5f, .2f), new(7, .75f), new(8, 1), new(9.5f, .85f), new(12, .9f),
            new(13, 1), new(14.5f, .85f), new(17, 1), new(18.5f, 1), new(23, 1), new(24, .84f)
        };

        public float Minute = StartMinute, Awake;
        public float EndMinute => StartMinute + DayMinutes;
        public float Hour => Mathf.Repeat(Minute, 1440f) / 60f;

        /// <summary>True when the clock reached the next evening and the night must turn over.</summary>
        public bool Advance(float minutes)
        {
            float before = Minute;
            Minute = Mathf.Min(Minute + minutes, EndMinute);
            Awake += Minute - before;
            return Minute >= EndMinute;
        }

        public void TurnOver() => Minute = Mathf.Max(Minute - DayMinutes, StartMinute);

        public string Text => TextOf(Minute);
        public static string TextOf(float minute)
        {
            int m = (int)minute % 1440, h = m / 60, h12 = h % 12 == 0 ? 12 : h % 12;
            return $"{h12}:{m % 60:00} {(h < 12 ? "AM" : "PM")}";
        }

        public string Weekday(int night) => Weekdays[(4 + night - 1 + Mathf.FloorToInt(Minute / 1440f)) % 7];
        /// <summary>The evening a night begins on, in words ("Friday").</summary>
        public static string WeekdayOf(int night) { string w = Weekdays[((4 + night - 1) % 7 + 7) % 7]; return w[0] + w.Substring(1).ToLowerInvariant(); }

        public string Period
        {
            get
            {
                float h = Hour;
                if (h >= 5 && h < 7) return "dawn";
                if (h >= 7 && h < 12) return "morning";
                if (h >= 12 && h < 17) return "afternoon";
                if (h >= 17 && h < 21) return "evening";
                return "night";
            }
        }

        public bool IsLate => Awake >= AwakeDrowsy;

        /// <summary>0 at night, 1 in full day, fading over the hour before 6:30 AM and after 6:30 PM.</summary>
        public float Daylight
        {
            get
            {
                const float from = 390f, to = 1110f, fade = 60f;
                float m = Mathf.Repeat(Minute, 1440f);
                if (m <= from - fade || m >= to + fade) return 0f;
                if (m < from) return MapMath.Smooth(from - fade, from, m);
                return m > to ? 1f - MapMath.Smooth(to, to + fade, m) : 1f;
            }
        }

        /// <summary>The low sun's warmth: strongest at sunrise and towards dusk.</summary>
        public float Warmth
        {
            get
            {
                float dusk = Mathf.Clamp01(1f - Mathf.Abs(Hour - 18.75f) / 1.6f);
                float dawn = Mathf.Clamp01(1f - Mathf.Abs(Hour - 6.25f) / 1.1f);
                return Mathf.Max(dusk, dawn * .8f);
            }
        }

        /// <summary>How busy the streets are, 0.2 to 1.</summary>
        public float Activity
        {
            get
            {
                float h = Hour;
                for (int i = 0; i < ActivityCurve.Length - 1; i++)
                {
                    Vector2 a = ActivityCurve[i], b = ActivityCurve[i + 1];
                    if (h >= a.x && h <= b.x) return Mathf.Lerp(a.y, b.y, (h - a.x) / Mathf.Max(b.x - a.x, .001f));
                }
                return 1f;
            }
        }
    }
}
