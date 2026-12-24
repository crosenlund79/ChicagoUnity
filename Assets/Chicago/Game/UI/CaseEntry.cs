using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U003: one line of the casebook (the original's Casebook entry): an assignment, a lead, an errand or a hunch, how it
    /// stands, what to do next and where. The journal lists them; the one Danny follows shows on the HUD and the map.
    /// </summary>
    public class CaseEntry
    {
        public enum Kinds { Assignment, Lead, Errand, Contact }
        public enum States { Available, Active, Hunch, Done, Failed }

        /// <summary>A stable id ("rourke_job", "cafe", "freight", "dutch_crate", "bijou_reel", "last_song", "thompson").</summary>
        public string Id;
        public string Title, Giver, Objective = "";
        public Kinds Kind;
        public States State;
        /// <summary>Where to go next (map px), if anywhere.</summary>
        public Vector2? Where;
        public string WhereName = "";
        /// <summary>U014: the room's and the person's own ids, when the sheet knows them (Game.WaysTo makes directions of them).</summary>
        public string PlaceId = "", WhoId = "";
        /// <summary>U014: one line of how to get there; Warn: not now (shut, out).</summary>
        public class Way { public string What, Words; public bool Warn; }
        /// <summary>U014: it has not begun: what is marked is where to say yes to it, not where the work is.</summary>
        public bool Begins => State == States.Available;
        /// <summary>What Danny has learned or done, oldest first (shown with Known).</summary>
        public List<string> Notes = new();
        /// <summary>The original's case sheet: one line on where it stands, and the things, persons and places in it, what
        /// he knows, what he doesn't, and his leads. Only what he has been told or found out.</summary>
        public string Standing = "";
        public List<string> Things = new(), Persons = new(), Places = new(), Known = new(), Unknown = new(), Leads = new();
        /// <summary>U013: the storyline it belongs to (in the journal's order; main ones first), and what a quest's sheet has besides.</summary>
        public class Step { public string Text; public bool Done, Optional; }
        public string Story = "", StoryAbout = "", About = "", Reward = "", Ending = "", Urgent = "";
        public int StoryOrder = 100, Night;
        public bool Main, ChainOpen;
        public readonly List<Step> Steps = new();
        public readonly List<(string title, States state, bool here)> Chain = new();
        public readonly List<string> CameOf = new();
        /// <summary>Every place where something of it can be done now (Where is the next of them).</summary>
        public readonly List<(string name, Vector2 at)> Marks = new();

        /// <summary>A sure mark (he knows he has to go there) or an unsure one (a hunch).</summary>
        public bool Sure = true;

        public bool Open => State is States.Available or States.Active or States.Hunch;
    }
}
