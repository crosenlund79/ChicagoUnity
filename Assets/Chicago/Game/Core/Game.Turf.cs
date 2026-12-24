using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Chicago.Simulation;

namespace Chicago
{
    /// <summary>
    /// U009: whose streets they are, as one meets it: the men who stand on a corner for somebody, the quarrel that comes to
    /// blows where Danny can see it, the people who work for him walking beside him or minding his door, and what the talk
    /// with any of them sets going. The organizations themselves move by the night (Organizations), seen or not.
    /// </summary>
    public partial class Game
    {
        /// <summary>The corner of each quarter where somebody's men stand of an evening.</summary>
        static readonly Dictionary<string, Vector2> Corners = new()
        {
            ["northdock"] = new(4156, 4640), ["southdock"] = new(4156, 6140), ["foundry"] = new(1720, 5092), ["solberg"] = new(2706, 5608), ["branch"] = new(2500, 3756), ["local"] = new(3638, 3100), ["riverfront"] = new(4156, 1230),
            ["regulars"] = new(-5200, 1080), ["garrity"] = new(-2908, 2500), ["market"] = new(-4500, 4800), ["lantern"] = new(-2620, 4184), ["canal"] = new(-3520, 5928), ["owl"] = new(2960, 466), ["marlowe"] = new(1400, 466), ["pruitt"] = new(1200, 2250)
        };

        Organizations Turf => Rackets.Orgs;
        float turfDue, turfStay;
        string turfIn = "", leanWay = "";
        int clashNight = -1;
        Hand facing;

        void BeginTurf() { turfDue = 0; turfStay = 0; turfIn = ""; clashNight = -1; leanWay = ""; facing = null; arrivedAt = Time.time; }

        static string LookOf(string org, int i) => org switch { "wrobel" => "characters/rival", "hegarty" => "characters/worker", "solberg" => "characters/patron_man", _ => i % 2 == 0 ? "characters/gangster" : "characters/rival" };

