using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U004: the talk going round, in the mouths of the people who have heard it (Rackets.Rumours, which spreads it along
    /// who-talks-to-whom each night). A person passes on only what reached them, and not as it happened: the one who saw it
    /// tells it straight; second-hand it is "I heard"; further off it grows (a sum gets bigger, a beating gets worse) or loses
    /// its details. Each piece once per person; the newest first. Nothing here changes what anybody thinks of Danny:
    /// that is still the rumours' own business (Rackets.Hear).
    /// </summary>
    public partial class Conversations
    {
        /// <summary>Who talks to Danny about the talk (the people with a reason to know, and a mouth on them).</summary>
        static readonly HashSet<string> Talkers = new() { "augie", "sal", "novak", "eddie", "lindqvist", "bird", "feeney", "dutch", "leon", "walt", "quilty" };

        static readonly Dictionary<string, string> TalkAsk = new()
        {
            ["augie"] = "What's the talk at the bar?",
            ["sal"] = "What are they saying in the chair, Sal?",
            ["bird"] = "Heard anything from the bandstand?",
        };

        Rumours.Item Untold(string who)
        {
            if (!Talkers.Contains(who)) return null;
            r.GossipTold.TryGetValue(who, out var told);
            return r.Rumours.KnownTo(who).FirstOrDefault(i => i.Origin != who && (told == null || !told.Contains(i.Id)) && Telling(i, 0) != null);
        }

        void GossipChoice(string who, string step, Page p)
        {
            if (step != "hello" || p == null || Untold(who) == null) return;
            Insert(p, C("gossip", TalkAsk.TryGetValue(who, out var ask) ? ask : "Hear any talk lately?"));
        }

        Page GossipPage(string who)
        {
            var item = Untold(who);
            if (item == null) return P(who, "Quiet. Nobody's saying nothing worth repeating.");
            if (!r.GossipTold.TryGetValue(who, out var told)) r.GossipTold[who] = told = new List<int>();
            told.Add(item.Id);
            // how far it came: told by the one who saw it, by one who heard it, or further on
            int hops = item.Known.IndexOf(who);
            int distance = item.Origin == who ? 0 : hops <= 1 ? 1 : 2;
            return P(who, Telling(item, distance));
        }

        /// <summary>A piece of talk as it is told at a distance (0 saw it, 1 heard it, 2 heard it from somebody who heard it). Null: not something people repeat.</summary>
        static string Telling(Rumours.Item i, int distance)
        {
            string heard = distance switch { 0 => "", 1 => "I heard ", _ => "Way I heard it, " };
            string Grown(string dollars, int cents) => distance < 2 || cents <= 0 ? dollars : Rackets.Dollars(cents * 3 / 2 / 100 * 100);
            switch (i.Kind)
            {
                case "lie": return heard + "Rourke's counting his envelopes twice now. Somebody sold him a story and he didn't buy it.";
                case "shot": return heard + (string.IsNullOrEmpty(i.Text) ? "somebody's been shooting people." : $"somebody put a bullet in {Cap(i.Text)}." ) + (distance >= 2 ? " Some say it was you, Dimes. I say nothing." : " Folks are keeping their heads down.");
                case "arrested": return heard + $"the cops pinched you {(string.IsNullOrEmpty(i.Text) ? "" : "in " + Cap(i.Text) + " ")}and let you walk in the morning." + (distance >= 2 ? " They're saying you sang. I don't believe it." : "");
                case "squared": return heard + $"you square the coppers {i.Text}. Smart. Expensive, but smart.";
                case "cafe_blast": return heard + "somebody shot up Rosie's Cafe from a car. Glass all over Halloran Square.";
                case "cafe_seen": return heard + "a fellow was seen leaving Rosie's in a hurry, just before the glass went." + (distance >= 2 ? " Tall fellow, they say. Or short." : "");
                case "crate_run": return heard + "you're hauling crates up from the yards for some lunch-counter Dutchman. Rourke know about that?";
                case "crate_dropped": return heard + "a crate went missing between the yards and Novak's. Dutch is sore.";
                case "reel_returned": return heard + "you ran a film can back to the Bijou. Errand-boy work, Dimes.";
                case "reel_cancelled": return heard + "the Bijou had to cancel a picture. Something about a reel that never came.";
                case "freight_squared": return heard + "the freight shed's square again. Leon's pleased, Walt's not saying.";
                case "freight_leaned": return heard + "somebody put a gun in Walt's face over in the yards." + (distance >= 2 ? " Two guns, some say." : "");
                case "freight_beaten": return heard + (distance >= 2 ? "Walt at the freight shed got beat half to death." : "Walt at the freight shed took a beating.");
                case "freight_lapsed": return heard + "the Hartmann freight went short again. Leon's asking who was supposed to fix it.";
                case "job_deal": return heard + "Lefty Moran's off Lindqvist's back. Somebody talked him round.";
                case "job_paid_back": return heard + "Lefty Moran paid back what he squeezed out of the hardware. Never thought I'd see the day.";
                case "job_backed_down": return heard + "Lefty Moran backed down to somebody outside Doyle's. Didn't think he had it in him.";
                case "job_beaten": return heard + (distance >= 2 ? "Lefty Moran's in the hospital. Broke both his legs, they say." : "Lefty Moran got a beating outside Doyle's Garage.");
                case "job_killed": return heard + "Lefty Moran's dead. Shot outside Doyle's. Nobody saw nothing, of course.";
                case "job_lost": return heard + "Lefty Moran gave somebody a hiding outside Doyle's. He's walking tall about it.";
                case "job_returned": return heard + "old Lindqvist got his money back. He's telling everybody who'll listen.";
                case "job_still": return heard + "Lindqvist's still short. Somebody said they'd fix it, and here we are.";
                case "lefty_car": return heard + (distance == 0 ? "some punk took my car. I know who. You know who." : "Lefty Moran's telling everybody you took his speedster. He's carrying iron about it.");
                case "lefty_car_back": return heard + "Lefty's speedster turned up back at his kerb. He's quieter about it now.";
                case "cards_won": return heard + $"you cleaned out the back room. {Grown(i.Text, i.Cents)}, off Red and Irv and the rest." + (distance >= 1 ? " Red's telling it like you cheated." : "");
                case "cards_lost": return heard + $"you left {Grown(i.Text, i.Cents)} on the card table upstairs." + (distance >= 1 ? " Red's been buying rounds with it." : "");
            }
            return null;
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
