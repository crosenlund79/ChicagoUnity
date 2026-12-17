using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U006: the buildings with floors in them - Danny's house, the Evening Ledger and the Hotel Bohemia. They are set out,
    /// drawn and checked by Tools/map/storeys.py, which writes Data/storeys.json on the original's layout: this puts them
    /// into the districts before anything else reads those. A floor is a room with a level (0 the street's, 1 the second
    /// floor, -1 the basement), and a flight of stairs stands in the same place on both floors it joins. Another building
    /// is another function in that script: nothing in the game knows these three by name because they have floors.
    /// </summary>
    public static class Storeys
    {
#pragma warning disable 0649
        class Change
        {
            public Dictionary<int, BuildingData> buildings;
            public RoomRecord[] rooms;
            /// <summary>Buildings whose ordinary street door is gone: they have floors of their own now.</summary>
            public int[] drop;
            public PropData[] props;
            public InteriorData[] interiors;
        }

        class File
        {
            public Change riverside, halloran, market;
            public HouseholdData[] households;
        }
#pragma warning restore 0649

        /// <summary>How far east Danny's flat went when his house became a house of flats (it kept its shape).</summary>
        public const float HomeMoved = 314f;

        /// <summary>Who lives and works in them, for Households.</summary>
        public static HouseholdData[] People { get; private set; } = new HouseholdData[0];

        public static void Apply(DistrictData[] districts)
        {
            var file = CityFiles.Load<File>("storeys");
            People = file.households;
            foreach (var d in districts)
            {
                var c = d.id switch { "riverside" => file.riverside, "halloran" => file.halloran, "market" => file.market, _ => null };
                if (c == null) continue;
                foreach (var b in c.buildings) d.buildings[b.Key] = b.Value;
                d.rooms = d.rooms.Where(r => !c.drop.Contains(r.index)).Select(r => c.rooms.FirstOrDefault(n => n.id == r.id) ?? r).ToArray();
                d.props = d.props.Concat(c.props).ToArray();
                // theirs come last and in order: the first room of a floor is the one that fills it
                d.interiors = d.interiors.Where(r => c.interiors.All(n => n.id != r.id)).Concat(c.interiors).ToArray();
            }
        }
    }

#pragma warning disable 0649
    /// <summary>A building's people: where they may stand, the ways between, and their rounds. Places from the building's corner.</summary>
    public class HouseholdData
    {
        public string hall;
        public Dictionary<string, Node> nodes;
        public string[][] ways;
        public TenantData[] folk;
        public class Node { public int level; public float x, y; }
    }

    public class TenantData
    {
        public string id, name, look, prompt;
        public float pace = 58f;
        public Mode[] modes;
        /// <summary>What they are at between two hours (minutes since the first midnight; may run past 24 h).</summary>
        public class Mode { public float[] hours; public Stop[] stops; }
        /// <summary>A node (one beginning with @ is behind a door, or outside), how long there, and what they do.</summary>
        public class Stop { public string node, does; public float wait; }
    }
#pragma warning restore 0649
}
