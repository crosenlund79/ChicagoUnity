using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>A moving car as a person on the pavement sees it.</summary>
    public struct MovingCar { public Vector2 Pos, Vel; }

    /// <summary>What a person does next: which way, how fast and what they look at.</summary>
    public struct Intent { public Vector2 Dir, Look; public float Speed; }

    /// <summary>
    /// A passer-by's mind: walks a route at their own pace, gets out of the way of cars (and runs if one
    /// comes after them), runs from gunshots and keeps clear of a man with a gun out.
    /// </summary>
    public class PedestrianBrain
    {
        public enum States { Walk, Pause, Dodge, Watch, Flee, Return, Wary }

        public const float Stroll = 46f;
        const float Run = 125f, Brisk = 85f, Dive = 195f, ScareRange = 650f;

        public Vector2[] Route;
        public int Index, Dir = 1;
        public States State = States.Walk;
        public string Kind = "stroll";
        public Vector2? Spot;
        public Vector2 Face;
        public bool Carrying;
        /// <summary>At a point of the route: another route to go on by (and from where, and which way), or null to walk on.</summary>
        public Func<int, (Vector2[] route, int index, int dir)?> Turn;

        readonly System.Random rng;
        readonly float phase;
        float timer, clock, seen, sinceDodge = 1e9f, turned;
        Vector2 away, watch, threatVel;
        int chased, side = 1;
        bool juked, wallTurned;

        public PedestrianBrain(Vector2[] route, int seed)
        {
            Route = route;
            rng = new System.Random(seed);
            phase = seed % 7;
            Index = Math.Min(1, route.Length - 1);
        }

        float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        static float Pace(string kind) => kind switch { "brisk" => 70f, "drunk" => 30f, "stand" => 0f, "carry" => 58f, _ => Stroll };

        public bool Alarmed => State is States.Dodge or States.Flee;

        public bool Scare(Vector2 me, Vector2 at, float radius = ScareRange, float least = 2.5f, float most = 3.5f)
        {
            if ((me - at).magnitude > radius) return false;
            State = States.Flee;
            away = (me - at).magnitude > 1 ? (me - at).normalized : Vector2.right;
            watch = at;
            timer = Range(least, most);
            return true;
        }

        /// <summary>U010.5: asked to make room: a few quick steps that way, and they look at what asked them.</summary>
        public void Aside(Vector2 to, Vector2 from)
        {
            if (State is States.Flee or States.Dodge) return;
            State = States.Dodge;
            away = to;
            watch = from;
            chased = 0;
            wallTurned = false;
            timer = .8f;
        }

        struct Threat { public bool Any; public Vector2 Pos, Vel, Miss; public float T; }

        static Threat Danger(Vector2 me, List<MovingCar> cars)
        {
            var best = new Threat { T = float.MaxValue };
            foreach (var c in cars)
            {
                float speed2 = c.Vel.sqrMagnitude;
                if (speed2 < 45f * 45f) continue;
                float speed = Mathf.Sqrt(speed2);
                Vector2 rel = me - c.Pos;
                float t = Vector2.Dot(rel, c.Vel) / speed2;
                if (t <= 0 || t > Mathf.Clamp(1.1f + speed / 220f, 1.1f, 2.8f)) continue;
                Vector2 miss = rel - c.Vel * t;
                if (miss.magnitude < 48f + speed * .05f && t < best.T)
                    best = new Threat { Any = true, Pos = c.Pos, Vel = c.Vel, T = t, Miss = miss };
            }
            return best;
        }

        public Intent Update(float dt, Vector2 me, List<MovingCar> cars, Vector2 danny, bool gunOut)
        {
            timer -= dt;
            clock += dt;
            sinceDodge += dt;
            float toDanny = (me - danny).magnitude;
            if (gunOut && State != States.Flee && State != States.Dodge)
            {
                if (toDanny < (110f)) Scare(me, danny, 1e6f, 2f, 3f);
                else if (toDanny < 230f) State = States.Wary;
            }
            var d = Danger(me, cars);
            seen = d.Any ? seen + dt : 0;
            if (d.Any && (seen >= .15f || State == States.Dodge)) DodgeFrom(me, d);

            switch (State)
            {
                case States.Dodge:
                    if (timer > 0) return new Intent { Dir = away, Speed = d.Any && d.T < .7f ? Dive : Run, Look = watch };
                    sinceDodge = 0;
                    if (chased > 0) Scare(me, watch, 1e6f, 1.5f, 2.2f);
                    else { State = States.Watch; timer = .9f; }
                    break;
                case States.Watch:
                    if (timer <= 0) State = States.Return;
                    return new Intent { Look = watch };
                case States.Flee:
                    if (timer <= 0) State = States.Return;
                    return new Intent { Dir = away, Speed = Run, Look = me + away * 50f };
                case States.Wary:
                    if (gunOut && toDanny < 230f) return new Intent { Dir = AwayAlongRoute(me, danny), Speed = Brisk, Look = danny };
                    State = States.Return;
                    break;
                case States.Pause:
                    if (timer <= 0) State = States.Walk;
                    return new Intent { Look = watch };
                case States.Return:
                    Vector2 back = Kind == "stand" ? Spot ?? me : NearestOnRoute(me);
                    if ((me - back).magnitude < 8f) State = States.Walk;
                    else return new Intent { Dir = (back - me).normalized, Speed = Stroll, Look = back };
                    break;
            }
            return Walk(me, dt * 60f);
        }

        void DodgeFrom(Vector2 me, Threat d)
        {
            Vector2 perp = MapMath.Orthogonal(d.Vel).normalized;
            int on = d.Miss.magnitude > 6f ? (Vector2.Dot(perp, d.Miss) > 0 ? 1 : -1) : 0;
            if (State != States.Dodge)
            {
                chased = sinceDodge < 3f ? chased + 1 : 0;
                side = on != 0 ? on : KerbSide(me, perp);
                juked = wallTurned = false;
                turned = 0;
                threatVel = d.Vel;
            }
            else
            {
                float swing = Mathf.Abs(Vector2.Angle(threatVel, d.Vel)) * Mathf.Deg2Rad
                    * Math.Sign(Vector2.Dot(d.Vel.normalized - threatVel.normalized, away));
                turned += swing;
                if (turned > .12f && chased == 0) chased = 1;   // it turned after them: this is a chase
                if (chased > 0 && !juked && d.T < .5f && swing > 0) { side = -side; juked = true; }
            }
            threatVel = d.Vel;
            State = States.Dodge;
            away = perp * side;
            watch = d.Pos;
            timer = .45f;
        }

        /// <summary>A wall stopped them: the other way, once.</summary>
        public void Blocked()
        {
            if (State == States.Flee) { away = MapMath.Rotate(away, rng.Next(2) == 0 ? 1.4f : -1.4f); return; }
            if (State != States.Dodge || wallTurned) return;
            wallTurned = true;
            side = -side;
            away = -away;
        }

        int KerbSide(Vector2 me, Vector2 perp)
        {
            Vector2 best = NearestOnRoute(me, false);
            if (Route.Length < 2 || (me - best).magnitude < 6f) return rng.Next(2) == 0 ? 1 : -1;
            return Vector2.Dot(perp, best - me) > 0 ? 1 : -1;
        }

        Intent Walk(Vector2 me, float steps)
        {
            if (Kind == "stand") return Stand(me);
            if (Route.Length < 2) return new Intent { Look = me };
            Vector2 target = Route[Index] + Keep();
            if ((me - target).magnitude < 6f)
            {
                if (Turn?.Invoke(Index) is { } over)
                {
                    (Route, Index, Dir) = over;
                    return new Intent { Dir = (Route[Index] - me).normalized, Speed = Pace(Kind), Look = Route[Index] };
                }
                int next = Index + Dir;
                if (next < 0 || next >= Route.Length)
                {
                    Dir = -Dir;
                    next = Index + Dir;
                    float rest = Range(1f, 2.5f);
                    if (Kind == "carry") { Carrying = Index == 0; rest = Range(2f, 3.5f); }
                    PauseFor(target + (target - Route[next]) * .2f, rest);
                }
                Index = next;
                target = Route[Index] + Keep();
            }
            else if (Kind == "drunk" && rng.NextDouble() < .006 * steps)
                PauseFor(me + MapMath.Orthogonal(target - me) * (rng.Next(2) == 0 ? 1 : -1), Range(2f, 4.5f));
            else if (Kind != "carry" && rng.NextDouble() < .0015 * steps)
                PauseFor(me + MapMath.Orthogonal(target - me), Range(1.5f, 3f));
            Vector2 go = (target - me).normalized;
            if (Kind == "drunk") go = MapMath.Rotate(go, Mathf.Sin(clock * 1.3f) * .55f + Mathf.Sin(clock * .37f) * .25f);
            return new Intent { Dir = go, Speed = Pace(Kind), Look = me + go * 60f };
        }

        /// <summary>Two-way pavements: each keeps to the right of the way they go (more or less, by temper).</summary>
        Vector2 Keep()
        {
            if (CrowdPlan.KeepRight <= 0 || Route.Length < 2 || Kind == "carry") return Vector2.zero;
            int from = Mathf.Clamp(Index - Dir, 0, Route.Length - 1);
            Vector2 d = Route[Index] - Route[from];
            if (from == Index || d.sqrMagnitude < 1f) return Vector2.zero;
            d.Normalize();
            return new Vector2(-d.y, d.x) * (CrowdPlan.KeepRight * (.6f + .12f * phase));
        }

        Intent Stand(Vector2 me)
        {
            Spot ??= me;
            if ((me - Spot.Value).magnitude > 6f) return new Intent { Dir = (Spot.Value - me).normalized, Speed = Stroll, Look = Spot.Value };
            Vector2 f = Face != Vector2.zero ? Face : new Vector2(0, 1);
            if (Mathf.Repeat(clock + phase, 9f) < 1.4f) f = MapMath.Rotate(f, .9f);   // a glance down the street
            return new Intent { Look = Spot.Value + f * 40f };
        }

        Vector2 AwayAlongRoute(Vector2 me, Vector2 from)
        {
            if (Route.Length < 2) return (me - from).normalized;
            int other = Mathf.Clamp(Index - Dir, 0, Route.Length - 1);
            if ((Route[other] - from).magnitude > (Route[Index] - from).magnitude + 10f) { Dir = -Dir; Index = other; }
            Vector2 go = (Route[Index] - me).normalized;
            return Vector2.Dot(go, (me - from).normalized) < -.2f ? (me - from).normalized : go;
        }

        public void PauseFor(Vector2 lookAt, float seconds) { State = States.Pause; timer = seconds; watch = lookAt; }

        public Vector2 NearestOnRoute(Vector2 p, bool rejoin = true)
        {
            if (Route.Length == 0) return p;
            Vector2 best = Route[0];
            float bestD = float.MaxValue;
            for (int i = 0; i < Route.Length - 1; i++)
            {
                Vector2 q = MapMath.ClosestOnSegment(p, Route[i], Route[i + 1]);
                float dist = (p - q).sqrMagnitude;
                if (dist >= bestD) continue;
                bestD = dist;
                best = q;
                if (rejoin) Index = Dir > 0 ? i + 1 : i;
            }
            return best;
        }
    }
}