        void TickTurf(float dt, bool playing)
        {
            bool outside = Rooms.Current == null && Rooms.Level >= 0;
            Follow(dt, playing);
            for (int i = hands.Count - 1; i >= 0; i--)
            {
                var h = hands[i];
                if (h.Kind != "post") continue;
                if (!playing || (h.Body.Pos - Player.Pos).magnitude > 1600 || h.Leaving && !View.View.Contains(h.Body.Pos)) { Gone(h); hands.RemoveAt(i); continue; }
                var p = h.Body;
                p.Tick(dt);
                if (p.Down) continue;
                if (h.Leaving) { var away = new Vector2(p.Pos.x > 4000 ? 4100 : p.Pos.x - 900, p.Pos.x > 4000 ? p.Pos.y - 900 : p.Pos.y); p.Move = (away - p.Pos).normalized; p.AimPoint = away; p.Running = h.Wait > 0; continue; }
                p.Move = Vector2.zero;
                if (Talk.Going && Talk.Who is "u_lean" or "u_post" && facing == h) p.Glance(Player.Pos, 1);
                else if ((h.Wait -= dt) <= 0) { h.Wait = 9 + crimeRng.Next(9); p.Act(crimeRng.Next(2) == 0 ? "smoke" : "talk", 4); }
            }
            if (leanWay != "" && !Talk.Going && playing)
            {
                string way = leanWay; leanWay = "";
                var men = hands.Where(h => h.Kind == "post" && h.Berth == (facing?.Berth ?? "northdock") && !h.Body.Down).ToList();
                if (way == "leave") { foreach (var h in men) h.Leaving = true; postGone.Add((men.Count > 0 ? men[0].Berth : facing?.Berth) + Rackets.Night); }   // and they stay away tonight
                else if (men.Count > 0)
                {
                    var man = facing != null && men.Contains(facing) ? facing : men[0];
                    string zone = man.Berth, org = man.Name.Split('/')[2];
                    Fight(man.Body, Conversations.PostName(org), won => Stood(zone, org, won, men));
                }
            }
            if (!playing || !outside) return;
            if (turfStay >= 0 && Turf.At(Player.Pos) is { } z)
            {
                if (z.Id != turfIn) { turfIn = z.Id; turfStay = 0; }
                else if ((turfStay += dt) > 25) { turfStay = 0; if (z.Known < 1 || z.Believed != z.Holder && hands.Any(h => h.Kind == "post" && h.Berth == z.Id)) { Turf.Learn(z, z.Holder == "" ? 2 : 1, Rackets.Night); } }
            }
            if ((turfDue -= dt) > 0) return;
            turfDue = .7f;
            float hour = Clock.Hour;
            bool evening = hour is >= 17 or < 2;
            foreach (var (id, at) in Corners)
            {
                var zone = Turf.Area(id);
                if (zone == null || (at - Player.Pos).magnitude > 1300) continue;
                string org = zone.Rival != "" && zone.Rival != Organizations.Danny && zone.Push >= .3f ? zone.Rival : zone.Holder;
                if (id == "northdock" && Rackets.Mercer.Job("lean") is { Step: 1, Done: false }) org = "wrobel";
                bool on = evening && org != "" && org != Organizations.Danny && (Turf.Get(org)?.Men ?? 0) > 2 && (org == zone.Rival || org == "wrobel" && id == "northdock" || Draw.Hash(id, Rackets.Night) % 5 < 3);
                var here = hands.Where(h => h.Kind == "post" && h.Berth == id && h.Name.StartsWith("post/")).ToList();
                if (!on || here.Any(h => h.Name.Split('/')[2] != org)) { foreach (var h in here) h.Leaving = true; continue; }
                if (here.Count > 0 || Hidden(at) || postGone.Contains(id + Rackets.Night)) continue;
                for (int i = 0; i < 2; i++) { var h = Put("post", $"post/{id}/{org}/{i}", LookOf(org, i), 1200 + Draw.Hash(id, i) % 500, at + new Vector2(0, i * 34), i == 0 ? 1.2f : -1.2f); h.Berth = id; h.Wait = 3 + i * 4; }
            }
            // whoever minds a door of Danny's stands at it
            foreach (var f in Turf.Mine())
            {
                var at = new Vector2(f.X + 34, f.Y - 16);
                string who = f.Guard != "" ? f.Guard : f.Manager;
                var h = hands.Find(h => h.Kind == "post" && h.Name == who);
                if (who == "" || (at - Player.Pos).magnitude > 1200 || h != null || Hidden(at) || f.Place == Harbor.Office) continue;
                Put("post", who, "characters/" + Rackets.Mercer.Of(who).Looks, 1900 + who.Length, at, 1.5f).Berth = f.Zone;
            }
            foreach (var h in hands) if (h.Kind == "post" && h.Name.StartsWith("u_") && !Turf.Mine().Any(f => f.Guard == h.Name || f.Manager == h.Name)) h.Leaving = true;
            // a quarrel that has come to it: on its corner, once, if he is there
            if (Turf.Fight is { Outcome: "", Stage: "clash" } q && clashNight != Rackets.Night && evening && Corners.TryGetValue(q.Zone, out var spot) && (spot - Player.Pos).magnitude < 800 && !Hidden(spot)) Clash(q, spot);
            foreach (var h in hands) if (h.Kind == "post" && h.Name.StartsWith("clash/") && !h.Leaving && Time.time > clashOver) { h.Leaving = true; h.Wait = 30; }
        }

        readonly HashSet<string> postGone = new();
        float clashOver;

        void Clash(Organizations.Quarrel q, Vector2 at)
        {
            clashNight = Rackets.Night;
            clashOver = Time.time + 16;
            q.Known = true;
            for (int i = 0; i < 4; i++)
            {
                var h = Put("post", "clash/" + i, LookOf(i < 2 ? q.A : q.B, i), 1400 + i * 7, at + new Vector2(i < 2 ? -26 : 10, 24 * (i % 2)), i < 2 ? 0 : Mathf.PI);
                h.Berth = q.Zone; h.Wait = 100;
                h.Body.Act("punch", 14);
            }
            for (int i = 0; i < 9; i++) { int k = i; sounds.Later(i * 1.3f + R(0, .7f), () => { if (Time.time < clashOver) sounds.PlayAt(k % 3 == 1 ? "fight/block" : "fight/punch_landed", at, -2f, 1f, 1100f); }); if (i % 2 == 0) sounds.Later(i * 1.3f + .8f, () => { if (Time.time < clashOver && hands.Count > 0) sounds.PlayAt("fight/pain", at, -6f, 1f, 1000f); }); }
            hud.Say(hands[^1].Body, $"Tell {Turf.NameOf(q.A)} where he can put it!");
            Onlookers(at, "fight");
            Police.Report(at, whole.At(at).id, 16, "a street fight");
            Rackets.Intel.Observe("zone/" + q.Zone, Organizations.Capital(Turf.Area(q.Zone).Name), whole.At(at).name, $"a fight between {Turf.NameOf(q.A)}'s men and {Turf.NameOf(q.B)}'s", .5f, false, Rackets.Night);
        }

