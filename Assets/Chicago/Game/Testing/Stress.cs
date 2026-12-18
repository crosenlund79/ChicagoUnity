using System.Diagnostics;

namespace Chicago
{
    /// <summary>Population overrides for development: zero is the normal game. Only -dev and -bench ever set them.</summary>
    public static class Stress
    {
        /// <summary>This many of the crowd round the view, whatever the hour.</summary>
        public static int People;
        /// <summary>This many cars in the ward's traffic.</summary>
        public static int Cars;
        /// <summary>This many people over the whole ward.</summary>
        public static int Ward;
        public static void Clear() => People = Cars = Ward = 0;
    }

    /// <summary>Where the main thread's time goes, in milliseconds since the last Take.</summary>
    public class Meter
    {
        public static readonly Meter Step = new(), Life = new(), Draw = new(), Late = new(), Rooms = new(), Stream = new();
        /// <summary>U007: the parts of a step and a frame that the smoke run looks at for a long frame.</summary>
        public static readonly Meter Law = new(), City = new(), Floors = new(), Below = new(), Houses = new(), Follow = new(), Inside = new(), Light = new(), Hud = new(), Sound = new();
        static readonly (string name, Meter meter)[] named = { ("step", Step), ("life", Life), ("rooms", Rooms), ("law", Law), ("city", City), ("floors", Floors), ("below", Below),
            ("houses", Houses), ("follow", Follow), ("frame", Late), ("stream", Stream), ("draw", Draw), ("inside", Inside), ("light", Light), ("hud", Hud), ("sound", Sound) };

        /// <summary>The longest single call of each, in milliseconds, since this was last asked; the ones over a millisecond.</summary>
        public static string Longest()
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var (name, m) in named) { double ms = m.longest * 1000.0 / Stopwatch.Frequency; m.longest = 0; if (ms >= 1) parts.Add($"{name} {ms:0}"); }
            return parts.Count == 0 ? "nothing over 1 ms" : string.Join(", ", parts) + " ms";
        }

        public static double AwakeMs;
        long ticks, from, longest;
        public int Count { get; private set; }

        public void Begin() => from = Stopwatch.GetTimestamp();
        public void End() { long t = Stopwatch.GetTimestamp() - from; ticks += t; frame += t; Count++; if (t > longest) longest = t; }
        long frame;
        /// <summary>What it has cost since this was last asked, in milliseconds.</summary>
        public double Since() { double ms = frame * 1000.0 / Stopwatch.Frequency; frame = 0; return ms; }

        /// <summary>Average milliseconds per call; starts over.</summary>
        public double Take()
        {
            double ms = Count == 0 ? 0 : ticks * 1000.0 / Stopwatch.Frequency / Count;
            ticks = 0;
            Count = 0;
            return ms;
        }
    }
}
