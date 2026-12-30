using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>U005: one place on the maps - what it is called, what its badge shows and where its door is.</summary>
    public class MapPlace
    {
        public string Id, Name, Icon;
        public Vector2 Pos;
        /// <summary>The house it is in (or -1).</summary>
        public int Building = -1;
        /// <summary>Listed in the atlas's index (the beat posts are only on the sheet).</summary>
        public bool Listed = true;
        /// <summary>U008: shown only close in, smaller and unnamed till pointed at (the manholes that go somewhere).</summary>
        public bool Close;
        /// <summary>U011: one of the new places: how Danny comes to know of it (map, sign, word); null for the others.</summary>
        public string Found;
    }

    /// <summary>U005: every place the big map, the little map and the way-finder know, put together once from the city's own data.</summary>
    public static class MapPlaces
    {
        static readonly Dictionary<string, string> Markers = new()
        {
            ["ui/marker_bar"] = "bar", ["ui/marker_barber"] = "barber", ["ui/marker_grocery"] = "grocery", ["ui/marker_hardware"] = "hardware", ["ui/marker_home"] = "home",
            ["ui/marker_vet"] = "doctor", ["ui/marker_union"] = "union", ["ui/marker_market"] = "market", ["ui/marker_eats"] = "eats", ["ui/marker_pawn"] = "pawn",
            ["ui/marker_hotel"] = "hotel", ["ui/marker_dance"] = "dance", ["ui/marker_press"] = "press"
        };
        /// <summary>Places Danny has business in that the original left off its map.</summary>
        static readonly Dictionary<string, string> More = new()
        {
            ["quilty_office"] = "civic", ["doran_office"] = "civic", ["city_hall"] = "civic", ["regulars_club"] = "civic", ["freight_shed"] = "freight",
            [Chicago.Simulation.Harbor.Union] = "freight", [Chicago.Simulation.Harbor.Customs] = "civic", [Chicago.Simulation.Harbor.Keeler] = "freight", [Chicago.Simulation.Harbor.Solberg] = "freight", [Chicago.Simulation.Harbor.Office] = "eats"
        };
        static readonly Dictionary<string, string> Short = new()
        {
            ["home_hall"] = "Your flat", ["vet"] = "Doc Pettibone", ["union_hall"] = "Union hall, Local 9", ["quilty_office"] = "Ald. Quilty", ["doran_office"] = "Ald. Doran",
            ["regulars_club"] = "Regulars' Club", ["freight_shed"] = "North Branch Freight", ["belvedere"] = "The Belvedere",
            [Chicago.Simulation.Harbor.Union] = "Union Transit", [Chicago.Simulation.Harbor.Customs] = "Customs shed", [Chicago.Simulation.Harbor.Keeler] = "Keeler Cold Storage", [Chicago.Simulation.Harbor.Solberg] = "Solberg Storage", [Chicago.Simulation.Harbor.Office] = "Harbor Office, the Anchor"
        };

        /// <summary>U011: whether Danny knows of it (Game says, from his own list).</summary>
        public static System.Func<MapPlace, bool> Knows = _ => true;

        /// <summary>U011: the drawers of the atlas's index.</summary>
        public static readonly string[] Drawers = { "Night", "Trade", "City", "Work", "People" };
        public static string Drawer(string icon) => icon switch
        {
            "bar" or "dance" or "hotel" or "glove" or "note" or "star" or "mask" or "dice" or "chess" or "tea" or "radio" or "club" => "Night",
            "civic" or "press" or "chapel" or "police" or "coffin" or "law" or "bank" or "vote" or "book" or "phone" or "morgue" => "City",
            "freight" or "union" or "gear" or "doll" or "fuel" or "beer" or "crate" => "Work",
            "home" or "contact" or "eye" or "heart" or "cradle" or "key" or "soup" or "shake" or "coin" => "People",   // U015: and those who lend and collect: "Trade" was full
            _ => "Trade"
        };

        public static string Icon(string name) => "map/icon_" + name;

        public static List<MapPlace> Of(City city)
        {
            var all = new List<MapPlace>();
            foreach (var r in city.All.interiors)
            {
                var door = r.doors.FirstOrDefault(d => !d.inner);
                if (door == null) continue;
                string icon = null;
                if (!string.IsNullOrEmpty(r.marker)) Markers.TryGetValue(r.marker, out icon);
                if (icon == null && !More.TryGetValue(r.id, out icon)) continue;
                if (r.id == "bohemia") icon = "hotel";
                all.Add(new MapPlace { Id = r.id, Name = Short.TryGetValue(r.id, out var s) ? s : r.name, Icon = icon, Pos = Room.Outside(r, door, 20f), Building = r.building, Listed = r.id is not (Chicago.Simulation.Harbor.Customs or Chicago.Simulation.Harbor.Keeler or Chicago.Simulation.Harbor.Solberg) });
            }
            all.Add(new MapPlace { Id = "dutch", Name = "Dutch's Night Lunch", Icon = "contact", Pos = Contacts.PlaceOf("dutch") });
            all.Add(new MapPlace { Id = "feeney", Name = "Feeney, the Bijou", Icon = "contact", Pos = Contacts.PlaceOf("feeney") });
            // U011: the new places, whether he knows of them yet or not
            foreach (var v in Venues.All)
                if (city.All.interiors.FirstOrDefault(r => r.id == v.Id) is { } r) all.Add(new MapPlace { Id = v.Id, Name = v.Name, Icon = v.Icon, Pos = Room.Outside(r, r.doors[0], 20f), Building = r.building, Found = v.Found });
            // U008: Greenlawn, and the manholes a man can climb down (the others are only iron in the road)
            if (Cemetery.Grounds.width > 0) all.Add(new MapPlace { Id = "greenlawn", Name = Cemetery.Name, Icon = "chapel", Pos = Cemetery.EastGate });
            foreach (var n in Below.Networks)
                foreach (var h in n.hatches)
                    all.Add(new MapPlace { Id = h.id, Name = n.kind switch { "sewer" => "Manhole: the sewers", "freight" => "Manhole: the freight tunnel", _ => "Manhole: the subway works" }, Icon = "manhole", Pos = h.pos, Listed = false, Close = true });
            foreach (var d in city.Districts)
                if (d.police_posts != null)
                    for (int i = 0; i < d.police_posts.Length; i++)
                        all.Add(new MapPlace { Id = $"post_{d.id}_{i}", Name = "Police post", Icon = "police", Pos = d.police_posts[i].pos, Listed = false });
            return all;
        }
    }
}
