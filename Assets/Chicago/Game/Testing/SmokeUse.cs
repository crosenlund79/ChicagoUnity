using System;
using System.Collections;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>U005 (-smoke folder u005): which way Danny faces, what E, Q and a click do, the stairs, the larger rooms, the police and their man.</summary>
    public partial class Smoke
    {
        static float Off(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg));

        IEnumerator StreetsAndUse()
        {
            string old = Environment.GetEnvironmentVariable("CHICAGO_OLD_SAVES");
            if (!string.IsNullOrEmpty(old)) { yield return OldSaves(old); yield break; }
            yield return Facing();
            yield return Reaching();
            yield return ThroughWalls();
            yield return RoomsAnew();
            yield return Taken();
        }

        /// <summary>Saves another release wrote (copied, never written to): each loads, plays on and can be saved again.</summary>
        IEnumerator OldSaves(string from)
        {
            Directory.CreateDirectory(SaveGame.Folder);
            for (int slot = 0; slot < 6; slot++)
            {
                string name = slot == 0 ? "auto.json" : $"slot{slot}.json", path = Path.Combine(from, name);
                if (!File.Exists(path)) continue;
                File.Copy(path, Path.Combine(SaveGame.Folder, name), true);
                var s = SaveGame.Read(slot);
                Check($"{name}: read", s != null);
                if (s == null) continue;
                int money = s.Rackets.Money, night = s.Rackets.Night;
                game.Load(s);
                yield return Wait(1f);
                bool clear = !Danny.OnFoot || Physics2D.OverlapCircle(Map.ToUnity(Danny.Pos), 7f * Map.Unit, PhysicsLayers.WorldMask) == null;
                Check($"{name}: loaded, the money and the night as they were, Danny on free ground", game.Rackets.Money == money && game.Rackets.Night == night && clear, $"{s.Title}, {Danny.Pos}, room {game.Rooms.Current?.Data.id ?? "none"}, nowhere chosen {game.Guide.Chosen == null}");
                yield return InGame(3f);
                game.Save(slot);
                Check($"{name}: saved again and read back", SaveGame.Read(slot)?.Rackets.Money == game.Rackets.Money);
                yield return Shot("old_" + slot);
            }
        }

        // ------------------------------------------------------------------ which way he faces

        IEnumerator Facing()
        {
            game.Stage(Widening.Point(1500, 560), 1260, "clear");
            yield return Wait(.5f);
            Danny.Holster();
            yield return Wait(.6f);
            Look(Danny.Pos + new Vector2(0, -300));   // the mouse to the north all the while
            string bad = "";
            foreach (var dir in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down })   // map space: up is south
            {
                Keys.Move = dir;
                yield return Wait(.45f);
                Look(Danny.Pos + new Vector2(0, -300));
                if (Off(Danny.Danny.Facing, MapMath.Angle(dir)) > 4f) bad += $" {dir}: {Danny.Danny.Facing * Mathf.Rad2Deg:0}";
            }
            Check("unarmed, he faces the way he walks", bad == "", bad);
            Keys.Move = Vector2.right;
            yield return Wait(.4f);
            Keys.Move = Vector2.zero;
            yield return Wait(.5f);
            Look(Danny.Pos + new Vector2(-300, 0));
            yield return Wait(.3f);
            Check("standing, he keeps the way he faced", Off(Danny.Danny.Facing, 0) < 4f, $"{Danny.Danny.Facing * Mathf.Rad2Deg:0}");
            yield return Shot("facing_unarmed");
            Keys.Slot = 1;
            yield return Wait(.7f);
            Keys.Move = Vector2.right;
            Look(Danny.Pos + new Vector2(-300, 0));
            yield return Wait(.4f);
            Look(Danny.Pos + new Vector2(-300, 0));
            yield return Wait(.1f);
            Check("armed, he aims where he likes, whichever way he walks", Danny.GunOut && Off(Danny.Danny.Facing, Mathf.PI) < 12f && Danny.Velocity.x > 40f, $"facing {Danny.Danny.Facing * Mathf.Rad2Deg:0}, walking {Danny.Velocity}");
            yield return Shot("facing_armed");
            Keys.Move = Vector2.zero;
            Keys.Slot = 0;
            yield return Wait(.5f);
        }

        // ------------------------------------------------------------------ E, Q and a click

        IEnumerator Reaching()
        {
            var plan = game.Rooms.PlaceOf("copper_owl").Plan;
            game.Stage(Room.Outside(plan, plan.doors[0], 8f), 1380, "clear");
            yield return Wait(.5f);
            Check("at the Owl's door: the door", game.Active is { Kind: Game.TargetKind.Door }, game.PromptHere);
            yield return Press();
            yield return Wait(.6f);
            Check("E goes in", game.Rooms.Current?.Data.id == "copper_owl");
            var owl = game.Rooms.Current;
            if (owl == null) yield break;
            var augie = owl.Data.spots.First(s => s.id == "augie");
            Danny.Danny.Place(augie.pos + new Vector2(0, 80), 0);
            yield return Wait(.3f);
            Check("Augie shows before he can be spoken to", game.Targets.Any(t => !t.InReach && t.What == augie), $"{game.Targets.Count} near");
            Danny.Danny.Place(augie.pos, 0);
            yield return Wait(.3f);
            int reach = game.Targets.Count(t => t.InReach);
            string first = game.PromptHere;
            yield return Shot("use_bar");
            Danny.Danny.Place(owl.Data.room.center + new Vector2(0, 40), 0);
            yield return Wait(.3f);
            yield return Shot("use_floor");
            Danny.Danny.Place(augie.pos, 0);
            yield return Wait(.3f);
            Check("several things at the bar: both named", reach > 1 && first.Contains("Q   or:"), first.Replace("\n", " / "));
            Keys.Next = true;
            yield return Wait(.2f);
            string second = game.PromptHere;
            Check("Q goes to the next", second != first && second != "", second.Replace("\n", " / "));
            for (int i = 1; i < reach; i++) { Keys.Next = true; yield return Wait(.2f); }
            Check("and round to the first", game.PromptHere == first, game.PromptHere.Replace("\n", " / "));
            yield return Press();
            Check("E talks to Augie", game.Talk.Going && game.Talk.Who == "augie", game.Talk.Who);
            game.Talk.End();
            yield return Wait(.3f);
            // a click, with empty hands
            Danny.Danny.Place(augie.pos, 0);
            yield return Wait(.3f);
            var target = game.Targets.First(t => t.What == augie);
            Look(target.At);
            yield return Wait(.1f);
            Look(target.At);
            Keys.Fire = Keys.FirePressed = true;
            yield return Wait(.1f);
            Keys.Fire = false;
            yield return Wait(.2f);
            Check("a click on him does the same", game.Talk.Going && game.Talk.Who == "augie", game.Talk.Who);
            Keys.Slot = 1;   // answers, not the gun
            yield return Wait(.3f);
            Check("number keys in a talk answer, and draw nothing", !Danny.GunOut);
            game.Talk.End();
            yield return Wait(.3f);
            Look(target.At + new Vector2(0, 260));
            yield return Wait(.1f);
            Keys.Fire = Keys.FirePressed = true;
            yield return Wait(.1f);
            Keys.Fire = false;
            Check("a click on nothing does nothing", !game.Talk.Going);
            Keys.Slot = 1;
            yield return Wait(.8f);
            int ammo = Danny.Danny.Gun.Ammo;
            Look(target.At);
            yield return Wait(.1f);
            Keys.Fire = Keys.FirePressed = true;
            yield return Wait(.1f);
            Keys.Fire = false;
            yield return Wait(.2f);
            Check("with the gun out a click shoots, and talks to nobody", Danny.Danny.Gun.Ammo == ammo - 1 && !game.Talk.Going, $"{ammo} to {Danny.Danny.Gun.Ammo}");
            Keys.Slot = 0;

            // his car
            var car = game.Parked.Find(c => c.Owner == "danny");
            game.Stage(car.Pos + new Vector2(0, car.Type.size.y * .5f + 18f), 1260, "clear");
            yield return Wait(.5f);
            car = game.Parked.Find(c => c.Owner == "danny");
            Check("by his car: the car", game.PromptHere.Contains("Get in your car"), game.PromptHere);
            Look(car.Pos);
            yield return Wait(.1f);
            Look(car.Pos);
            Keys.Fire = Keys.FirePressed = true;
            yield return Wait(.1f);
            Keys.Fire = false;
            yield return Wait(.3f);
            Check("a click on it gets him in", !Danny.OnFoot);
            yield return Press();
            yield return Wait(.6f);
            Check("E gets him out", Danny.OnFoot);
        }

        /// <summary>Nothing in reach may lie behind a partition without an open door on the way, in any room of the city.</summary>
        IEnumerator ThroughWalls()
        {
            var house = game.Rooms.Get("bohemia");
            game.Stage(house.InsideOf(house.Data.doors[0], 24f), 1380, "clear");
            yield return Wait(.5f);
            house = game.Rooms.Get("bohemia");
            var corner = house.Data.building_rect.position;
            // the other side of Madame's office wall from her desk
            var desk = house.Data.spots.First(s => s.id == "odette").pos;
            var wall = house.Data.partitions.Where(w => Mathf.Abs(w.a.x - w.b.x) < 1f && Mathf.Min(w.a.y, w.b.y) < desk.y && Mathf.Max(w.a.y, w.b.y) > desk.y && !(w.door_at is { } gap && Mathf.Abs(gap - desk.y) < 30f)).OrderBy(w => Mathf.Abs(w.a.x - desk.x)).FirstOrDefault();
            Danny.Danny.Place(wall != null ? new Vector2(wall.a.x + Mathf.Sign(wall.a.x - desk.x) * 14f, desk.y) : corner + new Vector2(282, 146), 0);
            yield return Wait(.2f);
            Check("Madame cannot be spoken to through her wall", game.Targets.All(t => (t.What as SpotData)?.id != "odette"), $"{string.Join(", ", game.Targets.Select(t => t.Prompt))}");
            Danny.Danny.Place(house.Data.spots.First(s => s.id == "odette").pos, 0);
            yield return Wait(.2f);
            Check("but in her office she can", game.PromptHere.Contains("Lavigne"), game.PromptHere);
        }

        // ------------------------------------------------------------------ the rooms set out anew

        IEnumerator RoomsAnew()
        {
            foreach (var id in new[] { "back_room", "copper_owl", "bohemia", "bohemia_upstairs" })
            {
                var place = game.Rooms.PlaceOf(id);
                var flight = game.Rooms.PlaceOf("bohemia").Plan.flights.First(f => f.lower == "bohemia");
                if (id == "bohemia_upstairs") yield return Stand(id, flight.Head + flight.rise * 14f);
                else { game.Stage(game.Rooms.Get(id).InsideOf(place.Plan.doors[0], 20f), 1380, "clear"); yield return Wait(.8f); }
                var room = game.Rooms.Get(id);
                Vector2 from = id == "bohemia_upstairs" ? flight.Head + flight.rise * 14f : room.InsideOf(place.Plan.doors[0], 20f);
                var free = Flood(room, from);
                string bad = "";
                foreach (var s in room.Data.spots) if (!free.Any(p => (p - s.pos).magnitude < s.radius)) bad += " " + s.id;
                foreach (var d in room.Data.doors) if (!free.Any(p => (p - room.InsideOf(d, 10f)).magnitude < 20f)) bad += " a door";
                Check($"{id}: everything can be walked to", bad == "", $"{free.Count * 64f / (room.Data.room.width * room.Data.room.height):P0} of the floor is free;{bad}");
            }
            // up and down as a player does it, and a save made inside what is now a table
            game.Stage(DoorOf("bohemia", 24f), 1380, "clear");
            yield return Wait(.5f);
            var up = game.Rooms.Get("bohemia").Data.flights.First(f => f.lower == "bohemia");
            Danny.Danny.Place(up.Foot - up.rise * 20f, 0);
            yield return Wait(.3f);
            yield return Shot("use_stairs");
            yield return Go(up.rise, (up.Length + 50f) / 108f);
            yield return Wait(.6f);
            yield return Shot("use_stairs_up");
            Check("up", game.Rooms.Current?.Data.id == "bohemia_upstairs");
            yield return Go(-up.rise, (up.Length + 50f) / 108f);
            yield return Wait(.6f);
            Check("and down", game.Rooms.Current?.Data.id == "bohemia");
            var back = game.Rooms.PlaceOf("back_room").Plan;
            game.Stage(back.building_rect.position + new Vector2(84, 192), 1380, "clear");
            game.Save(2);
            game.Load(SaveGame.Read(2));
            yield return Wait(.4f);
            bool stuck = Physics2D.OverlapCircle(Map.ToUnity(Danny.Pos), 7f * Map.Unit, PhysicsLayers.WorldMask) != null;
            Check("a save from inside what is now a table puts him on his feet", !stuck && game.Rooms.Current?.Data.id == "back_room", $"{Danny.Pos} in {game.Rooms.Current?.Data.id}");
        }

        /// <summary>Where a man can walk to in a room, by steps of eight.</summary>
        static System.Collections.Generic.List<Vector2> Flood(Room room, Vector2 from)
        {
            var seen = new System.Collections.Generic.HashSet<(int, int)>();
            var open = new System.Collections.Generic.Queue<(int, int)>();
            var free = new System.Collections.Generic.List<Vector2>();
            open.Enqueue((0, 0));
            seen.Add((0, 0));
            while (open.Count > 0 && free.Count < 20000)
            {
                var (x, y) = open.Dequeue();
                Vector2 p = from + new Vector2(x, y) * 8f;
                if (!room.Contains(p, -6f) || Physics2D.OverlapCircle(Map.ToUnity(p), Person.Radius * .95f * Map.Unit, PhysicsLayers.WorldMask) != null) continue;
                free.Add(p);
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (seen.Add((x + dx, y + dy))) open.Enqueue((x + dx, y + dy));
            }
            return free;
        }

        // ------------------------------------------------------------------ the police

        Officer fresh;
        IEnumerator BeatAt(string district, Vector2 off)
        {
            var o = Beat(district);
            game.Stage(o.Body.Pos + off, 1290, "clear");
            fresh = Beat(district);
            // a new night puts him back at the start of his beat: Danny stands off from there
            Danny.Danny.Place(fresh.Body.Pos + off, Mathf.PI * .5f);
            yield return Wait(.3f);
            game.Rackets.Underworld.Heat = 0;
        }

        IEnumerator UntilTaken(float seconds)
        {
            float t = 0;
            while (!(game.Talk.Going && game.Talk.Who.StartsWith("arrest:")) && t < seconds) { t += .1f; yield return Wait(.1f); }
            took = t;
        }
        float took;
        bool Arrest => game.Talk.Going && game.Talk.Who.StartsWith("arrest:");

        IEnumerator Taken()
        {
            // 1: he saw a theft; Danny stands there
            yield return BeatAt("halloran", new Vector2(140, 0));
            fresh.Brain.WitnessTheft(Danny.Pos);
            yield return UntilTaken(8f);
            Check("seen at it, and standing still: taken", Arrest, $"{took:0.0} s, {fresh.Brain.State}");
            game.Talk.End();

            // 2: he saw Danny shoot somebody, so he is armed; Danny puts the gun away and waits (the playtest's case)
            yield return BeatAt("halloran", new Vector2(200, 0));
            Danny.Pistol.Ammo = 7;
            fresh.Brain.WitnessViolence(Danny.Pos);
            Keys.Slot = 0;
            float nearest = float.MaxValue, t = 0;
            while (!Arrest && t < 12f) { t += .1f; nearest = Mathf.Min(nearest, (fresh.Body.Pos - Danny.Pos).magnitude); yield return Wait(.1f); }
            Check("armed, after Danny whose gun is away: comes up and takes him, without a shot", Arrest && Danny.Danny.Condition.Total == 0, $"{t:0.0} s, came within {nearest:0} px, hurt {Danny.Danny.Condition.Total}");
            yield return Shot("police_taken");
            game.Talk.End();

            // 3: the gun in his hand: no arrest, and the revolver is out
            yield return BeatAt("halloran", new Vector2(160, 0));
            Keys.Slot = 1;
            yield return Wait(.7f);
            fresh.Brain.WitnessViolence(Danny.Pos);
            bool hand = false;
            for (int i = 0; i < 25; i++) { hand |= Arrest; yield return Wait(.1f); }
            Check("with the gun in Danny's hand nobody walks up to him", !hand && Danny.GunOut && fresh.Body.Gun.IsDrawn, $"{fresh.Brain.State}");
            Keys.Slot = 0;
            game.Talk.End();

            // 4: a report with a description; Danny has stayed at the place
            yield return BeatAt("halloran", new Vector2(420, 0));
            fresh.Brain.Reported(Danny.Pos, true);
            yield return UntilTaken(16f);
            Check("told what the man looks like, he knows him near by and takes him", Arrest, $"{took:0.0} s, {fresh.Brain.State}, knows him {fresh.Brain.KnowsHim}");
            game.Talk.End();

            // 5: the same without a description: he looks round and leaves an unarmed man alone
            yield return BeatAt("halloran", new Vector2(260, 0));
            fresh.Brain.Reported(Danny.Pos);
            yield return UntilTaken(14f);
            Check("told only where, he does not know Danny from anybody (no magic)", !Arrest && !fresh.Brain.KnowsHim, $"{fresh.Brain.State}");

            // 6: the precinct has his name, and he walks by a copper
            yield return BeatAt("halloran", new Vector2(110, 0));
            Danny.Danny.Place(fresh.Body.Pos + new Vector2(-50, 140), 0);   // on the copper's way to his post
            game.Rackets.Underworld.Heat = 5f;
            Check("the HUD says they are looking", game.Police.Wanted == 1);
            Note($"     Danny {Danny.Pos}, copper {fresh.Body.Pos} facing {fresh.Body.Facing * Mathf.Rad2Deg:0}, post {fresh.Post}, beat {string.Join(" ", fresh.Beat)}");
            string seen6 = "";
            for (float t6 = 0; !Arrest && t6 < 14f; t6 += .1f)
            {
                took = t6;
                if (Mathf.Repeat(t6, 1f) < .1f) seen6 += $" [{fresh.Body.Pos.x - Danny.Pos.x:0},{fresh.Body.Pos.y - Danny.Pos.y:0} {fresh.Brain.State} {fresh.Familiar:0.0} heat {game.Police.Heat01:0.0} sight {Police.Sight(fresh.Body.Pos, Danny.Pos)}]";
                yield return Wait(.1f);
            }
            Note("     " + seen6);
            Check("his name at the precinct: a copper near by places the face and takes him", Arrest, $"{took:0.0} s");
            game.Talk.End();

            // 7: the same from across the street and behind a house: nothing
            yield return BeatAt("halloran", new Vector2(330, 0));
            game.Rackets.Underworld.Heat = 5f;
            bool knew = false;
            for (int i = 0; i < 40; i++) { knew |= fresh.Brain.KnowsHim; yield return Wait(.1f); }
            Check("too far to place a face: he walks on", !knew || (fresh.Body.Pos - Danny.Pos).magnitude < PoliceRules.KnowFromCircular, $"{(fresh.Body.Pos - Danny.Pos).magnitude:0} px");

            // 8: nothing done: nobody touches him
            yield return BeatAt("halloran", new Vector2(60, 0));
            yield return UntilTaken(5f);
            Check("an honest man is left alone", !Arrest && !fresh.Brain.Hunting);

            // 9: at the wheel of a car that stands
            yield return BeatAt("halloran", new Vector2(150, 0));
            var car = game.Parked.Find(c => c.Owner == "danny");
            Vector2 was = Danny.Pos;
            car.Place(was, 0);
            Danny.Enter(car);
            yield return Wait(.2f);
            Note($"     copper {fresh.Body.Pos}, car {was} now {car.Pos}, speed {car.Speed:0}, in sight {Police.Sight(fresh.Body.Pos, car.Pos)}");
            fresh.Brain.WitnessTheft(car.Pos);
            yield return UntilTaken(12f);
            Check("in a standing car: had out of it and taken", Arrest && Danny.OnFoot, $"{took:0.0} s, {fresh.Brain.State}, {car.DistanceTo(fresh.Body.Pos):0} px from the car");
            Note($"     copper {fresh.Body.Pos}, car {car.Pos}, speed {car.Speed:0}, Danny in it {!Danny.OnFoot}, in sight {Police.Sight(fresh.Body.Pos, car.Pos)}");
            game.Talk.End();

            // 10: a parked car between them
            yield return BeatAt("halloran", new Vector2(260, 0));
            car = game.Parked.Find(c => c.Owner == "danny");
            car.Place((fresh.Body.Pos + Danny.Pos) * .5f, Mathf.PI * .5f);
            Physics2D.SyncTransforms();
            fresh.Brain.WitnessTheft(Danny.Pos);
            yield return UntilTaken(14f);
            Check("a parked car in the way: round it, and takes him", Arrest, $"{took:0.0} s, {(fresh.Body.Pos - Danny.Pos).magnitude:0} px off");
            game.Talk.End();

            // 12: from behind houses, over and over: does he get there, and how
            foreach (var off in new[] { new Vector2(60, 277), new Vector2(-500, 300), new Vector2(600, -350), new Vector2(0, 620) })
            {
                yield return BeatAt("halloran", off);
                if (Physics2D.OverlapCircle(Map.ToUnity(Danny.Pos), 9f * Map.Unit, PhysicsLayers.WorldMask) != null) { Note($"     {off}: inside something, left out"); continue; }
                fresh.Brain.WitnessTheft(Danny.Pos);
                float from = (fresh.Body.Pos - Danny.Pos).magnitude, t2 = 0;
                string trail = "";
                while (!Arrest && t2 < 24f)
                {
                    if (Mathf.Repeat(t2, 2f) < .1f) trail += $" {fresh.Body.Pos.x - Danny.Pos.x:0},{fresh.Body.Pos.y - Danny.Pos.y:0}";
                    t2 += .1f;
                    yield return Wait(.1f);
                }
                Check($"from {off}: he finds the way", Arrest || (fresh.Body.Pos - Danny.Pos).magnitude < from, $"{t2:0.0} s, {fresh.Brain.State};{trail}");
                game.Talk.End();
            }

            Note($"     {Footpath.Searches} ways looked for, the longest took {Footpath.Longest:0.00} ms");

            // 11: lost, and met again on the copper's way back
            yield return BeatAt("halloran", new Vector2(200, 0));
            fresh.Brain.WitnessTheft(Danny.Pos);
            fresh.Brain.State = OfficerBrain.States.Return;
            fresh.Body.Place(fresh.Body.Pos + new Vector2(60, 0), 0);
            yield return UntilTaken(10f);
            Check("met again on his way back: he knows his man", Arrest, $"{took:0.0} s, {fresh.Brain.State}");
            game.Talk.End();
            yield return Wait(.5f);
            game.Stage(Widening.Point(2120, 455), 1290, "clear");
        }
    }
}
