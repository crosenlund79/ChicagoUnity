using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U002.5: one act of violence on the street, as a record the later police, wanted and mission work can read: who did it
    /// to whom, with what, from which car, where, who saw it, and what came of it. Nothing acts on it yet.
    /// </summary>
    [Serializable]
    public class Incident
    {
        public int Id;
        /// <summary>"drive-by", "shooting", "run down" or "wreck".</summary>
        public string Kind;
        public string Attacker, Victim, Weapon, Vehicle, District;
        public float X, Y, Minute, Last;
        public int Shots, Hits, Witnesses;
        public List<string> Consequences = new();

        public override string ToString() =>
            $"#{Id} {Kind} in {District} at {GameClock.TextOf(Minute)}: {Attacker} on {Victim ?? "nobody in particular"}" +
            (Weapon != null ? $", {Weapon}" : "") + (Vehicle != null ? $" from {Vehicle}" : "") +
            $"; {Shots} shots, {Hits} hits, {Witnesses} saw it" + (Consequences.Count > 0 ? "; " + string.Join(", ", Consequences) : "");
    }

    /// <summary>The night's incidents. One shooter's shots within a short while are one incident.</summary>
    public class Incidents
    {
        const float Spell = 20f, Kept = 60;
        public readonly List<Incident> Log = new();
        public event Action<Incident> Opened;
        /// <summary>Who is about to see it: the number of people with eyes near a place.</summary>
        public Func<Vector2, float, int> Watchers = (_, _) => 0;
        public Func<Vector2, string> DistrictAt = _ => "";
        public Func<float> Clock = () => 0;
        int next = 1;
        readonly Dictionary<Person, Incident> open = new();
        readonly Dictionary<Person, string> names = new();
        readonly Dictionary<Incident, float> seen = new();

        public void Clear() { Log.Clear(); open.Clear(); seen.Clear(); next = 1; }

        public void Restore(List<Incident> saved)
        {
            Clear();
            if (saved == null) return;
            Log.AddRange(saved);
            foreach (var i in saved) next = Mathf.Max(next, i.Id + 1);
        }

        /// <summary>How the record names somebody: Danny, a named person, a crew, or a passer-by.</summary>
        public void Name(Person who, string name) => names[who] = name;
        public string NameOf(Person who) => who == null ? null : names.TryGetValue(who, out var n) ? n : who.Id == "danny" ? "Danny" : "a passer-by";

        public static string CarName(Car c) => c == null ? null : c.Owner == "danny" ? "Danny's sedan" : $"a {c.Type.id.Replace('_', ' ')}";

        Incident For(Person attacker, Vector2 at, string kind, Car vehicle)
        {
            float now = Clock();
            if (attacker != null && open.TryGetValue(attacker, out var i) && Time.time - seen[i] < Spell && (new Vector2(i.X, i.Y) - at).magnitude < 1500f)
            {
                if (vehicle != null && i.Kind == "shooting") { i.Kind = "drive-by"; i.Vehicle = CarName(vehicle); }
                i.Last = now;
                seen[i] = Time.time;
                return i;
            }
            i = new Incident
            {
                Id = next++, Kind = kind, Attacker = NameOf(attacker) ?? (vehicle != null ? "the driver of " + CarName(vehicle) : "somebody"), Vehicle = CarName(vehicle), District = DistrictAt(at),
                X = at.x, Y = at.y, Minute = now, Last = now, Witnesses = Watchers(at, 480f)
            };
            if (attacker != null) open[attacker] = i;
            seen[i] = Time.time;
            Log.Add(i);
            if (Log.Count > Kept) Log.RemoveAt(0);
            Opened?.Invoke(i);
            return i;
        }

        public void Fired(Person shooter, Vector2 at, Car vehicle)
        {
            var i = For(shooter, at, vehicle != null ? "drive-by" : "shooting", vehicle);
            i.Weapon ??= shooter.Gun?.Rules.display_name;
            i.Shots++;
        }

        public void Struck(Person shooter, object what, Vector2 at)
        {
            if (shooter == null || !open.TryGetValue(shooter, out var i)) return;
            if (what is Person p)
            {
                i.Hits++;
                i.Victim ??= NameOf(p);
                Note(i, NameOf(p) + " hit");
                if (p.Down) Note(i, NameOf(p) + " down");
            }
            else if (what is Car c)
            {
                i.Hits++;
                i.Victim ??= CarName(c);
                Note(i, CarName(c) + " shot up");
            }
        }

        /// <summary>Somebody fell: the incident of whoever shot them last says so.</summary>
        public void Fell(Person who)
        {
            string name = NameOf(who);
            for (int k = Log.Count - 1; k >= 0 && k >= Log.Count - 6; k--)
                if (Log[k].Consequences.Contains(name + " hit")) { Note(Log[k], name + " down"); return; }
        }

        public void Wrecked(Car car, Person driver)
        {
            string name = CarName(car);
            for (int k = Log.Count - 1; k >= 0 && k >= Log.Count - 6; k--)
                if (seen.TryGetValue(Log[k], out float t) && Time.time - t < 3f && Log[k].Consequences.Contains(name + " shot up")) { Note(Log[k], name + " wrecked"); return; }
            var i = For(driver, car.Pos, "wreck", null);
            i.Vehicle ??= name;
            Note(i, name + " wrecked");
        }

        public void RunDown(Car car, Person who)
        {
            var i = For(car.Occupant, car.Pos, "run down", car);
            i.Kind = i.Kind == "drive-by" ? i.Kind : "run down";
            i.Victim ??= NameOf(who);
            Note(i, NameOf(who) + " run down");
        }

        static void Note(Incident i, string what) { if (!i.Consequences.Contains(what)) i.Consequences.Add(what); }
    }
}
