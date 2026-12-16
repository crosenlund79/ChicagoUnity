using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// A fistfight as five timing checks on a dial (the original's FistFight, pure). A needle sweeps round from the top and
    /// a zone is lit on the far side; press when the needle is in the zone and the punch lands (or the block holds); early,
    /// late or not at all, it is the other man's turn. Win three of five and the fight is Danny's. A tip about the other
    /// man's habits widens the zone; a hurt opponent is slower.
    /// </summary>
    public class FistFight
    {
        public enum Phases { LeadIn, Running, Feedback, Over }
        public const int Checks = 5, WinsNeeded = 3;
        const float NeedleSpeed = 250f, SpeedVariation = .12f, ZoneWidth = 64f, ZoneEarliest = 120f, ZoneLatest = 290f, LeadIn = .55f, FeedbackTime = .5f;

        public Phases Phase = Phases.LeadIn;
        public int Index;
        public float Needle, ZoneStart, Zone, Speed;
        public readonly List<bool> Results = new();
        readonly float bonus, pace;
        float timer;
        readonly System.Random rng;

        public FistFight(int seed, float zoneBonus = 0, float speedScale = 1f)
        {
            rng = new System.Random(seed);
            bonus = zoneBonus;
            pace = speedScale;
            Prepare();
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        void Prepare()
        {
            Phase = Phases.LeadIn;
            timer = LeadIn;
            Needle = 0;
            Zone = Mathf.Clamp(ZoneWidth + bonus, 24f, 120f);
            ZoneStart = R(ZoneEarliest, ZoneLatest - Zone * .5f);
            Speed = NeedleSpeed * pace * (1f + R(-SpeedVariation, SpeedVariation));
        }

        public bool InZone => Needle >= ZoneStart && Needle <= ZoneStart + Zone;
        public int Wins => Results.FindAll(r => r).Count;
        public bool Over => Phase == Phases.Over;
        /// <summary>U004: whose exchange this is - Danny throws on the even ones, defends on the odd.</summary>
        public bool Attacking => Index % 2 == 0;
        public bool Won => Wins >= WinsNeeded;

        /// <summary>Space pressed: "hit", "miss" or "".</summary>
        public string Press() => Phase != Phases.Running ? "" : Finish(InZone);

        /// <summary>Time passes: "start", "miss", "next", "over" or "".</summary>
        public string Update(float dt)
        {
            switch (Phase)
            {
                case Phases.LeadIn:
                    timer -= dt;
                    if (timer <= 0) { Phase = Phases.Running; return "start"; }
                    break;
                case Phases.Running:
                    Needle += Speed * dt;
                    if (Needle > ZoneStart + Zone) return Finish(false);
                    break;
                case Phases.Feedback:
                    timer -= dt;
                    if (timer <= 0)
                    {
                        Index++;
                        // U004: over once it is decided (three for one man), so three to five exchanges
                        if (Index >= Checks || Wins >= WinsNeeded || Results.Count - Wins >= Checks - WinsNeeded + 1) { Phase = Phases.Over; return "over"; }
                        Prepare();
                        return "next";
                    }
                    break;
            }
            return "";
        }

        string Finish(bool hit)
        {
            Results.Add(hit);
            Phase = Phases.Feedback;
            timer = FeedbackTime;
            return hit ? "hit" : "miss";
        }

        // what it leaves on the two men (the original's FightInjuries): bruises, and a worse blow for the loser; never lethal
        static readonly string[] Regions = { "torso", "head", "left_arm", "torso", "right_arm" };

        public static void Bruise(BodyCondition c, List<bool> results, bool won, bool danny)
        {
            for (int i = 0; i < results.Count; i++)
                if (results[i] != danny) c.Hurt(Regions[(i + (danny ? 0 : 1)) % Regions.Length], 10);
            if (danny ? !won : won) { c.Hurt("head", 34); c.Hurt("torso", 18); }
            c.Damage["head"] = Mathf.Min(c.Damage["head"], 70);
            c.Damage["torso"] = Mathf.Min(c.Damage["torso"], 85);
        }
    }

    /// <summary>
    /// What Lefty Moran does (the original's RivalBrain, pure). He loiters outside Doyle's Garage and lets Danny be. Shoot
    /// at him and he turns on Danny: a gunfight's distance, fire when he sees him, follow to where he lost him, cool off after
    /// a while (but go for him again on sight that night). Badly hurt, he runs; shot down, he stays down.
    /// </summary>
    public class RivalBrain
    {
        public enum States { Idle, Hostile, Fleeing, Down }
        public const float Sight = 520f, CalmAfter = 12f, FleeFor = 8f, GrudgeRange = 320f, LoiterSpeed = 55f, MoveSpeed = 115f, RunSpeed = 130f;

        public States State;
        public Vector2[] Post;
        public int PostIndex;
        public bool Grudge;
        public Vector2 LastSeen;
        public readonly Marksman Marksman;
        float pause, lost;
        readonly System.Random rng;

        public RivalBrain(Vector2[] post, int seed)
        {
            Post = post;
            rng = new System.Random(seed);
            Marksman = new Marksman(rng) { KeepAt = 190f, TooClose = 110f, FireRange = 430f, Gap = 1.3f, Jitter = .6f, FirstShot = .8f, MoveSpeed = MoveSpeed };
        }

        public bool Hostile => State == States.Hostile;

        public void Provoke(Vector2 danny)
        {
            if (State == States.Down) return;
            if (State != States.Hostile) Marksman.ReadyUp();
            State = States.Hostile;
            Grudge = true;
            LastSeen = danny;
            lost = 0;
        }

        public void Fall() => State = States.Down;

        public Marksman.Shot Update(float dt, Vector2 me, Vector2 danny, bool sees, bool badlyHurt)
        {
            switch (State)
            {
                case States.Down: return new Marksman.Shot { Goal = me, Look = me + Vector2.right };
                case States.Idle:
                    if (Grudge && sees && (me - danny).magnitude < GrudgeRange) { Provoke(danny); return Update(dt, me, danny, sees, badlyHurt); }
                    return Loiter(dt, me);
                case States.Fleeing:
                    lost = sees ? 0 : lost + dt;
                    if (lost > FleeFor) { State = States.Idle; return Loiter(dt, me); }
                    Vector2 away = (me - danny).magnitude > 1f ? (me - danny).normalized : Vector2.right;
                    return new Marksman.Shot { Goal = me + away * 300f, Speed = RunSpeed, Look = me + away * 60f };
            }
            if (badlyHurt) { State = States.Fleeing; lost = 0; return Update(dt, me, danny, sees, badlyHurt); }
            Marksman.Cool(dt);
            if (!sees)
            {
                lost += dt;
                if (lost > CalmAfter) { State = States.Idle; return Loiter(dt, me); }
                return new Marksman.Shot { Goal = LastSeen, Speed = MoveSpeed, Look = LastSeen };
            }
            lost = 0;
            LastSeen = danny;
            return Marksman.Engage(dt, me, danny, true);
        }

        Marksman.Shot Loiter(float dt, Vector2 me)
        {
            if (Post.Length == 0) return new Marksman.Shot { Goal = me, Look = me + Vector2.up * 40f };
            Vector2 target = Post[PostIndex];
            if ((me - target).magnitude < 8f)
            {
                pause -= dt;
                if (pause <= 0) { PostIndex = (PostIndex + 1) % Post.Length; pause = 5f + (float)rng.NextDouble() * 4f; }
                return new Marksman.Shot { Goal = me, Look = me + Vector2.up * 40f };
            }
            return new Marksman.Shot { Goal = target, Speed = LoiterSpeed, Look = target };
        }

        /// <summary>A new night: the grudge forgotten, back at his corner (unless dead).</summary>
        public void Reset()
        {
            if (State == States.Down) return;
            State = States.Idle;
            Grudge = false;
            lost = 0;
            PostIndex = 0;
        }
    }
}
