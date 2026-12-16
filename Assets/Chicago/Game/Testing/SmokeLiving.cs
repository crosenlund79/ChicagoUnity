using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// U004's checks, played in the built game (Chicago1932.exe -smoke folder u004): the card game's rules over many hands
    /// (no chip made or lost), a hand at the Copper Owl's table played by the keys with Space for every card player's action,
    /// a save at the table, Leo's wheel by a click, a pull at a machine, the Doc's treatment, the condition screen.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator LivingCity()
        {
            Rules();
            keys = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            game.Scripted = true;
            yield return CardGame();
            yield return Wheel();
            yield return Machine();
            yield return Doctor();
            yield return Nightlife();
            yield return CityTalk();
            yield return Speedster();
            string[] wanted = { "voice/poker/irv_greet_1", "voice/poker/red_complain_1", "voice/gaming/leo_bets", "voice/news/paper_fare_fight_goes_on",
                "voice/street/fight_fight", "voice/street/carnations_carnations_for_your_best_girl", "voice/job/pettibone_up_on_the_table_let_s_see_what_they_did_to_you_t", "fight/block", "fight/fall" };
            var missing = wanted.Where(w => game.Sounds.Clip(w) == null).ToList();
            Check("the U004 recordings are in the build", missing.Count == 0, string.Join(", ", missing));
            yield return Persistence();
            yield return LivingExtras();
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
        }

        partial void LivingMore(ref IEnumerator more);
        IEnumerator LivingExtras() { IEnumerator more = null; LivingMore(ref more); if (more != null) yield return more; }

        /// <summary>The pure rules: 300 hands of five card players, nobody's money made or lost; the hand ranks the original's tests name.</summary>
        void Rules()
        {
            Check("hand ranks", HandRank.Describe(HandRank.Score(Cards.ParseAll("As Ks Qs Js Ts 2d 3c"))) == "a royal flush"
                && HandRank.Describe(HandRank.Score(Cards.ParseAll("Ah 2d 3c 4s 5h 9d Kc"))) == "a straight, five high"
                && HandRank.Score(Cards.ParseAll("Ah Ad Kc Ks 2h 3d 9c")) > HandRank.Score(Cards.ParseAll("Ah Ad Qc Qs Kh 3d 9c")),
                HandRank.Describe(HandRank.Score(Cards.ParseAll("Ah 2d 3c 4s 5h 9d Kc"))));
            int hands = 0, showdowns = 0, sides = 0, net = 0;
            bool fine = true;
            for (int nightNo = 1; nightNo <= 12 && fine && hands < 300; nightNo++)
            {
            var night = new PokerNight();
            night.BeginNight(nightNo);
            int money = 1000;
            int before = money + night.PlayersMoney();
            night.SitDown(1000, money);
            money -= 1000;
            for (int h = 0; h < 300 && night.NextHand(); h++)
            {
                hands++;
                for (int guard = 0; night.Table.Running && guard < 200; guard++)
                {
                    if (night.AiToAct) night.AiTurn();
                    else
                    {
                        // Danny plays as the careful man plays (through the same rules)
                        var (kind, to) = PokerBrain.Decide(night.Table, night.Danny, "cautious", new Draw(h * 31 + guard));
                        if (kind == null || !night.DannyActs(kind, to)) night.DannyActs(night.Table.LegalFor(night.Danny).Check ? "check" : "fold");
                    }
                }
                if (night.Table.Running) { fine = false; Note("     a hand never ended"); break; }
                if (night.Table.Shown) showdowns++;
                if (night.Table.Results.Count > 1) sides++;
                if (money + night.PlayersMoney() + night.DannyChips != before) { fine = false; Note($"     hand {hands}: money {money + night.PlayersMoney() + night.DannyChips} != {before}"); break; }
            }
            money += night.Leave();
            if (money + night.PlayersMoney() != before) fine = false;
            net += money - 1000;
            }
            Check("many hands by the rules: no money made or lost", fine && hands >= 100, $"{hands} hands, {showdowns} showdowns, {sides} with side pots, Danny {Rackets.Dollars(net)}");
            var wheelRules = new RouletteRules();
            var r = new Roulette(wheelRules);
            bool pays = Roulette.Returns("straight:17", 100, 17) == 3600 && Roulette.Returns("split:17-20", 100, 20) == 1800 && Roulette.Returns("corner:16-17-19-20", 100, 19) == 900
                && Roulette.Returns("red", 100, 0) == 0 && Roulette.Returns("column:1", 100, 34) == 300 && Roulette.Normal("street:3-1-2") == "street:1-2-3" && !Roulette.Valid("split:3-4");
            Check("the wheel pays by the rules", pays);
            var slots = SlotRules.Machines.Select(m => new SlotMachine(m).ExpectedReturn()).ToArray();
            Check("the machines pay back less than goes in", slots.All(x => x > .6 && x < 1), string.Join(", ", slots.Select(x => x.ToString("0.000"))));
        }

        IEnumerator Nightlife()
        {
            var owl = game.Rooms.Get("copper_owl");
            game.Stage(owl.InsideOf(owl.Data.doors[0], 30f), 22 * 60 + 30, "clear");
            yield return Wait(6f);
            owl = game.Rooms.Get("copper_owl");   // Stage builds the rooms anew
            int busy = owl.Life?.Guests ?? -1;
            Check("the Owl is busy at half past ten", busy >= 4, $"{busy} guests, {owl.Life?.Dancing} dancing");
            yield return Shot("u004_owl_night");
            // the bar: a shot of rye (Dutch courage); then a free chair
            var bar = owl.Data.furniture.First(f => f.kind.EndsWith("bar_counter"));
            Vector2? at = null;
            for (int dx = -60; dx <= 60 && at == null; dx += 12)
                for (int dy = -40; dy <= 40 && at == null; dy += 10)
                {
                    Danny.Danny.Place(bar.pos + new Vector2(dx, dy), 0);
                    if (game.PromptHere.Contains("rye")) at = Danny.Danny.Pos;
                }
            long money = game.Rackets.Money;
            if (at != null) yield return Press();
            yield return Wait(.3f);
            Check("a shot of rye at the Owl's bar", at != null && game.CourageNight == game.Rackets.Night && game.Rackets.Money == money - 25, $"at {at}, paid {money - game.Rackets.Money}");
            bool sat = false;
            foreach (var chair in owl.Data.furniture.Where(f => f.kind.EndsWith("/chair") || f.kind.EndsWith("/stool")))
            {
                Danny.Danny.Place(chair.pos + new Vector2(14, 0), 0);
                if (!game.PromptHere.Contains("Sit")) continue;
                yield return Press();
                yield return Wait(.4f);
                sat = game.Sitting && Danny.Danny.Seated;
                break;
            }
            yield return Go(Vector2.left, .3f);
            Check("sits on a free chair and gets up again", sat && !game.Sitting, $"{sat}");
            game.Stage(owl.InsideOf(owl.Data.doors[0], 30f), 3 * 60 + 50, "clear");
            yield return Wait(4f);
            owl = game.Rooms.Get("copper_owl");
            int late = owl.Life?.Guests ?? -1;
            Check("and nearly empty toward four", late >= 0 && late < busy, $"{late} guests");
        }

        IEnumerator CityTalk()
        {
            // a piece of talk Augie heard: he passes it on once, told as he heard it
            game.Rackets.Rumours.Start("cards_won", "sal", game.Rackets.Night, Rackets.Dollars(4000), 4000).Known.Add("augie");
            var talk = new Conversations(game.Rackets);
            var x = new TalkContext();
            var hello = talk.Open("augie", x);
            bool offered = hello != null && hello.Choices.Any(c => c.Id == "gossip");
            var told = offered ? talk.Choose("augie", "gossip", x) : null;
            var again = talk.Open("augie", x);
            Check("Augie passes on what he heard, once", offered && told != null && told.Text.Contains("heard") && !again.Choices.Any(c => c.Id == "gossip"), told?.Text);
            var paper = game.TodaysPaper;
            Check("the evening paper has a front page", paper != null && paper.Headline.Length > 5, $"{paper?.Headline} ({(paper?.Real == true ? "from the game" : "ordinary news")})");
            // a street scene near Danny
            game.Stage(Widening.Point(2320, 470), 19 * 60, "clear");
            yield return Wait(1f);
            bool on = game.PlayScene("flowers");
            yield return Wait(2f);
            Check("a street scene plays near Danny", on && game.SceneNow == "flowers", $"at {game.SceneAt}, Danny {Danny.Pos}");
            yield return Shot("u004_street_scene");
            Danny.Danny.Place(game.SceneAt + new Vector2(30, 0), Mathf.PI);
            yield return Wait(.4f);
            int money = game.Rackets.Money = 1000;
            yield return Press();
            yield return Wait(.4f);
            bool talking = game.Talk.Going;
            yield return Answer(1);
            yield return Wait(.4f);
            Check("E talks to the flower seller, a dime buys a carnation", talking && game.Rackets.Money == money - 10 && game.Rackets.Scenes["flowers"].Outcome == "carnation", Rackets.Dollars(game.Rackets.Money));
            game.Talk.End();
        }

        /// <summary>Lefty sees Danny take his speedster: a grudge, a casebook line; brought back to the kerb, it is squared.</summary>
        IEnumerator Speedster()
        {
            var car = game.Parked.Find(c => c.Owner == "lefty");
            game.Stage(game.Lefty.Corner + new Vector2(60, 0), 21 * 60, "clear");
            yield return Wait(1f);
            car = game.Parked.Find(c => c.Owner == "lefty");
            Vector2 kerb = car.Pos;
            Danny.Danny.Place(car.Pos + new Vector2(0, -40), 0);
            yield return Wait(.3f);
            Danny.Enter(car);
            yield return Wait(1.5f);
            var m = game.Rackets.LeftyCar;
            Check("Lefty sees Danny take his car", m.Knows == "danny" && m.Grudge && game.Lefty.Brain.Grudge, $"{m.Knows}/{m.How}");
            yield return Shot("u004_speedster");
            Danny.StepOut(kerb + new Vector2(0, -60), 0);
            car.Place(kerb, car.Heading);
            yield return Wait(.8f);
            Check("back at the kerb, the grudge is squared", !m.Grudge && m.Returned, $"{m.Knows} returned {m.Returned}");
        }

        /// <summary>U004's state survives a save and a load; a save without any of it (as U003 wrote them) still loads.</summary>
        IEnumerator Persistence()
        {
            var r = game.Rackets;
            int hands = r.Gambling.Poker.Hands, told = r.GossipTold.Values.Sum(l => l.Count);
            string lefty = r.LeftyCar.Knows, flowers = r.Scenes.TryGetValue("flowers", out var f) ? f.Outcome : "";
            Danny.Danny.Condition.Hurt("left_arm", 45);
            int untreated = Danny.Danny.Condition.Untreated = 2;
            bool written = game.Save(3);
            game.ToTitle();
            yield return Wait(.5f);
            game.Load(SaveGame.Read(3));
            yield return Wait(.5f);
            r = game.Rackets;
            Check("U004's state survives a save and a load", written && r.Gambling.Poker.Hands == hands && r.GossipTold.Values.Sum(l => l.Count) == told && r.LeftyCar.Knows == lefty
                && (r.Scenes.TryGetValue("flowers", out var f2) ? f2.Outcome : "") == flowers && Danny.Danny.Condition.Untreated == untreated && Danny.Danny.Condition.Damage["left_arm"] >= 40,
                $"hands {r.Gambling.Poker.Hands}, told {told}, lefty '{r.LeftyCar.Knows}', flowers '{flowers}', untreated {Danny.Danny.Condition.Untreated}");
            // an older save: the same file with every U004 field taken out
            var path = System.IO.Path.Combine(SaveGame.Folder, "slot3.json");
            var j = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(path));
            var rk = (Newtonsoft.Json.Linq.JObject)j["Rackets"];
            foreach (var k in new[] { "Gambling", "GossipTold", "PaperNight", "Scenes", "LeftyCar" }) rk.Remove(k);
            j.Remove("Untreated");
            j.Remove("Dressed");
            System.IO.File.WriteAllText(System.IO.Path.Combine(SaveGame.Folder, "slot4.json"), j.ToString());
            var old = SaveGame.Read(4);
            game.ToTitle();
            yield return Wait(.5f);
            if (old != null) game.Load(old);
            yield return Wait(.5f);
            Check("a save from before U004 loads", old != null && game.Mode == Game.Modes.Playing && game.Rackets.Gambling != null && game.Rackets.LeftyCar.Knows == "", $"{game.Mode}");
            var spot = game.Rooms.Get("back_room").Data.spots.First(x => x.id == "poker");
            Danny.Danny.Place(spot.pos, 0);
            yield return Wait(.3f);
            yield return Press();
            yield return Wait(.4f);
            Check("and the card table opens after it", game.CardScreen.Open);
            yield return Key1(Key.Escape);
        }

        IEnumerator Key1(Key k) { yield return Type(.08f, k); }

        IEnumerator CardGame()
        {
            var spot = game.Rooms.Get("back_room").Data.spots.First(s => s.id == "poker");
            game.Stage(spot.pos, 22 * 60, "rain");
            game.Rackets.Money = 5000;
            yield return Wait(1f);
            Danny.Danny.Place(spot.pos, 0);
            yield return Wait(.4f);
            yield return Press();
            yield return Wait(.5f);
            Check("E at the card table opens it", game.CardScreen.Open, game.Rooms.Current?.Data.id);
            yield return Shot("u004_poker_buyin");
            yield return Key1(Key.Digit1);
            yield return Wait(.5f);
            Check("buying in takes the money", game.Poker.Seated && game.Rackets.Money == 4800, Rackets.Dollars(game.Rackets.Money));
            int start = game.Rackets.Money + game.Poker.DannyChips + game.Poker.PlayersMoney();
            int heldBeats = 0, spaces = 0, hands = game.Poker.Record.Hands;
            bool shotMid = false, shotEnd = false, gated = true;
            for (int i = 0; i < 400 && game.Poker.Record.Hands < hands + 3 && game.Poker.Seated; i++)
            {
                var t = game.Poker.Table;
                var pacing = game.CardScreen.Pacing;
                if (pacing.Waiting)
                {
                    // the table waits for Space: nothing moves while it is held
                    int events = t.Events.Count;
                    yield return Wait(1.2f);
                    if (t.Events.Count != events) gated = false;
                    heldBeats++;
                    if (!shotMid && pacing.Current.Kind == "action") { yield return Shot("u004_poker_action"); shotMid = true; }
                    if (!shotEnd && pacing.Current.Kind == "result" && t.Shown) { yield return Shot("u004_poker_showdown"); shotEnd = true; }
                    yield return Key1(Key.Space);
                    spaces++;
                }
                else if (t.Running && t.ToAct == game.Poker.Danny)
                {
                    // a careful man: checks, calls a small bet, folds to a big one
                    var l = t.LegalFor(game.Poker.Danny);
                    yield return Key1(l.Check || l.Call <= 4 * game.Poker.BigBlind ? Key.Digit2 : Key.Digit1);
                }
                else yield return Wait(.3f);
            }
            Check("every card player's action waits for Space", gated && heldBeats > 3, $"{heldBeats} beats held, {spaces} presses, {game.Poker.Record.Hands - hands} hands");
            int now = game.Rackets.Money + game.Poker.DannyChips + game.Poker.PlayersMoney();
            Check("the table's money adds up", now == start, $"{now} vs {start}");
            // a save at the table: the chips in front of him count as his
            int pocket = game.Rackets.Money, stack = game.Poker.StakeForSave();
            game.Save(2);
            var saved = SaveGame.Read(2);
            Check("a save at the table counts his chips", saved != null && saved.Rackets.Money == pocket + stack && game.Rackets.Money == pocket, $"{saved?.Rackets.Money} = {pocket} + {stack}");
            yield return Key1(Key.Escape);
            yield return Wait(.3f);
            if (game.CardScreen.Open) yield return Key1(Key.Y);
            yield return Wait(.5f);
            Check("Esc gets him up, with his chips", !game.CardScreen.Open && !game.Poker.Seated && game.Rackets.Money >= pocket, Rackets.Dollars(game.Rackets.Money));
        }

        IEnumerator Wheel()
        {
            var spot = game.Rooms.Get("gaming_room").Data.spots.First(s => s.id == "roulette");
            Danny.Danny.Place(spot.pos, 0);
            game.Rooms.Follow(spot.pos, true, true);
            yield return Wait(.5f);
            yield return Press();
            yield return Wait(.5f);
            Check("E at the wheel opens it", game.WheelScreen.Open);
            // wait for a round to open, then a chip on red and one on 17
            for (int i = 0; i < 80 && !(game.Wheel.Phase == RouletteTable.Phases.Open && game.Wheel.RoundTime < 2f); i++) yield return Wait(.25f);
            int before = game.Rackets.Money;
            yield return Click(game.WheelScreen.ScreenOf("red"));
            yield return Click(game.WheelScreen.ScreenOf("straight:17"));
            int down = game.Wheel.Danny.TotalStaked();
            Check("a click puts a chip down", down == 10 && game.Rackets.Money == before - 10, $"{Rackets.Dollars(down)} down, {Rackets.Dollars(game.Rackets.Money)}");
            yield return Shot("u004_roulette_bets");
            for (int i = 0; i < 120 && game.Wheel.Phase != RouletteTable.Phases.Result; i++) yield return Wait(.25f);
            yield return Wait(.5f);
            yield return Shot("u004_roulette_result");
            int n = game.Wheel.Number;
            int expect = before - 10 + Roulette.Returns("red", 5, n) + Roulette.Returns("straight:17", 5, n);
            Check("the wheel pays by its number", game.Rackets.Money == expect, $"{n}: {Rackets.Dollars(game.Rackets.Money)}, expected {Rackets.Dollars(expect)}");
            yield return Key1(Key.Escape);
            Check("Esc steps away", !game.WheelScreen.Open);
        }

        IEnumerator Machine()
        {
            var spot = game.Rooms.Get("gaming_room").Data.spots.First(s => s.id == "slot_1");
            Danny.Danny.Place(spot.pos, 0);
            yield return Wait(.4f);
            yield return Press();
            yield return Wait(.4f);
            Check("E at a machine opens it", game.SlotScreen.Open);
            var m = game.Machines[1];
            int before = game.Rackets.Money, pulls = m.Pulls;
            yield return Key1(Key.Space);
            yield return Wait(.6f);
            yield return Shot("u004_slots_spinning");
            yield return Wait(2.5f);
            Check("a pull takes the stake and pays by the paytable", m.Pulls == pulls + 1 && !m.Pending && game.Rackets.Money == before - m.Stake + m.Win, $"{string.Join(" ", m.Line())}: {Rackets.Dollars(game.Rackets.Money)}");
            yield return Shot("u004_slots_stopped");
            yield return Key1(Key.Escape);
        }

        IEnumerator Doctor()
        {
            var vet = game.Rooms.Get("vet").Data.spots.First(s => s.id == "pettibone");
            game.Stage(vet.pos, 22 * 60, "clear");
            Danny.Danny.Condition.Hurt("left_leg", 55);
            Danny.Danny.Condition.Hurt("right_arm", 20);
            game.Rackets.Money = 3000;
            yield return Wait(.6f);
            Danny.Danny.Place(vet.pos, 0);
            yield return Wait(.3f);
            yield return Key1(Key.C);
            yield return Wait(.3f);
            Check("C shows his condition", game.ConditionOpen && Time.timeScale == 0);
            yield return Shot("u004_condition");
            yield return Key1(Key.C);
            yield return Wait(.2f);
            int price = Danny.Danny.Condition.TreatmentPrice(), worst = Danny.Danny.Condition.WorstPrice();
            yield return Press();
            yield return Wait(.4f);
            yield return Shot("u004_doc");
            yield return Answer(2);   // just the worst of it
            yield return Wait(.4f);
            Check("the Doc closes the wounds for less", Danny.Danny.Condition.Worst == BodyCondition.Hurt1 && game.Rackets.Money == 3000 - worst, $"{Rackets.Dollars(worst)} of {Rackets.Dollars(price)}, worst {Danny.Danny.Condition.Worst}");
            game.Talk.End();
            yield return Wait(.3f);
            yield return Press();
            yield return Wait(.3f);
            int rest = Danny.Danny.Condition.TreatmentPrice();
            yield return Answer(1);
            yield return Wait(.3f);
            Check("then all of it", !Danny.Danny.Condition.IsHurt && game.Rackets.Money == 3000 - worst - rest, Rackets.Dollars(game.Rackets.Money));
            game.Talk.End();
            // a wound left a night goes bad
            var b = new BodyCondition();
            b.Hurt("torso", 45);
            b.Hurt("left_arm", 10);
            var worse = b.Rest();
            Check("sleep heals grazes, not wounds", b.Damage["left_arm"] == 0 && b.Damage["torso"] == 53 && b.Untreated == 1 && worse.Count == 1, $"{b.Damage["torso"]}");
        }
    }
}
