using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Somebody out on the street: a body, the mind that moves it, and their hours.</summary>
    public class Pedestrian
    {
        public readonly Person Body;
        public PedestrianBrain Brain;
        public Pedestrian Companion;
        public string[] Lines;
        public Vector2? Visit;          // a door they are walking to, to go in
        public Pedestrian Pair;         // the other half of a couple: they leave together
        /// <summary>Which resident this is (the crowd's people).</summary>
        public int Citizen = -1;
        /// <summary>Not seen again tonight.</summary>
        public bool Lost;
        readonly Vector2 start;
        readonly WalkerData spec;
        readonly int seed;
        float side = 1f, swap;

        public Pedestrian(Transform parent, WalkerData spec, Vector2[] route, Vector2 at, int seed)
            : this(new Person(parent, "Passer-by", spec.look, Appearances.Of(spec.look, seed), seed, spec.kind == "carry"), spec, route, at, seed) { }

        public Pedestrian(Person body, WalkerData spec, Vector2[] route, Vector2 at, int seed)
        {
            this.spec = spec;
            this.seed = seed;
            start = at;
            Lines = spec.lines ?? new string[0];
            Body = body;
            Body.OnPavement = true;
            Body.ShotAt += (p, hit, dir) => Brain.Scare(p.Pos, hit - dir * 200f);
            NewBrain(route);
            Body.Place(at, spec.face ?? 0);
        }

        void NewBrain(Vector2[] route)
        {
            Brain = new PedestrianBrain(route, seed) { Kind = spec.kind ?? "stroll", Carrying = spec.kind == "carry" };
            if (Brain.Kind == "stand") { Brain.Spot = start; Brain.Face = MapMath.FromAngle(spec.face ?? Mathf.PI * .5f); }
            else Brain.NearestOnRoute(start);
        }

        public bool OutAt(float minute) => spec.hours == null || spec.hours.Length < 2 || (minute >= spec.hours[0] && minute < spec.hours[1]);

        /// <summary>A new night: another passer-by walks this way if this one was hurt.</summary>
        public void Reset()
        {
            Lost = false;
            NewBrain(Brain.Route);
            Body.Revive();
            Body.Place(start, spec.face ?? 0);
        }

        public bool CanTalk => Body.Active && !Body.Down && Body.Knocked <= 0 && Lines.Length > 0 && Brain.State != PedestrianBrain.States.Flee;

        public void Tick(float dt, List<MovingCar> cars, Vector2 danny, bool gunOut)
        {
            if (!Body.Active || Body.Down) return;
            Body.ShowCrate = Brain.Carrying && Brain.State != PedestrianBrain.States.Flee;
            if (Body.Touched && Brain.Alarmed) Brain.Blocked();
            Vector2 me = Body.Pos;
            var go = Brain.Update(dt, me, cars, danny, gunOut);
            if (Companion != null && Companion.Body.Active && !Companion.Body.Down && Follows) { Beside(Companion.Body, dt); return; }
            Body.WalkSpeed = go.Speed;
            Body.Move = go.Dir;
            Body.AimPoint = (go.Look - me).magnitude > 4f ? go.Look : me + go.Dir * 40f;
        }

        bool Follows => Brain.State is PedestrianBrain.States.Walk or PedestrianBrain.States.Pause or PedestrianBrain.States.Return;

        /// <summary>Arm in arm: a pace to the side of the one they are with.</summary>
        void Beside(Person lead, float dt)
        {
            Vector2 me = Body.Pos, heading = MapMath.FromAngle(lead.Facing);
            swap -= dt;
            if (swap <= 0 && Body.Touched) { side = -side; swap = 1.5f; }
            Vector2 want = lead.Pos + MapMath.Orthogonal(heading) * (16f * side) - heading * 5f;
            float gap = (want - me).magnitude;
            Body.WalkSpeed = Mathf.Clamp(gap * 2.5f, 0, 85f);
            Body.Move = gap > 3f ? (want - me).normalized : Vector2.zero;
            Body.AimPoint = lead.Speed > 8f ? me + heading * 40f : lead.Pos + heading * 30f;
        }
    }
}
