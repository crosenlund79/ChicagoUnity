using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U003's checks, played in the built game (Chicago1932.exe -smoke folder underworld): a crime a copper sees, a witness
    /// who goes for the police, the chase across a district line, losing them, an arrest, the Thompson's burst and reload,
    /// a drive-by the police hear, Rourke's first job from offer to reward, and that the reward survives a save and a load
    /// without being paid twice.
    /// </summary>
    public partial class Smoke
    {
        /// <summary>Game seconds (the screen may be locked and the frame rate low: real seconds would mean less).</summary>
        static IEnumerator InGame(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        Officer Beat(string district) => game.Police.Officers.First(o => o.District == district);

        IEnumerator Underworld()
        {
            yield return Witnessed();
            yield return Lost();
            yield return Arrested();
            yield return Thompson();
            yield return DriveByPolice();
            yield return RourkesJob();
            yield return Busy();
        }

        /// <summary>Danny fires beside the beat copper: he hears it, sees Danny with the gun out, gives chase; the HUD says so.</summary>
        IEnumerator Witnessed()
        {
            var o = Beat("riverside");
            game.Stage(o.Body.Pos + new Vector2(160, 0), 1290, "clear");
            yield return Wait(.5f);
            o = Beat("riverside");
            Check("the riverside beat copper walks his beat", o.Body.Active && !o.Brain.Hunting, o.Body.Pos.ToString());
            Keys.Slot = 1;
            yield return Wait(.4f);
            Look(o.Body.Pos + new Vector2(0, 260));
            Keys.FirePressed = true;
            yield return InGame(1.2f);
            Check("a shot nearby: the copper comes", o.Brain.Hunting, o.Brain.State.ToString());
            yield return InGame(1.5f);
            Check("he knows it was Danny (the gun in his hand)", o.Brain.KnowsHim, o.Brain.State.ToString());
            Check("the wanted line shows", game.Police.Wanted >= 2, "level " + game.Police.Wanted);
            yield return Shot("u003_police_chase");
            // the chase over the district line: Danny runs east out of Riverside
            Keys.Slot = 0;
            string from = game.Police.DistrictAt(o.Body.Pos);
            var other = game.Streets != null ? FindBorder(from) : Vector2.zero;
            Danny.Danny.Place(other, 0);
            yield return Wait(.2f);
            o.Body.Place(other - new Vector2(140, 0), 0);
            o.Brain.LastKnown = other;
            yield return InGame(3f);
            string now = game.Police.DistrictAt(o.Body.Pos);
            Check("he follows over the district line", o.Brain.Hunting && now != o.District, $"{o.District} copper now in {now}, {o.Brain.State}");
        }

        Vector2 FindBorder(string from)
        {
            // a place just inside the next district, on the street: the play areas laid side by side
            foreach (var d in game.Police.Officers.Select(x => x.District).Distinct())
                if (d != from) return game.Police.Officers.First(x => x.District == d).Body.Pos + new Vector2(0, 220);
            return Danny.Pos;
        }

        /// <summary>Out of his sight and into a building: he searches where he lost Danny, then gives it up.</summary>
        IEnumerator Lost()
        {
            var o = game.Police.Officers.First(x => x.Brain.Hunting);
            Danny.Danny.Place(o.Body.Pos + new Vector2(2600, 0), 0);
            float t = 0;
            while (o.Brain.Hunting && t < 40f) { t += .5f; yield return InGame(.5f); }
            Check("he loses Danny and gives it up", !o.Brain.Hunting, $"{t:0.0} s, {o.Brain.State}");
            Check("the wanted line clears", game.Police.Wanted <= 1, "level " + game.Police.Wanted);
        }

        /// <summary>An unarmed copper who knows his man catches him: Danny goes quietly, a night in the cells.</summary>
        IEnumerator Arrested()
        {
            var o = Beat("halloran");
            game.Stage(o.Body.Pos + new Vector2(30, 0), 1290, "clear");
            yield return Wait(.4f);
            o = Beat("halloran");
            int night = game.Rackets.Night, money = game.Rackets.Money;
            o.Brain.WitnessTheft(Danny.Pos);
            float t = 0;
            while (!game.Talk.Going && t < 8f) { t += .2f; o.Brain.LastKnown = Danny.Pos; yield return Wait(.2f); }
            Check("he gets a hand on Danny", game.Talk.Going && game.Talk.Who.StartsWith("arrest:"), $"{t:0.0} s");
            yield return Shot("u003_arrest");
            yield return Through("quiet");
            yield return Through("taken");
            yield return Wait(1f);
            Check("a night in the cells: out in the morning", game.Clock.Hour is >= 7.9f and < 9f && game.Rackets.Arrests == 1, $"{game.Clock.Text}, arrests {game.Rackets.Arrests}");
            Check("the fine is paid", game.Rackets.Money == money - Mathf.Min(Rackets.Fine, money), Rackets.Dollars(money - game.Rackets.Money));
            yield return InGame(5f);
        }

        /// <summary>Eddie's Thompson: taken in hand with 2, held for a burst, reloaded.</summary>
        IEnumerator Thompson()
        {
            game.Stage(Widening.Point(2120, 455), 1290, "clear");
            yield return Wait(.4f);
            game.Rackets.Money += GunLoan.Deposit;
            Check("Eddie lends the Thompson", game.Rackets.BorrowThompson());
            Danny.Carry(new Gun(GunLoan.Rules()) { Ammo = GunLoan.Loaded, Spare = GunLoan.SpareRounds });
            Keys.Slot = 2;
            yield return InGame(.6f);
            var gun = Danny.Danny.Gun;
            Check("2 takes the Thompson in hand", gun == Danny.Thompson && gun.IsDrawn, gun.Rules.display_name);
            Look(Danny.Pos + new Vector2(0, -300));
            Keys.Fire = true;
            Keys.FirePressed = true;
            yield return InGame(.3f);
            yield return Shot("u003_thompson");
            yield return InGame(.5f);
            Keys.Fire = false;
            Check("held, she fires a burst", gun.Ammo <= GunLoan.Loaded - 5, $"{GunLoan.Loaded - gun.Ammo} rounds, kick {gun.Kick:0.0}");
            Keys.Reload = true;
            yield return InGame(gun.Rules.reload_time + .5f);
            Check("and reloads from the spare sticks", gun.Ammo == GunLoan.Loaded && gun.Spare < GunLoan.SpareRounds, $"{gun.Ammo} + {gun.Spare}");
            Keys.Switch = true;
            yield return Wait(.3f);
            Check("Tab goes back to the .45", Danny.Danny.Gun == Danny.Pistol);
            Keys.Slot = 0;
        }

        /// <summary>A crew comes for Danny near the beat copper: he hears the shots and comes.</summary>
        IEnumerator DriveByPolice()
        {
            var o = Beat("riverside");
            game.Stage(o.Body.Pos + new Vector2(300, 0), 1290, "clear");
            yield return Wait(.5f);
            o = Beat("riverside");
            var crew = game.Crews.Send(DriveBys.Of(Danny.Danny, "Danny"), "a crew", 2, Danny.Pos + new Vector2(-500, 0));
            float t = 0;
            string did = "";
            void Heard(DriveBys.Crew c, string what) { if (c == crew) did += $"; {t:0} s {what}"; }
            game.Crews.Did += Heard;
            Danny.Danny.Condition.Safe = true;   // U010.5: a lucky shot that puts him down ends it before the copper is there
            // the gunner fires as the car comes up (the crew's own aim is U002.5's; here: do the police hear a crew's shots)
            while (!o.Brain.Hunting && t < 30f) { t += .5f; if (t > 2f) crew?.Gunner.Gun.Trigger(); if (t % 3 == 0 && crew != null) did += $"; {t:0} s {(crew.Car.Pos - Danny.Pos).magnitude:0} px off, {crew.State}, copper {(o.Body.Pos - Danny.Pos).magnitude:0}"; yield return InGame(.5f); }
            game.Crews.Did -= Heard;
            Danny.Danny.Condition.Safe = false;
            Check("a drive-by brings the police", o.Brain.Hunting, $"{t:0.0} s{did}, {o.Brain.State}; crew {crew?.State}, fired {crew?.Fired}, passes {crew?.Passes}, {(crew == null ? 0 : (crew.Car.Pos - o.Body.Pos).magnitude):0} px from him");
            yield return Shot("u003_driveby_police");
        }

        /// <summary>Rourke's Lindqvist job: offered, taken, the Swede asked, Lefty talked round, reported, paid once.</summary>
        IEnumerator RourkesJob()
        {
            game.Stage(Widening.Point(2120, 455), 1290, "clear");
            yield return Wait(.4f);
            var owl = game.Rooms.Get("copper_owl");
            game.Talk.With("rourke", owl);
            yield return Through("hello", "job_offer", "job_accept");
            game.Talk.End();
            Check("Rourke's job is taken", game.Rackets.Job.Stage == RourkeJob.Stages.Accepted, game.Rackets.Job.Stage.ToString());
            game.Talk.With("lindqvist", game.Rooms.Get("hardware"));
            yield return Through("job_ask");
            game.Talk.End();
            Check("Lindqvist names Lefty", game.Rackets.Job.KnowsCulprit);
            Danny.Danny.Place(game.Lefty.Corner + new Vector2(30, 0), 0);
            yield return Wait(.5f);
            game.Talk.With("lefty", null);
            yield return Shot("u003_lefty");
            yield return Through("job_talk", "job_deal");
            game.Talk.End();
            Check("Lefty is talked round", game.Rackets.Job.Outcome != "", game.Rackets.Job.Outcome);
            int before = game.Rackets.Money + game.Rackets.Held;
            game.Talk.With("rourke", owl);
            yield return Through("job_report", "job_truth");
            game.Talk.End();
            // paid now, or owed out of the next envelope when Rourke's purse is empty (the original's RewardOwed)
            int paid = game.Rackets.Money + game.Rackets.Held - before + game.Rackets.Job.RewardOwed;
            Check("Rourke pays for it", game.Rackets.Job.Stage == RourkeJob.Stages.Reported && paid > 0, $"{Rackets.Dollars(paid)}, {game.Rackets.Job.Verdict}");
            game.Save(2);
            var s = SaveGame.Read(2);
            game.Load(s);
            yield return Wait(.5f);
            int after = game.Rackets.Money + game.Rackets.Held + game.Rackets.Job.RewardOwed;
            game.Talk.With("rourke", owl);
            bool again = game.Talk.Page != null && game.Talk.Page.Choices.Any(c => c.Id == "job_report");
            game.Talk.End();
            Check("after a load: the job stays reported and nobody pays twice", game.Rackets.Job.Stage == RourkeJob.Stages.Reported && !again && after == before + paid,
                $"{game.Rackets.Job.Stage}, {Rackets.Dollars(after)}");
        }

        /// <summary>The frame rate with the police out, by the Owl at night, the copper after Danny.</summary>
        IEnumerator Busy()
        {
            var o = Beat("riverside");
            game.Stage(Widening.Point(2120, 455), 1290, "rain");
            yield return Wait(1.5f);
            o.Brain.Reported(Danny.Pos);
            float t = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            yield return Wait(4f);
            Note($"busy, police out: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - t):0} fps, people {game.Life.Everyone().Count(p => p.Body.Active)}, wanted {game.Police.Wanted}");
            Keys.Slot = -1;
        }
    }
}
