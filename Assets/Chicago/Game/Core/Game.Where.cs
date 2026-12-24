using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U014: how to get there. For any sheet of the journal that has somewhere to go: whom to speak to, in what house, on which
    /// floor, in which street and ward, when its door is open, and when the one he wants is in. The hours of a house are on its
    /// door; a man's own hours Danny only knows once he has met him, and where a sheet has no place, none is hinted at.
    /// </summary>
    public partial class Game
    {
        internal List<CaseEntry.Way> WaysTo(CaseEntry c)
        {
            var ways = new List<CaseEntry.Way>();
            void Say(string what, string words, bool warn = false) { if (!string.IsNullOrEmpty(words)) ways.Add(new CaseEntry.Way { What = what, Words = words, Warn = warn }); }
            if (!c.Open || c.Where is not { } at) return ways;

            string who = c.WhoId != "" ? c.WhoId : Conversations.Names.FirstOrDefault(n => n.Value == c.WhereName && !IsThing(n.Key)).Key ?? "";
            var place = c.PlaceId != "" ? Rooms.PlaceOf(c.PlaceId) : null;
            place ??= Rooms.Places.Find(p => p.Plan.level == 0 && p.Plan.doors.Length > 0 && !Below.Is(p.Plan.building) && (Room.Outside(p.Plan, p.Plan.doors[0], 20f) - at).sqrMagnitude < 9f);
            place ??= who != "" ? Rooms.Places.Find(p => p.Plan.people.Any(o => o.id == who && (Below.Up(o.pos) - at).sqrMagnitude < 9f)) : null;
            // the room of the house he sits in, when he has one of his own there (a back room, a floor up)
            if (who != "" && place != null && !place.Plan.people.Any(o => o.id == who))
                place = Rooms.Places.Find(p => p.Plan.building == place.Plan.building && p.Plan.people.Any(o => o.id == who)) ?? place;

            if (who != "") Say("Speak to", QuestBook.Person(who));
            else if (c.WhereName != "" && c.WhereName != place?.Plan.name) Say("Look for", c.WhereName);
            if (place != null)
            {
                string front = place.Plan.level == 0 ? place.Plan.name : Rooms.Places.Find(p => p.Plan.building == place.Plan.building && p.Plan.level == 0 && p.Plan.doors.Any(d => !d.inner))?.Plan.name;
                Say("Building", front != null && front != place.Plan.name ? $"{front} ({place.Plan.name})" : place.Plan.name);
                if (Below.Is(place.Plan.building)) Say("Floor", "Under the street");
                else Say("Floor", Rooms.NameOf(place.Plan.level));
            }
            string ward = whole.At(at).name, street = city.PlaceName(at);
            Say("Street", street == ward ? "" : street);
            Say("District", ward);
            if (place != null)
            {
                bool open = place.Opens(Clock.Minute);
                string hours = "";
                if (Venues.Of(place.Plan.id) is { } v) hours = HoursOf(m => v.Open(m / 60f % 24f));
                else if (place.Record is { } r && !place.Forced) hours = HoursOf(r.Opens);
                Say("Hours", hours == "" ? open ? "The door is open now" : "Shut now" : $"{hours}  ·  {(open ? "open now" : "shut now")}", !open);
            }
            if (who != "" && !place_only(who) && Talk.Met.Contains(who))
            {
                bool present = Conversations.InRoom(who, Clock.Minute, out _);
                string hours = HoursOf(m => Conversations.InRoom(who, m, out _));
                if (hours != "") Say("There", $"{hours}  ·  {(present ? "there now" : "not there now")}", !present);
                else if (!present) Say("There", "Not there now", true);
            }
            Vector2 far = at - Where;
            string near = far.magnitude < 160f ? "Right here" : $"About {Mathf.Max(1, Mathf.RoundToInt(far.magnitude * Acoustics.Metre * 1.0936f / 10f)) * 10} yards {Towards(far)}, as the crow flies";
            Say("How far", near);
            return ways;

            static bool place_only(string id) => IsThing(id);
        }

        /// <summary>A desk, a board, a portrait: something to look at, nobody to speak to.</summary>
        static bool IsThing(string id) => id.EndsWith("_desk") || id.EndsWith("_records") || id.EndsWith("_board") || id.EndsWith("_stairs") || id.EndsWith("_portrait") || id.EndsWith("_map") || id.EndsWith("_photos")
            || id.EndsWith("_crates") || id.EndsWith("_gate") || id.EndsWith("_lift") || id.EndsWith("_paper") || id is "bed" or "newsstand" or "phone" or "u_timebook" or "u_manifest";

        static string Towards(Vector2 d)
        {
            string ns = d.y < 0 ? "north" : "south", ew = d.x < 0 ? "west" : "east";
            return Mathf.Abs(d.x) > Mathf.Abs(d.y) * 2.4f ? ew : Mathf.Abs(d.y) > Mathf.Abs(d.x) * 2.4f ? ns : ns + ew;
        }

        /// <summary>"6 PM to 4 AM" out of anything that is so at some minutes of the day and not at others; "" when it always or never is.</summary>
        internal static string HoursOf(System.Func<float, bool> so)
        {
            const int Step = 15, N = 1440 / Step;
            var on = new bool[N];
            for (int i = 0; i < N; i++) on[i] = so(i * Step + .01f);
            if (on.All(x => x)) return "At all hours";
            if (!on.Any(x => x)) return "";
            var spans = new List<string>();
            for (int i = 0; i < N; i++)
            {
                if (!on[i] || on[(i + N - 1) % N]) continue;
                int j = i;
                while (on[j % N]) j++;
                spans.Add($"{Hour(i * Step)} to {Hour(j % N * Step)}");
            }
            return string.Join(", ", spans.Take(3));

            static string Hour(int m)
            {
                if (m == 0) return "midnight";
                if (m == 720) return "noon";
                int h = m / 60 % 12;
                return $"{(h == 0 ? 12 : h)}{(m % 60 == 0 ? "" : $":{m % 60:00}")} {(m < 720 ? "AM" : "PM")}";
            }
        }
    }
}