        /// <summary>How it went with men on a corner: a street remembers who was left standing on it.</summary>
        void Stood(string zone, string org, bool won, List<Hand> men)
        {
            var z = Turf.Area(zone); var m = Rackets.Mercer; var lean = m.Job("lean");
            bool job = zone == "northdock" && org == "wrobel" && lean is { Step: 1, Done: false };
            if (!won)
            {
                if (job) { lean.Outcome = "lost"; lean.Night = Rackets.Night; Turf.Press(z, "wrobel", .15f, Rackets.Night, "Wrobel's men put Mercer on his back there"); }
                Rackets.Name.Respect = Mathf.Max(-5, Rackets.Name.Respect - .4f);
                hud.Notice("They leave you on the stones. The street saw it.");
                return;
            }
            foreach (var h in men) { if (h == facing) h.Body.Knocked = 5f; h.Leaving = true; h.Wait = 20; }
            postGone.Add(zone + Rackets.Night);
            Turf.Warm(Organizations.Danny, org, -.22f);
            if (Turf.Get(org) is { } o && o.Men > 2) { o.Men--; o.Hurt++; }
            if (job) { lean.Outcome = "fought"; lean.Night = Rackets.Night; z.Push = Mathf.Max(0, z.Push - .35f); m.Gain(4); }
            else m.Gain(2);
            Rackets.Name.Respect = Mathf.Min(10, Rackets.Name.Respect + .4f); Rackets.Name.Fear = Mathf.Min(10, Rackets.Name.Fear + .25f);
            bool turned = Turf.Press(z, m.Standing is "man" or "lieutenant" && z.Holder == "rourke" ? "rourke" : Organizations.Danny, .3f, Rackets.Night, $"Mercer put {Turf.NameOf(org)}'s men off the corner");
            Turf.Learn(z, 2, Rackets.Night);
            hud.Notice(turned ? $"{Organizations.Capital(z.Name)} will answer to you now." : "They pick each other up and go. People have come to their windows.");
            Rackets.Intel.Observe("zone/" + zone, Organizations.Capital(z.Name), whole.At(Player.Pos).name, "a fight on the corner; a man like Mercer in it", .3f, Police.Officers.Any(f => Police.Sees(f, Player.Pos)), Rackets.Night);
        }

        bool PostAct(CrimeAct a)
        {
            facing = hands.Find(h => h.Name == a.What);
            if (facing == null) return false;
            var part = facing.Name.Split('/');
            Conversations.PostZone = part[1]; Conversations.PostOrg = part[2];
            Talk.With(part[1] == "northdock" && part[2] == "wrobel" && Rackets.Mercer.Job("lean") is { Step: 1, Done: false } ? "u_lean" : "u_post", null);
            return true;
        }

        void TurfTargets(Vector2 me)
        {
            foreach (var h in hands)
                if (h.Kind is "post" && h.Name.StartsWith("post/") && !h.Leaving && !h.Body.Down)
                    Add(TargetKind.Crime, new CrimeAct { Kind = "u9_post", What = h.Name }, h.Body.Pos, (h.Body.Pos - me).magnitude, 46, 0, "Talk to the men on the corner");
        }

        // ------------------------------------------------------------------ somebody at his side

        Hand Beside => hands.Find(h => h.Kind == "helper");

