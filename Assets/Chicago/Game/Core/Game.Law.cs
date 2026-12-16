using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// U003, the underworld: the police, Lefty Moran on his corner, the fistfight, arrests, Danny going down, Eddie's
    /// Thompson, car theft, and what the talk's effects do in the street. The rules live in Chicago.Simulation; this
    /// joins them to the bodies, the HUD and the save.
    /// </summary>
    public partial class Game
    {
        public Police Police { get; private set; }
        public Lefty Lefty { get; private set; }
        FightDial fightDial;
        Officer collaring;
        bool fightPress, fightWaiting;
        float downFor;
        readonly List<Car> jacked = new();
        readonly HashSet<string> shotTonight = new();

        void MakeLaw(Transform actors)
        {
            Police = new Police(whole, actors, Crews.Roads, gunfire, Player, sounds, Life, vehicles);
            Lefty = new Lefty(actors, gunfire, Player);
            Player.Cars = new List<Car>(Parked);
        }

        void WireLaw()
        {
            fightDial = new FightDial(hud.Canvas.transform, sounds) { Shake = s => View.Shake(s), Commotion = Onlookers };
            MakeJournal();
            Police.Rackets = () => Rackets;
            Police.DannyIndoors = () => Rooms.Current != null;
            Police.Daylight = () => Clock.Daylight;
            Police.View = () => View.View;
            Police.Notice += hud.Notice;
            Police.Say = (who, line) =>
            {
                hud.Say(who, line);
                string v = "voice/town/" + Talk.Slug(line);
                if (sounds.Clip(v) != null) sounds.PlayAt(v, who.Pos, -4f, 1f, 600f, Bus.Voice);
            };
            Police.Arrests += Collared;
            Incidents.Opened += Police.Incident;
            Incidents.Name(Lefty.Body, "Lefty Moran");
            Lefty.ShotByDanny += dead =>
            {
                Rackets.Job.ShotLefty(Rackets, dead);
                if (dead) hud.Notice("Lefty Moran is down, and he isn't getting up.");
            };
            Player.Entered += Took;
            Player.StreetCar = Carjack;
            Player.GunDid += e => { if (e is GunEvent.Reload && Player.Danny.Gun == Player.Thompson) sounds.Play("weapons/pistol_reload", -2f, .8f); };
            Talk.Context += x =>
            {
                x.LeftyDead = LeftyDead;
                x.LeftyHurt = Lefty.Hurt;
                x.Thompson = Player.Thompson != null && Player.Danny.Gun == Player.Thompson && Player.GunOut;
                var body = Player.Danny.Condition;
                x.Treatment = body.TreatmentPrice();
                x.WorstTreatment = body.WorstPrice();
                x.Untreated = body.Untreated;
                x.Dressed = body.Dressed;
                x.Wounds = body.Worst;
                x.ReadPepik = Talk.Met.Contains("hall_board");
            };
            Talk.Did += Effects;
            Talk.Chose += (who, answer) =>
            {
                if (who.StartsWith("arrest:") && answer == "run" && collaring != null) { Police.Broke(collaring); collaring = null; hud.Notice("You twist free!"); }
            };
            gunfire.Struck += (shooter, what, at) =>
            {
                // one of the city's named people, shot by Danny: they remember, the talk goes round, Rourke hears (once a night)
                if (shooter != Player.Danny || what is not Person p || p == Player.Danny || p == Lefty.Body) return;
                if (!Conversations.Names.ContainsKey(p.Id) || !shotTonight.Add(p.Id)) return;
                Rackets.ShotPerson(p.Id);
            };
            foreach (var c in Parked) RunsDown(c);
        }

        /// <summary>U003: the other jobs and errands (Game.Missions.cs) add their casebook lines here.</summary>
        partial void MissionCases(List<CaseEntry> into);
        /// <summary>U003: the other jobs and errands step with the game (Game.Missions.cs).</summary>
        partial void TickMissions(float dt, bool playing);
        partial void BeginMissions(SaveGame from);
        partial void NewNightMissions();
        partial void SaveMissions(SaveGame s);
        partial void DrawMissions();
        partial void MissionInteract(ref bool used);
        partial void MissionPrompt(ref string prompt, ref Vector2? ring);
        partial void MissionEffects(string who, Page page);

        bool LeftyDead =>Rackets.Job.Attempts.Exists(a => a.How == "gun" && a.Result == "killed");

        /// <summary>Danny's car struck somebody: a copper who saw it comes.</summary>
        void RunsDown(Car c) => c.Struck += (p, impact) => { if (c == Player.Car && p != null) Police.RunDown(p.Pos, c.Pos, p.Down || impact > 150f); };

        // ------------------------------------------------------------------ a night

        void BeginLaw(SaveGame from)
        {
            shotTonight.Clear();
            collaring = null;
            fightWaiting = false;
            downFor = 0;
            foreach (var c in jacked) { Life.Extra.Remove(c); Player.Cars.Remove(c); c.Destroy(); }
            jacked.Clear();
            Police.Reset(Rackets.Night);
            Lefty.Reset(LeftyDead);
            Player.Pistol = Player.Danny.Gun;
            Player.Carry(Rackets.Loan.Out ? new Gun(GunLoan.Rules()) { Ammo = Rackets.Loan.Ammo, Spare = Rackets.Loan.Spare } : null);
            if (from?.Law is { } law)
            {
                // the police were after him when he saved: the nearest copper still goes to where they last had him
                if (law.Hunted && Police.Officers.Count > 0) Police.Report(new Vector2(law.X, law.Y), "", 2f, "lost");
                if (law.Holding == "thompson" && Player.Thompson != null) { Player.Pistol.Holster(); Player.Danny.Gun = Player.Thompson; }
                journal.Followed = law.Followed ?? "";
            }
            BeginMissions(from);
        }

        void NewNightLaw()
        {
            foreach (var line in Rackets.Underworld.NewNight(Rackets.Night)) Debug.Log("[police] " + line);
            Police.Reset(Rackets.Night);
            Lefty.Reset(LeftyDead);
            shotTonight.Clear();
            NewNightMissions();
        }

        void SaveLaw(SaveGame s)
        {
            if (Player.Thompson != null) { Rackets.Loan.Ammo = Player.Thompson.Ammo; Rackets.Loan.Spare = Player.Thompson.Spare; }
            s.Ammo = Player.Pistol.Ammo;
            s.Spare = Player.Pistol.Spare;
            s.Law = new SaveGame.LawState { Hunted = Police.Wanted >= 2, X = Player.Pos.x, Y = Player.Pos.y, Holding = Player.Danny.Gun == Player.Thompson && Player.Thompson != null ? "thompson" : "", Followed = journal.Followed };
            SaveMissions(s);
        }

        // ------------------------------------------------------------------ every step

        void TickLaw(float dt, bool playing)
        {
            bool policeTalk = Talk.Going && (Talk.Who?.StartsWith("beat:") == true || Talk.Who?.StartsWith("arrest:") == true);
            if (collaring != null && !Talk.Going)
            {
                // Esc out of an arrest is twisting free
                Police.Broke(collaring);
                collaring = null;
                hud.Notice("You twist free!");
            }
            Police.Tick(dt, Clock.Minute, policeTalk || !playing || fightDial.Going);
            Lefty.Held = (Talk.Going && Talk.Who == "lefty") || fightDial.Going;
            Lefty.Tick(dt, Rooms.Current != null);
            if (fightWaiting && !Talk.Going && playing)
            {
                fightWaiting = false;
                bool tip = Rackets.Job.Learned.Contains("tip");
                fightDial.Start(Player.Danny, Lefty.Body, Lefty.Name, (tip ? 24f : 0) + Courage, Lefty.Hurt ? .85f : 1f, won =>
                {
                    Talk.With("lefty", null, won ? "job_fight_won" : "job_fight_lost");
                    if (won) Lefty.Body.Knocked = 2f;
                });
            }
            fightDial.Tick(dt, fightPress);
            fightPress = false;
            if (playing) Down(dt);
            TickMissions(dt, playing);
        }

        bool LawBusy => fightDial.Going;

        void LawKeys()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            if (fightDial.Going && (GameInput.Pressed(Key.Space) || (m != null && m.leftButton.wasPressedThisFrame))) fightPress = true;
        }

        void DrawLaw()
        {
            Police.Draw(city, View, light, sky.Lamps);
            Lefty.Draw(city, View, light);
            DrawMissions();
        }

        string Followed()
        {
            var (text, _) = Rackets.Job.Objective();
            if (text == "" && Rackets.Loan.Out && Rackets.Loan.Overdue(Rackets.Night)) return "Eddie wants his Thompson back (Lindqvist Hardware).";
            return text;
        }

        float objectiveDue;

        void RefreshLaw()
        {
            if (!(Mode is Modes.Playing or Modes.Paused) || Time.unscaledTime < objectiveDue) return;
            objectiveDue = Time.unscaledTime + .4f;
            Objective();
        }

        // ------------------------------------------------------------------ E in the street

        bool LawInteract()
        {
            bool used = false;
            MissionInteract(ref used);
            if (used) return true;
            if (Rooms.Current != null) return false;
            Vector2 me = Player.Danny.Pos;
            if (!Lefty.Down && !Lefty.Hostile && Lefty.Body.Active && (Lefty.Body.Pos - me).magnitude < 46f) { Talk.With("lefty", null); return true; }
            foreach (var o in Police.Officers)
                if (!o.Down && !o.Brain.Hunting && o.Body.Active && (o.Body.Pos - me).magnitude < 46f) { Talk.With("beat:" + o.District, null); return true; }
            return false;
        }

        string LawPrompt(out Vector2? ring)
        {
            ring = null;
            string mission = "";
            MissionPrompt(ref mission, ref ring);
            if (mission != "") return mission;
            if (Rooms.Current != null) return "";
            Vector2 me = Player.Danny.Pos;
            if (!Lefty.Down && !Lefty.Hostile && Lefty.Body.Active && (Lefty.Body.Pos - me).magnitude < 46f) { ring = Lefty.Body.Pos; return "E   Talk to Lefty Moran"; }
            foreach (var o in Police.Officers)
                if (!o.Down && !o.Brain.Hunting && o.Body.Active && (o.Body.Pos - me).magnitude < 46f) { ring = o.Body.Pos; return "E   Talk to " + o.Name; }
            return "";
        }

        // ------------------------------------------------------------------ what the talk did

        void Effects(string who, Page page)
        {
            foreach (var e in page.Effects)
                switch (e.Key)
                {
                    case "thompson":
                        if (e.Value == "lent") Player.Carry(new Gun(GunLoan.Rules()) { Ammo = GunLoan.Loaded, Spare = GunLoan.SpareRounds });
                        else if (e.Value == "returned") Player.Carry(null);
                        break;
                    case "fight": fightWaiting = true; break;
                    case "heat": Rackets.Underworld.AddHeat(1f); break;
                    case "treat":
                        Player.Danny.Condition.Treat();
                        sounds.Play("places/cup", -10f);
                        hud.Notice("Patched up properly. Good as new - near enough.");
                        break;
                    case "treat_worst":
                        Player.Danny.Condition.TreatWorst();
                        sounds.Play("places/cup", -10f);
                        hud.Notice("The holes are closed. The scrapes will heal with sleep.");
                        break;
                    case "arrest":
                        if (e.Value == "taken") Cells();
                        else if (e.Value == "bribed" && collaring != null) { Police.LetGo(collaring); collaring = null; }
                        break;
                }
            MissionEffects(who, page);
        }

        // ------------------------------------------------------------------ the arm of the law

        void Collared(Officer o)
        {
            if (Talk.Going || Player.Danny.Down || fightDial.Going || !Player.OnFoot || collaring != null) return;
            collaring = o;
            Player.Holster();
            Onlookers(Player.Pos, "arrest");
            Talk.With("arrest:" + o.District, null);
        }

        /// <summary>
        /// U003, new to the port: Danny went quietly. A night in the cells: the fine, the Thompson and the rye taken off him,
        /// Rourke hears of it; he walks out in the morning, the precinct a little cooler.
        /// </summary>
        void Cells()
        {
            var o = collaring;
            collaring = null;
            string district = o != null && o.District != "squad" ? o.District : whole.At(Player.Pos).id;
            Talk.End();
            int fine = Mathf.Min(Rackets.Fine, Mathf.Max(0, Rackets.Money));
            Rackets.Money -= fine;
            Rackets.Fines += fine;
            var words = new List<string> { "A night in the cells at the precinct house.", $"The desk sergeant fined you {Rackets.Dollars(fine)}." };
            if (Rackets.Loan.Out) { Rackets.Loan.Lose(); Player.Carry(null); words.Add("They kept Eddie's Thompson. Eddie keeps your deposit."); }
            if (Rackets.Bottles > 0) { Rackets.Bottles = 0; words.Add("The rye went down the drain."); }
            Rackets.Arrested(district);
            Rackets.Underworld.AddHeat(-1.5f);
            Police.StandDown();
            var spawn = Array1(district);
            Sleep("morning", string.Join("\n", words));
            if (Player.Car != null) Player.StepOut(spawn.pos, spawn.face);
            Put(spawn.pos, spawn.face);
            Save(0);
        }

        (Vector2 pos, float face) Array1(string district)
        {
            foreach (var d in whole.Districts) if (d.id == district) return (d.spawn, d.spawn_facing);
            return (data.spawn, data.spawn_facing);
        }

        /// <summary>
        /// Danny down (the original's Casualties.player_down): never killed. He comes to on Doc Pettibone's table an hour
        /// later, patched up in a hurry and lighter by the Doc's fee; the police think the matter is closed.
        /// </summary>
        void Down(float dt)
        {
            var d = Player.Danny;
            if (!d.Down) { downFor = 0; return; }
            downFor += dt;
            if (downFor < 2.5f) return;
            downFor = 0;
            Talk.End();
            collaring = null;
            if (Player.Car != null) Player.StepOut(Player.Car.Pos, Player.Car.Heading);
            Police.StandDown();
            if (!Lefty.Down) Lefty.Brain.Reset();
            d.Condition.PatchUp();
            d.Revive();
            d.Condition.PatchUp();
            d.Gun.Holster();
            Rackets.Advance(60f);
            if (Clock.Advance(60f)) TurnOver();
            int fee = Rackets.PayDoctor(Rackets.CollapseFee);
            var vet = Rooms.PlaceOf("vet");
            Vector2 spot = vet != null && vet.Plan.spots.Length > 0 ? vet.Plan.spots[0].pos : data.spawn;
            d.Place(spot, -Mathf.PI * .5f);
            Rooms.Follow(spot, true, true);
            View.Snap(spot);
            string words = $"You came to on Doc Pettibone's table.\nHe dressed you in a hurry and took {Rackets.Dollars(fee)} for his trouble.";
            if (d.Condition.IsHurt) words += "\nStill sore. Pay him to treat it properly, or sleep it off.";
            hud.BlackCard($"{words}\n\n{Clock.Weekday(Rackets.Night)} {Clock.Period.ToUpperInvariant()}\n{Clock.Text}", 4.5f);
            Save(0);
        }

        // ------------------------------------------------------------------ cars that aren't his

        /// <summary>Danny got into a parked car that isn't his: the first time, it is a theft, and somebody may have seen.</summary>
        void Took(Car c)
        {
            if (c.Owner == "danny" || jacked.Contains(c)) return;
            int i = Parked.IndexOf(c);
            if (i < 0 || !Rackets.Thefts.GetIn(i)) return;
            bool squad = c.Type.id == "police";
            Rackets.Memory.Remember("rourke", "took_car", Rackets.Night);
            bool seen = Police.Theft(c.Pos, false, squad);
            // a passer-by who saw it shouts, and runs for the police
            Pedestrian witness = null;
            foreach (var w in Life.Everyone())
                if (w.Body.Active && !w.Body.Down && (w.Body.Pos - c.Pos).magnitude < CarThefts.WitnessRange && Police.Clear(w.Body.Pos, c.Pos)) { witness = w; break; }
            if (witness != null)
            {
                hud.Say(witness.Body, c.Owner != "" && c.Owner != "the police" ? "Hey! That's not your car!" : "Thief! Police!");
                Rackets.Thefts.Witnessed++;
                Police.Report(c.Pos, whole.At(c.Pos).id, 10f, "car theft", .5f);
            }
            if (seen || witness != null) hud.Notice(squad ? "You've taken a police car, and somebody saw." : "Somebody saw you take it.");
        }

        /// <summary>E beside a car of the street's with its driver at the wheel, stopped or crawling: Danny pulls the driver out.</summary>
        bool Carjack()
        {
            Vector2 me = Player.Danny.Pos;
            Motor best = null;
            float bestD = 40f;
            foreach (var m in Life.Flow.Motors)
            {
                var c = m.Car;
                if (c == null || !c.Active || c.Speed > 30f || c.Damage.EngineDead) continue;
                float d = c.DistanceTo(me);
                if (d < bestD) { best = m; bestD = d; }
            }
            if (best == null)
            {
                // a car he took before tonight, left standing
                foreach (var c in jacked) if (c.Active && !c.Driven && c.DistanceTo(me) < 40f) { Player.Enter(c); return true; }
                return false;
            }
            var car = best.Car;
            Life.Flow.Abandon(best);
            car.Release();
            Life.Extra.Add(car);
            Life.Flow.Changed = true;
            jacked.Add(car);
            Player.Cars.Add(car);
            RunsDown(car);
            Player.Enter(car);
            Rackets.Thefts.Stolen++;
            Rackets.Memory.Remember("rourke", "took_car", Rackets.Night);
            hud.Notice("You haul the driver out. He runs off yelling for the police.");
            Police.Theft(car.Pos, true, car.Type.id == "police");
            Police.Report(car.Pos, whole.At(car.Pos).id, 8f, "carjacking", .75f);
            return true;
        }
    }
}
