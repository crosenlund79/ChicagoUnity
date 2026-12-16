using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U003: the game side of the other jobs and errands (the original's CafeJobDirector, FreightJobDirector, Errands and
    /// LastSong): the Packard and the blast at Rosie's, the parcel, the crate into a boot and up to Novak's, the film can,
    /// the fight with Walt Haney, the Bird's last song, and their casebook sheets. The rules are the pure Missions in
    /// Rackets; the words are MissionTalk's.
    /// </summary>
    public partial class Game
    {
        static readonly Vector2 DutchAt = Widening.Point(1315, 3889), CrateAt = Widening.Point(1390, 3887), FeeneyAt = Widening.Point(-1985, 455), FilmCanAt = Widening.Point(-3685, 1170);
        const float LastSongMinute = 25 * 60 + 30f, LoadReach = 160f;

        CafeScene cafe;
        SpriteRenderer crateProp, filmCan;
        bool brawlWaiting;
        string lastSong = "";
        float askLeft, filmTime = -1f;
        int lastSongNight = -1;

        Missions M => Rackets.Missions;

        partial void BeginMissions(SaveGame from)
        {
            if (cafe == null)
            {
                cafe = new CafeScene(transform, sounds);
                crateProp = Prop("Dutch's crate", "props/crate", CrateAt, new Vector2(26, 26));
                filmCan = Prop("The Bijou's reel", "props/film_can", FilmCanAt, new Vector2(15, 15));
            }
            cafe.NewNight();
            brawlWaiting = false;
            lastSong = "";
            filmTime = -1f;
            M.BirdAsking = false;
            M.Ensure(Rackets);
            if (from != null)
            {
                M.Cafe.Loaded();
                // a crate in a boot that is not there any more goes back to the kerb, to be loaded again
                if (M.Opportunities.Crate == "loaded" && (M.CrateCar < 0 || M.CrateCar >= Parked.Count)) { M.Opportunities.Crate = "taken"; M.CrateCar = -1; }
            }
        }

        SpriteRenderer Prop(string name, string art, Vector2 at, Vector2 size)
        {
            if (!Art.Has(art)) return null;
            var r = Art.MakeSprite(transform, name, Art.Whole(art), size, Z.Order(Z.Prop, 1));
            r.transform.position = Map.ToUnity(at, 0);
            r.enabled = false;
            return r;
        }

        partial void NewNightMissions()
        {
            cafe?.NewNight();
            lastSong = "";
            M.BirdAsking = false;
            foreach (var (what, outcome) in M.Ensure(Rackets)) Debug.Log($"[errands] {what}: {outcome}");
        }

        partial void SaveMissions(SaveGame s) { }   // all of it lives in Rackets.Missions, saved with Rackets

        // ------------------------------------------------------------------ every step

        partial void TickMissions(float dt, bool playing)
        {
            if (cafe == null || !playing) return;
            var r = Rackets;
            float minute = Clock.Minute;
            M.Ensure(r);
            // the errands' clock: too late is too late
            bool promised = M.Opportunities.ReelPromised;
            foreach (var (what, outcome) in M.Opportunities.Advance(minute))
            {
                M.Over(r, what, outcome);
                if (what == "crate" && outcome == "dropped") hud.Notice("Two o'clock. Novak's shut - Dutch's nephew will be fetching his crate.");
                if (what == "reel" && outcome == "cancelled" && promised) hud.Notice("Eleven o'clock. No reel at the Bijou - the late show's off.");
            }
            M.Freight.Advance(r, minute);
            // Dutch's crate in a boot at Novak's door
            var grocery = Rooms.PlaceOf("grocery");
            M.CrateOutside = M.Opportunities.Crate == "loaded" && M.CrateCar >= 0 && M.CrateCar < Parked.Count && grocery != null
                             && (Parked[M.CrateCar].Pos - Room.Outside(grocery.Plan, grocery.Plan.doors[0], 20f)).magnitude < 260f;
            Cafe(minute, dt);
            Brawl();
            LastSong(dt);
        }

        void Cafe(float minute, float dt)
        {
            var r = Rackets;
            if (minute >= M.Cafe.Due(r.Night) && M.CafeBlasted(r, minute))
            {
                bool watching = (Player.Pos - CafeScene.Car).magnitude <= CafeJob.Watch && !Talk.Going && !fightDial.Going;
                if (watching) { filmTime = 0; Talk.End(); }
                else
                {
                    GoesOff(minute);
                    if ((Player.Pos - CafeScene.Car).magnitude <= 2600f) hud.Notice("A heavy boom rolls over the rooftops from somewhere toward Halloran Square.");
                }
            }
            if (filmTime >= 0) Film(minute, dt);
            cafe.Tick(M.Cafe, r.Night, minute, dt);
        }

        /// <summary>The short film, as words over the bars (the original's camera work is left out): the hush, the flash, the siren.</summary>
        void Film(float minute, float dt)
        {
            float before = filmTime;
            filmTime += dt;
            (float t, string text)[] captions =
            {
                (0f, "Through Rosie's window Vince Duggan is on his second cup, his back to the street."),
                (2.8f, "Marlowe Avenue goes quiet. Somewhere a streetcar bell. A dog."),
                (4f, ""),
                (5.2f, "Every window on the block comes in at once."),
                (7.6f, "Duggan comes out with his napkin still tucked in his collar. He doesn't say a word."),
                (10.2f, "Over toward Halloran Avenue, a siren starts up.")
            };
            string words = "";
            foreach (var c in captions) if (filmTime >= c.t) words = c.text;
            if (before < 4f && filmTime >= 4f) { GoesOff(minute); View.Shake(14f); }
            if (filmTime >= 12f) { filmTime = -1f; hud.Film(false); Save(0); return; }
            hud.Film(true, words);
        }

        /// <summary>
        /// It goes (the original's _goes_off): the flash and the fire, the street scatters, the coppers in earshot come to look
        /// (the one who saw Danny at the car goes after him), and anyone standing too close is hurt.
        /// </summary>
        void GoesOff(float minute)
        {
            var r = Rackets;
            cafe.Blast(r.Night, minute);
            Life.HearGunshot(CafeScene.Car);
            View.Shake(Mathf.Lerp(10f, 1f, Mathf.Clamp01((Player.Pos - CafeScene.Car).magnitude / 1600f)));
            foreach (var o in Police.Officers)
            {
                if (o.Down || (o.Body.Pos - CafeScene.Car).magnitude > 1600f) continue;
                if (M.Cafe.Seen) o.Brain.Suspect(Player.Pos);
                else o.Brain.Reported(CafeScene.Car + new Vector2(-70, 70));
            }
            if (M.Cafe.Seen) { Rackets.Underworld.AddHeat(1.5f); Police.Report(CafeScene.Car, "halloran", 20f, "explosion"); }
            if (Player.OnFoot && (Player.Pos - CafeScene.Car).magnitude <= CafeJob.Danger)
            {
                M.Cafe.CaughtInIt = true;
                Player.Danny.Condition.Hurt("torso", 30);
                Player.Danny.Condition.Hurt("left_arm", 20);
            }
            Save(0);
        }

        /// <summary>The parcel goes under the Packard. A copper who could see the car saw Danny at it.</summary>
        void PlantParcel()
        {
            bool witnessed = false;
            foreach (var o in Police.Officers) if (!o.Down && Police.Sees(o, CafeScene.Car)) witnessed = true;
            if (!M.PlantParcel(Rackets, Clock.Minute, witnessed)) return;
            hud.Notice("You stoop by the running board as if to tie a shoelace, and stand up without the parcel. "
                + "A quarter of an hour, Eddie said. Somewhere to watch from - not too close.");
            Save(0);
        }

        // ------------------------------------------------------------------ Walt Haney's fistfight

        void Brawl()
        {
            if (!brawlWaiting || Talk.Going || fightDial.Going) return;
            brawlWaiting = false;
            var shed = Rooms.Get("freight_shed");
            if (shed == null || !shed.People.TryGetValue("walt", out var walt) || walt.Down || (Player.Pos - walt.Pos).magnitude > 120f) return;
            fightDial.Start(Player.Danny, walt, "Walt Haney", Courage, 1f, won =>
            {
                M.Freight.Fought(Rackets, won);
                Talk.With("walt", shed, won ? "fight_won" : "fight_lost");
                Save(0);
            });
        }

        // ------------------------------------------------------------------ after the last song

        void LastSong(float dt)
        {
            var r = Rackets;
            var owl = Rooms.Current?.Data.id == "copper_owl" ? Rooms.Current : null;
            Person bird = null;
            owl?.People.TryGetValue("bird", out bird);
            switch (lastSong)
            {
                case "asking":
                    askLeft -= dt;
                    if (askLeft <= 0 || owl == null || bird == null || bird.Down) { lastSong = ""; M.BirdAsking = false; }
                    return;
                case "film":
                    if (Talk.Going) return;
                    if (M.BirdScene == "") M.Said(r, "silent");   // walked away from her question: that is an answer too
                    lastSong = "";
                    Save(0);
                    return;
            }
            if (M.BirdScene != "" || lastSongNight == r.Night || Clock.Minute < LastSongMinute || owl == null || bird == null || bird.Down) return;
            if (!Player.OnFoot || Talk.Going || fightDial.Going || !Talk.Met.Contains("bird") || !scape.SongPlaying) return;
            lastSongNight = r.Night;
            scape.StopSong();
            lastSong = "asking";
            askLeft = 40f;
            M.BirdAsking = true;
            hud.Say(bird, "That's the last one, folks. ...Stay a minute, Mercer?");
            hud.Notice("The last song of the night. The Bird steps down from the bandstand.");
        }

        // ------------------------------------------------------------------ E in the street

        partial void MissionInteract(ref bool used)
        {
            if (Rooms.Current != null || !Player.OnFoot || cafe == null) return;
            switch (MissionSpot())
            {
                case "plant": PlantParcel(); used = true; break;
                case "crate":
                    used = true;
                    int best = -1;
                    float near = LoadReach;
                    for (int i = 0; i < Parked.Count; i++)
                    {
                        var c = Parked[i];
                        if (!c.Active || c.Driven || c.Speed > 5f) continue;
                        float d = c.DistanceTo(CrateAt);
                        if (d < near) { near = d; best = i; }
                    }
                    if (best < 0) { hud.Notice("You'll want a car up at the kerb for that. It's a heavy crate."); return; }
                    if (M.Opportunities.LoadCrate())
                    {
                        M.CrateCar = best;
                        sounds.Play("vehicles/door", -3f);
                        hud.Notice("You and Dutch heave the crate into the boot. Novak's Grocery, before two.");
                        Save(0);
                    }
                    break;
                case "film_can":
                    used = true;
                    if (M.Opportunities.FindReel()) { hud.Notice("A flat tin film can, \"BIJOU - LATE\" chalked on the lid. Mr. Feeney's reel."); Save(0); }
                    break;
            }
        }

        partial void MissionPrompt(ref string prompt, ref Vector2? ring)
        {
            if (Rooms.Current != null || !Player.OnFoot || cafe == null) return;
            switch (MissionSpot())
            {
                case "plant": prompt = "E   Slip the parcel under the Packard"; ring = CafeScene.Car; break;
                case "crate": prompt = "E   Load the crate into a car"; ring = CrateAt; break;
                case "film_can": prompt = "E   Pick up the film can"; ring = FilmCanAt; break;
            }
        }

        string MissionSpot()
        {
            Vector2 me = Player.Danny.Pos;
            if (M.Parcels > 0 && M.Cafe.Stage == CafeJob.Stages.Accepted && M.Cafe.CarThere(Rackets.Night, Clock.Minute) && (me - CafeScene.Car).magnitude < 70f) return "plant";
            if (M.Opportunities.Crate == "taken" && (me - CrateAt).magnitude < 60f) return "crate";
            if (M.Opportunities.Reel is "lost" or "looking" && (me - FilmCanAt).magnitude < 40f) return "film_can";
            return "";
        }

        // ------------------------------------------------------------------ what the talk did

        partial void MissionEffects(string who, Page page)
        {
            var r = Rackets;
            foreach (var e in page.Effects)
                switch (e.Key)
                {
                    case "opportunity":
                        switch (e.Value)
                        {
                            case "take_crate": M.Opportunities.TakeCrate(); break;
                            case "take_reel": M.Opportunities.TakeReel(); break;
                            case "deliver_crate": if (M.DeliverCrate(r) > 0 || M.Opportunities.Crate == "delivered") hud.Notice("Dutch's crate delivered."); break;
                            case "return_reel": if (M.ReturnReel(r) > 0) hud.Notice("The late show goes on at the Bijou."); break;
                        }
                        Save(0);
                        break;
                    case "freight":
                        if (e.Value is "accepted" or "learned" or "leon_agrees") hud.Notice(M.Freight.Objective());
                        else if (e.Value == "settled" && M.Freight.CratesOut) { sounds.Play("places/door", -6f); hud.Notice("The Hartmann's crates are going out on the truck. Leon owes you ten dollars."); }
                        if (e.Value is "accepted" or "settled" or "fee") Save(0);
                        break;
                    case "brawl": brawlWaiting = true; break;
                    case "police_threat":
                        // a gun shown in the shed: the shed gang saw it, and one of them goes for the police in a while
                        Police.Report(Player.Pos, "yards", 45f, "threat", .5f);
                        break;
                    case "bird_scene":
                        if (e.Value == "sat") { lastSong = "film"; M.BirdAsking = false; }
                        else Save(0);
                        break;
                    case "cafe":
                        if (e.Value is "accepted" or "reported") Save(0);
                        break;
                }
        }

        // ------------------------------------------------------------------ pictures

        partial void DrawMissions()
        {
            if (cafe == null) return;
            cafe.Draw(light, Clock.Minute);
            bool crate = M.Opportunities.Crate is "waiting" or "taken";
            if (crateProp != null && crateProp.enabled != crate) crateProp.enabled = crate;
            bool can = M.Opportunities.Reel is "lost" or "looking";
            if (filmCan != null && filmCan.enabled != can) filmCan.enabled = can;
        }

        // ------------------------------------------------------------------ the casebook (the original's Casebook sheets)

        static CaseEntry CaseSheet(string id, string title, string who, CaseEntry.Kinds kind, CaseEntry.States state, string standing) =>
            new() { Id = id, Title = title, Giver = who, Kind = kind, State = state, Standing = standing, Objective = standing };

        /// <summary>A mark: the first sure one is where the case points; an unsure one only when there is no sure one.</summary>
        static void CaseMark(CaseEntry c, Vector2? at, string label, bool sure = true)
        {
            if (at == null) return;
            if (c.Where != null && (c.Sure || !sure)) return;
            c.Where = at;
            c.WhereName = label;
            c.Sure = sure;
        }

        static void CaseLead(CaseEntry c, string lead)
        {
            c.Leads.Add(lead);
            if (c.Objective == "" || c.Objective == c.Standing) c.Objective = lead;
        }

        partial void MissionCases(List<CaseEntry> into)
        {
            var r = Rackets;
            if (r == null) return;
            M.Ensure(r);
            CafeCase(into);
            FreightCase(into);
            CrateCase(into);
            ReelCase(into);
            SpeedsterCase(into);
            ErrandHistory(into);
        }

        void CafeCase(List<CaseEntry> into)
        {
            var j = M.Cafe;
            if (j.Stage == CafeJob.Stages.NotOffered) return;
            var c = CaseSheet("cafe", "Duggan's Packard", "Rourke", CaseEntry.Kinds.Assignment, CaseEntry.States.Active, "");
            c.Things.Add("Vince Duggan's Packard");
            c.Persons.Add("Mr. Rourke - wants it dealt with");
            c.Persons.Add("Vince Duggan - owns the Packard; drinks at Rosie's");
            c.Places.Add("Rosie's Café, Marlowe Avenue, Halloran Square");
            c.Known.Add("The Packard stands outside Rosie's Café from ten till two.");
            switch (j.Stage)
            {
                case CafeJob.Stages.Offered:
                    c.State = CaseEntry.States.Available;
                    c.Standing = c.Objective = "Rourke has another job for you. He's waiting on an answer.";
                    CaseLead(c, "Give Rourke your answer at the Copper Owl.");
                    CaseMark(c, DoorOf("copper_owl"), "Rourke");
                    break;
                case CafeJob.Stages.Accepted:
                    c.Known.Add("You took the job.");
                    c.Persons.Add("Eddie - Lindqvist's back room");
                    c.Places.Add("Lindqvist Hardware (Eddie's back room)");
                    if (M.Parcels > 0)
                    {
                        c.Things.Add("Eddie's parcel - in your coat");
                        c.Standing = c.Objective = "The parcel's in your coat. The Packard's outside Rosie's from ten till two.";
                        CaseLead(c, "Under the Packard, then get clear: too close is too close.");
                        CaseMark(c, CafeScene.Car, "Duggan's Packard");
                    }
                    else
                    {
                        c.Standing = c.Objective = "You'll want one of Eddie's parcels first.";
                        c.Unknown.Add("Where to watch from, once it's done.");
                        CaseLead(c, "Eddie sells a parcel in the back of Lindqvist Hardware.");
                        CaseMark(c, DoorOf("hardware"), "Eddie");
                    }
                    break;
                case CafeJob.Stages.Planted:
                    c.Things.Add("Eddie's parcel - under the Packard");
                    c.Standing = c.Objective = "The parcel's under the Packard. Get clear and watch.";
                    CaseLead(c, "The bench in front of Halloran Drugs has a view of the street.");
                    CaseMark(c, CafeScene.Bench, "A place to watch from");
                    break;
                case CafeJob.Stages.Done:
                    c.Standing = c.Objective = "It's done. Rourke will want to hear it from you.";
                    c.Known.Add("The Packard went up outside Rosie's.");
                    if (j.Seen) c.Known.Add("A copper saw you by the car. The police know your face now.");
                    CaseLead(c, "Tell Rourke at the Copper Owl.");
                    CaseMark(c, DoorOf("copper_owl"), "Rourke");
                    break;
                case CafeJob.Stages.Reported:
                    c.State = CaseEntry.States.Done;
                    c.Standing = c.Objective = j.Paid ? "Done, and Rourke paid." : "Done.";
                    c.Known.Add("The Packard went up outside Rosie's.");
                    break;
            }
            into.Add(c);
        }

        static string FreightHow(string how) => how switch
        {
            "squared" => "Leon put the six back, on your word.",
            "paid" => "You paid the six yourself.",
            "leaned" => "You showed Walt your gun.",
            "beaten" => "You beat Walt in a fight.",
            _ => ""
        };

        void FreightCase(List<CaseEntry> into)
        {
            var f = M.Freight;
            if (f.Stage == FreightJob.Stages.NotOffered) return;
            var c = CaseSheet("freight", "Freight doesn't walk", "Your own", CaseEntry.Kinds.Assignment, CaseEntry.States.Active, f.Objective());
            c.Things.Add("Twelve crates of radio cabinets, under a tarpaulin in the freight shed");
            c.Persons.Add("Leon Sobczak - North Branch Freight's night dispatcher");
            c.Places.Add("North Branch Freight - the dispatch office and the freight shed, Riverfront Yards");
            c.Known.Add($"The crates have to go out on the {Missions.Clock(f.Deadline)} truck, or the company puts it on Leon.");
            c.Known.Add("The shed gang won't load them, and nobody's told the company man why.");
            if (f.Knows("consignee")) c.Known.Add($"They're for {FreightJob.Consignee} on State Street.");
            bool why = f.Knows("docked") || f.Knows("walt_said");
            if (why)
            {
                c.Persons.Add("Walt Haney - runs the freight shed");
                c.Known.Add("The company docked Walt's gang six dollars for a crate dropped last week. Walt's holding the freight till it's put right.");
            }
            else
            {
                c.Unknown.Add("Why the shed won't load them.");
                CaseLead(c, "Walt Haney runs the shed. Dutch at the Night Lunch hears the yards' talk. The union hall keeps a noticeboard.");
            }
            if (f.LeonAgreed) c.Known.Add("Leon will put the six back out of petty cash.");
            switch (f.Stage)
            {
                case FreightJob.Stages.Offered:
                    c.State = CaseEntry.States.Available;
                    CaseLead(c, "Leon's waiting on an answer in the dispatch office.");
                    CaseMark(c, DoorOf("dispatch_office"), "Leon Sobczak");
                    break;
                case FreightJob.Stages.Accepted:
                    c.Known.Add("You said you'd see to it.");
                    if (why)
                    {
                        CaseLead(c, "Square it with Leon, pay the six yourself - or settle it with Walt some other way.");
                        CaseMark(c, DoorOf("freight_shed"), "Walt Haney");
                    }
                    else
                    {
                        CaseMark(c, DoorOf("freight_shed"), "The freight shed");
                    }
                    break;
                case FreightJob.Stages.Settled:
                    c.Known.Add("The freight's loaded.");
                    CaseLead(c, "Leon owes you ten dollars.");
                    CaseMark(c, DoorOf("dispatch_office"), "Leon Sobczak");
                    break;
                case FreightJob.Stages.Paid:
                    c.State = CaseEntry.States.Done;
                    c.Standing = c.Objective = ("The freight went out and Leon paid. " + FreightHow(f.How)).Trim();
                    break;
                case FreightJob.Stages.Declined:
                    c.State = CaseEntry.States.Done;
                    c.Standing = c.Objective = "You told Leon it was his problem.";
                    break;
                case FreightJob.Stages.Lapsed:
                    c.State = CaseEntry.States.Failed;
                    c.Standing = c.Objective = "The truck went without the crates. Leon paid the six out of his own pocket.";
                    break;
            }
            into.Add(c);
        }

        /// <summary>Whether Danny has had dealings with Dutch or Mr. Feeney (the original's Casebook.knows).</summary>
        bool KnowsContact(string who)
        {
            if (Rackets.Memory.Entries.ContainsKey(who)) return true;
            string what = who == "dutch" ? "crate" : "reel";
            foreach (var e in M.Opportunities.History) if (e.What == what && e.Outcome is "delivered" or "dropped" or "returned") return true;
            return false;
        }

        void CrateCase(List<CaseEntry> into)
        {
            var o = M.Opportunities;
            var c = CaseSheet("dutch_crate", "Dutch's crate", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Active, "");
            c.Persons.Add("Dutch - the Night Lunch on Foundry Street, Riverfront Yards");
            c.Places.Add("The Night Lunch, Foundry Street");
            switch (o.Crate)
            {
                case "waiting":
                    if (Clock.Minute >= Opportunities.CrateUntil || !KnowsContact("dutch")) return;
                    c.State = CaseEntry.States.Hunch;
                    c.Standing = c.Objective = "Dutch sometimes has a crate that wants carrying.";
                    c.Unknown.Add("Whether he has one tonight, and where it goes.");
                    CaseLead(c, "Ask at the Night Lunch before half past eleven.");
                    CaseMark(c, DutchAt, "Dutch", false);
                    break;
                case "taken":
                case "loaded":
                    c.Things.Add("A crate \"off a boxcar\"");
                    c.Persons.Add("Mr. Novak - Novak's Grocery");
                    c.Places.Add("Novak's Grocery, Riverside Ward");
                    c.Known.Add($"Novak pays {Rackets.Dollars(Opportunities.CratePay)} on delivery - before two.");
                    if (o.Crate == "taken")
                    {
                        c.Standing = c.Objective = "Load the crate into a car at the Night Lunch.";
                        CaseLead(c, "Bring a car up to the counter; the crate goes in the boot.");
                        CaseMark(c, CrateAt, "Dutch's crate");
                    }
                    else
                    {
                        c.Things.Add("A car with the crate in the boot");
                        c.Standing = c.Objective = "The crate's in the boot. Novak's Grocery, before two.";
                        CaseMark(c, DoorOf("grocery"), "Mr. Novak");
                    }
                    break;
                default: return;
            }
            into.Add(c);
        }

        void ReelCase(List<CaseEntry> into)
        {
            var o = M.Opportunities;
            var c = CaseSheet("bijou_reel", "The Bijou's reel", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Active, "");
            c.Persons.Add("Mr. Feeney - manages the Bijou, Halloran Square");
            c.Places.Add("The Bijou, Halloran Square");
            switch (o.Reel)
            {
                case "lost":
                    if (Clock.Minute >= Opportunities.ReelShow || !KnowsContact("feeney")) return;
                    c.State = CaseEntry.States.Hunch;
                    c.Standing = c.Objective = "The film exchange's boy has lost a reel before.";
                    c.Unknown.Add("Whether the late show's reel came tonight.");
                    CaseLead(c, "Mr. Feeney will be under the marquee, before eleven.");
                    CaseMark(c, FeeneyAt, "Mr. Feeney", false);
                    break;
                case "looking":
                case "found":
                    c.Things.Add("A can of film - the late show's reel");
                    c.Places.Add("Behind St. Brendan's");
                    c.Known.Add($"The late show's at eleven. Mr. Feeney pays {Rackets.Dollars(Opportunities.ReelPay)} if he has the reel by then.");
                    if (o.Reel == "looking")
                    {
                        c.Standing = c.Objective = "Find the Bijou's missing reel before eleven.";
                        c.Known.Add("The exchange's boy says he set the can down behind St. Brendan's.");
                        c.Unknown.Add("Exactly where behind the church.");
                        CaseMark(c, FilmCanAt, "Behind St. Brendan's");
                    }
                    else
                    {
                        c.Standing = c.Objective = "You have the film can. Mr. Feeney, before eleven.";
                        CaseMark(c, FeeneyAt, "Mr. Feeney");
                    }
                    break;
                default: return;
            }
            into.Add(c);
        }

        /// <summary>The last nights' errands Danny had a hand in, closed (newest first).</summary>
        void ErrandHistory(List<CaseEntry> into)
        {
            var h = M.Opportunities.History;
            for (int i = h.Count - 1; i >= 0; i--)
            {
                var e = h[i];
                CaseEntry c;
                switch (e.What + "/" + e.Outcome)
                {
                    case "crate/delivered": c = CaseSheet("dutch_crate_" + e.Night, "Dutch's crate", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Done, "Delivered to Novak's. Paid."); break;
                    case "crate/dropped": c = CaseSheet("dutch_crate_" + e.Night, "Dutch's crate", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Failed, "Never got to Novak's. Dutch's nephew had to fetch it, and Dutch remembers."); break;
                    case "reel/returned": c = CaseSheet("bijou_reel_" + e.Night, "The Bijou's reel", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Done, "Back at the Bijou in time for the late show. Paid."); break;
                    case "reel/cancelled":
                        if (!M.Opportunities.ReelPromised || e.Night != M.Opportunities.Night) continue;
                        c = CaseSheet("bijou_reel_" + e.Night, "The Bijou's reel", "Your own", CaseEntry.Kinds.Errand, CaseEntry.States.Failed, "The late show was cancelled. You'd said you'd find it.");
                        break;
                    default: continue;
                }
                c.Known.Add($"Night {e.Night}.");
                into.Add(c);
            }
        }
    }
}
