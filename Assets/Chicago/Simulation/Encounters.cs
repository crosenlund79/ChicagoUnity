using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: things Danny may come upon that are none of his business. Each is written once and kept rare: never two in a
    /// night, some nights apart, none before the city has had time to look ordinary. What he saw and what he did about it is
    /// remembered, and what he saw is worth something to the right ear (Secrets).
    /// </summary>
    public class Encounters
    {
        public class Scene
        {
            public string Id, Title;
            /// <summary>The hours it can happen in (past midnight counts on), and the first night.</summary>
            public float From, To;
            public int Night = 2, Every = 14;
        }

        public static readonly Scene[] All =
        {
            new() { Id = "finger", Title = "Scalise's back room", From = 19, To = 27, Night = 2, Every = 20 },
            new() { Id = "concrete", Title = "The footing on a building site", From = 21, To = 28.5f, Night = 3, Every = 20 },
            new() { Id = "shopkeeper", Title = "A shopkeeper pays", From = 16, To = 23, Night = 2, Every = 9 },
            new() { Id = "dragged", Title = "A man taken in at a door", From = 21, To = 27, Night = 3 },
            new() { Id = "car", Title = "A car with its door open", From = 19, To = 30, Night = 2 },
            new() { Id = "envelope", Title = "A policeman's envelope", From = 18, To = 26, Night = 1, Every = 9 },
            new() { Id = "eviction", Title = "Furniture on the pavement", From = 8, To = 18, Night = 2, Every = 10 },
            new() { Id = "quay", Title = "Something heavy off the quay", From = 22.5f, To = 28.5f, Night = 4 }
        };
        public static Scene Of(string id) => All.FirstOrDefault(s => s.Id == id);

        public class Seen { public int Night = -99, Times; public string Outcome = "", Who = "", Place = ""; }
        public Dictionary<string, Seen> Past = new();
        /// <summary>The last night anything of the kind happened near Danny.</summary>
        public int Last = -99;

        /// <summary>Something Danny knows that others would pay for, or would pay to have him forget.</summary>
        public class Secret
        {
            public string Id = "", Text = "", About = "", Kind = "";
            public int Night, Value;
            /// <summary>Who has had it from him already.</summary>
            public List<string> Told = new();
        }
        public List<Secret> Secrets = new();

        public Seen Get(string id) => Past.TryGetValue(id, out var s) ? s : null;

        static bool Within(float hour, Scene s) => hour >= s.From && hour < s.To || hour + 24 >= s.From && hour + 24 < s.To;

        public const int Apart = 2;

        /// <summary>May this one happen now?</summary>
        public bool May(Scene s, int night, float hour) => night >= s.Night && night - Last >= Apart && Within(hour, s) && (Get(s.Id) is not { } p || night - p.Night >= s.Every);

        /// <summary>Is tonight one of the nights for it? About two in three of those that could be.</summary>
        public bool Tonight(int night) => night - Last >= Apart && Draw.Hash("encounter", night) % 3 != 0;

        public Seen Happened(string id, int night, string who, string place)
        {
            if (!Past.TryGetValue(id, out var s)) Past[id] = s = new Seen();
            (s.Night, s.Who, s.Place, s.Outcome) = (night, who, place, "seen");
            s.Times++;
            Last = night;
            return s;
        }

        public Secret Learn(string id, string kind, string about, string text, int value, int night)
        {
            if (Secrets.Find(x => x.Id == id) is { } had) return had;
            var s = new Secret { Id = id, Kind = kind, About = about, Text = text, Value = value, Night = night };
            Secrets.Add(s);
            if (Secrets.Count > 12) Secrets.RemoveAt(0);
            return s;
        }

        /// <summary>What somebody would give for it tonight: news goes stale, and is worth less each time it has been told.</summary>
        public static int Worth(Secret s, string to, int night)
        {
            if (s.Told.Contains(to) || s.Told.Count >= 2 || s.About == to) return 0;
            float k = to switch { "tierney" => 1f, "whisper" => .8f, "ida" => s.Kind is "police" or "eviction" ? 1.2f : .9f, "riley" => s.Kind is "murder" ? 1f : .5f, _ => 0 };
            float age = System.Math.Max(.35f, 1f - .08f * (night - s.Night));
            return (int)(s.Value * k * age * (s.Told.Count == 0 ? 1f : .5f) / 50f) * 50;
        }
    }
}
