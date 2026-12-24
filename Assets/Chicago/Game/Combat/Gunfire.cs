using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Rounds in the air, what stops them, and the flash, tracers, sparks and dust.</summary>
    public class Gunfire
    {
        struct Round { public Vector2 Pos, Dir; public float Speed, Left; public Person Shooter; public Car Vehicle; }
        struct Puff { public Vector2 Pos; public float Age, Rot; public bool Spark; }

        const float FlashTime = .07f;
        readonly List<Round> rounds = new();
        readonly List<Puff> puffs = new();
        readonly RaycastHit2D[] hits = new RaycastHit2D[24];
        readonly System.Random rng = new(1932);
        readonly DynamicQuads tracers, flashes, sparks, dust;
        readonly Sounds sounds;
        Vector2 flashAt;
        float flashRot, flash;
        public event Action<Vector2, float> Shot;
        /// <summary>Somebody fired: who, from where, and from which car if any (the incident record listens).</summary>
        public event Action<Person, Vector2, Car> Fired;
        /// <summary>A round struck: whose, what (a Person, a Car, or null for the street), where.</summary>
        public event Action<Person, object, Vector2> Struck;
        /// <summary>A round through a car's side: the car, the side (true: its left, the driver's), where, which way, whose.</summary>
        public event Action<Car, bool, Vector2, Vector2, Person> Occupant;

        public Gunfire(Transform parent, Sounds sounds)
        {
            this.sounds = sounds;
            int order = Z.Order(Z.Steam + 1, 5);
            tracers = new DynamicQuads(parent, "Tracers", Art.World("fx/tracer", Lit.Unlit, additive: true), order);
            flashes = new DynamicQuads(parent, "Muzzle flash", Art.World("fx/muzzle_flash", Lit.Unlit, additive: true), order);
            sparks = new DynamicQuads(parent, "Sparks", Art.World("fx/spark", Lit.Unlit, additive: true), order + 1);
            dust = new DynamicQuads(parent, "Dust", Art.World("fx/impact_dust", Lit.Street), order + 1);
        }

        public int InTheAir => rounds.Count;
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Fire(Person shooter, Vector2 aim)
        {
            var rules = shooter.Gun.Rules;
            Vector2 muzzle = shooter.Pos + MapMath.Rotate(rules.Muzzle, shooter.Facing), dir = aim - muzzle;
            if ((aim - shooter.Pos).magnitude < rules.Muzzle.magnitude + 4f || dir.magnitude < 1f) dir = MapMath.FromAngle(shooter.Facing);
            Launch(shooter, shooter.Pos, muzzle, dir, rules.spread_degrees + shooter.Gun.Kick + shooter.Condition.AimSpread, null);
        }

        /// <summary>
        /// A shot out of a car's window (U002.5): the muzzle at the window, the round flying clear of the car it leaves,
        /// the spread the moving car adds on top of the gun's own.
        /// </summary>
        public void FireFrom(Person shooter, Car vehicle, Vector2 muzzle, Vector2 aim, float extraSpreadDegrees)
        {
            var rules = shooter.Gun.Rules;
            Vector2 dir = aim - muzzle;
            if (dir.magnitude < 1f) dir = MapMath.FromAngle(vehicle.Heading);
            Launch(shooter, vehicle.Pos, muzzle, dir, rules.spread_degrees + shooter.Gun.Kick + shooter.Condition.AimSpread + extraSpreadDegrees, vehicle);
        }

        void Launch(Person shooter, Vector2 body, Vector2 muzzle, Vector2 dir, float spreadDegrees, Car vehicle)
        {
            var rules = shooter.Gun.Rules;
            float spread = spreadDegrees * Mathf.Deg2Rad;
            dir = MapMath.Rotate(dir.normalized, R(-spread, spread));
            flashAt = muzzle;
            flashRot = MapMath.Angle(dir);
            flash = FlashTime;
            sounds.PlayAt(rules.sound, muzzle, 2f, 1f, 3400f);
            Vector2 beside = body + MapMath.Orthogonal(dir.normalized) * 10f;
            if (vehicle == null) sounds.Later(R(.38f, .5f), () => sounds.PlayAt("weapons/casing", beside, -13f, 1f, 380f, up: .1f));
            Shot?.Invoke(muzzle, rules.noise_radius);
            Fired?.Invoke(shooter, muzzle, vehicle);
            // the barrel itself pushed into a wall: the round goes into the wall
            if (First(body, muzzle, shooter, vehicle, PhysicsLayers.WorldMask, out var blocked)) Strike(blocked, dir, shooter);
            else rounds.Add(new Round { Pos = muzzle, Dir = dir, Speed = rules.bullet_speed, Left = rules.bullet_range, Shooter = shooter, Vehicle = vehicle });
        }

        bool First(Vector2 from, Vector2 to, Person shooter, Car vehicle, int mask, out RaycastHit2D best)
        {
            best = default;
            int n = Physics2D.Linecast(Map.ToUnity(from), Map.ToUnity(to), Motion.Filter(mask), hits);
            float d = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= d) continue;
                object owner = ActorLink.OwnerOf(hits[i].collider);
                if (owner == shooter || (vehicle != null && owner == vehicle)) continue;
                d = hits[i].distance;
                best = hits[i];
            }
            return d < float.MaxValue;
        }

        public void Tick(float dt)
        {
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                var r = rounds[i];
                float travel = Mathf.Min(r.Speed * dt, r.Left);
                Vector2 to = r.Pos + r.Dir * travel;
                if (First(r.Pos, to, r.Shooter, r.Vehicle, PhysicsLayers.All, out var hit)) { Strike(hit, r.Dir, r.Shooter); rounds.RemoveAt(i); continue; }
                r.Pos = to;
                r.Left -= travel;
                if (r.Left <= 0) rounds.RemoveAt(i);
                else rounds[i] = r;
            }
        }

        void Strike(RaycastHit2D hit, Vector2 dir, Person shooter)
        {
            Vector2 at = Map.FromUnity(hit.point), normal = new(hit.normal.x, -hit.normal.y);
            object owner = ActorLink.OwnerOf(hit.collider);
            if (owner is Person person)
            {
                person.HitByBullet(at, dir);
                Struck?.Invoke(shooter, person, at);
                sounds.PlayAt("weapons/bullet_body", at, -3f, 1f, 900f);
                return;
            }
            puffs.Add(new Puff { Pos = at + normal * 2f, Spark = true, Rot = R(0, 6.28f) });
            if (owner is Car car)
            {
                car.HitByBullet(at, dir);
                Struck?.Invoke(shooter, car, at);
                // through a door or a side window: now and then the round finds whoever sits on that side
                Vector2 local = MapMath.Rotate(at - car.Pos, -car.Heading);
                if (Mathf.Abs(local.x) < car.Type.size.x * .3f && Mathf.Abs(local.y) > car.Type.size.y * .3f && rng.NextDouble() < .3) Occupant?.Invoke(car, local.y < 0, at, dir, shooter);
                sounds.PlayAt("weapons/bullet_metal", at, -4f, 1f, 1300f);
                return;
            }
            Struck?.Invoke(shooter, null, at);
            puffs.Add(new Puff { Pos = at + normal * 6f, Rot = MapMath.Angle(normal) });
            sounds.PlayAt("weapons/bullet_impact", at, -4f, 1f, 1300f);
            if (rng.Next(3) == 0) sounds.PlayAt("weapons/ricochet", at, -9f, 1f, 1300f);
        }

        public void Draw(LightField light, float dt)
        {
            Vector2 tracer = Art.Size("fx/tracer"), muzzle = Art.Size("fx/muzzle_flash");
            foreach (var r in rounds)
                tracers.Add(r.Pos + r.Dir * (r.Speed * MapMath.Step * Game.Between - tracer.x * .5f), tracer, MapMath.Angle(r.Dir), Color.white);
            if (flash > 0)
            {
                float k = Mathf.Max(flash / FlashTime, .6f);
                flashes.Add(flashAt + MapMath.FromAngle(flashRot) * muzzle.x * .5f, muzzle, flashRot, new Color(1, 1, 1, k));
                light.Add(flashAt + MapMath.FromAngle(flashRot) * 10f, 190f, new Color(1, .82f, .5f), 2.4f * k);
                flash -= dt;
            }
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.Age += dt;
                float t = p.Age / (p.Spark ? .18f : .55f);
                if (t >= 1f) { puffs.RemoveAt(i); continue; }
                puffs[i] = p;
                if (p.Spark) sparks.Add(p.Pos, Vector2.one * (12f * (1f + .4f * t)), p.Rot, new Color(1, 1, 1, 1f - t));
                else dust.Add(p.Pos, Vector2.one * (22f * (1f + 1.2f * t)), p.Rot, new Color(1, 1, 1, 1f - t));
            }
            tracers.Flush();
            flashes.Flush();
            sparks.Flush();
            dust.Flush();
        }

        public void Clear() { rounds.Clear(); puffs.Clear(); flash = 0; }
    }
}
