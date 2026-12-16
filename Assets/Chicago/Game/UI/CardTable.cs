using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U004: the Copper Owl's back-room game on screen (the original's PokerView). The buy-in first (the stakes on three brass
    /// plates, then what Danny can afford); then the table: a plate for every player (name, temper, chips, what he just did),
    /// the button and the blinds, the hole cards (Danny's face up, the others' face down until a showdown), the bets, the board,
    /// the pot and any side pots. The game goes one beat at a time: each card player's action, each street of the board and the
    /// showdown stay on show until Space (one press, one beat). Danny's choices: 1 Fold, 2 Check / Call, 3 Bet / Raise to
    /// (Up / Down or the wheel change how much), 4 All in. Esc or E gets up (mid-hand, after asking: what is in the pot is lost).
    /// The rules and the money are PokerNight's and Holdem's; this only shows them and asks.
    /// </summary>
    public class CardTable
    {
        enum Phases { Closed, BuyIn, Play, Over, LeaveAsk }

        public Func<int> Money;
        public Action<int> Pay, Receive;
        public Action<string, float> Sound;
        public Action<string, PokerTalk.Line> Remark;
        public Action HandOver, Closed;

        readonly RectTransform root, table, buyIn, ask, historyBox;
        readonly Text banner, prompt, remark, pot, controls, plaque, buyText, buyChoices, askText, overText, historyText, levelText;
        readonly Image[] levelPlates = new Image[3];
        readonly Seat[] seats = new Seat[5];
        readonly Felt.Card[] board = new Felt.Card[5];
        readonly Image button;
        readonly RectTransform potChip;
        PokerNight night;
        public readonly PokerPacing Pacing = new();
        public readonly PokerTalk Talk = new();
        Phases phase;
        float think;
        int raiseTo;
        readonly List<string> history = new();
        int lastHandSeen = -1;
        string reason = "";
        readonly Draw pace = new(11);

        class Seat
        {
            public RectTransform Plate, Bet;
            public Image Back, Marker;
            public Text Name, Temper, Chips, Did;
            public Felt.Card[] Hole = new Felt.Card[2];
            public Vector2[] HoleAt = new Vector2[2];
            public (Image chip, Text label) BetChip;
            public Vector2 At, BetAt;
        }

        static readonly Vector2[] SlotAt = { new(0, -232), new(-468, -10), new(-250, 212), new(250, 212), new(468, -10) };
        static readonly Vector2[] BetAtSlot = { new(150, -128), new(-292, -70), new(-160, 120), new(160, 120), new(292, -70) };

        public bool Open => phase != Phases.Closed;
        /// <summary>A player's turn is on show, or Danny's to act: the table holds the keys either way.</summary>
        public bool Seated => night != null && night.Seated;

        static T Put<T>(T c, Vector2 pos, Vector2? size = null) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = pos;
            if (size != null) r.sizeDelta = size.Value;
            return c;
        }

        public CardTable(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Card table", 45, true);
            root = UiKit.Node(canvas.transform, "Card table").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("0b0807"), .9f)).Fill();

            table = UiKit.Node(root, "Table");
            table.anchorMin = table.anchorMax = table.pivot = new Vector2(.5f, .5f);
            table.anchoredPosition = new Vector2(-96, 8);
            table.localScale = Vector3.one * .86f;
            UiKit.Picture(table, "ui/poker_felt", new Vector2(960, 440));
            plaque = Put(UiKit.Label(table, "", 15, UiKit.GiltDim, UiKit.Serif, TextAnchor.MiddleCenter), new Vector2(0, 182), new Vector2(500, 24));
            for (int i = 0; i < 5; i++)
            {
                board[i] = Felt.MakeCard(table, .92f);
                Put(board[i].Root, new Vector2((i - 2) * 76, 30));
            }
            pot = Put(UiKit.Label(table, "", 20, UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter), new Vector2(0, -50), new Vector2(600, 28));
            UiKit.Outline(pot);
            var pc = Felt.Chip(table, 100, 34);
            potChip = pc.chip.rectTransform;
            potChip.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++) seats[i] = MakeSeat(i);
            button = Put(UiKit.Picture(table, "ui/dealer_button", new Vector2(30, 30)), Vector2.zero);

            banner = Put(UiKit.Label(root, "", 24, UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter), new Vector2(-96, 322), new Vector2(1000, 34));
            UiKit.Outline(banner);
            remark = Put(UiKit.Label(root, "", 18, UiKit.Warm, UiKit.Serif, TextAnchor.MiddleCenter), new Vector2(-96, 290), new Vector2(1000, 28));
            UiKit.Outline(remark);
            prompt = Put(UiKit.Label(root, "", 15, UiKit.Copper, UiKit.Plain, TextAnchor.MiddleCenter), new Vector2(-96, -300), new Vector2(900, 24));
            controls = Put(UiKit.Label(root, "", 17, UiKit.Cream, UiKit.Plain, TextAnchor.MiddleCenter), new Vector2(-96, -330), new Vector2(1100, 26));

            historyBox = UiKit.Node(root, "History");
            historyBox.anchorMin = historyBox.anchorMax = historyBox.pivot = new Vector2(1, .5f);
            historyBox.anchoredPosition = new Vector2(-14, 20);
            historyBox.sizeDelta = new Vector2(300, 520);
            UiKit.Box(historyBox, UiKit.Fade(UiKit.Hex("120e0b"), .85f)).Fill();
            UiKit.Label(historyBox, "THE HAND SO FAR", 14, UiKit.Copper, UiKit.SerifBold, TextAnchor.UpperLeft).At(new Vector2(0, 1), new Vector2(12, 10), new Vector2(276, 20));
            historyText = UiKit.Label(historyBox, "", 14, UiKit.Dim, UiKit.Plain, TextAnchor.UpperLeft).At(new Vector2(0, 1), new Vector2(12, 36), new Vector2(276, 470));
            historyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            historyText.verticalOverflow = VerticalWrapMode.Truncate;
            historyText.lineSpacing = 1.05f;

            buyIn = UiKit.Node(root, "Buy-in");
            buyIn.anchorMin = buyIn.anchorMax = buyIn.pivot = new Vector2(.5f, .5f);
            buyIn.sizeDelta = new Vector2(640, 380);
            UiKit.Box(buyIn, UiKit.Fade(UiKit.Hex("15100c"), .96f)).Fill();
            UiKit.Rim(buyIn).Fill();
            UiKit.Label(buyIn, "THE BACK ROOM GAME", 26, UiKit.Copper, UiKit.SerifBold, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1), new Vector2(0, 22), new Vector2(600, 36));
            buyText = UiKit.Label(buyIn, "", 16, UiKit.Cream, UiKit.Serif, TextAnchor.UpperCenter).At(new Vector2(.5f, 1), new Vector2(0, 66), new Vector2(580, 80));
            buyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                levelPlates[i] = UiKit.Box(buyIn, UiKit.Fade(UiKit.Gilt, .15f)).At(new Vector2(.5f, 1), new Vector2((i - 1) * 196, 160), new Vector2(184, 44));
                levelPlates[i].raycastTarget = true;
                var b = levelPlates[i].gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { if (night != null && night.SetLevel(k)) { Sound?.Invoke("poker/chips", -10f); RefreshBuyIn(); } });
                UiKit.Label(levelPlates[i].transform, PokerNight.Levels[i].Name, 16, UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter).Fill();
            }
            levelText = UiKit.Label(buyIn, "", 14, UiKit.Dim, UiKit.Plain, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1), new Vector2(0, 212), new Vector2(600, 22));
            buyChoices = UiKit.Label(buyIn, "", 19, UiKit.Gilt, UiKit.SerifBold, TextAnchor.UpperCenter).At(new Vector2(.5f, 1), new Vector2(0, 246), new Vector2(600, 80));
            UiKit.Label(buyIn, "Left / Right   the stakes        1 2 3   buy in        Esc   not tonight", 14, UiKit.Dim, UiKit.Plain, TextAnchor.MiddleCenter)
                .At(new Vector2(.5f, 0), new Vector2(0, -24), new Vector2(600, 22));

            ask = UiKit.Node(root, "Leave?");
            ask.anchorMin = ask.anchorMax = ask.pivot = new Vector2(.5f, .5f);
            ask.sizeDelta = new Vector2(560, 150);
            UiKit.Box(ask, UiKit.Fade(UiKit.Hex("15100c"), .97f)).Fill();
            UiKit.Rim(ask).Fill();
            askText = UiKit.Label(ask, "", 18, UiKit.Cream, UiKit.Serif, TextAnchor.MiddleCenter).Fill(18);
            askText.horizontalOverflow = HorizontalWrapMode.Wrap;
            overText = Put(UiKit.Label(root, "", 20, UiKit.Warm, UiKit.Serif, TextAnchor.MiddleCenter), new Vector2(-96, -10), new Vector2(800, 80));
            UiKit.Outline(overText);
            root.gameObject.SetActive(false);
        }

        Seat MakeSeat(int slot)
        {
            var s = new Seat { At = SlotAt[slot], BetAt = BetAtSlot[slot] };
            s.Back = Put(UiKit.Box(table, UiKit.Fade(UiKit.Hex("120d0a"), .9f)), s.At, new Vector2(216, 66));
            s.Plate = s.Back.rectTransform;
            s.Marker = UiKit.Box(s.Plate, UiKit.Fade(UiKit.Copper, 0));
            s.Marker.rectTransform.anchorMin = new Vector2(0, 0); s.Marker.rectTransform.anchorMax = new Vector2(1, 0);
            s.Marker.rectTransform.sizeDelta = new Vector2(0, 3);
            s.Name = UiKit.Label(s.Plate, "", 17, UiKit.Cream, UiKit.SerifBold).At(new Vector2(0, 1), new Vector2(10, 4), new Vector2(200, 22));
            s.Temper = UiKit.Label(s.Plate, "", 13, UiKit.Dim, UiKit.Serif, TextAnchor.MiddleRight).At(new Vector2(1, 1), new Vector2(-10, 4), new Vector2(120, 22));
            s.Chips = UiKit.Label(s.Plate, "", 16, UiKit.Gilt, UiKit.SerifBold).At(new Vector2(0, 1), new Vector2(10, 28), new Vector2(100, 22));
            s.Did = UiKit.Label(s.Plate, "", 14, UiKit.Warm, UiKit.Plain, TextAnchor.MiddleRight).At(new Vector2(1, 1), new Vector2(-10, 30), new Vector2(150, 22));
            float cardsY = slot == 0 ? 72 : slot is 2 or 3 ? -72 : 72;
            float scale = slot == 0 ? 1f : .7f;
            for (int k = 0; k < 2; k++)
            {
                s.Hole[k] = Felt.MakeCard(table, scale);
                s.HoleAt[k] = s.At + new Vector2((k - .5f) * (slot == 0 ? 78 : 54), cardsY);
                Put(s.Hole[k].Root, s.HoleAt[k]);
            }
            s.BetChip = Felt.Chip(table, 10, 28);
            Put(s.BetChip.chip, s.BetAt);
            s.Bet = s.BetChip.chip.rectTransform;
            return s;
        }

        // ------------------------------------------------------------------ opening and closing

        public void Show(PokerNight n)
        {
            night = n;
            root.gameObject.SetActive(true);
            phase = Phases.BuyIn;
            history.Clear();
            reason = "";
            RefreshBuyIn();
            Draw();
        }

        void RefreshBuyIn()
        {
            int money = Money();
            string why = night.CannotSit(money);
            var tonight = night.PlayersTonight();
            string who = tonight.Count == 0 ? "Nobody's at the table." : string.Join(", ", tonight.Select(p => p.Name)) + " are in tonight.";
            if (night.Gone.Count > 0) who += $" {string.Join(" and ", night.Gone.Keys.Select(id => PokerNight.Person(id)?.Name))} went home cleaned out.";
            buyText.text = $"Five-card nothing fancy: Texas Hold'em, table stakes, no house cut and no credit. {who}\nYou have {Rackets.Dollars(money)}.";
            for (int i = 0; i < 3; i++) levelPlates[i].color = UiKit.Fade(UiKit.Gilt, i == night.LevelIndex ? .42f : .1f);
            var l = PokerNight.Levels[night.LevelIndex];
            levelText.text = $"Blinds {Felt.Short(l.Sb)} and {Felt.Short(l.Bb)}  -  buy in for {Rackets.Dollars(l.BuyIns[0])} to {Rackets.Dollars(l.BuyIns[^1])}";
            if (why != "") { buyChoices.text = why; buyChoices.color = UiKit.Tired; return; }
            var choices = night.BuyInChoices(money);
            buyChoices.color = UiKit.Gilt;
            buyChoices.text = string.Join("      ", choices.Select((a, i) => $"{i + 1}   {Rackets.Dollars(a)}"));
        }

        void Close()
        {
            phase = Phases.Closed;
            root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// <summary>Gets Danny up from the table at once (the room closes, he is hurt, the save loads): every chip comes home.</summary>
        public void Abandon()
        {
            if (phase == Phases.Closed) return;
            if (night != null && night.Seated) Receive(night.Leave());
            Close();
        }

        // ------------------------------------------------------------------ every frame

        public void Update(float dt)
        {
            if (phase == Phases.Closed) return;
            Keys();
            if (phase == Phases.Play && night.Seated)
            {
                if (!Pacing.Waiting && night.Table.Running && night.AiToAct)
                {
                    think -= dt;
                    if (think <= 0)
                    {
                        var (seat, kind, _) = night.AiTurn();
                        if (seat >= 0 && kind is "call" or "bet" or "raise" or "all_in") Sound?.Invoke("poker/chips", -6f);
                        ReadBeats();
                        think = pace.Range(.45f, .85f);
                    }
                }
                else if (!Pacing.Waiting && !night.Table.Running) NextHand();
            }
            Draw();
        }

        void Keys()
        {
            var mouse = Mouse.current;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0;
            switch (phase)
            {
                case Phases.BuyIn:
                    if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.E)) { Close(); return; }
                    if (GameInput.Pressed(Key.LeftArrow) && night.SetLevel(night.LevelIndex - 1)) { Sound?.Invoke("poker/chips", -10f); RefreshBuyIn(); }
                    if (GameInput.Pressed(Key.RightArrow) && night.SetLevel(night.LevelIndex + 1)) { Sound?.Invoke("poker/chips", -10f); RefreshBuyIn(); }
                    int n = Number();
                    if (n >= 1) BuyIn(n - 1);
                    return;
                case Phases.LeaveAsk:
                    if (GameInput.Pressed(Key.Enter) || GameInput.Pressed(Key.NumpadEnter) || GameInput.Pressed(Key.Y)) GetUp();
                    else if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.N) || GameInput.Pressed(Key.E)) phase = Phases.Play;
                    return;
                case Phases.Over:
                    if (GameInput.Pressed(Key.Space) || GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.E)) GetUp();
                    return;
            }
            // play
            if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.E)) { AskLeave(); return; }
            if (GameInput.Pressed(Key.Space))
            {
                var was = Pacing.Current;
                if (was != null)
                {
                    var next = Pacing.Continue();
                    if (next != null) OnBeat(next);
                    else if (was.Kind == "result") NextHand();
                }
                return;
            }
            if (Pacing.Waiting || !night.Table.Running || night.Table.ToAct != night.Danny) return;
            var l = night.Table.LegalFor(night.Danny);
            int step = night.BigBlind;
            if (GameInput.Pressed(Key.UpArrow) || GameInput.Pressed(Key.Equals) || GameInput.Pressed(Key.NumpadPlus) || wheel > 0) raiseTo += step;
            if (GameInput.Pressed(Key.DownArrow) || GameInput.Pressed(Key.Minus) || GameInput.Pressed(Key.NumpadMinus) || wheel < 0) raiseTo -= step;
            if (l.MaxTo > 0) raiseTo = Mathf.Clamp(raiseTo, l.MinTo, l.MaxTo);
            switch (Number())
            {
                case 1: Act("fold"); break;
                case 2: Act(l.Check ? "check" : "call"); break;
                case 3: if (l.Bet || l.Raise) Act(raiseTo >= l.MaxTo ? "all_in" : l.Bet ? "bet" : "raise", raiseTo); break;
                case 4: if (l.AllIn > 0) Act("all_in"); break;
            }
        }

        static int Number()
        {
            var k = Keyboard.current;
            if (k == null) return -1;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 1;
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 2;
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 3;
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) return 4;
            return -1;
        }

        // ------------------------------------------------------------------ the game

        void BuyIn(int choice)
        {
            int money = Money();
            var choices = night.BuyInChoices(money);
            if (night.CannotSit(money) != "" || choice >= choices.Count) return;
            int amount = choices[choice];
            if (!night.SitDown(amount, money)) return;
            Pay(amount);
            Sound?.Invoke("poker/chips", -4f);
            phase = Phases.Play;
            history.Clear();
            history.Add($"You buy in for {Rackets.Dollars(amount)} at {night.LevelName.ToLowerInvariant()}.");
            // a regular says hello (the one who knows Danny best by the table's own record)
            var greeter = night.Table.Seats.Where(s => s.Id != "danny" && !s.Out).Select(s => s.Id).OrderBy(id => night.Record.AgainstDanny.ContainsKey(id) ? 0 : 1).FirstOrDefault();
            if (greeter != null) Say(Talk.Say(new[] { (greeter, "greet") }));
            NextHand();
        }

        void NextHand()
        {
            if (!night.Seated) return;
            if (!night.NextHand())
            {
                reason = night.Closing ? "Gus is turning the chairs up. The game's breaking up for the night."
                    : night.Table.Seats[night.Danny].Out ? "You're cleaned out. Red pushes your empty chair back with his foot."
                    : "Nobody left to play you. They've gone home.";
                phase = Phases.Over;
                history.Add(reason);
                return;
            }
            var t = night.Table;
            Pacing.NewHand();
            lastHandSeen = t.HandNo;
            history.Clear();
            history.Add($"Hand {night.Record.Hands}. {t.Seats[t.Button].Name} deals.");
            foreach (var e in t.Events.Where(e => e.What is "small blind" or "big blind"))
                history.Add($"{Who(t, e.Seat)} {(t.Seats[e.Seat].Id == "danny" ? "post" : "posts")} the {e.What}, {Felt.Short(e.Amount)}.");
            var late = t.Seats.FirstOrDefault(s => s.Joined && !s.Out);
            if (late != null)
            {
                history.Add($"{late.Name} pulls up the empty chair.");
                late.Joined = false;
                Say(Talk.Say(new[] { (late.Id, "greet") }));
            }
            Sound?.Invoke("poker/shuffle", -6f);
            // the hole cards come off the deck
            int k = 0;
            for (int i = 0; i < t.Seats.Count && i < 5; i++)
            {
                var seat = seats[SlotOf(i)];
                if (!t.Seats[i].InHand) continue;
                for (int h = 0; h < 2; h++) Slide.Go(seat.Hole[h].Root, Vector2.zero, seat.HoleAt[h], .18f + .05f * k++);
            }
            Sound?.Invoke("poker/cards", -6f);
            think = pace.Range(.5f, .9f);
            var l = t.LegalFor(night.Danny);
            raiseTo = l.MinTo;
            ReadBeats();
        }

        void Act(string kind, int to = 0)
        {
            var t = night.Table;
            int before = t.Events.Count;
            if (!night.DannyActs(kind, to)) return;
            var mine = t.Events.Skip(before).FirstOrDefault(e => e.Seat == night.Danny && e.What is "fold" or "check" or "call" or "bet" or "raise");
            if (mine != null) history.Add("You: " + PokerPacing.ActionBeat(t, mine).Text.ToLowerInvariant());
            if (kind is "call" or "bet" or "raise" or "all_in") Sound?.Invoke("poker/chips", -4f);
            if (kind == "fold")
            {
                Sound?.Invoke("poker/cards", -10f);
                var m = Talk.DannyFolded(t, night.Danny);
                if (m != null) Say(Talk.Say(new[] { m.Value }));
            }
            think = pace.Range(.45f, .85f);
            ReadBeats();
        }

        void ReadBeats()
        {
            var b = Pacing.Read(night.Table, night.Danny);
            if (b != null) OnBeat(b);
        }

        void OnBeat(PokerPacing.Beat b)
        {
            var t = night.Table;
            switch (b.Kind)
            {
                case "action": history.Add($"{b.Name}: {b.Text.ToLowerInvariant()}"); break;
                case "deal":
                    history.Add(b.Text);
                    Sound?.Invoke("poker/reveal", -6f);
                    for (int i = b.Shown - b.Cards.Count; i < b.Shown; i++) Slide.Go(board[i].Root, new Vector2(0, 260), new Vector2((i - 2) * 76, 30), .22f);
                    break;
                case "silence":
                    Sound?.Invoke("gaming/chair", -14f);
                    break;
                case "result":
                    history.Add(b.Text);
                    Sound?.Invoke("poker/pot", -4f);
                    Record(t);
                    // the pot goes to the (first) winner
                    var w = t.Results.Count > 0 ? t.Results[0].Winners[0] : -1;
                    if (w >= 0 && w < 5) { Felt.SetChip((potChip.GetComponent<Image>(), potChip.GetComponentInChildren<Text>()), t.Results.Sum(r => r.Amount)); Slide.Go(potChip, new Vector2(0, -50), seats[SlotOf(w)].At, .45f, true); }
                    HandOver?.Invoke();
                    break;
            }
            Say(Talk.Say(Talk.Moments(b, t, night.Danny)));
            if (b.Kind == "silence") remark.text = b.Text;
        }

        void Record(Holdem t)
        {
            var r = night.Record;
            int dannyWon = t.Seats[night.Danny].Won, dannyPut = t.PutIn.TryGetValue(night.Danny, out int p) ? p : 0, net = dannyWon - dannyPut;
            if (dannyWon > 0 && t.Results.Sum(x => x.Amount) >= t.BigBlind * 20) r.BigPots++;
            // who lost to Danny this hand, and who took his money
            for (int i = 0; i < t.Seats.Count; i++)
            {
                var s = t.Seats[i];
                if (i == night.Danny || s.Id == "danny" || !s.InHand) continue;
                int theirs = s.Won - (t.PutIn.TryGetValue(i, out int q) ? q : 0);
                if (net > 0 && theirs < 0) r.AgainstDanny[s.Id] = (r.AgainstDanny.TryGetValue(s.Id, out int a) ? a : 0) + theirs;
                if (net < 0 && theirs > 0) r.AgainstDanny[s.Id] = (r.AgainstDanny.TryGetValue(s.Id, out int c) ? c : 0) + Math.Min(theirs, -net);
            }
        }

        void Say((string who, PokerTalk.Line line) said)
        {
            if (said.line == null) return;
            remark.text = $"{PokerNight.Person(said.who)?.Name}:  \"{said.line.Text}\"";
            Remark?.Invoke(said.who, said.line);
        }

        void AskLeave()
        {
            if (!night.Seated) { Close(); return; }
            var (inHand, inPot, takes) = night.LeaveTerms();
            if (!inHand) { GetUp(); return; }
            askText.text = $"You're still in this hand with {Rackets.Dollars(inPot)} in the pot. Get up now and it stays there; you take {Rackets.Dollars(takes)} home.\n\nEnter or Y   get up        Esc or N   stay";
            phase = Phases.LeaveAsk;
        }

        void GetUp()
        {
            if (night.Seated)
            {
                int chips = night.Leave();
                Receive(chips);
                Sound?.Invoke("gaming/chair", -8f);
            }
            Close();
        }

        // ------------------------------------------------------------------ pictures

        static string Who(Holdem t, int seat) => t.Seats[seat].Id == "danny" ? "You" : t.Seats[seat].Name;

        int SlotOf(int seat)
        {
            var t = night.Table;
            int n = t.Seats.Count;
            return ((seat - night.Danny) % n + n) % n;
        }

        void Draw()
        {
            buyIn.gameObject.SetActive(phase == Phases.BuyIn);
            ask.gameObject.SetActive(phase == Phases.LeaveAsk);
            bool playing = night != null && night.Seated && phase is Phases.Play or Phases.LeaveAsk or Phases.Over;
            table.gameObject.SetActive(playing);
            historyBox.gameObject.SetActive(playing);
            overText.text = phase == Phases.Over ? reason + "\n\nSpace   get up" : "";
            if (!playing)
            {
                banner.text = remark.text = prompt.text = controls.text = "";
                return;
            }
            var t = night.Table;
            var beat = Pacing.Current;
            var marks = t.Shown && Pacing.HandsShown ? Marks(t) : null;
            plaque.text = $"{night.LevelName}  -  blinds {Felt.Short(t.SmallBlind)} / {Felt.Short(t.BigBlind)}";
            for (int slot = 0; slot < 5; slot++)
            {
                int seat = SeatAt(slot);
                var s = seats[slot];
                bool here = seat >= 0 && !t.Seats[seat].Out;
                s.Plate.gameObject.SetActive(here);
                if (!here)
                {
                    foreach (var c in s.Hole) c.Root.gameObject.SetActive(false);
                    s.Bet.gameObject.SetActive(false);
                    continue;
                }
                var p = t.Seats[seat];
                bool danny = seat == night.Danny;
                s.Name.text = danny ? "Danny Mercer" : p.Name;
                var reg = PokerNight.Person(p.Id);
                s.Temper.text = danny ? "" : reg?.Temper;
                s.Chips.text = Rackets.Dollars(p.Stack);
                bool acting = beat != null ? beat.Seat == seat && beat.Kind is "action" or "silence" : t.Running && t.ToAct == seat;
                s.Marker.color = UiKit.Fade(UiKit.Copper, acting ? 1f : 0f);
                s.Back.color = UiKit.Fade(acting ? UiKit.Hex("3a2716") : UiKit.Hex("120d0a"), .92f);
                s.Did.text = LastDid(t, seat, beat);
                s.Name.color = p.Folded && p.InHand && t.HandNo == lastHandSeen ? UiKit.Dim : UiKit.Cream;
                for (int k = 0; k < 2; k++)
                {
                    var c = s.Hole[k];
                    bool dealt = p.InHand && p.Hole.Count > k && !(p.Folded && !danny);
                    if (!dealt) { c.Root.gameObject.SetActive(false); continue; }
                    bool up = danny || (marks != null && !p.Folded);
                    string mark = marks != null && marks.TryGetValue(seat, out var m) && m.five.Contains(p.Hole[k]) ? m.winner ? "win" : "best" : "";
                    Felt.Show(c, p.Hole[k], up, mark);
                    c.Root.gameObject.SetActive(true);
                    c.Face.color = danny && p.Folded ? new Color(1, 1, 1, .45f) : Color.white;
                }
                int shownBet = ShownBet(t, seat);
                Felt.SetChip(s.BetChip, shownBet);
            }
            for (int i = 0; i < 5; i++)
            {
                bool showing = i < Pacing.Revealed && i < t.Board.Count;
                board[i].Root.gameObject.SetActive(showing);
                if (!showing) continue;
                string mark = "";
                if (marks != null) foreach (var m in marks.Values) if (m.five.Contains(t.Board[i])) { mark = m.winner ? "win" : mark == "" ? "best" : mark; if (m.winner) break; }
                Felt.Show(board[i], t.Board[i], true, mark);
            }
            int bseat = t.Button;
            if (bseat >= 0 && bseat < t.Seats.Count) { button.gameObject.SetActive(true); button.rectTransform.anchoredPosition = seats[SlotOf(bseat)].At + new Vector2(124, 20); }
            else button.gameObject.SetActive(false);
            int inPot = t.Running ? t.PotTotal() : 0;
            var pots = t.Running ? t.Pots() : new List<Holdem.Pot>();
            pot.text = !t.Running ? "" : pots.Count > 1 && t.Seats.Any(s => s.AllIn && s.InHand) ? $"Pot {Rackets.Dollars(inPot)}   ({string.Join(", ", pots.Skip(1).Select((x, i) => $"side pot {Rackets.Dollars(x.Amount)}"))})" : $"Pot {Rackets.Dollars(inPot)}";

            banner.text = beat == null ? (t.Running && t.ToAct == night.Danny ? "Your turn." : "") : beat.Kind == "action" ? $"{beat.Name}  -  {beat.Text}" : beat.Kind == "silence" ? "..." : beat.Text;
            banner.color = beat?.Kind == "result" ? Felt.Gold : UiKit.Cream;
            prompt.text = beat != null ? "Space   Continue" : "";
            controls.text = Controls(t, beat);
            historyText.text = string.Join("\n", history.Skip(Math.Max(0, history.Count - 22)));
        }

        int SeatAt(int slot)
        {
            var t = night.Table;
            int n = t.Seats.Count;
            if (slot >= n) return -1;
            return (night.Danny + slot) % n;
        }

        /// <summary>The bet in front of a seat as the beats on show have it (what the table has done since stays hidden).</summary>
        int ShownBet(Holdem t, int seat) => t.Running ? t.Seats[seat].Bet : 0;

        string LastDid(Holdem t, int seat, PokerPacing.Beat beat)
        {
            var p = t.Seats[seat];
            if (!p.InHand) return t.HandNo > 0 ? "sitting out" : "";
            if (p.Folded) return "folded";
            if (p.AllIn) return "all in";
            if (beat != null && beat.Seat == seat && beat.Kind == "action") return beat.Text.ToLowerInvariant();
            return "";
        }

        string Controls(Holdem t, PokerPacing.Beat beat)
        {
            if (phase == Phases.LeaveAsk || phase == Phases.Over) return "";
            if (beat != null || !t.Running || t.ToAct != night.Danny) return "Esc   get up from the table";
            var l = t.LegalFor(night.Danny);
            var parts = new List<string> { "1  Fold", l.Check ? "2  Check" : $"2  Call {Rackets.Dollars(l.Call)}" };
            if (l.Bet || l.Raise) parts.Add($"3  {(l.Bet ? "Bet" : "Raise to")} {Rackets.Dollars(raiseTo)}  (Up / Down)");
            if (l.AllIn > 0) parts.Add($"4  All in ({Rackets.Dollars(l.AllIn)})");
            parts.Add("Esc  get up");
            return string.Join("      ", parts);
        }

        static Dictionary<int, (List<int> five, bool winner)> Marks(Holdem t)
        {
            var o = new Dictionary<int, (List<int>, bool)>();
            if (!t.Shown || t.Board.Count < 5) return o;
            var winners = new HashSet<int>(t.Results.SelectMany(r => r.Winners));
            for (int i = 0; i < t.Seats.Count; i++)
            {
                var s = t.Seats[i];
                if (!s.InHand || s.Folded) continue;
                var cards = s.Hole.Concat(t.Board).ToList();
                o[i] = (HandRank.BestFive(cards), winners.Contains(i));
            }
            return o;
        }
    }
}
