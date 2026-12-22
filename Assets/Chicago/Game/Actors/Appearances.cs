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
            ["gus"] = "bartender", ["chu"] = "clerk_a", ["irv"] = "irv", ["pratt"] = "pratt", ["leon"] = "leon", ["moe"] = "moe", ["frankie"] = "frankie", ["pettibone"] = "whitecoat",
            ["hrabal"] = "grocer", ["feld"] = "gent_c", ["walt"] = "worker_c", ["red"] = "red", ["croupier"] = "croupier", ["quilty"] = "politician", ["kaz"] = "hood_b",
            ["malloy"] = "gent_b", ["pete"] = "pete", ["nell"] = "lady_a", ["odette"] = "evening_a", ["lottie"] = "evening_b", ["clara"] = "lady_b", ["dvorak"] = "lady_c",
            ["ruby"] = "evening_a", ["mae"] = "evening_b"
        };
        static AppearanceData data;

        /// <summary>What a passer-by of this kind wears, always the same for the same seed. U012: now and then a citizen of the player's.</summary>
        public static string Of(string look, int seed) => Roster.Citizen(look, seed) ?? Shipped(look, seed);

        /// <summary>U012: what a passer-by of this kind wears among the shipped figures only.</summary>
        public static string Shipped(string look, int seed) => FromData(look, new System.Random(seed).Next());

        /// <summary>U012: somebody of the story, whose look is their own (and can be changed in the Character Studio).</summary>
        public static bool IsNamed(string person) => person != null && ByPerson.ContainsKey(person);

        /// <summary>U012: the shipped sheet a named person is drawn with ("" for none).</summary>
        public static string ShippedSheet(string person) => person != null && ByPerson.TryGetValue(person, out var s) ? (s == "" ? person : s) : "";

        /// <summary>Every baked figure there is.</summary>
        public static IEnumerable<string> All()
        {
            data ??= CityFiles.Load<AppearanceData>("appearances");
            var all = new HashSet<string>(ByPerson.Values);
            foreach (var list in data.by_look.Values) all.UnionWith(list);
            all.Remove("");
            if (Visuals.Pixel) all.Add("bird");
            return all;
        }

        public static string Pick(string look, string person, int seed)
        {
            if (person != null && ByPerson.TryGetValue(person, out var own))
                return Roster.Named(person) ?? (own == "" && Visuals.Pixel && Art.HasFigure(person) ? person : own);   // U008.5: the Bird has a pixel figure of her own; U012: the player's look first
            // U012: nobody of the story (a passer-by, a policeman, a place's own staff): perhaps one of the player's citizens
            if ((person == null || person.StartsWith("occ/")) && Roster.Citizen(look, seed) is { } citizen) return citizen;
            return FromData(look, seed);
        }

        static string FromData(string look, int seed)
        {
            data ??= CityFiles.Load<AppearanceData>("appearances");
            if (look == "characters/docker") look = "characters/worker";   // U012: a dock hand looks like any workman, unless he is a citizen
            return data.by_look.TryGetValue(look, out var list) ? list[(seed & 0x7fffffff) % list.Length] : "worker_a";
        }
    }
}
