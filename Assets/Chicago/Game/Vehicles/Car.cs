using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>One car: the driving model, its solid body and its picture. Someone else turns the wheel.</summary>
    public class Car
    {
        const float StrikeSpeed = 70f, BumpSpeed = 38f, StrikeKeep = .86f, PassTime = .7f;
        static readonly ContactFilter2D Blocks = Motion.Filter(PhysicsLayers.All);
        static readonly Func<Collider2D, bool> IgnorePeople = c => ActorLink.OwnerOf(c) is Person;

        public readonly VehicleData Type;
        public readonly CarModel Model;
        public readonly GameObject Root;
        public readonly string Owner;
        public readonly int Paint;
        public Vector2 Pos;
        public float Steer;
        public bool Throttle, Brake, Handbrake, Driven, StrikesPeople;
        public event Action<float> HitWall, HitCar;
        /// <summary>U008: it struck something fixed (a wall, a lamp post, a hydrant), where and how hard.</summary>
        public event Action<Car, Vector2, float> Bumped;
        public event Action<Person, float> Struck;
        /// <summary>A round struck the bodywork: where, and which way it flew.</summary>
        public event Action<Car, Vector2, Vector2> Shot;
        /// <summary>The damage grew: the zone, and whether that blow totalled it.</summary>
        public event Action<Car, int, bool> Hurt;
        /// <summary>U002.5: the original's damage in four zones; the sedans show it part by part.</summary>
        public readonly CarDamage Damage = new();
        /// <summary>Smoke, fire, glass and loose parts for every car.</summary>
        public static CarFx Fx;
        /// <summary>Who sits at the wheel (Danny, or a crew's driver), for the rounds that come through the doors.</summary>
        public Person Occupant;

        readonly Rigidbody2D body;
        readonly Transform view, shadow;
        readonly Transform[] wheels = new Transform[2];
        readonly SpriteRenderer bodySprite;
        readonly LayeredSedan layered;
        /// <summary>U008.5: the hybrid car's pixel-art details over the painted body (null with the old look).</summary>
        readonly CarDetails details;
        bool dirty, burst;
        readonly CarRiders riders;
        /// <summary>U010: whoever sits beside the driver (drawn, nothing more).</summary>
        public Person Companion;
        public int RidersSeen => riders.Count;
        readonly Dictionary<Person, float> passing = new();
        readonly Func<Collider2D, bool> ignorePassing;
        readonly List<Person> going = new();
        Vector2 previous;
        float previousHeading;
        bool active = true;

        public Car(Transform parent, VehicleData type, int paint, Vector2 pos, float heading, string owner = "", string body = null)
        {
            Type = type;
            Paint = paint % type.paints.Length;
            Owner = owner;
            Model = new CarModel(type.@params);
            Root = new GameObject("Car " + type.id) { layer = PhysicsLayers.Cars };
            Root.transform.SetParent(parent, false);
            this.body = Root.AddComponent<Rigidbody2D>();
            this.body.bodyType = RigidbodyType2D.Kinematic;
            Root.AddComponent<ActorLink>().Owner = this;
            Vector2 half = type.collision * (.5f * Map.Unit);
            if (type.collision_chamfer >= 0)
            {
                float c = Mathf.Min(type.collision_chamfer * Map.Unit, Mathf.Min(half.x, half.y) * .9f);
                Root.AddComponent<PolygonCollider2D>().SetPath(0, new Vector2[]
                {
                    new(half.x, -half.y + c), new(half.x, half.y - c), new(half.x - c, half.y), new(-half.x + c, half.y),
                    new(-half.x, half.y - c), new(-half.x, -half.y + c), new(-half.x + c, -half.y), new(half.x - c, -half.y)
                });
            }
            else
            {
                var capsule = Root.AddComponent<CapsuleCollider2D>();
                capsule.direction = CapsuleDirection2D.Horizontal;
                capsule.size = half * 2f;
            }
            view = new GameObject($"Car {type.id} (view)").transform;
            view.SetParent(parent, false);
            shadow = Art.MakeSprite(view, "Shadow", Art.Whole("soft_shadow", Art.SoftShadow), type.size + new Vector2(14, 12), Z.Order(Z.Actor)).transform;
            string tyre = body == null ? "cars/wheel" : "cars/sedan_wheel";
            Vector2 wheel = type.wheel_size != Vector2.zero ? type.wheel_size : Art.Size(tyre);
            // the detailed sedan stands a little longer and wider than the plain ones
            Vector2 axle = body == null ? new Vector2(type.front_axle_x, type.wheel_half_track) : new Vector2(25.5f, 13.5f) * Widening.Cars;
            for (int s = 0; s < 2; s++)
            {
                wheels[s] = Art.MakeSprite(view, "Wheel", Art.Whole(tyre), wheel, Z.Order(Z.Actor, 1)).transform;
                wheels[s].localPosition = Map.ToUnity(new Vector2(axle.x, (s * 2 - 1) * axle.y), 0);
            }
            if (type.id == "sedan")
            {
                // the original's layered sedan: Danny's in its maroon, the Owl customer's black, the others in its other paints
                int coat = body == "cars/sedan_maroon" ? 0 : body == "cars/sedan_black" ? 1 : 1 + (Paint + owner.Length) % 4;
                layered = new LayeredSedan(view, coat, Z.Order(Z.Actor, 2));
                foreach (var w in wheels) w.gameObject.SetActive(false);
                layered.Refresh(Damage, pos, heading, Vector2.zero, false, null);
            }
            else bodySprite = Art.MakeSprite(view, "Body", Art.Whole(body ?? type.paints[Paint]), body == null ? type.size : Art.Size(body), Z.Order(Z.Actor, 2));
            string overlay = CarDetails.For(type, body ?? type.paints[Paint]);
            if (overlay != null) details = new CarDetails(view, overlay, Z.Order(Z.Actor, 4));
            riders = new CarRiders(view, type, Mathf.Abs((int)(pos.x * 7f + pos.y * 13f)), Z.Order(Z.Actor, 3));
            Damage.Struck += (zone, heavy) => { dirty = true; burst = true; lastZone = zone; lastHeavy = heavy; Hurt?.Invoke(this, zone, heavy); };
            ignorePassing = c => (passing.Count > 0 && ActorLink.OwnerOf(c) is Person p && passing.ContainsKey(p)) || (Through.Count > 0 && ActorLink.OwnerOf(c) is Car by && Through.Contains(by));
            Place(pos, heading);
        }

        /// <summary>U010.5: the cars this one squeezes past without touching: the last resort of a crew's truck hemmed in for good.</summary>
        public readonly HashSet<Car> Through = new();

        public bool Active
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                Root.SetActive(value);
                view.gameObject.SetActive(value);
                if (!value) Model.Velocity = Vector2.zero;
                else SyncBody();
            }
        }

        /// <summary>U008.5: how much larger than its own size the car is drawn now, and the frame its details show (-1: none).</summary>
        public float DrawnScale => view.localScale.x;
        public int DetailFrame => details?.Shown ?? -1;

        /// <summary>U010.5: about the colour of its paint, for what is knocked off it.</summary>
        public Color PaintColor => Type.id switch
        {
            "sedan" => Owner == "danny" ? new Color(.42f, .12f, .13f) : new Color(.16f, .17f, .2f), "taxi" => new Color(.85f, .62f, .16f), "fire_engine" => new Color(.66f, .13f, .1f),
            "police" => new Color(.13f, .16f, .24f), "school_bus" => new Color(.8f, .58f, .15f), "bakery_van" => new Color(.78f, .72f, .58f),
            _ => new[] { new Color(.2f, .28f, .24f), new Color(.34f, .2f, .16f), new Color(.2f, .24f, .34f) }[Mathf.Abs(Paint) % 3]
        };

        /// <summary>U010.5: there is fire in it (as CarFx shows it).</summary>
        public bool Burning => active && Damage.Doused < 1f && (Damage.EngineDead ? Damage.DeadTime < 150f : Damage.Level[CarDamage.Front] >= 2);

        /// <summary>No part of it is further from its middle.</summary>
        public float Reach => Type.size.magnitude * .5f;
        public float Heading => Model.Heading;
        public float Speed => Model.Velocity.magnitude;
        public Vector2 DrawnPos => Vector2.Lerp(previous, Pos, Game.Between);
        public float DrawnHeading => MapMath.LerpAngle(previousHeading, Heading, Game.Between);
        public bool Braking => (Brake && Model.ForwardSpeed > 5f) || Handbrake;

        void SyncBody()
        {
            Root.transform.SetPositionAndRotation(Map.ToUnity(Pos, 0), Map.Rotation(Heading));
            Physics2D.SyncTransforms();
            body.position = Map.ToUnity(Pos);   // the Transform may never have left: Motion moves only the body
            body.rotation = -Heading * Mathf.Rad2Deg;
        }

        public void Place(Vector2 pos, float heading)
        {
            Pos = previous = pos;
            Model.Heading = previousHeading = heading;
            Model.Velocity = Vector2.zero;
            Model.YawRate = 0;
            Release();
            SyncBody();
        }

        public void Release() { Steer = 0; Throttle = Brake = Handbrake = false; }

        /// <summary>
        /// U010.5: stops and stands where it is, somebody at the wheel. Both pedals: the brake alone, once a car stands, is its
        /// reverse gear, and trucks whose men were at work crept backwards down the street till they met something.
        /// </summary>
        public void Hold() { Release(); Throttle = Brake = true; }

        int lastZone, pairStep = -1;
        bool lastHeavy;
        Car pairWith;
        /// <summary>The simulation's step: two cars in contact are hurt once a step, whichever moved into whom.</summary>
        public static int Step;

        public void HitByBullet(Vector2 at, Vector2 direction)
        {
            Model.Velocity += direction.normalized * 4f;
            Damage.Shoot(CarDamage.ZoneTowards(at - Pos, Heading));
            Shot?.Invoke(this, at, direction);
        }

        /// <summary>Back to new (a car out of the garage for another driver, a new game).</summary>
        public void Repair()
        {
            Damage.Repair();
            layered?.Mend();
            dirty = true;
        }

        /// <summary>The damage as saved, laid on without the show.</summary>
        public void SetDamage(float[] saved)
        {
            Repair();
            Damage.Set(saved);
            layered?.Refresh(Damage, Pos, Heading, Vector2.zero, false, Fx);
            dirty = false;
        }

        /// <summary>Where a zone's smoke, fire or blow sits, in the car's own frame.</summary>
        public Vector2 Spot(int zone, string what)
        {
            if (layered != null) return layered.Spot(zone, what);
            Vector2 h = Type.size * .5f;
            float into = what == "hit" ? 1f : what == "smoke" ? .8f : .74f;
            return zone switch
            {
                CarDamage.Front => new Vector2(h.x * into, 0),
                CarDamage.Rear => new Vector2(-h.x * into, 0),
                CarDamage.Left => new Vector2(-h.x * .1f, -h.y * into),
                _ => new Vector2(-h.x * .1f, h.y * into)
            };
        }

        public void Tick(float dt)
        {
            previous = Pos;
            previousHeading = Heading;
            if (!active) return;
            if (passing.Count > 0) PassPeople(dt);
            Damage.Tick(Model, dt);
            if (Driven && Damage.EngineDead) Model.Update(dt, Steer * Damage.FailureSteer, false, false, false);   // no power: it rolls on, the wheel weakening
            else if (Driven) Model.Update(dt, Steer, Throttle, Brake, Handbrake);
            else
            {
                if (Model.Velocity == Vector2.zero && Model.YawRate == 0) return;   // parked and still
                Model.UpdateParked(dt);
            }
            body.rotation = -Heading * Mathf.Rad2Deg;
            Motion.Separate(body, Blocks, IgnorePeople);
            Vector2 motion = Model.Velocity * dt;
            for (int i = 0; i < 4; i++)
            {
                if (!Motion.Cast(body, Map.ToUnity(motion), Blocks, out var hit, out var rest, ignorePassing)) break;
                Vector2 normal = new(hit.normal.x, -hit.normal.y), left = Map.FromUnity(rest);
                object other = ActorLink.OwnerOf(hit.collider);
                float impact = -Vector2.Dot(Model.Velocity, normal);
                // U012: every moving car can strike somebody: Danny's at the speed it always could; anybody else's strikes
                // Danny the same, and others only when it is going too fast to have stopped. A heavy truck strikes harder.
                bool dannyHit = other is Person { Id: "danny" };
                float strikeAt = StrikesPeople || dannyHit ? StrikeSpeed : 115f, hard = impact * (Type.size.x > 120f ? 1.2f : 1f);
                if (other is Person bumped && Driven && impact >= BumpSpeed && hard < strikeAt && !passing.ContainsKey(bumped))
                {
                    passing[bumped] = PassTime;
                    bumped.Bumped(Model.Velocity, impact, Map.FromUnity(body.position));
                    Model.Velocity *= .7f;
                    motion = left * .7f;
                }
                else if (other is Person person && Driven && hard >= strikeAt)
                {
                    passing[person] = PassTime;
                    person.HitByCar(Model.Velocity, hard, Map.FromUnity(body.position));
                    Model.Velocity *= StrikeKeep;
                    Struck?.Invoke(person, impact);
                    motion = left * StrikeKeep;
                }
                else if (other is Car car)
                {
                    float closing = -Vector2.Dot(Model.Velocity - car.Model.Velocity, normal);
                    CarModel.CarCollision(Model, car.Model, normal, Map.FromUnity(hit.point), Map.FromUnity(body.position), car.Pos);
                    if (closing > 0)
                    {
                        HitCar?.Invoke(closing);
                        car.HitCar?.Invoke(closing);
                        // each car takes the blow on the side that struck (the one rammed where it stands), once a step
                        if (pairStep != Step || pairWith != car) { pairStep = car.pairStep = Step; pairWith = this; car.pairWith = this; pairWith = car; Damage.Blow(CarDamage.ZoneTowards(car.Pos - Map.FromUnity(body.position), Heading), closing);
                        car.Damage.Blow(CarDamage.ZoneTowards(Map.FromUnity(body.position) - car.Pos, car.Heading), closing); }
                    }
                    motion = MapMath.Slide(left, normal);
                }
                else
                {
                    float keep = Model.WallCollision(normal, dt);
                    if (impact > 0 && other == null)
                    {
                        HitWall?.Invoke(impact);
                        Bumped?.Invoke(this, Map.FromUnity(hit.point), impact);
                        Damage.Blow(CarDamage.ZoneTowards(-normal, Heading), impact);
                    }
                    body.rotation = -Heading * Mathf.Rad2Deg;
                    motion = MapMath.Slide(left, normal) * keep;
                }
                if (motion.sqrMagnitude < 1e-4f) break;
            }
            Pos = Map.FromUnity(body.position);
        }

        void PassPeople(float dt)
        {
            going.Clear();
            going.AddRange(passing.Keys);
            foreach (var p in going)
            {
                if ((passing[p] -= dt) > 0) continue;
                passing.Remove(p);
                p.Unstick();
            }
        }

        /// <summary>How far a point is from the bodywork.</summary>
        public float DistanceTo(Vector2 p)
        {
            Vector2 local = MapMath.Rotate(p - Pos, -Heading), half = Type.size * .5f;
            return new Vector2(Mathf.Max(0, Mathf.Abs(local.x) - half.x), Mathf.Max(0, Mathf.Abs(local.y) - half.y)).magnitude;
        }

        static Vector2 At(Vector2 local, Vector2 pos, float heading) => pos + MapMath.Rotate(local, heading);

        public void Draw(CityCamera camera, LightField light, DynamicQuads lamps, DynamicQuads glare, float lampFactor, float wet, bool lit)
        {
            if (!active) return;
            Vector2 p = DrawnPos;
            bool seen = Map.Grow(camera.View, 420f).Contains(p);
            if (view.gameObject.activeSelf != seen) view.gameObject.SetActive(seen);
            if (!seen) return;
            float a = DrawnHeading;
            view.SetPositionAndRotation(Map.ToUnity(p, -p.y * 1e-5f), Map.Rotation(a));
            // U008.5: the car's picture at the chosen size (only the picture: its body in the world is as it was)
            float k = Visuals.Pixel ? Visuals.CarDrawn : 1f;
            if (!Mathf.Approximately(view.localScale.x, k)) view.localScale = new Vector3(k, k, 1f);
            if (dirty)
            {
                dirty = false;
                if (burst) { burst = false; Fx?.Burst(this, lastZone, lastHeavy); }
                layered?.Refresh(Damage, Pos, Heading, Model.Velocity, true, Fx);
                // a flat car keeps its picture; a burnt-out one is black with soot
                if (bodySprite != null) bodySprite.color = Damage.Stage == CarDamage.Totalled ? new Color(.3f, .28f, .27f) : Damage.Stage == CarDamage.Wrecked ? new Color(.78f, .76f, .74f) : Color.white;
            }
            layered?.Steer(Model.WheelAngle);
            shadow.localPosition = Map.ToUnity(MapMath.Rotate(CityView.ShadowDirection * 6f, -a), 0);
            wheels[0].localRotation = wheels[1].localRotation = Map.Rotation(Model.WheelAngle);
            riders.Draw(this, k);
            details?.Draw(a, k, Damage);
            light.Keep(p, Type.size * k, a);
            if (!lit || Damage.EngineDead) return;
            float glow = .35f + .65f * lampFactor;
            if (Damage.Headlamps) light.AddBeam(At(new Vector2(Type.headlights.Length > 0 ? Type.headlights[0].x : Type.size.x * .4f, 0) * k, p, a), a, new Color(1, .94f, .8f), 1.6f * lampFactor);
            foreach (var h in Type.headlights)
            {
                if (!Damage.Headlamps) break;
                lamps.Add(At(h * k, p, a), Vector2.one * 13f, 0, new Color(1, .96f, .84f, glow));
                glare.Add(At(h * k + new Vector2(46, 0), p, a), new Vector2(92, 9 * Widening.Cars), a, new Color(1, .92f, .78f, .32f * wet * glow));
            }
            bool braking = Braking;
            if (Damage.TailLamps) foreach (var t in Type.taillights) lamps.Add(At(t * k, p, a), Vector2.one * (braking ? 22f : 14f), 0, new Color(1, .15f, .1f, (braking ? 1f : .55f) * glow));
        }

        /// <summary>Destroy() was called: gone, though Unity takes it away only at the end of the frame.</summary>
        public bool Destroyed { get; private set; }

        public void Destroy()
        {
            Destroyed = true;
            UnityEngine.Object.Destroy(Root);
            UnityEngine.Object.Destroy(view.gameObject);
        }
    }
}
