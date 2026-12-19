using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U004: the evening paper (a made-up one, the Evening Ledger), its front page made from what really happened in the
    /// game: shootings and drive-bys the police were called to, arrests, the jobs that got talked about, a big night at the
    /// cards. What nobody reported is not in it; when nothing happened, it is the ordinary city news of a made-up 1932 (the
    /// weather, the stockyards, the street-car fares). Since U011 the winter of 1932 is in it too, on its days: what is fact and what is the
    /// game's is told apart in Docs/POI_U011.md. A newsboy at each stand calls the headline.
    /// </summary>
    public static class Newspaper
    {
        public const int Price = 5;
        public const string Masthead = "THE EVENING LEDGER";

        /// <summary>A thing that happened, as the police and the street saw it (Game passes its incidents in).</summary>
        public class Happening { public string Kind, District, Victim; public int Night, Shots, Hits; }

        public class Edition { public string Headline, Call; public List<string> Stories = new(); public bool Real; }

        static readonly string[][] Ordinary =
        {
            new[] { "STOCKYARDS HIRE FOR WINTER", "Packing houses take on four hundred men; lines form before dawn on Halsted.", "Extra! Stockyards hiring!" },
            new[] { "STREET-CAR FARE FIGHT GOES ON", "Aldermen argue a seven-cent fare into the small hours; riders unmoved.", "Paper! Fare fight goes on!" },
            new[] { "LAKE FREIGHTER LATE IN FOG", "Ore boat feels her way in a day behind; harbor men blame the weather.", "Paper! Freighter lost in the fog!" },
            new[] { "BREADLINE GROWS ON CANAL STREET", "Charity kitchen serves eleven hundred; asks the city for coal.", "Extra! Breadline grows!" },
            new[] { "COUNCIL VOTES NEW STREET LAMPS", "Riverside and the Terrace to get electric standards by spring.", "Paper! New lamps for Riverside!" },
            new[] { "BANK HOLDS FIRM, SAYS PRESIDENT", "Depositors queue anyway; doors open at nine as usual.", "Paper! Bank holds firm!" },
            new[] { "DANCE MARATHON IN FOURTH DAY", "Twelve couples left on the floor at the Terrace hall; doctors standing by.", "Extra! Dance marathon, day four!" },
        };

        static readonly Dictionary<string, string> Districts = new()
        {
            ["riverside"] = "RIVERSIDE", ["halloran"] = "HALLORAN SQUARE", ["market"] = "CANAL MARKET", ["terrace"] = "THE TERRACE", ["yards"] = "THE YARDS"
        };

        static string Place(string d) => d != null && Districts.TryGetValue(d, out var n) ? n : "THE CITY";

        /// <summary>The paper on the stands this evening: last night's and today's news, most serious first.</summary>
        public static Edition Today(Rackets r, IList<Happening> happened, string weather)
        {
            var e = new Edition();
            var stories = new List<(int weight, string head, string body, string call)>();
            foreach (var h in happened.Where(h => h.Night >= r.Night - 1))
            {
                string place = Place(h.District);
                switch (h.Kind)
                {
                    case "drive_by":
                        stories.Add((90, $"GUNMEN FIRE FROM CAR IN {place}", $"{(h.Shots > 1 ? h.Shots + " shots" : "Shots")} from a passing auto; {(h.Hits > 0 ? (h.Hits == 1 ? "one hurt" : h.Hits + " hurt") : "nobody hit, police say")}.", $"Extra! Drive-by in {Title(place)}!"));
                        break;
                    case "shooting":
                        stories.Add((h.Hits > 0 ? 80 : 50, h.Hits > 0 ? $"MAN SHOT IN {place}" : $"SHOTS FIRED IN {place}",
                            h.Hits > 0 ? "Police hunt a gunman; witnesses saw a man in a dark coat and hat." : "Residents report gunfire; police find shells, no victim.", $"Extra! Shooting in {Title(place)}!"));
                        break;
                    case "ran_down":
                        stories.Add((60, $"PEDESTRIAN STRUCK IN {place}", "Motorist does not stop; police ask for the plate number.", "Paper! Hit and run!"));
                        break;
                    case "crash":
                        stories.Add((25, $"AUTOS COLLIDE IN {place}", "Two machines tangle at a crossing; drivers trade words, no arrests.", "Paper! Smash-up!"));
                        break;
                    case "fight":
                        stories.Add((20, $"STREET BRAWL IN {place}", "Two men come to blows; one walks away, one is carried.", "Paper! Street brawl!"));
                        break;
                }
            }
            foreach (var i in r.Rumours.Items.Where(i => i.Night >= r.Night - 1))
            {
                switch (i.Kind)
                {
                    case "arrested": stories.Add((40, $"POLICE ROUND UP SUSPECTS IN {Place(i.Text)}", "A local man held overnight, released on payment of a fine.", "Paper! Police round-up!")); break;
                    case "cafe_blast": stories.Add((95, "CAFE WINDOWS SHOT OUT IN HALLORAN SQUARE", "Rosie's Cafe sprayed from a moving car; proprietor 'can't think who'd do it'.", "Extra! Cafe shot up!")); break;
                    case "job_killed": stories.Add((100, "GARAGE MAN SLAIN OUTSIDE DOYLE'S", "A man known to police found shot; no witnesses come forward.", "Extra! Murder at Doyle's!")); break;
                    case "job_beaten": stories.Add((30, "MAN BEATEN OUTSIDE GARAGE", "Victim refuses to name his attacker.", "Paper! Beating at Doyle's!")); break;
                    case "freight_leaned": case "freight_beaten": stories.Add((35, "TROUBLE AT THE FREIGHT SHED", "Railway watchman roughed up; company promises an inquiry.", "Paper! Trouble at the yards!")); break;
                    case "reel_cancelled": stories.Add((15, "BIJOU CANCELS FEATURE", "Picture-goers turned away; the management blames a lost reel.", "Paper! Bijou goes dark!")); break;
                    case "cards_won": if (i.Cents >= 3000) stories.Add((12, "BIG GAME WHISPERED IN RIVERSIDE", "Tavern-keepers deny all knowledge of any card game.", "Paper! Big game in Riverside!")); break;
                }
            }
            foreach (var s in r.Affairs.Printed(r.Night)) stories.Add((s.Weight, s.Head, s.Body, $"Extra! {Sentence(s.Head)}!"));   // U011
            var ordered = stories.OrderByDescending(s => s.weight).ToList();
            if (ordered.Count > 0)
            {
                e.Real = true;
                e.Headline = ordered[0].head;
                e.Call = ordered[0].call;
                e.Stories.Add(ordered[0].body);
                foreach (var s in ordered.Skip(1).Take(2)) e.Stories.Add($"{Sentence(s.head)} - {s.body}");
            }
            var day = Ordinary[((r.Night % Ordinary.Length) + Ordinary.Length) % Ordinary.Length];
            if (e.Headline == null) { e.Headline = day[0]; e.Call = day[2]; e.Stories.Add(day[1]); }
            else if (e.Stories.Count < 3) e.Stories.Add($"{Sentence(day[0])} - {day[1]}");
            e.Stories.Add(weather switch
            {
                "rain" => "WEATHER: Rain tonight, clearing toward morning.",
                "fog" => "WEATHER: Fog off the lake; motorists urged to go slow.",
                _ => "WEATHER: Fair and cold."
            });
            return e;
        }

        static string Title(string caps) => string.Join(" ", caps.ToLowerInvariant().Split(' ').Select(w => w.Length > 0 ? char.ToUpperInvariant(w[0]) + w.Substring(1) : w));
        static string Sentence(string caps) { var t = caps.ToLowerInvariant(); return char.ToUpperInvariant(t[0]) + t.Substring(1); }
    }

    public partial class Conversations
    {
        /// <summary>The stand: the headline for free, the paper for a nickel.</summary>
        Page Newsstand(string step, TalkContext x)
        {
            var ed = x.Paper;
            if (ed == null) return P("newsstand", "The stand's empty. The evening edition isn't up yet.");
            switch (step)
            {
                case "buy":
                    if (r.Money < Newspaper.Price) return P("newsstand", "A nickel for the Ledger. You haven't got a nickel.");
                    r.Money -= Newspaper.Price;
                    r.PaperNight = r.Night;
                    goto case "read";
                case "read":
                    return P("newsstand", $"{Newspaper.Masthead}\n{ed.Headline}\n\n{string.Join("\n", ed.Stories)}");
                default:
                    if (r.PaperNight == r.Night) return P("newsstand", $"You've got tonight's Ledger under your arm.\n{ed.Headline}", C("read", "Read it again."));
                    return P("newsstand", $"{Newspaper.Masthead}, evening edition. The headline: {ed.Headline}.", C("buy", $"Buy a paper. ({D(Newspaper.Price)})"));
            }
        }
    }
}
