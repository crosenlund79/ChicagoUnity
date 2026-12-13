using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Danny under the player's hands: walking, aiming and shooting, and getting in, driving and getting out.</summary>
    public class Player
    {
        const float EnterRange = 26f, EnterSpeed = 40f, ExitSpeed = 40f;

        public readonly Person Danny;
        public Car Car { get; private set; }
        public event Action<string> Notice;
        public event Action<Car> Entered, Left;
        public event Action<GunEvent> GunDid;
        /// <summary>E on foot: a door or somebody to talk to comes before the car.</summary>
        public Func<bool> Interact = () => false;
        public Func<IEnumerable<Car>> Cars;

        readonly CityView city;
        readonly Gunfire gunfire;
        readonly Collider2D[] found = new Collider2D[8];
        bool leaving, fireLock;

        public Player(Person danny, CityView city, Gunfire gunfire)
        {
            Danny = danny;
            this.city = city;
            this.gunfire = gunfire;
        }

        public bool OnFoot => Car == null;
        public Vector2 Pos => Car?.Pos ?? Danny.Pos;
        public Vector2 DrawnPos => Car?.DrawnPos ?? Danny.DrawnPos;
        public Vector2 Velocity => Car?.Model.Velocity ?? Danny.Velocity;
        public float Heading => Car?.Heading ?? Danny.Facing;
        public bool GunOut => OnFoot && Danny.Gun.IsDrawn;

        /// <summary>After a menu or a talk, a held button must be let go before it can fire.</summary>
        public void LockFire() => fireLock = true;

        public void Tick(GameInput input, Vector2 aim, bool busy, float dt)
        {
            if (Car != null) Drive(input);
            else if (busy) { Danny.Move = Vector2.zero; Danny.Running = false; }
            else Walk(input, aim);
            input.Used();
            Danny.Tick(dt);
            if (Car == null) StepGun(aim, dt);
        }

        void Walk(GameInput input, Vector2 aim)
        {
            Danny.Move = input.Move;
            Danny.Running = input.Sprint && input.Move != Vector2.zero;
            Danny.AimPoint = aim;
            if (Danny.Down || Danny.Knocked > 0) return;
            if (input.Interact)
            {
                if (Interact()) return;
                var c = EnterableCar();
                if (c != null) { Enter(c); return; }
            }
            fireLock &= input.Fire;
            var gun = Danny.Gun;
            if (input.Slot == 0) Holster();
            else if (input.Slot == 1)
            {
                if (gun.IsDrawn) Holster();
                else gun.Draw();
            }
            else if (input.Slot > 1) Notice?.Invoke("Nothing in that pocket.");
            if (input.Reload && gun.IsDrawn) gun.StartReload();
            if (input.FirePressed && gun.IsDrawn && !fireLock) gun.Trigger();
        }

        public void Holster()
        {
            if (Danny.Gun.IsDrawn) Danny.Gun.Holster();
        }

        void StepGun(Vector2 aim, float dt)
        {
            if (Danny.Down || Danny.Knocked > 0) return;
            foreach (var e in Danny.Gun.Step(dt))
            {
                if (e == GunEvent.Fired) gunfire.Fire(Danny, aim);
                GunDid?.Invoke(e);
            }
        }

        // ------------------------------------------------------------------ cars

        public Car EnterableCar()
        {
            Car best = null;
            float bestD = EnterRange;
            foreach (var c in Cars())
            {
                if (!c.Active || c.Driven || c.Speed > EnterSpeed) continue;
                float d = c.DistanceTo(Danny.Pos);
                if (d > bestD) continue;
                best = c;
                bestD = d;
            }
            return best;
        }

        public void Enter(Car c)
        {
            Car = c;
            leaving = false;
            c.Release();
            c.Driven = c.StrikesPeople = true;
            Holster();
            Danny.Active = false;
            Entered?.Invoke(c);
        }

        void Drive(GameInput input)
        {
            leaving |= input.Interact;
            if (leaving)
            {
                // both pedals: the car brakes to a stop whichever way it rolls
                Car.Steer = 0;
                Car.Throttle = Car.Brake = true;
                Car.Handbrake = false;
                if (Car.Speed <= ExitSpeed) Exit();
                return;
            }
            Car.Steer = input.Move.x == 0 ? 0 : Mathf.Sign(input.Move.x);
            Car.Throttle = input.Move.y < -.3f;
            Car.Brake = input.Move.y > .3f;
            Car.Handbrake = input.Handbrake;
        }

        bool Exit()
        {
            var c = Car;
            leaving = false;
            c.Release();
            var spot = ExitSpot(c);
            if (spot == null) { Notice?.Invoke("No room to get out here."); return false; }
            StepOut(spot.Value, MapMath.Angle(spot.Value - c.Pos));
            return true;
        }

        /// <summary>Out of the car and onto his feet, here.</summary>
        public void StepOut(Vector2 at, float facing)
        {
            var c = Car;
            Car = null;
            if (c != null) { c.Release(); c.Driven = c.StrikesPeople = false; }
            Danny.Place(at, facing);
            Danny.Active = true;
            if (c != null) Left?.Invoke(c);
        }

        Vector2? ExitSpot(Car c)
        {
            Vector2 half = c.Type.size * .5f;
            float side = half.y + 15f, end = half.x + 15f;
            Vector2[] candidates =
            {
                new(4, -side), new(4, side), new(-end, 0), new(end, 0),
                new(-.6f * half.x, -side), new(-.6f * half.x, side), new(.6f * half.x, -side), new(.6f * half.x, side),
                new(-end, -.8f * side), new(-end, .8f * side), new(end, -.8f * side), new(end, .8f * side)
            };
            foreach (var local in candidates)
            {
                Vector2 p = c.Pos + MapMath.Rotate(local, c.Heading);
                if (IsClear(p, c)) return p;
            }
            return null;
        }

        bool IsClear(Vector2 p, Car from)
        {
            if (!city.IsOpenGround(p, Person.Radius)) return false;
            int n = Physics2D.OverlapCircle(Map.ToUnity(p), (Person.Radius + 1f) * Map.Unit, Motion.Filter(PhysicsLayers.All), found);
            for (int i = 0; i < n; i++) if (ActorLink.OwnerOf(found[i]) != from) return false;
            return !Physics2D.Linecast(Map.ToUnity(from.Pos), Map.ToUnity(p), PhysicsLayers.WorldMask);
        }
    }
}
