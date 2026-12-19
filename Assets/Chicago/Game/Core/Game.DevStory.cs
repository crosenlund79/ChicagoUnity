using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5, the developer tools' other half: the work in hand (moved on by its own rules, never by writing a result into it),
    /// the people and what they think of Danny, and the states saved for testing.
    /// </summary>
    public partial class Game
    {
        /// <summary>One piece of work as the tools show it: where it stands, what it waits for, what may be done to it.</summary>
        internal class DevJob
        {
            public string Id, Title, State, Needs;
            public readonly List<(string label, Func<string> act, bool danger)> Acts = new();
            public void Can(string label, Func<string> act, bool danger = false) => Acts.Add((label, act, danger));
        }

        internal List<DevJob> DevJobs()
        {
            var all = new List<DevJob> { DevRourke(), DevCafe(), DevFreight(), DevCrate(), DevReel(), DevSong() };
            if (HarborMap.On)
                foreach (var (id, title, who, where) in new[]
                {
                    ("furs", "Something off a ship", "Moe Tillery", "u_moe"), ("lean", "The collection on the dock", "Mike Brody", "u_brody"), ("dispute", "Two cents an hour", "Anna Ruzicka", "u_ruzicka"),
                    ("stray", "Radio sets", "Arthur Lyle", "u_lyle"), ("ice", "Two cases for Keeler", "Ingrid Solberg", "u_ingrid")
                }) all.Add(DevHarborJob(id, title, who, where));
            all.AddRange(DevAffairs());   // U011
            var s = Rackets.Smuggling;
            var run = new DevJob { Id = "run", Title = "Runs", State = s.Current == null ? "none in hand" : $"{s.Current.Kind}: {s.Current.Stage}", Needs = s.Current == null ? "Somebody who sends things asks, some nights." : "Carry it where it is wanted." };
            if (s.Current != null) run.Can("Drop it", () => { s.Lose("dropped", Rackets); D.Carry(false); return Moved("The run is lost, as if he had thrown it away."); }, true);
            all.Add(run);
            return all;
        }

        /// <summary>The page on the screen and the follow line learn of it at once.</summary>
        string Moved(string words) { objectiveDue = 0; return words; }

        DevJob DevRourke()
        {
            var r = Rackets;
            var j = r.Job;
            var d = new DevJob
            {
                Id = "rourke", Title = "Rourke's first job", State = $"{j.Stage}{(j.Outcome != "" ? $", {j.Outcome}" : "")}; learned: {(j.Learned.Count == 0 ? "nothing" : string.Join(", ", j.Learned))}",
                Needs = j.Objective().Item1 is { Length: > 0 } t ? t : j.Stage == RourkeJob.Stages.NotOffered ? "Rourke offers it at the Copper Owl." : "Nothing more."
            };
            if (j.Stage == RourkeJob.Stages.NotOffered) d.Can("Offer", () => Moved(j.Offer(r, LeftyDead) == "moot" ? "!Lefty Moran is dead: there is no job." : "Rourke has made the offer."));
            if (j.Stage == RourkeJob.Stages.Offered) d.Can("Accept", () => { j.Accept(r); return Moved("Taken. Next: Mr. Lindqvist, then Lefty Moran."); });
            if (j.Stage == RourkeJob.Stages.Accepted) d.Can("Go to Mr. Lindqvist", () => DevToPerson("lindqvist"));
            if (j.Stage == RourkeJob.Stages.Accepted && LeftyOk) d.Can("Go to Lefty", () => DevToPerson("lefty"));
            if (j.Stage is RourkeJob.Stages.Resolved or RourkeJob.Stages.NotOffered or RourkeJob.Stages.Offered) d.Can("Go to Rourke", () => DevToPerson("rourke"));
            d.Can("Reset", () => { r.Job = new RourkeJob(); return Moved("Rourke's first job starts over. What it paid stays paid, and doing it again pays again."); }, true);
            return d;
        }

        DevJob DevCafe()
        {
            var j = M.Cafe;
            var d = new DevJob
            {
                Id = "cafe", Title = "Duggan's Packard", State = $"{j.Stage}{(M.Parcels > 0 ? ", parcel in his coat" : "")}{(j.Paid ? ", paid" : "")}",
                Needs = j.Stage switch
                {
                    CafeJob.Stages.NotOffered => "Rourke offers it after his first job.", CafeJob.Stages.Offered => "Danny's answer to Rourke.",
                    CafeJob.Stages.Accepted => M.Parcels > 0 ? "Plant it: the Packard stands outside Rosie's from 10 PM to 2 AM." : "Eddie's parcel ($6).",
                    CafeJob.Stages.Planted => $"It goes off at {GameClock.TextOf(j.BlastMinute)}.", CafeJob.Stages.Done => "Report to Rourke.", _ => "Nothing more."
                }
            };
            if (j.Stage == CafeJob.Stages.NotOffered) d.Can("Offer", () => { j.Offer(); return Moved("Rourke has made the offer."); });
            if (j.Stage == CafeJob.Stages.Offered) d.Can("Accept", () => { M.TakeCafeJob(); return Moved("Taken. Next: a parcel from Eddie."); });
            if (j.Stage == CafeJob.Stages.Accepted && M.Parcels == 0) d.Can("Give the parcel", () => { M.Parcels = 1; return Moved("Eddie's parcel is in his coat."); });
            if (j.Stage == CafeJob.Stages.Accepted && M.Parcels > 0)
                d.Can("Go to the Packard", () => { if (!j.CarThere(Rackets.Night, Clock.Minute)) DevTime(22.1f); return DevGo(CafeScene.Car + new Vector2(0, 48), null, "the Packard outside Rosie's"); });
            if (j.Stage == CafeJob.Stages.Planted) d.Can("Set it off", () => { j.BlastNight = Rackets.Night; j.BlastMinute = Clock.Minute; return "It goes as soon as the window is closed."; });
            if (j.Stage == CafeJob.Stages.Done) d.Can("Go to Rourke", () => DevToPerson("rourke"));
            d.Can("Reset", () =>
            {
                bool paid = j.Paid;
                M.Cafe = new CafeJob { Paid = paid };
                M.Parcels = 0;
                M.ParcelWanted = false;
                cafe?.NewNight();
                return Moved(paid ? "The job starts over. Rourke has paid for it once and won't again." : "The job starts over.");
            }, true);
            return d;
        }

        DevJob DevFreight()
        {
            var r = Rackets;
            var j = M.Freight;
            var d = new DevJob
            {
                Id = "freight", Title = "Freight Doesn't Walk", State = $"{j.Stage}{(j.How != "" ? $", {j.How}" : "")}; learned: {(j.Learned.Count == 0 ? "nothing" : string.Join(", ", j.Learned))}",
                Needs = j.Objective() is { Length: > 0 } t ? t : j.Stage == FreightJob.Stages.NotOffered ? "Leon Sobczak asks at North Branch Freight." : "Nothing more."
            };
            if (j.Stage == FreightJob.Stages.NotOffered) d.Can("Offer", () => { j.Offer(r.Night, Clock.Minute); return Moved("Leon has asked."); });
            if (j.Stage == FreightJob.Stages.Offered) d.Can("Accept", () => { j.Accept(); return Moved("Taken. Next: Walt Haney in the shed."); });
            if (j.Stage == FreightJob.Stages.Accepted && !j.Knows("docked")) d.Can("Learn why", () => { j.Learn("docked"); return Moved("Danny knows about the six dollars."); });
            if (j.Stage == FreightJob.Stages.Accepted && j.Knows("docked")) d.Can("Settle it (Leon pays)", () => { j.TalkLeonRound(); return Moved(j.Settle(r, "squared") ? "Settled. Leon owes ten dollars." : "!It could not be settled."); });
            if (j.IsOpen || j.Stage == FreightJob.Stages.Settled) d.Can("Go to Leon", () => DevToPerson("leon"));
            d.Can("Reset", () => { bool paid = j.FeePaid; M.Freight = new FreightJob { FeePaid = paid }; return Moved(paid ? "The job starts over. Leon has paid for it once and won't again." : "The job starts over."); }, true);
            return d;
        }

        DevJob DevCrate()
        {
            var o = M.Opportunities;
            var d = new DevJob
            {
                Id = "crate", Title = "Dutch's crate (tonight)", State = o.Crate,
                Needs = o.Crate switch { "waiting" => "Take it on with Dutch, before 11:30 PM.", "taken" => "A car at the kerb by Dutch's; load it.", "loaded" => "Drive it to Novak's before 2 AM.", "none" => "Two nights in three he has one.", _ => "Nothing more tonight." }
            };
            if (o.Crate is "none" or "gone" or "dropped" or "delivered")
                d.Can("Start tonight", () => { if (Clock.Minute >= Opportunities.CrateUntil) return "!Too late tonight: it is gone by 11:30 PM."; o.Crate = "waiting"; M.CrateCar = -1; return Moved("Dutch has a crate waiting."); }, o.Crate == "delivered");
            if (o.Crate == "waiting") d.Can("Take it on", () => { o.TakeCrate(); return Moved("Taken. Bring a car to the kerb by Dutch's."); });
            if (o.Crate is "waiting" or "taken") d.Can("Go to Dutch", () => DevToPerson("dutch"));
            return d;
        }

        DevJob DevReel()
        {
            var o = M.Opportunities;
            var d = new DevJob
            {
                Id = "reel", Title = "The Bijou's reel (tonight)", State = o.Reel,
                Needs = o.Reel switch { "lost" or "looking" => "The can lies behind St. Brendan's, before 11 PM.", "found" => "Mr. Feeney at the Bijou, before 11 PM.", "none" => "One night in four it is lost.", _ => "Nothing more tonight." }
            };
            if (o.Reel is "none" or "cancelled" or "returned")
                d.Can("Start tonight", () => { if (Clock.Minute >= Opportunities.ReelShow) return "!Too late tonight: the show is at 11 PM."; o.Reel = "lost"; return Moved("The reel is lost."); }, o.Reel == "returned");
            if (o.Reel is "lost" or "looking") d.Can("Go to the can", () => DevGo(FilmCanAt + new Vector2(0, 26), null, "the film can"));
            if (o.Reel == "found") d.Can("Go to Feeney", () => DevToPerson("feeney"));
            return d;
        }

        DevJob DevSong()
        {
            var d = new DevJob { Id = "song", Title = "After the Last Song", State = M.BirdScene == "" ? "not yet" : M.BirdScene, Needs = M.BirdScene == "" ? "Know the Bird, and be at the Copper Owl after 1:30 AM." : "Nothing more." };
            if (M.BirdScene == "")
                d.Can("Go there at 1:31 AM", () =>
                {
                    if (!Talk.Met.Contains("bird")) Talk.Met.Add("bird");
                    if (Clock.Minute < LastSongMinute || Clock.Minute > LastSongMinute + 90f) DevTime(1.52f);
                    lastSongNight = -1;
                    string went = DevGo(default, "copper_owl", "the Copper Owl");
                    return went[0] == '!' ? went : "At the Copper Owl. She stops and asks him to stay when the window is closed.";
                });
            else d.Can("Reset", () => { M.BirdScene = ""; M.BirdSceneNight = -1; lastSongNight = -1; return Moved("She has not asked yet."); }, true);
            return d;
        }

        DevJob DevHarborJob(string id, string title, string who, string where)
        {
            var r = Rackets;
            var w = r.Mercer.Job(id);
            var sheet = Cases().Find(c => c.Id == "harbor_" + id);
            var d = new DevJob { Id = id, Title = title, State = w.Done ? "done: " + w.Outcome : w.Step == 0 ? "not begun" : $"step {w.Step}", Needs = sheet?.Objective is { Length: > 0 } t ? t : w.Done ? "Nothing more." : $"{who} asks, at the harbor." };
            if (!w.Done && w.Step == 0) d.Can("Start", () => { w.Step = 1; w.Night = r.Night; return Moved($"Begun, as if {who} had asked."); });
            if (!w.Done) d.Can($"Go to {who}", () => DevToPerson(where));
            if (!w.Done && sheet?.Where is { } at) d.Can("Go to the mark", () => DevGo(at, null, sheet.WhereName));
            if (w.Done || w.Step > 0) d.Can("Reset", () => { r.Mercer.Jobs[id] = new Mercer.Work(); return Moved($"\"{title}\" has not begun. What it paid stays paid, and doing it again pays again."); }, true);
            return d;
        }

        internal string DevFlags()
        {
            var b = Rackets.Boss;
            string Name(string m) => Conversations.Names.TryGetValue(m, out var n) ? n : Conversations.NightName(m);
            return $"Met: {(Talk.Met.Count == 0 ? "nobody" : string.Join(", ", Talk.Met.Select(Name)))}\n"
                + $"Rourke: trust {b.Trust}, patience {b.Patience}, arrears {Rackets.Dollars(b.Arrears)}{(b.Ban ? ", banned" : "")}. Danny's standing: \"{Rackets.Mercer.Standing}\", influence {Rackets.Mercer.Influence:0.0}\n"
                + $"Doors that know him: {(Rackets.Doors.Count == 0 ? "none" : string.Join(", ", Rackets.Doors))}\nCounted tonight: {(Rackets.Tonight.Count == 0 ? "nothing" : string.Join(", ", Rackets.Tonight.Select(t => $"{t.Key} {t.Value}")))}";
        }

        // ------------------------------------------------------------------ people

        internal class DevPerson { public string Id, Name, Room, RoomName, Words; public bool Here; public Vector2 At; }

        internal List<DevPerson> DevPeople()
        {
            var all = new List<DevPerson>();
            foreach (var pl in Rooms.Places.Where(p => p.Record == null))
                foreach (var o in pl.Plan.people)
                {
                    string name = Conversations.Names.TryGetValue(o.id, out var n) ? n : Conversations.NightName(o.id);
                    if (name == o.id || all.Exists(p => p.Id == o.id)) continue;
                    bool here = Conversations.InRoom(o.id, Clock.Minute, out string words) && !Rooms.Away.Contains(o.id);
                    all.Add(Of(o.id, name, pl.Plan.id, pl.Plan.name, here, o.pos, here ? "there now" : words is { Length: > 0 } ? words : "not there now"));
                }
            foreach (var id in new[] { "dutch", "feeney" })
            {
                bool there = contacts.People.Find(x => x.Id == id) is { Active: true };
                all.Add(Of(id, Conversations.Names[id], null, "the street", there, Contacts.PlaceOf(id), there ? "there now" : "not there now"));
            }
            all.Add(Of("lefty", "Lefty Moran", null, "by Doyle's Garage", LeftyOk, Lefty.Body.Pos, LeftyDead ? "dead" : Lefty.Down ? "down" : "in the street"));
            return all.OrderBy(p => p.Name).ToList();

            DevPerson Of(string id, string name, string room, string roomName, bool here, Vector2 at, string words)
            {
                var feel = Rackets.Memory.Attitude(id, Rackets.Night);
                words += $"; feels {feel.x:0.0} / {feel.y:0.0}";
                if (Rackets.Mercer.Of(id) is { } a) words += $"; {a.State}, loyalty {a.Loyalty:0.00}{(Rackets.Mercer.DutyOf(id) is { } d ? $", on \"{d.Kind}\"" : "")}";
                if (Rackets.Memory.Entries.TryGetValue(id, out var list) && list.Count > 0) words += $"; remembers: {string.Join(", ", list.TakeLast(3).Select(e => e.Kind.Replace('_', ' ')))}";
                return new DevPerson { Id = id, Name = name, Room = room, RoomName = roomName, Here = here, At = at, Words = words };
            }
        }

        internal string DevToPerson(string id)
        {
            var p = DevPeople().Find(x => x.Id == id);
            if (p == null) return "!Nobody of that name keeps a place.";
            string went = DevGo(p.At + (p.Room == null ? new Vector2(0, 44) : default), p.Room, p.Room == null ? p.Name : p.RoomName);
            if (went[0] == '!') return went;
            if (p.Room != null && Rooms.Get(p.Room) is { } room)
                for (int k = 0; k < 32; k++)
                {
                    Vector2 at = p.At + MapMath.FromAngle(k * Mathf.PI / 8f) * (k < 16 ? 44f : 64f);
                    if (!room.Contains(at, -14f) || Physics2D.OverlapCircle(Map.ToUnity(at), Person.Radius * Map.Unit, PhysicsLayers.WorldMask) != null) continue;
                    Put(at, MapMath.Angle(p.At - at));
                    break;
                }
            return p.Here ? $"Danny is beside {p.Name}." : $"Danny is where {p.Name} would be. Not there now.";
        }

        internal string DevWarmTo(string id, bool good)
        {
            Rackets.Memory.Remember(id, good ? "favour" : "threat", Rackets.Night, "developer tools");
            var f = Rackets.Memory.Attitude(id, Rackets.Night);
            return $"{(Conversations.Names.TryGetValue(id, out var n) ? n : Conversations.NightName(id))} remembers a {(good ? "favour" : "threat")}: feels {f.x:0.0} / {f.y:0.0}.";
        }

        readonly List<Person> devExtras = new();

        internal string DevExtra(string look)
        {
            if (Deep || Rooms.Current != null) return "!Only in the street.";
            if (!Standing(Player.Pos + MapMath.FromAngle(D.Facing) * 66f, out var at)) return "!No room here.";
            string id = "tested/" + devExtras.Count;
            var p = new Person(worksParent, id, look, Appearances.Pick(look, id, devExtras.Count), devExtras.Count * 31 + 5);
            p.Place(at, MapMath.Angle(Player.Pos - at));
            Life.Others.Add(p);
            devExtras.Add(p);
            return $"Somebody stands {Metres((at - Player.Pos).magnitude)} off, and can be hurt. Not kept in a save.";
        }

        internal string DevClearExtras()
        {
            int n = devExtras.Count;
            foreach (var p in devExtras) { Life.Others.Remove(p); p.Destroy(); }
            devExtras.Clear();
            return n == 0 ? "!There are no test people." : $"{n} taken away.";
        }

        // ------------------------------------------------------------------ the saves

        internal string DevSaveState() => Save(DevSave) ? $"Test state saved: {Clock.Text}, {Rackets.Dollars(Rackets.Money)}. It has a file of its own; the player's saves are untouched." : "!It could not be written.";

        internal string DevLoadState()
        {
            var s = SaveGame.Read(DevSave);
            if (s == null) return "!There is no test state saved yet.";
            Load(s);
            DevTouched = true;
            DevOpen(true);
            return $"Test state loaded: {Clock.Text}, {Rackets.Dollars(Rackets.Money)}.";
        }

        /// <summary>The game as it stands, written to the developer tools' own file, read back and compared.</summary>
        internal string DevCheckSave()
        {
            if (!Save(DevAuto)) return "!It could not be written.";
            var s = SaveGame.Read(DevAuto);
            if (s == null) return "!It was written but could not be read back.";
            var wrong = new List<string>();
            if (s.Rackets.Money != Rackets.Money + GamingForSave()) wrong.Add("money");
            if (s.Rackets.Night != Rackets.Night || Mathf.Abs(s.Minute - Clock.Minute) > .1f) wrong.Add("time");
            if (Mathf.Abs(s.X - Player.Pos.x) + Mathf.Abs(s.Y - Player.Pos.y) > .1f) wrong.Add("place");
            if (s.Cars.Count != Parked.Count) wrong.Add("cars");
            if (s.Rackets.Works.Jobs.Count != CityWorks.Jobs.Count) wrong.Add("the crews' work");
            if (s.Rackets.Garage.Stage != Doyle.Stage || s.Rackets.Garage.Tab != Doyle.Tab) wrong.Add("Doyle's");
            return wrong.Count == 0 ? $"Written and read back the same: {s.Cars.Count} parked cars, {s.Wrecks.Count} wrecks, {s.Rackets.Works.Jobs.Count} jobs, {s.Incidents.Count} incidents." : "!Not the same: " + string.Join(", ", wrong) + ".";
        }
    }
}
