using System;

namespace Chicago.Simulation
{
    /// <summary>How one vehicle handles. Field names match Data/vehicles.json, exported from the original game.</summary>
    [Serializable]
    public class DrivingParams
    {
        public float max_speed, acceleration, coast_deceleration, brake_deceleration;
        public float reverse_max_speed, reverse_acceleration;
        public float turn_rate_degrees, full_steer_speed, grip;
        public float handbrake_deceleration, handbrake_grip_scale, handbrake_turn_scale;
        public float throttle_rise_time, throttle_fall_time, accel_falloff;
        public float steer_rise_time, steer_return_time;
        public float min_turn_radius, high_speed_turn_scale;
        public float wall_tangent_retention, wall_friction, wall_align, wall_glance_angle, wall_restitution, wall_align_rate;
        public float car_restitution, parked_friction;
        public float contact_yaw_factor, contact_front_factor, contact_yaw_max, contact_yaw_damping, car_half_length;
        public float wheelbase, rear_axle, max_wheel_angle, crawl_wheel_angle, crawl_lock_speed, cornering_grip, tyre_grip;
        public float brake_rise_time, mass;
    }
}
