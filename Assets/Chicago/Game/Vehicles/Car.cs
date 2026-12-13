using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>One car: the driving model, its solid body and its picture. Someone else turns the wheel.</summary>
    public class Car
    {
        const float StrikeSpeed = 70f, StrikeKeep = .86f, PassTime = .7f;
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
        public event Action<Person, float> Struck;

        readonly Rigidbody2D body;
        readonly Transform view, shadow;
        readonly Transform[] wheels = new Transform[2];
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
            Vector2 axle = body == null ? new Vector2(type.front_axle_x, type.wheel_half_track) : new Vector2(25.5f, 13.5f);
            for (int s = 0; s < 2; s++)
            {
                wheels[s] = Art.MakeSprite(view, "Wheel", Art.Whole(tyre), wheel, Z.Order(Z.Actor, 1)).transform;
                wheels[s].localPosition = Map.ToUnity(new Vector2(axle.x, (s * 2 - 1) * axle.y), 0);
            }
            Art.MakeSprite(view, "Body", Art.Whole(body ?? type.paints[Paint]), body == null ? type.size : Art.Size(body), Z.Order(Z.Actor, 2));
            ignorePassing = c => passing.Count > 0 && ActorLink.OwnerOf(c) is Person p && passing.ContainsKey(p);
            Place(pos, heading);
        }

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

        public void HitByBullet(Vector2 direction) => Model.Velocity += direction.normalized * 4f;

        public void Tick(float dt)
        {
            previous = Pos;
            previousHeading = Heading;
            if (!active) return;
            if (passing.Count > 0) PassPeople(dt);
            if (Driven) Model.Update(dt, Steer, Throttle, Brake, Handbrake);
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
                if (other is Person person && StrikesPeople && Driven && impact >= StrikeSpeed)
                {
                    passing[person] = PassTime;
                    person.HitByCar(Model.Velocity, impact, Map.FromUnity(body.position));
                    Model.Velocity *= StrikeKeep;
                    Struck?.Invoke(person, impact);
                    motion = left * StrikeKeep;
                }
                else if (other is Car car)
                {
                    float closing = -Vector2.Dot(Model.Velocity - car.Model.Velocity, normal);
                    CarModel.CarCollision(Model, car.Model, normal, Map.FromUnity(hit.point), Map.FromUnity(body.position), car.Pos);
                    if (closing > 0) { HitCar?.Invoke(closing); car.HitCar?.Invoke(closing); }
                    motion = MapMath.Slide(left, normal);
                }
                else
                {
                    float keep = Model.WallCollision(normal, dt);
                    if (impact > 0 && other == null) HitWall?.Invoke(impact);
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
            shadow.localPosition = Map.ToUnity(MapMath.Rotate(CityView.ShadowDirection * 6f, -a), 0);
            wheels[0].localRotation = wheels[1].localRotation = Map.Rotation(Model.WheelAngle);
            light.Keep(p, Type.size, a);
            if (!lit) return;
            float k = .35f + .65f * lampFactor;
            light.AddBeam(At(new Vector2(Type.headlights.Length > 0 ? Type.headlights[0].x : Type.size.x * .4f, 0), p, a), a, new Color(1, .94f, .8f), 1.6f * lampFactor);
            foreach (var h in Type.headlights)
            {
                lamps.Add(At(h, p, a), Vector2.one * 13f, 0, new Color(1, .96f, .84f, k));
                glare.Add(At(h + new Vector2(46, 0), p, a), new Vector2(92, 9), a, new Color(1, .92f, .78f, .32f * wet * k));
            }
            bool braking = Braking;
            foreach (var t in Type.taillights) lamps.Add(At(t, p, a), Vector2.one * (braking ? 22f : 14f), 0, new Color(1, .15f, .1f, (braking ? 1f : .55f) * k));
        }

        public void Destroy()
        {
            UnityEngine.Object.Destroy(Root);
            UnityEngine.Object.Destroy(view.gameObject);
        }
    }
}
