using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U003: one beat cop in the street (the original's PoliceOfficer): a body in uniform moved by an OfficerBrain. Every step
    /// he looks for Danny (in sight range, no building between), asks his brain what to do and walks or runs there, by the
    /// streets when a building is in the way. A torch at night, "!" over his cap when he has noticed, "?" while he searches,
    /// a whistle. Once he has seen Danny shoot somebody he draws his .38 and fires when he has a clear shot.
    /// </summary>
    public class Officer
    {
        public readonly Person Body;
        public OfficerBrain Brain;
        public readonly string District;
        public readonly Vector2[] Beat;
        /// <summary>A post he keeps at its hour (point duty, the Bohemia's door): where, facing what, and his word to passers-by.</summary>
        public Vector2? Post, PostFace;
        public string PostLine;
        /// <summary>He came in the squad car (not a beat man): when he gives up he goes back to it.</summary>
        public bool FromCar;
        public readonly SpriteRenderer Icon;
        public string IconKind = "";
        public float IconPop, Quiet, CloseFor;
        public bool Drawn;
        public string LastState;
        readonly List<Vector2> path = new();
        Vector2 pathFor;
        float replan, stuck, dodge, dodgeSide = 1f;
        Vector2 lastPos;
        /// <summary>U005: how far along he is in placing a face (seconds of a good look).</summary>
        public float Familiar;

        public Officer(Transform parent, string district, Vector2[] beat, int seed)
        {
            District = district;
            Beat = beat;
            Body = new Person(parent, "police:" + district, "characters/police", Appearances.Pick("characters/police", null, seed), seed) { Gun = new Gun(PoliceRules.Revolver()) };
            Brain = new OfficerBrain(beat, seed);
            Icon = Art.MakeSprite(Body.Root.transform.parent, "Badge", Art.Whole("ui/alert"), Vector2.one * 30f, Z.Order(Z.Mist, 4), false);
            Icon.enabled = false;
            if (beat.Length > 0) Body.Place(beat[0], Mathf.PI * .5f);
            Body.WalkSpeed = PoliceRules.PatrolSpeed;
        }

        public string Name => FromCar ? "The patrolman" : Corruption.BeatName(District);
        public bool Down => Body.Down;
        public bool Armed => Brain.Armed && !Body.Down;

        /// <summary>A new night (or a new man, if he was shot last night): on his beat, nothing on his mind.</summary>
        public void Reset()
        {
            Brain = new OfficerBrain(Beat, Body.Rng.Next());
            Body.Revive();
            Body.Active = true;
            Body.Gun.Holster();
            Drawn = false;
            Post = PostFace = null;
            Familiar = stuck = dodge = 0;
            if (Beat.Length > 0) Body.Place(Beat[0], Mathf.PI * .5f);
            path.Clear();
        }

        /// <summary>Walks or runs towards `goal`: straight when the way is clear, else from crossing to crossing.</summary>
        public void Walk(Vector2 goal, float speed, RoadGraph roads, float dt)
        {
            var p = Body;
            p.WalkSpeed = Mathf.Max(speed, 1f);
            p.Running = false;
            Vector2 to = goal - p.Pos;
            if (speed <= 0 || to.magnitude < 6f) { p.Move = Vector2.zero; return; }
            Vector2 aim = goal;
            if (!Police.Sight(p.Pos, goal) || to.magnitude > 60f && !Footpath.Open(p.Pos, goal))
            {
                replan -= dt;
                if (path.Count == 0 || replan <= 0 || (goal - pathFor).magnitude > 120f)
                {
                    replan = 1.2f;
                    pathFor = goal;
                    if (!Footpath.Find(p.Pos, goal, path))
                    {
                        int a = roads.Nearest(p.Pos), b = roads.Nearest(goal);
                        var nodes = a >= 0 && b >= 0 ? roads.Path(a, b) : null;
                        if (nodes != null) foreach (int n in nodes) path.Add(roads.Nodes[n]);
                    }
                }
                // the furthest point of the way that can be seen from here
                while (path.Count > 1 && Footpath.Open(p.Pos, path[1])) path.RemoveAt(0);
                if (path.Count > 0 && (path[0] - p.Pos).magnitude < 16f) path.RemoveAt(0);
                if (path.Count > 0) aim = path[0];
            }
            else path.Clear();
            p.Move = (aim - p.Pos).normalized;
            // U005: held up by a parked car, a hydrant, a tree: he goes round it, one side and then the other
            stuck = to.magnitude > 80f && (p.Pos - lastPos).magnitude < speed * dt * .35f ? stuck + dt : Mathf.Max(0, stuck - dt * 2f);
            lastPos = p.Pos;
            if (stuck > .35f) { stuck = 0; dodge = .9f; dodgeSide = -dodgeSide; }
            if (dodge > 0) { dodge -= dt; p.Move = MapMath.Rotate(p.Move, dodgeSide * 1.35f); }
        }
    }

    /// <summary>
    /// U003: the police of the whole city, one force (the original's PoliceForce with what the U002.5 incident record and
    /// the port add): each district's beat cop, the squad car the precinct sends, who sees and hears what, witnesses who go
    /// for a copper, reports and arrests, the precinct's heat. The police learn where Danny is only by seeing him, hearing a
    /// shot, or being told where something happened: never by magic. Officers far from Danny and on their rounds cost nothing.
    /// </summary>
    public class Police
    {
        public const float Lively = 2200f;
        /// <summary>A copper's moods tonight show in what he says when Danny passes (the original's MOODS).</summary>
        static readonly Dictionary<string, string[]> Moods = new()
        {
            ["keen"] = new[] { "Evening. Keep it moving.", "Quiet night. Let's keep it that way.", "I've got my eye on you, Mercer." },
            ["weary"] = new[] { "Long night, Mac.", "Twenty years on this beat. Twenty years.", "Go home, fella. I wish I could." },
            ["chatty"] = new[] { "Cold one, eh?", "Hear the Cubs dropped another?", "My wife's sister's coming to stay. Pray for me." },
            ["sour"] = new[] { "What are you looking at?", "Move along.", "Don't make me write you up." }
        };
        static readonly string[] MoodOrder = { "keen", "weary", "chatty", "sour" };
        static readonly string[] Blind = { "Didn't see a thing.", "Lovely night for it.", "Must've been looking the other way." };
        const float WordNear = 150f, WordEvery = 70f, ReportRadius = 760f, ShoutHeard = 1300f, VictimHeard = 700f;

        public readonly List<Officer> Officers = new();
        /// <summary>The car the precinct sent, its two men, and where it was sent.</summary>
        public Squad Car;
        public event Action<string> Notice;
        public event Action<Officer> Arrests;
        /// <summary>The words over a copper's head (the HUD's bubbles) and his voice if it was recorded.</summary>
        public Action<Person, string> Say;

        readonly Transform parent;
        readonly City city;
        readonly RoadGraph roads;
        readonly Gunfire gunfire;
        readonly Player player;
        readonly Sounds sounds;
        readonly StreetLife life;
        readonly VehicleData squadType;
        readonly System.Random rng = new(1932008);
        readonly List<(float due, Vector2 at, string district, float heat, string what)> reports = new();
        readonly List<Obstacle> ahead = new();
        public Func<Rackets> Rackets = () => null;
        public Func<bool> DannyIndoors = () => false;
        public Func<float> Daylight = () => 0;
        public Func<Rect> View = () => default;
        float dannyShot = -99f, blindSaid = -99f, squadWait;
        Vector2 dannyShotAt;
        int night;

        public Police(City city, Transform parent, RoadGraph roads, Gunfire gunfire, Player player, Sounds sounds, StreetLife life, Dictionary<string, VehicleData> vehicles)
        {
            this.city = city;
            this.parent = parent;
            this.roads = roads;
            this.gunfire = gunfire;
            this.player = player;
            this.sounds = sounds;
            this.life = life;
            squadType = vehicles["police"];
            int seed = 1932002;
            foreach (var d in city.Districts)
            {
                if (d.police_beat == null || d.police_beat.Length == 0) continue;
                var o = new Officer(parent, d.id, d.police_beat, seed++);
                Wire(o);
                Officers.Add(o);
            }
            gunfire.Fired += Heard;
            gunfire.Struck += Struck;
        }

        void Wire(Officer o)
        {
            o.Body.ShotAt += (who, at, dir) =>
            {
                // a round from Danny in him: a crime he saw; anybody else's: he goes for where it came from
                bool danny = (player.Pos - at).magnitude < 900f && Time.time - dannyShot < 1.5f;
                o.Brain.ShotAt(at - dir.normalized * 240f, danny);
                if (danny) Heat(1.5f);
            };
            o.Body.Fell += who =>
            {
                o.Icon.enabled = false;
                Notice?.Invoke(o.FromCar ? "A policeman is down." : $"{o.Name} is down.");
                if (Time.time - dannyShot < 3f) { Heat(3f); Report(o.Body.Pos, o.District, 0, "an officer shot"); OfficerKilled(o.Body.Pos); }
            };
        }

        public static bool Clear(Vector2 a, Vector2 b) => !Physics2D.Linecast(Map.ToUnity(a), Map.ToUnity(b), PhysicsLayers.WorldMask);

        static readonly RaycastHit2D[] between = new RaycastHit2D[16];
        /// <summary>U005: nothing a man could not see past or step round: a house, a wall, a counter hides him; a lamp post, a hydrant or a tree trunk does not.</summary>
        public static bool Sight(Vector2 a, Vector2 b)
        {
            int n = Physics2D.Linecast(Map.ToUnity(a), Map.ToUnity(b), Motion.Filter(PhysicsLayers.WorldMask), between);
            for (int i = 0; i < n; i++)
            {
                Vector3 size = between[i].collider.bounds.size;
                if (Mathf.Max(size.x, size.y) > 44f * Map.Unit) return false;
            }
            return true;
        }

        Rackets R => Rackets();
        public float Heat01 => R == null ? 0 : R.Underworld.Heat;
        void Heat(float amount) => R?.Underworld.AddHeat(amount);
        public string DistrictAt(Vector2 p) => city.At(p).id;

        IEnumerable<Officer> All()
        {
            foreach (var o in Officers) yield return o;
            if (Car != null) foreach (var o in Car.Men) yield return o;
        }

        // ------------------------------------------------------------------ a night

        public void Reset(int night)
        {
            this.night = night;
            foreach (var o in Officers) o.Reset();
            Car?.Remove(life);
            Car = null;
            reports.Clear();
            squadWait = 0;
            Manhunt = 0;
        }

        /// <summary>Danny is down or taken: every copper thinks the matter is closed.</summary>
        public void StandDown()
        {
            foreach (var o in All()) { o.Brain.StandDown(); o.Body.Gun.Holster(); o.Drawn = false; o.CloseFor = 0; }
            reports.Clear();
            if (Car != null) Car.Leave(roads);
        }

        // ------------------------------------------------------------------ what they see and hear

        /// <summary>He sees `p`: within sight (further by day), no building between, and not behind a door.</summary>
        public bool Sees(Officer o, Vector2 p)
        {
            if (o.Down || !o.Body.Active) return false;
            float reach = PoliceRules.SightRange * PoliceRules.DaylightReach(Daylight());
            return (o.Body.Pos - p).sqrMagnitude <= reach * reach && Sight(o.Body.Pos, p);
        }

        bool SeesDanny(Officer o) => !Hidden(o) && !player.Danny.Down && Sees(o, player.Pos);

        /// <summary>U007: Danny is somewhere this copper is not (indoors, another floor, under the street).</summary>
        public Func<Officer, bool> Hidden = o => false;
        /// <summary>U007: where a copper following Danny indoors goes now, or null.</summary>
        public Func<Officer, OfficerBrain.Order?> Steer = o => null;
        /// <summary>U007: drawn only where Danny could see him.</summary>
        public Func<Officer, bool> Shown = o => true;
        public IEnumerable<Officer> Everyone() => All();

        /// <summary>A minor offence of Danny's goes unseen by a copper who has been paid.</summary>
        public bool LooksAway(Officer o)
        {
            if (o.FromCar || R == null || Manhunt > 0 || !R.Underworld.LooksAway(o.District, R.Night)) return false;   // U012: not with a policeman dead
            if (Time.time - blindSaid > 20f) { blindSaid = Time.time; Say?.Invoke(o.Body, Blind[rng.Next(Blind.Length)]); }
            return true;
        }

        void Heard(Person shooter, Vector2 muzzle, Car vehicle)
        {
            bool danny = shooter == player.Danny;
            if (danny) { dannyShot = Time.time; dannyShotAt = muzzle; }
            if (shooter != null && shooter.Id.StartsWith("police")) return;
            float loud = shooter?.Gun?.Rules.noise_radius ?? 720f;
            foreach (var o in All())
            {
                if (o.Down) continue;
                if (danny) o.Brain.HearGunshot(o.Body.Pos, muzzle, loud);
                else if ((o.Body.Pos - muzzle).magnitude < Mathf.Min(loud, PoliceRules.HearingRange)) o.Brain.Reported(muzzle);
            }
        }

        void Struck(Person shooter, object what, Vector2 at)
        {
            if (shooter != player.Danny || what is not Person p || p == player.Danny || p.Id.StartsWith("police")) return;
            // Danny's round in a person: a crime any copper who could see it answers with his revolver; the precinct hears of it
            bool seen = false;
            foreach (var o in All())
                if (!o.Down && (Sees(o, p.Pos) || SeesDanny(o))) { o.Brain.WitnessViolence(player.Pos); seen = true; }
            Heat(seen ? 1.5f : .75f);
        }

        /// <summary>Danny's car struck somebody: a copper who saw it comes for him, armed if it was hard.</summary>
        public void RunDown(Vector2 victim, Vector2 car, bool serious)
        {
            foreach (var o in All())
            {
                if (o.Down || !(Sees(o, victim) || Sees(o, car))) continue;
                if (!serious && LooksAway(o)) continue;
                if (serious) o.Brain.WitnessViolence(car); else o.Brain.Suspect(car);
                if (serious) Heat(1f);
            }
        }

        /// <summary>Somebody broke into a car at `at`: a copper who saw it goes to look. Returns whether any did.</summary>
        public bool Theft(Vector2 at, bool carjacked, bool squad)
        {
            bool seen = false;
            foreach (var o in All())
                if (!o.Down && CarThefts.SeenBy(o.Body.Pos, at, Clear(o.Body.Pos, at)) && !LooksAway(o)) { o.Brain.WitnessTheft(at); seen = true; }
            if (!seen && (carjacked || squad))
                foreach (var o in All())
                    if (!o.Down && (o.Body.Pos - at).magnitude < (squad ? ShoutHeard : VictimHeard) && !LooksAway(o)) { o.Brain.WitnessTheft(at); seen = true; }
            if (seen) Heat(squad ? 1.5f : 1f);
            return seen;
        }

        /// <summary>A passer-by shouts for the police: the coppers within earshot come.</summary>
        public bool Shout(Vector2 at)
        {
            bool heard = false;
            foreach (var o in All())
                if (!o.Down && (o.Body.Pos - at).magnitude < ShoutHeard && !LooksAway(o)) { o.Brain.WitnessTheft(at); heard = true; }
            return heard;
        }

        /// <summary>
        /// A witness goes for a copper (the original's shopkeeper report, now for every incident with eyes on it): after a
        /// while the district's man hears where it happened and goes there. Serious ones warm the precinct up and may bring
        /// the squad car.
        /// </summary>
        public void Report(Vector2 at, string district, float delay, string what, float heat = 0)
        {
            reports.Add((Time.time + delay, at, district, heat, what));
        }

        /// <summary>U002.5's incident record opened a case: those who saw it go for the police.</summary>
        public void Incident(Incident i)
        {
            if (i.Attacker != "Danny" && !i.Attacker.StartsWith("the driver of Danny")) return;
            if (i.Witnesses <= 0) return;
            float heat = i.Kind switch { "shooting" or "drive-by" => 1f, "run down" => .75f, _ => .25f };
            Report(new Vector2(i.X, i.Y), i.District, 12f + (float)rng.NextDouble() * 18f, i.Kind, heat);
            i.Consequences.Add("reported to the police");
        }

        void Reports()
        {
            for (int k = reports.Count - 1; k >= 0; k--)
            {
                var rep = reports[k];
                if (Time.time < rep.due) continue;
                reports.RemoveAt(k);
                Officer best = null;
                foreach (var o in Officers)
                    if (!o.Down && !o.Brain.Hunting && (best == null || (o.Body.Pos - rep.at).sqrMagnitude < (best.Body.Pos - rep.at).sqrMagnitude)) best = o;
                if (rep.heat > 0) Heat(rep.heat);
                bool serious = rep.what is "shooting" or "drive-by" or "an officer shot";
                if (best != null && (best.Body.Pos - rep.at).magnitude < 2600f)
                {
                    if (!serious && LooksAway(best)) { Notice?.Invoke("Somebody ran for the copper. The copper takes his time."); continue; }
                    best.Brain.Reported(rep.at, true);
                    if ((player.Pos - rep.at).magnitude < 1400f) Notice?.Invoke("Somebody's fetched the police.");
                }
                if (serious && Heat01 >= 2f) Dispatch(rep.at, rep.what);
            }
        }

        // ------------------------------------------------------------------ the squad car

        // ------------------------------------------------------------------ U012: the dead

        /// <summary>Seconds left of the hunt for whoever killed a policeman (0: none).</summary>
        public float Manhunt;
        /// <summary>Danny's gun went off a moment ago.</summary>
        public bool DannyFiredRecently => Time.time - dannyShot < 2f;
        /// <summary>For the smoke checks: as if Danny had just fired.</summary>
        internal void DevFired() => dannyShot = Time.time;

        /// <summary>
        /// U012: a policeman killed by Danny. Far more than another death: the heat goes high at once, every copper in the
        /// quarter is told who to look for and draws his gun, no paid man looks away, and squad cars keep coming for four minutes.
        /// </summary>
        public void OfficerKilled(Vector2 at)
        {
            if (R != null && R.Underworld.Heat < 6f) Heat(6f - R.Underworld.Heat);
            foreach (var o in All())
                if (!o.Down && (o.Body.Pos - at).magnitude < 1800f) o.Brain.WitnessViolence(player.Pos);
            Manhunt = 240f;
            squadWait = 0;
            Dispatch(at, "an officer killed");
            Notice?.Invoke("A policeman is dead. Every copper in the city is looking for his killer.");
        }

        /// <summary>U012: the nearest free copper goes to look at what was reported (a body); null if none is near enough.</summary>
        public Officer Investigate(Vector2 at)
        {
            Officer best = null;
            foreach (var o in Officers)
                if (!o.Down && o.Body.Active && !o.Brain.Hunting && (best == null || (o.Body.Pos - at).sqrMagnitude < (best.Body.Pos - at).sqrMagnitude)) best = o;
            if (best == null || (best.Body.Pos - at).magnitude > 2600f) return null;
            best.Brain.Reported(at);
            return best;
        }

        /// <summary>The precinct sends its car to a place (never more than one at a time, and not straight after the last).</summary>
        public void Dispatch(Vector2 to, string why)
        {
            if (Car != null || squadWait > 0) return;
            Car = Squad.Send(parent, roads, squadType, to, View(), Heat01 >= 4f, rng, life);
            if (Car == null) return;
            foreach (var m in Car.Men) Wire(m);
            squadWait = 120f;
            Debug.Log($"[police] squad car sent to {to} ({why})");
        }

        // ------------------------------------------------------------------ every step

        /// <summary>The coppers move: posts at their hours, a word in passing, hunting, arrests. `frozen`: Danny is in a talk with one of them.</summary>
        public void Tick(float dt, float minute, bool frozen)
        {
            squadWait -= dt;
            Reports();
            if (Manhunt > 0)
            {
                // U012: while they hunt for a policeman's killer a squad car is always out, sent to where Danny was last seen
                Manhunt -= dt;
                if (Car == null && squadWait <= 0 && !DannyIndoors()) { Dispatch(player.Pos, "the manhunt"); if (Car != null) squadWait = 45f; }
            }
            Vector2 danny = player.Pos;
            foreach (var o in Officers) Posts(o, minute, dt);
            foreach (var o in All())
            {
                if (o.Down || !o.Body.Active) continue;
                if (frozen) { o.Body.Move = Vector2.zero; o.Body.Tick(dt); continue; }
                bool lively = o.Brain.Hunting || (o.Body.Pos - danny).magnitude < Lively || o.FromCar;
                if (!lively) continue;   // on his rounds, far off: the beat goes on without him moving
                Step(o, dt);
            }
            Car?.Tick(dt, this, roads, player, life, ahead);
            if (Car != null && Car.Gone) { Car.Remove(life); Car = null; }
        }

        void Posts(Officer o, float minute, float dt)
        {
            var d = city.Districts[Array.FindIndex(city.Districts, x => x.id == o.District)];
            o.Post = null;
            if (d.police_posts != null)
                foreach (var pp in d.police_posts)
                    if (minute >= pp.from && minute < pp.until) { o.Post = pp.pos; o.PostFace = pp.face; o.PostLine = pp.line; }
            o.Quiet -= dt;
            if (o.Quiet > 0 || o.Brain.Hunting || o.Down || !o.Body.Active) return;
            if ((o.Body.Pos - player.Pos).magnitude > WordNear || !SeesDanny(o) || !player.OnFoot) return;
            o.Quiet = WordEvery;
            var words = Moods[MoodOrder[Mathf.Abs(night * 3 + o.District.GetHashCode()) % MoodOrder.Length]];
            Say?.Invoke(o.Body, o.Post != null ? o.PostLine : words[rng.Next(words.Length)]);
        }

        void Step(Officer o, float dt)
        {
            var body = o.Body;
            if (body.Knocked > 0) { body.Tick(dt); return; }
            // he goes after Danny only when he has reason to: he saw him do it, the gun is in his hand, or he has just fired
            bool reason = o.Brain.KnowsHim || player.GunOut || (Time.time - dannyShot < 20f && (dannyShotAt - player.Pos).magnitude < 400f);
            if (player.GunOut) gunSeen = Time.time;
            Places(o, dt);
            bool sees = (o.Brain.Hunting && (reason || o.Brain.KnowsHim) || o.Brain.State == OfficerBrain.States.Return && o.Brain.KnowsHim) && SeesDanny(o);
            bool yields = Time.time - gunSeen > PoliceRules.GunForgotten && Time.time - dannyShot > PoliceRules.ShotForgotten && Standing;
            bool clear = sees && o.Brain.Armed && ClearShot(o);
            if (sees && !o.Brain.KnowsHim && (player.GunOut || Time.time - dannyShot < 20f)) o.Brain.KnowsHim = true;
            var order = o.Brain.Update(dt, body.Pos, sees, player.Pos, player.Velocity, clear, yields);
            if (o.Post is { } post && o.Brain.State == OfficerBrain.States.Patrol && !o.FromCar)
            {
                bool there = (body.Pos - post).magnitude <= 8f;
                order = new OfficerBrain.Order { Target = post, Speed = there ? 0 : PoliceRules.PatrolSpeed, Look = there ? o.PostFace ?? post : post, Icon = "" };
            }
            if (Steer(o) is { } steer) order = steer;
            if (o.Brain.NoticedNow)
            {
                o.IconPop = .3f;
                if (Time.time > whistled) { whistled = Time.time + 2.5f; sounds.PlayAt("police/whistle", body.Pos, -6f, 1f, 2400f); }   // one whistles for all of them
                if (o.Brain.KnowsHim && sees) Notice?.Invoke(o.Brain.Armed ? $"{o.Name} has seen you - and he's armed!" : $"{o.Name} has seen you!");
            }
            if (o.Brain.GaveUpNow) Notice?.Invoke("You lost him.");
            o.Walk(order.Target, order.Speed, roads, dt);
            body.AimPoint = order.Look;
            o.IconKind = order.Icon == "" && o.Familiar > .25f ? "search" : order.Icon;
            body.Tick(dt);
            Gun(o, order, dt);
            Collar(o, sees, dt);
        }

        float gunSeen = -99f, whistled;
        bool Standing => player.OnFoot || player.Car.Speed < 25f;

        /// <summary>
        /// U005: a copper who has Danny's description (a witness's, for the place he was sent to) or his name from the
        /// precinct (heat) places him after a good look from near by: never from afar, from behind a wall or from behind his
        /// own back. The "?" over his cap shows him wondering; walk on, and he lets it go.
        /// </summary>
        void Places(Officer o, float dt)
        {
            var b = o.Brain;
            float gap = (o.Body.Pos - player.Pos).magnitude;
            bool told = b.Described && gap < PoliceRules.KnowFromReport, circular = Heat01 >= Corruption.TooHot && gap < PoliceRules.KnowFromCircular;
            bool looks = !b.KnowsHim && (told || circular) && Vector2.Dot(MapMath.FromAngle(o.Body.Facing), (player.Pos - o.Body.Pos).normalized) > -.2f && SeesDanny(o);
            if (!looks) { o.Familiar = Mathf.Max(0, o.Familiar - dt * .7f); return; }
            o.Familiar += dt * (gap < 80f ? 1.8f : 1f) * (player.OnFoot ? 1f : .6f);
            if (o.Familiar < PoliceRules.KnowTime) return;
            o.Familiar = 0;
            b.Recognise(player.Pos);
            Notice?.Invoke($"{o.Name} knows your face!");
        }

        bool ClearShot(Officer o)
        {
            // nothing but Danny (or his car) between the revolver and him: no wall, no passer-by, no other car
            int n = Physics2D.Linecast(Map.ToUnity(o.Body.Pos), Map.ToUnity(player.Pos), Motion.Filter(PhysicsLayers.All), hits);
            for (int i = 0; i < n; i++)
            {
                object owner = ActorLink.OwnerOf(hits[i].collider);
                if (owner == o.Body || owner == player.Danny || (player.Car != null && owner == player.Car)) continue;
                return false;
            }
            return true;
        }
        readonly RaycastHit2D[] hits = new RaycastHit2D[12];

        void Gun(Officer o, OfficerBrain.Order order, float dt)
        {
            var g = o.Body.Gun;
            if (order.Draw)
            {
                if (!g.IsDrawn) g.Draw();
                if (!o.Drawn) { o.Drawn = true; Notice?.Invoke($"{o.Name} draws his revolver!"); }
                if (order.Fire) g.Trigger();
            }
            else if (g.IsDrawn) { g.Holster(); o.Drawn = false; }
            foreach (var e in g.Step(dt))
                if (e == GunEvent.Fired) gunfire.Fire(o.Body, player.Pos);
            if (g.State == Simulation.Gun.States.Ready && g.Ammo == 0) g.StartReload();
        }

        /// <summary>
        /// U003 (new to the port: the original's copper stopped beside Danny, "no arrests yet"): a copper who knows Danny
        /// is his man and gets a hand on him makes an arrest. Not while Danny holds a gun on him; a car must have stopped.
        /// </summary>
        void Collar(Officer o, bool sees, float dt)
        {
            // U005: in a car that stands still he is taken from the door of it
            bool near = player.OnFoot ? (o.Body.Pos - player.Pos).magnitude < (o.Brain.Armed ? 74f : 36f) : player.Car.DistanceTo(o.Body.Pos) < 28f;
            bool can = sees && o.Brain.KnowsHim && o.Brain.State == OfficerBrain.States.Chase && !player.GunOut && Standing && near;
            // thrown off his stride (below zero) he needs that time again, whether Danny stays or not
            o.CloseFor = o.CloseFor < 0 ? Mathf.Min(0, o.CloseFor + dt) : can ? o.CloseFor + dt : 0;
            if (o.CloseFor < (o.Brain.Armed ? 1.4f : .6f)) return;
            o.CloseFor = -4f;   // not again straight away if Danny twists free
            Arrests?.Invoke(o);
        }

        /// <summary>Danny twisted free: the copper is thrown off his stride for a moment, and he knows his man now.</summary>
        public void Broke(Officer o)
        {
            o.Body.Knocked = 1.3f;
            o.Brain.KnowsHim = true;
            Heat(.5f);
        }

        /// <summary>The copper took Danny's money: he and every copper of his district let him go.</summary>
        public void LetGo(Officer o)
        {
            foreach (var x in All())
                if (x.District == o.District || x == o) { x.Brain.StandDown(); x.Body.Gun.Holster(); x.Drawn = false; x.CloseFor = 0; }
        }

        // ------------------------------------------------------------------ how it stands

        /// <summary>0 nothing; 1 the police are looking (a search, or the precinct has his name); 2 a copper is after him; 3 armed police after him.</summary>
        public int Wanted
        {
            get
            {
                int w = Heat01 >= 4f ? 1 : 0;
                foreach (var o in All())
                {
                    if (o.Down || !o.Brain.Hunting) continue;
                    if (o.Brain.State == OfficerBrain.States.Search) w = Mathf.Max(w, 1);
                    else if (o.Brain.KnowsHim) w = Mathf.Max(w, o.Brain.Armed ? 3 : 2);
                    else w = Mathf.Max(w, 1);
                }
                if (Car != null && Car.Pursuing) w = Mathf.Max(w, Car.Armed ? 3 : 2);
                return w;
            }
        }

        public static string WantedWords(int w) => w switch
        {
            1 => "THE POLICE ARE LOOKING",
            2 => "A COPPER IS AFTER YOU",
            3 => "ARMED POLICE ARE AFTER YOU",
            _ => ""
        };

        // ------------------------------------------------------------------ pictures

        public void Draw(CityView cityView, CityCamera camera, LightField light, float lamps)
        {
            Rect near = Map.Grow(camera.View, 80f);
            foreach (var o in All())
            {
                var b = o.Body;
                bool seen = b.Active && near.Contains(b.Pos) && Shown(o);
                b.Show(seen);
                if (seen) b.Draw(cityView, camera, light);
                bool icon = seen && !b.Down && o.IconKind != "";
                o.Icon.enabled = icon;
                if (icon)
                {
                    o.Icon.sprite = Art.Whole("ui/" + o.IconKind);
                    o.IconPop = Mathf.Max(0, o.IconPop - Time.deltaTime);
                    Art.Scale(o.Icon, Vector2.one * 30f * (1f + o.IconPop * 2f));
                    o.Icon.transform.position = Map.ToUnity(b.DrawnPos + new Vector2(0, -34f), 0);
                }
                // his torch, by night
                if (seen && !b.Down && lamps > .2f) light.Add(b.DrawnPos + MapMath.FromAngle(b.Facing) * 70f, 120f, new Color(1f, .93f, .74f), .55f * lamps);
            }
            Car?.Draw(cityView, camera, light);
        }
    }

    /// <summary>
    /// U003: the precinct's car (new to the port; the original had a squad car parked behind Novak's and the emergency's car
    /// for the cafe). It drives to where it was sent, two men aboard. If they see Danny they go after him, by car while he
    /// drives and on foot when he is close and on foot; if they lose him they get out and search the last place they saw
    /// him, then go back to the car and leave.
    /// </summary>
    public class Squad
    {
        public Car Car;
        public readonly List<Officer> Men = new();
        public Vector2 Goal;
        public bool Pursuing, Armed, Gone, OnFoot, Leaving;
        TrafficDriver route;
        float plan, lost, life;
        int end;

        public static Squad Send(Transform parent, RoadGraph roads, VehicleData type, Vector2 to, Rect view, bool armed, System.Random rng, StreetLife streets)
        {
            Rect seen = Map.Grow(view, 150f);
            int start = -1;
            float best = float.MaxValue;
            for (int i = 0; i < roads.Nodes.Length; i++)
            {
                if (roads.Links(i) == 0) continue;
                float d = (roads.Nodes[i] - to).magnitude, cost = Mathf.Abs(d - 1300f) + (seen.Contains(roads.Nodes[i]) ? 5000f : 0) + (float)rng.NextDouble() * 200f;
                if (cost < best) { best = cost; start = i; }
            }
            if (start < 0) return null;
            int next = roads.Links(start) > 0 ? roads.Neighbour(start, 0) : start;
            Vector2 d0 = (roads.Nodes[next] - roads.Nodes[start]).normalized;
            if (d0 == Vector2.zero) d0 = Vector2.right;
            Vector2 at = roads.Nodes[start] + d0 * 70f + RoadGraph.Right(d0) * roads.LaneOf(start, next);
            var s = new Squad { Goal = to, Armed = armed };
            s.Car = new Car(parent, type, 0, at, MapMath.Angle(d0), "the police");
            for (int k = 0; k < 2; k++)
            {
                var o = new Officer(parent, "squad", new[] { at }, 7300 + k) { FromCar = true };
                o.Body.Active = false;
                o.Brain.Armed = armed;
                s.Men.Add(o);
            }
            s.Car.Driven = true;
            s.Car.Occupant = s.Men[0].Body;
            s.Car.Model.Velocity = d0 * 80f;
            streets.Extra.Add(s.Car);
            streets.Flow.Made?.Invoke(s.Car);
            streets.Flow.Changed = true;
            s.Plan(roads, to);
            return s;
        }

        void Plan(RoadGraph roads, Vector2 to)
        {
            plan = 1.5f;
            int from = roads.Ahead(Car.Pos, Car.Heading), goal = roads.Nearest(to);
            var path = from >= 0 && goal >= 0 ? roads.Path(from, goal) : null;
            if (path == null) { route = null; return; }
            var points = new List<Vector2>(roads.Lanes(Car.Pos, path)) { to };
            route = new TrafficDriver(points.ToArray(), 0);
            end = route.Route.Length - 1;
        }

        public void Leave(RoadGraph roads)
        {
            if (Leaving) return;
            Leaving = true;
            Pursuing = false;
            if (OnFoot) return;   // they walk back first
            Plan(roads, Car.Pos + MapMath.FromAngle(Car.Heading) * 2500f);
        }

        public void Tick(float dt, Police police, RoadGraph roads, Player player, StreetLife streets, List<Obstacle> ahead)
        {
            life += dt;
            if (OnFoot)
            {
                // they come back to the car when their search is over (or both are down)
                bool back = true;
                foreach (var m in Men) if (!m.Down && (m.Brain.Hunting || (m.Body.Pos - Car.Pos).magnitude > 40f)) back = false;
                foreach (var m in Men) if (!m.Down && !m.Brain.Hunting) m.Beat[0] = Car.Pos;
                if (!back) return;
                OnFoot = false;
                foreach (var m in Men) if (!m.Down) m.Body.Active = false;
                if (Men.TrueForAll(m => m.Down)) { Gone = true; return; }
                Car.Driven = true;
                Leaving = false;
                Leave(roads);
                return;
            }
            var car = Car;
            bool sees = false;
            foreach (var m in Men) if (!m.Down && !police.DannyIndoors() && (car.Pos - player.Pos).magnitude < 520f && Police.Sight(car.Pos, player.Pos)) sees = true;
            bool known = Pursuing || (player.GunOut || police.Wanted >= 2);
            if (sees && known && !Leaving)
            {
                Pursuing = true;
                lost = 0;
                Goal = player.Pos;
                foreach (var m in Men) { m.Brain.KnowsHim = true; m.Brain.LastKnown = player.Pos; }
            }
            else if (Pursuing) lost += dt;
            if (Pursuing && lost > 10f) { Pursuing = false; Out(police, Goal); return; }
            // close to him on foot, or there: out they get
            if (!Leaving && ((Pursuing && player.OnFoot && (car.Pos - player.Pos).magnitude < 160f) || (!Pursuing && (car.Pos - Goal).magnitude < 110f)))
            {
                Out(police, Pursuing ? player.Pos : Goal);
                return;
            }
            plan -= dt;
            if (route == null || plan <= 0 && (Pursuing || route.Next >= end))
            {
                if (Leaving && route != null && route.Next >= end) { Gone = !Map.Grow(police.View(), 150f).Contains(car.Pos); if (Gone) return; }
                Plan(roads, Leaving ? car.Pos + MapMath.FromAngle(car.Heading) * 2500f : Goal);
            }
            if (Leaving && life > 40f && !Map.Grow(police.View(), 150f).Contains(car.Pos)) { Gone = true; return; }
            if (route == null) { car.Hold(); return; }
            streets.Obstacles(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead);
            if (Pursuing) ahead.RemoveAll(x => x.Owner == player.Car);
            route.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, ahead, car, false, out car.Steer, out car.Throttle, out car.Brake);
            car.Steer *= car.Damage.FailureSteer;
            if (car.Damage.EngineDead) { car.Throttle = false; if (car.Speed < 20f) Out(police, Goal); }
        }

        void Out(Police police, Vector2 search)
        {
            OnFoot = true;
            Car.Release();
            Car.Brake = true;
            Car.Driven = false;
            Vector2 side = MapMath.Rotate(new Vector2(0, Car.Type.size.y * .5f + 16f), Car.Heading);
            for (int k = 0; k < Men.Count; k++)
            {
                var m = Men[k];
                if (m.Down) continue;
                m.Body.Active = true;
                m.Body.Place(Car.Pos + side * (k == 0 ? -1f : 1f), Car.Heading);
                m.Beat[0] = Car.Pos;
                m.Brain.Reported(search, true);
            }
        }

        public void Draw(CityView city, CityCamera camera, LightField light) { }

        public void Remove(StreetLife streets)
        {
            streets.Extra.Remove(Car);
            streets.Flow.Changed = true;
            // U008: a squad car left wrecked stays in the street for the tow truck, like anybody's
            if (Car.Damage.EngineDead) { Car.Driven = false; Car.Release(); streets.Wreck(Car); }
            else { Car.Active = false; Car.Destroy(); }
            foreach (var m in Men) { m.Body.Destroy(); UnityEngine.Object.Destroy(m.Icon.gameObject); }
        }
    }
}
