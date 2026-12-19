using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// What damaged cars give off, as the original's layered sedan does: smoke where a zone is wrecked, a small engine fire
    /// once the front is wrecked, a totalled car burning hard at the engine and wherever it is crushed under heavier,
    /// darker smoke; steam from a dented radiator; a burst of glass and chrome where a blow lands, a flash of flame when
    /// it goes; and the pieces that come off, thrown, bouncing and sliding to rest on the road.
    /// </summary>
    public class CarFx
    {
        struct Puff { public Vector2 Pos, Vel; public float Age, Life, Size, Grow, Rot, Spin, Thin; public Color From, To; public int Kind; }

        class Piece
        {
            public SpriteRenderer Sprite, Shadow;
            public Vector2 Pos, Vel, Size, RollSize;
            public float Rot, Spin, Height, Vz;
            public bool Resting, Rolling;
            public string Flat, Roll;
        }

        const int Smoke = 0, Fire = 1, Shard = 2, Steam = 3, Flash = 4, Chip = 5;
        const float Gravity = 900f, Bounce = .35f, GroundFriction = 5.5f, RollFriction = 1.8f;
        const int MostPieces = 80, MostPuffs = 2500;

        readonly List<Puff> puffs = new();
        readonly List<Piece> pieces = new();
        readonly DynamicQuads smoke, fire, shards, chips;
        readonly Transform parent;
        readonly System.Random rng = new(1932025);
        readonly Dictionary<Car, float[]> due = new();

        public CarFx(Transform parent)
        {
            this.parent = parent;
            smoke = new DynamicQuads(parent, "Car smoke", Art.World("fx/steam", Lit.Street), Z.Order(Z.Steam, 2));
            fire = new DynamicQuads(parent, "Car fire", Art.World("fx/glow", Lit.Unlit, additive: true), Z.Order(Z.Steam, 1));
            chips = new DynamicQuads(parent, "Car chips", Art.World("chip", Texture2D.whiteTexture, Lit.Street), Z.Order(Z.Decal, 6));
            shards = new DynamicQuads(parent, "Car glass", Art.World("cars/layered/shard", Lit.Unlit, additive: true), Z.Order(Z.Steam, 3));
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Clear()
        {
            puffs.Clear();
            foreach (var p in pieces) { Object.Destroy(p.Sprite.gameObject); Object.Destroy(p.Shadow.gameObject); }
            pieces.Clear();
            due.Clear();
        }

        // ------------------------------------------------------------------ smoke and fire

        /// <summary>One car's smoke, fire and steam for this frame, by its damage; its fire lights the street.</summary>
        public void Emit(Car car, float dt, LightField light)
        {
            var d = car.Damage;
            if (d.Stage == CarDamage.Intact || !car.Active) return;
            if (!due.TryGetValue(car, out var t)) due[car] = t = new float[9];
            bool dead = d.Stage == CarDamage.Totalled;
            float k = Widening.Cars, burnt = Mathf.Clamp01(1f - (d.DeadTime - 90f) / 60f) * (1f - d.Doused);   // a wreck burns out in a couple of minutes, then smokes; U008: or the firemen put it out
            Vector2 pos = car.DrawnPos;
            float heading = car.DrawnHeading;
            for (int z = 0; z < 4; z++)
            {
                bool wrecked = d.Level[z] >= 2, crushed = d.Level[z] >= 3;
                bool smoking = wrecked || (dead && z == CarDamage.Front);
                bool big = dead && (crushed || z == CarDamage.Front) && burnt > 0;
                bool burning = (big || (z == CarDamage.Front && wrecked)) && (burnt > 0 || !dead) && d.Doused < 1f;
                Vector2 s = pos + MapMath.Rotate(car.Spot(z, "smoke"), heading), f = pos + MapMath.Rotate(car.Spot(z, "fire"), heading);
                Vector2 back = MapMath.Rotate(new Vector2(-1, -.5f).normalized, heading);
                if (smoking && Every(t, z, dead ? 14f / 2.4f : 8f / 1.6f, dt))
                {
                    Color from = dead ? new Color(.42f, .4f, .39f, .8f) : new Color(.55f, .54f, .53f, .55f), to = dead ? new Color(.55f, .54f, .54f, 0) : new Color(.62f, .62f, .62f, 0);
                    puffs.Add(new Puff
                    {
                        Kind = Smoke, Pos = s, Vel = MapMath.Rotate(back, R(-.5f, .5f)) * R(30f, dead ? 90f : 80f) * k, Life = dead ? 2.4f : 1.6f,
                        Size = R(dead ? 22f : 16f, dead ? 34f : 26f) * k, Grow = 2.2f, Rot = R(0, 6.28f), Spin = R(-.6f, .6f), From = from, To = to
                    });
                }
                if (burning)
                {
                    if (Every(t, 4 + z, (big ? 34f / .7f : 24f / .55f) * (1f - d.Doused * .8f), dt))
                    {
                        Vector2 jitter = MapMath.Rotate(new Vector2(R(-14f, 14f), R(-6f, 6f)) * (big ? 1.4f : 1f), heading) * k * .4f;
                        puffs.Add(new Puff
                        {
                            Kind = Fire, Pos = f + jitter, Vel = MapMath.Rotate(new Vector2(-1, -.2f).normalized, heading + R(-.4f, .4f)) * R(20f, big ? 70f : 55f) * k,
                            Life = big ? .7f : .55f, Size = R(10f, big ? 26f : 20f) * k, Grow = -.4f, From = new Color(1f, .85f, .4f, .95f), To = new Color(.9f, .2f, .05f, 0)
                        });
                    }
                    float flick = .75f + .25f * Mathf.Sin(Time.time * 23f + z) * Mathf.Sin(Time.time * 7.3f + 1f + z);
                    light.Add(f, (big ? 150f : 95f) * k, new Color(1f, .55f, .2f), (big ? 1.4f : .8f) * flick * Mathf.Max(burnt, dead ? 0 : 1) * (1f - d.Doused));
                }
            }
            if (d.Stage == CarDamage.Damaged && d.Level[CarDamage.Front] >= 1 && Every(t, 8, 6f / .9f, dt))
                puffs.Add(new Puff
                {
                    Kind = Steam, Pos = pos + MapMath.Rotate(car.Spot(CarDamage.Front, "hit") * .9f, heading), Vel = MapMath.Rotate(new Vector2(-.4f, -1f).normalized, heading + R(-.35f, .35f)) * R(15f, 40f) * k,
                    Life = .9f, Size = R(9f, 18f) * k, Grow = 2f, Rot = R(0, 6.28f), From = new Color(.9f, .91f, .93f, .5f), To = new Color(.95f, .95f, .97f, 0)
                });
        }

        static bool Every(float[] t, int i, float rate, float dt)
        {
            t[i] += rate * dt;
            if (t[i] < 1f) return false;
            t[i] -= 1f;
            if (t[i] > 1f) t[i] = 0;
            return true;
        }

        static readonly Color[] Bright = { new(.86f, .87f, .88f), new(.62f, .64f, .66f), new(.3f, .29f, .28f), new(.2f, .19f, .19f) };

        /// <summary>
        /// What a blow knocks loose; the moment a car goes, a flash of flame. U010.5: it was a ring of large bright flakes from one
        /// point, the same for every knock. Now it is as much as the blow was: crumbs of glass where there is glass, slivers of
        /// chrome and flakes of the car's own paint, from along the struck side, away from it and on with the car, and some of
        /// them lie on the road for a while.
        /// </summary>
        public void Burst(Car car, int zone, bool heavy)
        {
            float k = Widening.Cars, hurt = car.Damage.Level[zone];
            int glass = heavy ? 26 : zone is CarDamage.Front or CarDamage.Rear ? 7 + (int)hurt * 3 : 5 + (int)hurt * 2, bits = heavy ? 22 : 6 + (int)hurt * 3;
            Vector2 half = car.Type.size * .5f, outward = zone switch { CarDamage.Front => new Vector2(1, 0), CarDamage.Rear => new Vector2(-1, 0), CarDamage.Left => new Vector2(0, -1), _ => new Vector2(0, 1) };
            Vector2 along = new(-outward.y, outward.x), hit = car.Spot(zone, "hit");
            float reach = (outward.x != 0 ? half.y : half.x * .55f) * .8f, way = MapMath.Angle(outward) + car.Heading;
            Color paint = car.PaintColor;
            Vector2 From() => car.Pos + MapMath.Rotate(hit + along * R(-reach, reach), car.Heading);
            Vector2 Off(float fast) => MapMath.FromAngle(way + R(-1f, 1f) * R(.3f, 1.35f)) * R(40f, fast) * k + car.Model.Velocity * R(.15f, .55f);
            for (int i = 0; i < glass; i++)
            {
                float size = R(1.3f, 3.1f) * k;
                puffs.Add(new Puff { Kind = Shard, Pos = From(), Vel = Off(heavy ? 330f : 250f), Life = R(.45f, 1.3f), Size = size, Thin = R(.45f, .9f), Rot = R(0, 6.28f), Spin = R(-14f, 14f), From = new Color(.8f, .9f, 1f, .85f), To = new Color(.75f, .85f, .95f, 0) });
            }
            for (int i = 0; i < bits; i++)
            {
                bool stays = rng.NextDouble() < .45;
                Color c = rng.NextDouble() < .5 ? paint : Bright[rng.Next(Bright.Length)];
                puffs.Add(new Puff { Kind = Chip, Pos = From(), Vel = Off(heavy ? 300f : 210f), Life = stays ? R(7f, 14f) : R(.6f, 1.6f), Size = R(1.2f, heavy ? 4.2f : 3.1f) * k, Thin = R(.25f, .8f), Rot = R(0, 6.28f), Spin = R(-13f, 13f), From = c, To = new Color(c.r, c.g, c.b, 0) });
            }
            if (heavy)
                puffs.Add(new Puff { Kind = Flash, Pos = car.Pos + MapMath.Rotate(car.Spot(CarDamage.Front, "fire"), car.Heading), Life = .5f, Size = 40f * k, Grow = 3f, From = new Color(1f, .7f, .3f, .9f), To = new Color(1f, .7f, .3f, 0) });
            if (puffs.Count > MostPuffs) puffs.RemoveRange(0, puffs.Count - MostPuffs);
        }

        /// <summary>A breath of cigarette smoke.</summary>
        public void Wisp(Vector2 at) =>
            puffs.Add(new Puff { Kind = Smoke, Pos = at, Vel = new Vector2(R(-6f, 6f), R(-14f, -6f)), Life = 2.2f, Size = 7f, Grow = 1.6f, Rot = R(0, 6.28f), Spin = R(-.4f, .4f), From = new Color(.8f, .8f, .82f, .3f), To = new Color(.85f, .85f, .87f, 0) });

        // ------------------------------------------------------------------ pieces

        /// <summary>A part come off: thrown up and out with most of the car's momentum, or laid where it would have come to rest.</summary>
        public void Throw(string flat, string rolling, float scale, Vector2 at, float rot, Vector2 toss, Vector2 carVelocity, bool animate, bool totalled)
        {
            if (pieces.Count >= MostPieces) { var old = pieces[0]; Object.Destroy(old.Sprite.gameObject); Object.Destroy(old.Shadow.gameObject); pieces.RemoveAt(0); }
            var p = new Piece { Flat = flat, Roll = rolling, Pos = at, Rot = rot };
            var go = new GameObject("Piece").transform;
            go.SetParent(parent, false);
            p.Shadow = Art.MakeSprite(go, "Shadow", Art.Whole("soft_shadow", Art.SoftShadow), Vector2.one, Z.Order(Z.Decal, 4));
            p.Sprite = Art.MakeSprite(go, "Part", Art.Whole(flat), Vector2.one, Z.Order(Z.Decal, 5));
            p.Size = p.Sprite.sprite.rect.size * scale;
            if (rolling != null) p.RollSize = Art.Texture(rolling) is { } r ? new Vector2(r.width, r.height) * scale : p.Size;
            float k = scale / (LayeredSedan.Length / LayeredSedan.Manifest.canvas[0]);
            if (animate)
            {
                p.Vel = toss * R(80f, 130f) * (totalled ? 1.35f : 1f) * k + carVelocity * .7f;
                p.Spin = R(-6f, 6f);
                p.Vz = R(80f, 130f) * k;
                p.Height = 4f;
                if (rolling != null) { p.Rolling = true; p.Spin = 0; p.Rot = MapMath.Angle(p.Vel); }
            }
            else
            {
                p.Pos += toss * 30f * k;
                p.Rot += R(-.6f, .6f);
                p.Resting = true;
            }
            pieces.Add(p);
            Show(p);
        }

        void Show(Piece p)
        {
            bool roll = p.Rolling && p.Roll != null;
            var sprite = Art.Whole(roll ? p.Roll : p.Flat);
            if (p.Sprite.sprite != sprite) p.Sprite.sprite = sprite;
            Vector2 size = roll ? p.RollSize : p.Size;
            float lift = 1f + p.Height * .004f;
            Art.Scale(p.Sprite, size * lift);
            Art.Scale(p.Shadow, (size + new Vector2(4, 4)) * 1.15f);
            p.Sprite.transform.SetPositionAndRotation(Map.ToUnity(p.Pos + new Vector2(0, -p.Height * .5f), 0), Map.Rotation(p.Rot));
            p.Shadow.transform.SetPositionAndRotation(Map.ToUnity(p.Pos + new Vector2(2, 3), 0), Map.Rotation(p.Rot));
        }

        void Move(Piece p, float dt)
        {
            if (p.Resting) return;
            p.Vz -= Gravity * dt;
            p.Height += p.Vz * dt;
            if (p.Height <= 0)
            {
                p.Height = 0;
                if (Mathf.Abs(p.Vz) > 60f) { p.Vz = -p.Vz * Bounce; p.Spin *= .6f; }
                else p.Vz = 0;
            }
            if (p.Height <= 0 && p.Vz == 0)
            {
                p.Vel *= Mathf.Exp(-(p.Rolling ? RollFriction : GroundFriction) * dt);
                p.Spin *= Mathf.Exp(-GroundFriction * dt);
                if (p.Rolling && p.Vel.magnitude < 25f) { p.Rolling = false; p.Rot += R(-.5f, .5f); }
                if (p.Vel.magnitude < 2f && Mathf.Abs(p.Spin) < .05f) p.Resting = true;
            }
            p.Pos += p.Vel * dt;
            p.Rot += p.Spin * dt;
            Show(p);
        }

        // ------------------------------------------------------------------ every frame

        public void Draw(LightField light, float dt)
        {
            foreach (var p in pieces) Move(p, dt);
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.Age += dt;
                if (p.Age >= p.Life) { puffs.RemoveAt(i); continue; }
                float u = p.Age / p.Life;
                p.Pos += p.Vel * dt;
                if (p.Kind is Shard or Chip) { float slow = Mathf.Exp(-(p.Kind == Chip ? 5f : 4.5f) * dt); p.Vel *= slow; p.Spin *= slow; }
                p.Rot += p.Spin * dt;
                puffs[i] = p;
                float size = p.Size * Mathf.Max(.2f, 1f + p.Grow * u);
                var c = Color.Lerp(p.From, p.To, u);
                switch (p.Kind)
                {
                    case Fire: fire.Add(p.Pos, Vector2.one * size, p.Rot, c); break;
                    case Flash: fire.Add(p.Pos, Vector2.one * size, 0, c); light.Add(p.Pos, size * 4f, new Color(1, .7f, .35f), 2.5f * c.a); break;
                    case Shard: shards.Add(p.Pos, new Vector2(size, size * p.Thin) * 1.5f, p.Rot, c); break;
                    case Chip: chips.Add(p.Pos, new Vector2(size, size * p.Thin), p.Rot, new Color(c.r, c.g, c.b, Mathf.Clamp01((1f - u) * 4f))); break;
                    default: smoke.Add(p.Pos, Vector2.one * size, p.Rot, c); break;
                }
            }
            smoke.Flush();
            fire.Flush();
            shards.Flush();
            chips.Flush();
        }
    }
}
