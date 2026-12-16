using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>Field names match Data/pistol.json, exported from the original game.</summary>
    [Serializable]
    public class GunRules
    {
        public string display_name = ".45 automatic", look = "weapons/pistol", sound = "weapons/pistol_shot";
        public int magazine = 7, spare_rounds = 14;
        public float fire_interval = .28f, reload_time = 1.5f, draw_time = .18f, trigger_buffer = .3f;
        public float bullet_speed = 1600f, bullet_range = 640f, spread_degrees = 1.2f, noise_radius = 720f;
        public float[] muzzle_offset = { 23f, 3f };
        /// <summary>U003: Eddie's Thompson keeps firing while the trigger is held, and climbs off the aim.</summary>
        public bool automatic;
        public float recoil_degrees, recoil_max, recoil_recovery = 10f;
        public Vector2 Muzzle => new(muzzle_offset[0], muzzle_offset[1]);
    }

    public enum GunEvent { Drawn, Fired, Empty, Reload, Reloaded }

    /// <summary>The handgun's own state. The trigger only fires a gun already in hand; it never draws one.</summary>
    public class Gun
    {
        public enum States { Holstered, Drawing, Ready, Reloading }

        public readonly GunRules Rules;
        public States State;
        public int Ammo, Spare;
        /// <summary>The trigger is held down (an automatic keeps firing).</summary>
        public bool Held;
        /// <summary>How far the recoil has thrown the aim off, in degrees (added to the spread).</summary>
        public float Kick;
        float timer, cooldown, pull = -1f;
        readonly List<GunEvent> events = new();

        public Gun(GunRules rules) { Rules = rules; Ammo = rules.magazine; Spare = rules.spare_rounds; }

        public bool IsDrawn => State != States.Holstered;

        public void Draw()
        {
            if (State != States.Holstered) return;
            State = States.Drawing;
            timer = Rules.draw_time;
            pull = -1f;
        }

        public void Holster() { State = States.Holstered; pull = -1f; Held = false; }

        public void Trigger()
        {
            if (State == States.Drawing || State == States.Ready) pull = Rules.trigger_buffer;
        }

        public bool StartReload()
        {
            if (State != States.Ready || Spare <= 0 || Ammo >= Rules.magazine) return false;
            State = States.Reloading;
            timer = Rules.reload_time;
            return true;
        }

        public void AddSpare(int n)
        {
            Spare += n;
            if (Ammo == 0) StartReload();
        }

        public List<GunEvent> Step(float dt)
        {
            events.Clear();
            cooldown = Mathf.Max(0, cooldown - dt);
            Kick = Mathf.Max(0, Kick - Rules.recoil_recovery * dt);
            if (Rules.automatic && Held && State == States.Ready && Ammo > 0 && pull < 0) pull = dt;   // held down: the next round as soon as the last has cleared
            if (pull >= 0) pull -= dt;
            if (State == States.Drawing)
            {
                timer -= dt;
                if (timer <= 0) { State = States.Ready; events.Add(GunEvent.Drawn); }
            }
            else if (State == States.Reloading)
            {
                timer -= dt;
                if (timer <= 0)
                {
                    int take = Mathf.Min(Rules.magazine - Ammo, Spare);
                    Ammo += take;
                    Spare -= take;
                    State = States.Ready;
                    events.Add(GunEvent.Reloaded);
                }
            }
            if (State != States.Ready || pull < 0 || cooldown > 0) return events;
            pull = -1f;
            if (Ammo == 0) events.Add(GunEvent.Empty);
            else
            {
                Ammo--;
                cooldown = Rules.fire_interval;
                Kick = Mathf.Min(Rules.recoil_max, Kick + Rules.recoil_degrees);
                events.Add(GunEvent.Fired);
            }
            if (Ammo == 0 && StartReload()) events.Add(GunEvent.Reload);
            return events;
        }
    }
}
