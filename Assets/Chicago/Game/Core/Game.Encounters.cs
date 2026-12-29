using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U015: what Danny comes upon. Nothing announces it: it is staged out of his sight, on his way, on few nights and never
    /// twice in a row, and it goes on without him. If he stands and looks they notice; if he steps up, there is a page
    /// (EncounterTalk); if he walks on, it finishes, and he knows what he knows.
    /// </summary>
    public partial class Game
    {
        class Encounter
        {
            public Encounters.Scene Scene;
            public Vector2 At, To;
            /// <summary>The room it is in, or null for the street.</summary>
            public string Room;
            public Site Lot;
            public Car Car;
            public string Who = "", By = "", Place = "";
            public readonly Dictionary<string, Person> Cast = new();
            public readonly Dictionary<Person, Vector2> Going = new();
            public readonly List<(string kind, Vector2 at, float rot)> Props = new();
            public float T, Near, Watched, After, Sound;
            public bool Seen, Noticed, Ended, Done, Body, Fight;
            public string Id => Scene.Id;
            public Person this[string role] => Cast.TryGetValue(role, out var p) ? p : null;
        }

        Encounter enc;
        float encounterDue;
        Transform encActors;
        /// <summary>The bodies of earlier ones, worn again: most are put up and taken down without Danny ever coming by.</summary>
        readonly List<Person> encPeople = new();
        readonly Dictionary<string, DynamicQuads> encQuads = new();

        void MakeEncounters(Transform actors)
        {
            encActors = new GameObject("Encounters").transform;
            encActors.SetParent(actors, false);
        }

        void BeginEncounters() => encounterDue = 60f;

        void EndEncounter()
        {
            if (enc == null) return;
            foreach (var p in enc.Cast.Values) if (p.Down) { stunned.Add(p); encPeople.Remove(p); } else p.Active = false;
            enc = null;
        }

        // ------------------------------------------------------------------ where and when

        void TickEncounter(float dt, bool playing)
        {
            if (enc != null) { Play(dt, playing); return; }
            if (!playing || (encounterDue -= dt) > 0) return;
            encounterDue = 4f;
            if (Player.Danny.Down || Police.Wanted > 0 || Talk.Going || trouble != null || Subway.Riding != null || scene != null) return;
            float hour = Clock.Hour < 7f ? Clock.Hour + 24f : Clock.Hour;
            bool May(Encounters.Scene s) => Rackets.Seen.May(s, Rackets.Night, hour) || hour >= 24f && s.From < 7f && Rackets.Seen.May(s, Rackets.Night, hour - 24f);
            // Scalise's back room is a place one goes to: it is so when he gets there, or it is not
            if (May(Encounters.Of("finger")) && Rooms.Current == null && PlaceAt("scalise") is { } dentist && (dentist - Player.Pos).magnitude < 520f && StageIt("finger")) return;
            if (Rooms.Current != null || !Rackets.Seen.Tonight(Rackets.Night)) return;
            var fit = Encounters.All.Where(s => s.Id != "finger" && May(s)).OrderBy(s => Draw.Hash(s.Id, Rackets.Night)).ToList();
            foreach (var s in fit) if (StageIt(s.Id)) return;
            encounterDue = 9f;
        }

        /// <summary>Out of his sight, and near enough that he may come by.</summary>
        bool Ahead(Vector2 at, bool anywhere) => anywhere ? (at - Player.Pos).magnitude < 2600f : !Map.Grow(View.View, 40f).Contains(at) && (at - Player.Pos).magnitude < 1250f && Vector2.Dot(Player.Velocity, at - Player.Pos) >= 0;

        /// <summary>Puts this one up, if there is a place for it. Anywhere: the developer tools and the checks bring Danny to it.</summary>
        internal bool StageIt(string id, bool anywhere = false)
        {
            EndEncounter();
            var s = Encounters.Of(id);
            if (s == null) return false;
            var e = new Encounter { Scene = s };
            var r = Rackets;
            int seed = Draw.Hash("enc", id, r.Night);
            Person Put(string role, string look, Vector2 at, Vector2 facing, int k = 0)
            {
                string dress = "characters/" + look, fig = Appearances.Of(dress, seed + role.GetHashCode() + k);
                var p = encPeople.Find(x => x.Id == "enc:" + role && !x.Active && !x.Down && !stunned.Contains(x));
                if (p == null) encPeople.Add(p = new Person(encActors, "enc:" + role, dress, fig, seed + k)); else p.Dress(dress, fig, seed + k, false);
                p.Solid = true;
                p.WalkSpeed = 108f;
                p.Place(at, MapMath.Angle(facing - at));
                p.OnPavement = e.Room == null;
                p.Active = true;
                e.Cast[role] = p;
                return p;
            }
            (string place, Vector2 door, Vector2 side)? Door(System.Func<Rooms.Place, bool> fits)
            {
                var list = new List<(string, Vector2, Vector2)>();
                foreach (var p in Rooms.Places)
                {
                    if (p.Plan.level != 0 || p.Plan.doors.Length == 0 || Below.Is(p.Plan.building) || p.Boarded != null || !fits(p)) continue;
                    var d = p.Plan.doors.FirstOrDefault(x => !x.inner);
                    if (d == null) continue;
                    Vector2 at = Room.Outside(p.Plan, d, 14f);
                    if (Ahead(at, anywhere)) list.Add((p.Plan.id, at, d.side));
                }
                return list.Count == 0 ? null : list.OrderBy(x => (x.Item2 - Player.Pos).sqrMagnitude * (1 + Draw.Hash(x.Item1, r.Night) % 100 * .01f)).First();
            }
            Vector2 Along(Vector2 side) => new(-side.y, side.x);
            switch (id)
            {
                case "finger":
                {
                    var plan = Rooms.PlaceOf("scalise")?.Plan;
                    var ox = plan?.people.FirstOrDefault(p => p.id == "ox");
                    if (ox == null) return false;
                    Vector2 look = MapMath.FromAngle(ox.facing), chair = ox.pos + look * 52f;
                    (e.Room, e.At, e.By) = ("scalise", chair, "ox");
                    var victim = r.Debts.To("scalise").Where(d => d.AtDoor && d.Mood != "hiding").OrderByDescending(d => d.Missed).FirstOrDefault();
                    if (victim == null) return false;   // nobody left who owes him: the back room is a back room
                    e.Who = victim.Who;
                    var man = Put("victim", victim.Look != "" ? victim.Look : "worker", chair, ox.pos);
                    man.Seated = true; man.Solid = false; man.Indoors = true;
                    e.Props.Add(("interiors/chair", chair - look * 2f, 0));
                    e.Props.Add(("interiors/ropes", chair, 0));
                    e.Props.Add(("interiors/finger", chair + Along(look) * 24f + look * 10f, .7f));
                    break;
                }
                case "concrete":
                {
                    var lot = lotSites.FirstOrDefault(x => x.View != null && StageOf(x) == Properties.Building && Ahead(x.View.Pit, anywhere));
                    if (lot == null) return false;
                    (e.Lot, e.At, e.Place, e.Body, e.By) = (lot, lot.View.Pit, lot.Plot.Street, true, "");
                    foreach (var p in crew) if (!p.Down) p.Active = false;
                    if (foreman != null) foreman.Active = false;
                    Vector2 beside = e.At + new Vector2(0, 36f), by = Vector2.Lerp(lot.View.Mixer, e.At, .45f) + new Vector2(0, 30f);
                    Vector2 one = lot.View.Stand(beside) ?? beside, two = lot.View.Stand(by, new[] { one }) ?? by;
                    Put("older", "worker", one, e.At).Solid = false;
                    Put("younger", "worker", two, e.At, 3).Solid = false;
                    break;
                }
                case "shopkeeper":
                {
                    var owing = r.Debts.Book.Where(d => d.Open && d.Mood != "hiding" && !d.AtDoor && d.Lender != "").ToList();
                    if (Door(p => owing.Exists(d => d.Place == p.Plan.id)) is not { } at) return false;
                    var debt = owing.Find(d => d.Place == at.place);
                    var l = Debts.Of(debt.Lender);
                    (e.At, e.Who, e.By, e.Place) = (at.door + at.side * 18f, debt.Who, l.Caller, StreetOf(at.door));
                    var known = Rooms.PlaceOf(at.place).Plan.people.FirstOrDefault(p => p.id == debt.Who);
                    Put("keeper", known != null ? known.look.Replace("characters/", "") : "grocer", at.door, at.door + at.side * 40f);
                    Put("caller", LookOfPerson(l.Caller, "gangster"), at.door + at.side * 36f, at.door);
                    break;
                }
                case "dragged":
                {
                    if (Door(p => p.Plan.id.Contains('/') || p.Plan.id is "gym" or "smiling" or "exchange") is not { } at) return false;
                    Vector2 along = Along(at.side);
                    (e.At, e.To, e.Place) = (at.door + along * 130f + at.side * 12f, at.door - at.side * 10f, StreetOf(at.door));
                    if (!city.IsOpenGround(e.At, 14f)) e.At = at.door - along * 130f + at.side * 12f;
                    if (!city.IsOpenGround(e.At, 14f)) return false;
                    Put("victim", "patron_man", e.At, e.To);
                    Put("one", "gangster", e.At + at.side * 15f, e.To);
                    Put("two", "gangster", e.At - at.side * 15f, e.To, 5);
                    break;
                }
                case "car":
                {
                    var c = Parked.Where(c => c.Active && !c.Driven && c.Owner is not ("danny" or "lefty") && c.Type.id is "sedan" or "coupe" or "cabriolet" && c.Active && c != Player.Car && c != lastDriven && c.Damage.Level.Max() == 0 && Ahead(c.Pos, anywhere)).OrderBy(c => (c.Pos - Player.Pos).sqrMagnitude).FirstOrDefault();
                    if (c == null || c.Owner == "danny") return false;
                    Vector2 side = MapMath.FromAngle(c.Model.Heading + Mathf.PI * .5f);
                    if (!city.IsOpenGround(c.Pos + side * 34f, 8f)) side = -side;
                    (e.Car, e.At, e.Place) = (c, c.Pos + side * 34f, StreetOf(c.Pos));
                    blood.RunDown(e.At, side);
                    blood.Shot(c.Pos + side * 22f, side);
                    break;
                }
                case "envelope":
                {
                    if (Door(p => p.Plan.id is "marquis" or "smiling" or "krantz" or "exchange" or "samovar" or "kits" or "toth" or "golden_lantern" or "arcade" or "billiards") is not { } at) return false;
                    Vector2 along = Along(at.side);
                    (e.At, e.Place) = (at.door + along * 44f + at.side * 10f, StreetOf(at.door));
                    if (!city.IsOpenGround(e.At, 14f)) e.At = at.door - along * 44f + at.side * 10f;
                    Put("cop", "police", e.At, e.At - along * 30f);
                    Put("man", "clerk", e.At + (at.door - e.At).normalized * 30f, e.At);
                    e.To = at.door;
                    break;
                }
                case "eviction":
                {
                    if (Door(p => p.Record != null && p.Plan.id.Contains('/') && p.Plan.name.StartsWith("Flats")) is not { } at) return false;
                    Vector2 along = Along(at.side), o = at.door + at.side * 26f + along * 40f;
                    if (!city.IsOpenGround(o + along * 70f, 10f)) along = -along;
                    o = at.door + at.side * 26f + along * 40f;
                    (e.At, e.Place, e.To) = (o + along * 30f, StreetOf(at.door), at.door);
                    e.Props.Add(("interiors/bed", o + along * 104f, 0));
                    e.Props.Add(("interiors/sewing_machine", o + along * 66f - at.side * 6f, .2f));
                    e.Props.Add(("interiors/wash_tubs", o + along * 150f, .1f));
                    for (int k = 0; k < 4; k++) e.Props.Add(("interiors/chair", o + along * (k * 17f - 14f) + at.side * 12f, 0));
                    Put("woman", "patron_woman", o + along * 3f + at.side * 12f, o + along * 3f + at.side * 60f).Seated = true;
                    Put("bailiff", "clerk", at.door + at.side * 22f, o);
                    Put("carrier", "worker", o + along * 80f + at.side * 22f, o, 2);
                    break;
                }
                case "quay":
                {
                    float best = float.MaxValue;
                    foreach (var q in data.quays)
                        for (int i = 0; i + 1 < q.Length; i++)
                        {
                            Vector2 d = q[i + 1] - q[i], n = new Vector2(-d.y, d.x).normalized;
                            int steps = Mathf.Max(1, Mathf.FloorToInt(d.magnitude / 90f));
                            for (int k = 0; k < steps; k++)
                            {
                                Vector2 at = Vector2.Lerp(q[i], q[i + 1], (k + .5f) / steps);
                                Vector2 land = city.IsOpenGround(at + n * 40f, 24f) ? n : city.IsOpenGround(at - n * 40f, 24f) ? -n : Vector2.zero;
                                float far = (at - Player.Pos).magnitude;
                                if (land == Vector2.zero || !Ahead(at, anywhere) || far > best || Rooms.At(at + land * 40f) != null) continue;
                                best = far;
                                (e.At, e.To) = (at + land * 26f, at - land * 24f);
                            }
                        }
                    if (best == float.MaxValue) return false;
                    e.By = "";
                    e.Place = StreetOf(e.At);
                    Vector2 edge = Along((e.To - e.At).normalized);
                    Put("feet", "worker", e.At + edge * 34f, e.At);
                    Put("head", "gangster", e.At - edge * 34f, e.At, 4);
                    e.Props.Add(("props/shroud", e.At, MapMath.Angle(edge)));
                    break;
                }
                default: return false;
            }
            enc = e;
            Debug.Log($"[encounter] {s.Title} at {e.At} ({e.Place})");
            return true;
        }

        /// <summary>How a named person is dressed in the room they keep.</summary>
        string LookOfPerson(string id, string other)
        {
            foreach (var p in Rooms.Places) foreach (var o in p.Plan.people) if (o.id == id) return o.look.Replace("characters/", "");
            return other;
        }

        string StreetOf(Vector2 at)
        {
            string name = "";
            float best = float.MaxValue;
            foreach (var s in data.streets) { float d = MapMath.Distance(s.rect, at); if (d < best) { best = d; name = s.name; } }
            return name == "" ? whole.At(at).name : name;
        }

        // ------------------------------------------------------------------ as it goes on

        bool InSight(Encounter e) => e.Room != null ? Rooms.Current?.Data.id == e.Room && (Player.Pos - e.At).magnitude < 260f && Sees(Player.Pos, e.At + (Player.Pos - e.At).normalized * 20f)
            : Rooms.Current == null && (Player.Pos - e.At).magnitude < 340f && Sees(Player.Pos, e.At + (Player.Pos - e.At).normalized * 24f);

        void Play(float dt, bool playing)
        {
            var e = enc;
            foreach (var p in e.Cast.Values) p.Tick(dt);
            foreach (var kv in e.Going.ToList())
            {
                if (kv.Key.Down) { e.Going.Remove(kv.Key); continue; }
                if (!Toward(kv.Key, kv.Value)) continue;
                e.Going.Remove(kv.Key);
                if (e.Ended || e.Id == "dragged") kv.Key.Active = false;
            }
            if (!playing) return;
            if (fightDial.Going) return;
            if (e.Fight && !Talk.Going) { StartEncounterFight(e); return; }
            if (Talk.Going) return;
            e.T += dt;
            float far = (Player.Pos - e.At).magnitude;
            // never come upon: it was never there
            if (!e.Seen && (e.T > 300f || e.T > 20f && far > (e.Room != null ? 1100f : 2000f))) { EndEncounter(); encounterDue = 45f; return; }
            if (e.Seen && (e.Ended || e.Noticed || far > 420f) && !View.View.Contains(e.At) && Rooms.Current?.Data.id != e.Room || e.Room != null && e.Seen && Rooms.Current == null)
            {
                // he has gone; whatever was going to happen has happened
                if (e.Id == "finger" && !e.Ended) Finished(e, "walked away from it");
                EndEncounter();
                encounterDue = 60f;
                return;
            }
            if (e.Cast.Values.Any(p => p.Down) && !e.Ended) { Witness(e); Scatter(e, "there was shooting"); return; }
            bool sight = InSight(e);
            if (sight) e.Watched += dt;
            if (!e.Seen && e.Watched > .6f) Witness(e);
            if (e.Seen && !e.Noticed && !e.Ended && e.Watched > 2.4f && far < 260f) Notice(e);
            if (e.Seen && !e.Ended && Player.GunOut && far < 220f && e.Id is "concrete" or "shopkeeper" or "dragged" or "quay" && e.Seen && Player.GunOut && !e.Ended) { Scatter(e, "saw them off with a gun"); return; }
            Acting(e, dt, far, sight);
        }

        /// <summary>He has seen it: from now on it has happened.</summary>
        void Witness(Encounter e)
        {
            if (e.Seen) return;
            e.Seen = true;
            var past = Rackets.Seen.Happened(e.Id, Rackets.Night, e.Who, e.Place);
            past.Outcome = "saw it";
            if (e.Id == "finger" && Rackets.Debts.By(e.Who) is { } d) { d.Hurt = Rackets.Night; d.Known = true; d.Last = "lost a finger in Scalise's back room"; }
        }

        void Finished(Encounter e, string how) { if (Rackets.Seen.Get(e.Id) is { } p && p.Outcome == "saw it") p.Outcome = how; }

        /// <summary>They have noticed that they are watched, and they don't care for it.</summary>
        void Notice(Encounter e)
        {
            e.Noticed = true;
            foreach (var p in e.Cast.Values) if (!p.Down && !p.Seated) p.Glance(Player.Pos, 3f);
            switch (e.Id)
            {
                case "finger": if (Ox() is { } ox) { ox.Glance(Player.Pos, 5f); Aloud(ox, "Door's behind you."); } break;
                case "concrete": Aloud(e["older"], "Site's closed, mister."); break;
                case "shopkeeper": Aloud(e["caller"], "Something in the window you like?"); break;
                case "dragged": Aloud(e["one"], "He's had a drop too much."); break;
                case "envelope": Aloud(e["cop"], "Move along, there."); break;
                case "eviction": Aloud(e["bailiff"], "Nothing to see. Unless you want a bed."); break;
                case "quay": Aloud(e["feet"], "Evening. It's carpet."); break;
            }
        }

        Person Ox() => Rooms.Get("scalise")?.People.TryGetValue("ox", out var p) == true && !p.Down ? p : null;

        void Acting(Encounter e, float dt, float far, bool sight)
        {
            if (e.Ended) return;
            if (far < 560f) e.Near += dt;
            e.Sound -= dt;
            switch (e.Id)
            {
                case "finger":
                    if (e.Sound <= 0) { e.Sound = 7f + Random.value * 4f; sounds.PlayAt(Near("encounter/whimper"), e.At, -6f, 1f, 700f, Bus.Voice); e["victim"].Act("flinch", .5f); }
                    break;
                case "concrete":
                    foreach (var p in e.Cast.Values) if (p.Gesture == "") p.Act("work", 5f);
                    if (e.Sound <= 0) { e.Sound = 5.5f; sounds.PlayAt(Near("encounter/pour"), e.At, -7f, 1f, 750f); }
                    break;
                case "shopkeeper":
                    if (e.Near > 4f && !e.Done) { e.Done = true; e["keeper"].Act("slump", 3f); Aloud(e["keeper"], "It's all there. Please, count it."); sounds.PlayAt(Near("encounter/envelope"), e.At, -10f); }
                    if (e.Near > 22f && !e.Noticed || e.Near > 34f) { Leave(e, "keeper", null); Leave(e, "caller", 420f); e.Ended = true; }
                    break;
                case "dragged":
                    if (e.Near > 1f && !e.Done)
                    {
                        e.Done = true;
                        foreach (var p in e.Cast.Values) { p.WalkSpeed = 24f; p.OnPavement = false; p.Solid = false; e.Going[p] = e.To; }
                        e["victim"].Act("slump", 60f);
                    }
                    if (e.Done && e.Sound <= 0) { e.Sound = 3.2f; sounds.PlayAt(Near("encounter/drag"), e["victim"].Pos, -7f, 1f, 600f); }
                    if (e.Done) { e.At = e["victim"].Pos; if (!e["victim"].Active) { e.Ended = true; sounds.PlayAt("places/door_heavy", e.To, -4f); Finished(e, "let them"); } }
                    break;
                case "envelope":
                    if (e.Near > 3f && !e.Done) { e.Done = true; e["man"].Act("lean", 1f); sounds.PlayAt(Near("encounter/envelope"), e.At, -8f); }
                    if (e.Near > 6f && e["man"].Active && !e.Going.ContainsKey(e["man"])) e.Going[e["man"]] = e.To;
                    if (e.Done && (e.To - e["man"].Pos).magnitude < 8f) e["man"].Active = false;
                    if (e.Near > 26f) { Leave(e, "cop", 460f); e.Ended = true; }
                    break;
                case "eviction":
                    if (e["carrier"].Gesture == "") e["carrier"].Act("work", 6f);
                    break;
                case "quay":
                    if (e.Near > 24f && sight || e.Near > 40f) Splash(e);
                    break;
            }
        }

        void Leave(Encounter e, string role, float? by)
        {
            var p = e[role];
            if (p == null || p.Down) return;
            if (by == null) { p.Active = false; return; }
            Vector2 away = (e.At - Player.Pos).x >= 0 ? Vector2.right : Vector2.left;
            p.Seated = false;
            e.Going[p] = p.Pos + away * by.Value;
        }

        /// <summary>Off they go, every one that can.</summary>
        void Scatter(Encounter e, string how)
        {
            Finished(e, how);
            e.Ended = true;
            foreach (var p in e.Cast.Values)
            {
                if (p.Down) continue;
                bool hurt = p == e["victim"];
                p.OnPavement = false;
                p.Solid = true;
                p.WalkSpeed = 95f;
                if (e.Id == "finger") continue;
                e.Going[p] = p.Pos + (p.Pos - Player.Pos).normalized * (hurt ? 200f : 700f);
                p.Running = !hurt;
            }
        }

        void Splash(Encounter e)
        {
            e.Props.Clear();
            sounds.PlayAt("zone/waterfront_splash", e.To, -3f, .8f, 900f);
            Finished(e, "watched it go");
            foreach (string role in new[] { "feet", "head" }) Leave(e, role, 520f);
            e.Ended = true;
        }

        // ------------------------------------------------------------------ stepping up

        void EncounterTargets(Room room, Vector2 me)
        {
            var e = enc;
            if (e == null || e.Ended || e.Fight || e.Room != room?.Data.id) return;
            float far = (e.At - me).magnitude;
            if (far > 150f) return;
            Add(TargetKind.Living, new LivingAct { What = "encounter", Id = e.Id }, e.At, far, e.Id is "concrete" or "eviction" ? 78f : 58f, -.2f, e.Id switch
            {
                "finger" => "Look at the man in the chair", "concrete" => "Look in the form", "car" => "Look in the car", "envelope" => "Speak to the policeman", "eviction" => "Speak to them", "quay" => "Speak to them", _ => "Step in"
            });
        }

        void SpeakUp(string step = null)
        {
            var e = enc;
            if (e == null) return;
            Witness(e);
            (Conversations.EncounterWho, Conversations.EncounterBy, Conversations.EncounterPlace) = (e.Who, e.By, e.Place);
            foreach (var p in e.Cast.Values) { p.Move = Vector2.zero; if (!p.Seated) p.Glance(Player.Pos, 6f); }
            Talk.With("enc:" + e.Id, null, step);
        }

        void EncounterDid(string what)
        {
            objectiveDue = 0;
            var e = enc;
            if (e == null || !what.StartsWith(e.Id + ":")) return;
            string how = what.Substring(e.Id.Length + 1);
            if (how == "fight") { e.Fight = true; return; }
            e.Ended = true;
            switch (how)
            {
                case "pour": e.Body = false; sounds.PlayAt(Near("encounter/pour"), e.At, -5f); Go(300f); break;
                case "dug": e.Body = false; e.Props.Add(("props/shroud", e.At + new Vector2(0, 44f), 0)); Go(500f); break;
                case "splash": Splash(e); break;
                case "kept": Go(500f); break;
                case "carry": e.Props.Clear(); PassHours(40f); hud.BlackCard($"Forty minutes, and a nickel.\n\n{Clock.Text}", 3f); Go(400f); break;
                case "back": e.Props.Clear(); foreach (var p in e.Cast.Values) { p.Seated = false; e.Going[p] = e.To; } break;
                case "freed":
                    if (e["victim"] is { } man)
                    {
                        man.Seated = false;
                        man.WalkSpeed = 70f;
                        e.Props.RemoveAll(p => p.kind == "interiors/ropes");
                        if (e.Room == null) { man.Act("recover", 3f); foreach (string role in new[] { "one", "two" }) Leave(e, role, 500f); }
                        else man.Active = false;   // out ahead of him, very fast and quite straight
                    }
                    break;
                default:
                    if (e.Id is "shopkeeper") { Leave(e, "keeper", null); Leave(e, "caller", 460f); }
                    else if (e.Id == "envelope") { Leave(e, "cop", 460f); if (e["man"] != null) e["man"].Active = false; }
                    else if (e.Id == "dragged") { foreach (var p in e.Cast.Values) { p.Solid = false; p.OnPavement = false; e.Going[p] = e.To; } }
                    break;
            }
            void Go(float by) { foreach (string role in e.Cast.Keys.ToList()) Leave(e, role, by); }
        }

        void StartEncounterFight(Encounter e)
        {
            e.Fight = false;
            var (man, name) = e.Id switch
            {
                "finger" => (Ox(), "Ox Bielski"), "concrete" => (e["younger"], "the younger one"), "shopkeeper" => (e["caller"], Conversations.Names.TryGetValue(e.By, out var n) ? n : "the collector"), "dragged" => (e["one"], "the nearer one"), _ => (e["feet"], "the one at the feet")
            };
            if (man == null) { SpeakUp("won"); return; }
            e.Going.Clear();
            Fight(man, name, won =>
            {
                if (enc != e) return;
                if (won) man.GoDown(14f);
                SpeakUp(won ? "won" : "lost");
            });
        }

        // ------------------------------------------------------------------ pictures

        DynamicQuads QuadsFor(string kind)
        {
            if (encQuads.TryGetValue(kind, out var q)) return q;
            bool on = kind is "interiors/ropes";
            return encQuads[kind] = new DynamicQuads(encActors, kind, Art.World(new Look(kind, Lit.Street)), on ? Z.Order(Z.Actor + 1, 4) : Z.Order(Z.Prop, kind == "props/cement_form_body" ? 4 : 5));
        }

        void DrawEncounter(float dt)
        {
            var e = enc;
            if (e != null)
            {
                bool shown = e.Room == null ? Rooms.Level >= 0 : Rooms.Current?.Data.id == e.Room;
                foreach (var p in e.Cast.Values)
                {
                    if (!p.Active) continue;
                    p.Show(shown);
                    if (shown) p.Draw(city, View, light);
                }
                if (shown)
                {
                    foreach (var (kind, at, rot) in e.Props) QuadsFor(kind).Add(at, Art.Size(kind), rot, Color.white);
                    if (e.Lot != null && e.Body) QuadsFor("props/cement_form_body").Add(e.At, Art.Size("props/cement_form_body"), 0, Color.white);
                }
            }
            foreach (var q in encQuads.Values) q.Flush();
        }

        // ------------------------------------------------------------------ for the tools and the checks

        internal string EncounterNow => enc == null ? "" : enc.Id;
        internal Vector2 EncounterAt => enc?.At ?? default;
        internal bool EncounterSeen => enc is { Seen: true };
    }
}
