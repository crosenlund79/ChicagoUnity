using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U014: people as they are heard: every footstep near Danny on what it falls on, a grunt or a cry when somebody is hurt, and
    /// the weight of a body going down, on stone or on boards.
    /// </summary>
    public class BodyAudio
    {
        const float StepsReach = 430f;
        readonly Sounds sounds;
        readonly Rooms rooms;
        readonly Dictionary<Person, float> cried = new();
        float stepped;
        int crowd;
        /// <summary>How wet the street is (0 to 1), and what is soft underfoot out there.</summary>
        public float Wet;
        public System.Func<Vector2, bool> Soft = _ => false;
        /// <summary>For the smoke run: what was heard last.</summary>
        internal readonly Dictionary<string, int> Count = new();

        public BodyAudio(Sounds sounds, Rooms rooms)
        {
            this.sounds = sounds;
            this.rooms = rooms;
            Person.Heard += Heard;
        }

        public void Dispose() => Person.Heard -= Heard;

        static bool Woman(Person p) { string n = p.Look ?? ""; return n.Contains("lady") || n.Contains("woman") || System.Array.Exists(Roster.NamedPeople, x => x.woman && x.id == p.Id); }

        /// <summary>What is underfoot there: the names of the steps/ sounds.</summary>
        public string Ground(Vector2 at)
        {
            var room = rooms.At(at);
            if (room == null) return Below.Deep(at) ? "stone" : Soft(at) ? "grass" : Wet > .22f ? "wet" : "pavement";
            string floor = room.Data.floor ?? "";
            if (Below.Is(room.Data.building)) return room.Data.sound is "sewer" or "outfall" ? "wet" : "stone";
            return floor.Contains("boards") || floor.Contains("carpet") || floor.Contains("parquet") || floor.Contains("gaming") ? "wood" : room.Data.level < 0 ? "stone" : "pavement";
        }

        void Heard(Person who, Person.Noise what, float strength)
        {
            float far = (who.Pos - sounds.Ear).magnitude;
            bool danny = who.Id == "danny";
            if (what == Person.Noise.Step)
            {
                if (far > StepsReach) return;
                // a crowd is a crowd: only so many feet at once, Danny's always
                if (Time.time - stepped > .1f) { stepped = Time.time; crowd = 0; }
                if (!danny && (crowd >= 2 || sounds.Walled(who.Pos))) return;
                if (!danny) crowd++;
                string on = Ground(who.Pos);
                float db = (danny ? -13f : -15f) + 5f * strength - 6f + (on == "wood" ? 1f : on == "wet" ? -1f : 0);
                Say("steps/" + on, who, db, danny ? 1f : .94f + (who.Seed() & 7) * .015f, StepsReach, .1f);
                return;
            }
            if (far > 1300f) return;
            bool woman = Woman(who);
            switch (what)
            {
                case Person.Noise.Pain:
                    if (cried.TryGetValue(who, out float t) && Time.time - t < .55f) return;
                    if (cried.Count > 40) cried.Clear();
                    cried[who] = Time.time;
                    sounds.Later(.06f, () => Say(woman ? "fight/pain_woman" : "fight/pain", who, Mathf.Lerp(-10f, -3f, strength), Own(who), 1100f, 1.6f));
                    break;
                case Person.Noise.Dying:
                    sounds.Later(.09f, () => Say(woman ? "fight/dying_woman" : "fight/dying", who, -4f, Own(who), 1100f, 1.4f));
                    break;
                case Person.Noise.Collapse:
                    // he goes over; then the weight of him arrives
                    sounds.Later(.3f, () =>
                    {
                        string on = Ground(who.Pos);
                        Say(on == "wood" ? "fight/fall_indoors" : "fight/fall", who, Mathf.Lerp(-5f, 3f, strength), 1f, 1300f, .2f);
                    });
                    break;
            }
        }

        /// <summary>One man's voice is a little higher or lower than another's, always the same.</summary>
        static float Own(Person p) => .94f + (p.Id.GetHashCode() & 15) * .008f;

        void Say(string name, Person who, float db, float pitch, float reach, float up)
        {
            Count[name] = Count.TryGetValue(name, out int n) ? n + 1 : 1;
            sounds.PlayAt(name, who.Pos, db, pitch, reach, Bus.Effects, up: up);
        }
    }
}
