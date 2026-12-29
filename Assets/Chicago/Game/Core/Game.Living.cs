using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U015: a night's work as it is done in the streets. What is said about it is LivingTalk's and what it pays is Livelihood's;
    /// here are the doors to stand at, the men who come for a case of whiskey, the police who look at it, the car left at a
    /// garage, the hooks on the docks, and the people at the ordinary doors who owe.
    /// </summary>
    public partial class Game
    {
        class LivingAct { public string What, Id; }

        /// <summary>A man in the way of a job: he comes, he says his piece, and then it is fists or it is not.</summary>
        class Trouble { public Livelihood.Job Job; public Person Man; public float T; public bool Spoke, Fled, Fought; }

        Trouble trouble;
        Person caller, doorstep;
        Vector2 callerTo;
        float callerDue, exposure, offDoorSaid;
        string doorstepWho = "";
        DynamicQuads parcels;
        int livingSeed;

        void MakeLiving(Transform actors)
        {
            parcels = new DynamicQuads(actors, "Parcels", Art.World(new Look("props/crate", Lit.Street)), Z.Order(Z.Prop, 7));
            Livelihood.Named = PlaceWords;
            Conversations.Names["foreman"] = "The foreman";
            foreach (var s in Encounters.All) Conversations.Names["enc:" + s.Id] = s.Title;
            Talk.Did += (who, page) =>
            {
                if (page.Effects.TryGetValue("living", out var what)) LivingDid(what);
                if (page.Effects.TryGetValue("encounter", out var how)) EncounterDid(how);
            };
            MakeEncounters(actors);
        }

        void BeginLiving()
        {
            Rackets.Debts.Begin(Rackets.Night);
            Rackets.Living.Mend(Rackets);
            EndTrouble();
            if (caller != null) caller.Active = false;
            if (doorstep != null) doorstep.Active = false;
            doorstepWho = "";
            exposure = 0;
            EndEncounter();
            BeginLots();
            BeginEncounters();
        }

        void NewNightLiving() { objectiveDue = 0; encounterDue = 40f; }

        // ------------------------------------------------------------------ places, by name and by door

        string PlaceWords(string place)
        {
            if (place.StartsWith("site:")) return $"the site on {SiteOf(place[5..])?.Plot.Street}";
            if (place == "site") return "the site";
            if (place.StartsWith("zone/")) return Rackets?.Orgs.Zones.Find(z => z.Id == place[5..])?.Name ?? "the docks";
            return Rooms.PlaceOf(place)?.Plan.name ?? place;
        }

        Vector2? PlaceAt(string place)
        {
            if (string.IsNullOrEmpty(place)) return null;
            if (place.StartsWith("site:")) return SiteOf(place[5..])?.View?.Outside;
            return DoorOf(place) ?? StreetDoorOf(place);
        }

        /// <summary>Behind the bollard on the north docks.</summary>
        static Vector2 ParcelAt => Corners["northdock"] + new Vector2(26f, 18f);

        Vector2? WhereTo(Livelihood.Job j) => j.Ready ? j.From == "foreman" ? PlaceAt(j.Place) : WhereIs(j.From) ?? (j.From == "u_brody" ? BrodyAt : null) : j.Kind == Livelihood.Smuggle && j.Step == "fetch" ? ParcelAt : PlaceAt(j.Place);

        /// <summary>The compact line under whatever else Danny is about, and where it leads.</summary>
        (string line, Vector2? at, string place) WorkInHand()
        {
            var jobs = Rackets.Living.Jobs;
            if (jobs.Count == 0) return ("", null, "");
            var j = jobs[0];
            string line = string.Join("\n", jobs.Select(Livelihood.Line));
            return (line, WhereTo(j), j.Ready ? Conversations.Names.TryGetValue(j.From, out var n) ? n : "" : PlaceWords(j.Place));
        }

        List<string> LivingLines()
        {
            var r = Rackets;
            var lines = new List<string>();
            foreach (var j in r.Living.Jobs) lines.Add("  Work: " + Livelihood.Line(j));
            foreach (var o in r.Living.Owing.Where(o => o.Value > 0)) lines.Add($"  You kept {Rackets.Dollars(o.Value)} of {(Conversations.Names.TryGetValue(o.Key, out var n) ? n : o.Key)}'s, and it's known.");
            foreach (var d in r.Debts.Book.Where(d => d.Known).OrderByDescending(d => d.Missed).Take(5)) lines.Add("  " + r.Debts.Line(d) + ".");
            foreach (var s in r.Seen.Secrets.OrderByDescending(s => s.Night).Take(3)) lines.Add($"  You know {s.Text}.{(s.Told.Count > 0 ? " It's been told." : "")}");
            foreach (var l in r.Lots.Lots.Where(l => l.Stage != Properties.Standing && r.Night - l.Since <= 3 && l.Since > 1).Take(2)) lines.Add("  " + Properties.Words(Properties.Of(l.Id), l.Stage));
            return lines;
        }

        // ------------------------------------------------------------------ what the talk did

        void LivingDid(string what)
        {
            objectiveDue = 0;
            string[] v = what.Split(':');
            if (v[0] == "took" && Rackets.Living.Jobs.Find(j => j.Id.ToString() == v[1]) is { } job)
            {
                if (job.Place == "site") job.Place = "site:" + (crewAt?.Plot.Id ?? lotSites.Find(s => s.View is { Open: true })?.Plot.Id ?? "");
                hud.Notice(Livelihood.Line(job));
            }
            else if (v[0] == "quit") EndTrouble();
        }

        void Over(Livelihood.Job j, string how, string words, float heat = 0)
        {
            Rackets.Living.Fail(j, Rackets, how);
            if (heat > 0) Rackets.Underworld.AddHeat(heat);
            hud.Notice(words);
            objectiveDue = 0;
        }

        // ------------------------------------------------------------------ every step

        void TickLiving(float dt, bool playing)
        {
            TickLots(dt, playing);
            TickEncounter(dt, playing);
            TickStunned(dt);
            if (caller != null && caller.Active)
            {
                caller.Tick(dt);
                if (Toward(caller, callerTo)) caller.Active = false;
            }
            if (doorstep != null && doorstep.Active)
            {
                doorstep.Tick(dt);
                doorstep.AimPoint = Player.Pos;
                if (!doorstep.Down && Talk.Who != doorstepWho) { doorstep.Active = false; sounds.PlayAt("places/door", doorstep.Pos, -12f, 1.1f); }
            }
            if (!playing) return;
            TickTrouble(dt);
            var jobs = Rackets.Living.Jobs;
            for (int i = jobs.Count - 1; i >= 0; i--)
            {
                if (i >= jobs.Count) continue;
                var j = jobs[i];
                switch (j.Kind)
                {
                    case Livelihood.Guard when j.Step == "go": Guarding(j, dt); break;
                    case Livelihood.Watch when j.Step == "go": Watching(j, dt); break;
                    case Livelihood.Bootleg or Livelihood.Smuggle when j.Step == "go": Carrying(j, dt); break;
                    case Livelihood.Protection or Livelihood.Collect when j.Carried > 0: MayBeRobbed(j); break;
                }
            }
        }

        /// <summary>A sound of this milestone, or the nearest thing there already is until it has been recorded (Tools/audio/u015_sounds.py).</summary>
        string Near(string name) => sounds.Has(name) ? name : name switch
        {
            "site/hammer" => "works/wrench", "site/saw" => "crime/pry", "site/rubble" => "places/crate_down", "site/mixer" => "vehicles/engine/four_idle",
            "encounter/pour" or "encounter/drag" => "fight/drag", "encounter/envelope" => "poker/cards", _ => name
        };

        bool Outdoors => Rooms.Current == null && Subway.Riding == null;

        void Guarding(Livelihood.Job j, float dt)
        {
            if (!Outdoors || PlaceAt(j.Place) is not { } at || Talk.Going || fightDial.Going) return;
            float far = (Player.Pos - at).magnitude;
            if (far > 170f)
            {
                if (j.Spent > 1 && far < 400f && Time.time - offDoorSaid > 20f) { offDoorSaid = Time.time; hud.Notice("You're off the door."); }
                return;
            }
            int before = (int)(j.Spent / 5f);
            j.Spent += dt;
            if ((int)(j.Spent / 5f) != before) objectiveDue = 0;
            if (trouble == null && j.Risk > 0 && j.Spent > Livelihood.GuardFor * .4f)
            {
                bool comes = Draw.Hash("prowler", j.Id, j.Night) % 100 < 35 + j.Risk * 60;
                j.Risk = 0;
                if (comes) Send(j, at, "Nobody said there'd be a man here. Move along, will you?");
                else hud.Notice("Somebody slows down across the street, looks at you, and thinks better of it.");
            }
            if (j.Spent < Livelihood.GuardFor || trouble != null) return;
            j.Step = "back";
            hud.Notice("That's your time. Nothing missing.");
            objectiveDue = 0;
        }

        void Watching(Livelihood.Job j, float dt)
        {
            if (!Outdoors || PlaceAt(j.Place) is not { } at || Talk.Going) return;
            float far = (Player.Pos - at).magnitude;
            if (far > 460f || Player.GunOut) return;
            if (far < 75f)
            {
                if (Time.time - offDoorSaid > 15f) { offDoorSaid = Time.time; hud.Notice("Too close. You might as well knock."); }
                return;
            }
            int before = (int)(j.Spent / 5f);
            j.Spent += dt;
            if ((int)(j.Spent / 5f) != before) objectiveDue = 0;
            if ((callerDue -= dt) <= 0 && (caller == null || !caller.Active))
            {
                callerDue = 11f;
                Visit(at);
            }
            if (j.Spent < Livelihood.WatchFor) return;
            j.Step = "back";
            hud.Notice("Three went in and one came out. You have what you need.");
            objectiveDue = 0;
        }

        /// <summary>Somebody calls at a door: along the pavement and in.</summary>
        void Visit(Vector2 door)
        {
            int seed = ++livingSeed * 7919;
            string look = "characters/" + new[] { "patron_man", "gangster", "clerk", "lady" }[livingSeed % 4];
            Vector2? from = null;
            for (int k = 0; k < 6 && from == null; k++)
            {
                Vector2 q = door + new Vector2((k % 2 == 0 ? 1 : -1) * (320f - k / 2 * 60f), 0);
                if (city.IsOpenGround(q, 16f) && Sees(q, door)) from = q;
            }
            if (from == null) return;
            caller = Cast(caller, "caller", look, seed, from.Value, door);
            callerTo = door;
        }

        static bool Sees(Vector2 a, Vector2 b) => Police.Sight(a, b);

        Person Cast(Person p, string id, string look, int seed, Vector2 at, Vector2 facing)
        {
            string fig = Appearances.Of(look, seed);
            if (p == null || p.Down) p = new Person(cityActors, id, look, fig, seed);
            else p.Dress(look, fig, seed, false);
            p.OnPavement = true;
            p.Solid = true;
            p.Place(at, MapMath.Angle(facing - at));
            p.Active = true;
            return p;
        }

        // ------------------------------------------------------------------ a case under his arm

        void Carrying(Livelihood.Job j, float dt)
        {
            if (!Outdoors) return;
            // on foot it can be seen; in a car it is only a car, unless they want him anyway
            Officer looking = null;
            if (Player.OnFoot || Police.Wanted > 0)
                foreach (var o in Police.Officers)
                    if (!o.Down && (o.Body.Pos - Player.Pos).sqrMagnitude < 190f * 190f && Police.Sees(o, Player.Pos)) { looking = o; break; }
            float was = exposure;
            exposure = looking != null ? exposure + dt : Mathf.Max(0, exposure - dt * .5f);
            if (looking != null) looking.Body.Glance(Player.Pos, 1f);
            if (was < 2f && exposure >= 2f) { hud.Say(looking.Body, "What's in the box, pal?"); hud.Notice("He's looking at what you're carrying. Keep walking."); }
            if (exposure >= 6f)
            {
                exposure = 0;
                Over(j, "lost it to the police", "\"I'll look after that,\" says the policeman. He will, too.", .8f);
                return;
            }
            MayBeRobbed(j);
        }

        /// <summary>Once a job, on the last stretch or soon after: somebody else has heard about it.</summary>
        void MayBeRobbed(Livelihood.Job j)
        {
            if (trouble != null || j.Risk <= 0 || !Outdoors || !Player.OnFoot || Police.Wanted > 0 || Talk.Going || enc != null) return;
            if (WhereTo(j) is not { } to || (to - Player.Pos).magnitude is > 700f or < 160f) return;
            bool comes = Draw.Hash("robbed", j.Id, j.Night, j.Carried) % 100 < j.Risk * 70;
            j.Risk = 0;
            if (comes) Send(j, Player.Pos, j.Carried > 0 ? "That's a lot to be carrying about. I'll take half the weight." : "That looks heavy. Give it here.");
        }

        void Send(Livelihood.Job j, Vector2 at, string words)
        {
            for (int k = 0; k < 16; k++)
            {
                Vector2 q = at + MapMath.FromAngle(k * 2.4f) * (300f - k * 6f);
                if (!city.IsOpenGround(q, 16f) || !Sees(q, at)) continue;
                int seed = Draw.Hash("trouble", j.Id);
                trouble = new Trouble { Job = j, Man = Cast(null, "stickup", "characters/gangster", seed, q, at) };
                trouble.Man.OnPavement = false;
                troubleWords = words;
                return;
            }
        }
        string troubleWords = "";

        void EndTrouble()
        {
            if (trouble == null) return;
            if (!trouble.Man.Down) trouble.Man.Active = false;
            trouble = null;
        }

        void TickTrouble(float dt)
        {
            if (trouble == null) return;
            var t = trouble;
            var man = t.Man;
            t.T += dt;
            man.Tick(dt);
            if (man.Down) { trouble = null; return; }   // shot: he is the law's business now
            float far = (man.Pos - Player.Pos).magnitude;
            if (t.Fled)
            {
                man.Move = (man.Pos - Player.Pos).normalized;
                man.Running = true;
                man.AimPoint = man.Pos + man.Move * 60f;
                if (far > 700f || !View.View.Contains(man.Pos)) EndTrouble();
                return;
            }
            if (fightDial.Going || t.Fought) return;
            if (Player.GunOut && far < 260f) { t.Fled = true; hud.Say(man, "All right! All right. Wrong fella."); return; }
            if (!Outdoors || !Player.OnFoot || t.T > 45f || far > 900f) { EndTrouble(); return; }
            if (Talk.Going) { man.Move = Vector2.zero; return; }
            if (!t.Spoke && far < 170f) { t.Spoke = true; Aloud(man, troubleWords); }
            if (far > 34f) { Toward(man, Player.Pos); man.Running = far > 200f; return; }
            man.Move = Vector2.zero;
            t.Fought = true;
            Fight(man, "a man who's heard about it", won =>
            {
                if (won) { man.GoDown(20f); trouble = null; stunned.Add(man); hud.Notice("He won't be back tonight."); return; }
                if (t.Job.Kind == Livelihood.Guard) { t.Job.Spent = -1; t.Job.Step = "back"; hud.Notice("By the time you're up, there's a pane gone and a drawer empty. You'll have to say so."); objectiveDue = 0; }
                else if (t.Job.Carried > 0) { int lost = t.Job.Carried / 2; t.Job.Carried -= lost; hud.Notice($"He's gone, and {Rackets.Dollars(lost)} with him. It wasn't yours."); objectiveDue = 0; }
                else Over(t.Job, "robbed on the way", "He's gone, and so is what you were carrying.");
                t.Fled = true;
            });
        }

        /// <summary>Men lying where they were knocked down, until Danny has gone.</summary>
        readonly List<Person> stunned = new();
        void TickStunned(float dt)
        {
            for (int i = stunned.Count - 1; i >= 0; i--)
            {
                stunned[i].Tick(dt);
                if (stunned[i].Down || View.View.Contains(stunned[i].Pos) && (stunned[i].Pos - Player.Pos).magnitude < 1200f) { if (stunned[i].Down) stunned.RemoveAt(i); continue; }
                stunned[i].Active = false;
                stunned.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ what can be done, here and now

        bool Deliverable(Livelihood.Job j) => j.Kind == Livelihood.Wheels && j.Step == "go" && lastDriven != null && !Gone(lastDriven) && lastDriven.Type.id == j.Target && lastDriven.Owner is not ("danny" or "lefty")
            && PlaceAt(j.Place) is { } at && (lastDriven.Pos - at).magnitude < 190f;

        void LivingTargets(Room room, Vector2 me)
        {
            EncounterTargets(room, me);
            if (room != null) return;
            LotTargets(me);
            foreach (var j in Rackets.Living.Jobs)
            {
                if (j.Kind == Livelihood.Smuggle && j.Step == "fetch") Add(TargetKind.Living, new LivingAct { What = "parcel", Id = j.Id.ToString() }, ParcelAt, (ParcelAt - me).magnitude, 34f, -.1f, "Pick up the parcel");
                if (j.Kind == Livelihood.Dock && j.Step == "go" && PlaceAt(j.Place) is { } dock) Add(TargetKind.Living, new LivingAct { What = "hooks", Id = j.Id.ToString() }, dock, (dock - me).magnitude, 60f, 0, $"Take a turn on the hooks ({Livelihood.Hooks - (int)j.Spent} to go)");
                if (Deliverable(j) && PlaceAt(j.Place) is { } door) Add(TargetKind.Living, new LivingAct { What = "car", Id = j.Id.ToString() }, door, (door - me).magnitude, 60f, -.1f, "Hand over the car");
            }
            if (Clock.Hour is < 7f and >= 1f) return;
            foreach (var d in Rackets.Debts.Book)
            {
                if (!d.AtDoor || !d.Known || d.Mood == "fled" || PlaceAt(d.Place) is not { } at) continue;
                float far = (at - me).magnitude;
                if (far < 140f) Add(TargetKind.Living, new LivingAct { What = "knock", Id = d.Id }, at, far, 38f, -.05f, Rooms.Say("Knock for ", d.Name));
            }
        }

        bool Live(LivingAct a)
        {
            var j = int.TryParse(a.Id, out int id) ? Rackets.Living.Jobs.Find(x => x.Id == id) : null;
            switch (a.What)
            {
                case "bill": ReadBill(a.Id); return true;
                case "encounter": SpeakUp(); return true;
                case "parcel":
                    if (j == null) return false;
                    j.Step = "go";
                    Rackets.Affairs.Know(j.Place);
                    sounds.PlayAt("places/crate_down", Player.Pos, -8f);
                    hud.Notice(Livelihood.Line(j));
                    objectiveDue = 0;
                    return true;
                case "hooks":
                    if (j == null) return false;
                    j.Spent++;
                    PassHours(50f);
                    bool last = j.Spent >= Livelihood.Hooks;
                    if (last) j.Step = "back";
                    hud.BlackCard((last ? "The whistle goes. Somebody has to open your fingers for you." : j.Spent < 2 ? "Coffee, in sacks. By the twentieth you've stopped smelling it." : "Pig iron. It doesn't smell of anything.") + $"\n\n{Clock.Text}", 3f);
                    objectiveDue = 0;
                    return true;
                case "car": return HandOver(j);
                case "knock": return AtTheDoor(a.Id);
            }
            return false;
        }

        bool HandOver(Livelihood.Job j)
        {
            if (j == null || !Deliverable(j)) return false;
            var c = lastDriven;
            if (Police.Wanted > 0) { hud.Notice("Not with the police behind you."); return true; }
            int bad = c.Damage.Level.Max();
            float share = bad >= 3 ? 0 : bad == 2 ? .6f : bad == 1 ? .9f : 1f;
            if (share <= 0 || c.Burning) { Over(j, "brought a wreck", "\"I said a car,\" says a voice from the door. It shuts."); return true; }
            Swallow(c);
            sounds.PlayAt("zone/commercial_shutter", Player.Pos, -6f);
            int pay = Rackets.Living.Finish(j, Rackets, share);
            sounds.Play("places/register", -6f);
            hud.Notice(share < 1 ? $"It's walked round twice, and somebody puts a thumb in the dent. {Rackets.Dollars(pay)}." : $"The doors shut behind it. {Rackets.Dollars(pay)}, and it was never here.");
            objectiveDue = 0;
            return true;
        }

        /// <summary>He knocks, and somebody who owes comes to the door.</summary>
        bool AtTheDoor(string id)
        {
            var d = Rackets.Debts.Get(id);
            if (d == null) return false;
            var pl = Rooms.PlaceOf(d.Place);
            sounds.PlayAt("street/knock", Player.Pos, -4f);
            if (pl == null || !d.Open && d.Mood != "paid" || d.Mood == "hiding" && Draw.Hash("in", id, Rackets.Night) % 3 != 0)
            {
                hud.Notice(d.Mood == "hiding" ? "A curtain moves. A tap is turned off. Nobody comes." : "Nobody comes.");
                return true;
            }
            var door = pl.Plan.doors.FirstOrDefault(x => !x.inner) ?? pl.Plan.doors[0];
            Vector2 step = Room.Outside(pl.Plan, door, 2f);
            doorstep = Cast(doorstep, d.Who, "characters/" + (d.Look != "" ? d.Look : "patron_man"), Draw.Hash("face", d.Id), step, Player.Pos);
            doorstep.Solid = false;
            doorstepWho = d.Who;
            Talk.With(d.Who, null);
            return true;
        }

        // ------------------------------------------------------------------ pictures

        void DrawLiving(float dt)
        {
            DrawLots();
            if (caller is { Active: true }) caller.Draw(city, View, light);
            if (doorstep is { Active: true }) doorstep.Draw(city, View, light);
            if (trouble != null && trouble.Man.Active) trouble.Man.Draw(city, View, light);
            foreach (var p in stunned) p.Draw(city, View, light);
            if (Rackets != null && Rooms.Level >= 0)
                foreach (var j in Rackets.Living.Jobs)
                    if (j.Kind == Livelihood.Smuggle && j.Step == "fetch") parcels.Add(ParcelAt, new Vector2(15, 12), .3f, Color.white);
            parcels.Flush();
            DrawEncounter(dt);
        }
    }
}
