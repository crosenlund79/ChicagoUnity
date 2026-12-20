using System;
using UnityEngine;

namespace Chicago.Characters
{
    public enum Movement
    {
        Idle, Walking, Running, Sitting, StandingUp, Turning, Reaching, Carrying, CarryingAndWalking, Drinking,
        Aiming, AimingAndWalking, Thompson, ThompsonAndWalking, Lying
    }

    /// <summary>Plays a motion on a ModularCharacter. A change of motion is blended over a fifth of a second.</summary>
    [RequireComponent(typeof(ModularCharacter))]
    public class FigureMotion : MonoBehaviour
    {
        public Movement motion = Movement.Idle;
        [Range(0, 2)] public float speed = 1;
        public bool paused;
        [Tooltip("Seconds into the motion")] public float time;

        readonly FigurePose from = new(), next = new(), shown = new(), a = new(), b = new();
        ModularCharacter who;
        Movement playing;
        float blend = 1;

        public static bool UsesChair(Movement m) => m is Movement.Sitting or Movement.StandingUp;

        void Awake() => who = GetComponent<ModularCharacter>();

        void LateUpdate()
        {
            if (who == null || who.Measures == null) return;
            if (!paused) time += Time.deltaTime * speed;
            if (motion != playing)
            {
                FigurePose.Blend(shown, shown, 0, from);   // from how they stand now
                playing = motion;
                blend = 0;
            }
            Evaluate(who, motion, time, next, a, b);
            blend = Mathf.Min(1, blend + Time.deltaTime / .2f);
            if (blend >= 1) FigurePose.Blend(next, next, 0, shown);
            else FigurePose.Blend(from, next, Mathf.SmoothStep(0, 1, blend), shown);
            who.SetPose(shown);
            if (motion == Movement.Turning && !paused) transform.Rotate(0, 70 * speed * Time.deltaTime, 0);
        }

        /// <summary>Straight to this motion at this moment, without blending (for pictures and checks).</summary>
        public void Snap(Movement m, float at)
        {
            if (who == null) who = GetComponent<ModularCharacter>();
            motion = playing = m;
            time = at;
            blend = 1;
            Evaluate(who, m, at, shown, a, b);
            who.SetPose(shown);
        }

        /// <summary>The pose of a motion at a moment. a and b are used to work in.</summary>
        public static void Evaluate(ModularCharacter who, Movement m, float t, FigurePose p, FigurePose a, FigurePose b)
        {
            var body = who.PoseBody;
            float walk = t * Mathf.PI * 2 / 1.05f, run = t * Mathf.PI * 2 / .68f;
            switch (m)
            {
                case Movement.Idle: Poses.Idle(p, body, t); break;
                case Movement.Walking: Poses.Step(p, body, walk, 1); break;
                case Movement.Running: Poses.Run(p, body, run); break;
                case Movement.Sitting:
                    Poses.Sheet(p, body, "", 9);
                    Poses.Plant(p, body);
                    p[FigureJoint.Head].y = Mathf.Sin(t * .5f) * 14;
                    break;
                case Movement.StandingUp:
                {
                    // up, a moment on the feet, down again
                    float c = Mathf.Repeat(t, 4.4f);
                    Poses.StandUp(p, body, c < .7f ? 0 : c < 1.9f ? (c - .7f) / 1.2f : c < 2.9f ? 1 : c < 4.1f ? 1 - (c - 2.9f) / 1.2f : 0, a, b);
                    break;
                }
                case Movement.Turning: Poses.Turn(p, body, walk, 1); break;
                case Movement.Reaching: Poses.ReachOut(p, body, Mathf.Clamp01(Mathf.Sin(t * 1.5f) * 1.6f + .4f)); break;
                case Movement.Carrying: Poses.Carry(p, body, 0, 0); break;
                case Movement.CarryingAndWalking: Poses.Carry(p, body, walk, 1); break;
                case Movement.Drinking: Poses.Drink(p, body, t); break;
                case Movement.Aiming: Poses.Sheet(p, body, "aim", 0); break;
                case Movement.AimingAndWalking:
                    Poses.Step(p, body, walk, 1);
                    Poses.Aim(p, walk, 1);
                    break;
                case Movement.Thompson:
                    Poses.Step(p, body, 0, 0);
                    Poses.HoldThompson(p, body, 0);
                    break;
                case Movement.ThompsonAndWalking:
                    Poses.Step(p, body, walk, 1);
                    Poses.HoldThompson(p, body, walk);
                    break;
                case Movement.Lying: Poses.Sheet(p, body, "down", 0); break;
                default: throw new ArgumentOutOfRangeException(nameof(m));
            }
        }
    }
}
