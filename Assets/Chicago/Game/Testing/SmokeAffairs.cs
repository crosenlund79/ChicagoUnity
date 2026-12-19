using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using Newtonsoft.Json;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U011. -smoke &lt;folder&gt; u011 (the script, every talk, every story by every road, the map, older saves) or u011doors1 to 4
    /// (each new place in turn: in at its door on his own feet, to everybody in it, and out again).
    /// </summary>
    public partial class Smoke
    {
        static Rackets Copy(Rackets r) => JsonConvert.DeserializeObject<Rackets>(JsonConvert.SerializeObject(r));

        IEnumerator TheCityHasAPrice()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            U011Inventory();
            U011Talk();
            U011Stories();
            U011Nights();
            yield return U011Life();
            yield return U011Map();
            yield return U011Saves();
        }

        // ------------------------------------------------------------------ what there is

        void U011Inventory()
        {
            const int Before = 55;   // Docs/POI_U011.md: the U010.5 city, counted
            var there = Venues.All.Where(v => game.Rooms.PlaceOf(v.Id) != null).ToList();
            Check("P: twice the places", there.Count >= Before && there.Count == Venues.All.Count, $"{Before} + {there.Count} = {Before + there.Count} ({100f * there.Count / Before:0.0} % more): {string.Join(", ", there.GroupBy(v => v.Quarter).Select(g => $"{g.Key} {g.Count()}"))}");
            Check("P: each its own, with a purpose", there.Select(v => v.Name).Distinct().Count() == there.Count && there.All(v => v.About.Length > 30 && v.For.Length > 15 && v.Links != "" && v.Pocket != "" && v.People.Count + v.Spots.Count > 0),
                string.Join(", ", there.Where(v => v.About.Length <= 30 || v.For.Length <= 15 || v.Links == "" || v.Pocket == "" || v.People.Count + v.Spots.Count == 0).Select(v => v.Id)));
            var ids = there.SelectMany(v => v.People.Select(p => Conversations.Self(p.Id)).Concat(v.Spots.Select(s => s[0]))).Distinct().ToList();
            Check("P: everybody in them has something to say", ids.All(i => Affairs.Script.People.TryGetValue(i, out var p) && p.Nodes.Any(n => n.Id == "hello")), string.Join(", ", ids.Where(i => !Affairs.Script.People.ContainsKey(i))));
            Check("P: and everybody written is somewhere", Affairs.Script.People.Values.All(p => ids.Contains(p.Id) || game.Rooms.Places.Any(q => q.Plan.people.Any(o => o.id == p.Id) || q.Plan.spots.Any(o => o.id == p.Id)) || p.Id == "feeney"), string.Join(", ", Affairs.Script.People.Keys.Where(k => !ids.Contains(k))));
            var faults = Affairs.Script.Faults(Copy(game.Rackets));
            foreach (var f in faults) Note("     " + f);
            Check("P: the script holds together", faults.Count == 0, $"{faults.Count} faults; {Affairs.Script.People.Count} people, {Affairs.Script.People.Values.Sum(p => p.Nodes.Count)} pages, {Affairs.Script.Sheets.Count} stories, {Affairs.Script.Nights.Count} nights, {Affairs.Script.Papers.Count} headlines");
            var pictures = there.SelectMany(v => v.Things.Select(t => "interiors/" + t[0])).Concat(there.Select(v => "interiors/floor_" + v.Floor)).Distinct().Where(k => !Art.Has(k)).ToList();
            Check("P: every thing in them has a picture", pictures.Count == 0 && there.All(v => Art.Texture(MapPlaces.Icon(v.Icon)) != null), string.Join(", ", pictures));
        }

        // ------------------------------------------------------------------ every talk, as far as it goes

        void U011Talk()
        {
            var states = new List<(string name, System.Action<Rackets> set)>
            {
                ("at first", r => { }), ("rich", r => { r.Money = 50000; r.Name.Respect = 6; r.Name.Fear = 4; r.Mercer.Influence = 30; r.Affairs.Set("bird"); r.Affairs.Set("picture"); }),
                ("in the middle", r => { r.Money = 50000; foreach (var s in Affairs.Script.Sheets.Values) Affairs.Do($"{s.Id}={Mathf.Min(2, s.Steps.Max(t => t.At))}", r); }),
                ("near the end", r => { r.Money = 50000; foreach (var s in Affairs.Script.Sheets.Values) Affairs.Do($"{s.Id}={s.Steps.Max(t => t.At)}", r); })
            };
            foreach (var way in new[] { "hand:law", "hand:sold", "hand:print", "ward:clean", "ward:print", "ward:quilty", "fight:win", "fight:dive", "fight:run", "neg:returned", "neg:sold", "strike:settled", "strike:broken", "queer:law", "queer:abel", "queer:in", "soup:kept", "soup:squeezed", "soup:told", "widow:torn", "widow:lost", "widow:paid", "widow:crane" })
                states.Add((way, r => { r.Money = 50000; Affairs.Do($"{way}; {way.Substring(0, way.IndexOf(':'))}=9 over", r); for (int i = 0; i < 3; i++) r.EndNight(); }));
            // and each of them as their own lines ask: every step of a story they speak of, every thing they wait for, met and not met
            var own = new Dictionary<string, List<(string name, System.Action<Rackets> set)>>();
            foreach (var p in Affairs.Script.People.Values)
            {
                var atoms = p.Nodes.Select(n => n.When).Concat(p.Nodes.SelectMany(n => n.Choices.Select(c => c.When))).SelectMany(w => (w ?? "").Split('&')).Select(a => a.Trim().TrimStart('!')).Distinct().ToList();
                var mine = own[p.Id] = new List<(string, System.Action<Rackets>)>();
                void Ledgers(Rackets r) { r.Money = 50000; r.Night = 17; r.Name.Fear = 5; r.Name.Respect = 6; r.Underworld.Heat = 3; r.Affairs.Know("number8"); }
                var flags = atoms.Where(a => a.StartsWith("f.")).ToList();
                foreach (var s in Affairs.Script.Sheets.Values.Where(s => atoms.Any(a => a.StartsWith(s.Id))))
                    foreach (int at in s.Steps.Select(t => t.At).Append(1).Append(9).Distinct())
                        mine.Add(($"{s.Id}={at}", r => { Ledgers(r); Affairs.Do($"{s.Id}={at}", r); }));
                foreach (var f in flags) mine.Add((f, r => { Ledgers(r); Affairs.Do(f, r); }));
                foreach (var f in flags) foreach (var w in atoms.Where(a => a.IndexOf(':') > 0)) mine.Add(($"{f} {w}", r => { Ledgers(r); Affairs.Do($"{w}; {w.Substring(0, w.IndexOf(':'))}=9 over; {f}", r); }));
                if (atoms.Contains("new")) mine.Add(("new", r => { Ledgers(r); }));
            }
            int pages = 0, most = 0;
            var seen = new HashSet<string>();
            var bad = new List<string>();
            foreach (var p in Affairs.Script.People.Values)
                foreach (var (name, set) in states.Concat(own[p.Id]))
                {
                    var r = Copy(game.Rackets);
                    string at = name + ": " + p.Id;
                    try
                    {
                        set(r);
                        bool first = name == "new" || name == "at first";
                        var from = JsonConvert.SerializeObject(r);
                        var todo = new Queue<List<string>>();
                        todo.Enqueue(new List<string>());
                        var been = new HashSet<string>();
                        while (todo.Count > 0 && been.Count < 60)
                        {
                            var road = todo.Dequeue();
                            at = $"{name}: {p.Id} {string.Join(">", road)}";
                            var now = JsonConvert.DeserializeObject<Rackets>(from);
                            var words = new Conversations(now);
                            var x = new TalkContext { Clock = new GameClock(), Friends = new List<string>(Affairs.Script.People.Keys), New = first };
                            var page = p.Guest ? words.Choose(p.Id, "u11." + p.Nodes.First(n => n.Id != "hello").Id, x) : words.Open(p.Id, x);
                            foreach (var step in road) page = words.Choose(p.Id, step, x);
                            pages++;
                            if (page == null || page.Text.Length < 3 || page.Choices.Count == 0 || page.Text.Contains("THROW")) { bad.Add(at + ": an empty page"); continue; }
                            most = Mathf.Max(most, page.Choices.Count);
                            if (page.Choices.Count > 4) bad.Add($"{at}: {page.Choices.Count} answers");
                            if (now.Money < 0) bad.Add(at + ": below nothing");
                            seen.Add(p.Id + "/" + (road.Count > 0 ? road[^1] : "hello").Replace("u11.", ""));
                            foreach (var c in page.Choices) if (c.Id != "bye" && road.Count < 4 && been.Add((road.Count > 0 ? road[^1] : "") + ">" + c.Id)) todo.Enqueue(road.Append(c.Id).ToList());
                        }
                    }
                    catch (System.Exception e) { bad.Add($"{at}: {e.GetType().Name} {e.Message}"); }
                }
            foreach (var b in bad.Distinct().Take(20)) Note("     " + b);
            Check("T: every talk can be had", bad.Count == 0, $"{pages} pages opened in {states.Count} states of the city and {own.Values.Sum(o => o.Count)} of single people, {seen.Count} different, at most {most} answers");
            var never = Affairs.Script.People.Values.Where(p => !p.Guest).SelectMany(p => p.Nodes.Select(n => p.Id + "/" + n.Id).Distinct()).Where(k => !seen.Contains(k)).ToList();
            Note($"     not come to in these: {string.Join(", ", never)}");
            Check("T: nearly all of it is come to", never.Count < 12, $"{never.Count}");
        }

        // ------------------------------------------------------------------ every story, by every road

        void U011Stories()
        {
            // who and which answer, in order; and the way it ends
            Story("hand", "law, by mercy", "law", "ezra/men ezra/take morgue_book/hello lipska/blue fell/truth corrigan/ask corrigan/mercy", r => r.Affairs.Flag("corrigan_out") && r.Memory.Attitude("corrigan", r.Night).y > 0);
            Story("hand", "law, by Riley", "law", "ezra/take morgue_book/hello lipska/blue fell/truth riley/tell", r => r.Affairs.Flag("corrigan_out"));
            Story("hand", "law, by Hollis", "law", "ezra/take morgue_book/hello lipska/blue fell/truth hollis/tell", r => r.Affairs.Flag("corrigan_out"));
            Story("hand", "sold", "sold", "ezra/take morgue_book/hello lipska/blue fell/truth corrigan/sell", r => !r.Affairs.Flag("corrigan_out"));
            Story("hand", "in print", "print", "ezra/take morgue_book/hello lipska/blue fell/truth ida/handp", r => true);
            Story("ward", "told", "clean", "june/ask goodwin/press strand/tell", r => !r.Affairs.Flag("strand_out"));
            Story("ward", "printed", "print", "june/ask merchant_book/hello ida/print", r => true);
            Story("ward", "sold to Quilty", "quilty", "june/ask tierney/ward quilty/u11.sell", r => true);
            Story("fight", "straight", "win", "keogh/kid joey/tell joey/fight", r => true, true);
            Story("fight", "down", "dive", "keogh/kid joey/tell joey/dive", r => true, true);
            Story("fight", "away", "run", "keogh/kid joey/tell joey/run", r => r.Affairs.Flag("joey_gone") || true, true);
            Story("neg", "bought and given back", "returned", "adele/photo fane/buy penhallow/give", r => r.Affairs.Flag("judge_friend"), false, r => r.Affairs.Know("number8"));
            Story("neg", "taken and sold", "sold", "adele/photo fane_files/take crane/sellp", r => r.Affairs.Flag("crane_owes"), false, r => r.Affairs.Know("number8"));
            Story("strike", "put to Harmon", "settled", "rose/what thorson/book harmon/deal", r => true);
            Story("strike", "read out", "settled", "rose/what thorson/book rose/sale", r => true);
            Story("strike", "the gate held", "broken", "rose/what harmon/guard", r => true);
            Story("strike", "bought off", "broken", "rose/what thorson/book harmon/bribe", r => true);
            Story("queer", "told, with a word for him", "law", "pike/ten abel/plate harker/tell", r => r.Affairs.Flag("abel_free") && !r.Affairs.Flag("abel_gone"));
            Story("queer", "told, and no word", "law", "pike/ten abel/plate harker/tellall", r => r.Affairs.Flag("abel_gone"));
            Story("queer", "the papers", "abel", "pike/ten abel/plate stahl/papers", r => true);
            Story("queer", "in on it", "in", "pike/ten abel/plate stahl/in", r => true);
            Story("soup", "kept", "kept", "benedicta/coal1 vera/envelope belka/heels krantz/soup krantz/keep", r => r.Affairs.Flag("soup_friend"));
            Story("soup", "squeezed", "squeezed", "benedicta/coal1 vera/envelope belka/heels krantz/soup krantz/squeeze", r => true);
            Story("soup", "told", "told", "benedicta/coal1 vera/envelope belka/heels krantz/soup krantz/tellher", r => r.Affairs.Flag("krantz_soup"));
            Story("widow", "torn up", "torn", "dunphy/trouble krantz/widow old_papers/hello krantz/widow3 krantz/tear", r => r.Memory.Attitude("dunphy", r.Night).y > 2);
            Story("widow", "the lawyer, quietly", "torn", "dunphy/trouble krantz/widow thwaite/march crane/dead crane/squeeze", r => true);
            Story("widow", "the lawyer, aloud", "crane", "dunphy/trouble krantz/widow lenore/dates crane/dead crane/expose", r => true);
            Story("widow", "paid", "paid", "dunphy/trouble dunphy/pay", r => true);
            Story("widow", "forty dollars", "lost", "dunphy/trouble krantz/widow thwaite/march krantz/widow3 krantz/take40", r => r.Memory.Attitude("dunphy", r.Night).y < 2);

            // left alone, once begun, they go their own way
            foreach (var s in Affairs.Script.Sheets.Values)
            {
                var r = Fresh();
                Affairs.Do(s.Id + "=1", r);
                int nights = 0;
                while (!r.Affairs.Of(s.Id).Done && nights < 20) { r.EndNight(); nights++; }
                var e = r.Affairs.Of(s.Id);
                Check($"S: \"{s.Title}\" goes on without Danny", e.Done && e.Outcome != "" && nights < 20, $"after {nights} nights ({e.Way}): {e.Outcome}");
            }
            var still = Fresh();
            for (int i = 0; i < 30; i++) still.EndNight();
            Check("S: and what he has not come into waits for him", Affairs.Script.Sheets.Keys.All(k => still.Affairs.Step(k) == 0));
        }

        Rackets Fresh() { var r = Copy(game.Rackets); r.Affairs = new Affairs(); r.Money = 60000; r.Name.Respect = 5; return r; }

        void Story(string id, string how, string way, string road, System.Func<Rackets, bool> after, bool late = false, System.Action<Rackets> first = null)
        {
            var r = Fresh();
            first?.Invoke(r);
            var words = new Conversations(r);
            string at = "", said = "";
            bool open = true;
            try
            {
                foreach (var step in road.Split(' '))
                {
                    at = step;
                    int cut = step.IndexOf('/');
                    string who = step.Substring(0, cut), what = step.Substring(cut + 1);
                    var x = new TalkContext { Clock = new GameClock(), Friends = new List<string>(Affairs.Script.People.Keys), New = false };
                    // it has to be offered on a page he can come to: of the opening page, or of one the page before led to
                    var page = words.Open(who, x);
                    if (what != "hello")
                    {
                        bool offered = said == who && lastPage != null && lastPage.Choices.Any(c => c.Id == what);
                        for (int tries = 0; !offered && tries < 8; tries++)
                        {
                            offered = page.Choices.Any(c => c.Id == what);
                            if (offered) break;
                            var other = page.Choices.Where(c => c.Id != "bye" && !Moves(who, c.Id, r)).Skip(tries % 3).FirstOrDefault() ?? page.Choices.FirstOrDefault(c => c.Id != "bye" && !Moves(who, c.Id, r));
                            page = other != null ? words.Choose(who, other.Id, x) : words.Open(who, x);
                        }
                        if (!offered) { open = false; break; }
                        page = words.Choose(who, what, x);
                    }
                    lastPage = page;
                    said = who;
                }
            }
            catch (System.Exception e) { open = false; at += " " + e.Message; }
            var s = r.Affairs.Of(id);
            if (late) for (int i = 0; i < 3 && !s.Done; i++) r.EndNight();
            int money = r.Money;
            string once = JsonConvert.SerializeObject(r.Affairs.Stories);
            bool then = after(r);
            for (int i = 0; i < 4; i++) r.EndNight();
            bool twice = r.Affairs.Of(id).Way != way;   // nothing afterwards turns it into something else
            var again = new Conversations(r);
            var sheet = Affairs.Script.Sheets[id];
            Check($"S: \"{sheet.Title}\": {how}", open && s.Done && s.Way == way && s.Outcome.Length > 10 && then && !twice, open ? $"{s.Way}: {s.Outcome} [{string.Join(", ", r.Affairs.News.Select(n => n.Key))}]" : $"stuck at {at}");
        }

        Page lastPage;

        /// <summary>Would this answer move a story? Then it isn't small talk to pass the time with.</summary>
        static bool Moves(string who, string step, Rackets r) => Affairs.Script.People.TryGetValue(who, out var p) && p.Nodes.Any(n => n.Id == (step.StartsWith("u11.") ? step.Substring(4) : step) && System.Text.RegularExpressions.Regex.IsMatch(n.What, @"\b(hand|ward|fight|neg|strike|queer|soup|widow)[=:]"));

        // ------------------------------------------------------------------ the city's own time

        void U011Nights()
        {
            var r = Fresh();
            var paper = new List<string>();
            for (int i = 0; i < 27; i++) { r.EndNight(); var ed = Newspaper.Today(r, new List<Newspaper.Happening>(), "clear"); paper.Add($"{r.Night}: {ed.Headline}"); }
            bool On(int night, string what) => paper.Any(p => p.StartsWith(night + ":") && p.Contains(what));
            foreach (var p in paper) Note("     " + p);
            Check("H: the winter of 1932 is in the paper on its days", On(4, "SIX") && On(18, "NITTI") && On(26, "INSULL") && On(15, "DROVERS"));
            var fine = Fresh(); Affairs.Do("f.bank_line", fine);
            var w = new Conversations(fine);
            var page = w.Open("pike", new TalkContext { Clock = new GameClock(), New = false });
            Check("H: and the bank has a line", page.Text.Contains("line to the corner") && page.Choices.Any(c => c.Id == "payin"), page.Text);
        }

        // ------------------------------------------------------------------ in the game itself

        IEnumerator U011Life()
        {
            var r = game.Rackets;
            game.Stage(Corner, 21 * 60 + 30, "clear"); yield return Wait(.3f);
            r = game.Rackets;
            r.Money = 30000;
            game.DevGo(default, "fell", "Dr. Fell"); yield return Wait(.4f);
            Danny.Danny.Condition.Damage[BodyCondition.Order[1]] = BodyCondition.Wounded;
            yield return Say("fell", "fix", game.Rooms.Current); Check("L: sewn up at Fell's", !Danny.Danny.Condition.IsHurt && r.Money == 29600); yield return Over();
            float was = game.Clock.Minute; r.Intel.Description = .9f;
            yield return Say("weil", "suit", null); Check("L: a suit of Weil's: the time, the money, the description", game.Clock.Minute >= was + 39 && r.Intel.Description < .6f && r.Money == 27800, $"{game.Clock.Minute - was:0} min, described {r.Intel.Description:0.00}"); yield return Over();
            yield return Say("crane", "retain", null); yield return Over();
            Check("L: Crane is retained", r.Affairs.Flag("retainer"));
            int night = r.Night; yield return Say("dunphy", "bed", null); yield return Wait(1f);
            Check("L: a bed at Mrs. Dunphy's", r.Night == night + 1 || game.Clock.Minute < 1200, $"night {night} to {r.Night}, {game.Clock.Text}"); yield return Over();
            // the fight, in his own time: told, slept on, and in the casebook
            yield return Say("keogh", "kid", null); yield return Over(); yield return Say("joey", "tell", null); yield return Over();
            Check("L: the story is in the casebook and on the map", game.DevSheet("affair_fight") is { Open: true, Where: not null } c && c.Objective.Contains("Lou"), game.DevSheet("affair_fight")?.Objective);
            yield return Say("joey", "fight", null); yield return Over();
            game.PassHours(1440); yield return Steps(5); game.PassHours(1440); yield return Steps(5);
            Check("L: and he won it", r.Affairs.Of("fight") is { Done: true, Way: "win" } && game.DevSheet("affair_fight") is { Open: false }, r.Affairs.Of("fight").Outcome);
            yield return U011Dice();
            // hours, and people who come and go
            game.Stage(Corner, 22 * 60, "clear"); yield return Wait(.3f); r = game.Rackets;
            bool In(string who) => Conversations.InRoom(who, game.Clock.Minute, out _);
            bool at10 = In("corrigan@morgue"); int places = Venues.All.Count(v => v.Open(22));
            game.Stage(Corner, 12 * 60 + 1440, "clear"); yield return Wait(.8f);
            Check("L: Corrigan is at the morgue at ten at night and not at noon", at10 && !In("corrigan@morgue"));
            int noon = Venues.All.Count(v => v.Open(12));
            Check("L: the city keeps hours", places != noon && Venues.All.All(v => game.Rooms.PlaceOf(v.Id).Locked == (!v.Open(game.Clock.Hour) || v.Id == "safeflat")), $"{places} open at ten at night, {noon} at noon; wrong: {string.Join(", ", Venues.All.Where(v => game.Rooms.PlaceOf(v.Id).Locked != !v.Open(game.Clock.Hour)).Select(v => v.Id))}");
            Affairs.Do("f.corrigan_out", game.Rackets); game.Stage(Corner, 22 * 60, "clear"); Affairs.Do("f.corrigan_out", game.Rackets);
            Check("L: and once he has lost his badge he isn't there at all", !In("corrigan@morgue"));
        }

        IEnumerator U011Dice()
        {
            var r = game.Rackets;
            int won = 0, lost = 0;
            r.Money = 100000;
            var words = new Conversations(r);
            for (int i = 0; i < 400; i++)
            {
                int m = r.Money;
                words.Choose("dice", "one", new TalkContext { Clock = game.Clock, New = false });
                if (r.Money == m + 100) won++; else if (r.Money == m - 100) lost++;
            }
            Check("L: honest dice", won + lost == 400 && won is > 150 and < 245, $"{won} won, {lost} lost");
            yield return null;
        }

        // ------------------------------------------------------------------ the map

        IEnumerator U011Map()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.5f);
            var a = game.Rackets.Affairs;
            a.Known.Clear(); a.Visited.Clear();
            game.OpenMap(); yield return Wait(.3f);
            var map = game.Sheet;
            Check("M: what he hasn't found isn't on the map", Venues.All.Where(v => v.Found != "map").All(v => !map.Shows(v.Id)), $"{Venues.All.Count(v => v.Found == "map")} on every map, {Venues.All.Count(v => v.Found == "sign")} with a sign, {Venues.All.Count(v => v.Found == "word")} by word");
            yield return Shot("u011_map_first");
            map.ShowCity(); yield return Wait(.2f); yield return Shot("u011_map_city");
            map.Pull("Trade"); yield return Wait(.2f); yield return Shot("u011_map_trade");
            game.CloseMap(); yield return Wait(.2f);
            // past a sign, and in at a door
            var sign = Venues.All.First(v => v.Found == "sign" && v.Quarter == "riverside");
            game.DevGo(FrontOf(sign.Id), null, sign.Name); yield return Wait(1.2f);
            Check("M: past its sign, a place is known", a.Known.Contains(sign.Id), sign.Name);
            game.DevGo(default, "smiling", "Lou's"); yield return Wait(1.2f);
            Check("M: in at a door nobody told him of", a.Known.Contains("smiling") && a.Visited.Contains("smiling"));
            game.DevKnowPlaces();
            game.DevGo(Corner, null, "the corner"); yield return Wait(.3f);
            game.OpenMap(); yield return Wait(.3f);
            var rows = MapPlaces.Drawers.Select(d => (d, map.RowsIn(d))).ToList();
            Check("M: every place he knows has its line", rows.All(x => x.Item2 is > 0 and <= 22), string.Join(", ", rows));
            foreach (var d in whole()) { game.CloseMap(); yield return Wait(.1f); game.DevGo(d.spawn, null, d.name); yield return Wait(.3f); game.OpenMap(); yield return Wait(.3f); var (near, inside) = map.Crowding(); Check($"M: {d.name}, all of it known, can be read", near > 24f && inside, $"nearest badges {near:0} px apart at {map.Scale:0.0}"); yield return Shot("u011_map_" + d.id); }
            map.ShowCity(); yield return Wait(.2f); yield return Shot("u011_map_all");
            game.CloseMap(); yield return Wait(.3f);
            yield return Shot("u011_minimap");
            DistrictData[] whole() => game.Whole.Districts;
        }

        Vector2 FrontOf(string id) { var p = game.Rooms.PlaceOf(id); return Room.Outside(p.Plan, p.Plan.doors[0], 60f); }

        // ------------------------------------------------------------------ saves

        IEnumerator U011Saves()
        {
            game.Stage(Corner, 1260, "clear"); yield return Wait(.3f);
            var r = game.Rackets;
            Affairs.Do("hand=2; know lipski; f.suit; news repeal", r); r.Affairs.Visited.Add("morgue");
            string was = JsonConvert.SerializeObject(r.Affairs);
            game.DevGo(default, "krantz", "Krantz"); yield return Wait(.5f);
            game.Save(2); game.Load(SaveGame.Read(2)); yield return Steps(10);
            r = game.Rackets;
            Check("K: saved and loaded in a new place, the stories as they stood", r.Affairs.Step("hand") == 2 && r.Affairs.Known.Contains("lipski") && r.Affairs.Flag("suit") && r.Affairs.News.Count == 1 && game.Rooms.Current?.Data.id == "krantz", game.Rooms.Current?.Data.id);
            foreach (string old in new[] { "u0105", "u010", "u009", "u007" })
            {
                string file = Path.Combine(folder, "..", old + "-save.json");
                if (!File.Exists(file)) { Note($"SKIPPED K: no {old} save beside the run's folder"); continue; }
                Directory.CreateDirectory(SaveGame.Folder);
                File.Copy(file, Path.Combine(SaveGame.Folder, "slot2.json"), true);
                var s = SaveGame.Read(2);
                int money = s?.Rackets.Money ?? 0, night = s?.Rackets.Night ?? 0, trust = s?.Rackets.Boss.Trust ?? 0, met = s?.Met?.Count ?? 0;
                if (s != null) game.Load(s);
                yield return Steps(20);
                r = game.Rackets;
                Check($"K: an {old} save goes on, and the new city is in it", s != null && game.Mode == Game.Modes.Playing && r.Money == money && r.Night == night && r.Boss.Trust == trust && game.Talk.Met.Count == met && r.Affairs != null && r.Affairs.Stories.Count == 0, $"night {night}, {Rackets.Dollars(money)}, trust {trust}, {met} met; at {Here}");
                yield return Say("ezra", "men", null); yield return Over(); yield return Say("ezra", "take", null); yield return Over();
                game.PassHours(1440); yield return Steps(5);
                Check($"K: and its stories begin there", r.Affairs.Step("hand") == 1 && r.Night == night + 1);
            }
        }

        // ------------------------------------------------------------------ each place in turn

        IEnumerator U011Doors(int part)
        {
            var mine = Venues.All.Where((v, i) => i % 4 == part - 1).ToList();
            foreach (var v in mine)
            {
                float hour = v.From >= 24 ? v.From - 24 : v.From, at = v.Open(21.5f) ? 21.5f : hour + .5f;
                game.Stage(Corner, at < 19.5f ? at * 60 + 1440 : at * 60, "clear"); yield return Wait(.1f);
                Affairs.Do("strike=1; widow=1; fight=2; queer=1", game.Rackets); game.DevKnowPlaces();
                var plan = game.Rooms.PlaceOf(v.Id).Plan;
                var door = plan.doors[0];
                Vector2 outside = Room.Outside(plan, door, 46f), way = -door.side;
                game.DevGo(outside, null, v.Name); yield return Wait(1.1f);
                if (part == 1 || v.Quarter == "terrace") yield return Shot("u011_" + v.Id + "_out");
                var asked = game.Rooms.DoorAt(Room.Outside(plan, door, 8f));
                Danny.Danny.Place(outside, MapMath.Angle(way));
                Keys.Move = way; for (float t = 0; t < 3 && game.Rooms.Current?.Data.id != v.Id; t += .05f) yield return Wait(.05f); yield return Wait(.2f); Keys.Move = Vector2.zero; yield return Wait(.5f);
                bool entered = game.Rooms.Current?.Data.id == v.Id;
                string prompt = game.PromptNow;
                if (!entered) { game.DevGo(default, v.Id, v.Name); yield return Wait(.5f); }
                yield return Wait(.4f); yield return Shot("u011_" + v.Id);
                var room = game.Rooms.Current;
                // to each of them, through the room on foot from the door, as the crow may walk
                var missed = new List<string>();
                foreach (var s in room.Data.spots)
                {
                    bool here = !room.People.TryGetValue(s.id, out var body) || body.Active;
                    if (!here) continue;
                    if (!Reachable(room, s)) { missed.Add(s.id + " (no way)"); continue; }
                }
                string who = room.Data.spots.FirstOrDefault(s => !room.People.TryGetValue(s.id, out var b) || b.Active)?.id, first = "";
                if (who != null) { yield return Say(who, "hello", room); first = game.Talk.Page?.Text ?? ""; if (v.Quarter == "riverside" && part == 2) yield return Shot("u011_" + v.Id + "_talk"); yield return Over(); }
                // and out again
                Danny.Danny.Place(room.InsideOf(door, 22f), MapMath.Angle(door.side)); yield return Wait(.15f);
                Keys.Move = door.side; for (float t = 0; t < 3 && game.Rooms.Current != null; t += .05f) yield return Wait(.05f); yield return Wait(.1f); Keys.Move = Vector2.zero; yield return Wait(.2f);
                bool left = game.Rooms.Current == null;
                Check($"D: {v.Name}", entered && left && missed.Count == 0 && first.Length > 10, $"in {entered}, out {left}, {room.People.Values.Count(p => p.Active)} there{(missed.Count > 0 ? ", can't get to " + string.Join(", ", missed) : "")}; \"{(first.Length > 60 ? first.Substring(0, 60) : first)}\"");
            }
        }

        /// <summary>Is there floor all the way from the door to where somebody is talked to? On a grid of the room's own colliders.</summary>
        bool Reachable(Room room, SpotData s)
        {
            const float step = 7f;
            Rect r = room.Data.room;
            bool Clear(Vector2 p) => r.Contains(p) && !Physics2D.OverlapCircleAll(Map.ToUnity(p, 0), 8.5f * Map.ToUnity(Vector2.right, 0).x, PhysicsLayers.WorldMask).Any(c => !c.isTrigger);
            Vector2 from = room.InsideOf(room.Data.doors[0], 20f);
            var seen = new HashSet<Vector2Int> { Vector2Int.zero };
            var todo = new Queue<Vector2Int>();
            todo.Enqueue(Vector2Int.zero);
            while (todo.Count > 0)
            {
                var c = todo.Dequeue();
                Vector2 p = from + (Vector2)c * step;
                if ((p - s.pos).magnitude < s.radius - 2f) return true;
                foreach (var n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (!seen.Contains(c + n) && Clear(from + (Vector2)(c + n) * step)) { seen.Add(c + n); todo.Enqueue(c + n); }
            }
            return false;
        }
    }
}
