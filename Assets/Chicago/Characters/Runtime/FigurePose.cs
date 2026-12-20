using System;
using UnityEngine;

namespace Chicago.Characters
{
    public enum Held { None, Pistol, Thompson, Crate, Glass }

    /// <summary>The joints' angles for one moment, in degrees and in the baker's space (forward -Z), so its numbers can be used as they are.</summary>
    public sealed class FigurePose
    {
        public readonly Vector3[] Rot = new Vector3[16];
        public Vector3 HipsPos, RootPos, RootRot;
        /// <summary>How the baker turns a stiff skirt with the pose (only for DrapeMode.AsBaked).</summary>
        public Vector3 SkirtRot;
        public float SkirtScale = 1;
        public Held Held;

        public ref Vector3 this[FigureJoint j] => ref Rot[(int)j];

        public void Set(FigureJoint j, float x, float y, float z) => Rot[(int)j] = new Vector3(x, y, z);

        /// <summary>Between two poses (the angles are small enough to go straight). The result may be one of the two.</summary>
        public static void Blend(FigurePose a, FigurePose b, float t, FigurePose into)
        {
            for (int i = 0; i < a.Rot.Length; i++) into.Rot[i] = Vector3.Lerp(a.Rot[i], b.Rot[i], t);
            into.HipsPos = Vector3.Lerp(a.HipsPos, b.HipsPos, t);
            into.RootPos = Vector3.Lerp(a.RootPos, b.RootPos, t);
            into.RootRot = Vector3.Lerp(a.RootRot, b.RootRot, t);
            into.SkirtRot = Vector3.Lerp(a.SkirtRot, b.SkirtRot, t);
            into.SkirtScale = Mathf.Lerp(a.SkirtScale, b.SkirtScale, t);
            into.Held = t < .5f ? a.Held : b.Held;
        }
    }

    /// <summary>What poses have to know of the one who takes them.</summary>
    public struct PoseBody
    {
        public bool Woman, CarriesBag;
        public float HipY, SkirtLength;
        /// <summary>The right shoulder's joint, in the chest's space (the left one is its mirror).</summary>
        public Vector2 Shoulder;
        /// <summary>The middle of a crate carried before the trunk, in the same space.</summary>
        public Vector3 Crate;
    }

    /// <summary>
    /// The poses. Sheet() gives the game's baked frames exactly (FigureRig.Pose: standing, 8 steps, seated, the pistol, the
    /// Thompson, lying); the others are new: idle, running, standing up, turning, reaching, carrying, drinking.
    /// </summary>
    public static class Poses
    {
        const float Tau = Mathf.PI * 2;

        static (FigureJoint upper, FigureJoint lower, FigureJoint end) Arm(int side) => side < 0
            ? (FigureJoint.LeftUpperArm, FigureJoint.LeftForearm, FigureJoint.LeftHand) : (FigureJoint.RightUpperArm, FigureJoint.RightForearm, FigureJoint.RightHand);
        static (FigureJoint upper, FigureJoint lower, FigureJoint end) Leg(int side) => side < 0
            ? (FigureJoint.LeftThigh, FigureJoint.LeftShin, FigureJoint.LeftFoot) : (FigureJoint.RightThigh, FigureJoint.RightShin, FigureJoint.RightFoot);

        /// <summary>A cell of the game's sheets: kind "" (0 standing, 1 to 8 walking, 9 seated), "aim" and "tommy" (0, 1 to 8) or "down".</summary>
        public static void Sheet(FigurePose p, PoseBody b, string kind, int c)
        {
            bool walking = c is >= 1 and <= 8;
            float ph = walking ? Tau * (c - 1) / 8 : 0;
            Step(p, b, ph, walking ? 1 : 0);
            switch (kind)
            {
                case "": if (c == 9) Sit(p, b); break;
                case "aim": Aim(p, ph, walking ? 1 : 0); break;
                case "tommy": Thompson(p, ph); break;
                case "down": Lie(p); break;
                default: throw new ArgumentException($"unknown pose kind \"{kind}\"");
            }
        }

