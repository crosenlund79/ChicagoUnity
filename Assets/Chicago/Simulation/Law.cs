using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>How the beat cop behaves (the original's default_police.tres; every number was provisional there too). World px and seconds.</summary>
    public static class PoliceRules
    {
        // He runs a touch slower than Danny walks, so Danny gets away on foot by breaking his line of sight; a car loses him easily.
        public const float PatrolSpeed = 60f, ChaseSpeed = 104f, SearchSpeed = 78f;
        /// <summary>How far he sees at night; a shot carries for him as far as this or the gun's own noise, the smaller.</summary>
        public const float SightRange = 430f, HearingRange = 960f;
        /// <summary>U005: how near a copper must be to know Danny from a witness's description, or (the precinct has his name) from a circular, and for how long he must have him in sight.</summary>
        public const float KnowFromReport = 280f, KnowFromCircular = 170f, KnowTime = 1.5f, GunForgotten = 2f, ShotForgotten = 5f;
        public const float AlertTime = .7f, SearchTime = 8f, FollowThrough = 140f, BeatPause = 2.5f, CloseDistance = 30f;
        // armed response: only after he has *seen* a serious violent crime tonight
        public const float ArmedKeepAt = 230f, ArmedTooClose = 100f, FireRange = 380f, FireGap = 1.8f, FireJitter = .9f, FirstShot = 1.2f, ArmedMoveSpeed = 96f;

        /// <summary>A copper sees further by day (x1 .. x1.35).</summary>
        public static float DaylightReach(float daylight) => 1f + .35f * daylight;

        /// <summary>The beat cop's .38 (police_revolver.tres).</summary>
        public static GunRules Revolver() => new()
        {
            display_name = ".38 police revolver", magazine = 6, spare_rounds = 999, fire_interval = .5f, reload_time = 3.2f, draw_time = .5f,
            bullet_speed = 1450f, bullet_range = 560f, spread_degrees = 4.5f, noise_radius = 760f
        };
    }

    /// <summary>How an armed person fights with a pistol once they mean to (the original's Marksman, shared by the police and Lefty).</summary>
    public class Marksman
    {
        public float KeepAt = 190f, TooClose = 110f, FireRange = 430f, Gap = 1.3f, Jitter = .6f, FirstShot = .8f, MoveSpeed = 115f, SideStep = 60f, SideTime = 1.4f;
        public float Cooldown;
        float side = 1f, sideLeft;
        readonly System.Random rng;

        public Marksman(System.Random rng) { this.rng = rng; }

        public struct Shot { public Vector2 Goal, Look; public float Speed; public bool Fire; }

        public void ReadyUp() => Cooldown = FirstShot;
        public void HoldFire(float seconds) => Cooldown = Mathf.Max(Cooldown, seconds);
        public void Cool(float dt) => Cooldown -= dt;

        public Shot Engage(float dt, Vector2 me, Vector2 target, bool clearShot)
        {
            float d = (me - target).magnitude;
            if (!clearShot)
            {
                // step out from behind whatever is in the way, edging closer; the other side after a while
                sideLeft -= dt;
                if (sideLeft <= 0) { side = -side; sideLeft = SideTime; }
                Vector2 to = d > 1f ? (target - me) / d : Vector2.right;
                return new Shot { Goal = me + MapMath.Orthogonal(to) * side * SideStep + to * 30f, Speed = MoveSpeed, Look = target };
            }
            Vector2 goal = me;
            float speed = 0;
            if (d > KeepAt + 60f) { goal = target; speed = MoveSpeed; }
            else if (d < TooClose) { goal = me + (me - target).normalized * 80f; speed = MoveSpeed; }
            bool fire = Cooldown <= 0 && d < FireRange;
            if (fire) Cooldown = Gap + (float)rng.NextDouble() * Jitter;
            return new Shot { Goal = goal, Speed = speed, Look = target, Fire = fire };
        }

        /// <summary>A shot from a muzzle along a direction passed within `near` px of `me`.</summary>
        public static bool PassesNear(Vector2 me, Vector2 muzzle, Vector2 direction, float near = 36f)
        {
            Vector2 dir = direction.normalized, to = me - muzzle;
            float along = Vector2.Dot(to, dir);
            if (along < 0 || along > 700f) return false;
            return (to - dir * along).magnitude <= near;
        }
    }

    /// <summary>
    /// The beat cop's decisions (the original's OfficerBrain, pure). He walks his beat until he hears gunfire, sees a crime
    /// or hears of one; freezes a moment (Alerted), runs to where it was and after Danny while he can see him (Chase); when
    /// he loses him he goes to the last place he saw him, follows the way he was heading and looks round (Search); then he
    /// gives up and walks back (Return). He learns where Danny is only by seeing him or hearing a shot: never by magic.
    /// Once he has seen a serious violent crime he is armed and fights at a gunfight's distance.
    /// </summary>
    public class OfficerBrain
    {
        public enum States { Patrol, Alerted, Chase, Search, Return }

        public struct Order { public Vector2 Target, Look; public float Speed; public string Icon; public bool Fire, Draw; }

        public States State;
        public Vector2 LastKnown, LastHeading;
        public Vector2[] Beat;
        public int BeatIndex;
        /// <summary>On the tick he notices (the whistle and the "!"), and on the tick he gives up ("You lost him").</summary>
        public bool NoticedNow, GaveUpNow;
        public bool Armed;
        /// <summary>He knows Danny is the man he is after (he saw him do it, or saw him run): close enough, he makes an arrest.</summary>
        public bool KnowsHim;
        /// <summary>U005: somebody told him what the man looked like. It takes a good look at Danny, near, to know him by it.</summary>
        public bool Described;
        public readonly Marksman Marksman;
        float timer, pause, lookPhase;
        bool pending, wasSeeing;
        readonly List<Vector2> searchPoints = new();

        public OfficerBrain(Vector2[] beat, int seed)
        {
            Beat = beat ?? new Vector2[0];
            Marksman = new Marksman(new System.Random(seed))
            {
                KeepAt = PoliceRules.ArmedKeepAt, TooClose = PoliceRules.ArmedTooClose, FireRange = PoliceRules.FireRange, Gap = PoliceRules.FireGap,
                Jitter = PoliceRules.FireJitter, FirstShot = PoliceRules.FirstShot, MoveSpeed = PoliceRules.ArmedMoveSpeed
            };
        }

        public bool Hunting => State is States.Alerted or States.Chase or States.Search;

        /// <summary>A shot rang out at `at`, carrying `loudness` px. True when he heard it.</summary>
        public bool HearGunshot(Vector2 me, Vector2 at, float loudness)
        {
            if ((me - at).magnitude > Mathf.Min(loudness, PoliceRules.HearingRange)) return false;
            Notice(at, State != States.Chase);
            return true;
        }

        /// <summary>A bullet struck him or passed close, coming from `from`; Danny's: a crime he saw, he draws.</summary>
        public void ShotAt(Vector2 from, bool byPlayer)
        {
            if (byPlayer) { Arm(); KnowsHim = true; }
            Notice(from, State != States.Chase);
        }

        /// <summary>Danny did something that wants a hard look: he comes over, unarmed, and follows him while he sees him.</summary>
        public void Suspect(Vector2 at) => Notice(at, State != States.Chase);

        /// <summary>He saw Danny shoot somebody (Danny at `at`): he draws and comes after him.</summary>
        public void WitnessViolence(Vector2 at) { Arm(); KnowsHim = true; Notice(at, State != States.Chase); }

        /// <summary>He saw a car broken into, or heard a shout for the police: he goes to look.</summary>
        public void WitnessTheft(Vector2 at) { KnowsHim = true; Notice(at, State != States.Chase); }

        /// <summary>Somebody told him where it happened (a report): he goes there, but does not know whom he is after.</summary>
        public void Reported(Vector2 at, bool described = false) { Described |= described; Notice(at, State is States.Patrol or States.Return); }

        /// <summary>U005: a good look, and he knows him (from a description, or the precinct's circular).</summary>
        public void Recognise(Vector2 at) { KnowsHim = true; Notice(at, State != States.Chase); }

        void Arm()
        {
            if (Armed) return;
            Armed = true;
            Marksman.ReadyUp();
        }

        /// <summary>Danny is down or taken: he stops, puts the revolver away and walks back.</summary>
        public void StandDown()
        {
            if (Hunting) State = States.Return;
            wasSeeing = KnowsHim = Described = Armed = false;
        }

        void Notice(Vector2 at, bool startle)
        {
            LastKnown = at;
            LastHeading = Vector2.zero;
            if (!startle) return;
            State = States.Alerted;
            timer = PoliceRules.AlertTime;
            pending = true;
        }

        public Order Update(float dt, Vector2 me, bool sees, Vector2 player, Vector2 velocity, bool clearShot, bool yields = false)
        {
            var o = Decide(dt, me, sees, player, velocity, clearShot, yields);
            o.Draw = Armed && Hunting;
            return o;
        }

        /// <summary>U003: seconds of a chase without a sight of Danny before he searches where he is.</summary>
        public const float LoseAfter = 12f;
        float unseen;

        /// <param name="yields">U005: the gun is away and quiet, and Danny on foot or standing still in his car: even an armed copper comes to take him, and does not shoot.</param>
        Order Decide(float dt, Vector2 me, bool sees, Vector2 player, Vector2 velocity, bool clearShot, bool yields)
        {
            NoticedNow = pending;
            pending = false;
            GaveUpNow = false;
            lookPhase += dt;
            if (Armed)
            {
                Marksman.Cool(dt);
                if (sees && !wasSeeing) Marksman.HoldFire(PoliceRules.FirstShot * .6f);
                wasSeeing = sees && Hunting;
            }
            switch (State)
            {
                case States.Patrol: return Patrol(dt, me);
                case States.Alerted:
                    timer -= dt;
                    if (sees) Saw(player, velocity);
                    if (timer <= 0) State = States.Chase;
                    return new Order { Target = me, Look = LastKnown, Icon = "alert" };
                case States.Chase:
                    if (sees && Armed && !yields)
                    {
                        Saw(player, velocity);
                        var shot = Marksman.Engage(dt, me, player, clearShot);
                        return new Order { Target = shot.Goal, Speed = shot.Speed, Look = player, Icon = "alert", Fire = shot.Fire };
                    }
                    if (sees)
                    {
                        unseen = 0;
                        Saw(player, velocity);
                        bool stop = (me - player).magnitude <= PoliceRules.CloseDistance;
                        return new Order { Target = stop ? me : player, Speed = stop ? 0 : PoliceRules.ChaseSpeed, Look = player, Icon = "alert" };
                    }
                    // U003: where he last saw Danny, or (when that place cannot be reached) after a while without a sight of him: a search
                    unseen += dt;
                    if ((me - LastKnown).magnitude <= 24f || unseen > LoseAfter) { unseen = 0; BeginSearch(); }
                    return new Order { Target = LastKnown, Speed = PoliceRules.ChaseSpeed, Look = LastKnown, Icon = "alert" };
                case States.Search:
                    if (sees)
                    {
                        Saw(player, velocity);
                        State = States.Chase;
                        NoticedNow = true;
                        return new Order { Target = player, Speed = PoliceRules.ChaseSpeed, Look = player, Icon = "alert" };
                    }
                    timer -= dt;
                    if (timer <= 0) { State = States.Return; GaveUpNow = true; return Return(me); }
                    if (searchPoints.Count > 0 && (me - searchPoints[0]).magnitude <= 24f) searchPoints.RemoveAt(0);
                    Vector2 goal = searchPoints.Count == 0 ? me : searchPoints[0];
                    Vector2 look = goal != me ? goal : me + MapMath.FromAngle(lookPhase * 1.6f) * 100f;
                    return new Order { Target = goal, Speed = PoliceRules.SearchSpeed, Look = look, Icon = "search" };
                default:
                    // U005: on his way back he meets the man he lost
                    if (!sees) return Return(me);
                    Saw(player, velocity);
                    State = States.Chase;
                    unseen = 0;
                    NoticedNow = true;
                    return new Order { Target = player, Speed = PoliceRules.ChaseSpeed, Look = player, Icon = "alert" };
            }
        }

        void Saw(Vector2 player, Vector2 velocity)
        {
            LastKnown = player;
            if (velocity.magnitude > 20f) LastHeading = velocity.normalized;
        }

        void BeginSearch()
        {
            State = States.Search;
            timer = PoliceRules.SearchTime;
            searchPoints.Clear();
            Vector2 ahead = LastKnown + LastHeading * PoliceRules.FollowThrough;
            if (LastHeading != Vector2.zero) searchPoints.Add(ahead);
            for (int k = 0; k < 3; k++) searchPoints.Add(ahead + MapMath.FromAngle(k * Mathf.PI * 2f / 3f + .5f) * 90f);
        }

        Order Patrol(float dt, Vector2 me)
        {
            if (Beat.Length == 0) return new Order { Target = me, Look = me + Vector2.up * 100f, Icon = "" };
            Vector2 goal = Beat[BeatIndex];
            if ((me - goal).magnitude <= 10f)
            {
                pause += dt;
                if (pause >= PoliceRules.BeatPause) { pause = 0; BeatIndex = (BeatIndex + 1) % Beat.Length; }
                return new Order { Target = me, Look = me + MapMath.FromAngle(Mathf.PI * .5f + Mathf.Sin(lookPhase * .7f) * .9f) * 100f, Icon = "" };
            }
            return new Order { Target = goal, Speed = PoliceRules.PatrolSpeed, Look = goal, Icon = "" };
        }

        Order Return(Vector2 me)
        {
            if (Beat.Length == 0) { State = States.Patrol; return new Order { Target = me, Look = me, Icon = "" }; }
            int nearest = 0;
            for (int i = 0; i < Beat.Length; i++) if ((me - Beat[i]).sqrMagnitude < (me - Beat[nearest]).sqrMagnitude) nearest = i;
            if ((me - Beat[nearest]).magnitude <= 12f) { State = States.Patrol; BeatIndex = nearest; pause = 0; KnowsHim = Described = false; }
            return new Order { Target = Beat[nearest], Speed = PoliceRules.PatrolSpeed, Look = Beat[nearest], Icon = "" };
        }
    }

    /// <summary>
    /// The city's corruption as Danny meets it (the original's Corruption, M019, kept in Rackets and saved with it): each
    /// district's beat copper with his own disposition; a night's blind eye bought, a weekly arrangement, trust, and what the
    /// precinct has noticed (heat, never shown as a number). Every night it moves on by itself: arrangements lapse, heat cools.
    /// The Bohemia's storyline (Malloy, Nell, Pettit) is not part of U003.
    /// </summary>
    public class Corruption
    {
        /// <summary>honest: never takes; frightened: only while things are quiet; opportunist: takes; kept: already takes Madame Lavigne's envelope; rourke: takes, and Rourke hears of it.</summary>
        public static readonly Dictionary<string, (string name, string disposition)> Beats = new()
        {
            ["riverside"] = ("Patrolman Duffy", "opportunist"),
            ["halloran"] = ("Patrolman Kearney", "honest"),
            ["market"] = ("Patrolman Sobieski", "kept"),
            ["terrace"] = ("Patrolman Whitlock", "frightened"),
            ["yards"] = ("Patrolman Hagan", "rourke")
        };

        public const int Square = 500, Weekly = 1500, Rise = 500, Week = 7;
        /// <summary>Above this no copper will be seen taking anything from him.</summary>
        public const float TooHot = 4f, Cool = .75f;

        public class Arrangement { public int Amount, PaidUntil, Renewals; public bool Lapsed; }
        public class Note { public int Night; public string Text; }

        public float Heat;
        public Dictionary<string, int> Squared = new();
        public Dictionary<string, Arrangement> Arrangements = new();
        public Dictionary<string, int> Trust = new();
        public List<Note> Log = new();

        public static string BeatName(string district) => Beats.TryGetValue(district ?? "", out var b) ? b.name : "The patrolman";
        public static string Disposition(string district) => Beats.TryGetValue(district ?? "", out var b) ? b.disposition : "opportunist";

        /// <summary>Whether the district's copper looks away from a minor offence of Danny's tonight.</summary>
        public bool LooksAway(string district, int night)
        {
            if (Heat >= TooHot || district == null) return false;
            return (Squared.TryGetValue(district, out int n) && n == night) || Active("beat:" + district, night);
        }

        public bool Active(string key, int night) => Arrangements.TryGetValue(key, out var a) && !a.Lapsed && a.PaidUntil >= night;

        public int Price(string key) => !Arrangements.TryGetValue(key, out var a) ? Weekly : Weekly + Rise * (a.Renewals + 1);

        /// <summary>Would the district's copper take a night's money now? "" yes, else why not.</summary>
        public string Refusal(string district)
        {
            switch (Disposition(district))
            {
                case "honest": return "honest";
                case "frightened": if (Heat >= 1.5f) return "scared"; break;
            }
            return Heat >= TooHot ? "hot" : "";
        }

        public void SquareFor(string district, int night)
        {
            Squared[district] = night;
            Write(night, $"{BeatName(district)} looks the other way tonight.");
        }

        public void RefusedBy(string district, int night)
        {
            AddHeat(1f);
            ChangeTrust("beat:" + district, -2);
            Write(night, $"{BeatName(district)} turned down your money - and won't forget it.");
        }

        public void PayWeek(string key, int night)
        {
            int cost = Price(key);
            if (!Arrangements.TryGetValue(key, out var a)) Arrangements[key] = a = new Arrangement { Renewals = -1, PaidUntil = night - 1 };
            a.Renewals++;
            a.Amount = cost;
            a.PaidUntil = Mathf.Max(a.PaidUntil, night - 1) + Week;
            a.Lapsed = false;
        }

        public int TrustOf(string who) => Trust.TryGetValue(who, out int t) ? t : 0;
        public void ChangeTrust(string who, int by) => Trust[who] = Mathf.Clamp(TrustOf(who) + by, -3, 3);
        public void AddHeat(float amount) => Heat = Mathf.Clamp(Heat + amount, 0, 10f);

        public void Write(int night, string text)
        {
            Log.Add(new Note { Night = night, Text = text });
            if (Log.Count > 12) Log.RemoveAt(0);
        }

        /// <summary>A new night: the heat cools, arrangements fall due. Returns what the game shows.</summary>
        public List<string> NewNight(int night)
        {
            var said = new List<string>();
            Heat = Mathf.Max(0, Heat - Cool);
            foreach (var (key, a) in Arrangements)
            {
                if (a.Lapsed || a.PaidUntil >= night) continue;
                a.Lapsed = true;
                ChangeTrust(key, -1);
                string t = $"{BeatName(key.Replace("beat:", ""))}'s week ran out unpaid. The arrangement is off.";
                Write(night, t);
                said.Add(t);
            }
            return said;
        }

        /// <summary>The Journal's lines on the law: arrangements, the precinct's mood, the latest.</summary>
        public IEnumerable<string> Rows(int night)
        {
            foreach (var (key, a) in Arrangements.Where(k => !k.Value.Lapsed))
            {
                string d = key.Replace("beat:", "");
                yield return $"{BeatName(d)} ({Title(d)}): {Rackets.Dollars(a.Amount)} a week, paid to {GameClock.WeekdayOf(a.PaidUntil)}.";
            }
            foreach (var (d, n) in Squared) if (n == night) yield return $"{BeatName(d)} looks the other way tonight.";
            if (Heat >= 1f) yield return Heat < TooHot ? "The precinct has noticed you." : "The precinct is watching you. No copper will take your money now.";
        }

        static string Title(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>
    /// Whose car is whose and which Danny has taken (the original's CarThefts). Danny owns one car; any other he drives
    /// off in is stolen, once. The cars stay where they are left, so the record is kept from night to night.
    /// </summary>
    public class CarThefts
    {
        public const float WitnessRange = 380f;
        /// <summary>The parked cars Danny has taken (their index), and the street's cars he took from their drivers (by name).</summary>
        public List<int> Taken = new();
        public int Stolen, Witnessed;

        /// <summary>Danny gets into car `index` (not his own): true when that is a new theft.</summary>
        public bool GetIn(int index)
        {
            if (index < 0 || Taken.Contains(index)) return false;
            Taken.Add(index);
            Stolen++;
            return true;
        }

        public bool IsStolen(int index) => Taken.Contains(index);

        public static bool SeenBy(Vector2 officer, Vector2 car, bool clearView) => clearView && (officer - car).magnitude <= WitnessRange;
    }

    /// <summary>
    /// Eddie's Thompson, out on loan (the original's GunLoan, M010). Eddie never sells it; he lends it for a deposit and
    /// keeps a dollar of it when it comes back. While it is out Danny carries it with its own rounds; after a few nights
    /// Eddie starts asking for it. Saved inside Rackets.
    /// </summary>
    public class GunLoan
    {
        public const int Deposit = 500, Fee = 100, Loaded = 20, SpareRounds = 40, Patience = 3;
        public bool Out;
        public int Since, Ammo, Spare, Lent, Returned;

        public bool Lend(int night)
        {
            if (Out) return false;
            Out = true;
            Since = night;
            Ammo = Loaded;
            Spare = SpareRounds;
            Lent++;
            return true;
        }

        /// <summary>Brings it back: the deposit less Eddie's fee, to give back to Danny.</summary>
        public int GiveBack()
        {
            if (!Out) return 0;
            Out = false;
            Ammo = Spare = 0;
            Returned++;
            return Deposit - Fee;
        }

        /// <summary>The police took it off him: Eddie keeps the deposit.</summary>
        public void Lose() { Out = false; Ammo = Spare = 0; }

        public bool Overdue(int night) => Out && night - Since >= Patience;

        public static GunRules Rules() => new()
        {
            display_name = "Thompson", magazine = 20, spare_rounds = 40, fire_interval = .1f, reload_time = 2.4f, draw_time = .35f, trigger_buffer = .2f,
            bullet_speed = 1700f, bullet_range = 600f, spread_degrees = 2.5f, noise_radius = 950f, muzzle_offset = new[] { 35f, 3f },
            automatic = true, recoil_degrees = 1.2f, recoil_max = 7f, recoil_recovery = 5f, look = "weapons/thompson", sound = "weapons/thompson_shot"
        };
    }
}
