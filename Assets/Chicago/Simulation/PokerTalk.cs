using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// The card players' remarks (the original's PokerTaunts, its lines kept word for word, and U004's tempers): Irv is
    /// cautious, Red irritable, Pete reckless, Moe sarcastic, Frankie confident. A line belongs to a moment the table really
    /// had - a raise, a bluff (betting with nothing made, known to him only), a big pot lost, a pot Danny took off him, a run of
    /// losses, a short stack, Danny folding to his bet, a bluff that won, Danny raking a big pot. At most one line a beat, not
    /// the same man twice running, no line again until his others for that moment have been said, and the small moments only
    /// now and then. Recordings: voice/poker/&lt;id&gt;; a line without one is shown, not spoken.
    /// </summary>
    public class PokerTalk
    {
        public class Line { public string Id, Text, Note; public Line(string id, string text, string note) { Id = id; Text = text; Note = note; } }

        public static readonly Dictionary<string, Dictionary<string, Line[]>> Lines = new()
        {
            ["irv"] = new()
            {
                ["greet"] = new[] { new Line("irv_greet_1", "Mercer. Sit, sit. Mind the ashtray.", "polite, moving his chips an inch") },
                ["fold"] = new[] { new Line("irv_fold_1", "Too rich for a careful man.", "dry, closing his cards with one finger") },
                ["raise"] = new[] { new Line("irv_raise_1", "I'll make it a little dearer.", "quiet, almost apologetic") },
                ["bluff"] = new[] { new Line("irv_bluff_1", "Numbers don't lie. Mostly.", "a thin smile, not looking up") },
                ["win"] = new[] { new Line("irv_win_1", "Into the ledger it goes.", "satisfied, stacking chips neatly") },
                ["lose"] = new[] { new Line("irv_lose_1", "Hm. A rounding error.", "pained, under his breath") },
                ["complain"] = new[] { new Line("irv_complain_1", "The odds on that were eleven to one. Eleven!", "aggrieved, tapping the table") },
                ["at_danny"] = new[] { new Line("irv_danny_1", "You play loose for a man in your line, Mercer.", "polite, wary") },
                ["streak"] = new[] { new Line("irv_streak_1", "Three hands running. I'm writing this down.", "fretful, patting his breast pocket") },
                ["short"] = new[] { new Line("irv_short_1", "I'm nearly down to my carfare.", "quiet, counting") },
                ["danny_folds"] = new[] { new Line("irv_dfold_1", "Prudent. I'd have done the same.", "approving, a small nod") },
                ["bluff_win"] = new[] { new Line("irv_bwin_1", "I had nothing. Don't tell anyone.", "a rare small grin") },
                ["danny_big"] = new[] { new Line("irv_dbig_1", "That's a week's wages you just raked in.", "impressed despite himself") },
            },
            ["red"] = new()
            {
                ["greet"] = new[] { new Line("red_greet_1", "Oh, it's Rourke's boy. Deal him in, then.", "grudging, not looking up") },
                ["fold"] = new[] { new Line("red_fold_1", "Bah. Take it.", "gruff, tossing the cards") },
                ["raise"] = new[] { new Line("red_raise_1", "Raise. Let's see some spine.", "loud, leaning over the table"), new Line("red_raise_2", "That's my money talking.", "a growl, chips slapped down") },
                ["bluff"] = new[] { new Line("red_bluff_1", "Go on. Call me. I dare ya.", "too loud, grinning") },
                ["win"] = new[] { new Line("red_win_1", "Come to papa!", "a bark of a laugh, raking the pot") },
                ["lose"] = new[] { new Line("red_lose_1", "Lousy cards all night.", "sour, low") },
                ["complain"] = new[] { new Line("red_complain_1", "On the river? Somebody's dealing from the bottom!", "furious, half out of his chair") },
                ["at_danny"] = new[] { new Line("red_danny_1", "Rourke pay you to rob honest workingmen too?", "needling, half a joke") },
                ["streak"] = new[] { new Line("red_streak_1", "Every hand. Every lousy hand.", "through his teeth") },
                ["short"] = new[] { new Line("red_short_1", "Don't look at my stack. Look at your cards.", "a warning growl") },
                ["danny_folds"] = new[] { new Line("red_dfold_1", "That's right, Mercer. Run along.", "contemptuous") },
                ["bluff_win"] = new[] { new Line("red_bwin_1", "Had you beat with nothing. Nothing!", "triumphant, showing the cards") },
                ["danny_big"] = new[] { new Line("red_dbig_1", "Enjoy it. It won't last.", "sullen, arms folded") },
            },
            ["pete"] = new()
            {
                ["greet"] = new[] { new Line("pete_greet_1", "Room for one more! Climb aboard, Mercer.", "cheerful, a conductor's call") },
                ["fold"] = new[] { new Line("pete_fold_1", "Next stop, the next hand!", "cheerful, a conductor's call") },
                ["raise"] = new[] { new Line("pete_raise_1", "All aboard - raise!", "sing-song") },
                ["bluff"] = new[] { new Line("pete_bluff_1", "I got a feeling about this one.", "breezy, winking at nobody") },
                ["win"] = new[] { new Line("pete_win_1", "Lucky Pete rides again!", "delighted, slapping the felt") },
                ["lose"] = new[] { new Line("pete_lose_1", "Easy come, easy go.", "shrugging, unbothered") },
                ["complain"] = new[] { new Line("pete_complain_1", "Aw, that's a crime, that is.", "mock-wounded") },
                ["at_danny"] = new[] { new Line("pete_danny_1", "Mercer, you're a regular card shark!", "admiring, friendly") },
                ["streak"] = new[] { new Line("pete_streak_1", "The luck's just changing trains, that's all.", "undaunted") },
                ["short"] = new[] { new Line("pete_short_1", "Last fare of the night. Let it ride!", "reckless glee") },
                ["danny_folds"] = new[] { new Line("pete_dfold_1", "Aw, you're no fun, Mercer.", "teasing") },
                ["bluff_win"] = new[] { new Line("pete_bwin_1", "Seven-deuce, gents. Seven-deuce!", "showing the cards, laughing") },
                ["danny_big"] = new[] { new Line("pete_dbig_1", "Look at him go! Somebody buy that man a drink.", "generous, loud") },
            },
            ["moe"] = new()
            {
                ["greet"] = new[] { new Line("moe_greet_1", "Ah. The famous Dimes. Don't let me interrupt.", "deadpan, hanging up his hat") },
                ["fold"] = new[] { new Line("moe_fold_1", "Not with these, no.", "tired, off the late streetcar") },
                ["raise"] = new[] { new Line("moe_raise_1", "So, a little more.", "measured, a tailor's precision") },
                ["bluff"] = new[] { new Line("moe_bluff_1", "Who knows? Maybe I have it.", "deadpan, eyebrows up") },
                ["win"] = new[] { new Line("moe_win_1", "A good night after all.", "quietly pleased") },
                ["lose"] = new[] { new Line("moe_lose_1", "Such is life.", "resigned") },
                ["complain"] = new[] { new Line("moe_complain_1", "I should have stayed on the streetcar.", "rueful, shaking his head") },
                ["at_danny"] = new[] { new Line("moe_danny_1", "You I should have watched closer.", "dry respect") },
                ["streak"] = new[] { new Line("moe_streak_1", "Such a night. My mother warned me.", "weary irony") },
                ["short"] = new[] { new Line("moe_short_1", "Don't worry. I'll still tip the doorman. A penny.", "dry") },
                ["danny_folds"] = new[] { new Line("moe_dfold_1", "Sensible. For a gangster.", "deadpan") },
                ["bluff_win"] = new[] { new Line("moe_bwin_1", "What did I have? Now nobody knows.", "mild, mucking the cards") },
                ["danny_big"] = new[] { new Line("moe_dbig_1", "Wonderful. Buy yourself a better tie.", "dry") },
            },
            ["frankie"] = new()
            {
                ["greet"] = new[] { new Line("frankie_greet_1", "Danny Mercer. My uncle speaks well of Rourke. Sit down.", "easy, sure of himself") },
                ["fold"] = new[] { new Line("frankie_fold_1", "Not worth my time.", "careless") },
                ["raise"] = new[] { new Line("frankie_raise_1", "Let's make it interesting.", "smooth, smiling") },
                ["bluff"] = new[] { new Line("frankie_bluff_1", "You don't want to see these.", "relaxed, certain") },
                ["win"] = new[] { new Line("frankie_win_1", "Thank you, gentlemen.", "gracious") },
                ["lose"] = new[] { new Line("frankie_lose_1", "Enjoy it. I'll have it back by midnight.", "unbothered") },
                ["complain"] = new[] { new Line("frankie_complain_1", "Rotten luck. It happens to the best of us.", "a thin smile") },
                ["at_danny"] = new[] { new Line("frankie_danny_1", "Nice hand. I'll remember it.", "cool, a little edge") },
                ["streak"] = new[] { new Line("frankie_streak_1", "A little dry spell. Nothing more.", "still confident") },
                ["short"] = new[] { new Line("frankie_short_1", "I've been lower. I came back.", "calm") },
                ["danny_folds"] = new[] { new Line("frankie_dfold_1", "Smart man. I had you.", "pleased") },
                ["bluff_win"] = new[] { new Line("frankie_bwin_1", "Never needed the cards.", "smug") },
                ["danny_big"] = new[] { new Line("frankie_dbig_1", "Well played. Don't get used to it.", "cool") },
            },
        };

        /// <summary>How likely a moment is to be remarked on at all (the big moments always are).</summary>
        static readonly Dictionary<string, float> Chance = new()
        {
            ["fold"] = .18f, ["raise"] = .45f, ["bluff"] = .5f, ["win"] = .55f, ["lose"] = .3f, ["complain"] = 1f, ["at_danny"] = .8f,
            ["streak"] = 1f, ["short"] = .9f, ["danny_folds"] = .7f, ["bluff_win"] = 1f, ["danny_big"] = 1f, ["greet"] = 1f
        };

        readonly Draw draw = new(7);
        readonly Dictionary<string, int> spoke = new();
        readonly HashSet<string> said = new();
        readonly HashSet<string> streakSaid = new(), shortSaid = new();
        /// <summary>Hands lost in a row (with money put in) by each card player, and who bet into Danny last.</summary>
        public readonly Dictionary<string, int> Losses = new();
        int beat;
        string lastSpeaker;

        public static string AudioName(Line l) => "voice/poker/" + l.Id;
        public static IEnumerable<(string who, string situation, Line line)> All() =>
            from p in Lines from s in p.Value from l in s.Value select (p.Key, s.Key, l);

        public void Reseed(int seed) => draw.Seed(seed);

        /// <summary>Picks a line for one of these moments (best first), or none.</summary>
        public (string who, Line line) Say(IEnumerable<(string who, string situation)> moments)
        {
            beat++;
            foreach (var (who, situation) in moments)
            {
                if (who == null || !Lines.TryGetValue(who, out var mine) || !mine.TryGetValue(situation, out var lines)) continue;
                if (who == lastSpeaker && situation is not ("complain" or "bluff_win" or "danny_big")) continue;
                if (spoke.TryGetValue(who, out int at) && beat - at < 3 && Chance[situation] < 1f) continue;
                if (draw.Float() > Chance[situation]) continue;
                var fresh = lines.Where(l => !said.Contains(l.Id)).ToList();
                if (fresh.Count == 0) { foreach (var l in lines) said.Remove(l.Id); fresh = lines.ToList(); }
                var line = draw.Pick(fresh);
                said.Add(line.Id);
                spoke[who] = beat;
                lastSpeaker = who;
                return (who, line);
            }
            return (null, null);
        }

        /// <summary>The moments a beat on show holds (the original's situations, with U004's).</summary>
        public List<(string who, string situation)> Moments(PokerPacing.Beat b, Holdem t, int danny)
        {
            var o = new List<(string, string)>();
            if (b.Kind == "action")
            {
                if (b.Player is "" or "danny") return o;
                if (b.Action == "fold") o.Add((b.Player, "fold"));
                else if (b.Action is "bet" or "raise" or "all_in") o.Add((b.Player, NothingMade(t, b.Seat) ? "bluff" : "raise"));
                var s = t.Seats[b.Seat];
                if (s.Stack > 0 && s.Stack < t.BigBlind * 6 && shortSaid.Add(b.Player)) o.Insert(0, (b.Player, "short"));
                return o;
            }
            if (b.Kind != "result") return o;
            var winners = t.Results.SelectMany(r => r.Winners).Distinct().ToList();
            int pot = t.Results.Sum(r => r.Amount), big = t.BigBlind * 20;
            bool dannyWon = winners.Contains(danny);
            if (dannyWon && pot >= big)
            {
                // somebody at the table says something about it: the one who lost most to him
                var loser = Enumerable.Range(0, t.Seats.Count).Where(i => i != danny && t.Seats[i].InHand && !t.Seats[i].Folded && t.Seats[i].Id != "danny")
                    .OrderByDescending(i => t.PutIn.TryGetValue(i, out int p) ? p : 0).DefaultIfEmpty(-1).First();
                if (loser < 0) loser = Enumerable.Range(0, t.Seats.Count).Where(i => i != danny && !t.Seats[i].Out && t.Seats[i].Id != "danny").DefaultIfEmpty(-1).First();
                if (loser >= 0) o.Add((t.Seats[loser].Id, "danny_big"));
            }
            for (int i = 0; i < t.Seats.Count; i++)
            {
                var s = t.Seats[i];
                if (i == danny || !s.InHand || s.Id == "danny") continue;
                int putIn = t.PutIn.TryGetValue(i, out int p) ? p : 0;
                if (winners.Contains(i))
                {
                    Losses[s.Id] = 0;
                    streakSaid.Remove(s.Id);
                    bool bluffed = !t.Shown && t.Board.Count >= 3 && HandRank.Category(HandRank.Score(s.Hole.Concat(t.Board))) == HandRank.HighCard && putIn > t.BigBlind;
                    o.Add((s.Id, bluffed ? "bluff_win" : "win"));
                }
                else if (putIn > (i == t.BbSeat ? t.BigBlind : i == t.SbSeat ? t.SmallBlind : 0))
                {
                    Losses[s.Id] = (Losses.TryGetValue(s.Id, out int n) ? n : 0) + 1;
                    if (Losses[s.Id] >= 3 && streakSaid.Add(s.Id)) { o.Insert(0, (s.Id, "streak")); continue; }
                    if (s.Folded) continue;
                    o.Add((s.Id, dannyWon ? "at_danny" : putIn >= big ? "complain" : "lose"));
                }
            }
            // the big moments first
            return o.OrderByDescending(m => Chance[m.Item2] >= 1f ? 1 : 0).ToList();
        }

        /// <summary>Danny folded to somebody's bet: the man who made it may have a word.</summary>
        public (string who, string situation)? DannyFolded(Holdem t, int danny)
        {
            var last = t.Events.LastOrDefault(e => e.What is "bet" or "raise" && e.Seat != danny);
            if (last == null || t.Seats[last.Seat].Id == "danny") return null;
            int pot = t.PotTotal();
            return last.To >= t.BigBlind * 3 || last.To * 3 >= pot ? (t.Seats[last.Seat].Id, "danny_folds") : null;
        }

        public void NewNight() { Losses.Clear(); streakSaid.Clear(); shortSaid.Clear(); said.Clear(); spoke.Clear(); lastSpeaker = null; }

        static bool NothingMade(Holdem t, int seat) =>
            seat >= 0 && t.Board.Count >= 3 && HandRank.Category(HandRank.Score(t.Seats[seat].Hole.Concat(t.Board))) == HandRank.HighCard;
    }
}
