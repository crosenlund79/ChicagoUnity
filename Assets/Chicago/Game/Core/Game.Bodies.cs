using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U012: what becomes of the dead. A body stays where it fell until somebody moves it. Those who see a killing scatter and
    /// fetch the police; a body found later is reported too; a copper comes to look at it, and after him the coroner's men,
    /// who carry it off before Danny's eyes if he is there. Danny can search a body (once), drag it, put it in a car's trunk and
    /// take it out again, roll it into the river, stuff it into an ash can or bury it in the cemetery; whoever sees him at it
    /// tells the police. Hidden bodies are sometimes found in the days after.
    /// </summary>
    public partial class Game
    {
        /// <summary>One thing to do with a body, offered by E.</summary>
        internal sealed class BodyAct
        {
            public string Kind;
            public Bodies.Body Body;
            public Car Car;
            public override bool Equals(object o) => o is BodyAct a && a.Kind == Kind && a.Body == Body && a.Car == Car;
            public override int GetHashCode() => (Kind?.GetHashCode() ?? 0) ^ (Body?.Id ?? 0) ^ (Car?.GetHashCode() ?? 0);
        }

        sealed class BodyWork { public BodyAct Act; public float T, Takes; }

        sealed class Coroner
        {
            public Bodies.Body Body;
            public Person A, B;
            public Vector2 From;
            public float T;
            public int Stage;   // 0 coming, 1 at the body, 2 going with it
        }

        Bodies bodies;
        Bodies.Body dragging;
        BodyWork bodyWork;
        readonly List<Coroner> coroners = new();
        readonly Dictionary<Bodies.Body, (Officer who, float due)> lookers = new();
        readonly Dictionary<Bodies.Body, float> reportDue = new();
        readonly System.Random bodyRng = new(1932012);
        float bodiesLooked, dragSeenAt = -99f;
        int coronerSeed;

        public Bodies Dead => bodies;
        // U012, for the smoke checks: what Danny's E does to a body, the targets he has, the work under way
        internal bool DevBody(string kind, Bodies.Body b, Car car = null) => UseBody(new BodyAct { Kind = kind, Body = b, Car = car });
        internal bool BodyWorkGoing => BodyBusy;
        internal void DevSearched(Bodies.Body b) => Searched(b);
        internal void DevOvernight(List<string> news) => BodiesOvernight(news);
        internal Hud HudForChecks => hud;
        public Bodies.Body Dragging => dragging;
        bool BodyBusy => bodyWork != null;

        void WireBodies()
        {
            bodies = new Bodies(transform);
            Person.Died += Died;
            Shouts["body"] = new[] { "Oh my God, he's dead!", "Somebody call the police!", "There's a dead man lying here!", "Don't look, don't look at it." };
            Shouts["drag"] = new[] { "What's he got there? Is that a man?", "Police! He's dragging a body!", "Lord have mercy, look at that." };
        }

        void UnwireBodies() => Person.Died -= Died;

        void BeginBodies(SaveGame from)
        {
            LetGo(false);
            bodyWork = null;
            foreach (var c in coroners) { c.A.Destroy(); c.B.Destroy(); }
            coroners.Clear();
            lookers.Clear();
            reportDue.Clear();
            bodies.Restore(from?.Bodies);
            foreach (var b in bodies.All)
                if (b.Where == Bodies.Trunk)
                {
                    if (b.CarIndex >= 0 && b.CarIndex < Parked.Count) b.Car = Parked[b.CarIndex];
                    else b.Where = Bodies.Open;
                }
            foreach (var b in bodies.All) if (b.Lying && b.Found && b.CollectIn < 0) Send(b, 20f);
        }

        void SaveBodies(SaveGame s)
        {
            s.Bodies = new List<Bodies.Body>();
            foreach (var b in bodies.All)
            {
                if (b.Where is Bodies.Collected) continue;
                if (b.Where == Bodies.Trunk)
                {
                    b.CarIndex = b.Car != null ? Parked.IndexOf(b.Car) : -1;
                    if (b.CarIndex < 0)
                    {
                        // a car of the street's is not kept: the body is where that car stands, in the open
                        var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<Bodies.Body>(Newtonsoft.Json.JsonConvert.SerializeObject(b));
                        copy.Where = Bodies.Open;
                        copy.Found = true;
                        s.Bodies.Add(copy);
                        continue;
                    }
                }
                s.Bodies.Add(b);
            }
        }

        // ------------------------------------------------------------------ a death

        void Died(Person p)
        {
            if (bodies == null || p == Player.Danny) return;
            bool officer = p.Id.StartsWith("police") || p.Look is "characters/police" or "characters/police_armed" || Police.Everyone().Any(o => o.Body == p);
            bool byDanny = Police.DannyFiredRecently || Player.Car != null && Player.Car.Speed > 30f && (Player.Car.Pos - p.Pos).magnitude < 140f;
            var room = Rooms.At(p.Pos);
            string name = officer ? "a policeman" : Incidents.NameOf(p) is { } n && n != "a passer-by" ? n : p.Look is "characters/lady" or "characters/patron_woman" or "characters/singer" ? "a woman" : "a man";
            var b = bodies.Add(p, name, officer, byDanny, room != null, Rackets?.Night ?? 0);
            if (Mode == Modes.Title) return;
            if (room != null)
            {
                // indoors there is always somebody to scream and run for help
                b.Found = true;
                Send(b, 25f);
                return;
            }
            // those who saw it scatter, and one of them runs for the police
            int saw = Witnesses(b.Pos, 330f, true);
            if (saw > 0)
            {
                b.Found = true;
                Onlookers(b.Pos, "body");
                Send(b, 8f + (float)bodyRng.NextDouble() * 10f);
            }
        }

        /// <summary>People in the street who can see this spot; frightened, they run from it.</summary>
        int Witnesses(Vector2 at, float reach, bool scare)
        {
            int n = 0;
            foreach (var w in Life.Everyone())
            {
                var p = w.Body;
                if (!p.Active || p.Down || p.Corpsed || (p.Pos - at).sqrMagnitude > reach * reach || !Police.Sight(p.Pos, at)) continue;
                n++;
                p.Glance(at, 4f);
                if (scare) w.Brain?.Scare(p.Pos, at, reach, 3f, 5f);
            }
            return n;
        }

        /// <summary>Somebody has gone for the police: a copper will come to look, then the coroner's men.</summary>
        void Send(Bodies.Body b, float delay)
        {
            if (b.Reported) return;
            b.Reported = true;
            reportDue[b] = Time.time + delay;
            Police.Report(b.Pos, Police.DistrictAt(b.Pos), delay, b.Officer ? "an officer shot" : "a body", b.ByDanny ? .4f : .1f);
        }

        // ------------------------------------------------------------------ every step

        void TickBodies(float dt, bool playing)
        {
            if (bodies == null) return;
            Dragged(dt);
            Trunks();
            if (playing) BodyWorking(dt);
            Coroners(dt);
            if (!playing) return;
            foreach (var (b, due) in reportDue.ToList())
            {
                if (Time.time < due) continue;
                reportDue.Remove(b);
                if (!b.Lying) continue;
                var o = b.Indoors ? null : Police.Investigate(b.Torso);
                if (o != null) lookers[b] = (o, Time.time + 90f);
                else b.CollectIn = 90f + (float)bodyRng.NextDouble() * 60f;   // the precinct sends the wagon all the same
            }
            foreach (var (b, (o, until)) in lookers.ToList())
            {
                if (!b.Lying) { lookers.Remove(b); continue; }
                if (o.Down || Time.time > until) { lookers.Remove(b); if (!b.Investigated) { b.Investigated = true; b.CollectIn = 60f; } continue; }
                if ((o.Body.Pos - b.Torso).magnitude < 46f)
                {
                    lookers.Remove(b);
                    Arrived(b, o);
                }
                else o.Brain.Reported(b.Torso);
            }
            foreach (var b in bodies.All)
            {
                if (!b.Lying || b.CollectIn < 0) continue;
                b.CollectIn -= dt;
                if (b.CollectIn <= 0) { b.CollectIn = -1f; Collect(b); }
            }
            if (Time.time - bodiesLooked < .5f) return;
            bodiesLooked = Time.time;
            foreach (var b in bodies.All)
            {
                if (!b.Lying || b.Found || b.Indoors) continue;
                Officer saw = null;
                foreach (var o in Police.Everyone())
                    if (!o.Down && o.Body.Active && (o.Body.Pos - b.Torso).magnitude < 300f && Police.Sight(o.Body.Pos, b.Torso)) { saw = o; break; }
                if (saw != null) { b.Found = b.Reported = true; Arrived(b, saw); continue; }
                if (Witnesses(b.Torso, 150f, true) == 0) continue;
                b.Found = true;
                Onlookers(b.Torso, "body");
                Send(b, 10f + (float)bodyRng.NextDouble() * 15f);
            }
        }

        /// <summary>A copper stands over the body: he looks it over and sends for the coroner.</summary>
        void Arrived(Bodies.Body b, Officer o)
        {
            b.Investigated = true;
            b.CollectIn = 45f + (float)bodyRng.NextDouble() * 30f;
            o.Body.Glance(b.Torso, 6f);
            o.Body.Act("work", 4f);
            if (b.ByDanny && Police.Sees(o, Player.Pos) && (Player.Pos - b.Pos).magnitude < 260f) o.Brain.Suspect(Player.Pos);
            if ((Player.Pos - b.Pos).magnitude < 900f) hud.Notice(b.Officer ? "Policemen stand over their dead colleague." : "A policeman is looking the body over. The coroner's wagon is on its way.");
        }

        /// <summary>The coroner's men: on foot from round the corner if Danny can see the body, else it is simply gone when he comes back.</summary>
        void Collect(Bodies.Body b)
        {
            bool inView = Map.Grow(View.View, -20f).Contains(b.Pos) && !b.Indoors;
            if (b.Indoors && Rooms.At(b.Pos) == Rooms.Current && Rooms.Current != null) { b.CollectIn = 20f; return; }   // they wait for him to step out of the room
            if (!inView) { bodies.Remove(b); return; }
            Vector2 from = b.Pos;
            float best = -1;
            for (int k = 0; k < 12; k++)
            {
                Vector2 dir = MapMath.FromAngle(k * Mathf.PI / 6f), end = b.Pos + dir * 520f;
                if (!Police.Clear(b.Pos, end)) continue;
                float off = Map.Grow(View.View, 60f).Contains(end) ? 0 : 1;
                float score = off * 10 + (float)bodyRng.NextDouble();
                if (score > best) { best = score; from = end; }
            }
            if (best < 0) { bodies.Remove(b); return; }
            Person Man(int n)
            {
                int seed = 77000 + coronerSeed++;
                var m = new Person(worksParent, "coroner" + n, "characters/attendant", Appearances.Pick("characters/attendant", null, seed), seed) { OnPavement = false };
                m.Place(from + MapMath.Orthogonal((b.Pos - from).normalized) * (n == 0 ? -9f : 9f), MapMath.Angle(b.Pos - from));
                Life.Others.Add(m);
                return m;
            }
            coroners.Add(new Coroner { Body = b, A = Man(0), B = Man(1), From = from });
            b.CollectIn = -2f;   // in hand
        }

        void Coroners(float dt)
        {
            for (int i = coroners.Count - 1; i >= 0; i--)
            {
                var c = coroners[i];
                c.T += dt;
                var b = c.Body;
                Vector2 to = c.Stage == 0 ? b.Torso : c.From;
                Vector2 mid = (c.A.Pos + c.B.Pos) * .5f;
                if (c.Stage == 0 && (mid - to).magnitude < 20f) { c.Stage = 1; c.T = 0; c.A.Act("work", 3f); c.B.Act("work", 3f); }
                if (c.Stage == 1)
                {
                    c.A.Move = c.B.Move = Vector2.zero;
                    if (c.T > 3f)
                    {
                        c.Stage = 2;
                        b.Where = Bodies.Carried;
                        if ((Player.Pos - b.Pos).magnitude < 900f) hud.Notice("The coroner's men carry the body away.");
                    }
                }
                else
                {
                    foreach (var (m, side) in new[] { (c.A, -1f), (c.B, 1f) })
                    {
                        Vector2 goal = to + MapMath.Orthogonal((to - mid).normalized) * 9f * side;
                        Vector2 d = goal - m.Pos;
                        m.Move = d.magnitude > 4f ? d.normalized * (c.Stage == 2 ? .7f : 1f) : Vector2.zero;
                        m.AimPoint = m.Pos + (d.sqrMagnitude > 1 ? d.normalized : Vector2.right) * 40f;
                    }
                }
                c.A.Tick(dt);
                c.B.Tick(dt);
                if (c.Stage == 2)
                {
                    // the body between them, its length along the way they go
                    Vector2 way = (c.From - mid).sqrMagnitude > 1 ? (c.From - mid).normalized : Vector2.right;
                    b.Facing = MapMath.Angle(-way);
                    b.Pos = mid - way * 4f + way * Person.TorsoBack;
                }
                bool gone = c.Stage == 2 && (!Map.Grow(View.View, 60f).Contains(mid) || c.T > 40f) || c.T > 60f;
                if (!gone && !c.A.Down && !c.B.Down) continue;
                if (c.Stage == 2 || c.T > 60f) bodies.Remove(b);
                else { b.CollectIn = 30f; }
                foreach (var m in new[] { c.A, c.B }) { Life.Others.Remove(m); if (!m.Down) m.Destroy(); }
                coroners.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ in Danny's hands

        void Dragged(float dt)
        {
            if (dragging == null) return;
            var d = Player.Danny;
            if (!Player.OnFoot || d.Down || d.Knocked > 0 || Mode is Modes.Title or Modes.Opening) { LetGo(true); return; }
            if (d.Gun.IsDrawn) { LetGo(true); hud.Notice("You let go of the body to draw your gun."); return; }
            Vector2 back = dragging.Pos - d.Pos;
            if (back.magnitude > 160f) { LetGo(true); return; }   // through a door or a fall: the body stays behind
            back = back.sqrMagnitude > 1 ? back.normalized : -MapMath.FromAngle(d.Facing);
            // he walks backwards holding it under the arms: its head at his feet, its legs trailing
            dragging.Facing = MapMath.Angle(back);
            dragging.Pos = d.Pos + back * (Person.TorsoBack + 22f);
            d.Running = false;
            if (Time.time - dragSeenAt > 1.2f)
            {
                dragSeenAt = Time.time;
                if (Rooms.Current == null && Witnesses(d.Pos, 260f, true) > 0 && !dragging.Reported)
                {
                    Onlookers(d.Pos, "drag");
                    dragging.Found = true;
                    Police.Report(d.Pos, Police.DistrictAt(d.Pos), 6f, "a man with a body", .6f);
                    dragging.Reported = true;
                }
            }
        }

        void Hold(Bodies.Body b)
        {
            dragging = b;
            b.Where = Bodies.Dragged;
            b.Car = null;
            b.CollectIn = -1f;
            lookers.Remove(b);
            reportDue.Remove(b);
            Player.Danny.WalkSpeed = 58f;
            Player.Danny.RunSpeed = 58f;
            sounds.Play("fight/drag", -8f);
        }

        void LetGo(bool drop)
        {
            if (dragging == null) return;
            if (dragging.Where == Bodies.Dragged) dragging.Where = Bodies.Open;
            if (drop && dragging.Lying)
            {
                sounds.PlayAt(bodyAudio.Ground(dragging.Pos) == "wood" ? "fight/fall_indoors" : "fight/fall", dragging.Pos, -4f, 1f, 900f);
                if (dragging.Found) { dragging.Reported = false; Send(dragging, 30f); }
            }
            dragging = null;
            Player.Danny.WalkSpeed = 108f;
            Player.Danny.RunSpeed = 190f;
        }

        void Trunks()
        {
            foreach (var b in bodies.All)
            {
                if (b.Where != Bodies.Trunk) continue;
                if (b.Car == null || b.Car.Root == null || !b.Car.Active)
                {
                    // the car is gone (towed, cleared away): the body turns up where it was, and is found
                    b.Where = Bodies.Open;
                    b.Found = true;
                    b.Car = null;
                    Send(b, 5f);
                    continue;
                }
                b.Pos = b.Car.Pos;
            }
        }

        // ------------------------------------------------------------------ E

        void BodyTargets(Vector2 me)
        {
            if (bodies == null) return;
            BodyAct Act(string kind, Bodies.Body b = null, Car car = null) => new() { Kind = kind, Body = b, Car = car };
            if (dragging != null)
            {
                targets.Add(new Target { Kind = TargetKind.Body, What = Act("drop", dragging), At = dragging.Torso, InReach = true, Score = .6f, Prompt = "Let go of the body" });
                if (Rooms.Current != null) return;
                foreach (var c in BodyCars())
                {
                    Vector2 rear = Rear(c);
                    float dist = (rear - me).magnitude;
                    if (dist < 120f) Add(TargetKind.Body, Act("trunk", dragging, c), rear, dist, 34f, -.2f, c.Owner == "danny" ? "Put the body in your trunk" : "Put the body in the car's trunk");
                }
                foreach (var w in data.water)
                    if (Map.Grow(w, 34f).Contains(me)) { targets.Add(new Target { Kind = TargetKind.Body, What = Act("river", dragging), At = me, InReach = true, Score = -.1f, Prompt = "Roll the body into the river" }); break; }
                foreach (var p in data.props)
                {
                    if (p.kind is not ("props/trash_can" or "props/barrel")) continue;
                    float dist = (p.pos - me).magnitude;
                    if (dist < 120f) Add(TargetKind.Body, Act("bin", dragging), p.pos, dist, 30f, -.2f, p.kind == "props/barrel" ? "Push the body into the barrel" : "Stuff the body into the ash can");
                }
                if (Cemetery.Grounds.Contains(me)) targets.Add(new Target { Kind = TargetKind.Body, What = Act("grave", dragging), At = me, InReach = true, Score = -.15f, Prompt = "Bury the body here" });
                return;
            }
            var room = Rooms.Current;
            foreach (var b in bodies.All)
            {
                if (b.Where == Bodies.Trunk && room == null && b.Car != null)
                {
                    Vector2 rear = Rear(b.Car);
                    float dist = (rear - me).magnitude;
                    if (dist < 120f && b.Car.Speed < 5f && !b.Car.Driven) Add(TargetKind.Body, Act("untrunk", b, b.Car), rear, dist, 30f, .05f, "Take the body out of the trunk");
                    continue;
                }
                if (!b.Lying || coroners.Any(c => c.Body == b)) continue;
                if ((Rooms.At(b.Pos) != room)) continue;
                Vector2 at = b.Torso;
                float d = (at - me).magnitude;
                if (d > 150f) continue;
                if (room != null && Walled(room, me, at)) continue;
                if (!b.Searched) Add(TargetKind.Body, Act("search", b), at, d, 26f, 0, Rooms.Say("Search ", Whose(b)));
                Add(TargetKind.Body, Act("drag", b), at, d, 26f, .08f, "Drag the body");
            }
        }

        static string Whose(Bodies.Body b) => b.Officer ? "the dead policeman" : "the body";

        IEnumerable<Car> BodyCars()
        {
            foreach (var c in Parked) if (c.Active && !c.Driven && c.Speed < 5f) yield return c;
            foreach (var c in Life.Cars()) if (c.Active && !c.Driven && c.Speed < 5f && c.Type.id is not ("police" or "fire_engine" or "tow_truck")) yield return c;
        }

        static Vector2 Rear(Car c) => c.Pos - MapMath.FromAngle(c.Heading) * (c.Type.size.x * .5f + 10f);

        bool UseBody(BodyAct a)
        {
            var b = a.Body;
            switch (a.Kind)
            {
                case "drop": LetGo(true); return true;
                case "drag": Hold(b); hud.Notice("You take hold of the body under the arms."); return true;
                case "search": Player.Danny.AimPoint = b.Torso; bodyWork = new BodyWork { Act = a, Takes = 2.2f }; hud.Notice("You go through the pockets..."); return true;
                case "grave": bodyWork = new BodyWork { Act = a, Takes = 7f }; hud.Notice("You dig, quickly, in the soft earth of a fresh grave..."); return true;
                case "trunk":
                    LetGo(false);
                    b.Where = Bodies.Trunk;
                    b.Car = a.Car;
                    sounds.PlayAt("vehicles/door", Rear(a.Car), -6f, .85f, 600f);
                    hud.Notice("The body is in the trunk. It will stay there until you take it out.");
                    Seen(b, "a man loading a body into a car", .8f);
                    return true;
                case "untrunk":
                    b.Where = Bodies.Open;
                    b.Pos = Rear(a.Car);
                    Hold(b);
                    hud.Notice("You haul the body out of the trunk.");
                    Seen(b, "a man with a body", .6f);
                    return true;
                case "river":
                    LetGo(false);
                    b.Where = Bodies.River;
                    sounds.PlayAt("fight/splash", Player.Pos, -2f, 1f, 1100f);
                    hud.Notice("The river takes the body. It may come up again, some day.");
                    Seen(b, "a man throwing a body in the river", .8f);
                    return true;
                case "bin":
                    LetGo(false);
                    b.Where = Bodies.Bin;
                    sounds.PlayAt("places/crate_down", Player.Pos, -6f, 1f, 700f);
                    hud.Notice("Out of sight. The ash men come round in the mornings.");
                    Seen(b, "a man hiding a body", .8f);
                    return true;
            }
            return false;
        }

        /// <summary>Somebody saw what he did with it: they run for the police.</summary>
        void Seen(Bodies.Body b, string what, float heat)
        {
            if (Witnesses(Player.Pos, 260f, true) == 0) return;
            Onlookers(Player.Pos, "drag");
            Police.Report(Player.Pos, Police.DistrictAt(Player.Pos), 6f, what, heat);
            if (b.Where is Bodies.Bin or Bodies.Trunk) b.Found = true;   // they will know where to look
        }

        void BodyWorking(float dt)
        {
            if (bodyWork == null) return;
            var w = bodyWork;
            var b = w.Act.Body;
            Player.Danny.Move = Vector2.zero;
            w.T += dt;
            if (w.T < w.Takes) return;
            bodyWork = null;
            if (w.Act.Kind == "search") Searched(b);
            else if (w.Act.Kind == "grave")
            {
                LetGo(false);
                b.Where = Bodies.Grave;
                hud.Notice("One more grave in the cemetery. Nobody will look in it.");
                Seen(b, "a man burying a body", 1f);
            }
        }

        /// <summary>What was in the pockets goes into Danny's: money, ammunition into his spare clip, the rest among his goods.</summary>
        void Searched(Bodies.Body b)
        {
            var took = new List<string>();
            if (b.Cash > 0) { Rackets.Money += b.Cash; took.Add(Rackets.Dollars(b.Cash)); b.Cash = 0; }
            bool full = false;
            foreach (var l in b.Loot.ToList())
            {
                if (l.Kind == "ammo")
                {
                    Player.Pistol.Spare += 6;
                    took.Add(l.Name);
                    b.Loot.Remove(l);
                    continue;
                }
                var item = Rackets.Goods.Add(l.Name, l.Kind, l.Value, "body:" + b.Id, b.Name, Rackets.Night);
                if (item == null) { full = true; continue; }
                item.Hot = b.Found;
                took.Add(l.Name);
                b.Loot.Remove(l);
            }
            b.Searched = !full;
            string said = took.Count == 0 ? "Nothing worth taking." : "You take " + string.Join(", ", took) + ".";
            if (full) said += " Your pockets are full: the rest stays on him.";
            hud.Notice(said);
            sounds.Play("crime/drawer", -12f);
            if (Rooms.Current == null && Witnesses(Player.Pos, 220f, true) > 0) { Onlookers(Player.Pos, "drag"); Police.Report(Player.Pos, Police.DistrictAt(Player.Pos), 8f, "robbing the dead", .5f); b.Found = true; }
        }

        // ------------------------------------------------------------------ nights

        /// <summary>A night passes: whatever lies in the open has been taken to the morgue; hidden ones are sometimes found.</summary>
        void BodiesOvernight(List<string> news)
        {
            if (bodies == null) return;
            LetGo(false);
            foreach (var b in bodies.All.ToList())
            {
                if (b.Lying) { bodies.Remove(b); continue; }
                double chance = b.Where switch { Bodies.Bin => .3, Bodies.River => .12, Bodies.Trunk => 0, _ => 0 };
                if (bodyRng.NextDouble() >= chance) continue;
                news.Add(b.Where == Bodies.Bin ? "The ash men found a body in a can. The police are asking questions." : "A body was pulled out of the river this morning.");
                if (b.ByDanny) Rackets.Underworld.AddHeat(.6f);
                bodies.Remove(b);
            }
        }

        void DrawBodies()
        {
            if (bodies == null) return;
            var room = Rooms.Current;
            foreach (var b in bodies.All)
            {
                bool shown = b.Indoors ? room != null && Rooms.At(b.Pos) == room : Rooms.Level == 0;
                bodies.Draw(b, shown && Mode != Modes.Title, View, light);
            }
        }
    }
}
