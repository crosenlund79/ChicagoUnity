using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U005: one list of what Danny can do where he stands - people, doors, stairs, counters, things, cars - in place of the
    /// fixed order the port began with. What is near gets a faint ring, what he could use now a brighter one, and the one E
    /// would use the brightest, with its words below. The nearest sensible one is taken; Q goes to the next when several are
    /// in reach; with the gun away a click on one uses that one. Nothing works through a wall.
    /// </summary>
    public partial class Game
    {
        public enum TargetKind { Spot, Contact, Scene, Stand, Mission, Lefty, Officer, Furniture, Door, Car, Tenant, Knock, Link, Hatch, Train, Crime, Phone, Guest, Mechanic, Body, Living }

        public struct Target
        {
            public TargetKind Kind;
            public object What;
            public Vector2 At;
            public string Prompt;
            public float Score;
            public bool InReach;
            public Rooms.Door Door;
        }

        const float Around = 120f, ClickNear = 36f;
        readonly List<Target> targets = new();
        readonly List<(Vector2 at, bool inReach)> rings = new();
        object wanted, usual;
        int gathered;

        /// <summary>Everything near him, the ones in reach first by how sensible they are (for the smoke checks).</summary>
        public IReadOnlyList<Target> Targets { get { Gather(); return targets; } }
        public Target? Active { get { Gather(); return Best(); } }

        bool MayAct => Mode == Modes.Playing && !Talk.Going && Player.OnFoot && !Player.Danny.Down && !GamingBusy;

        void Add(TargetKind kind, object what, Vector2 at, float distance, float reach, float lag, string prompt)
        {
            bool inReach = distance <= reach;
            if (!inReach && distance > reach + Around || prompt == "") return;
            targets.Add(new Target { Kind = kind, What = what, At = at, InReach = inReach, Score = distance / reach + lag, Prompt = prompt });
        }

        void Gather()
        {
            gathered = Time.frameCount;
            targets.Clear();
            if (!MayAct) return;
            if (sitting) { FromHisSeat(Player.Danny.Pos); Rank(Player.Danny.Pos); return; }   // U010.5
            Vector2 me = Player.Danny.Pos;
            var room = Rooms.Current;
            if (dragging != null) { BodyTargets(me); Rank(me); return; }   // U012: a body in his hands, nothing else
            if (Subway.Riding != null) { Trains(me); Rank(me); return; }   // U007: aboard, only the doors
            if (room != null)
            {
                foreach (var s in room.Data.spots)
                {
                    if ((s.pos - me).sqrMagnitude > 200f * 200f || s.id.StartsWith("crates/") || s.id == "cage/lock") continue;   // U009: those are HarborTargets' business
                    bool person = room.People.TryGetValue(s.id, out var p);
                    if (person && (p.Down || !p.Active)) continue;
                    if (Walled(room, me, s.pos)) continue;
                    bool light = s.id.StartsWith("lights/");
                    Add(TargetKind.Spot, s, person ? p.Pos : s.pos, (s.pos - me).magnitude, s.radius, light ? .45f : 0, light && room.Dark ? "Switch the lights on" : s.prompt);
                }
                foreach (var t in Households.All)
                    if (t.Building == room.Data.building && t.Level == room.Data.level && t.Shown > .6f && !t.Body.Down && !Walled(room, me, t.Body.Pos))
                        Add(TargetKind.Tenant, t, t.Body.Pos, (t.Body.Pos - me).magnitude, 42f, .02f, t.Data.prompt);
                foreach (var q in room.Data.quiet)
                {
                    Vector2 at = q.pos - q.side * 14f;
                    if (q.id != "" && !Walled(room, me, at)) Add(TargetKind.Knock, q, at, (at - me).magnitude, 22f, .25f, Rooms.Say(q.name.Length > 3 ? "Try the door: " : "Knock at ", q.name));
                }
                foreach (var l in room.Data.links)
                {
                    Vector2 at = l.pos - l.side * 20f;
                    Add(TargetKind.Link, l, at, (at - me).magnitude, 30f, .1f, l.prompt);
                }
                Furnishings(room, me);
                LootTargets(room, me);   // U008
                RoomPhones(room, me);   // U010.5
                HarborTargets(room, me);   // U009
                BodyTargets(me);   // U012
                LivingTargets(room, me);   // U015
                if (room.Network) Trains(me);
                foreach (var d in room.Data.doors)
                {
                    Vector2 at = room.InsideOf(d, 10f);
                    if ((at - me).magnitude is > 24f and < 24f + Around && !Walled(room, me, at)) targets.Add(new Target { Kind = TargetKind.Door, What = d, At = at, Prompt = "", Score = 9f });
                }
            }
            else
            {
                foreach (var c in contacts.People)
                    if (c.Active && !c.Down) Add(TargetKind.Contact, c, c.Pos, (c.Pos - me).magnitude, 44f, 0, c.Id == "dutch" ? "Talk to Dutch" : "Talk to Mr. Feeney");
                if (SceneTalker() is { } talker) Add(TargetKind.Scene, talker, talker.Pos, (talker.Pos - me).magnitude, 46f, 0, scene.Scene.Prompt);
                foreach (var s in stands) Add(TargetKind.Stand, s, s.Pos, (s.Pos - me).magnitude, 52f, .1f, Rackets.PaperNight == Rackets.Night ? "Read the Ledger again" : "Look at the evening paper");
                string mission = "";
                Vector2? ring = null;
                MissionPrompt(ref mission, ref ring);
                if (mission != "") targets.Add(new Target { Kind = TargetKind.Mission, What = "mission", At = ring ?? me, InReach = true, Score = -.5f, Prompt = mission });
                if (!Lefty.Down && !Lefty.Hostile && Lefty.Body.Active) Add(TargetKind.Lefty, Lefty, Lefty.Body.Pos, (Lefty.Body.Pos - me).magnitude, 46f, 0, "Talk to Lefty Moran");
                Hatches(me);
                Graveside(me);   // U008
                PhoneTargets(me);   // U010.5
                MechanicTargets(me);
                HarborTargets(null, me);   // U009
                BodyTargets(me);   // U012
                LivingTargets(null, me);   // U015
                foreach (var o in Police.Officers)
                    if (!o.Down && !o.Brain.Hunting && o.Body.Active) Add(TargetKind.Officer, o, o.Body.Pos, (o.Body.Pos - me).magnitude, 46f, 0, Rooms.Say("Talk to ", o.Name));
            }
            if (Rooms.DoorAt(me) is { } door)
            {
                Vector2 at = door.Data == null ? me + MapMath.FromAngle(Player.Danny.Facing) * 12f : door.Room == null ? me : door.Outside ? door.Room.Outside(door.Data, 8f) : door.Room.InsideOf(door.Data, 10f);
                targets.Add(new Target { Kind = TargetKind.Door, What = (object)door.Data ?? "door", At = at, InReach = true, Score = .2f + (at - me).magnitude / 24f, Prompt = door.Prompt, Door = door });
                ForceTarget(door, me);   // U008
            }
            if (room == null)
                foreach (var c in Player.Cars)
                {
                    if ((c.Pos - me).sqrMagnitude > 160f * 160f || !Player.CanEnter(c, out float d)) continue;
                    string words = c.Owner == "danny" ? "Get in your car" : Rooms.Say("Take the ", c.Type.id is "coupe" or "sedan" ? c.Type.id : c.Type.id == "police" ? "police car" : "car");
                    targets.Add(new Target { Kind = TargetKind.Car, What = c, At = me + (c.Pos - me).normalized * (d + 9f), InReach = true, Score = .35f + d / 26f, Prompt = words });
                }
            Rank(me);
        }

        /// <summary>
        /// U010.5: what it is comes before how near it is, within reason. A story matter first, then people, then what is
        /// particular to the place, cars and doors, ordinary things, and a seat or a light switch last: standing before a
        /// barkeeper with stools all round, E speaks to him. Distance still counts, and so does the way Danny faces, so a man
        /// by his own car door gets in though somebody stands a few steps off.
        /// </summary>
        float Weigh(in Target t, Vector2 me)
        {
            float tier = t.Kind switch
            {
                TargetKind.Mission => -.5f,
                TargetKind.Train => 0,
                TargetKind.Contact or TargetKind.Scene or TargetKind.Lefty or TargetKind.Officer or TargetKind.Tenant or TargetKind.Mechanic => 0,
                TargetKind.Spot => t.What is SpotData s && Rooms.Current is { } r && r.People.ContainsKey(s.id) ? 0 : ((SpotData)t.What).id.StartsWith("lights/") ? Rooms.Current is { Dark: false } ? .9f : .5f : .2f,
                TargetKind.Crime => t.Prompt.StartsWith("Talk") ? 0 : .15f,
                TargetKind.Stand or TargetKind.Hatch or TargetKind.Link or TargetKind.Phone => .2f,
                TargetKind.Door or TargetKind.Car or TargetKind.Knock => .2f,
                TargetKind.Guest => .6f,
                // a counter is always at his elbow, so it waits for anybody in reach; from his seat a drink is what he sat down for
                TargetKind.Furniture => Equals(t.What, waiter) ? .35f : t.What is FurnitureData f && SitOn.Contains(KindOf(f)) ? 1.2f : .95f,
                _ => .2f
            };
            Vector2 to = t.At - me;
            float faced = to.sqrMagnitude < 16f ? .5f : Mathf.Max(0, Vector2.Dot(to.normalized, MapMath.FromAngle(Player.Danny.Facing)));
            return t.Score + tier - .2f * faced;
        }

        void Rank(Vector2 me)
        {
            for (int i = 0; i < targets.Count; i++) { var t = targets[i]; t.Score = Weigh(t, me); targets[i] = t; }
            targets.Sort((a, b) => a.InReach != b.InReach ? (a.InReach ? -1 : 1) : a.Score.CompareTo(b.Score));
        }

        /// <summary>A partition stands between two places of a room, and no open door in it on the way.</summary>
        static bool Walled(Room room, Vector2 a, Vector2 b)
        {
            if (room.Data.partitions == null) return false;
            foreach (var p in room.Data.partitions)
            {
                bool flat = Mathf.Abs(p.a.y - p.b.y) < Mathf.Abs(p.a.x - p.b.x);
                float wall = flat ? p.a.y : p.a.x, from = flat ? a.y : a.x, to = flat ? b.y : b.x;
                if ((from - wall) * (to - wall) >= 0) continue;
                float t = (wall - from) / (to - from), along = flat ? Mathf.Lerp(a.x, b.x, t) : Mathf.Lerp(a.y, b.y, t);
                float lo = flat ? Mathf.Min(p.a.x, p.b.x) : Mathf.Min(p.a.y, p.b.y), hi = flat ? Mathf.Max(p.a.x, p.b.x) : Mathf.Max(p.a.y, p.b.y);
                if (along < lo || along > hi) continue;
                if (p.door_at is { } gap && Mathf.Abs(along - gap) < p.door_width * .5f) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The one E would use: what Q (or the wheel) went to, as long as it stays in reach, or else the most sensible. U010.5:
        /// that one stays until another is clearly more so, so it does not go back and forth between two as he takes a step.
        /// </summary>
        Target? Best()
        {
            if (targets.Count == 0 || !targets[0].InReach) { wanted = usual = null; return null; }
            if (wanted != null)
            {
                foreach (var t in targets) if (t.InReach && Equals(t.What, wanted)) return t;
                wanted = null;
            }
            if (usual != null && !Equals(usual, targets[0].What))
                foreach (var t in targets) if (t.InReach && Equals(t.What, usual) && t.Score < targets[0].Score + .12f) return t;
            usual = targets[0].What;
            return targets[0];
        }

        /// <summary>How many are in reach, and which of them this is.</summary>
        int InReach(Target t, out int at)
        {
            int n = 0;
            at = 0;
            foreach (var x in targets) { if (!x.InReach) break; if (Equals(x.What, t.What)) at = n; n++; }
            return n;
        }

        Target? After(Target t, int step = 1)
        {
            int n = InReach(t, out int at);
            return n < 2 ? null : targets[((at + step) % n + n) % n];
        }

        /// <summary>Q: the next of those in reach. U010.5: and the wheel, with its key held, either way.</summary>
        void NextTarget(int step = 1)
        {
            Gather();
            if (Best() is { } now && After(now, step) is { } next) { wanted = next.What; sounds.Tap("ui/move", -10f); }
        }

        /// <summary>E. Cars are the Player's own business (false).</summary>
        bool Interact()
        {
            Gather();
            if (Best() is not { } t) return false;
            if (t.Kind != TargetKind.Car) return Do(t);
            if (!Player.CanEnter((Car)t.What, out _)) return false;
            wanted = usual = null;
            Player.Enter((Car)t.What);   // U010.5: the one that is ringed, when two stand side by side
            return true;
        }

        /// <summary>A click with empty hands, on something in reach.</summary>
        bool ClickAt(Vector2 at)
        {
            Gather();
            if (Pointed(at) is not { } t) return false;
            if (t.Kind != TargetKind.Car) return Do(t);
            Player.Enter((Car)t.What);
            return true;
        }

        Target? Pointed(Vector2 at)
        {
            Target? best = null;
            float bestD = ClickNear;
            foreach (var t in targets)
            {
                if (!t.InReach) break;
                float d = t.Kind == TargetKind.Car ? Mathf.Max(((Car)t.What).DistanceTo(at), 6f) : Mathf.Min((t.At - at).magnitude, (t.At + new Vector2(0, -16f) - at).magnitude);
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }

        bool Do(Target t)
        {
            wanted = usual = null;
            if (t.Kind is TargetKind.Tenant or TargetKind.Contact or TargetKind.Scene or TargetKind.Lefty or TargetKind.Officer or TargetKind.Stand or TargetKind.Spot && (t.At - Player.Danny.Pos).sqrMagnitude > 16f) Player.Danny.AimPoint = t.At;
            switch (t.Kind)
            {
                case TargetKind.Spot: Use((SpotData)t.What, Rooms.Current); return true;
                case TargetKind.Contact: Talk.With(((Person)t.What).Id, null); return true;
                case TargetKind.Scene: ((Person)t.What).AimPoint = Player.Pos; Talk.With("scene:" + scene.Scene.Id, null); return true;
                case TargetKind.Stand: Talk.With("newsstand", null); return true;
                case TargetKind.Mission: bool used = false; MissionInteract(ref used); return used;
                case TargetKind.Lefty: Talk.With("lefty", null); return true;
                case TargetKind.Officer: Talk.With("beat:" + ((Officer)t.What).District, null); return true;
                case TargetKind.Tenant: Talk.With(((Households.Tenant)t.What).Data.id, null); return true;
                case TargetKind.Knock: Knock((QuietData)t.What); return true;
                case TargetKind.Link: Try((LinkData)t.What); return true;
                case TargetKind.Hatch: Down((Below.Hatch)t.What); return true;
                case TargetKind.Train: return UseTrain((Subway.Train)t.What);
                case TargetKind.Furniture: return UseFurniture((FurnitureData)t.What);
                case TargetKind.Door: return Through(t.Door);
                case TargetKind.Crime: return Crime((CrimeAct)t.What);
                case TargetKind.Phone: return UsePhone(t.What);
                case TargetKind.Guest: return Chat((Person)t.What);
                case TargetKind.Mechanic: return UseMechanic();
                case TargetKind.Body: return UseBody((BodyAct)t.What);
                case TargetKind.Living: return Live((LivingAct)t.What);
            }
            return false;
        }

        bool Through(Rooms.Door d)
        {
            if (d.Room == null) { hud.Notice(d.Closed); sounds.Play("places/door_locked", -6f); return true; }
            Vector2 to = d.Outside ? d.Room.InsideOf(d.Data, 16f) : d.Room.Outside(d.Data, 18f);
            Player.Danny.Place(to, MapMath.Angle(d.Outside ? -d.Data.side : d.Data.side));
            sounds.Play(d.Room.Data.level < 0 || d.Room.Data.sound is "warehouse" or "press" or "vault" ? "places/door_heavy" : "places/door", -5f);
            if (d.Outside && d.Room.Data.id is "barber_shop" or "grocery" or "hardware") sounds.Play("places/shop_bell", -6f);
            return true;
        }

        // ------------------------------------------------------------------ what is shown

        string promptShown = "", promptOne = "", promptTwo = "", promptKeys = "";
        int promptCount;

        /// <summary>The words for E (and Q), put together only when they change; the rings; the door he stands at.</summary>
        string Prompt(out Vector2? ring, out Room atDoor)
        {
            ring = null;
            atDoor = null;
            if (!MayAct) { targets.Clear(); rings.Clear(); return ""; }
            if (Time.frameCount - gathered >= 4 || gathered > Time.frameCount) Gather();
            return Words(out ring, out atDoor);
        }

        string Words(out Vector2? ring, out Room atDoor)
        {
            ring = null;
            atDoor = null;
            rings.Clear();
            var best = Best();
            foreach (var t in targets)
            {
                if (best is { } b && Equals(b.What, t.What)) continue;
                // chairs and switches would dot the floor: they show only when he is by them
                bool small = t.Kind is TargetKind.Furniture or TargetKind.Knock || t.Kind == TargetKind.Spot && ((SpotData)t.What).id.StartsWith("lights/");
                if (t.InReach || !small) rings.Add((t.At, t.InReach));
            }
            if (best is not { } now) return sitting ? "Move   Get up" : "";
            ring = now.At;
            if (now.Kind == TargetKind.Door && now.Door.Outside) atDoor = now.Door.Room;
            string one = now.Prompt, two = After(now)?.Prompt ?? "";
            string keys = Bindings.Name(Act.Interact) + "|" + Bindings.Name(Act.Next) + "|" + Bindings.Name(Act.Pick);
            int n = InReach(now, out int nth), count = n * 100 + nth + (sitting ? 10000 : 0);
            if (count != promptCount || one != promptOne || two != promptTwo || keys != promptKeys)
            {
                promptOne = one;
                promptTwo = two;
                promptKeys = keys;
                promptCount = count;
                string e = Bindings.Name(Act.Interact), q = Bindings.Name(Act.Next);
                promptShown = two == "" ? e + "   " + one : $"{e}   {one}\n<size=15><color=#b9a884>{q}   or: {two}{(n > 2 ? $"      {nth + 1} of {n}   ({Bindings.Name(Act.Pick)} + wheel)" : "")}</color></size>";
                if (sitting) promptShown += "\n<size=15><color=#b9a884>Move   Get up</color></size>";
            }
            return promptShown;
        }
    }
}
