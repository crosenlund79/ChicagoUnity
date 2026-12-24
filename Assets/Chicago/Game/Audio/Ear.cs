using System;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U014: the last thing the sound passes on its way out: a limiter, so that a wreck, a gunshot and the band together never
    /// clip; and for the smoke run, a tape of what is really heard (Record), also when the run itself is to be silent.
    /// </summary>
    public class Ear : MonoBehaviour
    {
        const float Ceiling = .94f;
        /// <summary>Nothing leaves the loudspeakers (the smoke run with -mute); what would have is still measured and recorded.</summary>
        public static volatile bool Silent;
        /// <summary>Since they were last taken: the highest peak before the limiter, the most it held back (1: nothing), samples over the ceiling.</summary>
        public static float Peak, Least = 1f;
        public static int Over;

        static float[] tape;
        static int at, channels = 2;
        float gain = 1f, release = .0004f;

        void OnEnable() => release = 1f - Mathf.Exp(-1f / (.09f * AudioSettings.outputSampleRate));

        /// <summary>Begins to record, for at most so many seconds.</summary>
        public static void Record(float seconds)
        {
            at = 0;
            tape = new float[(int)(seconds * AudioSettings.outputSampleRate) * 2];
        }

        /// <summary>Ends the recording and gives it back, left and right by turns.</summary>
        public static float[] Take()
        {
            var t = tape;
            tape = null;
            if (t == null) return new float[0];
            Array.Resize(ref t, Mathf.Min(at, t.Length));
            return t;
        }

        void OnAudioFilterRead(float[] data, int n)
        {
            channels = n;
            float g = gain, peak = Peak, least = Least;
            int over = 0;
            for (int i = 0; i + n <= data.Length; i += n)
            {
                float high = 0;
                for (int c = 0; c < n; c++) { float a = Math.Abs(data[i + c]); if (a > high) high = a; }
                if (high > peak) peak = high;
                g += (1f - g) * release;
                if (high * g > Ceiling) { g = Ceiling / high; over++; }
                if (g < least) least = g;
                for (int c = 0; c < n; c++) data[i + c] *= g;
            }
            gain = g;
            Peak = peak;
            Least = least;
            Over += over;
            var t = tape;
            if (t != null)
                for (int i = 0; i + n <= data.Length && at + 1 < t.Length; i += n) { t[at++] = data[i]; t[at++] = data[i + (n > 1 ? 1 : 0)]; }
            if (Silent) Array.Clear(data, 0, data.Length);
        }
    }
}
