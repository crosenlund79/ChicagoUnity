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
        public List<Car> Cars;
        /// <summary>U005: a click with empty hands on something in reach.</summary>
        public Func<Vector2, bool> Click = _ => false;
        /// <summary>U003: Danny's own .45, and Eddie's Thompson while it is on loan (null otherwise). Danny.Gun is the one in his hand.</summary>
        public Gun Pistol, Thompson;
        /// <summary>U003: E at a car of the street's with its driver at the wheel (the carjacking), when no door or talk came first.</summary>
        public Func<bool> StreetCar = () => false;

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
        public bool GunOut => Danny.Gun.IsDrawn;
        /// <summary>From the wheel the mouse points where no window gives a line (ahead, behind, or the gun is away).</summary>
        public bool AimBlocked { get; private set; }
        /// <summary>The window Danny fires from, and how wild a shot from it is just now (degrees).</summary>
        public Vector2 Window { get; private set; }
        public float Sway { get; private set; }
        float swayTime, warned;

        /// <summary>After a menu or a talk, a held button must be let go before it can fire.</summary>
        public void LockFire() => fireLock = true;

        public void Tick(GameInput input, Vector2 aim, bool busy, float dt)
        {
            if (Car != null) { if (busy) Car.Release(); else Drive(input, aim); }
            else if (busy) { Danny.Move = Vector2.zero; Danny.Running = false; }
            else Walk(input, aim, dt);
            input.Used();
            Danny.Tick(dt);
            if (Car == null) StepGun(aim, dt);
            else StepCarGun(aim, dt);
        }

        const float Turn = 15f;   // radians a second, unarmed

        void Walk(GameInput input, Vector2 aim, float dt)
        {
            Danny.Move = input.Move;
            Danny.Running = input.Sprint && input.Move != Vector2.zero;
            // U005: with a gun in his hand he faces what he aims at; without one, the way he walks (and standing, the way he stood)
            if (Danny.Gun.IsDrawn) Danny.AimPoint = aim;
            else
            {
                float to = input.Move == Vector2.zero ? Danny.Facing : MapMath.Angle(input.Move);
                float now = Danny.Facing + Mathf.Clamp(Mathf.DeltaAngle(Danny.Facing * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad, -Turn * dt, Turn * dt);
                Danny.AimPoint = Danny.Pos + MapMath.FromAngle(now) * 50f;
            }
            if (Danny.Down || Danny.Knocked > 0) return;
            if (input.Interact)
            {
                if (Interact()) return;
                var c = EnterableCar();
                if (c != null) { Enter(c); return; }
                if (StreetCar()) return;
            }
            // U008.5: its own key, if the player gave it one: straight into the car, whatever else is in reach
            if (input.EnterExit && !input.Interact)
            {
                var c = EnterableCar();
                if (c != null) { Enter(c); return; }
                if (StreetCar()) return;
            }
            fireLock &= input.Fire;
            if (input.FirePressed && !Danny.Gun.IsDrawn && !fireLock && Click(aim)) { fireLock = true; return; }
            if (input.Slot == 0) Holster();
            else if (input.Slot == 1) Take(Pistol);
            else if (input.Slot == 2) { if (Thompson != null) Take(Thompson); else Notice?.Invoke("Nothing in that pocket. Eddie rents out a Thompson, in the back of Lindqvist Hardware."); }
            else if (input.Slot > 2) Notice?.Invoke("Nothing in that pocket.");
            if (input.Switch && Thompson != null) Take(Danny.Gun == Thompson ? Pistol : Thompson, true);
            var gun = Danny.Gun;
            if (input.Reload && gun.IsDrawn) gun.StartReload();
            if (input.FirePressed && gun.IsDrawn && !fireLock) gun.Trigger();
            gun.Held = input.Fire && gun.IsDrawn && !fireLock;
        }

        /// <summary>Takes a gun in hand (the other goes under the coat), or puts it away if it is the one already out.</summary>
        void Take(Gun g, bool draw = false)
        {
            if (g == null) return;
            if (Danny.Gun == g && g.IsDrawn && !draw) { Holster(); return; }
            if (Danny.Gun != g)
            {
                Danny.Gun.Holster();
                Danny.Gun = g;
                Notice?.Invoke(g == Thompson ? "The Thompson in your hands." : "Your .45 in your hand.");
            }
            g.Draw();
        }

        /// <summary>Eddie's Thompson comes under Danny's coat, or goes back (the .45 in hand again).</summary>
        public void Carry(Gun thompson)
        {
            if (thompson == null && Danny.Gun == Thompson) { Danny.Gun.Holster(); Danny.Gun = Pistol; }
            Thompson = thompson;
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

        /// <summary>He could get into this one from here.</summary>
        public bool CanEnter(Car c, out float distance)
        {
            distance = float.MaxValue;
            if (!c.Active || c.Driven || c.Speed > EnterSpeed) return false;
            return (distance = c.DistanceTo(Danny.Pos)) <= EnterRange;
        }

        /// <summary>U005: a copper has him out of a standing car.</summary>
        public bool PulledOut() => Car != null && Exit();

        public Car EnterableCar()
        {
            Car best = null;
            float bestD = EnterRange;
            foreach (var c in Cars)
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
            c.Occupant = Danny;
            Danny.Active = false;
            Entered?.Invoke(c);
        }

        void Drive(GameInput input, Vector2 aim)
        {
            leaving |= input.Interact || input.EnterExit;
            // the .45 from behind the wheel (U002.5): the same keys as on foot, the car's keys unchanged
            fireLock &= input.Fire;
            // from the wheel only the .45 (the Thompson wants both hands)
            if (Danny.Gun != Pistol) { Danny.Gun.Holster(); Danny.Gun = Pistol; }
            var gun = Danny.Gun;
            if (input.Slot == 0) Holster();
            else if (input.Slot == 1) { if (gun.IsDrawn) Holster(); else gun.Draw(); }
            else if (input.Slot == 2) Notice?.Invoke("Not the Thompson from behind the wheel. The .45 (1).");
            else if (input.Slot > 2) Notice?.Invoke("Nothing in that pocket.");
            if (input.Reload && gun.IsDrawn) gun.StartReload();
            Aim(aim);
            if (input.FirePressed && gun.IsDrawn && !fireLock)
            {
                if (AimBlocked) { if (Time.time - warned > 2f) { warned = Time.time; Notice?.Invoke("No line from the wheel that way: lean out to the side."); } }
                else gun.Trigger();
            }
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

        // ------------------------------------------------------------------ shooting from the wheel

        /// <summary>
        /// Danny drives on the left. Out of his own window he can shoot anywhere to that side, leaning out a little ahead
        /// and behind; across the seat and out of the other window, only to that side and less well. Not through the
        /// windscreen, the roof or the back window.
        /// </summary>
        public static bool FiringArc(Car c, Vector2 aim, out Vector2 window, out float penalty)
        {
            Vector2 local = MapMath.Rotate(aim - c.Pos, -c.Heading), half = c.Type.size * .5f;
            float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            bool near = angle < 0;
            window = c.Pos + MapMath.Rotate(new Vector2(half.x * .05f, (near ? -1 : 1) * (half.y + 3f)), c.Heading);
            penalty = near ? 0 : 5f;
            float a = Mathf.Abs(angle);
            return near ? a >= 18f && a <= 165f : a >= 30f && a <= 150f;
        }

        /// <summary>A moving 1930s car is no gun platform: speed, turning, the handbrake and a knock all throw the shot.</summary>
        void Aim(Vector2 aim)
        {
            var c = Car;
            swayTime += Time.fixedDeltaTime;
            bool ok = FiringArc(c, aim, out var window, out float penalty);
            Window = window;
            float speed = c.Speed / Mathf.Max(1f, c.Type.@params.max_speed);
            Sway = 2.5f + penalty + 11f * speed + 9f * Mathf.Min(1f, Mathf.Abs(c.Model.YawRate) + Mathf.Abs(c.Model.SteerLevel) * speed)
                + (c.Handbrake ? 6f : 0) + (c.Damage.SinceHit < .6f ? 8f : 0) + (Mathf.Abs(c.Model.Slip) > 30f ? 5f : 0);
            AimBlocked = !ok;
        }

        void StepCarGun(Vector2 aim, float dt)
        {
            foreach (var e in Danny.Gun.Step(dt))
            {
                if (e == GunEvent.Fired)
                {
                    // the hand rides the car's bumps: the point aimed at wanders with the speed
                    float speed = Car.Speed / Mathf.Max(1f, Car.Type.@params.max_speed);
                    Vector2 wobble = new Vector2(Mathf.Sin(swayTime * 7.1f) * Mathf.Sin(swayTime * 2.3f), Mathf.Sin(swayTime * 5.3f + 1f)) * (24f * speed);
                    gunfire.FireFrom(Danny, Car, Window, aim + wobble, Sway);
                }
                GunDid?.Invoke(e);
            }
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
            if (c != null) { c.Release(); c.Driven = c.StrikesPeople = false; c.Occupant = c.Companion = null; }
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
