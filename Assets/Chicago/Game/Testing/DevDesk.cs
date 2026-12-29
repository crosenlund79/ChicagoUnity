using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: every action of the developer tools, by section: its name, how things stand, what it can do. A list and nothing
    /// more: the window shows it, the smoke run presses every one of them, and the doing is Game.Dev's, on the real systems.
    /// </summary>
    public class DevDesk
    {
        public class Act
        {
            public string Label, Warning;
            public Func<string> Do;
            /// <summary>Asked twice: something is lost by it.</summary>
            public bool Danger;
            /// <summary>It only looks, or changes the program and not the game: the game isn't marked as touched.</summary>
            public bool Looks;
        }

        public class Typed { public string Label, Hint; public Func<string, string> Do; }

        public class Row
        {
            public string Section, Group, Title, Hint;
            public Func<string> Now;
            public List<Act> Acts = new();
            public Typed Custom;
            public Row Can(string label, Func<string> act) { Acts.Add(new Act { Label = label, Do = act }); return this; }
            public Row Looks(string label, Func<string> act) { Acts.Add(new Act { Label = label, Do = act, Looks = true }); return this; }
            public Row Danger(string label, Func<string> act, string warning = null) { Acts.Add(new Act { Label = label, Do = act, Danger = true, Warning = warning }); return this; }
            public Row Type(string label, string hint, Func<string, string> act) { Custom = new Typed { Label = label, Hint = hint, Do = act }; return this; }
        }

        public const string Player = "Player", Vehicles = "Vehicles", World = "World", Travel = "Travel", Missions = "Missions & Story", QuestBook = "Quests", CityLife = "City Life", Crime = "Crime & Police", People = "People", Diagnostics = "Diagnostics", Help = "Help";
        public static readonly string[] Sections = { Player, Vehicles, World, Travel, Missions, QuestBook, CityLife, Crime, People, Diagnostics, Help };

        readonly Game game;
        List<Row> into;
        string section, group;

        public DevDesk(Game game) => this.game = game;

        // ------------------------------------------------------------------ asked by the window

        public string Do(Row row, Act act)
        {
            try
            {
                string words = act.Do();
                if (!act.Looks && !words.StartsWith("!")) game.DevTouched = true;
                Debug.Log($"[dev] {row.Title} / {act.Label}: {words}");
                return words;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return $"!That went wrong: {e.Message}";
            }
        }

        public string Headline()
        {
            var r = game.Rackets;
            return $"Night {r.Night}, {game.Clock.Text}   ·   {Rackets.Dollars(r.Money)}   ·   heat {r.Underworld.Heat:0.#}   ·   {(game.DevTouched ? "changed by the tools" : "untouched")}";
        }

        public List<(string label, Row row, Act act)> Quick()
        {
            var list = new List<(string, Row, Act)>();
            void Q(string label, Func<string> act) { var a = new Act { Label = label, Do = act }; list.Add((label, new Row { Title = "Quick" }, a)); }
            Q("Heal", game.DevHeal);
            Q("Add $100", () => game.DevMoney(10000, false));
            Q("Repair vehicle", () => game.DevRepair(game.DevCar()));
            Q("Clear police", game.DevClearPolice);
            Q("Teleport home", () => game.DevGo(default, "home", "Danny's flat"));
            Q("Set time 11 PM", () => game.DevTime(23));
            var save = new Act { Label = "Save test state", Do = game.DevSaveState, Looks = true };
            list.Add((save.Label, new Row { Title = "Quick" }, save));
            return list;
        }

        public List<Row> Rows(string of)
        {
            into = new List<Row>();
            section = of;
            group = "";
            switch (of)
            {
                case Player: PlayerRows(); break;
                case Vehicles: VehicleRows(); break;
                case World: WorldRows(); break;
                case Travel: TravelRows(); break;
                case Missions: MissionRows(); break;
                case QuestBook: QuestRows(); break;
                case CityLife: CityLifeRows(); break;
                case Crime: CrimeRows(); break;
                case People: PeopleRows(); break;
                case Diagnostics: DiagnosticRows(); break;
                default: HelpRows(); break;
            }
            return into;
        }

        /// <summary>Every row in which all the words are found, whichever section it is in.</summary>
        public List<Row> Found(string words)
        {
            var parts = words.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return Sections.Where(s => s != Help).SelectMany(Rows).Where(r => { string all = $"{r.Section} {r.Group} {r.Title} {r.Hint} {string.Join(" ", r.Acts.Select(a => a.Label))}"; return parts.All(p => all.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0); }).Take(60).ToList();
        }

        Row R(string title, string hint = null, Func<string> now = null) { var r = new Row { Section = section, Group = group, Title = title, Hint = hint, Now = now }; into.Add(r); return r; }

        static string Number(string typed, Func<float, string> act, float least, float most, string what)
        {
            if (!float.TryParse((typed ?? "").Trim().TrimStart('$').Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float n)) return $"!Type {what} first.";
            return n < least || n > most ? $"!Between {least:#,0.##} and {most:#,0.##}." : act(n);
        }

        // ------------------------------------------------------------------ the sections

        void PlayerRows()
        {
            var danny = game.Player.Danny;
            group = "Health";
            R("Wounds", null, () => (danny.Down ? "down. " : "") + string.Join(", ", BodyCondition.Order.Select(p => $"{BodyCondition.Names[p].ToLowerInvariant()} {danny.Condition.Damage[p]}")) + $". In all {danny.Condition.Total} of 200.")
                .Can("Heal", game.DevHeal).Can("Hurt an arm", () => { if (danny.Condition.Safe) return "!He can't be hurt just now (see below)."; danny.Condition.Hurt("left_arm", 45); return "His left arm is wounded."; });
            R("Invulnerability", "Nothing hurts him. Ends with a load; never saved.", () => danny.Condition.Safe ? "ON" : "off").Can("Switch", game.DevSafe);
            R("Tiredness and drink", "The game has no stamina to restore: being awake too long and drinking are the conditions there are.", () => $"awake {game.Clock.Awake / 60f:0.0} hours{(game.Clock.IsLate ? " (drowsy)" : "")}, {game.Drinks} drinks tonight").Can("Rested and sober", game.DevRested);
            group = "Money";
            R("Money", null, () => $"{Rackets.Dollars(game.Rackets.Money)} on him, {Rackets.Dollars(game.Rackets.Held)} of it Rourke's").Can("+$10", () => game.DevMoney(1000, false)).Can("+$100", () => game.DevMoney(10000, false)).Can("+$1,000", () => game.DevMoney(100000, false)).Can("Set to $0", () => game.DevMoney(0, true))
                .Type("Set to", "Dollars", s => Number(s, n => game.DevMoney(Mathf.RoundToInt(n * 100f), true), 0, 1000000, "an amount in dollars"));
            group = "Guns";
            R("Ammunition", null, () => $".45: {game.Player.Pistol.Ammo} and {game.Player.Pistol.Spare} spare{(game.Player.Thompson is { } t ? $"; Thompson: {t.Ammo} and {t.Spare} spare" : "")}").Can("Fill both", game.DevAmmo);
            R("Thompson", "Through Eddie's loan, with its deposit seen to, so that giving it back pays nothing extra.", () => game.Player.Thompson != null ? "under his coat" : "not with him").Can("Give it", game.DevThompson);
            group = "Carried";
            R("Rye", null, () => $"{game.Rackets.Bottles} of {Rackets.CarryLimit} bottles").Can("Fill up", () => { if (game.Rackets.Bottles >= Rackets.CarryLimit) return "!He can't carry more."; game.Rackets.Bottles = Rackets.CarryLimit; return $"{Rackets.CarryLimit} bottles of rye in his coat."; }).Can("None", () => { game.Rackets.Bottles = 0; return "No rye on him."; });
        }

        static readonly string[] Types = { "sedan", "coupe", "cabriolet", "taxi", "lefty", "bakery_van", "freight_truck", "dump_truck", "tow_truck", "works_truck", "fire_engine", "school_bus", "police" };

        void VehicleRows()
        {
            group = "Danny's car";
            R("Danny's car", null, () => game.MyCar is { } c ? c.Active ? game.DevCarWords(c) : $"not in the street (Doyle's: {(game.Doyle.Stage == "" ? "no" : game.Doyle.Stage)})" : "none")
                .Can("Repair", () => game.DevRepair(game.MyCar)).Can("Bring it here", game.DevBringCar).Can("Knock it about", () => game.DevDamage(game.MyCar, CarDamage.Front, .35f)).Danger("Total it", () => game.DevTotal(game.MyCar), "Danny's own car will be a wreck.");
            group = "Doyle's Garage and the crews";
            R("Doyle's", null, () => $"{(game.Doyle.Stage == "" ? "nothing in hand" : game.Doyle.Stage)}; tab {Rackets.Dollars(game.Doyle.Tab)}; mended {game.Doyle.Mended}").Can("Send the mechanic", () => game.DevMechanic(false)).Can("Send the tow truck", () => game.DevMechanic(true)).Can("Clear the tab", () => { game.Doyle.Tab = 0; return "Nothing owed at Doyle's."; });
            R("The city's tow truck", "For the nearest wreck that isn't Danny's.").Can("Send for it", game.DevTowNear);
            group = "Spawn";
            R("A vehicle near Danny", "A real one: it drives, breaks and burns like any other.");
            foreach (var t in Types.Where(game.Vehicles.ContainsKey).Concat(game.Vehicles.Keys.Where(k => !Types.Contains(k)))) { string type = t; into[^1].Can(type.Replace('_', ' '), () => game.DevSpawn(type, -1)); }
            group = "The car he is in, or his own";
            R("Move to a safe place", "Into the nearest clear lane, if it is stuck.").Can("Move it", game.DevMoveCar);
            group = "Near him";
            foreach (var near in game.DevNear(7))
            {
                var c = near;
                var row = R(Organizations.Capital(game.DevNameOf(c)), null, () => c.Destroyed ? "gone" : game.DevCarWords(c));
                row.Can("Repair", () => game.DevRepair(c));
                if (c.Burning) row.Can("Put the fire out", () => game.DevDouse(c));
                row.Can("Hit the front", () => game.DevDamage(c, CarDamage.Front, .35f)).Can("Hit the side", () => game.DevDamage(c, CarDamage.Left, .35f)).Danger("Total it", () => game.DevTotal(c), "It will be a wreck, and burn.");
            }
        }

        static readonly string[] Scenes = { "fare", "parcels", "dog", "temperance", "singer", "shine", "flowers", "pickpocket", "monte", "quarrel", "corner", "shift", "busker", "moveon", "ladies", "breadline" };

        void WorldRows()
        {
            group = "Time";
            R("The clock", "It only goes forward: an earlier hour is tomorrow's.", () => $"{game.Clock.Weekday(game.Rackets.Night).ToLowerInvariant()}, {game.Clock.Text}, night {game.Rackets.Night}")
                .Can("8 AM", () => game.DevTime(8)).Can("Noon", () => game.DevTime(12)).Can("6 PM", () => game.DevTime(18)).Can("8 PM", () => game.DevTime(20)).Can("11 PM", () => game.DevTime(23)).Can("2 AM", () => game.DevTime(2)).Can("+1 hour", () => game.DevAdvance(60)).Can("+6 hours", () => game.DevAdvance(360))
                .Type("Set", "Hour, 0 to 24", s => Number(s, n => game.DevTime(n % 24f), 0, 24, "an hour"));
            R("Speed", "While the window is closed.", () => $"x{game.Pace:0.##}").Can("x0.25", () => game.DevPace(.25f)).Can("x1", () => game.DevPace(1)).Can("x2", () => game.DevPace(2)).Can("x4", () => game.DevPace(4));
            group = "Weather";
            R("Weather", null, () => $"rain {game.Weather.Rain:0.00}, fog {game.Weather.Fog:0.00}").Can("Rain on or off", () => game.DevWeather(game.Weather.Rain > .3f ? "clear" : "rain")).Can("Clear", () => game.DevWeather("clear")).Can("Rain", () => game.DevWeather("rain")).Can("Fog", () => game.DevWeather("fog")).Can("Rain and fog", () => game.DevWeather("rain_fog")).Can("As it comes", () => game.DevWeather(""));
            group = "Incidents";
            R("The city's own", "The same the city makes for itself, out of sight but near; its crews come to them.").Can("Breakdown", () => game.DevIncident("breakdown")).Can("Car on fire", () => game.DevIncident("fire")).Can("Smash at a crossing", () => game.DevIncident("smash")).Can("Street lamp out", () => game.DevIncident("lamp")).Can("Hydrant broken", () => game.DevIncident("hydrant")).Can("Joyrider", game.DevJoyride);
            R("Scenes in the street", "Played beside Danny when the window is closed.");
            foreach (var s in Scenes) { string id = s; into[^1].Can(id, () => game.DevScene(id)); }
            group = "The streets";
            R("People and traffic", null, () => $"{game.Life.PeopleNear} people and {game.Life.CarsNear} cars near").Can("250 people", () => game.DevCrowd(250, 0)).Can("500 people", () => game.DevCrowd(500, 0)).Can("50 cars", () => game.DevCrowd(0, 50)).Can("100 cars", () => game.DevCrowd(0, 100)).Can("As the hour calls for", () => game.DevCrowd(0, 0));
            group = "Municipal operations";
            foreach (var line in game.DevWorks()) R(null, null, () => line);
            group = "Put back";
            R("Test conditions", "Weather, speed, crowds, test people and invulnerability. Nothing that is saved.").Can("Back to ordinary", game.DevOrdinary);
        }

        void TravelRows()
        {
            R("Where he is", null, () => $"{(game.Rooms.Current != null ? game.Rooms.Current.Data.name : game.Streets.PlaceName(game.Player.Pos))} ({game.Player.Pos.x:0}, {game.Player.Pos.y:0}), {Rooms.NameOf(game.Rooms.Level).ToLowerInvariant()}");
            R("Places on the map", "U011: the new places Danny has to hear of, pass or enter first.", () => $"{game.Rackets.Affairs.Known.Count} found, {game.Rackets.Affairs.Visited.Count} entered, of {Venues.All.Count}").Can("All known", game.DevKnowPlaces).Can("None known", game.DevForgetPlaces);
            foreach (var g in game.DevPlaces().GroupBy(p => p.Group))
            {
                group = g.Key;
                if (g.Count() <= 14) { var all = R(null); foreach (var p in g) { var to = p; all.Can(to.Name, () => game.DevGo(to)); } continue; }
                // many of them: a row to each first letter, so that search and eye both find one
                foreach (var letter in g.OrderBy(p => p.Name).GroupBy(p => p.Name.StartsWith("The ") ? p.Name[4] : p.Name[0]))
                {
                    var row = R(null);
                    foreach (var p in letter) { var to = p; row.Can(to.Name, () => game.DevGo(to)); }
                }
            }
        }

        void MissionRows()
        {
            group = "Work";
            foreach (var j in game.DevJobs())
            {
                string state = $"{j.State}. Next: {j.Needs}";
                var row = R(j.Title, null, () => state);
                foreach (var (label, act, danger) in j.Acts) row.Acts.Add(new Act { Label = label, Do = act, Danger = danger, Warning = danger ? label == "Reset" ? $"\"{j.Title}\" will start over; nothing else is touched." : $"\"{j.Title}\" may pay a second time tonight." : null });
            }
            group = "What the story remembers";
            R(null, null, game.DevFlags);
        }

        /// <summary>U013: every quest of the data, by storyline: where it stands, what it waits for, every step and every outcome.</summary>
        void QuestRows()
        {
            group = "All of them";
            R("The data", "Data/quests.txt; read through by the validator (Docs/QUESTS.md).", () => $"{Quests.Script.All.Count} quests in {Quests.Script.Arcs.Count} storylines").Looks("Check it", game.DevCheckQuests).Danger("Start all over", game.DevForgetQuests, "No quest will have begun; nothing else is touched.");
            foreach (var arc in Quests.Script.Arcs.Values)
            {
                group = arc.Name;
                foreach (var quest in Quests.Script.InArc(arc.Id))
                {
                    var q = quest;
                    var s = game.Rackets.Quests.Of(q.Id);
                    var row = R(q.Title, null, () => game.DevQuestState(q));
                    if (s.Stage == "" && q.Needs.Count > 0) row.Can("Open the way", () => game.DevQuestOpen(q.Id));
                    if (s.Stage == "") row.Can("Offer", () => game.DevQuest("offer", q.Id));
                    if (s.Stage != "active") row.Can("Start", () => game.DevQuest("start", q.Id));
                    if (s.Stage is "" or "offered" or "active") row.Can("Go there", () => game.DevQuestGo(q.Id));
                    if (s.Stage == "active") foreach (var t in q.Steps.Where(t => !s.Done.Contains(t.Id))) row.Can("Do: " + t.Id, () => game.DevQuest("step", q.Id, t.Id));
                    foreach (var e in q.Ends) row.Can($"End: {e.Id}{(e.Won ? "" : " (failed)")}", () => game.DevQuest("end", q.Id, e.Id));
                    if (q.Window > 0 && s.Stage is "" or "offered" && q.Window > 0) row.Can("Let it go by", () => game.DevQuest("miss", q.Id));
                    if (s.Stage != "") row.Danger("Reset", () => game.DevQuest("reset", q.Id), $"\"{q.Title}\" will not have begun; what it paid and what people remember stays.");
                }
            }
        }

        void CrimeRows()
        {
            group = "The police";
            R("Wanted", null, () => $"{game.Police.Wanted} of 3{(Police.WantedWords(game.Police.Wanted) is { Length: > 0 } w ? ": " + w.ToLowerInvariant() : "")}; heat {game.Rackets.Underworld.Heat:0.0} of 10; described {game.Rackets.Intel.Description:0.00}")
                .Can("Clear", game.DevClearPolice).Can("1: looked for", () => game.DevWanted(1)).Can("2: chased", () => game.DevWanted(2)).Can("3: armed police", () => game.DevWanted(3)).Can("Squad car", game.DevSquad);
            R("Heat", null).Can("0", () => game.DevHeat(0)).Can("2", () => game.DevHeat(2)).Can("5", () => game.DevHeat(5)).Can("10", () => game.DevHeat(10));
            R("Coppers near", null, () => string.Join("\n", game.DevOfficers().DefaultIfEmpty("none on duty")));
            R("Investigations", null, () => string.Join("\n", game.DevCases().DefaultIfEmpty("no case open")));
            R("Incidents and witnesses", null, () => string.Join("\n", game.Incidents.Log.TakeLast(6).Select(i => i.ToString()).DefaultIfEmpty("nothing tonight")));
            group = "Danny's name";
            foreach (var w in new[] { "respect", "fear", "liking", "influence", "trust" })
            {
                string what = w;
                float step = what is "influence" or "trust" ? 10 : 2;
                R(what == "trust" ? "Rourke's trust" : Organizations.Capital(what), null, () => $"{game.DevStanding(what):0.0}").Can("-" + step, () => game.DevName(what, -step)).Can("+" + step, () => game.DevName(what, step));
            }
            group = "The gangs";
            R("Trouble", null, () => $"{game.Crews.Crews.Count} armed crews out").Can("Drive-by at Danny", () => game.DevDriveBy(1)).Can("Drive-by at a passer-by", () => game.DevDriveBy(2)).Can("Two crews at once", () => game.DevDriveBy(3)).Can("Street fight", game.DevClash);
            foreach (var o in game.Rackets.Orgs.Orgs) { string id = o.Id; R(o.Name, null, () => game.DevOrgWords(id)).Can("Warmer", () => game.DevWarm(id, .25f)).Can("Colder", () => game.DevWarm(id, -.25f)); }
        }

        /// <summary>U015: encounters, debts, the houses that come and go, and work.</summary>
        void CityLifeRows()
        {
            group = "Encounters";
            R("What Danny comes upon", "Put up near a fitting place, with Danny a little way off. Close the window and walk up.", () => game.DevEncounters()).Can("Take it away", game.DevNoEncounter).Can("Forget them all", game.DevForgetEncounters);
            foreach (var e in Encounters.All) { var s = e; R(s.Title, $"By itself {s.From % 24:0}:00 to {s.To % 24:0}:00, from night {s.Night}, {s.Every} nights apart.", () => game.DevEncounter(s.Id)).Can("Bring it about", () => game.DevStage(s.Id)); }
            group = "Houses that change";
            R("All of them", null).Can("Next stage", () => game.DevLots()).Can("Let what is due happen", game.DevLotsDue);
            foreach (var plot in Properties.Plots)
            {
                var p = plot;
                var row = R($"{p.Becomes} ({p.Street})", p.Was, () => game.DevLot(p.Id)).Can("Go there", () => game.DevToLot(p.Id)).Can("Next stage", () => game.DevLotTo(p.Id, null));
                foreach (var stage in Properties.Stages) { string s = stage; row.Can(s, () => game.DevLotTo(p.Id, s)); }
            }
            group = "Work";
            R("Work in hand", null, game.DevWork).Can("Do the next step", game.DevWorkStep).Can("Lose it", game.DevWorkLose).Can("Rest all kinds", game.DevWorkRest);
            foreach (var from in Livelihood.Gigs.Select(g => g.From).Distinct())
            {
                string who = from;
                var row = R(Conversations.Names.TryGetValue(who, out var n) ? n : who, string.Join(", ", Livelihood.Gigs.Where(g => g.From == who).Select(g => Livelihood.Title(g.Kind).ToLowerInvariant())), () => game.DevOffer(who));
                if (who != "foreman") row.Can("Go there", () => game.DevToPerson(who));
                foreach (var g in Livelihood.Gigs.Where(g => g.From == who)) { string kind = g.Kind; row.Can($"Take: {Livelihood.Title(kind).ToLowerInvariant()}", () => game.DevTake(who, kind)); }
            }
            group = "Who owes whom";
            R("The books", "A night for the debts alone.", () => $"{game.Rackets.Debts.Book.Count(d => d.Open)} open, {Rackets.Dollars(game.Rackets.Debts.Book.Where(d => d.Open).Sum(d => d.Owed))} in all").Can("A night passes", game.DevDebtNight).Looks("What happened", game.DevDebtNews);
            foreach (var debt in game.Rackets.Debts.Book)
            {
                string id = debt.Id;
                R($"{debt.Name}, to {Debts.Of(debt.Lender).Short}", debt.What, () => game.DevDebt(id)).Can("Go there", () => game.DevToDebt(id)).Can("Due now", () => game.DevDebtSet(id, "due")).Can("Two behind", () => game.DevDebtSet(id, "behind")).Can("Dispute it", () => game.DevDebtSet(id, "dispute")).Can("Paid off", () => game.DevDebtSet(id, "paid"));
            }
        }

        void PeopleRows()
        {
            group = "Test people";
            R("Somebody to test on", null).Can("A man", () => game.DevExtra("characters/patron_man")).Can("A woman", () => game.DevExtra("characters/lady")).Can("A worker", () => game.DevExtra("characters/worker")).Can("A rival", () => game.DevExtra("characters/rival")).Can("Take them away", game.DevClearExtras);
            R("A meeting in the street", "The game's own encounters (more under World).").Can("The quarrel", () => game.DevScene("quarrel")).Can("The dog", () => game.DevScene("dog")).Can("The busker", () => game.DevScene("busker"));
            group = "Everybody with a name";
            foreach (var q in game.DevPeople())
            {
                var p = q;
                R($"{p.Name}, {p.RoomName}", null, () => p.Words).Can("Go there", () => game.DevToPerson(p.Id)).Can("Did them a favour", () => game.DevWarmTo(p.Id, true)).Can("Threatened them", () => game.DevWarmTo(p.Id, false));
            }
        }

        void DiagnosticRows()
        {
            group = "Now";
            R(null, null, () => DevPanel.Measured == "" ? "Measured while the game runs." : DevPanel.Measured);
            R("Overlay", "The light one, over the running game (F3).", () => DevPanel.Shown ? "shown" : "hidden").Looks("Show or hide", () => { DevPanel.Shown = !DevPanel.Shown; return DevPanel.Shown ? "The overlay is shown." : "The overlay is hidden."; });
            group = "Background";
            R("The ward's background people", null, () => Population.UseBurst ? "by Burst" : "by plain C#").Looks("Burst or C# (F8)", () => { Population.UseBurst = !Population.UseBurst; return Population.UseBurst ? "By Burst." : "By plain C#."; });
            R("Stress", "F5, F6 and F7 step through the same.", () => $"people {Stress.People}, cars {Stress.Cars}, ward {Stress.Ward} (0: the ordinary game)").Can("2,000 in the ward", () => Ward(2000)).Can("10,000 in the ward", () => Ward(10000)).Can("Ordinary", () => Ward(0));
            group = "Pictures";
            R("The look", null, () => $"{(Visuals.Pixel ? "pixel" : "painted")} now, {(Visuals.OldNextTime ? "painted" : "pixel")} at the next start; {Screen.width} x {Screen.height}; {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB; zoom {game.View.Bias:0.00}").Looks("Other look next time (F4)", () => { Visuals.OldNextTime = !Visuals.OldNextTime; return $"From the next start: {(Visuals.OldNextTime ? "the old painted look" : "pixel")}."; });
            R("Memory", null, () => $"{GC.GetTotalMemory(false) / 1048576} MB managed, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB in all");
            group = "Saves";
            R("Test state", "One state in a file of its own, for coming back to.").Looks("Save it", game.DevSaveState).Danger("Load it", game.DevLoadState, "The game as it stands now is left behind.");
            R("Saving", "Writes the game to the tools' own file, reads it back and compares.").Looks("Check", game.DevCheckSave);
            group = "The night's incidents";
            R(null, null, () => string.Join("\n", game.Incidents.Log.TakeLast(14).Select(i => i.ToString()).DefaultIfEmpty("nothing tonight")));
        }

        string Ward(int n)
        {
            Stress.Ward = n;
            Stress.People = Stress.Cars = 0;
            game.Life.Reset(game.Clock.Minute, game.Weather.Rain);
            return n == 0 ? "As many people as the hour calls for." : $"{n:#,0} people in the ward's background.";
        }

        void HelpRows()
        {
            void P(string title, string text) => R(title, null, () => text);
            P("Starting", "F10 opens these tools while a game is played, and so does Options, Cheats & developer tools, in the menu under Esc. No start switch is needed. The other keys below work once this window has been opened. Started with -dev, the overlay is up from the beginning and the frame rate is not held to the screen's.");
            P("Keys", "F10  this window, open and closed.   Esc  clears the search, then closes.   Tab, Shift+Tab  the next and the last section.   Arrows and Enter  move and press.   /  search.   The wheel  scrolls.");
            P("Keys in the game", "F3  the light overlay.   F4  the old painted look from the next start.   F5  people round the view.   F6  cars in the ward.   F7  people in the ward.   F8  Burst or plain C#.   F9  a crew after Danny.   F11  two crews at once.   F12  the night's incidents on the overlay.   (F10's crew after a passer-by is under Crime & Police now.)");
            P("While it is open", "The world stands still: nobody moves, no time passes, and neither the mouse nor the keys reach the game. What was started goes on when it is closed.");
            P("What is safe", "Everything is done with the game's own cars, crews, coppers and jobs. Red buttons lose something and are asked for twice. A mission's Reset touches that mission alone. Money a job has paid is not paid again where the job keeps a record of it.");
            P("Saves", "A game the tools have changed says so in its saves, and from then on keeps its autosave in a file of its own, so the player's own autosave stays as it was. Saves 1 to 3 are written only from the pause menu. The test state has its own file too. Spawned cars, test people, forced weather, speed and invulnerability are never saved.");
            P("What isn't there", "There is no stamina in this game, so nothing restores it. The clock can't be turned back. Saves aren't protected against editing.");
        }
    }
}
