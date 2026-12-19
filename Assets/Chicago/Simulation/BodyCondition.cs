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

        /// <summary>U010.5: nothing hurts him (the developer tools; never saved).</summary>
        public bool Safe;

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

        public void Hurt(string region, float amount)
        {
            if (Safe) return;
            int a = Mathf.Max(0, Mathf.RoundToInt(amount));
            if (a > 0) Dressed = false;
            Damage[region] = Mathf.Min(100, Damage[region] + a);
        }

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

        /// <summary>Dressed in a hurry after going down (the original's patch_up): everything back to a graze at most.</summary>
        public void PatchUp()
        {
            foreach (var r in Regions) Damage[r] = Mathf.Min(Damage[r], WoundedAt - 1);
            Dressed = IsHurt;
        }

        // ------------------------------------------------------------------ U004: treatment, from the original's body_condition.gd

        public static readonly string[] Order = { "head", "torso", "right_arm", "left_arm", "right_leg", "left_leg" };
        public static readonly Dictionary<string, string> Names = new()
        {
            ["head"] = "Head", ["torso"] = "Body", ["left_arm"] = "Left arm", ["right_arm"] = "Right arm", ["left_leg"] = "Left leg", ["right_leg"] = "Right leg"
        };
        public static string Label(int level) => new[] { "fine", "grazed", "wounded", "badly hurt" }[level];
        const int WoundedAt = 40, Visit = 200;
        static readonly int[] Price = { 0, 150, 400, 800 };

        /// <summary>Dressed in a hurry after going down; cleared by proper treatment, a night's sleep or a fresh wound.</summary>
        public bool Dressed;
        /// <summary>U004: nights a wound has gone without the Doc (the save keeps it with the damage).</summary>
        public int Untreated;

        /// <summary>What Doc Pettibone charges to patch all of it up (cents): a visit, and each region by how bad it is.</summary>
        public int TreatmentPrice()
        {
            if (!IsHurt) return 0;
            int cents = Visit;
            foreach (var r in Regions) cents += Price[Level(r)];
            return cents;
        }

        /// <summary>U004: only the wounds closed (each back to a graze), the scrapes left to a night's sleep: the visit and the difference.</summary>
        public int WorstPrice()
        {
            if (Worst < Wounded) return 0;
            int cents = Visit;
            foreach (var r in Regions) if (Level(r) >= Wounded) cents += Price[Level(r)] - Price[Hurt1];
            return cents;
        }

        public void TreatWorst()
        {
            foreach (var r in Regions) if (Level(r) >= Wounded) Damage[r] = WoundedAt - 1;
            Dressed = false;
            Untreated = 0;
        }

        /// <summary>Patched up properly: good as new.</summary>
        public void Treat() { HealAll(); Dressed = false; Untreated = 0; }

        /// <summary>
        /// A night's sleep (the original's rest): grazes heal, wounds stay until someone treats them. U004: a wound left a
        /// night goes a little bad (it never turns critical by itself); the Doc's price follows how bad it is.
        /// </summary>
        public List<string> Rest()
        {
            var worse = new List<string>();
            Dressed = false;
            bool wounded = false;
            foreach (var r in Regions)
            {
                if (Damage[r] < WoundedAt) { Damage[r] = 0; continue; }
                wounded = true;
                int was = Damage[r];
                Damage[r] = Mathf.Min(Mathf.Max(was, Mathf.Min(was + 8, 70)), 100);
                if (Damage[r] > was) worse.Add(r);
            }
            Untreated = wounded ? Untreated + 1 : 0;
            return worse;
        }

        /// <summary>What his wounds do to him, in words (the original's status screen).</summary>
        public List<string> Effects()
        {
            var o = new List<string>();
            if (!IsHurt) { o.Add("Not a scratch on him."); return o; }
            float f = SpeedFactor;
            if (f < .999f) o.Add($"Limping: walks at {Mathf.RoundToInt(f * 100)}% of his pace.");
            if (AimSpread > 0) o.Add("Unsteady gun hand: his shots wander.");
            if (Level("head") >= Wounded) o.Add("His head swims when he stands up too fast.");
            if (Worst >= Wounded)
            {
                o.Add("Wounds don't heal by themselves. Doc Pettibone");
                o.Add("on Pruitt Street patches up anything, for cash.");
                if (Untreated > 0) o.Add(Untreated == 1 ? "A night without the Doc: it's starting to go bad." : $"{Untreated} nights without the Doc: it's going bad.");
            }
            else
            {
                if (Dressed) o.Add("Dressed in a hurry after going down.");
                o.Add("Grazes heal with a day's sleep - or Doc");
                o.Add("Pettibone treats them now, for cash.");
            }
            return o;
        }

        public float SpeedFactor => Mathf.Max(1f - LegPenalty[Level("left_leg")] - LegPenalty[Level("right_leg")], .45f);
        public float AimSpread => RightArmSpread[Level("right_arm")] + LeftArmSpread[Level("left_arm")];
    }
}
