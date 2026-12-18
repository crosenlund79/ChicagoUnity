using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: a chase that goes indoors, up stairs, down a manhole or into the subway. Every way Danny goes from one place to
    /// another (the street, a building's floor, a level of a network under the street) is a step on his trail. A copper who
    /// was with him and saw him take a step takes it after him: he walks to where Danny went in and comes out where Danny
    /// came out. One who did not see it does not know it - when he has lost Danny he may guess a way on (the footsteps on
    /// the stairs, a door still swinging), and may guess wrong. Inside, he searches; when he gives up he goes back out the
    /// way he came. A train that has pulled out cannot be followed. No copper knows a floor or a tunnel he was not shown.
    /// </summary>
    public class Pursuit
    {
        public class Step
        {
            public Vector2 From, To;
            /// <summary>Where it leads: a building or network and its level; -1 the street.</summary>
            public int Building = -1, Level;
            /// <summary>The building or network he left; -1 the street.</summary>
            public int Left = -1;
            public float Time;
            public bool Train, Running;
        }

        class Follower
        {
            public int Known, Next, Guessed = -1;
            public int Building = -1, Level;
            public readonly List<Step> Taken = new();
            public bool Out => Building < 0;
        }

        readonly List<Step> trail = new();
        readonly Dictionary<Officer, Follower> on = new();
        readonly Police police;
        readonly Player player;
        readonly Rooms rooms;
        readonly System.Random rng = new(77);
        public System.Action<string> Notice = _ => { };

        public Pursuit(Police police, Player player, Rooms rooms)
        {
            this.police = police;
            this.player = player;
            this.rooms = rooms;
        }

        (int building, int level) DannyAt()
        {
            var r = rooms.Current;
            return r == null ? (-1, 0) : (r.Data.building, r.Data.level);
        }

        Follower Of(Officer o)
        {
            if (!on.TryGetValue(o, out var f)) on[o] = f = new Follower { Known = trail.Count, Next = trail.Count };
            return f;
        }

        bool With(Follower f, (int building, int level) at) => f.Building == at.building && (f.Building < 0 || f.Level == at.level);

        /// <summary>Danny went from one place to another; whoever was with him and saw it knows the way.</summary>
        public void Moved(Vector2 from, Vector2 to, (int building, int level) was, int building, int level, bool train)
        {
            if (!train && was.building == building && (building < 0 || was.level == level)) return;   // the same place: nothing to follow
            if (trail.Count >= 64) { trail.RemoveAt(0); foreach (var f in on.Values) { f.Known = Mathf.Max(0, f.Known - 1); f.Next = Mathf.Max(0, f.Next - 1); f.Guessed--; } }
            int index = trail.Count;
            trail.Add(new Step { From = from, To = to, Building = building, Level = level, Left = was.building, Time = Time.time, Train = train, Running = player.Danny.Running });
            // only those hunting him who were with him: a copper on his rounds does not follow anybody anywhere
            foreach (var o in police.Everyone())
            {
                if (o.Down || !o.Body.Active || !o.Brain.Hunting || !o.Brain.KnowsHim) continue;
                if (!on.TryGetValue(o, out var f)) on[o] = f = new Follower { Known = index, Next = index };
                if (f.Next >= index && With(f, was) && police.Sees(o, from) && !train) f.Known = index + 1;
            }
        }

        /// <summary>Danny is where this copper cannot see him: another floor, another tunnel, inside while he is out.</summary>
        public bool Hidden(Officer o)
        {
            var at = DannyAt();
            var f = on.TryGetValue(o, out var g) ? g : null;
            int b = f?.Building ?? -1, l = f?.Level ?? 0;
            if (at.building < 0) return b >= 0;
            if (b != at.building || l != at.level) return true;
            // in the same building on the same floor, but the floor's rooms may not open on to each other: what walls allow
            return false;
        }

        /// <summary>Shown only where Danny could see him: the same place.</summary>
        public bool Shown(Officer o) => !on.TryGetValue(o, out var f) || f.Out || !Hidden(o);

        /// <summary>Where a following copper goes now, or null to let him hunt as he would.</summary>
        public OfficerBrain.Order? Steer(Officer o)
        {
            var b = o.Brain;
            if (!on.TryGetValue(o, out var f))
            {
                // a copper who came late, searching the street where Danny's last step began: he may guess at it
                if (b.State != OfficerBrain.States.Search || trail.Count == 0) return null;
                var last = trail[^1];
                if (last.Train || last.Left >= 0 || Time.time - last.Time > 40f || (o.Body.Pos - last.From).magnitude > 160f) return null;
                on[o] = f = new Follower { Known = trail.Count - 1, Next = trail.Count - 1 };
            }
            if (o.Down || !o.Body.Active) return null;
            // given up, and inside: back the way he came, step by step
            if (!b.Hunting && f.Taken.Count > 0)
            {
                var back = f.Taken[^1];
                if ((o.Body.Pos - back.To).magnitude < 20f)
                {
                    f.Taken.RemoveAt(f.Taken.Count - 1);
                    o.Body.Place(back.From, o.Body.Facing);
                    var prev = f.Taken.Count > 0 ? f.Taken[^1] : null;
                    f.Building = prev?.Building ?? -1;
                    f.Level = prev?.Level ?? 0;
                    if (f.Taken.Count == 0) on.Remove(o);
                }
                return new OfficerBrain.Order { Target = back.To, Speed = PoliceRules.SearchSpeed, Look = back.To, Icon = "" };
            }
            if (!b.Hunting) { if (f.Taken.Count == 0) on.Remove(o); return null; }
            // a way he knows Danny went and has not taken yet
            if (f.Next < f.Known && f.Next < trail.Count)
            {
                var s = trail[f.Next];
                if (s.Train) { f.Known = f.Next; return null; }
                if ((o.Body.Pos - s.From).magnitude < 22f)
                {
                    o.Body.Place(s.To, MapMath.Angle(s.To - s.From));
                    f.Building = s.Building;
                    f.Level = s.Level;
                    f.Taken.Add(s);
                    f.Next++;
                    b.LastKnown = s.To;
                    if (b.State == OfficerBrain.States.Search) b.State = OfficerBrain.States.Chase;
                    return new OfficerBrain.Order { Target = s.To, Speed = 0, Look = s.To, Icon = "alert" };
                }
                return new OfficerBrain.Order { Target = s.From, Speed = PoliceRules.ChaseSpeed, Look = s.From, Icon = "alert" };
            }
            // lost him here, and he went on by a way this copper did not see: a guess, once a step
            if (b.State == OfficerBrain.States.Search && f.Next < trail.Count && f.Guessed != f.Next && Hidden(o))
            {
                f.Guessed = f.Next;
                var s = trail[f.Next];
                float chance = s.Train ? 0 : .35f + (s.Running ? .3f : 0) + (Time.time - s.Time < 6f ? .15f : 0);
                if (rng.NextDouble() < chance) { f.Known = f.Next + 1; b.State = OfficerBrain.States.Chase; Notice(Guess(s)); }
            }
            return null;
        }

        static string Guess(Step s) => s.Building < 0 ? "Somebody heard the manhole cover ring. The police are coming up after you." : "Footsteps behind you - the police guessed which way you went.";

        /// <summary>For the smoke checks: what this copper knows of the trail.</summary>
        public string Report(Officer o) => on.TryGetValue(o, out var f) ? $"trail {trail.Count}, knows {f.Known}, next {f.Next}, in {f.Building}/{f.Level}" : $"trail {trail.Count}, not following";

        /// <summary>A new night, or a game loaded: nobody is following anybody.</summary>
        public void Reset()
        {
            on.Clear();
            trail.Clear();
        }

        /// <summary>A copper sent in from outside (a raid, a sting): he is in this place already.</summary>
        public void Inside(Officer o, Vector2 entry, Vector2 at, int building, int level)
        {
            var f = Of(o);
            var s = new Step { From = entry, To = at, Building = building, Level = level, Time = Time.time };
            f.Taken.Add(s);
            f.Building = building;
            f.Level = level;
            f.Known = f.Next = trail.Count;
            o.Body.Place(at, o.Body.Facing);
        }
    }
}
