using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: under the streets, as a player goes: down a manhole and up its ladder, through the cellars' iron doors and the
    /// sewers' arches, down a station's stairs to the platform, a train to the next station and up again; a run carried and
    /// paid for, a crate collected at the outfall, a sting; a case growing from sightings into an operation; a copper who
    /// saw Danny go down a manhole coming down after him; saved and loaded on a platform. -smoke &lt;folder&gt; u007
    /// </summary>
    public partial class Smoke
    {
        IEnumerator BeneathTheStreets()
        {
            game.Stage(HatchOf("hatch/alley").pos + new Vector2(0, 40f), 1290, "clear");
            // the pictures are read ahead from the title on; a player is never down a manhole before that is done
            float waited = 0;
            for (int was = -1; waited < 40f && Art.Loaded != was; waited += 1f) { was = Art.Loaded; yield return Wait(1f); }
            Note($"INFO {Art.Loaded} pictures read ahead after {waited:0} s");
            yield return OnStreet(HatchOf("hatch/alley").pos + new Vector2(0, 16f));
            yield return Walked("in the alley", Vector2.left);
            yield return UnderData();
            yield return ManholeDownAndUp();
            yield return DoorsAndArches();
            yield return StationStairs();
            yield return RideTheTrain();
            yield return RunsCarried();
            yield return CaseGrows();
            yield return ChaseUnderground();
            yield return SavedBelow();
            Time.timeScale = 1;
            yield return BelowSpeed();
        }

        /// <summary>Frame times under the street, as U006 measured its floors: the night street first, to compare.</summary>
        IEnumerator BelowSpeed()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            game.Stage(HatchOf("hatch/alley").pos + new Vector2(0, 40f), 1260, "rain");
            yield return Timed("the alley over the steam main, night, rain");
            foreach (var (id, at) in new[] { ("sewer_steam", new Vector2(3100f, 150f)), ("sewer_chamber", new Vector2(3830f, 680f)), ("freight_north", new Vector2(-3172f, 3000f)),
                ("subway_marlowe_mezz", new Vector2(2660f, 1000f)), ("subway_marlowe", new Vector2(2670f, 768f)), ("subway_halloran", new Vector2(-2009f, 1278f)) })
            {
                yield return Stand(id, at + Below.Offset);
                yield return Timed(id + (Here == id ? "" : $" (stood in {Here})"));
            }
            var plat = game.Rooms.PlaceOf("subway_marlowe").Plan.channels.First(c => c.kind == "platform").rect;
            yield return Stand("subway_marlowe", new Vector2(plat.center.x, plat.yMin + 14f));
            for (float t = 0; t < 40f && !game.Subway.Trains.Any(x => x.Moving && (x.Pos - Danny.Pos).magnitude < 600f); t += .25f) yield return Wait(.25f);
            yield return Timed("the Marlowe Avenue platform, a train coming in");
            Note($"MEMORY {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB reserved");
        }

        /// <summary>A second's walk: how far, the longest frame, the garbage collections, and which part of the game took longest.</summary>
        IEnumerator Walked(string where, Vector2 way)
        {
            Vector2 before = Danny.Pos;
            float slowest = 0;
            int gc = System.GC.CollectionCount(0);
            Meter.Longest();
            Keys.Move = way;
            for (float w = 0; w < 1f; w += Time.unscaledDeltaTime) { slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); yield return null; }
            Keys.Move = Vector2.zero;
            string parts = Meter.Longest();
            gc = System.GC.CollectionCount(0) - gc;
            yield return Wait(.2f);
            float went = (Danny.Pos - before).magnitude;
            Check($"he walks {where}", went > 80f, $"{went:0} px in a second; longest frame {slowest * 1000:0} ms; {gc} collections; longest parts: {parts}; heap {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20} MB");
        }

        Below.Hatch HatchOf(string id) => Below.Networks.SelectMany(n => n.hatches).First(h => h.id == id);
        LinkData LinkOf(string room, string id) => game.Rooms.PlaceOf(room).Plan.links.First(l => l.id == id);

        /// <summary>On the street, at a place.</summary>
        IEnumerator OnStreet(Vector2 at)
        {
            game.Rooms.Follow(at, true, true);
            Danny.Danny.Place(at, Mathf.PI * .5f);
            game.Rooms.Follow(at, true, true);
            game.View.Snap(at);
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
        }

        /// <summary>By a door or ladder, facing it, and E.</summary>
        IEnumerator UseLink(string room, string id)
        {
            var l = LinkOf(room, id);
            yield return Stand(room, l.pos - l.side * 20f, MapMath.Angle(l.side));
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            var t = game.Targets.FirstOrDefault(x => x.Kind == Game.TargetKind.Link && x.InReach);
            Check($"{room}: \"{l.prompt}\" is offered", t.Prompt == l.prompt, $"offered \"{t.Prompt}\"");
            yield return Press();
            yield return Wait(.4f);
        }

        IEnumerator UnderData()
        {
            Check("U007: three networks under the streets", Below.Networks.Length == 3, string.Join(", ", Below.Networks.Select(n => $"{n.id} {n.rooms.Length} rooms, {n.hatches.Length} manholes")));
            foreach (var s in Below.Stations)
                Check($"{s.name}: its hall in the street and its platform below", game.Rooms.PlaceOf(s.hall) != null && game.Rooms.PlaceOf(s.platform) != null);
            var bad = game.Rooms.Places.SelectMany(p => p.Plan.links.Where(l => l.to != null && l.to != "street" && game.Rooms.PlaceOf(l.to) == null).Select(l => l.id)).ToList();
            Check("every door below goes somewhere, and back", bad.Count == 0 && LinkOf("marlowe_cellar", "link/marlowe_steam").to == "sewer_steam", string.Join(", ", bad));
            yield break;
        }

        IEnumerator ManholeDownAndUp()
        {
            var h = HatchOf("hatch/alley");
            yield return OnStreet(h.pos + new Vector2(0, 16f));
            yield return Wait(.6f);
            var t = game.Targets.FirstOrDefault(x => x.Kind == Game.TargetKind.Hatch);
            Check("a manhole in the alley behind Marlowe Avenue can be used", t.InReach && t.Prompt == h.prompt, $"\"{t.Prompt}\"");
            yield return Press();
            float worst = 0;
            for (float w = 0; w < 1.2f; w += Time.unscaledDeltaTime) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
            Note($"INFO longest frame in the second after going down the manhole: {worst * 1000:0} ms");
            Check("down the manhole: the steam main", game.Deep && Here == "sewer_steam", $"{Here}, really at {Below.Up(Danny.Pos)}");
            yield return Shot("u007_steam_main");
            yield return Walked("along the steam main", Vector2.right);

            yield return UseLink("sewer_steam", "link/alley");
            Check("up the ladder: back in the alley", !game.Deep && game.Rooms.Current == null && (Danny.Pos - h.pos).magnitude < 40f, $"{Here} at {Danny.Pos}");
        }

        IEnumerator DoorsAndArches()
        {
            yield return UseLink("sewer_steam", "link/steam_cellar");
            Check("from the steam main into Marlowe Flats' cellar", Here == "marlowe_cellar", Here);
            yield return UseLink("marlowe_cellar", "link/marlowe_steam");
            Check("and back through the iron door", Here == "sewer_steam" && game.Deep, Here);
            yield return UseLink("sewer_maint", "link/sewer_subway");
            Check("the sewer's maintenance door to the subway's tail tracks", Here == "subway_tail_east", Here);
            yield return UseLink("subway_tail_east", "link/subway_sewer");
            Check("and back to the sewer", Here == "sewer_maint", Here);
            yield return UseLink("ledger_cellar", "link/ledger_freight");
            Check("from the Ledger's cellar into the freight tunnel", Here == "freight_ledger", Here);
            yield return Shot("u007_freight");
            yield return UseLink("freight_bohemia", "link/freight_bohemia");
            Check("from the freight tunnel up into the Hotel Bohemia's cellar", Here == "bohemia_cellar", Here);
            // through an arch, walking: the Wharf Street sewer into the overflow chamber
            var w = game.Rooms.PlaceOf("sewer_wharf").Plan.room;
            yield return Stand("sewer_wharf", new Vector2(w.xMax - 30f, w.yMax - 40f), Mathf.PI * .5f);
            yield return Go(new Vector2(0, 1), 1.4f);
            Check("through the arch into the overflow chamber", Here == "sewer_chamber", Here);
            yield return Shot("u007_chamber");
        }

        /// <summary>Along a flight by the walking keys, to where it leads: the place he is really at never jumps.</summary>
        IEnumerator Flight(string from, FlightData f, bool up, string to, string shot = null)
        {
            Vector2 way = up ? f.rise : -f.rise, start = (up ? f.Foot : f.Head) - way * 26f;
            yield return Stand(from, start, MapMath.Angle(way));
            float jump = 0;
            string where = "", was = Here;
            Vector2 last = Below.Up(Danny.Pos);
            Keys.Move = way;
            for (float t = 0; t < 3.5f && (Here != to || t < .3f); t += Time.deltaTime)
            {
                yield return null;
                float v = (Below.Up(Danny.Pos) - last).magnitude / Mathf.Max(Time.deltaTime, 1 / 50f);
                if (t > .15f && v > jump) { jump = v;   // the first steps settle him where the test stood him
                    where = $" ({last} to {Below.Up(Danny.Pos)} in {Time.deltaTime * 1000:0} ms, {was} to {Here})"; }
                last = Below.Up(Danny.Pos);
                was = Here;
            }
            yield return Wait(.5f);
            Keys.Move = Vector2.zero;
            yield return Wait(.3f);
            Check($"{from} {(up ? "up" : "down")} the stairs to {to}", Here == to && jump < 420f, $"{Here}; fastest {jump:0} px/s where he really is{(jump >= 420f ? where : "")}");
            if (shot != null) yield return Shot(shot);
        }

        IEnumerator StationStairs()
        {
            var hall = game.Rooms.PlaceOf("station_marlowe").Plan.flights[0];
            yield return Flight("station_marlowe", hall, false, "subway_marlowe_mezz", "u007_mezzanine");
            Check("under the street at the foot of the stairs", game.Deep);
            var mezz = game.Rooms.PlaceOf("subway_marlowe_mezz").Plan;
            var down = mezz.flights.First(f => f.lower == "subway_marlowe");
            yield return Flight("subway_marlowe_mezz", down, false, "subway_marlowe", "u007_platform");
            var plat = game.Rooms.PlaceOf("subway_marlowe").Plan.flights.First(f => f.upper == "subway_marlowe_mezz");
            yield return Flight("subway_marlowe", plat, true, "subway_marlowe_mezz");
            var back = mezz.flights.First(f => f.upper == "station_marlowe");
            yield return Flight("subway_marlowe_mezz", back, true, "station_marlowe");
            Check("up in the street's hall again", !game.Deep);
        }

        IEnumerator RideTheTrain()
        {
            var s = game.Subway;
            var plan = game.Rooms.PlaceOf("subway_marlowe").Plan;
            Rect island = plan.channels.First(c => c.kind == "platform").rect;
            yield return Stand("subway_marlowe", new Vector2(island.center.x, island.yMin + 14f), -Mathf.PI * .5f);
            Time.timeScale = 4;
            Subway.Train train = null;
            for (float t = 0; t < 40f && train == null; t += .25f)
            {
                train = s.Trains.FirstOrDefault(x => !x.Moving && s.StationAt(x)?.id == "marlowe" && x.Wait > 5f);
                yield return Wait(.25f);
            }
            Time.timeScale = 1;
            Check("a train stands at Marlowe Avenue", train != null);
            if (train == null) yield break;
            Vector2 door = train.Closest(Danny.Pos);
            Vector2 side = (island.center - door).normalized;
            yield return Stand("subway_marlowe", door + new Vector2(0, Mathf.Sign(side.y) * 34f), MapMath.Angle(-side));
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            var t0 = game.Targets.FirstOrDefault(x => x.Kind == Game.TargetKind.Train);
            Check("\"Board the train\" at its door", t0.InReach && t0.Prompt.StartsWith("Board"), $"\"{t0.Prompt}\"");
            yield return Press();
            yield return Wait(.3f);
            Check("aboard", s.Riding == train, "");
            Time.timeScale = 4;
            bool shot = false;
            Below.Station at = null;
            for (float t = 0; t < 60f && at == null; t += .25f)
            {
                if (!shot && train.Speed > 200f) { Time.timeScale = 1; yield return Shot("u007_tunnel_ride"); Time.timeScale = 4; shot = true; }
                if (!train.Moving && s.StationAt(train) is { } st && st.id != "marlowe") at = st;
                yield return Wait(.25f);
            }
            Time.timeScale = 1;
            Check("the train runs to the next station", at != null, at?.name ?? "never stopped");
            if (at == null) yield break;
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return Press();
            yield return Wait(.4f);
            Check($"off at {at.name}", s.Riding == null && Here == at.platform, Here);
            yield return Shot("u007_off_the_train");
        }

        IEnumerator RunsCarried()
        {
            var r = game.Rackets;
            var runs = r.Smuggling;
            runs.Current = null;
            runs.Rest.Clear();
            int money = r.Money;
            yield return OnStreet(Below.Up(Danny.Pos));
            game.Talk.With("feeney", null, "run");
            yield return Wait(.2f);
            Check("Mr. Feeney has a run", game.Talk.Going && game.Talk.Page.Choices.Any(c => c.Id == "run_take"), game.Talk.Page?.Text);
            game.Talk.With("feeney", null, "run_take");
            yield return Wait(.2f);
            game.Talk.End();
            Check("taken: carrying his film cans", runs.Carrying && runs.Job?.Id == "reefer");
            var place = game.Rooms.Places.First(p => p.Plan.people.Any(o => o.id == "hanley"));
            var hanley = place.Plan.people.First(o => o.id == "hanley");
            yield return Stand(place.Plan.id, hanley.pos + MapMath.FromAngle(hanley.facing) * 30f);
            var room = game.Rooms.Get(place.Plan.id);
            game.Talk.With("hanley", room);
            yield return Wait(.2f);
            Check("Bull Hanley takes the delivery", game.Talk.Going && game.Talk.Page.Choices.Any(c => c.Id == "run_give"), string.Join(" / ", game.Talk.Page?.Choices.Select(c => c.Text) ?? new string[0]));
            game.Talk.With("hanley", room, "run_give");
            yield return Wait(.2f);
            game.Talk.End();
            Check("delivered and paid; the run is in the journal", !runs.Carrying && r.Money > money && runs.Delivered >= 1, $"+{Rackets.Dollars(r.Money - money)}");

            // Dutch's whisky, collected at the outfall grate: a crate in his arms
            runs.Rest.Clear();
            runs.Take(runs.Offer("dutch", r.Night, false));
            var grate = game.Rooms.PlaceOf("sewer_outfall").Plan.spots.First(x => x.id == "outfall_grate");
            yield return Stand("sewer_outfall", grate.pos + new Vector2(-20f, 0));
            game.Talk.With("outfall_grate", game.Rooms.Current, "run_collect");
            yield return Wait(.2f);
            game.Talk.End();
            Check("Dutch's cases collected at the outfall", runs.Carrying && runs.Job.Crate);
            runs.Current = null;
            Danny.Danny.Carry(false);

            // Feld's suitcase to a buyer the police have turned
            runs.Rest.Clear();
            var sting = runs.Offer("feld", r.Night, true);
            runs.Take(sting);
            var grey = game.Rooms.PlaceOf("subway_marlowe").Plan.people.First(o => o.id == "greycoat");
            yield return Stand("subway_marlowe", grey.pos + new Vector2(0, -26f));
            game.Talk.With("greycoat", game.Rooms.Current, "run_give");
            yield return Wait(.2f);
            game.Talk.End();
            yield return Wait(.5f);
            int below = game.Police.Officers.Count(o => Below.Deep(o.Body.Pos) && o.Brain.Hunting);
            Check("a sting: the goods are lost and the police come down the stairs", runs.Current == null && runs.Lost >= 1 && below >= 1, $"{below} officers below");
            yield return Shot("u007_sting");
            game.Calm();
            yield return OnStreet(Below.Up(Danny.Pos) + new Vector2(0, 0));
        }

        IEnumerator CaseGrows()
        {
            var r = game.Rackets;
            var i = r.Intel;
            for (int k = 0; k < 3; k++) i.Observe("hatch/alley", "the manhole in the alley", "Riverside", "a man went down the manhole carrying something", .8f, true, r.Night);
            i.EndNight(r.Night);
            var c = i.CaseAt("hatch/alley");
            Check("sightings at the alley manhole open a case", c != null, c == null ? "" : $"case {c.Id}: {c.Suspect}, evidence {c.Evidence:0.0}");
            i.Evidence("golden_lantern", "the Golden Lantern", "Market Street", "slot machines seen through the back door", 3f, r.Night);
            foreach (var x in i.Cases) if (x.Open) x.Stage = x.Evidence >= Intel.Raid ? "raid" : x.Evidence >= Intel.Search ? "stakeout" : "watch";
            i.Planned = -1;
            i.Plan(r.Night, false);
            Check("the strongest case first: a raid on the Golden Lantern", i.Tonight.FirstOrDefault()?.Kind == "raid" && i.Tonight[0].Place == "golden_lantern",
                string.Join(", ", i.Tonight.Select(o => $"{o.Kind} {o.Place ?? o.District}")));
            Check("no more men than the precinct has", i.Tonight.Sum(o => o.Kind == "raid" ? 2 : 1) <= Intel.Men, $"{i.Tonight.Count} operations");
            // with the other cases closed, the alley's gets its man
            foreach (var x in i.Cases) if (x.Open && x.Place != "hatch/alley") x.Stage = "closed";
            i.Planned = -1;
            i.Plan(r.Night, false);
            Check("a plainclothesman for the alley manhole", i.Tonight.Any(o => o.Kind == "watch" && o.Place == "hatch/alley"), string.Join(", ", i.Tonight.Select(o => $"{o.Kind} {o.Place ?? o.District}")));
            game.Calm();
            Check("tonight's operations stand in the street", game.Operations > 0, $"{game.Operations}");
            yield return OnStreet(HatchOf("hatch/alley").pos + new Vector2(40f, 50f));
            yield return Wait(.5f);
            yield return Shot("u007_watcher");
        }

        IEnumerator ChaseUnderground()
        {
            game.Calm();
            // what stands between a copper and the alley's manhole
            var a = HatchOf("hatch/alley");
            var hits = Physics2D.LinecastAll(Map.ToUnity(a.pos + new Vector2(0, 14f)), Map.ToUnity(a.pos + new Vector2(80f, 14f)), PhysicsLayers.WorldMask);
            Note("INFO between the alley manhole and 80 px east: " + string.Join(", ", hits.Select(x => $"{x.collider.name} {x.collider.bounds.size.x / Map.Unit:0}x{x.collider.bounds.size.y / Map.Unit:0}")));
            var h = HatchOf("hatch/wharf_north");
            yield return OnStreet(h.pos + new Vector2(14f, 0));
            var o = game.Police.Officers.OrderBy(x => (x.Body.Pos - h.pos).sqrMagnitude).First();
            // somewhere along the street he can see the manhole from, a fair way off
            int tried = 0;
            bool seen = false;
            foreach (float d in new[] { 110f, 90f, 70f, 50f })
            {
                for (int k = 0; k < 16 && !seen; k++, tried++)
                {
                    Vector2 at = Danny.Pos + MapMath.FromAngle(k * Mathf.PI / 8f) * d;
                    o.Body.Place(at, MapMath.Angle(Danny.Pos - at));
                    seen = game.Police.Sees(o, Danny.Pos);
                }
                if (seen) break;
            }
            Note($"INFO the copper: active {o.Body.Active}, a clear line after {tried} tries: {seen}");
            o.Brain.Recognise(Danny.Pos);
            yield return Wait(.15f);
            string before = $"{o.Brain.State}, knows him {o.Brain.KnowsHim}, {(o.Body.Pos - Danny.Pos).magnitude:0} px off, sees {game.Police.Sees(o, Danny.Pos)}";
            yield return Press();
            yield return Wait(.3f);
            Check("down the manhole with a copper watching", game.Deep, $"{Here}; the copper: {before}; {game.Following(o)}");
            float t = 0;
            string log = "";
            while (t < 14f && !Below.Deep(o.Body.Pos)) { t += .25f; if (Mathf.Abs(t % 2f) < .01f) log += $" | {t:0}s {o.Brain.State} {(o.Body.Pos - h.pos).magnitude:0} px"; yield return Wait(.25f); }
            Check("the copper who saw him go down comes down after him", Below.Deep(o.Body.Pos), $"{t:0.0} s; {game.Following(o)}{log}");
            yield return Wait(1f);
            yield return Shot("u007_chase_below");
            game.Calm();
        }

        IEnumerator SavedBelow()
        {
            var island = game.Rooms.PlaceOf("subway_halloran").Plan.channels.First(c => c.kind == "platform").rect;
            yield return Stand("subway_halloran", island.center + new Vector2(0, 60f));
            Vector2 was = Danny.Pos;
            bool written = game.Save(3);
            yield return Wait(.3f);
            game.Load(SaveGame.Read(3));
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            Check("saved on the Halloran Square platform, and loaded there", written && Here == "subway_halloran" && game.Deep && (Danny.Pos - was).magnitude < 30f, $"{Here} at {Below.Up(Danny.Pos)}");
            yield return Shot("u007_loaded_below");
        }
    }
}