        void Follow(float dt, bool playing)
        {
            var duty = Rackets.Mercer.Duties.Find(d => d.Kind == "help" && d.Outcome == "");
            var h = Beside;
            if (Player.Car != null) Player.Car.Companion = null;
            if (duty == null || !playing) { if (h != null && (duty == null || Mode == Modes.Title)) { Gone(h); hands.Remove(h); } return; }
            var a = Rackets.Mercer.Of(duty.Who);
            bool riding = Player.Car != null || Subway.Riding != null;   // on a train he is further down the car
            string room = Rooms.Current?.Data.id ?? "";
            if (h == null)
            {
                if (riding || a == null) return;
                h = Put("helper", duty.Who, "characters/" + a.Looks, 1800 + duty.Who.Length, Player.Pos - MapMath.FromAngle(Player.Danny.Facing) * 24, Player.Danny.Facing);
                h.Berth = room;
            }
            var p = h.Body;
            if (p.Down) { if (duty.Outcome == "") { duty.Outcome = "hurt"; a.State = "hurt"; a.Back = Rackets.Night + 2; hud.Notice($"{a.Name} is down. Somebody will get them to a doctor."); h.Kind = "post"; h.Name = "down/" + a.Id; } return; }
            // he gets in and out with Danny, and through doors behind him
            if (riding) { p.Active = false; h.Berth = "car"; if (Player.Car != null) Player.Car.Companion = p; return; }
            p.Active = true;
            if (h.Berth != room) { h.Berth = room; p.Place(Player.Pos - MapMath.FromAngle(Player.Danny.Facing) * 20, Player.Danny.Facing); }
            p.Tick(dt);
            Vector2 d = Player.Pos - p.Pos;
            float far = d.magnitude;
            p.Running = far > 130;
            p.Move = far > 52 ? d.normalized : Vector2.zero;
            p.AimPoint = Player.Pos;
            h.Stuck = far > 90 && p.Speed < 8 ? h.Stuck + dt : 0;
            if (far > 700 || h.Stuck > 3 && !View.View.Contains(p.Pos) || h.Stuck > 8) { p.Place(Player.Pos - MapMath.FromAngle(Player.Danny.Facing) * 22, Player.Danny.Facing); h.Stuck = 0; }
            // a second pair of eyes
            if ((h.Wait -= dt) <= 0)
            {
                h.Wait = 3;
                if (trespass > 2 && Watcher(400) != null) { hud.Say(p, "He's looking this way."); h.Wait = 12; }
                else if (Police.Officers.FirstOrDefault(o => !o.Down && o.Body.Active && (o.Body.Pos - Player.Pos).magnitude < 420) != null && Docks.Carried() != null) { hud.Say(p, "Copper. Put it down."); h.Wait = 15; }
            }
        }

        // ------------------------------------------------------------------ what a talk sets going

        void HarborEffects(string who, Page page)
        {
            foreach (var e in page.Effects)
                switch (e.Key)
                {
                    case "lean": leanWay = e.Value; break;
                    case "saved": Save(0); break;
                    case "hour": Docks.Advance(NowAbs); break;
                    case "ice": Iced(); break;
                    case "stray": Strayed(); break;
                }
        }

        const int IceLot = -9;

        /// <summary>Two cases for Keeler, by the tunnel door of Solberg's cellar.</summary>
        void Iced()
        {
            if (Docks.Crates.Any(c => c.Lot == IceLot)) return;
            for (int i = 0; i < 2; i++)
                Docks.Crates.Add(new Harbor.Crate { Id = Docks.NextCrate++, Lot = IceLot, Name = "a case for Keeler", Kind = "goods", Owner = "solberg", Value = 1500, State = "ground", Room = "solberg_cellar", X = 2228 + 150 + i * 34, Y = 5627 + 500, Hot = false, Night = Rackets.Night });
        }

        static readonly Vector2 StrayAt = new(320, 4660);

