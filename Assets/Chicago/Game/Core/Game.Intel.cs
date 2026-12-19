using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: the police working from what they know (Intel). What happens in the street and under it is told to the
    /// precinct the way it could be: a shooting by its witnesses, a car by the people who saw it, a man going down a manhole
    /// by the plainclothesman watching it. Each night the precinct sends its few men where its cases point: a watcher across
    /// from a place, a checkpoint on a street, a roadblock where a wanted car was seen, a raid on premises they have enough
    /// on - and a sting, if they have a dealer's buyer. Some of it is aimed at Danny, much of it at the city's other crooks,
    /// and some of it at the wrong people. A chase goes indoors and underground by Pursuit.
    /// </summary>
    public partial class Game
    {
        class Op
        {
            public Intel.Operation Data;
            public Vector2 At;
            public Person Man;
            public Transform Root;
            public bool Spoken, Done;
            public float Seen = -99f;
            public readonly HashSet<Car> Checked = new();
        }

        Pursuit pursuit;
        Vector2 walkedFrom;
        Transform opsRoot;
        DynamicQuads barriers;
        readonly List<Op> ops = new();

        void MakeIntel(Transform actors)
        {
            pursuit = new Pursuit(Police, Player, Rooms) { Notice = s => hud.Notice(s) };
            Police.Hidden = pursuit.Hidden;
            Police.Steer = pursuit.Steer;
            Police.Shown = pursuit.Shown;
            opsRoot = new GameObject("Operations").transform;
            opsRoot.SetParent(actors, false);
            barriers = new DynamicQuads(opsRoot, "Roadblocks", Art.World(new Look("props/roadblock", Lit.Street)), Z.Order(Z.Prop, 6));
            Incidents.Opened += FromIncident;
        }

        // ------------------------------------------------------------------ what the precinct hears

        /// <summary>Danny went from one place to another (a door, stairs, a manhole, a train): for the chase, and for whoever watches.</summary>
        void Passed(Vector2 from, Vector2 to, Room was, string into)
        {
            if (pursuit == null) return;
            int b = -1, l = 0;
            bool train = into == "train";
            if (train) { b = was?.Data.building ?? -1; l = was?.Data.level ?? 0; }
            else if (into != null && Rooms.PlaceOf(into) is { } p) { b = p.Plan.building; l = p.Plan.level; }
            pursuit.Moved(from, to, (was?.Data.building ?? -1, was?.Data.level ?? 0), b, l, train);
            // a plainclothesman watching the way he went
            string place = PlaceAt(from, was);
            foreach (var op in ops)
            {
                if (op.Man == null || op.Data.Place != place || !Sees(op, from)) continue;
                bool goods = Rackets.Smuggling.Carrying;
                string what = place.StartsWith("hatch/") ? (b >= 0 ? "a man went down the manhole" : "a man came up out of the manhole")
                    : place.StartsWith("station_") ? "a man went down to the trains" : "a man went in";
                Observed(place, goods ? what + ", carrying something" : what, goods ? .8f : .3f, true);
                Rackets.Intel.Described(goods ? .08f : .03f);
                if (goods && (op.Data.Kind == "stakeout" || Police.Wanted > 0)) Alarm(op, from);
            }
        }

        /// <summary>Somebody tells the precinct about a place.</summary>
        void Observed(string place, string what, float weight, bool danny)
        {
            var (name, district) = PlaceInfo(place);
            Rackets.Intel.Observe(place, name, district, what, weight, danny, Rackets.Night);
        }

        void FromIncident(Incident i)
        {
            Vector2 at = new(i.X, i.Y);
            string place = PlaceAt(at, null);
            bool his = i.Attacker == "Danny";
            float w = i.Kind switch { "shooting" => 1.2f, "drive-by" => 1f, "run down" => .6f, _ => .3f };
            Observed(place, $"{i.Kind} ({i.Witnesses} saw it)", w, his);
            if (his && i.Witnesses > 0) Rackets.Intel.Described(.05f * Mathf.Min(4, i.Witnesses));
            if (his && i.Vehicle != null) Rackets.Intel.SeeVehicle(i.Vehicle, i.District, .7f, Rackets.Night);
        }

        /// <summary>The place a point belongs to: a room it is in or by the door of, a manhole, a station; else the street it is on.</summary>
        string PlaceAt(Vector2 p, Room room)
        {
            if (room != null) return Hangout(room.Data.id);
            p = Below.Up(p);
            foreach (var n in Below.Networks) foreach (var h in n.hatches) if ((h.pos - p).sqrMagnitude < 90f * 90f) return h.id;
            string best = null;
            float bestD = 220f * 220f;
            foreach (var pl in Rooms.Places)
            {
                if (!pl.OnStreet || Below.Is(pl.Plan.building)) continue;
                foreach (var d in pl.Plan.doors)
                {
                    if (d.inner) continue;
                    float dd = (Room.Outside(pl.Plan, d, 0) - p).sqrMagnitude;
                    if (dd < bestD) { bestD = dd; best = Hangout(pl.Plan.id); }
                }
            }
            return best ?? "street:" + city.PlaceName(p);
        }

        /// <summary>A room's place as the precinct files it: the building it belongs to.</summary>
        static string Hangout(string room) => room switch
        {
            "back_room" or "copper_owl_cellar" => "copper_owl",
            _ when room.StartsWith("ledger") => "ledger",
            _ when room.StartsWith("bohemia") => "bohemia",
            _ when room.StartsWith("station_") => room,
            _ when room.StartsWith("subway_marlowe") => "station_marlowe",
            _ when room.StartsWith("subway_halloran") => "station_halloran",
            _ when room.StartsWith("subway_market") => "station_market",
            _ => room
        };

        (string name, string district) PlaceInfo(string place)
        {
            if (place.StartsWith("street:")) return (place.Substring(7), whole.At(Where).name);
            if (place.StartsWith("zone/") && Rackets.Orgs.Area(place[5..]) is { } zone) return (Organizations.Capital(zone.Name), whole.At(zone.Middle()).name);   // U009
            if (place.StartsWith("hatch/"))
                foreach (var n in Below.Networks) foreach (var h in n.hatches) if (h.id == place) return ($"the manhole on {city.PlaceName(h.pos)}", whole.At(h.pos).name);
            if (Rooms.PlaceOf(place) is { } p) return (p.Plan.name, whole.At(Below.Up(p.Plan.room.center)).name);
            return (place, whole.At(Where).name);
        }

        // ------------------------------------------------------------------ tonight's operations

        void BeginIntel()
        {
            foreach (var op in ops) Remove(op);
            ops.Clear();
            pursuit?.Reset();
            foreach (var p in Rooms.Places) p.Shut = false;
            Rackets.Intel.Plan(Rackets.Night, Police.Wanted > 0);
            foreach (var o in Rackets.Intel.Tonight) Set(o);
            if (Rackets.Smuggling.Carrying) Player.Danny.Carry(Rackets.Smuggling.Job?.Crate == true);
            else Player.Danny.Carry(false);
        }

        void Set(Intel.Operation o)
        {
            var op = new Op { Data = o, Root = new GameObject("Op " + o.Kind).transform };
            op.Root.SetParent(opsRoot, false);
            Vector2? at = o.Kind is "checkpoint" or "roadblock" ? Road(o) : Across(o.Place);
            if (at == null) { op.Done = true; ops.Add(op); return; }
            op.At = at.Value;
            if (o.Kind != "raid")
            {
                bool uniform = o.Kind is "checkpoint" or "roadblock";
                string look = uniform ? "characters/police" : (Draw.Hash(o.Place ?? "", o.Night) & 1) == 0 ? "characters/clerk" : "characters/patron_man";
                op.Man = new Person(op.Root, "watcher" + ops.Count, look, Appearances.Pick(look, "watcher" + o.Place, o.Night), o.Night * 13 + ops.Count) { Solid = false };
                op.Man.Place(op.At, MapMath.Angle(Below.Up(StreetDoorOf(o.Place) ?? op.At) - op.At));
            }
            ops.Add(op);
        }

        /// <summary>Across the street from a place's door, on the pavement: where a man can watch it.</summary>
        Vector2? Across(string place)
        {
            if (place == null) return null;
            if (place.StartsWith("hatch/"))
                foreach (var n in Below.Networks) foreach (var h in n.hatches) if (h.id == place) return h.pos + new Vector2(70f, 46f);
            var pl = Rooms.PlaceOf(place == "ledger" ? "ledger_front" : place) ?? Rooms.PlaceOf(place);
            if (pl == null) return null;
            foreach (var d in pl.Plan.doors) if (!d.inner) return Room.Outside(pl.Plan, d, 64f) + MapMath.Orthogonal(d.side) * 40f;
            return null;
        }

        Vector2? StreetDoorOf(string place)
        {
            var pl = place == null ? null : Rooms.PlaceOf(place);
            if (pl != null) foreach (var d in pl.Plan.doors) if (!d.inner) return Room.Outside(pl.Plan, d, 0);
            if (place != null && place.StartsWith("zone/")) return Corners.TryGetValue(place[5..], out var corner) ? corner : null;   // U009
            return null;
        }

        /// <summary>A crossing on the main streets of the district (any, for a routine check), chosen by the night.</summary>
        Vector2? Road(Intel.Operation o)
        {
            var roads = Crews.Roads;
            if (roads == null || roads.Nodes.Length == 0) return null;
            Vector2 near = o.Place != null && StreetDoorOf(o.Place) is { } d ? d : default;
            int pick = Mathf.Abs(Draw.Hash(o.Kind + o.District, o.Night));
            if (near == default)
            {
                // a crossing in the district named, or anywhere
                var inside = new List<Vector2>();
                foreach (var n in roads.Nodes) if (o.District == "" || whole.At(n).name == o.District) inside.Add(n);
                if (inside.Count == 0) return null;
                return inside[pick % inside.Count];
            }
            int k = roads.Nearest(near);
            return k >= 0 ? roads.Nodes[k] : null;
        }

        void Remove(Op op)
        {
            if (op.Man != null) op.Man.Destroy();
            if (op.Root != null) Object.Destroy(op.Root.gameObject);
            op.Man = null;
        }

        bool Sees(Op op, Vector2 p)
        {
            if (op.Man == null || Below.Deep(p)) return false;
            return (op.At - p).sqrMagnitude < 330f * 330f && Police.Sight(op.At, p);
        }

        /// <summary>A watcher whistles up the beat: Danny, there, now.</summary>
        void Alarm(Op op, Vector2 at)
        {
            if (Time.time - op.Seen < 30f) return;
            op.Seen = Time.time;
            sounds.PlayAt("police/whistle", op.At, -4f, 1.05f, 2400f);
            hud.Notice("A police whistle behind you - the man across the street wasn't reading his paper.");
            Police.Report(at, whole.At(at).id, 0f, "seen by a plainclothesman", .5f);
            foreach (var o in Police.Officers) if (!o.Down && (o.Body.Pos - at).magnitude < 1600f) o.Brain.Recognise(at);
        }

        void TickIntel(float dt, bool playing)
        {
            if (!playing) return;
            Vector2 me = Player.Pos;
            foreach (var op in ops)
            {
                if (op.Done) continue;
                switch (op.Data.Kind)
                {
                    case "watch":
                    case "stakeout":
                        Watch(op, me);
                        break;
                    case "checkpoint":
                    case "roadblock":
                        Check(op);
                        break;
                    case "raid":
                        if (Clock.Hour is >= 22f or < 5f) Raid(op);
                        break;
                }
            }
        }

        void Watch(Op op, Vector2 me)
        {
            if (!op.Spoken && (op.At - me).sqrMagnitude < 140f * 140f && Rooms.Current == null && !Deep)
            {
                op.Spoken = op.Data.Known = true;
                hud.Notice(op.Data.Place.StartsWith("hatch/") ? "A man in a cheap suit is standing over the manhole, smoking, the way nobody stands over a manhole."
                    : "A man in a brown suit across the street, not reading his newspaper.");
            }
            if (!Sees(op, me) || Time.time - op.Seen < 20f) return;
            bool goods = Rackets.Smuggling.Carrying && Rackets.Smuggling.Job?.Crate == true;
            if (Player.GunOut || goods)
            {
                op.Seen = Time.time;
                Observed(op.Data.Place, Player.GunOut ? "a man showing a gun" : "a man carrying a crate at night", .6f, true);
                Rackets.Intel.Described(.05f);
                if (op.Data.Kind == "stakeout" || Police.Wanted > 0) Alarm(op, me);
            }
        }

        /// <summary>A checkpoint: cars slow for it, and some are looked into. A car that runs it is reported.</summary>
        void Check(Op op)
        {
            var car = Player.Car;
            if (!op.Spoken && (op.At - Player.Pos).sqrMagnitude < 260f * 260f && !Deep)
            {
                op.Spoken = op.Data.Known = true;
                hud.Notice(op.Data.Kind == "roadblock" ? "A police roadblock ahead: sawhorses across the street and a patrolman with a lantern." : "A patrolman in the road ahead, waving cars down.");
            }
            if (car == null || op.Checked.Contains(car) || (car.Pos - op.At).sqrMagnitude > 90f * 90f) return;
            op.Checked.Add(car);
            string desc = Incidents.CarName(car);
            bool flagged = Rackets.Intel.Flagged(desc);
            if (car.Speed > 150f)
            {
                hud.Notice("You go through the checkpoint without stopping. A whistle, and a man running for a call box.");
                Rackets.Intel.SeeVehicle(desc, whole.At(op.At).name, 1f, Rackets.Night);
                Police.Report(op.At, whole.At(op.At).id, 0f, "ran a checkpoint", .5f);
                return;
            }
            bool stopped = flagged || op.Data.Kind == "roadblock" || (Draw.Hash(desc, Rackets.Night) & 1) == 0;
            if (!stopped) { hud.Notice("The patrolman looks at your car and waves you on."); return; }
            bool goods = Rackets.Smuggling.Carrying || Rackets.Bottles > 0;
            if (!goods)
            {
                hud.Notice(flagged ? "\"Licence.\" He walks all the way round the car, writes something down, and lets you go." : "\"Evening. Where you headed?\" He shines his lantern in the back. \"Go on.\"");
                if (flagged) Rackets.Intel.Described(.05f);
                return;
            }
            hud.Notice("He shines the lantern in the back and stops smiling. \"Step out of the car.\"");
            Rackets.Intel.SeeVehicle(desc, whole.At(op.At).name, 1.5f, Rackets.Night);
            if (Rackets.Smuggling.Job is { } job) Rackets.Intel.Evidence(job.Place, job.PlaceName, job.District, $"{job.Goods} found in a car at a checkpoint", 1f, Rackets.Night);
            foreach (var o in Police.Officers) if (!o.Down && (o.Body.Pos - op.At).magnitude < 1800f) o.Brain.WitnessTheft(op.At);
            Police.Report(op.At, whole.At(op.At).id, 0f, "contraband at a checkpoint", 1f);
        }

        /// <summary>A raid goes in: the place is shut for the night; if Danny is in it, the police come in after everybody.</summary>
        void Raid(Op op)
        {
            op.Done = true;
            var pl = Rooms.PlaceOf(op.Data.Place);
            if (pl != null) pl.Shut = true;
            var c = Rackets.Intel.Cases.Find(x => x.Id == op.Data.Case);
            // what they find depends on who really uses the place, not on who they think does
            bool found = c != null && !c.Wrong && (Draw.Hash(op.Data.Place, Rackets.Night) & 3) != 0;
            if (Rackets.Orgs.Fronts.Find(f => f.Place == op.Data.Place) is { } front) found = Rackets.Orgs.Raided(Rackets, front, Rackets.Night);   // U009
            string what = op.Data.Place switch { Harbor.Solberg => "a cellar of Canadian rye marked HERRING", Harbor.Keeler => "stolen furs among the butter", "yards/14" => "cases under the coal", "copper_owl" => "cases of rye in the cellar", "golden_lantern" => "a back room full of slot machines", "bohemia" => "a cellar of French brandy", "pawnshop" => "unlicensed pistols", "market/26" or "freight_shed" => "the parts of stolen cars", _ => "bootleg liquor" };
            Rackets.Intel.Raided(op.Data, found, what);
            op.Data.Known = true;
            Rackets.Rumours.Start("raid", op.Data.Place, Rackets.Night, found ? $"The police raided {op.Data.Name} last night and carried out {what}." : $"The police raided {op.Data.Name} last night and found nothing but customers.");
            if (op.Data.Place == "copper_owl") Rackets.Memory.Remember("rourke", "raided", Rackets.Night);
            var room = Rooms.Current;
            if (room == null || Hangout(room.Data.id) != op.Data.Place) return;
            hud.Notice("\"Police! Nobody move!\" Uniforms in the door, and somebody's tray hits the floor.");
            sounds.PlayAt("police/whistle", Player.Pos, -2f, 1f, 2000f);
            Vector2 door = StreetDoorOf(op.Data.Place) ?? Player.Pos;
            int n = 0;
            foreach (var o in Police.Officers)
            {
                if (o.Down || n >= 2) continue;
                Vector2 inside = room.Contains(door) ? door : Within(room);
                pursuit.Inside(o, door, inside + new Vector2(n * 18f, 0), room.Data.building, room.Data.level);
                if (Rackets.Smuggling.Carrying || Rackets.Bottles > 0 || Police.Wanted > 0) o.Brain.Recognise(Player.Pos);
                else o.Brain.Reported(Player.Pos);
                n++;
            }
        }

        // ------------------------------------------------------------------ the runs, as they touch the game

        void BelowEffects(string who, Page page)
        {
            if (page.Effects.ContainsKey("token")) { Subway.Token = true; sounds.Play("places/cup", -14f, 1.4f); }
            if (!page.Effects.TryGetValue("smuggle", out var what)) return;
            var s = Rackets.Smuggling;
            var job = s.Job;
            switch (what)
            {
                case "taken":
                    if (job != null) hud.Notice($"Pick-up: {job.PickupName}.");
                    break;
                case "carrying":
                case "collect":
                    if (job == null) break;
                    Player.Danny.Carry(job.Crate);
                    hud.Notice($"Deliver {s.Current.Qty} {job.Goods} to {job.RecipientName}.");
                    break;
                case "deliver":
                    Player.Danny.Carry(false);
                    sounds.Play("places/cup", -10f, .8f);
                    Rackets.Rumours.Start("smuggling", who, Rackets.Night, "Somebody's been moving goods under the streets. The sewer men find footprints where nobody walks.");
                    break;
                case "sting":
                    Player.Danny.Carry(false);
                    Rackets.Intel.Evidence("pawnshop", "Feld's pawnshop", "Market Street", "a courier with Feld's heroin, taken on the Marlowe Avenue platform", 1.5f, Rackets.Night);
                    Rackets.Intel.Described(.3f);
                    s.Lose("taken in a sting", Rackets);
                    Rackets.Underworld.AddHeat(1f);
                    Sting();
                    break;
            }
        }

        /// <summary>The man in the grey coat was a policeman: two more come down the stairs.</summary>
        void Sting()
        {
            var room = Rooms.Current;
            if (room == null) return;
            var hall = Rooms.PlaceOf("station_marlowe");
            Vector2 entry = hall != null && StreetDoorOf("station_marlowe") is { } d ? d : Below.Up(Player.Pos);
            Vector2 at = room.Data.flights.Length > 0 ? room.Data.flights[0].Foot - room.Data.flights[0].rise * 18f : Player.Pos;
            int n = 0;
            foreach (var o in Police.Officers)
            {
                if (o.Down || n >= 2) continue;
                pursuit.Inside(o, entry, at + new Vector2(0, n * 20f), room.Data.building, room.Data.level);
                o.Brain.WitnessViolence(Player.Pos);
                n++;
            }
            sounds.PlayAt("police/whistle", at, -2f, 1f, 2400f);
        }

        /// <summary>Taken in: what he carries for others goes to the property room, and on the case against them.</summary>
        void Seized(List<string> words)
        {
            var s = Rackets.Smuggling;
            if (!s.Carrying || s.Job is not { } job) return;
            words.Add($"They took the {job.Goods}. {job.GiverName} will hear of it.");
            Rackets.Intel.Evidence(job.Place, job.PlaceName, job.District, $"{job.Goods} found on a man taken in", 1.2f, Rackets.Night);
            Rackets.Intel.Described(.25f);
            s.Lose("seized by the police", Rackets);
            Player.Danny.Carry(false);
        }

        void DrawIntel()
        {
            Rect view = Map.Grow(View.View, 80f);
            foreach (var op in ops)
            {
                if (op.Man != null)
                {
                    bool seen = view.Contains(op.At) && !Deep;
                    op.Man.Show(seen);
                    if (seen) op.Man.Draw(city, View, light);
                }
                if (op.Data.Kind == "roadblock" && !op.Done && view.Contains(op.At) && !Deep)
                    foreach (float side in new[] { -1f, 1f }) barriers.Add(op.At + new Vector2(side * 70f, 0), new Vector2(70f, 16f), 0, Color.white);
            }
            barriers.Flush();
        }

        /// <summary>For the smoke checks: what a copper knows of Danny's trail.</summary>
        public string Following(Officer o) => pursuit?.Report(o) ?? "";

        /// <summary>For the smoke checks: tonight's operations standing in the street.</summary>
        public int Operations => ops.Count(o => !o.Done);

        /// <summary>For the smoke checks: the police back on their rounds, nobody following anybody, tonight's operations set again.</summary>
        public void Calm()
        {
            Police.Reset(Rackets.Night);
            BeginIntel();
        }

        /// <summary>For the journal: what Danny has seen or heard of the police's work tonight.</summary>
        public IEnumerable<Intel.Operation> KnownOperations()
        {
            foreach (var o in Rackets.Intel.Tonight) if (o.Known) yield return o;
        }
    }
}
