using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// The original's deterministic top-down driving model. Steering turns the car round its rear axle,
    /// velocity keeps its momentum and is pulled towards the heading by the tyres' grip.
    /// </summary>
    public class CarModel
    {
        const float StopSpeed = 1f;

        public readonly DrivingParams P;
        public float Heading, YawRate, SteerLevel, DriveLevel, BrakeLevel, Slip;
        public Vector2 Velocity;

        public CarModel(DrivingParams p) { P = p; }

        public Vector2 Forward => MapMath.FromAngle(Heading);
        public float ForwardSpeed => Vector2.Dot(Velocity, Forward);

        float PullAt(float speed, float pull, float top)
        {
            if (P.accel_falloff <= 0f || top <= 0f) return pull;
            float r = Mathf.Clamp01(Mathf.Abs(speed) / top);
            return pull * (1f - P.accel_falloff * r * r);
        }

        static float Towards(float v, float target, float dt, float time) =>
            time <= 0f ? target : Mathf.MoveTowards(v, target, dt / time);

        void TurnWheel(float dt, float command)
        {
            float target = Mathf.Clamp(command, -1f, 1f);
            bool returning = Mathf.Abs(target) < Mathf.Abs(SteerLevel)
                || (SteerLevel != 0f && Mathf.Sign(target) != Mathf.Sign(SteerLevel));
            SteerLevel = Towards(SteerLevel, target, dt, returning ? P.steer_return_time : P.steer_rise_time);
        }

        /// <summary>Full lock at a forward speed (degrees): a little more at a crawl.</summary>
        public float LockDegrees(float speed)
        {
            if (P.crawl_wheel_angle <= 0f || P.crawl_lock_speed <= 0f) return P.max_wheel_angle;
            float t = Mathf.Clamp01((Mathf.Abs(speed) - P.crawl_lock_speed) / P.crawl_lock_speed);
            return Mathf.Lerp(P.crawl_wheel_angle, P.max_wheel_angle, t);
        }

        public float WheelAngle => LockDegrees(ForwardSpeed) * Mathf.Deg2Rad * SteerLevel;

        float RoadYaw(float speed, float level, bool handbrake)
        {
            float curvature = Mathf.Tan(LockDegrees(speed) * Mathf.Deg2Rad * Mathf.Clamp(level, -1f, 1f)) / P.wheelbase;
            float v2 = speed * speed;
            if (P.cornering_grip > 0f && v2 > 1f)
            {
                float limit = P.cornering_grip / v2;
                if (handbrake) limit *= P.handbrake_turn_scale;
                curvature = Mathf.Clamp(curvature, -limit, limit);
            }
            return speed * curvature;
        }

        float SteerFactor(float speed)
        {
            float a = Mathf.Abs(speed), f = 1f, full = 0f;
            if (P.min_turn_radius > 0f) full = P.min_turn_radius * P.turn_rate_degrees * Mathf.Deg2Rad;
            else if (P.full_steer_speed > 0f) full = P.full_steer_speed;
            if (full > 0f) f = Mathf.Clamp01(a / full);
            if (P.high_speed_turn_scale < 1f && P.max_speed > full)
            {
                float r = Mathf.Clamp01((a - full) / (P.max_speed - full));
                f *= Mathf.Lerp(1f, P.high_speed_turn_scale, r * r);
            }
            return speed < -StopSpeed ? -f : f;
        }

        /// <summary>One step with a driver: throttle pulls (or brakes while rolling back), brake stops and then reverses.</summary>
        public void Update(float dt, float steer, bool throttle, bool brake, bool handbrake)
        {
            TurnWheel(dt, steer);
            float turn;
            if (P.wheelbase > 0f) turn = RoadYaw(ForwardSpeed, SteerLevel, handbrake);
            else
            {
                turn = SteerLevel * P.turn_rate_degrees * Mathf.Deg2Rad * SteerFactor(ForwardSpeed);
                if (handbrake) turn *= P.handbrake_turn_scale;
            }
            Heading = MapMath.Wrap(Heading + turn * dt);
            ApplyYaw(dt);

            Vector2 fwdDir = Forward, sideDir = MapMath.Orthogonal(fwdDir);
            float fwd = Vector2.Dot(Velocity, fwdDir), side = Vector2.Dot(Velocity, sideDir);
            bool pulling = !handbrake && throttle != brake && (throttle || fwd <= StopSpeed);
            DriveLevel = Towards(DriveLevel, pulling ? 1f : 0f, dt, pulling ? P.throttle_rise_time : P.throttle_fall_time);
            bool pressed = (brake && (throttle || fwd > StopSpeed)) || (throttle && fwd < -StopSpeed);
            BrakeLevel = !pressed ? 0f : Towards(BrakeLevel, 1f, dt, P.brake_rise_time);
            float braking = P.brake_deceleration * BrakeLevel;

            if (handbrake) fwd = Mathf.MoveTowards(fwd, 0f, P.handbrake_deceleration * dt);
            else if (throttle && !brake)
            {
                if (fwd < -StopSpeed) fwd = Mathf.MoveTowards(fwd, 0f, braking * dt);
                else if (fwd < P.max_speed) fwd = Mathf.Min(fwd + PullAt(fwd, P.acceleration, P.max_speed) * DriveLevel * dt, P.max_speed);
                else fwd = Mathf.MoveTowards(fwd, P.max_speed, P.coast_deceleration * dt);
            }
            else if (brake && !throttle)
            {
                if (fwd > StopSpeed) fwd = Mathf.MoveTowards(fwd, 0f, braking * dt);
                else if (fwd > -P.reverse_max_speed)
                    fwd = Mathf.Max(fwd - PullAt(fwd, P.reverse_acceleration, P.reverse_max_speed) * DriveLevel * dt, -P.reverse_max_speed);
                else fwd = Mathf.MoveTowards(fwd, -P.reverse_max_speed, P.coast_deceleration * dt);
            }
            else if (brake) fwd = Mathf.MoveTowards(fwd, 0f, braking * dt);
            else fwd = Mathf.MoveTowards(fwd, 0f, P.coast_deceleration * dt);

            float gripScale = handbrake ? P.handbrake_grip_scale : 1f;
            float pivot = P.wheelbase > 0f ? -turn * P.rear_axle : 0f;
            side = pivot + (side - pivot) * Mathf.Exp(-P.grip * gripScale * dt);
            if (P.tyre_grip > 0f) side = Mathf.MoveTowards(side, pivot, P.tyre_grip * gripScale * dt);
            Slip = side - pivot;
            Velocity = fwdDir * fwd + sideDir * side;
        }

        /// <summary>Nobody at the wheel: a shoved car scrubs to a stop.</summary>
        public void UpdateParked(float dt)
        {
            ApplyYaw(dt);
            Velocity = Vector2.MoveTowards(Velocity, Vector2.zero, P.parked_friction * dt);
        }

        void ApplyYaw(float dt)
        {
            if (YawRate == 0f) return;
            Heading = MapMath.Wrap(Heading + YawRate * dt);
            YawRate *= Mathf.Exp(-P.contact_yaw_damping * dt);
            if (Mathf.Abs(YawRate) < 0.01f) YawRate = 0f;
        }

        /// <summary>Response to a wall with outward normal; returns the share of the along-wall speed kept.</summary>
        public float WallCollision(Vector2 normal, float dt)
        {
            float into = Vector2.Dot(Velocity, normal);
            if (into >= 0f) return 1f;
            Vector2 tangent = Velocity - normal * into;
            float keep = P.wall_tangent_retention;
            if (P.wall_friction >= 0f)
                keep = Mathf.Clamp01(1f - P.wall_friction * -into / Mathf.Max(tangent.magnitude, 0.001f));
            Velocity = tangent * keep - normal * (into * P.wall_restitution);
            if (P.wall_align > 0f && tangent.magnitude > 1f)
            {
                float angle = Mathf.Atan2(-into, tangent.magnitude);
                float glance = 1f - Mathf.Clamp01(angle / (P.wall_glance_angle * Mathf.Deg2Rad));
                if (glance > 0f)
                {
                    Vector2 along = tangent.normalized;
                    if (Vector2.Dot(Forward, along) < 0f) along = -along;
                    float turn = MapMath.AngleDifference(Heading, MapMath.Angle(along)) * P.wall_align * glance;
                    if (P.wall_align_rate > 0f) turn = Mathf.Clamp(turn, -P.wall_align_rate * dt, P.wall_align_rate * dt);
                    Heading = MapMath.Wrap(Heading + turn);
                }
            }
            return keep;
        }

        /// <summary>Contact between two cars (normal from b to a): momentum shared by mass, each turned by where it was struck.</summary>
        public static void CarCollision(CarModel a, CarModel b, Vector2 normal, Vector2 contact, Vector2 centreA, Vector2 centreB)
        {
            float closing = Vector2.Dot(a.Velocity - b.Velocity, normal);
            if (closing >= 0f) return;
            float restitution = (a.P.car_restitution + b.P.car_restitution) * 0.5f;
            float ma = Mathf.Max(0.1f, a.P.mass), mb = Mathf.Max(0.1f, b.P.mass);
            float impulse = -(1f + restitution) * closing * ma * mb / (ma + mb);
            a.Velocity += normal * (impulse / ma);
            b.Velocity -= normal * (impulse / mb);
            a.ContactYaw(contact - centreA, normal * (impulse / ma));
            b.ContactYaw(contact - centreB, -normal * (impulse / mb));
        }

        void ContactYaw(Vector2 r, Vector2 j)
        {
            if (P.contact_yaw_factor <= 0f) return;
            float along = Vector2.Dot(r, Forward) / P.car_half_length;
            float where = P.contact_front_factor;
            if (along < 0f) where = Mathf.Lerp(P.contact_front_factor, 1f, Mathf.Clamp01(-along / 0.6f));
            float kick = P.contact_yaw_factor * where * MapMath.Cross(r, j) / (P.car_half_length * P.car_half_length);
            YawRate = Mathf.Clamp(YawRate + kick, -P.contact_yaw_max, P.contact_yaw_max);
        }
    }
}
