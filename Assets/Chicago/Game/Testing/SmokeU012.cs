using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Characters;
using Chicago.Simulation;
using Chicago.Characters.Designer;   // the saved files (in the runtime assembly)
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U012. -smoke &lt;folder&gt; u012: the city reacts (bodies that stay, are searched once, dragged and hidden; the coroner;
    /// a policeman killed; the carjack throw; cars that strike; the inventory; the controls card; the smaller fallen; the pool
    /// under the torso) and the people of Chicago (a citizen made, saved, drawn, cached, read back, sent into the city by role,
    /// never twice at once; a named character's look and its restoring; the studio opened and closed; old saves).
    /// The studio's files go into the run's folder: nothing of the player's is touched.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator PeopleOfChicago()
        {
            Roster.UseFolder(Path.Combine(folder, "designs"));
            game.Stage(Corner, 1260, "clear"); yield return Wait(1f);
            yield return U012Bodies();
            yield return U012Carjack();
            yield return U012Strike();
            yield return U012Inventory();
            yield return U012Citizens();
            yield return U012Named();
            yield return U012Studio();
            yield return U012Saves();
        }

        // ------------------------------------------------------------------ the dead

        Person Victim(Vector2 at, string look = "characters/patron_man", int seed = 4242)
        {
            var p = new Person(game.transform, "victim" + seed, look, Appearances.Of(look, seed), seed) { Active = true };
            p.Place(at, 0);
            return p;
        }

        void Kill(Person p)
        {
            for (int i = 0; i < 40 && !p.Down; i++) p.HitByBullet(p.Pos + new Vector2(0, -6), Vector2.right);
        }

        IEnumerator U012Bodies()
        {
            Vector2 at = Danny.Pos + new Vector2(70, 0);
            var p = Victim(at);
            yield return Steps(2);
            int before = game.Dead.All.Count;
            Kill(p);
            yield return Steps(5);
            var b = game.Dead.All.LastOrDefault();
            Check("A1: somebody killed in the street leaves a body", p.Down && game.Dead.All.Count == before + 1 && b != null && p.Corpsed, $"{game.Dead.All.Count} bodies");
            if (b == null) yield break;
            float off = (Blood.Instance.LastPool - Person.TorsoOf(b.Pos, b.Facing)).magnitude, feet = (Blood.Instance.LastPool - b.Pos).magnitude;
            Check("A8: the blood pools under the torso, not the feet", off < 1f && feet > 8f, $"{off:0.0} px from the torso, {feet:0.0} px from the feet");
            Check("A8: the fallen are drawn 10-20 % smaller, the same shape", Person.DownScale is >= .8f and <= .9f, $"scale {Person.DownScale}");
            yield return Shot("u012_body");

            // he goes far away and comes back: the body is where it was
            Vector2 was = b.Pos;
            game.DevPut(Danny.Pos + new Vector2(2400, 0), 0); yield return Wait(1.5f);
            game.DevPut(was + new Vector2(-70, 0), 0); yield return Wait(.8f);
            Check("A5: a body does not go because Danny went away", game.Dead.All.Contains(b) && (b.Pos - was).magnitude < 1f && b.Where == Bodies.Open, $"{b.Where} at {b.Pos}");

            // searched once
            int money = game.Rackets.Money, goods = game.Rackets.Goods.Carried.Count, spare = Danny.Pistol.Spare;
            game.DevSearched(b);
            Check("A4: the pockets are gone through", b.Searched && (game.Rackets.Money > money || game.Rackets.Goods.Carried.Count > goods || Danny.Pistol.Spare > spare || b.Loot.Count == 0), $"${(game.Rackets.Money - money) / 100f:0.00}, {game.Rackets.Goods.Carried.Count - goods} things");
            Danny.Danny.Place(b.Pos + new Vector2(-20, 0), 0); yield return Steps(3);
            Check("A4: once: there is no second search", !game.PromptsNow.Any(t => t.StartsWith("Search")) && game.PromptsNow.Any(t => t.StartsWith("Drag")), string.Join(" / ", game.PromptsNow));

            // dragged, and let go
            Check("A5: Danny takes hold of the body", game.DevBody("drag", b) && game.Dragging == b);
            game.DevPut(Danny.Pos + new Vector2(0, 60), 0); yield return Wait(1f);
            Check("A5: it comes with him", (b.Pos - Danny.Pos).magnitude < 60f && b.Where == Bodies.Dragged, $"{(b.Pos - Danny.Pos).magnitude:0} px behind");
            var hides = game.PromptsNow;
            Note("     while dragging: " + string.Join(" / ", hides));
            game.DevBody("drop", b); yield return Steps(2);
            Check("A5: let go, it lies where it was dropped", game.Dragging == null && b.Where == Bodies.Open, b.Where);

            // into a trunk, and out again
            var car = game.Parked.Find(c => c.Owner == "danny");
            if (car != null)
            {
                b.Pos = car.Pos + new Vector2(0, 80);
                game.DevBody("drag", b);
                game.DevBody("trunk", b, car);
                for (float t = 0; t < 8 && game.BodyWorkGoing; t += .2f) yield return Wait(.2f);
                Check("A5: into the car's trunk", b.Where == Bodies.Trunk && b.Car == car, b.Where);
                game.DevBody("untrunk", b, car);
                for (float t = 0; t < 8 && game.BodyWorkGoing; t += .2f) yield return Wait(.2f);
                Check("A5: and out of it again", b.Where is Bodies.Open or Bodies.Dragged, b.Where);
                game.DevBody("drop", b);
            }

            // the coroner's men: reported, an officer comes, the body is carried off
            var c2 = Victim(Danny.Pos + new Vector2(-90, 30), "characters/worker", 4343);
            yield return Steps(2);
            Kill(c2);
            yield return Steps(3);
            var b2 = game.Dead.All.Last();
            b2.Found = true;
            game.Police.Report(b2.Pos, game.Police.DistrictAt(b2.Pos), 0f, "a body", .2f);
            b2.Reported = true;
            b2.CollectIn = .5f;
            b2.Investigated = true;
            for (float t = 0; t < 25 && game.Dead.All.Contains(b2); t += .5f) yield return Wait(.5f);
            Check("A1/A5: the coroner's men come for a body that was found, and carry it off", !game.Dead.All.Contains(b2) || b2.Where == Bodies.Carried, b2.Where);
            yield return Shot("u012_coroner");

            // hidden bodies over a night
            var news = new List<string>();
            var hidden = Victim(Danny.Pos + new Vector2(140, -60), "characters/clerk", 4444);
            yield return Steps(2);
            Kill(hidden);
            yield return Steps(3);
            var b3 = game.Dead.All.Last();
            b3.Where = Bodies.Grave;
            game.DevOvernight(news);
            Check("A5: a body buried in the cemetery stays buried overnight", game.Dead.All.Contains(b3) && b3.Where == Bodies.Grave, string.Join(" | ", news));

            // a policeman killed
            var officer = game.Police.Everyone().FirstOrDefault(o => o.Body.Active && !o.Body.Down);
            if (officer == null) Note("SKIPPED A1: no officer on the street");
            else
            {
                officer.Body.Place(Danny.Pos + new Vector2(160, 0), 0);
                game.Police.DevFired();
                Kill(officer.Body);
                yield return Steps(5);
                Check("A1: a policeman killed: a manhunt, and the heat goes up", game.Police.Manhunt > 0 && game.Rackets.Underworld.Heat >= 6, $"manhunt {game.Police.Manhunt:0} s, heat {game.Rackets.Underworld.Heat}");
                var ob = game.Dead.All.LastOrDefault(x => x.Officer);
                Check("A1: and his body is an officer's", ob != null && ob.Name == "a policeman", ob?.Name);
            }
        }

        // ------------------------------------------------------------------ the carjack

        IEnumerator U012Carjack()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1260, "clear");
            yield return Wait(3f);
            Car car = null;
            for (float t = 0; t < 30f && car == null; t += .2f)
            {
                car = game.Life.Flow.Motors.Select(m => m.Car).FirstOrDefault(c => c != null && c.Active && c.Speed < 20f && game.View.View.Contains(c.Pos) && !c.Damage.EngineDead);
                if (car == null && t > 4f) foreach (var m in game.Life.Flow.Motors) if (m.Car != null && m.Car.Active && game.View.View.Contains(m.Car.Pos) && !m.Car.Damage.EngineDead) m.Yield = 3f;
                if (car == null) yield return Wait(.2f);
            }
            if (car == null) { Note("SKIPPED A2: no car of the street stopped"); yield break; }
            Vector2 f = MapMath.FromAngle(car.Heading), left = -RoadGraph.Right(f);
            Danny.Danny.Place(car.Pos + left * (car.Type.size.y * .5f + 16f), MapMath.Angle(-left));
            game.View.Snap(Danny.Pos);
            yield return new WaitForFixedUpdate();
            yield return Press();
            var fl = game.flights.FirstOrDefault(x => x.Car == car);
            Check("A2: E beside a stopped car: Danny pulls the door open", fl != null, car.Type.id);
            if (fl == null) yield break;
            bool fell = false, rolled = false, inBefore = false, shot = false;
            for (float t = 0; t < 4f && game.flights.Contains(fl); t += Time.deltaTime)
            {
                if (fl.Who.Tumbling) { fell = true; if (fl.Who.TumbleRoll > .1f) rolled = true; }
                if (Danny.Car == car && !fl.Thrown) inBefore = true;
                if (!shot && fl.Who.Tumbling && fl.Who.TumbleFall > .6f) { shot = true; yield return Shot("u012_carjack_thrown"); }
                yield return null;
            }
            Check("A2: the driver is hauled out and thrown down backwards, and rolls", fl.Thrown && fell && rolled, $"thrown {fl.Thrown}, fell {fell}, rolled {rolled}");
            Check("A2: Danny gets in only after", !inBefore && Danny.Car == car, $"entered {fl.Entered}, {(Danny.Pos - car.Pos).magnitude:0} px from the car, on foot {Danny.OnFoot}");
        }

        // ------------------------------------------------------------------ cars that strike

        IEnumerator U012Strike()
        {
            game.Stage(Widening.Point(WorksAt.x, WorksAt.y), 1290, "clear");
            yield return Wait(3f);
            Person struck = null;
            Car by = null;
            for (int tries = 0; tries < 12 && struck == null; tries++)
            {
                by = game.Life.Flow.Motors.Select(m => m.Car).FirstOrDefault(c => c != null && c.Active && c.Speed > 120f && game.View.View.Contains(c.Pos));
                if (by == null) { yield return Wait(.5f); continue; }
                var p = Victim(by.Pos + MapMath.FromAngle(by.Heading) * (by.Type.size.x * .5f + 24f), "characters/worker", 4500 + tries);
                p.OnPavement = false;
                for (float t = 0; t < 1.2f; t += .1f) { yield return Wait(.1f); if (p.Down || p.Condition.IsHurt || p.Knocked > 0) break; }
                if (p.Down || p.Condition.IsHurt || p.Knocked > 0) struck = p;
            }
            if (struck == null) { Note("SKIPPED A3: no car of the street came fast enough"); yield break; }
            Check("A3: a car of the street strikes a man in its road and hurts him", struck.Condition.IsHurt || struck.Down, $"{by.Type.id}: {(struck.Down ? "down" : $"hurt {struck.Condition.Total}")}");
            yield return Shot("u012_struck");
        }

        // ------------------------------------------------------------------ the inventory and the card

        IEnumerator U012Inventory()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            game.Rackets.Goods.Add("a radio", "radio", 1200, "test", "a test", game.Rackets.Night);
            game.DevInventory(true);
            yield return Wait(.3f);
            var inside = game.InventoryNow();
            Check("A6: I opens what Danny carries, radios with it", game.InventoryOpen && inside.Goods.Any(r => r.Name.Contains("radio")), $"{inside.Money}; {string.Join(", ", inside.Weapons)}; {string.Join(", ", inside.Goods.Select(r => r.Name))}");
            yield return Shot("u012_inventory");
            game.DevInventory(false);
            yield return Wait(.2f);
            Check("A6: and closes it", !game.InventoryOpen && game.Mode == Game.Modes.Playing);
            var hud = game.HudForChecks;
            hud.ShowHelp(14f);
            Check("A7: the controls card is up at the start", hud.HelpShown);
            hud.HideHelp();
            Check("A7: it can be dismissed", !hud.HelpShown);
            game.ControlsCard();
            Check("A7: and brought back", hud.HelpShown);
            hud.HideHelp();
            yield return null;
        }

        // ------------------------------------------------------------------ citizens

        SavedCharacter MakeCitizen(string name, string baseId, string[] roles, float weight)
        {
            var go = new GameObject("smoke figure");
            var who = go.AddComponent<ModularCharacter>();
            Characters.Profiles.Begin(who, Roster.Catalog, CitizenBases.Of(baseId));
            var c = Characters.Profiles.Capture(who, new SavedCharacter { Name = name, Occupations = roles.ToList(), SpawnWeight = weight, Enabled = true, Purpose = "citizen", Base = baseId });
            Destroy(go);
            Roster.Files.Keep(c);
            return c;
        }

        IEnumerator U012Citizens()
        {
            var t0 = Time.realtimeSinceStartup;
            var a = MakeCitizen("Smoke Stanislaw", "dock_hand", new[] { "dockworker", "worker", "police" }, 10);
            var b = MakeCitizen("Smoke Edna", "matron", new[] { "pedestrian_w" }, 10);
            var c = MakeCitizen("Smoke Off", "old_man", new[] { "pedestrian" }, 10);
            c.Enabled = false;
            Roster.Files.Keep(c);
            Roster.Reload(true);
            float took = Time.realtimeSinceStartup - t0;
            Check("B: citizens saved as files with roles, frequency and on/off", Roster.Profiles.Count(p => p.Name.StartsWith("Smoke")) == 3 && File.Exists(Path.Combine(Roster.Files.Characters, a.Id + ".json")));
            string keyA = Roster.CitizenPrefix + a.Id;
            var main = Roster.SheetsOf(keyA)?["main"];
            Check("C: their sprites drawn in the game's own sheets (main, aim, tommy, down)", main != null && main.width == 480 && main.height == 864 && Roster.SheetsOf(keyA)["down"].width == 72 && Art.HasFigure(keyA),
                $"{Roster.Drawn} figures of four sheets drawn in {took:0.0} s; main {main?.width}x{main?.height}");
            Check("C: a citizen in a role with a uniform has one (police, workman)", Art.HasFigure(keyA + "@policeman") && Art.HasFigure(keyA + "@workman"));
            Check("B: one switched off is not drawn", !Art.HasFigure(Roster.CitizenPrefix + c.Id));
            if (main != null) File.WriteAllBytes(Path.Combine(folder, "u012_citizen_sheet.png"), main.EncodeToPNG());

            // read back from the cache, not drawn again
            Roster.ForgetMade();
            Roster.Reload(true);
            Check("C: next time the sheets come from the cache", Roster.Read >= 4 && Roster.Drawn == 0 && Art.HasFigure(keyA), $"{Roster.Read} read, {Roster.Drawn} drawn");

            // into the city by role
            var picks = new Dictionary<string, int>();
            int dockers = 0, ladies = 0, police = 0, men = 0;
            for (int s = 0; s < 400; s++)
            {
                if (Appearances.Pick("characters/docker", null, s) == keyA + "@shirt_and_suspenders" || Appearances.Pick("characters/docker", null, s).StartsWith(keyA)) dockers++;
                if (Appearances.Of("characters/lady", s).StartsWith(Roster.CitizenPrefix + b.Id)) ladies++;
                if (Appearances.Pick("characters/police", null, s).StartsWith(keyA)) police++;
                if (Appearances.Of("characters/patron_man", s).StartsWith(Roster.CitizenPrefix + c.Id)) men++;
            }
            Check("B: the city sends them out in their roles, now and then", dockers is > 10 and < 400 && ladies > 10 && police > 10, $"of 400: docker {dockers}, lady {ladies}, police {police}");
            Check("B: one switched off never turns up", men == 0);
            Check("B: the same person of the crowd is always the same citizen", Enumerable.Range(0, 50).All(s => Appearances.Of("characters/lady", s) == Appearances.Of("characters/lady", s)));
            Check("B: a man's role is not given to a woman", Enumerable.Range(0, 400).All(s => !Appearances.Of("characters/patron_man", s).StartsWith(Roster.CitizenPrefix + b.Id)));
            Check("B: a police citizen wears the uniform", Enumerable.Range(0, 400).Select(s => Appearances.Pick("characters/police", null, s)).Where(k => k.StartsWith(keyA)).All(k => k.EndsWith("@policeman")));

            // never two of one person at once
            int seed = Enumerable.Range(0, 400).First(s => Appearances.Of("characters/lady", s).StartsWith(Roster.CitizenPrefix + b.Id));
            var edna = new Person(game.transform, "edna", "characters/lady", Appearances.Of("characters/lady", seed), seed) { Active = true };
            edna.Place(Danny.Pos + new Vector2(40, 30), 0);
            Check("B: a citizen who is about is not sent again", Enumerable.Range(0, 400).All(s => !Appearances.Of("characters/lady", s).StartsWith(Roster.CitizenPrefix + b.Id)) && edna.Profile == b.Id);
            yield return Steps(2);
            yield return Shot("u012_citizen_in_city");

            // into the street: the crowd, the police
            game.Stage(Corner, 1260, "clear"); yield return Wait(4f);
            var about = game.Life.Everyone().Where(p => p.Body.Active && Roster.IsMade(p.Body.Appearance)).Select(p => p.Body.Profile).ToList();
            Note($"     citizens about after the street fills: {about.Count} ({string.Join(", ", about.Select(Roster.NameOf))})");
            Check("B: no citizen twice on the street", about.Distinct().Count() == about.Count);
            Destroy(edna.Root);
        }

        // ------------------------------------------------------------------ named

        IEnumerator U012Named()
        {
            string before = Appearances.Pick("characters/bartender", "augie", 0);
            var go = new GameObject("smoke figure");
            var who = go.AddComponent<ModularCharacter>();
            Characters.Profiles.Begin(who, Roster.Catalog, CitizenBases.Of("stout_man"));
            var c = Characters.Profiles.Capture(who, new SavedCharacter { Name = "Augie", Purpose = "named", Target = "augie", Enabled = true });
            Destroy(go);
            Roster.Files.Keep(c);
            Roster.Reload(true);
            string after = Appearances.Pick("characters/bartender", "augie", 0);
            Check("D: a named character's look changed, and nothing else", before == "bartender" && after == "nm_augie" && Art.HasFigure("nm_augie"), $"{before} -> {after}");
            Check("D: others keep theirs", Appearances.Pick("characters/bartender", "gus", 0) == "bartender");
            Roster.Files.Delete(c.Id);
            Roster.Reload(true);
            Check("D: restored to the original", Appearances.Pick("characters/bartender", "augie", 0) == "bartender");
            yield return null;
        }

        // ------------------------------------------------------------------ the studio

        IEnumerator U012Studio()
        {
            game.ToTitle(); yield return Wait(.5f);
            game.CharacterStudio();
            for (float t = 0; t < 10 && StudioLink.Open == null; t += .1f) yield return Wait(.1f);
            var studio = StudioLink.Open;
            Check("E: Character Studio opens from the title", game.StudioOpen && studio != null);
            if (studio == null) yield break;
            yield return Wait(1f);
            yield return Shot("u012_studio_create");
            studio.Show(1);
            studio.Named("danny");
            yield return Wait(.5f);
            yield return Shot("u012_studio_named");
            studio.Show(2);
            yield return Wait(.3f);
            yield return Shot("u012_studio_manage");
            // one made through the studio itself
            bool saved = studio.Citizen("Smoke Studio", "young_woman", new[] { "pedestrian_w", "singer" });
            yield return Wait(.3f);
            yield return Shot("u012_studio_saved");
            var made = Roster.Profiles.FirstOrDefault(p => p.Name == "Smoke Studio");
            Check("E: a citizen made and saved in the studio, drawn for the city", saved && made != null && Art.HasFigure(Roster.CitizenPrefix + made.Id), made?.Id);
            StudioLink.Close();
            for (float t = 0; t < 5 && StudioLink.Open != null; t += .1f) yield return Wait(.1f);
            Check("E: back to the title, the city as it was", !game.StudioOpen && StudioLink.Open == null && game.Mode == Game.Modes.Title && game.View.Camera.enabled);
            yield return Wait(1f);
            yield return Shot("u012_back_from_studio");
        }

        // ------------------------------------------------------------------ saves

        IEnumerator U012Saves()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(1f);
            var p = Victim(Danny.Pos + new Vector2(80, 40), "characters/patron_man", 4600);
            yield return Steps(2);
            Kill(p);
            yield return Steps(3);
            var b = game.Dead.All.Last();
            b.Searched = true;
            Vector2 at = b.Pos;
            game.Save(2);
            game.Load(SaveGame.Read(2));
            yield return Steps(10);
            var again = game.Dead.All.FirstOrDefault(x => (x.Pos - at).magnitude < 1f);
            Check("F: bodies are saved and loaded where they lay, searched as they were", again != null && again.Searched, $"{game.Dead.All.Count} bodies");

            // a save of U011's (no bodies in it)
            string file = Path.Combine(SaveGame.Folder, "slot2.json");
            var json = JObject.Parse(File.ReadAllText(file));
            json.Remove("Bodies");
            File.WriteAllText(file, json.ToString());
            var s = SaveGame.Read(2);
            if (s != null) game.Load(s);
            yield return Steps(10);
            Check("F: a U011 save (no bodies, no citizens) still loads and plays", s != null && game.Mode == Game.Modes.Playing && game.Dead.All.Count == 0);
            string real = Path.Combine(folder, "..", "u011-save.json");
            if (File.Exists(real))
            {
                File.Copy(real, file, true);
                s = SaveGame.Read(2);
                if (s != null) game.Load(s);
                yield return Steps(10);
                Check("F: the U011 build's own save loads", s != null && game.Mode == Game.Modes.Playing);
            }
            else Note("     (no u011-save.json beside the run's folder; the stripped save stands for it)");
        }
    }
}