        /// <summary>Union Transit's lost radio sets, behind the empty warehouse at the Dorsey end, and two men with them.</summary>
        void Strayed()
        {
            var job = Rackets.Mercer.Job("stray");
            if (job.Step < 1 || job.Count > 0 || Docks.Crates.Any(c => c.Car == "stray" || c.Name == job.Way && c.Night == job.Night)) return;
            var l = Docks.Lots.Where(l => l.Name == job.Way).OrderByDescending(l => l.Taken).FirstOrDefault() ?? Docks.Past.FirstOrDefault(l => l.Name == job.Way);
            for (int i = 0; i < 3; i++)
                Docks.Crates.Add(new Harbor.Crate { Id = Docks.NextCrate++, Lot = l?.Id ?? 0, Name = job.Way, Kind = "goods", Owner = l?.Owner ?? "Brandt's department store", Value = 700, State = "ground", X = StrayAt.x + i * 30, Y = StrayAt.y, Night = job.Night });
        }

        // ------------------------------------------------------------------ the harbor's cases

        void HarborSheets(List<CaseEntry> into)
        {
            if (!HarborMap.On || !Rackets.Mercer.Started) return;
            var m = Rackets.Mercer;
            CaseEntry Sheet(string id, string title, string giver)
            {
                if (!m.Jobs.TryGetValue(id, out var w) || w.Step == 0 && !w.Done) return null;
                if (w.Done && Rackets.Night - w.Night > 8) return null;
                var c = new CaseEntry { Id = "harbor_" + id, Title = title, Giver = giver, Kind = CaseEntry.Kinds.Errand, State = w.Outcome == "lost" ? CaseEntry.States.Failed : w.Done ? CaseEntry.States.Done : CaseEntry.States.Active };
                into.Add(c);
                return c;
            }
            void To(CaseEntry c, string words, string who, string place = null) { c.Objective = words; CaseMark(c, (place != null ? DoorOf(place) : null) ?? WhereIs(who), words); }
            if (Sheet("furs", "Something off a ship", "Moe Tillery") is { } furs)
            {
                var w = m.Job("furs"); var prize = Docks.Prize();
                furs.Things.Add("Three crates of the good stuff"); furs.Persons.Add("Moe Tillery, at the Anchor - buys, and asks nothing");
                if (w.Done) furs.Known.Add(w.Outcome == "told" ? "You told Inspector Beck instead. Moe won't forget it." : "Three crates sold. They are looking for them.");
                else if (prize == null || !prize.Known) { To(furs, "Find out what is due, and where it's kept. The shipping office has the board.", "u_lorenz", Harbor.Office); furs.Unknown.Add("Which ship, and which shed."); }
                else
                {
                    To(furs, $"{Organizations.Capital(prize.Name)}: {prize.Where()}. Get three crates to somebody who buys.", "u_beck", prize.Store);
                    furs.Known.Add($"{Organizations.Capital(prize.Name)}, consigned to {prize.Owner}."); furs.Leads.Add("The cage's watchman walks round at the hours and sits at the halves."); furs.Leads.Add("Or wait for the truck."); furs.Known.Add($"Sold so far: {w.Count} of 3.");
                }
            }
            if (Sheet("lean", "The collection on the dock", "Mike Brody") is { } lean)
            {
                lean.Persons.Add("Two of Wrobel's men, by Union Transit of an evening");
                if (m.Job("lean").Done) lean.Known.Add(m.Job("lean").Outcome switch { "lost" => "They put you on your back. The dock pays.", "bought" => "You paid them to stay away.", "talked" => "You talked them off the dock.", _ => "You put them off the dock." });
                else { lean.Objective = "See the two men by Union Transit, after five in the evening."; CaseMark(lean, Corners["northdock"], "Water Street"); lean.Leads.Add("Talk, money or fists. The dock will remember which."); }
            }
            if (Sheet("dispute", "Two cents an hour", "Anna Ruzicka") is { } pay)
            {
                var w = m.Job("dispute");
                pay.Persons.Add("Anna Ruzicka, for the men"); pay.Persons.Add("Arthur Lyle, for Union Transit");
                if (w.Done) pay.Known.Add(w.Outcome switch { "fair" => "Back pay and three cents. The company's own book did it.", "forced" => "Five cents, signed with a shaking hand.", _ => "Two cents, and the pilfering stops." });
                else if (w.Step == 1) To(pay, "Hear the other side: Arthur Lyle, over Union Transit's floor.", "u_lyle", Harbor.Union);
                else { To(pay, "Bring Lyle an offer both can live with.", "u_lyle", Harbor.Union); if (w.Way != "book") pay.Unknown.Add("What is in the company's time book."); }
            }
            if (Sheet("stray", "Radio sets", "Arthur Lyle") is { } stray)
            {
                var w = m.Job("stray");
                stray.Things.Add("Three cases of radio sets");
                if (w.Done) stray.Known.Add(w.Outcome == "returned" ? "Back where they belong. Lyle was pathetically generous." : "You kept them. Lyle paid.");
                else if (w.Step == 1) { stray.Objective = "Ask Otto Polk what he saw from his garage."; CaseMark(stray, new Vector2(1420, 5560), "Polk's garage"); }
                else { stray.Objective = "Behind the empty warehouse at the Dorsey end. Take them back to Lyle, or to somebody who pays."; CaseMark(stray, StrayAt, "Foundry Street, the Dorsey end"); }
            }
            if (Sheet("ice", "Two cases for Keeler", "Ingrid Solberg") is { } ice)
            {
                if (m.Job("ice").Done) ice.Known.Add("Carried through the tunnel, and paid for.");
                else if (m.Job("ice").Step == 2) To(ice, "Tell Keeler they are in his cellar.", "u_keeler", Harbor.Keeler);
                else { To(ice, "Solberg's cellar to Keeler's, by the freight tunnel.", "u_ingrid", Harbor.Solberg); ice.Known.Add($"{m.Job("ice").Count} of 2 carried."); ice.Leads.Add("There is a customs car outside Keeler's. Not by the street."); }
            }
            foreach (var l in m.Leads.Where(l => l.Open(Rackets.Night)).Take(4))
            {
                var c = new CaseEntry { Id = "lead_" + l.Id, Title = "Word: " + (l.Kind switch { "shed" => "freight lying about", "truck" => "a truck worth stopping", _ => "somebody wanted on the dock" }), Giver = "", Kind = CaseEntry.Kinds.Lead, State = CaseEntry.States.Hunch, Objective = l.Text };
                c.Unknown.Add("Whether it will still be so tomorrow.");
                into.Add(c);
            }
        }

