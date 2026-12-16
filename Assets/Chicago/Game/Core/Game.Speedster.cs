using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U004: Lefty Moran's speedster at his kerb on Pruitt Street (the original's LeftysCarDirector, M015). Danny can take
    /// it like any car; if Lefty sees him take it or drive it - or a copper saw it and the word reaches Lefty by the next
    /// evening - Lefty goes for him on sight until the car is back at the kerb. If it just goes missing, Lefty notices and
    /// lets it go when it turns up. A line in the casebook once Lefty knows.
    /// </summary>
    public partial class Game
    {
        const float HomeReach = 140f;
        float speedsterLook;

        Car Speedster => Parked.Find(c => c.Owner == "lefty");

        bool LeftyOk => !LeftyDead && !Lefty.Down && Lefty.Body.Active;
        bool LeftySees(Vector2 at) => LeftyOk && (Lefty.Body.Pos - at).magnitude < RivalBrain.Sight;

        void TickSpeedster(float dt)
        {
            if ((speedsterLook -= dt) > 0) return;
            speedsterLook = .25f;
            var c = Speedster;
            if (c == null) return;
            var m = Rackets.LeftyCar;
            bool home = (c.Pos - SpeedsterHomePos).magnitude < HomeReach;
            if (Player.Car == c)
            {
                if (Police.Wanted > 0) m.Word = true;   // a copper on his tail: the story reaches Lefty by tomorrow
                if (!m.Grudge && LeftySees(c.Pos)) LeftySaw((c.Pos - SpeedsterHomePos).magnitude < HomeReach * 1.5f ? "saw_taken" : "saw_driving");
                return;
            }
            if (home)
            {
                if (m.Knows == "danny" && !m.Returned)
                {
                    m.BringBack();
                    Rackets.Memory.Remember("lefty", "returned_car", Rackets.Night);
                    Rackets.Rumours.Start("lefty_car_back", "lefty", Rackets.Night, "Lefty's speedster");
                    if (LeftyOk) Lefty.Brain.Grudge = false;
                    hud.Notice("Lefty's speedster is back at his kerb.");
                }
                else if (m.Knows == "gone") m.BringBack();
            }
            else if (m.Knows == "" && LeftySees(SpeedsterHomePos)) m.LearnGone(Rackets.Night);   // his kerb, empty
        }

        Vector2 SpeedsterHomePos => city.Data.cars != null ? FindHome() : Vector2.zero;
        Vector2 home;
        Vector2 FindHome()
        {
            if (home != Vector2.zero) return home;
            foreach (var c in city.Data.cars) if (c.owner == "lefty") home = c.pos;
            return home;
        }

        void LeftySaw(string how)
        {
            var r = Rackets;
            if (!r.LeftyCar.LearnDanny(how, r.Night)) return;
            r.Memory.Remember("lefty", "took_car", r.Night, how);
            r.Rumours.Start("lefty_car", "lefty", r.Night, "Lefty's speedster");
            Lefty.Brain.Provoke(Player.Pos);
            Lefty.Brain.Grudge = true;
            hud.Notice(how == "saw_taken" ? "Lefty Moran saw you take his car!" : "Lefty Moran sees you in his car!");
            hud.Say(Lefty.Body, how == "saw_taken" ? "Hey! HEY! That's my car!" : "That's my car, Mercer! You're a dead man!");
        }

        /// <summary>A new night: the copper's story reaches Lefty; a car not at the kerb is missed; a grudge held.</summary>
        void NewNightSpeedster()
        {
            var m = Rackets.LeftyCar;
            var c = Speedster;
            if (c != null && LeftyOk)
            {
                if (m.Word && !m.Grudge)
                {
                    if (m.LearnDanny("word", Rackets.Night)) { Rackets.Memory.Remember("lefty", "took_car", Rackets.Night, "word"); Rackets.Rumours.Start("lefty_car", "lefty", Rackets.Night, "Lefty's speedster"); }
                }
                else if ((c.Pos - SpeedsterHomePos).magnitude >= HomeReach && m.Knows == "") m.LearnGone(Rackets.Night);
            }
            m.Word = false;
            ApplyGrudge();
        }

        void ApplyGrudge() { if (LeftyOk && Rackets.LeftyCar.Grudge) Lefty.Brain.Grudge = true; }

        void SpeedsterCase(List<CaseEntry> into)
        {
            var m = Rackets.LeftyCar;
            if (m.Knows != "danny") return;   // what Lefty knows or doesn't, Danny can't tell until Lefty shows it
            var c = CaseSheet("leftys_car", "Lefty's speedster", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Active, "");
            c.Things.Add("Lefty Moran's speedster");
            c.Persons.Add("Lefty Moran - his corner outside Doyle's Garage");
            c.Places.Add("Lefty's kerb, Pruitt Street");
            c.Known.Add(m.How switch { "saw_taken" => "Lefty saw you take it.", "saw_driving" => "Lefty saw you driving it.", "word" => "Lefty heard it from a copper.", _ => "Lefty knows you took it." });
            if (m.Returned)
            {
                c.State = CaseEntry.States.Done;
                c.Standing = "Back at his kerb. Lefty's cooled off.";
            }
            else
            {
                c.Standing = c.Objective = "Lefty knows you took his car. He'll go for you on sight.";
                CaseLead(c, "Bring it back to his kerb and he might let it go.");
                CaseMark(c, SpeedsterHomePos, "Lefty's kerb");
            }
            into.Add(c);
        }
    }
}
