using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>Who is out on which pavement at which hour: the ward's population as plain tables.</summary>
    public static class CrowdPlan
    {
        public const float Inset = 23f, WallInset = 33f;
        /// <summary>
        /// U002.5, the wide pavements: people walk on the right-hand side of the lane by this much, stand this far
        /// nearer the wall than the lane (the lane runs down the middle now), and the pavement holds more that stands about.
        /// </summary>
        public static float KeepRight, ToWall = WallInset - Inset;
        public static bool Wide;
        const float Per1000 = 4f;

        static readonly Dictionary<string, float[]> Hours = new()
        {
            ["residential"] = new[] { 1.2f, .7f, .4f, .3f, .3f, .6f, 2, 5, 5, 3, 2.5f, 3, 3.5f, 3, 2.5f, 3, 4, 6, 6, 4.5f, 3.5f, 2.8f, 2, 1.5f },
            ["commercial"] = new[] { 1, .6f, .4f, .3f, .3f, .4f, 1, 3, 6, 8, 9, 10, 11, 10, 9, 9, 10, 11, 9, 7, 5.5f, 4, 3, 1.8f },
            ["nightlife"] = new[] { 7, 5, 3, 1.5f, .6f, .3f, .3f, 1, 2, 2.5f, 3, 3.5f, 4, 3.5f, 3, 3.5f, 4, 5, 6.5f, 8.5f, 10, 11, 11, 9 },
            ["industrial"] = new[] { .8f, .6f, .5f, .5f, .5f, 1.5f, 6.5f, 5, 4, 4, 4, 4, 5, 4, 6.5f, 4, 4, 4.5f, 3, 1.5f, 1, .8f, 1, .8f },
            ["waterfront"] = new[] { .6f, .4f, .3f, .3f, .3f, 1, 3.5f, 3, 2.5f, 2.5f, 2.5f, 2.5f, 3, 2.5f, 3.5f, 2.5f, 2.5f, 2.5f, 2, 1.2f, .8f, .6f, .6f, .6f },
            ["railway"] = new[] { .4f, .3f, .2f, .2f, .2f, .8f, 2.5f, 2, 1.6f, 1.6f, 1.6f, 1.6f, 2, 1.6f, 2.5f, 1.6f, 1.6f, 1.6f, 1.2f, .6f, .5f, .4f, .4f, .4f }
        };
        static readonly float[] AlleyHours = { 1.4f, 1.4f, 1.2f, .8f, .5f, .3f, .3f, .4f, .4f, .4f, .4f, .5f, .6f, .5f, .4f, .4f, .5f, .6f, .8f, 1, 1.2f, 1.4f, 1.5f, 1.5f };

        static readonly Dictionary<string, string[]> Looks = new()
        {
            ["residential"] = new[] { "worker", "lady", "clerk", "worker", "lady", "patron_man" },
            ["commercial"] = new[] { "lady", "patron_man", "clerk", "worker", "lady", "patron_woman" },
            ["nightlife"] = new[] { "patron_man", "patron_woman", "lady", "patron_man", "patron_woman", "rival" },
            ["industrial"] = new[] { "worker", "worker", "worker", "clerk" },
            ["waterfront"] = new[] { "worker", "worker", "patron_man" },
            ["railway"] = new[] { "worker", "worker", "clerk" },
            ["alley"] = new[] { "worker", "worker", "rival", "clerk" }
        };

        static readonly Dictionary<string, string[]> Lines = new()
        {
            ["residential"] = new[] { "Mrs. Kowalski's boy got took on at the plant.", "Rent's due Friday. Don't remind me.", "You hear the Doyles at it again last night?", "Coal man never came.", "My sister's moving to Gary. Gary!", "Who left the gate open?" },
            ["commercial"] = new[] { "Five cents for a cup of coffee. Five!", "They're giving away dishes at the Bijou tonight.", "I'm only looking.", "Marshall Field's has a sale on.", "Half the shops on this street are for rent.", "You got change for a dollar?" },
            ["nightlife"] = new[] { "One more place, then home. I promise.", "The band's hot tonight.", "Who's buying?", "Lend me a fin till Tuesday?", "Did you see who walked in with him?", "Don't look now - that's one of Rourke's boys." },
            ["industrial"] = new[] { "Foreman's docking an hour for that.", "Twelve hours and they call it a shift.", "Union says hold tight.", "Mind the wagon!", "Coal's late again." },
            ["waterfront"] = new[] { "River stinks tonight.", "Barge come in?", "Nothing moves on the water without somebody paid." },
            ["railway"] = new[] { "Six-fifteen's late.", "Watch the rails." },
            ["alley"] = new[] { "Keep walking, pal.", "You lost?", "This ain't your street.", "Got a match?" }
        };
        /// <summary>Every kind of figure the tables above can ask for.</summary>
        public static readonly string[] AllLooks = { "characters/worker", "characters/lady", "characters/clerk", "characters/patron_man", "characters/patron_woman", "characters/rival" };
        static readonly string[] RainLines = { "Look at it come down!", "My good shoes.", "It'll ease off.", "I'm not walking in that." };

        public static int HourOf(float minute) => ((Mathf.FloorToInt(minute / 60f) % 24) + 24) % 24;

        /// <summary>How busy a stretch of pavement is at this minute, 0 to about 11, by its mix of zones.</summary>
        public static float Busy(Dictionary<string, float> mix, float minute, bool alley)
        {
            int h = HourOf(minute), n = (h + 1) % 24;
            float t = Mathf.Repeat(minute / 60f, 1f);
            if (alley) return Mathf.Lerp(AlleyHours[h], AlleyHours[n], t);
            float sum = 0, total = 0;
            foreach (var z in mix)
            {
                if (!Hours.TryGetValue(z.Key, out var curve)) continue;
                sum += z.Value * Mathf.Lerp(curve[h], curve[n], t);
                total += z.Value;
            }
            return total > 0 ? sum / Mathf.Max(total, .001f) : 1f;
        }

        public static float PeopleOn(float length, float busy, float rain) => length / 1000f * Per1000 * busy / 10f * Mathf.Lerp(1f, .7f, rain);

        public static Dictionary<string, float> KindWeights(string zone, float minute, bool alley, float rain)
        {
            int h = HourOf(minute);
            bool night = h >= 21 || h < 5, rush = h is 7 or 8 or 17 or 18;
            var w = new Dictionary<string, float>
            {
                ["stroll"] = 4, ["brisk"] = 2, ["couple"] = 1.2f, ["group"] = 1, ["wait"] = .6f, ["lean"] = .5f, ["carry"] = .3f, ["drunk"] = 0, ["visit"] = .8f
            };
            switch (zone)
            {
                case "commercial": w["visit"] = 1.6f; w["wait"] = .9f; w["couple"] = 1.4f; if (!night) w["carry"] = .6f; break;
                case "nightlife": w["couple"] = 2.6f; w["group"] = 1.8f; w["wait"] = 1.2f; w["visit"] = 1.4f; w["brisk"] = 1; break;
                case "residential": w["lean"] = .9f; w["group"] = 1.2f; w["visit"] = 1; break;
                default: w["brisk"] = 3.5f; w["carry"] = 1.6f; w["couple"] = .2f; w["visit"] = .3f; w["group"] = 1.2f; break;
            }
            if (Wide && !alley)
            {
                // room on the pavement for those who stop: queues at open doors, vendors and smokers at the kerb
                w["group"] *= 1.5f;
                w["queue"] = zone is "commercial" or "nightlife" ? (h >= 18 || h < 2 ? 1.1f : .5f) : .15f;
                w["kerb"] = zone == "nightlife" ? (night ? 1.2f : .5f) : zone == "commercial" ? .9f : .45f;
            }
            if (rush) w["brisk"] += 3;
            if (night)
            {
                w["drunk"] = zone is "nightlife" or "residential" or "commercial" ? .6f : .3f;
                w["carry"] *= .3f;
                if (h >= 1 && h < 5) { w["couple"] *= .4f; w["visit"] *= .2f; w["drunk"] += .6f; }
            }
            if (alley)
                w = new Dictionary<string, float> { ["stroll"] = 1, ["brisk"] = 1.5f, ["lean"] = 1.2f, ["drunk"] = night ? 1 : .1f, ["carry"] = night ? .2f : .8f, ["group"] = night ? .6f : .2f };
            if (rain > .3f)
            {
                w["lean"] += 2 * rain;
                w["group"] *= 1.4f;
                w["brisk"] += 2 * rain;
                w["stroll"] *= .5f;
                if (w.ContainsKey("couple")) w["couple"] *= .6f;
            }
            return w;
        }

        public static string Pick(System.Random rng, Dictionary<string, float> weights)
        {
            float total = 0;
            foreach (var w in weights.Values) total += Mathf.Max(0, w);
            float x = (float)rng.NextDouble() * total;
            foreach (var k in weights)
            {
                x -= Mathf.Max(0, k.Value);
                if (x <= 0) return k.Key;
            }
            return "stroll";
        }

        public static string LookFor(System.Random rng, string zone, bool alley, float minute)
        {
            if (!Looks.TryGetValue(alley ? "alley" : zone, out var list)) list = Looks["residential"];
            int h = HourOf(minute);
            if (!alley && zone is "commercial" or "residential" && (h >= 20 || h < 4) && rng.NextDouble() < .35) list = Looks["nightlife"];
            return "characters/" + list[rng.Next(list.Length)];
        }

        public static string[] LinesFor(System.Random rng, string zone, bool alley, float rain)
        {
            if (rain > .3f && rng.Next(3) == 0) return RainLines;
            return Lines.TryGetValue(alley ? "alley" : zone, out var l) ? l : Lines["residential"];
        }
    }
}