        // ------------------------------------------------------------------ for the smoke run

        internal List<string> HandNames => hands.Where(h => h.Body.Active && !h.Leaving).Select(h => h.Name).ToList();
        internal Vector2? TruckAt => freight.Count > 0 ? freight[0].Truck.Pos : null;
        internal string TruckType => freight.Count > 0 ? freight[0].Truck.Type.id : "";
        internal YardTrain Train => yardTrain;
        internal bool TruckLoading => freight.Any(f => f.Phase == "load");
        internal Vector2? HelperAt => Beside is { Body: { Active: true } } h ? h.Body.Pos : null;
        internal List<string> CaseTitles => Cases().Select(c => c.Title).ToList();
        internal List<string> Organization => OrganizationLines();
        /// <summary>As if he had just come: those who belong there may be put in view.</summary>
        internal void Stay() => arrivedAt = Time.time;
        internal void OpenJournal() { Mode = Modes.Paused; Pause(true); journal.Show(Cases(), PeopleLines, NotebookLines, OrganizationLines); }
        internal void ShowOrganization() => journal.Keys(false, false, false, 4);
        internal void CloseJournal() { journal.Hide(); Resume(); }

        // ------------------------------------------------------------------ the organization page

        /// <summary>The journal's fourth page: what is Danny's, who works for him, what it brings, what is pending.</summary>
        List<string> OrganizationLines()
        {
            var r = Rackets; var m = r.Mercer; var o = r.Orgs; var list = new List<string>();
            if (!o.Started) return list;
            list.Add($"# {Organizations.Capital(m.StandingWords())}. {Organizations.Capital(m.Weight())}.");
            if (m.Share > 0) list.Add($"Rourke's extra share: {m.Share} in the hundred of what you bring him.");
            var b = m.Books(r);
            if (o.Mine().Any() || b.Protection > 0 || b.Wages > 0)
                list.Add($"A night: {Rackets.Dollars(b.Takings)} from your places, {Rackets.Dollars(b.Protection)} protection, {Rackets.Dollars(b.Wages)} in wages{(m.Tribute > 0 ? $", {Rackets.Dollars(b.Tribute)} to Rourke" : "")}. Comes to {(b.Net < 0 ? "-" : "")}{Rackets.Dollars(Mathf.Abs(b.Net))}.");
            if (m.Purse > 0) list.Add($"Your people are holding {Rackets.Dollars(m.Purse)} for you.");
            list.Add("# Places");
            foreach (var f in o.Mine()) list.Add($"{f.Name}: {(f.Open(r.Night) ? f.Condition > .8f ? "sound" : "knocked about" : "shut")}. {(f.Manager != "" ? Conversations.Names[f.Manager] + " runs it" : "Nobody runs it")}; {(f.Guard != "" ? Conversations.Names[f.Guard] + " on the door" : "no one on the door")}.{(f.Till > 0 ? $" {Rackets.Dollars(f.Till)} in the till." : "")}");
            foreach (var f in o.Fronts.Where(f => f.Pays == Organizations.Danny)) list.Add($"{f.Name} pays you {Rackets.Dollars(f.Rate)} a night{(f.Till > 0 ? $"; {Rackets.Dollars(f.Till)} waiting" : "")}{(f.Resent > .4f ? ", and hates it" : "")}.");
            if (list[^1] == "# Places") list.Add("None. Keepers will talk, if you ask them about their place.");
            list.Add("# People");
            foreach (var a in m.Crew())
            {
                var d = m.DutyOf(a.Id);
                list.Add($"{a.Name}, {a.Trade()}: {(a.State == "hurt" ? $"hurt, {Mathf.Max(1, a.Back - r.Night)} nights" : a.State == "jailed" ? $"in the cells, {Mathf.Max(1, a.Back - r.Night)} nights" : d == null ? "nothing to do" : d.Kind switch { "manage" => "running " + d.Name, "guard" => "at the door of " + d.Name, "watch" => "watching " + d.Name, "help" => "with you", "deliver" => "out selling", _ => "moving goods" })}. {(a.Loyalty > .7f ? "Would go a long way for you" : a.Loyalty > .4f ? "Steady" : "Thinking of other work")}{(a.Owed > 0 ? $"; owed {Rackets.Dollars(a.Owed)}" : "")}.");
            }
            if (!m.Crew().Any()) list.Add($"Nobody yet. You could look after {m.Room()}.");
            var pending = new List<string>();
            foreach (var z in o.Zones.Where(z => z.Holder == Organizations.Danny && z.Rival != "" && z.Push > .2f)) pending.Add($"{o.NameOf(z.Rival)} is pushing on {z.Name}.");
            foreach (var f in o.Mine().Where(f => f.Condition < .6f)) pending.Add($"{f.Name} wants putting right.");
            if (o.Fight is { Outcome: "" } q) pending.Add($"{o.NameOf(q.A)} and {o.NameOf(q.B)} are at odds over {o.Area(q.Zone).Name}. Either would be glad of you.");
            foreach (var rep in m.Reports.Where(x => !x.Read).TakeLast(3)) pending.Add($"{(m.Of(rep.Who)?.Name is { } n ? n + ": " : "")}{rep.Text}");
            if (pending.Count > 0) { list.Add("# Pending"); list.AddRange(pending); }
            list.Add("# The others");
            foreach (var x in o.Orgs)
            {
                var held = o.Zones.Where(z => z.Known > 0 && z.Believed == x.Id).Select(z => z.Name).ToList();
                var deal = o.Between(Organizations.Danny, x.Id, r.Night);
                list.Add($"{x.Name} ({x.Leader}): {x.Way}. With you: {o.Relation(Organizations.Danny, x.Id, r.Night)}{(deal != null && deal.Until < 1000 ? $", till {Clock.Weekday(deal.Until)}" : "")}. {(held.Count > 0 ? "Holds " + string.Join(", ", held) : "You don't know what they hold")}.");
            }
            foreach (var e in o.Events.Where(e => e.Public).TakeLast(5)) { if (e == o.Events.Where(e => e.Public).TakeLast(5).First()) list.Add("# What people say"); list.Add($"{Clock.Weekday(e.Night)}: {e.Text}."); }
            return list;
        }
    }
}
