using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: the red arrows round Danny (Hud.Threats) toward the police he knows are after him: a copper he has had on his
    /// screen in the last half minute, one close enough that his whistle and his shouting carry, the squad car's siren on
    /// his tail. Only while he is wanted or somebody is hunting him; never a copper on his rounds, never the plainclothesmen
    /// at their watch (they are not the precinct's beat men, and he has no way of knowing where they stand), never anybody
    /// on another floor or up in the street while he is below it.
    /// </summary>
    public partial class Game
    {
        readonly Dictionary<Officer, float> copperSeen = new();
        internal readonly List<Vector2> threatsAt = new();
        readonly List<Officer> threatCoppers = new();
        const float RememberCopper = 30f, HearCopper = 650f, HearSiren = 1600f;

        void Threats(float dt)
        {
            threatsAt.Clear();
            var all = threatCoppers;
            all.Clear();
            all.AddRange(Police.Officers);
            if (Police.Car != null) all.AddRange(Police.Car.Men);
            bool hunted = Police.Wanted > 0;
            foreach (var o in all) hunted |= !o.Down && o.Brain.Hunting;
            if (!hunted || Talk.Going || Player.Danny.Down) { hud.Threats(threatsAt, Player.DrawnPos, !Player.OnFoot, View, dt); return; }
            Rect seen = View.View;
            foreach (var o in all)
            {
                if (o.Down || !o.Body.Active || Police.Hidden(o)) continue;
                if (Police.Shown(o) && seen.Contains(o.Body.Pos)) { copperSeen[o] = Time.time; continue; }
                if (!o.Brain.Hunting) continue;
                bool known = copperSeen.TryGetValue(o, out float t) && Time.time - t < RememberCopper;
                bool heard = (o.Body.Pos - Player.Pos).magnitude < HearCopper;
                if (known || heard) threatsAt.Add(o.Body.Pos);
            }
            var squad = Police.Car;
            if (squad?.Car != null && squad.Car.Active && squad.Pursuing && !squad.OnFoot && Rooms.Level == 0 && !seen.Contains(squad.Car.Pos) && (squad.Car.Pos - Player.Pos).magnitude < HearSiren)
                threatsAt.Add(squad.Car.Pos);
            if (copperSeen.Count > 60) copperSeen.Clear();
            hud.Threats(threatsAt, Player.DrawnPos, !Player.OnFoot, View, dt);
        }
    }
}
