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
        public static double AwakeMs;
        long ticks, from;
        public int Count { get; private set; }

        public void Begin() => from = Stopwatch.GetTimestamp();
        public void End() { long t = Stopwatch.GetTimestamp() - from; ticks += t; frame += t; Count++; }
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
