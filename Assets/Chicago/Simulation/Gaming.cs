using System;
using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>The original's RouletteRules (default_roulette.tres): the chips Leo sells, the limits in cents, and a round's timing.</summary>
    public class RouletteRules
    {
        public int[] Chips = { 5, 10, 25, 100, 500 };
        public int MinBet = 5, MaxStraight = 500, MaxInside = 1000, MaxOutside = 5000, MaxTotal = 10000;
        public float OpenSeconds = 5f, BallSeconds = 5f, DropSeconds = 3.6f, ResultSeconds = 4f, GraceSeconds = 2.5f, MaxExtension = 6f, LastCallSeconds = 2.5f;
        public static readonly (string id, string name, float betting, float result)[] Paces = { ("quick", "Quick", .5f, .6f), ("normal", "Normal", 1f, 1f), ("relaxed", "Relaxed", 1.6f, 1.375f) };

        public string LimitsText() =>
            $"Table limits:  {Rackets.Dollars(MinBet)} to {Rackets.Dollars(MaxStraight)} on a number  -  {Rackets.Dollars(MaxInside)} other inside bets  -  {Rackets.Dollars(MaxOutside)} outside bets  -  {Rackets.Dollars(MaxTotal)} a spin";
    }

    /// <summary>
    /// The original's Roulette: single-zero European roulette by the standard rules, and Danny's chips on the layout for one
    /// round. Inside bets: a number (35 to 1), a split (17), a street (11; also 0-1-2 and 0-2-3), a corner (8; also 0-1-2-3),
    /// a line of six (5). Outside: red or black, odd or even, 1-18 or 19-36 (1 to 1), a dozen or a column (2 to 1). The zero
    /// loses every outside bet. A chip is taken from Danny as it goes down; the number is drawn fairly once; settling pays once.
    /// </summary>
    public class Roulette
    {
        public enum Phases { Betting, Spinning, Settled }

        public static readonly int[] Wheel = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
        public static readonly HashSet<int> Reds = new() { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        static readonly Dictionary<string, int> PaysTo = new() { ["straight"] = 35, ["split"] = 17, ["street"] = 11, ["corner"] = 8, ["line"] = 5, ["dozen"] = 2, ["column"] = 2, ["red"] = 1, ["black"] = 1, ["odd"] = 1, ["even"] = 1, ["low"] = 1, ["high"] = 1 };
        public static readonly string[] Inside = { "straight", "split", "street", "corner", "line" };
        static readonly Dictionary<string, string> OutsideWords = new() { ["red"] = "Red", ["black"] = "Black", ["odd"] = "Odd", ["even"] = "Even", ["low"] = "1-18", ["high"] = "19-36" };

        public RouletteRules Rules;
        public Phases Phase = Phases.Betting;
        public Dictionary<string, int> Bets = new();
        public int Result = -1, Paid, Staked, Spins;
        public List<int> History = new();
        public Dictionary<string, int> LastBets = new();

        public Roulette(RouletteRules rules) { Rules = rules ?? new RouletteRules(); }

        public static string Colour(int n) => n == 0 ? "green" : Reds.Contains(n) ? "red" : "black";
        public static string KindOf(string key) => key.Split(':')[0];

        public static List<int> Covers(string key)
        {
            string kind = KindOf(key);
            var o = new List<int>();
            switch (kind)
            {
                case "red": case "black": case "odd": case "even": case "low": case "high":
                    if (key != kind) return o;
                    for (int n = 1; n <= 36; n++)
                        if (kind switch { "red" => Reds.Contains(n), "black" => !Reds.Contains(n), "odd" => n % 2 == 1, "even" => n % 2 == 0, "low" => n <= 18, _ => n >= 19 }) o.Add(n);
                    return o;
                case "dozen": case "column":
                    var parts = key.Split(':');
                    if (parts.Length != 2 || !int.TryParse(parts[1], out int k) || k < 1 || k > 3) return o;
                    for (int n = 1; n <= 36; n++) if ((kind == "dozen" && (n - 1) / 12 + 1 == k) || (kind == "column" && (n - 1) % 3 + 1 == k)) o.Add(n);
                    return o;
            }
            if (!Inside.Contains(kind)) return o;
            var p = key.Split(':');
            if (p.Length != 2) return o;
            var nums = new List<int>();
            foreach (var part in p[1].Split('-')) { if (!int.TryParse(part, out int x)) return o; nums.Add(x); }
            nums.Sort();
            return ShapeOk(kind, nums) ? nums : o;
        }

        static bool ShapeOk(string kind, List<int> n)
        {
            if (n.Any(x => x < 0 || x > 36)) return false;
            for (int i = 1; i < n.Count; i++) if (n[i] == n[i - 1]) return false;
            switch (kind)
            {
                case "straight": return n.Count == 1;
                case "split":
                    if (n.Count != 2) return false;
                    if (n[0] == 0) return n[1] <= 3;
                    return (n[1] == n[0] + 1 && n[0] % 3 != 0) || n[1] == n[0] + 3;
                case "street":
                    if (n.Count != 3) return false;
                    if (n.SequenceEqual(new[] { 0, 1, 2 }) || n.SequenceEqual(new[] { 0, 2, 3 })) return true;
                    return n[0] >= 1 && n[0] % 3 == 1 && n[1] == n[0] + 1 && n[2] == n[0] + 2;
                case "corner":
                    if (n.Count != 4) return false;
                    if (n.SequenceEqual(new[] { 0, 1, 2, 3 })) return true;
                    return n[0] >= 1 && n[0] % 3 != 0 && n[0] <= 32 && n.SequenceEqual(new[] { n[0], n[0] + 1, n[0] + 3, n[0] + 4 });
                case "line":
                    if (n.Count != 6 || n[0] < 1 || n[0] % 3 != 1 || n[0] > 31) return false;
                    for (int i = 0; i < 6; i++) if (n[i] != n[0] + i) return false;
                    return true;
            }
            return false;
        }

        public static bool Valid(string key) => Covers(key).Count > 0;
        public static string Normal(string key)
        {
            if (!Valid(key)) return "";
            string kind = KindOf(key);
            return Inside.Contains(kind) ? $"{kind}:{string.Join("-", Covers(key))}" : key;
        }
        public static int Pays(string key) => PaysTo.TryGetValue(KindOf(key), out int p) ? p : 0;
        public static bool Wins(string key, int number) => Covers(key).Contains(number);
        public static int Returns(string key, int stake, int number) => Wins(key, number) ? stake * (Pays(key) + 1) : 0;

        public static string Words(string key)
        {
            string kind = KindOf(key);
            if (OutsideWords.TryGetValue(kind, out var w)) return w;
            string nth = key.Contains(':') && int.TryParse(key.Split(':')[1], out int k) && k is >= 1 and <= 3 ? new[] { "", "1st", "2nd", "3rd" }[k] : "";
            if (kind == "dozen") return $"{nth} dozen";
            if (kind == "column") return $"{nth} column";
            if (kind == "straight") return $"Number {Covers(key)[0]}";
            string nums = string.Join("-", Covers(key));
            return $"{char.ToUpperInvariant(kind[0])}{kind.Substring(1)} {nums}";
        }

        public int Limit(string key)
        {
            string kind = KindOf(key);
            return kind == "straight" ? Rules.MaxStraight : Inside.Contains(kind) ? Rules.MaxInside : Rules.MaxOutside;
        }

        public int TotalStaked() => Bets.Values.Sum();

        public string Refuse(string key, int chip, int money)
        {
            if (Phase != Phases.Betting) return "No more bets.";
            if (!Rules.Chips.Contains(chip)) return "The croupier doesn't sell that chip.";
            string k = Normal(key);
            if (k == "") return "That's not a bet on this table.";
            if (chip > money) return "You haven't the money for that chip.";
            if ((Bets.TryGetValue(k, out int b) ? b : 0) + chip > Limit(k)) return $"The table takes no more than {Rackets.Dollars(Limit(k))} on that.";
            if (TotalStaked() + chip > Rules.MaxTotal) return $"The table takes no more than {Rackets.Dollars(Rules.MaxTotal)} a spin.";
            return "";
        }

        public int Place(string key, int chip, int money)
        {
            if (Refuse(key, chip, money) != "") return 0;
            string k = Normal(key);
            Bets[k] = (Bets.TryGetValue(k, out int b) ? b : 0) + chip;
            return chip;
        }

        public int Remove(string key, int chip)
        {
            string k = Normal(key);
            if (Phase != Phases.Betting || k == "" || !Bets.ContainsKey(k)) return 0;
            int back = Math.Min(chip, Bets[k]);
            Bets[k] -= back;
            if (Bets[k] <= 0) Bets.Remove(k);
            return back;
        }

        public int Clear()
        {
            if (Phase != Phases.Betting) return 0;
            int back = TotalStaked();
            Bets.Clear();
            return back;
        }

        /// <summary>The croupier has called no more bets with `number` drawn: Danny's chips, if any, ride on it.</summary>
        public bool CloseWith(int number)
        {
            if (Phase != Phases.Betting || Bets.Count == 0) return false;
            // a chip under the table's least is handed back, not played
            foreach (var k in Bets.Keys.ToList()) if (Bets[k] < Rules.MinBet) Bets.Remove(k);
            if (Bets.Count == 0) return false;
            Result = number;
            Staked = TotalStaked();
            LastBets = new Dictionary<string, int>(Bets);
            Spins++;
            Phase = Phases.Spinning;
            return true;
        }

        public void Note(int number)
        {
            History.Insert(0, number);
            if (History.Count > 12) History.RemoveAt(12);
        }

        public int Settle()
        {
            if (Phase != Phases.Spinning) return 0;
            Paid = Bets.Sum(b => Returns(b.Key, b.Value, Result));
            Phase = Phases.Settled;
            Note(Result);
            return Paid;
        }

        public List<string> WinningBets() => Result < 0 ? new List<string>() : Bets.Keys.Where(k => Wins(k, Result)).ToList();

        public int Repeat(int money)
        {
            if (Phase != Phases.Betting || Bets.Count > 0 || LastBets.Count == 0) return 0;
            int total = LastBets.Values.Sum();
            if (total > money || total > Rules.MaxTotal) return 0;
            Bets = new Dictionary<string, int>(LastBets);
            return total;
        }

        public void NewRound()
        {
            if (Phase == Phases.Spinning) return;
            if (Phase == Phases.Betting && Bets.Count > 0) return;
            Bets.Clear();
            Result = -1;
            Paid = Staked = 0;
            Phase = Phases.Betting;
        }

        /// <summary>What a save counts on top of Danny's pocket: chips down before the call come back; a drawn number counts as settled.</summary>
        public int ForSave() => Phase switch
        {
            Phases.Betting => TotalStaked(),
            Phases.Spinning => Bets.Sum(b => Returns(b.Key, b.Value, Result)),
            _ => 0
        };

        public int WalkAway()
        {
            int back = Phase == Phases.Betting ? Clear() : Phase == Phases.Spinning ? Settle() : 0;
            NewRound();
            return back;
        }

        public static int PocketIndex(int number) => Array.IndexOf(Wheel, number);
    }

    /// <summary>The gaming room's regulars (the original's Patrons, fictional): their game, their way of playing it, their purse and their words.</summary>
    public static class Patrons
    {
        public class Regular { public string Id, Name, Look, Game, Style; public int Purse; public int[] Lucky; public string[] Win, BigWin, Lose; public string Colour; }

        public static readonly Dictionary<string, Regular> Roster = new()
        {
            ["edna"] = new() { Id = "edna", Name = "Mrs. Halloway", Look = "characters/lady", Game = "wheel", Style = "cautious", Purse = 300, Colour = "b57fc4", Lucky = new int[0],
                Win = new[] { "Oh! How lovely.", "There, you see? Patience.", "Red never lets me down." }, BigWin = new[] { "Goodness gracious!" }, Lose = new[] { "Oh, bother.", "Next time, Edna.", "Well, I never." } },
            ["stan"] = new() { Id = "stan", Name = "Big Stan", Look = "characters/patron_man", Game = "wheel", Style = "plunger", Purse = 900, Colour = "d98a3a", Lucky = new[] { 17, 32 },
                Win = new[] { "Hah! Pay the man!", "That's how it's done!", "Leo, you beauty." }, BigWin = new[] { "SEVENTEEN! What did I tell ya!", "Read 'em and weep!" }, Lose = new[] { "Ahh, nuts.", "Spin it again, Leo.", "Wheel's got it in for me." } },
            ["bertie"] = new() { Id = "bertie", Name = "Bertie Sloane", Look = "characters/clerk", Game = "wheel", Style = "numbers", Purse = 400, Colour = "4fa39a", Lucky = new[] { 7, 11, 23, 29 },
                Win = new[] { "Hm. As predicted.", "The system holds." }, BigWin = new[] { "Twenty-three. Written down, you see." }, Lose = new[] { "Noted.", "A statistical blip." } },
            ["dolly"] = new() { Id = "dolly", Name = "Dolly Crane", Look = "characters/patron_woman", Game = "slots", Style = "cautious", Purse = 250, Colour = "c95d6f", Lucky = new int[0],
                Win = new[] { "Jackpot, baby!", "Come to Dolly!" }, BigWin = new[] { "Ring that bell!" }, Lose = new[] { "Cheap tin owl.", "One more nickel." } },
            ["mick"] = new() { Id = "mick", Name = "Mick Tierney", Look = "characters/worker", Game = "slots", Style = "plunger", Purse = 350, Colour = "7f8fb8", Lucky = new int[0],
                Win = new[] { "Huh.", "About time." }, BigWin = new[] { "Well, would you look at that." }, Lose = new[] { "Figures.", "Rigged, I tell ya. Ain't it, though." } },
        };

        /// <summary>What two regulars say to each other now and then (the original's CHATTER).</summary>
        public static readonly (string a, string b, string line, string answer)[] Chatter =
        {
            ("stan", "edna", "Red again, Mrs. H?", "Always, Stanley. It's a sensible colour."),
            ("edna", "bertie", "Any luck with your system, Mr. Sloane?", "Luck has nothing to do with it, madam."),
            ("stan", "bertie", "Bertie, you ever actually win?", "Tuesday. Twice."),
            ("dolly", "mick", "That Star's paying better than my Owl.", "It ain't. You just play it worse."),
            ("mick", "stan", "Leo's spinning cold tonight.", "Cold for you, maybe."),
            ("dolly", "edna", "Isn't that a darling hat.", "Why, thank you, dear. Marshall Field's."),
            ("bertie", "dolly", "The machines return eighty-five cents on the dollar, you know.", "And the other fifteen buys me fun."),
            ("edna", "stan", "Mind your elbows, Stanley.", "Sorry, sorry. Big man, small room."),
        };

        public static string NameOf(string id) => Roster.TryGetValue(id, out var r) ? r.Name : "";
    }

    /// <summary>
    /// The original's RouletteTable and RoulettePatrons in one: Leo runs the wheel round after round whether or not Danny
    /// plays - bets open while the head turns, the ball sent round with bets still open, the call (later while Danny is still
    /// busy at the layout, never more than MaxExtension later), the number drawn fairly at the call, the drop, the rest, the
    /// pay-out, and the next round. The regulars at the rail put down their own colour chips from their own purses.
    /// </summary>
    public class RouletteTable
    {
        public enum Phases { Open, Ball, Drop, Result, Closed }
        public class Event { public string Kind, Id, Key; public int Number = -1, Paid, Cents; public bool Played; public List<(string id, int staked, int paid)> Others; }

        static readonly Dictionary<string, (float play, int[] bets, int[] chips, string[] keys)> Styles = new()
        {
            ["cautious"] = (.7f, new[] { 1, 2 }, new[] { 5, 10 }, new[] { "red", "black", "odd", "even", "low", "high", "dozen:1", "dozen:2", "dozen:3" }),
            ["numbers"] = (.8f, new[] { 1, 3 }, new[] { 5, 10 }, new string[0]),
            ["plunger"] = (.85f, new[] { 1, 2 }, new[] { 25, 100 }, new[] { "column:1", "column:2", "column:3", "dozen:1", "dozen:2", "dozen:3", "red", "black" }),
        };

        public RouletteRules Rules;
        public Roulette Danny;
        public Phases Phase = Phases.Open;
        public float RoundTime;
        public int Rounds, Number = -1;
        public float ChangedAt = -1f;
        public bool Closing, DannyIn;
        public string Pace = "normal", PaceAsked = "normal";
        bool calledLast;
        readonly Draw draw, theirs;
        /// <summary>The regulars at the rail: purse tonight; their chips on the layout this round.</summary>
        public readonly Dictionary<string, int> Purses = new();
        public readonly HashSet<string> AtRail = new();
        public readonly Dictionary<string, Dictionary<string, int>> TheirBets = new();
        readonly List<(float at, string id, string key, int cents)> planned = new();

        public RouletteTable(RouletteRules rules, Roulette danny, int seed)
        {
            Rules = rules;
            Danny = danny;
            draw = new Draw(seed);
            theirs = new Draw(seed ^ 0x5bd1e995);
            Open();
        }

        (float betting, float result) PaceOf(string p) { foreach (var x in RouletteRules.Paces) if (x.id == p) return (x.betting, x.result); return (1, 1); }
        public float OpenSeconds => Rules.OpenSeconds * PaceOf(Pace).betting;
        public float BallSeconds => Rules.BallSeconds * PaceOf(Pace).betting;
        public float ResultSeconds => Rules.ResultSeconds * PaceOf(Pace).result;
        public float UsualClose => OpenSeconds + BallSeconds;
        public bool BettingOpen => Phase is Phases.Open or Phases.Ball;
        public float CloseTime => ChangedAt < 0 ? UsualClose : Math.Clamp(ChangedAt + Rules.GraceSeconds, UsualClose, UsualClose + Rules.MaxExtension);
        public float SecondsToClose => BettingOpen ? Math.Max(0, CloseTime - RoundTime) : 0;
        public void Touch() { if (BettingOpen) ChangedAt = RoundTime; }
        public void Left() => ChangedAt = -1f;

        public void SetPace(string p)
        {
            if (RouletteRules.Paces.All(x => x.id != p)) return;
            PaceAsked = p;
            if (Phase == Phases.Open && RoundTime == 0) Pace = p;
        }

        public void Seat(string id)
        {
            if (!Patrons.Roster.TryGetValue(id, out var r)) return;
            if (!Purses.ContainsKey(id)) Purses[id] = r.Purse;
            AtRail.Add(id);
        }

        public void Unseat(string id)
        {
            if (!AtRail.Remove(id)) return;
            if (TheirBets.TryGetValue(id, out var mine) && BettingOpen) { Purses[id] += mine.Values.Sum(); TheirBets.Remove(id); }
            planned.RemoveAll(p => p.id == id);
        }

        float NextBoundary() => Phase switch
        {
            Phases.Open => OpenSeconds,
            Phases.Ball => CloseTime,
            Phases.Drop => CloseTime + Rules.DropSeconds,
            Phases.Result => CloseTime + Rules.DropSeconds + ResultSeconds,
            _ => float.PositiveInfinity
        };

        public List<Event> Advance(float dt)
        {
            var o = new List<Event>();
            float left = Math.Max(dt, 0);
            for (int guard = 0; left > 0 && guard < 32; guard++)
            {
                if (Phase == Phases.Closed) break;
                float toNext = NextBoundary() - RoundTime;
                if (toNext > left) { RoundTime += left; Others(o); LastCall(o); break; }
                RoundTime += toNext;
                left -= toNext;
                Others(o);
                LastCall(o);
                Cross(o);
            }
            return o;
        }

        void LastCall(List<Event> o)
        {
            if (Phase == Phases.Ball && !calledLast && RoundTime >= CloseTime - Rules.LastCallSeconds) { calledLast = true; o.Add(new Event { Kind = "last_call" }); }
        }

        void Others(List<Event> o)
        {
            if (!BettingOpen) { planned.Clear(); return; }
            while (planned.Count > 0 && planned[0].at <= RoundTime)
            {
                var p = planned[0];
                planned.RemoveAt(0);
                if (!AtRail.Contains(p.id) || p.cents > Purses[p.id]) continue;
                if (!TheirBets.TryGetValue(p.id, out var mine)) TheirBets[p.id] = mine = new Dictionary<string, int>();
                Purses[p.id] -= p.cents;
                mine[p.key] = (mine.TryGetValue(p.key, out int c) ? c : 0) + p.cents;
                o.Add(new Event { Kind = "patron_bet", Id = p.id, Key = p.key, Cents = p.cents });
            }
        }

        void Cross(List<Event> o)
        {
            switch (Phase)
            {
                case Phases.Open:
                    Phase = Phases.Ball;
                    o.Add(new Event { Kind = "ball" });
                    break;
                case Phases.Ball:
                    Number = draw.Range(0, 36);   // no more bets: the number is drawn now, once, fairly
                    DannyIn = Danny.CloseWith(Number);
                    planned.Clear();
                    Phase = Phases.Drop;
                    o.Add(new Event { Kind = "no_more_bets", Number = Number });
                    break;
                case Phases.Drop:
                    Phase = Phases.Result;
                    bool played = Danny.Phase == Roulette.Phases.Spinning;
                    int paid = played ? Danny.Settle() : 0;
                    if (!played) Danny.Note(Number);
                    var others = new List<(string, int, int)>();
                    foreach (var (id, mine) in TheirBets)
                    {
                        int staked = mine.Values.Sum(), back = mine.Sum(b => Roulette.Returns(b.Key, b.Value, Number));
                        Purses[id] += back;
                        others.Add((id, staked, back));
                    }
                    TheirBets.Clear();
                    o.Add(new Event { Kind = "rest", Number = Number, Paid = paid, Played = played, Others = others });
                    break;
                case Phases.Result:
                    Danny.NewRound();
                    o.Add(new Event { Kind = "round_over" });
                    if (Closing) { Phase = Phases.Closed; o.Add(new Event { Kind = "closed" }); }
                    else { Open(); o.Add(new Event { Kind = "open" }); }
                    break;
            }
        }

        void Open()
        {
            Phase = Phases.Open;
            Pace = PaceAsked;
            RoundTime = 0;
            Number = -1;
            ChangedAt = -1f;
            DannyIn = false;
            calledLast = false;
            Rounds++;
            TheirBets.Clear();
            planned.Clear();
            foreach (var id in AtRail)
            {
                var r = Patrons.Roster[id];
                var st = Styles[r.Style];
                if (theirs.Float() > st.play) continue;
                int n = theirs.Range(st.bets[0], st.bets[1]), purse = Purses[id];
                for (int i = 0; i < n; i++)
                {
                    int chip = st.chips[theirs.Range(0, st.chips.Length - 1)];
                    if (chip > purse) chip = st.chips[0];
                    if (chip > purse) break;
                    purse -= chip;
                    planned.Add((theirs.Range(.8f, Math.Max(1f, UsualClose - 1.2f)), id, Pick(r, st.keys), chip));
                }
            }
            planned.Sort((a, b) => a.at.CompareTo(b.at));
        }

        string Pick(Patrons.Regular r, string[] keys)
        {
            if (r.Style == "numbers" || (r.Style == "plunger" && theirs.Float() < .3f))
            {
                int n = r.Lucky.Length > 0 ? r.Lucky[theirs.Range(0, r.Lucky.Length - 1)] : theirs.Range(0, 36);
                if (r.Style == "numbers" && theirs.Float() < .35f && n is >= 1 and <= 33) return Roulette.Normal($"split:{n}-{n + 3}");
                return $"straight:{n}";
            }
            return keys[theirs.Range(0, keys.Length - 1)];
        }

        /// <summary>Danny walks away, or the room closes: what is owed to him (chips not called come back; a drawn number is settled).</summary>
        public int Halt()
        {
            int back = Phase != Phases.Closed ? Danny.WalkAway() : 0;
            foreach (var (id, mine) in TheirBets) Purses[id] += Phase == Phases.Drop ? mine.Sum(b => Roulette.Returns(b.Key, b.Value, Number)) : mine.Values.Sum();
            TheirBets.Clear();
            Phase = Phases.Closed;
            return back;
        }

        public void BeginNight()
        {
            Closing = false;
            Danny.WalkAway();
            Purses.Clear();
            AtRail.Clear();
            Open();
        }
    }

    /// <summary>One of the gaming room's machines (the original's SlotRules: slot_owl, slot_bell, slot_star).</summary>
    public class SlotRules
    {
        public string Title;
        public int Coin;
        public string[][] Strips;
        public (int coins, string[] line)[] Pays;
        public int[] Stakes = { 1, 2, 5 };
        public float[] StopTimes = { 1.1f, 1.6f, 2.15f };

        static string[] S(string s) => s.Split(' ');
        static (int, string[]) L(int coins, string line) => (coins, S(line));

        public static readonly SlotRules[] Machines =
        {
            new()
            {
                Title = "The Owl", Coin = 5,
                Strips = new[]
                {
                    S("cherry lemon orange plum bell cherry orange bar lemon plum cherry orange bell seven plum lemon orange cherry bell bar"),
                    S("orange cherry lemon bell plum lemon cherry bar orange plum lemon bell cherry seven orange plum lemon cherry bell bar"),
                    S("lemon orange plum bell lemon cherry orange bar lemon plum bell orange lemon seven plum lemon cherry orange bell bar")
                },
                Pays = new[] { L(30, "bar bar bar"), L(18, "seven seven seven"), L(9, "bell bell bell"), L(7, "plum plum plum"), L(6, "orange orange orange"), L(8, "cherry cherry cherry"), L(5, "cherry cherry *"), L(3, "cherry * *") }
            },
            new()
            {
                Title = "The Bell", Coin = 5,
                Strips = new[]
                {
                    S("bell lemon orange cherry plum bell orange bar lemon plum cherry orange bell lemon plum cherry orange bell seven bar"),
                    S("orange bell lemon plum cherry lemon bell bar orange plum lemon bell cherry orange seven plum lemon bell cherry lemon"),
                    S("lemon bell plum orange lemon cherry bell bar lemon plum orange lemon bell seven plum lemon orange bell lemon bar")
                },
                Pays = new[] { L(32, "bar bar bar"), L(20, "seven seven seven"), L(9, "bell bell bell"), L(8, "plum plum plum"), L(6, "orange orange orange"), L(10, "cherry cherry cherry"), L(5, "cherry cherry *"), L(4, "cherry * *") }
            },
            new()
            {
                Title = "The Star", Coin = 10,
                Strips = new[]
                {
                    S("cherry lemon seven plum bell cherry orange bar lemon plum cherry orange bell seven plum lemon orange cherry bell bar"),
                    S("orange cherry lemon bell plum seven cherry bar orange plum lemon bell cherry seven orange plum lemon lemon bell bar"),
                    S("lemon orange plum bell lemon seven orange bar lemon plum bell orange lemon seven plum lemon cherry orange bell bar")
                },
                Pays = new[] { L(32, "seven seven seven"), L(20, "bar bar bar"), L(8, "bell bell bell"), L(7, "plum plum plum"), L(5, "orange orange orange"), L(8, "cherry cherry cherry"), L(5, "cherry cherry *"), L(3, "cherry * *") }
            },
        };
    }

    /// <summary>
    /// The original's SlotMachine: a pull takes the stake, each reel's stop is drawn fairly (nothing else counts), the line
    /// pays by the paytable once the reels have stopped. Hold-and-respin as the original's M015 rule: every full spin that
    /// pays nothing lights the HOLD lamps; Danny may hold one or two reels for the next pull at the same stake; the pull after
    /// a held one is always a full spin.
    /// </summary>
    public class SlotMachine
    {
        public class State { public int[] Stops = new int[3]; public int Stake; public bool HoldOffered, Respin; public bool[] Held = new bool[3]; }

        public SlotRules Rules;
        public int[] Stops = new int[3];
        public int Win, Pulls, PaidTotal, TakenTotal, Stake;
        public bool Pending, HoldOffered, Respin;
        public bool[] Held = new bool[3], SpunHeld = new bool[3];

        public SlotMachine(SlotRules rules) { Rules = rules; Stake = rules.Coin * rules.Stakes[0]; }

        public string Symbol(int reel, int stop) { var s = Rules.Strips[reel]; return s[((stop % s.Length) + s.Length) % s.Length]; }
        public string[] Line() => new[] { Symbol(0, Stops[0]), Symbol(1, Stops[1]), Symbol(2, Stops[2]) };

        public static int PayLine(SlotRules r, string[] symbols)
        {
            for (int k = 0; k < r.Pays.Length; k++)
            {
                bool ok = true;
                for (int i = 0; i < 3; i++) if (r.Pays[k].line[i] != "*" && r.Pays[k].line[i] != symbols[i]) { ok = false; break; }
                if (ok) return k;
            }
            return -1;
        }
        public static int CoinsFor(SlotRules r, string[] symbols) { int k = PayLine(r, symbols); return k < 0 ? 0 : r.Pays[k].coins; }

        public string CannotPull(int money) => Pending ? "The reels are still turning." : money < Stake ? $"You haven't {(Stake == 5 ? "a nickel" : Stake == 10 ? "a dime" : Rackets.Dollars(Stake))} for the slot." : "";
        public int HeldCount => Held.Count(h => h);

        public string CannotHold(int reel)
        {
            if (Pending) return "The reels are still turning.";
            if (!HoldOffered) return Respin ? "Holds are off: this pull spins all three." : "The HOLD lamps aren't lit.";
            if (reel < 0 || reel > 2) return "There's no such reel.";
            if (!Held[reel] && HeldCount >= 2) return "Two reels at most - one has to spin.";
            return "";
        }

        public string ToggleHold(int reel) { string why = CannotHold(reel); if (why == "") Held[reel] = !Held[reel]; return why; }
        public List<int> StakeChoices() => Rules.Stakes.Select(k => Rules.Coin * k).ToList();

        public string SetStake(int cents)
        {
            if (Pending) return "Not while the reels are turning.";
            if (!StakeChoices().Contains(cents)) return "The machine doesn't take that.";
            if (cents != Stake && HoldOffered) Release();
            Stake = cents;
            return "";
        }

        void Release() { HoldOffered = false; Held = new bool[3]; }

        public int Pull(int money, int seed)
        {
            if (CannotPull(money) != "") return 0;
            var d = new Draw(seed);
            bool holding = HoldOffered && HeldCount is >= 1 and <= 2;
            for (int r = 0; r < 3; r++)
            {
                int drawn = d.Range(0, Rules.Strips[r].Length - 1);
                if (!(holding && Held[r])) Stops[r] = drawn;
            }
            Respin = holding;
            SpunHeld = holding ? (bool[])Held.Clone() : new bool[3];
            Release();
            Win = CoinsFor(Rules, Line()) * Stake;
            Pending = true;
            Pulls++;
            TakenTotal += Stake;
            return Stake;
        }

        public int Collect()
        {
            if (!Pending) return 0;
            Pending = false;
            PaidTotal += Win;
            HoldOffered = !Respin && Win == 0;
            return Win;
        }

        public int ForSave() => Pending ? Win : 0;
        public int WalkAway() => Collect();

        public State Save()
        {
            bool lit = Pending ? !Respin && Win == 0 : HoldOffered;
            return new State { Stops = (int[])Stops.Clone(), Stake = Stake, HoldOffered = lit, Held = lit && !Pending ? (bool[])Held.Clone() : new bool[3], Respin = Respin };
        }

        public void Restore(State s)
        {
            if (s == null) return;
            for (int r = 0; r < 3 && r < s.Stops.Length; r++) Stops[r] = ((s.Stops[r] % Rules.Strips[r].Length) + Rules.Strips[r].Length) % Rules.Strips[r].Length;
            Stake = StakeChoices().Contains(s.Stake) ? s.Stake : StakeChoices()[0];
            Respin = s.Respin;
            HoldOffered = s.HoldOffered && CoinsFor(Rules, Line()) == 0 && !Respin;
            Held = new bool[3];
            if (HoldOffered && s.Held != null) for (int r = 0; r < 3 && r < s.Held.Length; r++) Held[r] = s.Held[r];
            if (HeldCount > 2) Held = new bool[3];
            Pending = false;
            Win = 0;
        }

        /// <summary>The exact share of what goes in that comes back (from the strips and the paytable alone).</summary>
        public double ExpectedReturn()
        {
            long total = 0, count = 0;
            foreach (var a in Rules.Strips[0]) foreach (var b in Rules.Strips[1]) foreach (var c in Rules.Strips[2]) { total += CoinsFor(Rules, new[] { a, b, c }); count++; }
            return (double)total / count;
        }
    }

    /// <summary>
    /// The original's GamingRoom: which regular is in at a given minute and where (at the rail, at a machine, a drink,
    /// watching). The room fills from eight and empties towards four; the same night goes the same way.
    /// </summary>
    public class GamingRoom
    {
        public const float Close = 28 * 60f;
        static readonly Dictionary<string, (float @in, float @out, (string spot, float w)[] places)> Plan = new()
        {
            ["edna"] = (19 * 60 + 50f, 26 * 60 + 30f, new[] { ("rail", .8f), ("sideboard", .2f) }),
            ["bertie"] = (20 * 60 + 10f, 27 * 60 + 50f, new[] { ("table", .55f), ("rail", .45f) }),
            ["stan"] = (21 * 60 + 15f, 27 * 60 + 40f, new[] { ("rail", .75f), ("watch", .25f) }),
            ["dolly"] = (21 * 60 + 40f, 27 * 60 + 0f, new[] { ("slot_0", .7f), ("table", .3f) }),
            ["mick"] = (23 * 60 + 0f, 26 * 60 + 45f, new[] { ("slot_2", .65f), ("table", .35f) }),
        };
        readonly Dictionary<string, (float @in, float @out, List<(float from, float to, string spot)> blocks)> nights = new();
        public int NightNo = -1;

        public void BeginNight(int n)
        {
            NightNo = n;
            nights.Clear();
            foreach (var (id, p) in Plan)
            {
                var d = new Draw(Draw.Hash(n, id, "gaming room"));
                float come = p.@in + d.Range(-20f, 20f), go = Math.Min(p.@out + d.Range(-20f, 20f), Close - 2f), t = come;
                var blocks = new List<(float, float, string)>();
                string last = "";
                while (t < go)
                {
                    float total = p.places.Sum(x => x.w * (x.spot == last ? .35f : 1f)), x0 = d.Float() * total;
                    string spot = p.places[^1].spot;
                    foreach (var x in p.places) { x0 -= x.w * (x.spot == last ? .35f : 1f); if (x0 <= 0) { spot = x.spot; break; } }
                    float stay = d.Range(8f, 24f);
                    blocks.Add((t, Math.Min(t + stay, go), spot));
                    last = spot;
                    t += stay;
                }
                nights[id] = (come, go, blocks);
            }
        }

        /// <summary>Minutes of the evening, running past midnight (the room's clock: 0 at the evening's midnight).</summary>
        public static float Evening(float minute) => minute < 12 * 60 ? minute + 24 * 60 : minute;

        public string SpotOf(string id, float minute)
        {
            float m = Evening(minute);
            if (!nights.TryGetValue(id, out var d) || m < d.@in || m >= d.@out || m >= Close) return "";
            foreach (var b in d.blocks) if (m >= b.from && m < b.to) return b.spot;
            return "";
        }
    }

    /// <summary>U004: Danny's gambling as the save keeps it: the card game's record, the wheel's last numbers, the machines as they stand.</summary>
    public class Gambling
    {
        public PokerRecord Poker = new();
        public List<int> WheelHistory = new();
        public int WheelNet, WheelSpins, SlotNet, SlotPulls, BiggestWin;
        public string Pace = "normal";
        public List<SlotMachine.State> Machines = new();
        /// <summary>Night-by-night results the town may talk about: "won big at cards", "cleaned out" ...</summary>
        public int LastBigNight = -1, LastBrokeNight = -1;
    }
}