        /// <summary>Standing (w 0) or walking (w 1), at this point of the stride.</summary>
        public static void Step(FigurePose p, PoseBody b, float ph, float w)
        {
            bool skirted = b.Woman, walking = w > 0;
            p.RootPos = p.RootRot = Vector3.zero;
            p.Held = Held.None;
            p.Set(FigureJoint.Root, 0, 0, 0);
            p.Set(FigureJoint.Hips, 0, 0, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                var (thigh, shin, foot) = Leg(side);
                float q = ph + (side == 1 ? 0 : Mathf.PI), swing = Mathf.Sin(q) * 23 * w * (skirted ? .75f : 1), lift = Mathf.Max(0, -Mathf.Cos(q)) * w;
                p.Set(thigh, swing, 0, walking ? 0 : (skirted ? 1 : 4) * side);
                p.Set(shin, walking ? -(8 + lift * 34) : -3, 0, 0);
                p.Set(foot, swing * -.4f, 0, 0);
            }
            p.HipsPos = new Vector3(0, b.HipY - Mathf.Abs(Mathf.Sin(ph)) * .025f * w, 0);
            p.Set(FigureJoint.Chest, 4, Mathf.Sin(ph) * 7 * w, 0);
            p.SkirtScale = 1;
            p.SkirtRot = new Vector3(0, Mathf.Sin(ph) * -5 * w, skirted ? Mathf.Sin(ph) * 2 * w : 0);
            p.Set(FigureJoint.Head, 0, -p[FigureJoint.Chest].y * .6f, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                var (upper, lower, hand) = Arm(side);
                float swing = Mathf.Sin(ph + (side == 1 ? Mathf.PI : 0)) * 22 * w;
                p.Set(upper, swing, 0, (walking ? 4 : 6) * side);
                p.Set(lower, 18 + Mathf.Max(0, swing) * .7f, 0, 0);
                p.Set(hand, 0, 0, 0);
            }
            if (!b.CarriesBag) return;
            p.Set(FigureJoint.LeftUpperArm, -4, 0, -10);   // the bag held in the crook of the arm
            p.Set(FigureJoint.LeftForearm, 55, 0, 0);
        }

        public static void Aim(FigurePose p, float ph, float w)
        {
            p[FigureJoint.Chest].y = -14 + p[FigureJoint.Chest].y * .3f;
            p[FigureJoint.Head].y = 12;
            p.Set(FigureJoint.RightUpperArm, 88, -p[FigureJoint.Chest].y, 0);
            p.Set(FigureJoint.RightForearm, 4, 0, 0);
            p.Set(FigureJoint.LeftUpperArm, -6 + Mathf.Sin(ph) * 8 * w, 0, -8);
            p.Set(FigureJoint.LeftForearm, 30, 0, 0);
            p.Held = Held.Pistol;
        }

        public static void Thompson(FigurePose p, float ph)
        {
            p[FigureJoint.Chest].y = Mathf.Sin(ph) * 2;
            p[FigureJoint.Head].y = 0;
            p.Set(FigureJoint.RightUpperArm, 28, 0, 4);
            p.Set(FigureJoint.RightForearm, 62, 0, 0);
            p.Set(FigureJoint.LeftUpperArm, 55, 0, -12);
            p.Set(FigureJoint.LeftForearm, 38, 25, 0);
            p.Held = Held.Thompson;
        }

        /// <summary>On a chair: the hips at the chair, the thighs forward, the shins down.</summary>
        public static void Sit(FigurePose p, PoseBody b)
        {
            p.HipsPos = new Vector3(0, .47f, 0);
            p.Set(FigureJoint.Chest, -3, 0, 0);
            p.Set(FigureJoint.Head, 4, 0, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                var (thigh, shin, foot) = Leg(side);
                var (upper, lower, _) = Arm(side);
                p.Set(thigh, 86, 0, 5 * side);
                p.Set(shin, -88, 0, 0);
                p.Set(foot, 0, 0, 0);
                p.Set(upper, 26, 0, 8 * side);
                p.Set(lower, 48, 0, 0);
            }
            p.SkirtRot = new Vector3(74, 0, 0);
            p.SkirtScale = b.SkirtLength > .5f ? b.Woman ? .72f : .55f : .9f;
            p.Held = Held.None;
        }

        public static void Lie(FigurePose p)
        {
            p.RootRot = new Vector3(-90, 0, 0);
            p.RootPos = new Vector3(0, .14f, .88f);
            for (int side = -1; side <= 1; side += 2)
            {
                var (thigh, shin, _) = Leg(side);
                var (upper, lower, _) = Arm(side);
                p.Set(thigh, 4, 0, 8 * side);
                p.Set(shin, side == 1 ? -10 : -35, 0, 0);
                p.Set(upper, 10, 0, (side == 1 ? 70 : 25) * side);
                p.Set(lower, 30, 0, 0);
            }
            p.Set(FigureJoint.Head, 0, 25, 0);
            p.Set(FigureJoint.Chest, 0, 0, 4);
            p.Held = Held.None;
        }

