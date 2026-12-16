using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>Where a person is hurt, 0 to 100 per region.</summary>
    public class BodyCondition
    {
        static readonly string[] Regions = { "head", "torso", "left_arm", "right_arm", "left_leg", "right_leg" };
        static readonly float[] LegPenalty = { 0, 0, .2f, .35f }, RightArmSpread = { 0, 0, 3, 6 }, LeftArmSpread = { 0, 0, 1, 2 };

        public Dictionary<string, int> Damage = new();

        public BodyCondition() => HealAll();
        public void HealAll() { foreach (var r in Regions) Damage[r] = 0; }

        public void CopyFrom(BodyCondition other) { foreach (var r in Regions) Damage[r] = other.Damage[r]; }

        /// <summary>The region a round strikes: side is its offset to the person's right, u a steady roll 0..1.</summary>
        public static string RegionFor(float side, float u)
        {
            bool right = side > 0;
            if (u < .12f) return "head";
            if (u < .55f) return "torso";
            if (u < .8f) return right ? "right_arm" : "left_arm";
            return right ? "right_leg" : "left_leg";
        }

        public void Hurt(string region, float amount) => Damage[region] = Mathf.Min(100, Damage[region] + Mathf.Max(0, Mathf.RoundToInt(amount)));

        public void Shoot(string region, float u)
        {
            float m = region == "head" ? 1.7f : region == "torso" ? 1f : .9f;
            Hurt(region, 46f * m * (.85f + .3f * u));
        }

        public void StruckByCar(float impact, bool right)
        {
            float k = Mathf.Clamp((impact - 70f) / 230f, 0, 1.4f);
            Hurt(right ? "right_leg" : "left_leg", 22 + 66 * k);
            Hurt(right ? "left_leg" : "right_leg", 8 + 40 * k);
            Hurt("torso", 6 + 88 * k);
            if (k <= .75f) return;
            Hurt("head", 60f * (k - .75f) / .65f * 1.4f);
            Hurt(right ? "right_arm" : "left_arm", 30 * k);
        }

        public int Total { get { int t = 0; foreach (var v in Damage.Values) t += v; return t; } }
        public bool IsFatal => Damage["head"] >= 75 || Damage["torso"] >= 90 || Total >= 200;

        public const int Fine = 0, Hurt1 = 1, Wounded = 2, Critical = 3;
        public int Level(string region) { int d = Damage[region]; return d >= 75 ? 3 : d >= 40 ? 2 : d >= 1 ? 1 : 0; }
        /// <summary>The worst level anywhere on the body.</summary>
        public int Worst { get { int w = 0; foreach (var r in Regions) w = Mathf.Max(w, Level(r)); return w; } }
        public bool IsHurt => Total > 0;

        /// <summary>Dressed in a hurry after going down (the original's patch_up): alive and on his feet, still sore.</summary>
        public void PatchUp()
        {
            foreach (var r in Regions) Damage[r] = Mathf.Min(Damage[r], r == "head" ? 45 : r == "torso" ? 55 : 60);
        }

        public float SpeedFactor => Mathf.Max(1f - LegPenalty[Level("left_leg")] - LegPenalty[Level("right_leg")], .45f);
        public float AimSpread => RightArmSpread[Level("right_arm")] + LeftArmSpread[Level("left_arm")];
    }
}
