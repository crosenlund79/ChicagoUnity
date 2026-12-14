using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// The residents who are near enough to matter: each has a body, a figure and a mind. They get them out of sight,
    /// on their way to where Danny may see them, and hand them back once he has left them behind.
    /// </summary>
    public class Crowd
    {
        const float Near = 300f, Gone = 480f, GoneDown = 780f, Teleport = 600f;
        const int Most = 60, AtOnce = 12;
        static readonly string[] Kinds = { "stroll", "brisk", "drunk", "carry", "stand" };

        public readonly List<Pedestrian> People = new();
        public readonly Residents Residents;
        /// <summary>The list of people changed since this was last looked at.</summary>
        public bool Changed = true;
        readonly DistrictData data;
        readonly Rect home;
        readonly System.Random rng = new(1933);
        readonly Transform parent;
        readonly Queue<Person> spare = new();
        /// <summary>Bodies waiting for somebody to wear them.</summary>
        public int Spare => spare.Count;
        Pedestrian[] bodies = new Pedestrian[0];
        Rect view;
        float minute;

        /// <param name="home">The ward the development figures count people in.</param>
        public Crowd(DistrictData data, Rect home, Transform parent)
        {
            this.home = home;
            this.data = data;
            this.parent = parent;
            Residents = new Residents(data) { CameOut = CameOut, Dismiss = Dismiss };
        }

        static int Limit => Stress.People > 0 ? Stress.People * 2 : Stress.Ward > 0 ? 2000 : Most;

        public int Wanted(Rect view, float minute, float rain) => Mathf.RoundToInt(Residents.Natural(Map.Grow(view, Near), minute, rain) * Residents.Scale);

        /// <summary>A night begins, or a game is loaded.</summary>
        public void Begin(Rect view, float minute, float rain, Vector2 danny)
        {
            while (People.Count > 0) PutAway(People[^1]);
            Residents.Scale = Stress.People > 0 ? Stress.People / Mathf.Max(.5f, Residents.Natural(Map.Grow(view, Near), minute, rain))
                : Stress.Ward > 0 ? Stress.Ward / Mathf.Max(.5f, Residents.Natural(home, minute, rain)) : 1f;
            bodies = new Pedestrian[0];   // nobody has a body until everybody has a place
            Residents.Begin(view, minute, rain, danny);
            bodies = new Pedestrian[Residents.People.Count];
            Exchange(view, minute, true);
        }

        /// <summary>Four times a second: who has come near, and who has been left behind.</summary>
        public void Exchange(Rect view, float minute, bool anywhere = false)
        {
            anywhere |= (view.center - this.view.center).magnitude > Teleport;
            this.view = view;
            this.minute = minute;
            Rect keep = Map.Grow(view, Gone), keepDown = Map.Grow(view, GoneDown), sight = Map.Grow(view, Residents.Hide);
            var all = Residents.People.All;
            for (int k = People.Count - 1; k >= 0; k--)
            {
                if (k >= People.Count) continue;   // left with somebody else
                var p = People[k];
                if (!p.Body.Active && !sight.Contains(p.Body.Pos)) { Release(p, true); continue; }   // went in at a door
                if (!(p.Body.Down ? keepDown : keep).Contains(p.Body.Pos)) { Release(p, false); continue; }
                var c = all[p.Citizen];
                c.Pos = p.Body.Pos;
                all[p.Citizen] = c;
            }
            var found = Residents.People.Within(Map.Grow(view, Near), anywhere ? new Rect() : sight);
            int room = Mathf.Min(Limit - People.Count, anywhere ? int.MaxValue : Mathf.Max(AtOnce, Limit / 6));
            for (int k = 0; k < found.Length && room > 0; k++, room--) Embody(found[k], null);
        }

        // ------------------------------------------------------------------ a body for a resident, and back

        Person Dressed(string look, int seed, bool crate)
        {
            if (spare.Count == 0) return new Person(parent, "Passer-by", look, Appearances.Of(look, seed), seed, crate);
            var p = spare.Dequeue();
            p.Dress(look, Appearances.Of(look, seed), seed, crate);
            return p;
        }

        void Embody(int i, Vector2? door)
        {
            var all = Residents.People.All;
            var c = all[i];
            if (c.Doing is not (Doing.Walking or Doing.Standing)) return;
            var lead = Make(i, c, door);
            if (c.Gait is not (Gait.Stand or Gait.Carry) && lead.Brain.Route == data.crowd_lanes[c.Lane].points) lead.Brain.Turn = at => Turn(i, at);
            if (c.Partner < 0) return;
            var other = all[c.Partner];
            if (other.Doing != Doing.ArmInArm) return;
            other.Pos = c.Pos + new Vector2(10, 6);
            other.At = c.At;
            other.Dir = c.Dir;
            var arm = Make(c.Partner, other, null);
            arm.Companion = arm.Pair = lead;
            lead.Pair = arm;
        }

        Pedestrian Make(int i, Citizen c, Vector2? door)
        {
            var pts = data.crowd_lanes[c.Lane].points;
            int before = Mathf.Clamp((int)c.At, c.Lo, Mathf.Max(c.Lo, c.Hi - 1)), index = c.Dir > 0 ? before + 1 : before, dir = c.Dir;
            var route = pts;
            Vector2? visit = null;
            if (c.Gait == Gait.Stand) { route = new[] { c.Pos }; index = 0; }
            else if (c.Gait == Gait.Carry) { route = new[] { pts[c.Lo], pts[c.Hi] }; index = c.Dir > 0 ? 1 : 0; }
            else if (door != null)
            {
                var way = new List<Vector2> { door.Value };
                for (int k = (int)c.At; k >= 0 && k < pts.Length; k += c.Dir) way.Add(pts[k]);
                route = way.ToArray();
                index = dir = 1;
            }
            else if (c.Door >= 0 && (data.crowd_doors[c.Door].pos - c.Pos).magnitude < Near)
            {
                visit = data.crowd_doors[c.Door].pos;
                route = new[] { c.Pos, visit.Value };
                index = dir = 1;
            }
            int seed = Residents.SeedOf(i);
            string look = CrowdPlan.AllLooks[c.Look];
            var spec = new WalkerData { look = look, kind = Kinds[(int)c.Gait], face = c.Gait == Gait.Stand ? c.Face : 0, lines = Residents.LinesOf(i) };
            var p = new Pedestrian(Dressed(look, seed, c.Gait == Gait.Carry), spec, route, c.Pos, seed) { Citizen = i, Visit = visit };
            p.Brain.Index = Mathf.Clamp(index, 0, route.Length - 1);
            p.Brain.Dir = dir;
            p.Brain.Carrying = c.Carrying;
            if (c.Rest > 0 && c.Gait != Gait.Stand) p.Brain.PauseFor(c.Pos + MapMath.Orthogonal(route[p.Brain.Index] - c.Pos), c.Rest);
            var wounds = Residents.HurtOf(i);
            if (wounds != null) p.Body.Condition.CopyFrom(wounds);
            c.Doing = Doing.Near;
            var all = Residents.People.All;
            all[i] = c;
            bodies[i] = p;
            People.Add(p);
            Changed = true;
            return p;
        }

        /// <summary>Somebody in the flesh passes a crossing to another quarter: do they take it? Their arm goes with them.</summary>
        (Vector2[], int, int)? Turn(int i, int at)
        {
            var people = Residents.People;
            var all = people.All;
            var c = all[i];
            int from = people.Lanes.Start[c.Lane], last = people.Lanes.Count(c.Lane) - 1;
            if (at > last) return null;
            int to = people.Turns[from + at];
            if (to < 0 || (at != 0 && at != last && rng.NextDouble() > Population.Crossing)) return null;
            var (lane, k) = people.Place(to);
            int end = people.Lanes.Count(lane) - 1, dir = k == 0 ? 1 : k == end ? -1 : rng.Next(2) * 2 - 1;
            Over(i);
            if (c.Partner >= 0) Over(c.Partner);
            return (data.crowd_lanes[lane].points, k, dir);

            void Over(int who)
            {
                var o = all[who];
                (o.Lane, o.Lo, o.Hi, o.At, o.Dir) = (lane, 0, end, k, (sbyte)dir);
                all[who] = o;
            }
        }

        void PutAway(Pedestrian p)
        {
            People.Remove(p);
            if (p.Citizen < bodies.Length) bodies[p.Citizen] = null;
            p.Body.Undress();
            spare.Enqueue(p.Body);
            Changed = true;
        }

        /// <summary>The body goes; the resident walks on from here, or has gone in. Couples go together.</summary>
        void Release(Pedestrian p, bool indoors)
        {
            var other = p.Pair;
            if (other != null && !People.Contains(other)) other = null;
            if (other != null && other.Body.Down) (p, other) = (other, p);   // the dead first: they let go of the living
            Return(p, indoors);
            PutAway(p);
            if (other == null) return;
            Return(other, indoors);
            PutAway(other);
        }

        void Return(Pedestrian p, bool indoors)
        {
            int i = p.Citizen;
            var body = p.Body;
            var people = Residents.People;
            var all = people.All;
            if (body.Down) { Residents.Lose(i); return; }
            Residents.Remember(i, body.Condition);
            var c = all[i];
            if (c.Doing != Doing.Near) return;   // gone in already, with the other one
            c.Doing = c.Gait == Gait.Stand ? Doing.Standing : p.Companion != null && c.Partner >= 0 ? Doing.ArmInArm : Doing.Walking;
            c.Rest = 0;
            c.Door = -1;
            c.Carrying = p.Brain.Carrying;
            if (c.Gait == Gait.Stand) c.Pos = p.Brain.Spot ?? body.Pos;
            else
            {
                Vector2 toward = p.Brain.Route[Mathf.Clamp(p.Brain.Index, 0, p.Brain.Route.Length - 1)] - body.Pos;
                c.At = Mathf.Clamp(people.Nearest(c.Lane, body.Pos), c.Lo, c.Hi);
                Vector2 ahead = people.PointAt(c.Lane, Mathf.Min(c.At + 1, c.Hi)) - people.PointAt(c.Lane, Mathf.Max(c.At - 1, c.Lo));
                c.Dir = (sbyte)(Vector2.Dot(toward, ahead) >= 0 ? 1 : -1);
                c.Pos = people.PointAt(c.Lane, c.At);
            }
            all[i] = c;
            if (indoors) Residents.GoIn(i);
        }

        void CameOut(int i, Vector2 door)
        {
            if (bodies.Length > 0 && People.Count < Limit && Map.Grow(view, Near).Contains(door)) Embody(i, door);
        }

        /// <summary>The street is fuller than the hour: home if nobody is looking, or in at the next open door.</summary>
        bool Dismiss(int i)
        {
            var p = bodies[i];
            if (p == null || p.Body.Down || p.Visit != null) return false;
            Rect sight = Map.Grow(view, Residents.Hide);
            if (!sight.Contains(p.Body.Pos) && (p.Pair == null || !sight.Contains(p.Pair.Body.Pos)))
            {
                Release(p, true);
                return true;
            }
            if (p.Pair != null || p.Brain.Kind != "stroll" || p.Brain.State != PedestrianBrain.States.Walk) return false;
            int door = Residents.DoorNear(p.Body.Pos, minute, 160f);
            if (door < 0) return false;
            p.Visit = data.crowd_doors[door].pos;
            p.Brain.Turn = null;
            p.Brain.Route = new[] { p.Body.Pos, p.Visit.Value };
            p.Brain.Index = p.Brain.Dir = 1;
            return true;
        }

        public void Tick()
        {
            foreach (var p in People)
                if (p.Visit != null && p.Body.Active && !p.Body.Down && (p.Body.Pos - p.Visit.Value).sqrMagnitude < 81f) p.Body.Active = false;   // gone in
        }

        public void Dispose() => Residents.Dispose();
    }
}
