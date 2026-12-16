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
        /// <summary>What Danny has learned or done, oldest first (shown with Known).</summary>
        public List<string> Notes = new();
        /// <summary>The original's case sheet: one line on where it stands, and the things, persons and places in it, what
        /// he knows, what he doesn't, and his leads. Only what he has been told or found out.</summary>
        public string Standing = "";
        public List<string> Things = new(), Persons = new(), Places = new(), Known = new(), Unknown = new(), Leads = new();
        /// <summary>A sure mark (he knows he has to go there) or an unsure one (a hunch).</summary>
        public bool Sure = true;

        public bool Open => State is States.Available or States.Active or States.Hunch;
    }
}
