using System.Collections.Generic;

namespace Chicago
{
    /// <summary>Which baked figure somebody wears: their own if they are known, else one of their kind's.</summary>
    public static class Appearances
    {
        static readonly Dictionary<string, string> ByPerson = new()
        {
            ["danny"] = "mercer", ["augie"] = "bartender", ["rourke"] = "boss", ["sal"] = "whitecoat", ["novak"] = "grocer",
            ["lindqvist"] = "clerk_b", ["eddie"] = "clerk_b", ["bird"] = "",   // the Bird keeps her painted figure
            ["gus"] = "bartender", ["chu"] = "clerk_a", ["irv"] = "clerk_a", ["pratt"] = "clerk_a", ["leon"] = "clerk_a", ["moe"] = "whitecoat", ["frankie"] = "hood_a", ["pettibone"] = "whitecoat",
            ["hrabal"] = "grocer", ["feld"] = "gent_c", ["walt"] = "worker_c", ["red"] = "worker_a", ["croupier"] = "croupier", ["quilty"] = "politician", ["kaz"] = "hood_b",
            ["malloy"] = "gent_b", ["pete"] = "gent_a", ["nell"] = "lady_a", ["odette"] = "evening_a", ["lottie"] = "evening_b", ["clara"] = "lady_b", ["dvorak"] = "lady_c",
            ["ruby"] = "evening_a", ["mae"] = "evening_b"
        };
        static AppearanceData data;

        /// <summary>What a passer-by of this kind wears, always the same for the same seed.</summary>
        public static string Of(string look, int seed) => Pick(look, null, new System.Random(seed).Next());

        /// <summary>Every baked figure there is.</summary>
        public static IEnumerable<string> All()
        {
            data ??= CityFiles.Load<AppearanceData>("appearances");
            var all = new HashSet<string>(ByPerson.Values);
            foreach (var list in data.by_look.Values) all.UnionWith(list);
            all.Remove("");
            return all;
        }

        public static string Pick(string look, string person, int seed)
        {
            if (person != null && ByPerson.TryGetValue(person, out var own)) return own;
            data ??= CityFiles.Load<AppearanceData>("appearances");
            return data.by_look.TryGetValue(look, out var list) ? list[(seed & 0x7fffffff) % list.Length] : "worker_a";
        }
    }
}
