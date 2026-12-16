using System;
using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>A seeded draw, the original's RandomNumberGenerator in use: the same seed, the same night.</summary>
    public class Draw
    {
        Random r;
        public Draw(int seed) { r = new Random(seed); }
        public void Seed(int seed) => r = new Random(seed);
        /// <summary>A whole number from a to b, both included.</summary>
        public int Range(int a, int b) => b <= a ? a : r.Next(a, b + 1);
        public float Float() => (float)r.NextDouble();
        public float Range(float a, float b) => a + (b - a) * Float();
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count - 1)];

        /// <summary>One number from several (the original's hash([...])), stable from run to run.</summary>
        public static int Hash(params object[] parts)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (var p in parts)
                    foreach (char c in p?.ToString() ?? "~") h = (h ^ c) * 16777619;
                return h & 0x7fffffff;
            }
        }
    }

    /// <summary>The original's Cards: a deck as 0..51, rank = c % 13 (0 a deuce, 12 an ace), suit = c / 13 (spades, hearts, diamonds, clubs).</summary>
    public static class Cards
    {
        public static readonly string[] RankNames = { "deuce", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "jack", "queen", "king", "ace" };
        public static readonly string[] RankPlurals = { "deuces", "threes", "fours", "fives", "sixes", "sevens", "eights", "nines", "tens", "jacks", "queens", "kings", "aces" };
        public static readonly string[] Faces = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };
        public static readonly string[] SuitNames = { "spades", "hearts", "diamonds", "clubs" };
        public const string SuitLetters = "shdc", RankLetters = "23456789TJQKA";
        public static int Rank(int c) => c % 13;
        public static int Suit(int c) => c / 13;
        public static int Make(int rank, int suit) => suit * 13 + rank;
        public static bool Red(int c) => Suit(c) is 1 or 2;
        public static string Short(int c) => Faces[Rank(c)] + SuitLetters[Suit(c)];
        public static int Parse(string s) => Make(RankLetters.IndexOf(char.ToUpperInvariant(s[0])), SuitLetters.IndexOf(char.ToLowerInvariant(s[1])));
        public static List<int> ParseAll(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToList();

        public static List<int> Shuffled(Draw d)
        {
            var deck = Enumerable.Range(0, 52).ToList();
            for (int i = 51; i > 0; i--) { int j = d.Range(0, i); (deck[i], deck[j]) = (deck[j], deck[i]); }
            return deck;
        }
    }

    /// <summary>The original's HandRank: the best five of five to seven cards as one comparable number, its name and its cards.</summary>
    public static class HandRank
    {
        public const int HighCard = 0, Pair = 1, TwoPair = 2, Trips = 3, Straight = 4, Flush = 5, FullHouse = 6, Quads = 7, StraightFlush = 8;
        public static readonly string[] CategoryNames = { "high card", "one pair", "two pair", "three of a kind", "a straight", "a flush", "a full house", "four of a kind", "a straight flush" };

        public static int Category(int score) => score >> 20;

        public static int Score(IEnumerable<int> cards)
        {
            var counts = new int[13];
            var suitMasks = new int[4];
            var suitCounts = new int[4];
            int mask = 0;
            foreach (int c in cards)
            {
                int r = c % 13, s = c / 13;
                counts[r]++;
                suitMasks[s] |= 1 << r;
                suitCounts[s]++;
                mask |= 1 << r;
            }
            int flushSuit = -1;
            for (int s = 0; s < 4; s++) if (suitCounts[s] >= 5) flushSuit = s;
            if (flushSuit >= 0)
            {
                int sf = StraightHigh(suitMasks[flushSuit]);
                if (sf >= 0) return Pack(StraightFlush, sf);
            }
            int quads = -1;
            var trips = new List<int>();
            var pairs = new List<int>();
            for (int r = 12; r >= 0; r--)
            {
                if (counts[r] == 4) quads = r;
                else if (counts[r] == 3) trips.Add(r);
                else if (counts[r] == 2) pairs.Add(r);
            }
            if (quads >= 0) return Pack(Quads, quads, Top(mask & ~(1 << quads), 1)[0]);
            if (trips.Count >= 1 && (trips.Count >= 2 || pairs.Count >= 1))
            {
                int pairRank = pairs.Count > 0 ? pairs[0] : -1;
                if (trips.Count >= 2) pairRank = Math.Max(pairRank, trips[1]);
                return Pack(FullHouse, trips[0], pairRank);
            }
            if (flushSuit >= 0) return Pack(Flush, Top(suitMasks[flushSuit], 5).ToArray());
            int st = StraightHigh(mask);
            if (st >= 0) return Pack(Straight, st);
            if (trips.Count == 1) return Pack(Trips, new[] { trips[0] }.Concat(Top(mask & ~(1 << trips[0]), 2)).ToArray());
            if (pairs.Count >= 2) return Pack(TwoPair, new[] { pairs[0], pairs[1] }.Concat(Top(mask & ~(1 << pairs[0]) & ~(1 << pairs[1]), 1)).ToArray());
            if (pairs.Count == 1) return Pack(Pair, new[] { pairs[0] }.Concat(Top(mask & ~(1 << pairs[0]), 3)).ToArray());
            return Pack(HighCard, Top(mask, 5).ToArray());
        }

        static int StraightHigh(int mask)
        {
            for (int high = 12; high > 3; high--)
            {
                int run = 0b11111 << (high - 4);
                if ((mask & run) == run) return high;
            }
            return (mask & 0b1000000001111) == 0b1000000001111 ? 3 : -1;   // the wheel: five-high
        }

        static List<int> Top(int mask, int n)
        {
            var o = new List<int>();
            for (int r = 12; r >= 0 && o.Count < n; r--) if ((mask & (1 << r)) != 0) o.Add(r);
            return o;
        }

        static int Pack(int cat, params int[] ranks)
        {
            int v = cat;
            for (int i = 0; i < 5; i++) v = (v << 4) | (i < ranks.Length ? ranks[i] : 0);
            return v;
        }

        public static int[] RanksOf(int score)
        {
            var o = new int[5];
            for (int i = 0; i < 5; i++) o[i] = (score >> (16 - i * 4)) & 0xF;
            return o;
        }

        public static string Describe(int score)
        {
            var r = RanksOf(score);
            switch (Category(score))
            {
                case StraightFlush: return r[0] == 12 ? "a royal flush" : $"a straight flush, {Cards.RankNames[r[0]]} high";
                case Quads: return $"four {Cards.RankPlurals[r[0]]}";
                case FullHouse: return $"a full house, {Cards.RankPlurals[r[0]]} over {Cards.RankPlurals[r[1]]}";
                case Flush: return $"a flush, {Cards.RankNames[r[0]]} high";
                case Straight: return $"a straight, {Cards.RankNames[r[0]]} high";
                case Trips: return $"three {Cards.RankPlurals[r[0]]}";
                case TwoPair: return $"two pair, {Cards.RankPlurals[r[0]]} and {Cards.RankPlurals[r[1]]}";
                case Pair: return $"a pair of {Cards.RankPlurals[r[0]]}";
            }
            return $"{Cards.RankNames[r[0]]} high";
        }

        /// <summary>The five cards that make the best hand.</summary>
        public static List<int> BestFive(IList<int> cards)
        {
            int target = Score(cards), n = cards.Count;
            if (n <= 5) return cards.ToList();
            for (int a = 0; a < n; a++)
                for (int b = n == 7 ? a + 1 : -1; b < n; b = b < 0 ? n : b + 1)   // n = 6: leave one card out; n = 7: two
                {
                    var five = new List<int>();
                    for (int i = 0; i < n; i++) if (i != a && i != b) five.Add(cards[i]);
                    if (five.Count == 5 && Score(five) == target) return five;
                }
            return cards.Take(5).ToList();
        }
    }

    /// <summary>
    /// The original's Holdem: one table of No-Limit Texas Hold'em, the rules entire - blinds and the button (heads-up
    /// too), four betting rounds with a burn card before each, full and short raises (a short all-in does not reopen the
    /// betting), uncalled bets handed back, side pots for every all-in level, ties split with the odd chip to the first
    /// winner left of the button. Pure and deterministic from the seed a hand starts with; every amount is whole cents.
    /// </summary>
    public class Holdem
    {
        public const int Preflop = 0, FlopStreet = 1, TurnStreet = 2, RiverStreet = 3, Showdown = 4, Over = 5;

        public class Seat
        {
            public string Name, Id, Style;
            public int Stack, Bet, Total, ActedAt, Score = -1, Won;
            public bool Out, Busted, InHand, Folded = true, AllIn, Acted, Joined;
            public List<int> Hole = new();
        }

        public class Event
        {
            public string What;   // small blind, big blind, fold, check, call, bet, raise, returned, deal, win
            public int Seat = -1, Amount, To, Street;
            public bool AllIn, Full;
            public List<int> Cards;
            public string Hand = "";
        }

        public class Result { public int Amount; public List<int> Eligible, Winners; public string Hand; }

        public class Legal { public bool Fold, Check, Bet, Raise; public int Call, MinTo, MaxTo, AllIn; }

        public int SmallBlind, BigBlind, Chip;
        public readonly List<Seat> Seats = new();
        public int Button = -1, SbSeat = -1, BbSeat = -1, Street = Over, ToAct = -1, CurrentBet, MinRaise, HandNo;
        public readonly List<int> Board = new();
        List<int> deck = new();
        public readonly List<Event> Events = new();
        public readonly List<Result> Results = new();
        public bool Shown;

        public Holdem(int small = 5, int big = 10, int chip = 5) { SmallBlind = small; BigBlind = big; Chip = chip; }

        public int Sit(string name, int stack, string id, string style = "", bool joined = false)
        {
            if (Street != Over) return -1;
            var s = new Seat { Name = name, Stack = stack, Id = id, Style = style, Joined = joined };
            for (int i = 0; i < Seats.Count; i++) if (Seats[i].Out) { Seats[i] = s; return i; }
            Seats.Add(s);
            return Seats.Count - 1;
        }

        public int Leave(int i)
        {
            if (Street != Over || Seats[i].Out) return 0;
            int chips = Seats[i].Stack;
            Seats[i].Stack = 0;
            Seats[i].Out = true;
            return chips;
        }

        public List<int> Players() { var o = new List<int>(); for (int i = 0; i < Seats.Count; i++) if (!Seats[i].Out && Seats[i].Stack > 0) o.Add(i); return o; }
        public List<int> Contenders() { var o = new List<int>(); for (int i = 0; i < Seats.Count; i++) if (Seats[i].InHand && !Seats[i].Folded) o.Add(i); return o; }
        public bool CanStart => Street == Over && Players().Count >= 2;
        public bool Running => Street <= RiverStreet;
        public int TotalChips() => Seats.Sum(s => s.Stack + s.Total);
        public int PotTotal() => Seats.Sum(s => s.Total);

        public bool StartHand(int seed)
        {
            if (!CanStart) return false;
            var dealt = Players();
            HandNo++;
            deck = Cards.Shuffled(new Draw(seed));
            Board.Clear(); Events.Clear(); Results.Clear();
            Shown = false;
            foreach (var s in Seats)
            {
                s.InHand = false; s.Folded = true; s.AllIn = false; s.Hole = new List<int>();
                s.Bet = 0; s.Total = 0; s.Acted = false; s.ActedAt = 0; s.Score = -1; s.Won = 0;
            }
            foreach (int i in dealt) { Seats[i].InHand = true; Seats[i].Folded = false; }
            bool DealtIn(int i) => Seats[i].InHand;
            Button = Button < 0 || Button >= Seats.Count ? dealt[0] : Next(Button, DealtIn);
            if (dealt.Count == 2) { SbSeat = Button; BbSeat = Next(Button, DealtIn); }
            else { SbSeat = Next(Button, DealtIn); BbSeat = Next(SbSeat, DealtIn); }
            Street = Preflop;
            Post(SbSeat, SmallBlind, "small blind");
            Post(BbSeat, BigBlind, "big blind");
            CurrentBet = BigBlind;
            MinRaise = BigBlind;
            for (int round = 0; round < 2; round++)
            {
                int i = Button;
                for (int k = 0; k < dealt.Count; k++) { i = Next(i, DealtIn); Seats[i].Hole.Add(Pop()); }
            }
            ToAct = Next(BbSeat, NeedsAction);
            if (ToAct < 0) EndRound();
            return true;
        }

        int Pop() { int c = deck[^1]; deck.RemoveAt(deck.Count - 1); return c; }

        void Post(int i, int amount, string what)
        {
            int a = Put(i, amount);
            Events.Add(new Event { What = what, Seat = i, Amount = a, AllIn = Seats[i].AllIn });
        }

        int Put(int i, int amount)
        {
            var s = Seats[i];
            int a = Math.Min(amount, s.Stack);
            s.Stack -= a; s.Bet += a; s.Total += a;
            if (s.Stack == 0) s.AllIn = true;
            return a;
        }

        bool CanAct(int i) { var s = Seats[i]; return s.InHand && !s.Folded && !s.AllIn; }
        int AbleCount() { int n = 0; for (int i = 0; i < Seats.Count; i++) if (CanAct(i)) n++; return n; }

        int MaxOtherBet(int i)
        {
            int m = 0;
            for (int j = 0; j < Seats.Count; j++) if (j != i && Seats[j].InHand && !Seats[j].Folded) m = Math.Max(m, Seats[j].Bet);
            return m;
        }

        bool NeedsAction(int i)
        {
            if (!CanAct(i)) return false;
            var s = Seats[i];
            if (AbleCount() == 1 && s.Bet >= MaxOtherBet(i)) return false;
            return !s.Acted || s.Bet < CurrentBet;
        }

        bool OthersCanAct(int i) { for (int j = 0; j < Seats.Count; j++) if (j != i && CanAct(j)) return true; return false; }

        int Next(int from, Func<int, bool> test)
        {
            int n = Seats.Count;
            for (int k = 1; k <= n; k++) { int i = (from + k) % n; if (test(i)) return i; }
            return -1;
        }

        public Legal LegalFor(int i)
        {
            var o = new Legal();
            if (i != ToAct || !Running) return o;
            var s = Seats[i];
            int owe = CurrentBet - s.Bet, maxTo = s.Bet + s.Stack;
            o.Fold = true;
            o.Check = owe <= 0;
            o.Call = owe > 0 ? Math.Min(owe, s.Stack) : 0;
            bool reopened = !s.Acted || CurrentBet - s.ActedAt >= MinRaise;
            if (s.Stack > owe && reopened && OthersCanAct(i))
            {
                o.Bet = CurrentBet == 0;
                o.Raise = CurrentBet > 0;
                int least = CurrentBet > 0 ? CurrentBet + MinRaise : BigBlind;
                o.MinTo = Math.Min(least, maxTo);
                o.MaxTo = maxTo;
                o.AllIn = maxTo;
            }
            else if (owe > 0 && s.Stack <= owe) o.AllIn = maxTo;
            return o;
        }

        public bool Act(int i, string kind, int to = 0)
        {
            var l = LegalFor(i);
            if (!l.Fold) return false;
            var s = Seats[i];
            switch (kind)
            {
                case "fold":
                    s.Folded = true;
                    Events.Add(new Event { What = "fold", Seat = i });
                    break;
                case "check":
                    if (!l.Check) return false;
                    Events.Add(new Event { What = "check", Seat = i });
                    break;
                case "call":
                    if (l.Check) return false;
                    int a = Put(i, l.Call);
                    Events.Add(new Event { What = "call", Seat = i, Amount = a, To = s.Bet, AllIn = s.AllIn });
                    break;
                case "bet":
                case "raise":
                    if (!(kind == "bet" ? l.Bet : l.Raise)) return false;
                    if (to < l.MinTo || to > l.MaxTo || (to % Chip != 0 && to != l.MaxTo)) return false;
                    RaiseTo(i, to, kind);
                    break;
                case "all_in":
                    if (l.AllIn <= 0) return false;
                    if (l.AllIn > CurrentBet) RaiseTo(i, l.AllIn, CurrentBet == 0 ? "bet" : "raise");
                    else
                    {
                        int a2 = Put(i, l.Call);
                        Events.Add(new Event { What = "call", Seat = i, Amount = a2, To = s.Bet, AllIn = true });
                    }
                    break;
                default: return false;
            }
            s.Acted = true;
            s.ActedAt = CurrentBet;
            AfterAction(i);
            return true;
        }

        void RaiseTo(int i, int to, string kind)
        {
            var s = Seats[i];
            int by = to - CurrentBet;
            bool full = by >= MinRaise;
            Put(i, to - s.Bet);
            if (full)
            {
                MinRaise = by;
                for (int j = 0; j < Seats.Count; j++) if (j != i) Seats[j].Acted = false;
            }
            CurrentBet = Math.Max(CurrentBet, to);
            Events.Add(new Event { What = kind, Seat = i, To = to, AllIn = s.AllIn, Full = full });
        }

        /// <summary>Leaving mid-hand: he folds at once, whoever's turn it is.</summary>
        public void FoldOut(int i)
        {
            if (!Running || !Seats[i].InHand || Seats[i].Folded) return;
            Seats[i].Folded = true;
            Events.Add(new Event { What = "fold", Seat = i });
            if (Contenders().Count == 1) { FinishUncontested(); return; }
            if (ToAct < 0 || ToAct == i || !NeedsAction(ToAct))
            {
                ToAct = Next(ToAct, NeedsAction);
                if (ToAct < 0) EndRound();
            }
        }

        void AfterAction(int i)
        {
            if (Contenders().Count == 1) { FinishUncontested(); return; }
            ToAct = Next(i, NeedsAction);
            if (ToAct < 0) EndRound();
        }

        void RefundUncalled()
        {
            int top = -1;
            for (int i = 0; i < Seats.Count; i++) if (Seats[i].Bet > 0 && (top < 0 || Seats[i].Bet > Seats[top].Bet)) top = i;
            if (top < 0) return;
            int second = 0;
            for (int i = 0; i < Seats.Count; i++) if (i != top) second = Math.Max(second, Seats[i].Bet);
            int back = Seats[top].Bet - second;
            if (back <= 0) return;
            Seats[top].Stack += back; Seats[top].Bet -= back; Seats[top].Total -= back; Seats[top].AllIn = false;
            Events.Add(new Event { What = "returned", Seat = top, Amount = back });
        }

        void EndRound()
        {
            RefundUncalled();
            foreach (var s in Seats) { s.Bet = 0; s.Acted = false; s.ActedAt = 0; }
            CurrentBet = 0;
            MinRaise = BigBlind;
            ToAct = -1;
            if (Street == RiverStreet) { DoShowdown(); return; }
            Street++;
            Pop();   // the burn card
            var cards = new List<int>();
            for (int k = 0; k < (Street == FlopStreet ? 3 : 1); k++) cards.Add(Pop());
            Board.AddRange(cards);
            Events.Add(new Event { What = "deal", Street = Street, Cards = cards });
            ToAct = Next(Button, NeedsAction);
            if (ToAct < 0) EndRound();   // nobody left to bet: the board is dealt out
        }

        void FinishUncontested()
        {
            RefundUncalled();
            int w = Contenders()[0], amount = PotTotal();
            Results.Add(new Result { Amount = amount, Eligible = new List<int> { w }, Winners = new List<int> { w }, Hand = "" });
            Seats[w].Stack += amount;
            Seats[w].Won += amount;
            Events.Add(new Event { What = "win", Seat = w, Amount = amount });
            CloseHand();
        }

        public class Pot { public int Amount; public List<int> Eligible; }

        public List<Pot> Pots()
        {
            var levels = Contenders().Select(i => Seats[i].Total).Where(t => t > 0).Distinct().OrderBy(t => t).ToList();
            var o = new List<Pot>();
            int prev = 0;
            foreach (int lvl in levels)
            {
                int amount = 0;
                foreach (var s in Seats) amount += Math.Clamp(s.Total - prev, 0, lvl - prev);
                var eligible = Contenders().Where(i => Seats[i].Total >= lvl).ToList();
                if (amount > 0) o.Add(new Pot { Amount = amount, Eligible = eligible });
                prev = lvl;
            }
            int left = Seats.Sum(s => Math.Max(0, s.Total - prev));
            if (left > 0 && o.Count > 0) o[^1].Amount += left;
            return o;
        }

        void DoShowdown()
        {
            Street = Showdown;
            Shown = true;
            foreach (int i in Contenders()) Seats[i].Score = HandRank.Score(Seats[i].Hole.Concat(Board));
            foreach (var pot in Pots())
            {
                int best = -1;
                var winners = new List<int>();
                foreach (int i in pot.Eligible)
                {
                    if (Seats[i].Score > best) { best = Seats[i].Score; winners = new List<int> { i }; }
                    else if (Seats[i].Score == best) winners.Add(i);
                }
                Split(pot.Amount, winners);
                Results.Add(new Result { Amount = pot.Amount, Eligible = pot.Eligible, Winners = winners, Hand = HandRank.Describe(best) });
            }
            CloseHand();
        }

        void Split(int amount, List<int> winners)
        {
            var order = new List<int>();
            int i = Button;
            for (int k = 0; k < Seats.Count; k++) { i = (i + 1) % Seats.Count; if (winners.Contains(i)) order.Add(i); }
            int units = amount / Chip, spare = amount - units * Chip, share = units / order.Count * Chip, odd = units % order.Count;
            for (int k = 0; k < order.Count; k++)
            {
                int w = order[k], got = share + (k < odd ? Chip : 0) + (k == 0 ? spare : 0);
                Seats[w].Stack += got;
                Seats[w].Won += got;
                Events.Add(new Event { What = "win", Seat = w, Amount = got, Hand = HandRank.Describe(Seats[w].Score) });
            }
        }

        /// <summary>What each seat put in this hand, kept after the hand closes (the taunts ask who lost a big pot).</summary>
        public readonly Dictionary<int, int> PutIn = new();

        void CloseHand()
        {
            PutIn.Clear();
            for (int i = 0; i < Seats.Count; i++) PutIn[i] = Seats[i].Total;
            foreach (var s in Seats)
            {
                s.Total = 0;
                s.Bet = 0;
                if (s.InHand && s.Stack == 0 && !s.Out) { s.Out = true; s.Busted = true; }
            }
            Street = Over;
            ToAct = -1;
        }
    }

    /// <summary>
    /// The original's PokerBrain: each card player estimates his chance from his cards and the board (a short simulation
    /// against as many random hands as are still in), weighs it against the pot odds and plays to his style. Never against
    /// the rules, never with a look at anybody's cards.
    /// </summary>
    public static class PokerBrain
    {
        public class Style { public float PlayAt, RaiseAt, Slack, Bluff, Size; }

        public static readonly Dictionary<string, Style> Styles = new()
        {
            ["cautious"] = new Style { PlayAt = 1.2f, RaiseAt = 1.8f, Slack = 0f, Bluff = .02f, Size = .55f },
            ["aggressive"] = new Style { PlayAt = .95f, RaiseAt = 1.35f, Slack = .04f, Bluff = .16f, Size = .85f },
            ["loose"] = new Style { PlayAt = .7f, RaiseAt = 1.75f, Slack = .12f, Bluff = .06f, Size = .5f },
        };
        public const int Samples = 90;

        public static float Equity(List<int> hole, List<int> board, int opponents, Draw d, int samples = Samples)
        {
            if (opponents <= 0) return 1f;
            var known = new HashSet<int>(hole.Concat(board));
            var rest = Enumerable.Range(0, 52).Where(c => !known.Contains(c)).ToList();
            int need = 5 - board.Count + opponents * 2;
            float won = 0;
            var full = new List<int>(7);
            var other = new List<int>(7);
            var mine = new List<int>(7);
            for (int k = 0; k < samples; k++)
            {
                for (int i = 0; i < need; i++) { int j = d.Range(i, rest.Count - 1); (rest[i], rest[j]) = (rest[j], rest[i]); }
                full.Clear(); full.AddRange(board);
                for (int i = 0; i < 5 - board.Count; i++) full.Add(rest[i]);
                mine.Clear(); mine.AddRange(hole); mine.AddRange(full);
                int me = HandRank.Score(mine), at = 5 - board.Count, best = -1, ties = 0;
                for (int o = 0; o < opponents; o++)
                {
                    other.Clear(); other.Add(rest[at]); other.Add(rest[at + 1]); other.AddRange(full);
                    int s = HandRank.Score(other);
                    at += 2;
                    if (s > best) { best = s; ties = 0; }
                    if (s == best) ties++;
                }
                if (me > best) won += 1f;
                else if (me == best) won += 1f / (ties + 1);
            }
            return won / samples;
        }

        public static (string kind, int to) Decide(Holdem g, int i, string style, Draw d)
        {
            var l = g.LegalFor(i);
            if (!l.Fold) return (null, 0);
            var st = Styles.TryGetValue(style, out var x) ? x : Styles["cautious"];
            var s = g.Seats[i];
            int opponents = g.Contenders().Count - 1;
            float e = Equity(s.Hole, g.Board, opponents, d);
            float strength = e * (opponents + 1);
            int owe = l.Call, pot = g.PotTotal();
            float odds = owe > 0 ? (float)owe / (pot + owe) : 0f;
            bool preflop = g.Street == Holdem.Preflop;
            float roll = d.Float();
            if (l.Bet || l.Raise)
            {
                bool bluffing = roll < st.Bluff && opponents <= 2 && owe <= g.BigBlind * 2;
                if (strength >= st.RaiseAt || bluffing)
                {
                    int size = (int)((pot + owe) * st.Size);
                    int to = g.CurrentBet + Math.Max(g.MinRaise, size);
                    to = (int)Math.Round((float)to / g.Chip) * g.Chip;
                    to = Math.Clamp(to, l.MinTo, l.MaxTo);
                    if (to >= (int)(.75f * l.MaxTo)) return ("all_in", l.MaxTo);
                    return (l.Bet ? "bet" : "raise", to);
                }
            }
            if (l.Check) return ("check", 0);
            bool worth = e + st.Slack >= odds;
            if (preflop)
            {
                bool cheap = owe <= g.BigBlind;
                worth = strength >= st.PlayAt - (cheap ? .3f : 0f) + odds * .8f;
            }
            if (worth) return (owe >= s.Stack ? "all_in" : "call", 0);
            return ("fold", 0);
        }
    }

    /// <summary>What Danny's card playing has come to, kept in the save (the original's PokerNight.to_dict, and U004's memory of the table).</summary>
    public class PokerRecord
    {
        public int Net, Hands, Level, BigPots, Nights;
        /// <summary>Per regular: what he has won (positive) or lost to Danny over every night.</summary>
        public Dictionary<string, int> AgainstDanny = new();
        public int LastNight = -1;
    }

    /// <summary>
    /// The original's PokerNight: the Copper Owl's back-room game, night by night. Three regulars come every night with their
    /// own money and a fourth drops in once a night when a chair comes free. Danny sits in with a buy-in from his own pocket
    /// and gets up with whatever is in front of him. No house cut, no credit; money is only ever moved, never made.
    /// U004: the late man is Moe Brandt on odd nights and Frankie Dunn on even ones, so the table has five tempers between them.
    /// </summary>
    public class PokerNight
    {
        public class Regular { public string Id, Name, Style, Temper, Look, What; public int Purse; }

        public static readonly Regular[] Regulars =
        {
            new() { Id = "irv", Name = "Irv Feldman", Style = "cautious", Temper = "cautious", Purse = 600, Look = "characters/clerk", What = "a bookkeeper who counts every chip" },
            new() { Id = "red", Name = "Red Gallagher", Style = "aggressive", Temper = "irritable", Purse = 500, Look = "characters/worker", What = "a longshoreman who bets like he's throwing a punch" },
            new() { Id = "pete", Name = "Lucky Pete", Style = "loose", Temper = "reckless", Purse = 450, Look = "characters/patron_man", What = "a trolley conductor who never met a hand he didn't like" },
        };
        public static readonly Regular Moe = new() { Id = "moe", Name = "Moe Brandt", Style = "cautious", Temper = "sarcastic", Purse = 400, Look = "characters/barber", What = "a cutter from the garment trade, in late off the streetcar" };
        public static readonly Regular Frankie = new() { Id = "frankie", Name = "Frankie Dunn", Style = "aggressive", Temper = "confident", Purse = 550, Look = "characters/gangster", What = "a ward heeler's nephew in a good suit, sure of every card" };
        public static readonly string[] StyleWords = { "careful", "pushy", "loose" };

        public class Level { public string Id, Name; public int Sb, Bb, Chip; public int[] BuyIns; public float Scale; }
        public static readonly Level[] Levels =
        {
            new() { Id = "low", Name = "Nickel and dime", Sb = 5, Bb = 10, Chip = 5, BuyIns = new[] { 200, 500, 1000 }, Scale = 1f },
            new() { Id = "medium", Name = "Dime and quarter", Sb = 10, Bb = 25, Chip = 5, BuyIns = new[] { 500, 1000, 2500 }, Scale = 2.5f },
            new() { Id = "high", Name = "Quarter and half", Sb = 25, Bb = 50, Chip = 25, BuyIns = new[] { 1000, 2500, 5000 }, Scale = 5f },
        };
        public const int Bankroll = 5;

        public int LevelIndex, SmallBlind = 5, BigBlind = 10, Chip = 5, MinBuyIn = 200, MaxBuyIn = 1000, NightNo;
        public readonly Dictionary<string, int> Purses = new();
        public readonly Dictionary<string, string> Gone = new();
        public Holdem Table;
        public int Danny = -1;
        public bool LateJoined, Closing;
        public PokerRecord Record = new();
        int bought;
        readonly Draw draw = new(1);

        public Regular Late => NightNo % 2 == 1 ? Moe : Frankie;
        public static string StyleWord(string style) => style == "aggressive" ? "pushy" : style == "loose" ? "loose" : "careful";

        public void BeginNight(int n)
        {
            NightNo = n;
            Purses.Clear();
            foreach (var p in Regulars.Append(Moe).Append(Frankie)) Purses[p.Id] = p.Purse * Bankroll;
            Gone.Clear();
            Table = null;
            Danny = -1;
            LateJoined = Closing = false;
            SetLevel(Record.Level);
        }

        public static Regular Person(string id) => Regulars.Append(Moe).Append(Frankie).FirstOrDefault(p => p.Id == id);

        public List<Regular> PlayersTonight() => Regulars.Where(p => !Gone.ContainsKey(p.Id) && Purses[p.Id] > 0).ToList();
        public bool Seated => Table != null && Danny >= 0;

        public bool SetLevel(int i)
        {
            if (Seated || i < 0 || i >= Levels.Length) return false;
            LevelIndex = i;
            Record.Level = i;
            var l = Levels[i];
            SmallBlind = l.Sb; BigBlind = l.Bb; Chip = l.Chip; MinBuyIn = l.BuyIns[0]; MaxBuyIn = l.BuyIns[^1];
            return true;
        }

        public string LevelName => Levels[LevelIndex].Name;

        int StakeOf(Regular p)
        {
            int want = (int)Math.Round(p.Purse * Levels[LevelIndex].Scale / Chip) * Chip;
            return Math.Min(want, Purses[p.Id] / Chip * Chip);
        }

        public string CannotSit(int money)
        {
            if (Closing) return "The game's breaking up for the night.";
            if (PlayersTonight().Count == 0) return "Nobody left at the table tonight - they've cleaned each other out.";
            if (money < MinBuyIn)
                return LevelIndex > 0 ? $"The {LevelName.ToLowerInvariant()} game's a {Rackets.Dollars(MinBuyIn)} buy-in. You haven't got it." : "The game's a two-dollar buy-in. You haven't got it.";
            return "";
        }

        public List<int> BuyInChoices(int money) => Levels[LevelIndex].BuyIns.Where(a => a <= money && a >= MinBuyIn && a <= MaxBuyIn).ToList();

        public bool SitDown(int amount, int money)
        {
            if (Seated || CannotSit(money) != "" || amount < MinBuyIn || amount > MaxBuyIn || amount > money || amount % Chip != 0) return false;
            Table = new Holdem(SmallBlind, BigBlind, Chip);
            Danny = Table.Sit("Danny", amount, "danny");
            foreach (var p in PlayersTonight())
            {
                int stake = StakeOf(p);
                Table.Sit(p.Name, stake, p.Id, p.Style);
                Purses[p.Id] -= stake;
            }
            var late = Late;
            if (LateJoined && !Gone.ContainsKey(late.Id) && Purses[late.Id] > 0)
            {
                int stake = StakeOf(late);
                Table.Sit(late.Name, stake, late.Id, late.Style);
                Purses[late.Id] -= stake;
            }
            draw.Seed(Draw.Hash(NightNo, "button", Record.Hands));
            Table.Button = draw.Range(0, Table.Seats.Count - 1);
            bought = amount;
            if (Record.LastNight != NightNo) { Record.LastNight = NightNo; Record.Nights++; }
            return true;
        }

        /// <summary>Deals the next hand. False when the game cannot go on: Danny cleaned out, nobody left to play him, or closing time.</summary>
        public bool NextHand()
        {
            if (!Seated || Table.Running) return false;
            SettleBusted();
            if (Table.Seats[Danny].Out || Closing) return false;
            var late = Late;
            if (!LateJoined && Table.Seats.Any(s => s.Out) && !Gone.ContainsKey(late.Id) && StakeOf(late) > 0)
            {
                LateJoined = true;
                int stake = StakeOf(late);
                Table.Sit(late.Name, stake, late.Id, late.Style, true);
                Purses[late.Id] -= stake;
            }
            if (!Table.CanStart) return false;
            Record.Hands++;
            return Table.StartHand(Draw.Hash(NightNo, Record.Hands, "deal"));
        }

        void SettleBusted()
        {
            foreach (var s in Table.Seats)
                if (s.Busted && s.Id != "danny" && !Gone.ContainsKey(s.Id)) Gone[s.Id] = "bust";
        }

        public bool AiToAct => Seated && Table.Running && Table.ToAct >= 0 && Table.ToAct != Danny;

        public (int seat, string kind, int to) AiTurn()
        {
            if (!AiToAct) return (-1, null, 0);
            int i = Table.ToAct;
            draw.Seed(Draw.Hash(NightNo, Record.Hands, Table.Events.Count, i));
            var (kind, to) = PokerBrain.Decide(Table, i, Table.Seats[i].Style, draw);
            if (kind == null || !Table.Act(i, kind, to))
            {
                if (Table.LegalFor(i).Check) Table.Act(i, "check"); else Table.Act(i, "fold");
                kind = "fold";
            }
            return (i, kind, to);
        }

        public bool DannyActs(string kind, int to = 0) => Seated && Table.ToAct == Danny && Table.Act(Danny, kind, to);

        /// <summary>Danny gets up: mid-hand he folds at once and the others play it out. Returns the money he takes home.</summary>
        public int Leave()
        {
            if (!Seated) return 0;
            if (Table.Running)
            {
                Table.FoldOut(Danny);
                for (int guard = 0; Table.Running && guard < 400 && AiToAct; guard++) AiTurn();
            }
            SettleBusted();
            int chips = Table.Leave(Danny);
            for (int i = 0; i < Table.Seats.Count; i++)
            {
                var s = Table.Seats[i];
                if (s.Id != "danny" && !s.Out) Purses[s.Id] += Table.Leave(i);
            }
            Record.Net += chips - bought;
            Table = null;
            Danny = -1;
            bought = 0;
            return chips;
        }

        /// <summary>What Danny's money counts as if saved now: what is in front of him (a hand under way counts as folded).</summary>
        public int StakeForSave() => Seated ? Table.Seats[Danny].Stack : 0;

        public (bool inHand, int inPot, int takes) LeaveTerms()
        {
            if (!Seated) return (false, 0, 0);
            var s = Table.Seats[Danny];
            bool live = Table.Running && s.InHand && !s.Folded;
            return (live, live ? s.Total : 0, s.Stack);
        }

        public int PlayersMoney()
        {
            int t = Purses.Values.Sum();
            if (Table != null) foreach (var s in Table.Seats) if (s.Id != "danny") t += s.Stack + s.Total;
            return t;
        }

        public int DannyChips => Seated ? Table.Seats[Danny].Stack + Table.Seats[Danny].Total : 0;
    }

    /// <summary>
    /// The original's PokerPacing: what the table has done is shown a beat at a time, each held until Space - every card
    /// player's action (with who did it), each street of the board (one at a time even when an all-in deals them all at
    /// once) and the showdown. Danny's own actions are not held, but what follows them is. Only presentation.
    /// </summary>
    public class PokerPacing
    {
        public class Beat
        {
            public string Kind;   // action, deal, result, silence
            public int Seat = -1, Amount, Street, Shown;
            public string Player = "", Name = "", Action = "", Text = "";
            public bool AllIn;
            public List<int> Cards;
        }

        static readonly Dictionary<int, string> StreetWords = new() { [Holdem.FlopStreet] = "The flop", [Holdem.TurnStreet] = "The turn", [Holdem.RiverStreet] = "The river" };

        public readonly List<Beat> Queue = new();
        public Beat Current;
        public int Revealed;
        public bool HandsShown;
        int seen;
        bool resultQueued;

        public void NewHand() { Queue.Clear(); Current = null; Revealed = 0; HandsShown = false; seen = 0; resultQueued = false; }
        public bool Waiting => Current != null;

        public Beat Read(Holdem t, int danny)
        {
            for (int k = seen; k < t.Events.Count; k++)
            {
                var e = t.Events[k];
                switch (e.What)
                {
                    case "fold": case "check": case "call": case "bet": case "raise":
                        if (e.Seat != danny)
                        {
                            var b = ActionBeat(t, e);
                            Queue.Add(b);
                            // U004: a big bet sits on the table for a moment before anyone answers it
                            int pot = t.PotTotal();
                            if (b.Action is "all_in" || (b.Action is "bet" or "raise" && b.Amount >= Math.Max(t.BigBlind * 8, pot / 2) && pot > 0))
                                Queue.Add(new Beat { Kind = "silence", Seat = e.Seat, Player = b.Player, Name = b.Name, Text = "Nobody says anything. Somebody's chair creaks." });
                        }
                        break;
                    case "deal":
                        Queue.Add(new Beat
                        {
                            Kind = "deal", Street = e.Street, Cards = e.Cards, Shown = RevealedAfter(e.Street),
                            Text = $"{(StreetWords.TryGetValue(e.Street, out var w) ? w : "The cards")}: {string.Join(" ", e.Cards.Select(Cards.Short))}"
                        });
                        break;
                }
            }
            seen = t.Events.Count;
            if (!t.Running && t.HandNo > 0 && !resultQueued && t.Results.Count > 0)
            {
                resultQueued = true;
                Queue.Add(new Beat { Kind = "result", Text = ResultText(t) });
            }
            return Current == null ? NextBeat() : null;
        }

        public Beat Continue()
        {
            if (Current == null) return null;
            Current = null;
            return NextBeat();
        }

        Beat NextBeat()
        {
            if (Queue.Count == 0) return null;
            Current = Queue[0];
            Queue.RemoveAt(0);
            if (Current.Kind == "deal") Revealed = Current.Shown;
            else if (Current.Kind == "result") { HandsShown = true; Revealed = 5; }
            return Current;
        }

        public static int RevealedAfter(int street) => street == Holdem.FlopStreet ? 3 : street == Holdem.TurnStreet ? 4 : street == Holdem.RiverStreet ? 5 : 0;

        public static Beat ActionBeat(Holdem t, Holdem.Event e)
        {
            var s = t.Seats[e.Seat];
            string kind = e.What;
            bool allIn = e.AllIn && kind != "fold";
            int amount = kind is "bet" or "raise" ? e.To : e.Amount;
            string text = kind switch
            {
                "fold" => "Folds",
                "check" => "Checks",
                "call" => allIn ? $"Calls {Money(amount)} - all in!" : $"Calls {Money(amount)}",
                "bet" => allIn ? $"All in for {Money(amount)}!" : $"Bets {Money(amount)}",
                "raise" => allIn ? $"All in for {Money(amount)}!" : $"Raises to {Money(amount)}",
                _ => ""
            };
            return new Beat { Kind = "action", Seat = e.Seat, Player = s.Id ?? "", Name = s.Name, Action = allIn ? "all_in" : kind, Amount = amount, AllIn = allIn, Text = text };
        }

        public static string ResultText(Holdem t)
        {
            var parts = new List<string>();
            foreach (var r in t.Results)
            {
                string who = string.Join(" and ", r.Winners.Select(w => t.Seats[w].Name));
                if (r.Hand == "" || !t.Shown) parts.Add($"{who} takes {(r.Winners.Count > 1 ? "split " : "")}{Money(r.Amount)}");
                else parts.Add($"{who} {(r.Winners.Count > 1 ? "split" : "wins")} {Money(r.Amount)} with {r.Hand}");
            }
            return string.Join(";  ", parts);
        }

        public static string Money(int cents) => $"${cents / 100}.{cents % 100:00}";
    }
}
