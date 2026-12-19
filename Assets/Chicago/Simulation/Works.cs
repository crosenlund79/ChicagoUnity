using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U008: the city's own work on its streets. Something goes wrong - a car that will not go, a fire, a hydrant knocked
    /// off its stand, a lamp put out - and somebody telephones it in; the job waits for a crew of the right kind, the crew
    /// goes, does the work and comes back. Every job is a record: where, what, how bad, when it was found and reported,
    /// which crew has it, how far along it is. The game drives the crews it can see; everything else moves on here, by
    /// the clock, so a street Danny left is found as it would be. Clearing a street never touches the police's record of
    /// what happened on it (the incident a job came from is only named).
    /// </summary>
    public class Works
    {
        public const string Reported = "reported", Queued = "queued", Dispatched = "dispatched", Responding = "responding", Resolved = "resolved";
        public const string Tow = "tow", Fire = "fire", Repair = "repair";
        /// <summary>U010.5: Doyle's man with his tools, and Doyle's own tow truck: they come for Danny's car when he telephones.</summary>
        public const string Mechanic = "mechanic", Recover = "recover";
        /// <summary>Crews idle at the depot, on the way out, at work, on the way back.</summary>
        public const string Idle = "idle", Out = "out", Working = "working", Back = "back";
        /// <summary>How fast a crew covers the streets out of sight (map px a game minute), and how long each kind of work takes.</summary>
        public const float Pace = 230f;
        const int KeepDone = 12, MostOpen = 28;

        public class Job
        {
            public int Id;
            /// <summary>"wreck", "breakdown", "accident", "abandoned", "burning", "hydrant", "lamp", "obstruction".</summary>
            public string Kind = "", Stage = Reported, Service = Tow, District = "", Place = "";
            public float X, Y;
            /// <summary>1 out of the way; 2 in a lane, or water in the street; 3 a crossing shut, or fire.</summary>
            public int Severity = 1;
            /// <summary>Absolute game minutes (nights since the first, as minutes, plus the clock).</summary>
            public double Found, Due, Started, Closed;
            public int Crew = -1;
            /// <summary>A job that must close first: the fire before the tow.</summary>
            public int After;
            /// <summary>The vehicle in it, for the record (and for putting it back where it stood if a save comes back).</summary>
            public string Vehicle, Owner;
            public int Paint;
            public float Heading;
            public bool Blocking, Police, Danny;
            /// <summary>The city's own trouble (not of Danny's making): at most a few of these at once.</summary>
            public bool Own;
            /// <summary>The car's damage, kept so that a wreck still waiting after a sleep or a load stands as it was.</summary>
            public float[] Damage;
            public int Lamp = -1, Prop = -1;
            /// <summary>The U002.5 incident it came from (0: none). The incident stays when the street is cleared.</summary>
            public int Incident;
            public string Note = "";
            /// <summary>U010.5: how long this one takes, if it says so itself.</summary>
            public float Minutes;
            public Vector2 At() => new(X, Y);
            public bool IsOpen() => Stage != Resolved;
            public string Words() => Kind switch
            {
                "wreck" => Police ? "a wrecked police car" : $"a wrecked {Name(Vehicle)}",
                "breakdown" => $"a {Name(Vehicle)} broken down",
                "accident" => $"a {Name(Vehicle)} in a smash",
                "abandoned" => $"a {Name(Vehicle)} left standing",
                "burning" => $"a {Name(Vehicle)} on fire",
                "hydrant" => "a broken hydrant",
                "lamp" => "a street lamp out",
                "service" => "your car, waiting for Doyle's man",
                "recover" => "your car, waiting for Doyle's tow truck",
                _ => "something in the road"
            };
            static string Name(string v) => string.IsNullOrEmpty(v) ? "car" : v.Replace('_', ' ');
        }

        public class Crew
        {
            public string Service = Tow, Name = "", Depot = "";
            public int Job = -1;
            public string Stage = Idle;
            public double Since, Due;
            /// <summary>Where it stands, or was last known to (map px).</summary>
            public float X, Y, HomeX, HomeY, FromX, FromY;
            /// <summary>The game is driving it, in the street; the clock leaves it alone.</summary>
            [NonSerialized] public bool Here;
            public Vector2 At() => new(X, Y);
            public void Put(Vector2 p) { X = p.x; Y = p.y; }
            public Vector2 Home() => new(HomeX, HomeY);
        }

        public List<Job> Jobs = new();
        public List<Job> Done = new();
        public List<Crew> Crews = new();
        public int Next = 1;
        /// <summary>Jobs let go from a full queue since the game last looked (it puts their lamp or hydrant right).</summary>
        [NonSerialized] public List<Job> Dropped = new();
        /// <summary>When the city last made trouble of its own, and how many times tonight.</summary>
        public double Last;
        public int Tonight;

        public static double Now(int night, float minute) => (night - 1) * 1440.0 + minute;

        public static float WorkTime(Job j) => j.Minutes > 0 ? j.Minutes : j.Kind switch
        {
            "burning" => 30f,
            "hydrant" => 34f,
            "lamp" => 32f,
            _ => 30f
        };

        public Job Get(int id) => Jobs.Find(j => j.Id == id);
        public Crew CrewOf(Job j) => j.Crew >= 0 && j.Crew < Crews.Count ? Crews[j.Crew] : null;
        public IEnumerable<Job> Open(string service) => Jobs.Where(j => j.Service == service && j.IsOpen());

        /// <summary>The crews and where they keep their trucks, once (a save from before U008 has none).</summary>
        public void Staff(IEnumerable<(string service, string name, string depot, Vector2 home)> crews)
        {
            // U010.5: by name, so a save from before a crew was taken on gets it after the ones it knows
            foreach (var (service, name, depot, home) in crews)
                if (!Crews.Exists(c => c.Name == name)) Crews.Add(new Crew { Service = service, Name = name, Depot = depot, X = home.x, Y = home.y, HomeX = home.x, HomeY = home.y });
        }

        /// <summary>Something wrong in the street. Somebody calls it in after <paramref name="delay"/> minutes.</summary>
        public Job Report(string kind, Vector2 at, string district, double now, float delay, int severity, string service)
        {
            var j = new Job { Id = Next++, Kind = kind, X = at.x, Y = at.y, District = district, Found = now, Due = now + delay, Severity = severity, Service = service };
            Jobs.Add(j);
            if (Jobs.Count > MostOpen)
            {
                // the city never keeps more than it can work through: the slightest of what nobody has started goes quietly
                var drop = Jobs.Where(o => o.Stage is Reported or Queued && o.Severity == 1 && o != j).OrderBy(o => o.Found).FirstOrDefault();
                if (drop != null) { Close(drop, now, "seen to by somebody else"); Dropped.Add(drop); }
            }
            return j;
        }

        public void Close(Job j, double now, string note = null)
        {
            if (!j.IsOpen()) return;
            j.Stage = Resolved;
            j.Closed = now;
            if (note != null) j.Note = note;
            if (CrewOf(j) is { } c && c.Job == j.Id) Home(c, now);
            j.Crew = -1;
            Jobs.Remove(j);
            Done.Add(j);
            if (Done.Count > KeepDone) Done.RemoveAt(0);
            // a job waiting on this one is free to go
            foreach (var o in Jobs) if (o.After == j.Id) o.After = 0;
        }

        public static double Travel(Vector2 a, Vector2 b) => (Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y)) / Pace + 1.0;

        /// <summary>
        /// The clock's part: reports come in, waiting jobs get a crew, and crews the game is not driving go, work and come
        /// back on time. Returns the jobs it closed, for the game to clear from the street.
        /// </summary>
        public List<Job> Advance(double now)
        {
            var closed = new List<Job>();
            foreach (var j in Jobs.ToList())
            {
                if (j.Stage == Reported && now >= j.Due) j.Stage = Queued;
                if (j.Stage == Queued && j.After == 0 && Free(j.Service) is { } crew) Send(crew, j, now);
            }
            foreach (var c in Crews)
            {
                if (c.Here) continue;
                var j = c.Job >= 0 ? Get(c.Job) : null;
                switch (c.Stage)
                {
                    case Out:
                        if (j == null) { Home(c, now); break; }
                        c.Put(Vector2.Lerp(new Vector2(c.FromX, c.FromY), j.At(), Mathf.Clamp01((float)((now - c.Since) / Math.Max(1, c.Due - c.Since)))));
                        if (now >= c.Due) Start(c, j, now);
                        break;
                    case Working:
                        if (j == null) { Home(c, now); break; }
                        if (now >= c.Due) { closed.Add(j); Close(j, now); }
                        break;
                    case Back:
                        c.Put(Vector2.Lerp(new Vector2(c.FromX, c.FromY), c.Home(), Mathf.Clamp01((float)((now - c.Since) / Math.Max(1, c.Due - c.Since)))));
                        if (now >= c.Due) { c.Stage = Idle; c.Put(c.Home()); }
                        break;
                }
            }
            return closed;
        }

        /// <summary>The idle crew of a service whose depot is nearest... any idle one will do; the nearest of them is picked by the caller.</summary>
        Crew Free(string service)
        {
            Crew best = null;
            foreach (var c in Crews) if (c.Service == service && c.Stage == Idle && c.Job < 0 && !c.Here) { best ??= c; }
            return best;
        }

        /// <summary>Waiting jobs are taken by importance: a fire or a shut crossing first, then a lane, then the rest, oldest first.</summary>
        public Job NextFor(string service) => Jobs.Where(j => j.Service == service && j.Stage == Queued && j.After == 0)
            .OrderByDescending(j => j.Severity).ThenByDescending(j => j.Blocking).ThenBy(j => j.Due).FirstOrDefault();

        void Send(Crew c, Job first, double now)
        {
            var j = NextFor(c.Service) ?? first;
            // of the idle crews of the service, the one nearest the job goes
            foreach (var o in Crews)
                if (o.Service == c.Service && o.Stage == Idle && o.Job < 0 && (o.At() - j.At()).sqrMagnitude < (c.At() - j.At()).sqrMagnitude) c = o;
            c.Job = j.Id;
            c.Stage = Out;
            c.Since = now;
            (c.FromX, c.FromY) = (c.X, c.Y);
            c.Due = now + Travel(c.At(), j.At());
            j.Crew = Crews.IndexOf(c);
            j.Stage = Dispatched;
        }

        public void Start(Crew c, Job j, double now)
        {
            c.Stage = Working;
            c.Since = now;
            c.Due = now + WorkTime(j);
            c.Put(j.At());
            j.Stage = Responding;
            j.Started = now;
        }

        void Home(Crew c, double now)
        {
            (c.FromX, c.FromY) = (c.X, c.Y);
            c.Job = -1;
            c.Stage = Back;
            c.Since = now;
            c.Due = now + Travel(c.At(), c.Home());
        }

        /// <summary>A crew turned back with nothing to do (the fire burnt itself out, the car drove off).</summary>
        public void Recall(Crew c, double now) => Home(c, now);

        /// <summary>A new night: the dawn shift has cleared what the night left that is past saving, and the crews are home.</summary>
        public List<Job> Overnight(double now)
        {
            var closed = new List<Job>();
            foreach (var j in Jobs.ToList())
                if (now - j.Found > 360 && j.Service is not (Mechanic or Recover)) { closed.Add(j); Close(j, now, "cleared by the day shift"); }
            foreach (var c in Crews) if (c.Job < 0 && c.Stage == Back && now >= c.Due && !c.Here) { c.Stage = Idle; c.Put(c.Home()); }
            Tonight = 0;
            return closed;
        }

        /// <summary>For the journal: what the city is working on, nearest first.</summary>
        public IEnumerable<Job> Near(Vector2 p, int most) => Jobs.OrderBy(j => (j.At() - p).sqrMagnitude).Take(most);
    }
}
