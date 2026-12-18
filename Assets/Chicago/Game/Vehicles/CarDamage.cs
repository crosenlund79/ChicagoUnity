using System;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// A car's damage, as the original keeps it (CarWreckage and the layered sedan, ported): four zones - front, rear,
    /// left, right - each a number that only grows; a zone reaches levels 1, 2, 3 at 0.2, 0.5 and 0.85. The car is
    /// damaged, wrecked, then totalled when a zone is crushed (3) or the zones add up to 2.4. A crash's closing speed
    /// sets the blow (under 45 px/s a bump), a bullet is 0.05 to the panel it strikes. A totalled car's engine dies:
    /// it coasts to a halt under growing drag and stays where it stops.
    /// The original gave this to its layered sedans; here every vehicle keeps it, the sedans show it part by part.
    /// </summary>
    public class CarDamage
    {
        public const int Front = 0, Rear = 1, Left = 2, Right = 3;
        public const int Intact = 0, Damaged = 1, Wrecked = 2, Totalled = 3;
        public static readonly string[] ZoneNames = { "front", "rear", "left", "right" };
        public static readonly string[] StageNames = { "intact", "damaged", "wrecked", "totalled" };

        const float TotalLimit = 2.4f, Most = 1.2f;
        static readonly float[] LevelAt = { .2f, .5f, .85f };
        // CarWreckage (the sandbox's numbers)
        const float MinImpact = 45f, PerSpeed = .0021f, MaxBlow = .7f, BulletBlow = .05f;
        const float DeadDragStart = .15f, DeadDragGrowth = .55f, DeadDragMax = 2.5f, Stopped = 3f, FailureSteerSpeed = 160f;

        public readonly float[] Amount = new float[4];
        public readonly int[] Level = new int[4];
        public int Stage { get; private set; }
        /// <summary>Totalled: no power. Disabled: it has rolled to a stop as well.</summary>
        public bool EngineDead { get; private set; }
        /// <summary>U008: how far the firemen have got with its fire, 0 to 1 (out).</summary>
        public float Doused;
        public bool Disabled { get; private set; }
        public float DeadTime { get; private set; }
        /// <summary>How much the wheel still turns a dead car (it matters less as it slows).</summary>
        public float FailureSteer { get; private set; } = 1f;
        /// <summary>Seconds since it was last hurt (the flash of a blow).</summary>
        public float SinceHit { get; private set; } = 999f;
        /// <summary>A blow landed: the zone, and whether it was the one that totalled the car.</summary>
        public event Action<int, bool> Struck;
        public event Action Failed;

        public bool Any { get { foreach (var a in Amount) if (a > 0) return true; return false; } }
        public float Total { get { float t = 0; foreach (var a in Amount) t += a; return t; } }

        /// <summary>The zone a direction points at in the car's own frame (+x ahead, -y its left).</summary>
        public static int ZoneOf(Vector2 local) => Mathf.Abs(local.x) >= Mathf.Abs(local.y) ? (local.x > 0 ? Front : Rear) : (local.y < 0 ? Left : Right);
        public static int ZoneTowards(Vector2 world, float heading) => ZoneOf(MapMath.Rotate(world, -heading));

        /// <summary>A crash at this closing speed into this zone (speeds in the original's units: the larger cars go faster).</summary>
        public void Blow(int zone, float impact)
        {
            impact /= Widening.Speed;
            if (impact < MinImpact) return;
            Hit(zone, Mathf.Min((impact - MinImpact) * PerSpeed + .08f, MaxBlow));
        }

        public void Shoot(int zone) => Hit(zone, BulletBlow);

        public void Hit(int zone, float amount)
        {
            if (amount <= 0 || zone < 0 || zone > 3) return;
            int before = Stage;
            Amount[zone] = Mathf.Min(Amount[zone] + amount, Most);
            Compute();
            SinceHit = 0;
            Struck?.Invoke(zone, before < Totalled && Stage == Totalled);
            Check();
        }

        void Compute()
        {
            int worst = 0;
            float total = 0;
            for (int z = 0; z < 4; z++)
            {
                int n = 0;
                foreach (float t in LevelAt) if (Amount[z] >= t) n++;
                Level[z] = n;
                worst = Mathf.Max(worst, n);
                total += Amount[z];
            }
            Stage = worst >= 3 || total >= TotalLimit ? Totalled : Mathf.Min(worst, Wrecked);
        }

        void Check()
        {
            if (Stage != Totalled || EngineDead) return;
            EngineDead = true;
            DeadTime = 0;
            Disabled = false;
            Failed?.Invoke();
        }

        /// <summary>As saved: a totalled car stands dead where it was left.</summary>
        public void Set(float[] saved)
        {
            Repair();
            if (saved == null) return;
            for (int z = 0; z < 4 && z < saved.Length; z++) Amount[z] = Mathf.Clamp(saved[z], 0, Most);
            Compute();
            if (Stage == Totalled) { EngineDead = Disabled = true; DeadTime = 10f; FailureSteer = 0; }
        }

        public float[] Save() => Any ? (float[])Amount.Clone() : null;

        public void Repair()
        {
            Array.Clear(Amount, 0, 4);
            Array.Clear(Level, 0, 4);
            Stage = Intact;
            EngineDead = Disabled = false;
            DeadTime = 0;
            Doused = 0;
            FailureSteer = 1f;
            SinceHit = 999f;
        }

        /// <summary>Vehicle failure: no power; the car keeps its momentum, drag builds as it rolls, the wheel matters less as it slows.</summary>
        public void Tick(CarModel model, float dt)
        {
            SinceHit = Mathf.Min(SinceHit + dt, 999f);
            if (!EngineDead) return;
            DeadTime += dt;
            float speed = model.Velocity.magnitude;
            FailureSteer = Mathf.Clamp01(speed / (FailureSteerSpeed * Widening.Speed));
            if (Disabled) return;
            model.Velocity *= Mathf.Exp(-Mathf.Min(DeadDragStart + DeadDragGrowth * DeadTime, DeadDragMax) * dt);
            if (speed < Stopped && DeadTime > .3f)
            {
                model.Velocity = Vector2.zero;
                model.YawRate = 0;
                Disabled = true;
            }
        }

        /// <summary>The tail lamps sit on the rear wings.</summary>
        public bool TailLamps => Level[Rear] < 2;
        /// <summary>The headlamps give light until the front is wrecked (the left falls off then, the right hangs smashed).</summary>
        public bool Headlamps => Level[Front] < 2;
    }
}