        // ------------------------------------------------------------------ beyond the sheets

        static float Bend(FigurePose p, FigureJoint thigh) => (p[thigh].x + p[thigh + 1].x) * Mathf.Deg2Rad;

        /// <summary>How far forward of the hips the feet are.</summary>
        static float Reach(FigurePose p, PoseBody b) =>
            b.HipY * (.5f * Mathf.Sin(p[FigureJoint.LeftThigh].x * Mathf.Deg2Rad) + .47f * Mathf.Sin(Bend(p, FigureJoint.LeftThigh)));

        /// <summary>The hips as high as puts the lower foot on the floor, where it is when standing.</summary>
        public static void Plant(FigurePose p, PoseBody b)
        {
            float Down(FigureJoint t) => .5f * Mathf.Cos(p[t].x * Mathf.Deg2Rad) + .47f * Mathf.Cos(Bend(p, t));
            p.HipsPos = new Vector3(0, b.HipY * (Mathf.Max(Down(FigureJoint.LeftThigh), Down(FigureJoint.RightThigh)) + .03f), 0);
        }

        public static void Idle(FigurePose p, PoseBody b, float t)
        {
            Step(p, b, 0, 0);
            float breath = Mathf.Sin(t * 1.7f);
            p[FigureJoint.Chest].x += breath * .9f;
            p[FigureJoint.Chest].y += Mathf.Sin(t * .6f) * 2.5f;
            p[FigureJoint.Head].y += Mathf.Sin(t * .43f) * 12;
            p[FigureJoint.LeftUpperArm].z -= breath * .8f;
            p[FigureJoint.RightUpperArm].z += breath * .8f;
        }

        public static void Run(FigurePose p, PoseBody b, float ph)
        {
            Step(p, b, ph, 1);
            float reach = b.Woman ? .72f : 1;
            for (int side = -1; side <= 1; side += 2)
            {
                var (thigh, shin, foot) = Leg(side);
                var (upper, lower, _) = Arm(side);
                float q = ph + (side == 1 ? 0 : Mathf.PI), swing = Mathf.Sin(q) * 40 * reach + 8, lift = Mathf.Max(0, -Mathf.Cos(q));
                p.Set(thigh, swing, 0, 0);
                p.Set(shin, -(14 + lift * 72 * reach), 0, 0);
                p.Set(foot, swing * -.3f, 0, 0);
                if (side < 0 && b.CarriesBag) continue;
                float arm = Mathf.Sin(ph + (side == 1 ? Mathf.PI : 0)) * 38;
                p.Set(upper, arm, 0, 6 * side);
                p.Set(lower, 78 + arm * .3f, 0, 0);
            }
            Plant(p, b);
            p.Set(FigureJoint.Chest, -11, Mathf.Sin(ph) * 10, 0);   // leaning into it
            p.Set(FigureJoint.Head, 6, -p[FigureJoint.Chest].y * .7f, 0);
        }

        /// <summary>From the chair (0) to the feet (1), the trunk leaning forward on the way. a and c are used to work in.</summary>
        public static void StandUp(FigurePose p, PoseBody b, float t, FigurePose a, FigurePose c)
        {
            Step(a, b, 0, 0);
            Sit(a, b);
            Step(c, b, 0, 0);
            FigurePose.Blend(a, c, Mathf.SmoothStep(0, 1, t), p);
            float lean = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
            p[FigureJoint.Chest].x -= 32 * lean;
            p[FigureJoint.Head].x += 18 * lean;
            Plant(p, b);
            p.HipsPos.z = -(Reach(a, b) - Reach(p, b));   // the feet stay where they were before the chair
        }

        /// <summary>On the spot, small steps; the head goes first.</summary>
        public static void Turn(FigurePose p, PoseBody b, float ph, float way)
        {
            Step(p, b, ph, .35f);
            p[FigureJoint.Head].y = -24 * way;
            p[FigureJoint.Chest].y = -9 * way;
        }

        /// <summary>The right arm out to a shelf or a door: 0 at rest, 1 there.</summary>
        public static void ReachOut(FigurePose p, PoseBody b, float k)
        {
            Step(p, b, 0, 0);
            k = Mathf.SmoothStep(0, 1, k);
            p[FigureJoint.RightUpperArm] = Vector3.Lerp(p[FigureJoint.RightUpperArm], new Vector3(112, 0, 6), k);
            p[FigureJoint.RightForearm] = Vector3.Lerp(p[FigureJoint.RightForearm], new Vector3(8, 0, 0), k);
            p[FigureJoint.Chest] = Vector3.Lerp(p[FigureJoint.Chest], new Vector3(-7, 12, 0), k);
            p[FigureJoint.Head] = Vector3.Lerp(p[FigureJoint.Head], new Vector3(10, -8, 0), k);
            p[FigureJoint.LeftUpperArm].x -= 10 * k;
        }

