using System.Collections.Generic;

namespace Chicago
{
    /// <summary>Which baked figure somebody wears: their own if they are known, else one of their kind's.</summary>
    public static class Appearances
    {
        static readonly Dictionary<string, string> ByPerson = new()
        {
            ["danny"] = "mercer", ["augie"] = "bartender", ["rourke"] = "boss", ["sal"] = "whitecoat", ["novak"] = "grocer",
            ["lindqvist"] = "clerk_b", ["eddie"] = "clerk_b", ["bird"] = ""   // the Bird keeps her painted figure
        };
        static AppearanceData data;

        /// <summary>What a passer-by of this kind wears, always the same for the same seed.</summary>
        public static string Of(string look, int seed) => Pick(look, null, new System.Random(seed).Next());

        public static string Pick(string look, string person, int seed)
        {
            if (person != null && ByPerson.TryGetValue(person, out var own)) return own;
            data ??= CityFiles.Load<AppearanceData>("appearances");
            return data.by_look.TryGetValue(look, out var list) ? list[(seed & 0x7fffffff) % list.Length] : "worker_a";
        }
    }
}