        /// <summary>A crate in both arms, standing or walking.</summary>
        public static void Carry(FigurePose p, PoseBody b, float ph, float w)
        {
            b.CarriesBag = false;
            Step(p, b, ph, w);
            for (int side = -1; side <= 1; side += 2)
            {
                // a hand flat on each side, the elbows out, so that the forearms pass beside it
                Put(p, b, side, b.Crate + new Vector3((CrateHalf.x + .035f) * side, -.02f, .03f), new Vector3(.9f * side, -.6f, -.5f));
            }
            p.Set(FigureJoint.Chest, 7, Mathf.Sin(ph) * 2 * w, 0);
            p.Set(FigureJoint.Head, 0, 0, 0);
            p.Held = Held.Crate;
        }

        public static readonly Vector3 CrateHalf = new(.2f, .12f, .14f);
        public static Vector3 CrateAt(Measures m) => new(0, .08f, m.TrunkBottom * m.Depth + .2f);

        /// <summary>Where the Thompson is in the chest's space (Unity's: forward +Z) when it is held in the hands.</summary>
        public static Vector3 GunAt(PoseBody b) => new(.08f, b.Shoulder.y - .25f, .23f);

        /// <summary>
        /// The Thompson with both hands on it. The baker's own pose (Thompson) holds the arms straight out beside the gun, which only
        /// looks right from above; the sheets keep it, the living figures take this one.
        /// </summary>
        public static void HoldThompson(FigurePose p, PoseBody b, float ph)
        {
            Thompson(p, ph);
            Vector3 gun = GunAt(b);
            Put(p, b, 1, gun + new Vector3(.02f, -.02f, -.06f), new Vector3(.6f, -.5f, -.8f));
            Put(p, b, -1, gun + new Vector3(-.03f, -.03f, .19f), new Vector3(-.6f, -1, 0));
        }

        /// <summary>The middle of a hand from its wrist.</summary>
        public const float Palm = .05f;

        /// <summary>Bends an arm so that the middle of its hand is at a point of the chest's space, the elbow towards a side. Too far: as far as it reaches.</summary>
        static void Put(FigurePose p, PoseBody b, int side, Vector3 at, Vector3 elbowTo)
        {
            const float upper = Measures.UpperArm, lower = Measures.Forearm + Palm;
            var shoulder = new Vector3(b.Shoulder.x * side, b.Shoulder.y, 0);
            Vector3 to = at - shoulder, way = to.normalized;
            float far = Mathf.Clamp(to.magnitude, Mathf.Abs(upper - lower) + .01f, upper + lower - .002f);
            float along = (upper * upper - lower * lower + far * far) / (2 * far), off = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector3 elbow = way * along + Vector3.ProjectOnPlane(elbowTo, way).normalized * off, fore = way * far - elbow;
            // an arm hangs along -Y; its front (+Z) stays on the inside of the bend
            Quaternion Along(Vector3 d) => Quaternion.LookRotation(Vector3.ProjectOnPlane(way * far - elbow * 2, d), -d);
            Quaternion u = Along(elbow), f = Along(fore);
            var (a, c, end) = Arm(side);
            p[a] = Angles(u);
            p[c] = Angles(Quaternion.Inverse(u) * f);
            p[end] = Vector3.zero;
        }

        /// <summary>A rotation as the pose has it (Baker.Rotation the other way round).</summary>
        static Vector3 Angles(Quaternion q)
        {
            Vector3 e = q.eulerAngles;
            return new Vector3(-Mathf.DeltaAngle(0, e.x), -Mathf.DeltaAngle(0, e.y), Mathf.DeltaAngle(0, e.z));
        }

        /// <summary>A glass in the right hand, lifted now and then.</summary>
        public static void Drink(FigurePose p, PoseBody b, float t)
        {
            Idle(p, b, t);
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(t * 1.3f) * 2.5f - 1));
            p[FigureJoint.RightUpperArm] = Vector3.Lerp(new Vector3(22, 0, 5), new Vector3(58, 0, 2), k);
            p[FigureJoint.RightForearm] = Vector3.Lerp(new Vector3(72, 0, 0), new Vector3(112, 0, -12), k);
            p[FigureJoint.Head].x += 9 * k;
            p.Held = Held.Glass;
        }
    }
}
