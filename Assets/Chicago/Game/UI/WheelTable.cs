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
    /// U004: Leo's wheel on screen (the original's RouletteView and RouletteMotion): the bowl at the left with its head
    /// turning and the ball, the single-zero layout on the baize at the right, the chip tray, the last numbers, Danny's money
    /// and what he has down. Click the layout to put a chip down (on a line for a split, a corner for four, the bottom edge
    /// for a street or a line), right-click to take one back. 1-5 the chip, Backspace takes everything back, R the same
    /// again, P the pace, Esc or E steps away (chips not yet called come back). Leo runs the rounds; the number is the table's.
    /// </summary>
    public class WheelTable
    {
        public Func<int> Money;
        public Action<int> Pay, Receive;
        public Action<string, float> Sound;
        public Action<string> Speak;
        public Action<int, int> Settled;   // staked, paid
        public Action Closed;

        const float Cell = 44, Row = 56, Zero = 40, Band = 36, GridW = Zero + 12 * Cell + Cell, GridH = 3 * Row + 2 * Band;
        const float Track = .88f, Pocket = .593f, RotorK = .78f, BowlR = 170;

        readonly RectTransform root, grid, chipsLayer, wheel, rotor, ball, hover;
        readonly Text status, money, last, remark, tray, help, result;
        readonly List<GameObject> chipPool = new();
        readonly Image[] numberCells = new Image[37];
        RouletteTable table;
        Roulette danny;
        bool open;
        int chip = 5;
        string said = "";
        float resultUntil, remarkUntil;
        readonly Draw lines = new(23);
        int staked;

        // the wheel's motion (the original's RouletteMotion, simplified): angles clockwise on screen, 0 to the right
        float rotorAngle, rotorSpeed = .22f, kickLeft, ballAngle = -Mathf.PI / 2, ballR = Pocket, ballSpeed, ballRel = -Mathf.PI / 2, dropT, dropTime = 3.6f, dropFrom, dropTo;
        enum Ball { Pocket, Track, Drop }
        Ball ballState = Ball.Pocket;

        public bool Open => open;

        public WheelTable(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Roulette", 45, true);
            root = UiKit.Node(canvas.transform, "Roulette").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("0b0807"), .9f)).Fill();

            wheel = UiKit.Node(root, "Wheel");
            wheel.anchorMin = wheel.anchorMax = wheel.pivot = new Vector2(.5f, .5f);
            wheel.anchoredPosition = new Vector2(-420, 40);
            UiKit.Picture(wheel, "ui/roulette_bowl", Vector2.one * BowlR * 2);
            rotor = UiKit.Picture(wheel, "ui/roulette_rotor", Vector2.one * BowlR * 2 * RotorK).rectTransform;
            ball = UiKit.Picture(wheel, "ui/roulette_ball", new Vector2(13, 13)).rectTransform;

            var felt = UiKit.Picture(root, "ui/roulette_felt", new Vector2(720, 320)).rectTransform;
            felt.anchoredPosition = new Vector2(190, 40);
            grid = UiKit.Node(felt, "Layout");
            grid.anchorMin = grid.anchorMax = grid.pivot = new Vector2(.5f, .5f);
            grid.sizeDelta = new Vector2(GridW, GridH);
            BuildLayout();
            chipsLayer = UiKit.Node(grid, "Chips");
            chipsLayer.anchorMin = chipsLayer.anchorMax = chipsLayer.pivot = new Vector2(0, 1);
            hover = UiKit.Box(grid, UiKit.Fade(UiKit.Cream, .25f)).rectTransform;
            hover.anchorMin = hover.anchorMax = new Vector2(0, 1);
            hover.sizeDelta = new Vector2(16, 16);
            var catcher = UiKit.Box(grid, new Color(0, 0, 0, 0));
            catcher.raycastTarget = true;
            catcher.rectTransform.anchorMin = Vector2.zero; catcher.rectTransform.anchorMax = Vector2.one;
            catcher.rectTransform.offsetMin = catcher.rectTransform.offsetMax = Vector2.zero;
            var clicks = catcher.gameObject.AddComponent<Clicks>();
            clicks.Clicked = Clicked;
            clicks.Hover = p =>
            {
                string k = p == null ? "" : KeyAt(p.Value);
                hover.gameObject.SetActive(k != "");
                if (k != "") hover.anchoredPosition = Flip(Centre(k));
            };

            status = Label(new Vector2(-420, 260), 26, UiKit.Cream, UiKit.SerifBold, 500);
            result = Label(new Vector2(-420, -170), 28, Felt.Gold, UiKit.SerifBold, 520);
            last = Label(new Vector2(190, 230), 17, UiKit.Dim, UiKit.Serif, 720);
            money = Label(new Vector2(190, -150), 18, UiKit.Cream, UiKit.Serif, 720);
            tray = Label(new Vector2(190, -185), 18, UiKit.Gilt, UiKit.SerifBold, 720);
            remark = Label(new Vector2(0, 300), 18, UiKit.Warm, UiKit.Serif, 1100);
            help = Label(new Vector2(0, -320), 15, UiKit.Dim, UiKit.Plain, 1200);
            help.text = "Click   put a chip down      Right-click   take one back      1-5   chip      Backspace   take all back      R   same again      P   pace      Esc   step away";
            root.gameObject.SetActive(false);
        }

        Text Label(Vector2 at, int size, Color c, Font f, float w)
        {
            var t = UiKit.Label(root, "", size, c, f, TextAnchor.MiddleCenter);
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = at;
            r.sizeDelta = new Vector2(w, 32);
            UiKit.Outline(t);
            return t;
        }

        static Vector2 Flip(Vector2 p) => new(p.x, -p.y);

        void Cell_(Vector2 topLeft, Vector2 size, Color fill, string text, int fontSize = 18, Color? ink = null)
        {
            var b = UiKit.Box(grid, UiKit.Hex("e9dcb6"));
            var r = b.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = Flip(topLeft);
            r.sizeDelta = size;
            var inner = UiKit.Box(r, fill);
            inner.rectTransform.anchorMin = Vector2.zero; inner.rectTransform.anchorMax = Vector2.one;
            inner.rectTransform.offsetMin = Vector2.one * 1.5f; inner.rectTransform.offsetMax = -Vector2.one * 1.5f;
            UiKit.Label(inner.transform, text, fontSize, ink ?? UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter).Fill();
            if (text.Length > 0 && int.TryParse(text, out int n) && n >= 0 && n <= 36) numberCells[n] = inner;
        }

        static readonly Color Green = UiKit.Hex("1f5a37"), RedCell = UiKit.Hex("9e2a22"), BlackCell = UiKit.Hex("1d1b1e"), Baize = UiKit.Hex("24603d");

        void BuildLayout()
        {
            Cell_(new Vector2(0, 0), new Vector2(Zero, 3 * Row), Green, "0");
            for (int n = 1; n <= 36; n++)
            {
                int col = (n - 1) / 3, row = 2 - (n - 1) % 3;
                Cell_(new Vector2(Zero + col * Cell, row * Row), new Vector2(Cell, Row), Roulette.Reds.Contains(n) ? RedCell : BlackCell, n.ToString());
            }
            for (int r = 0; r < 3; r++) Cell_(new Vector2(Zero + 12 * Cell, r * Row), new Vector2(Cell, Row), Baize, "2 to 1", 12);
            for (int d = 0; d < 3; d++) Cell_(new Vector2(Zero + d * 4 * Cell, 3 * Row), new Vector2(4 * Cell, Band), Baize, new[] { "1st 12", "2nd 12", "3rd 12" }[d], 16);
            string[] even = { "1-18", "Even", "Red", "Black", "Odd", "19-36" };
            for (int i = 0; i < 6; i++)
                Cell_(new Vector2(Zero + i * 2 * Cell, 3 * Row + Band), new Vector2(2 * Cell, Band), i == 2 ? RedCell : i == 3 ? BlackCell : Baize, even[i], 15);
        }

        // ------------------------------------------------------------------ where a click lands

        static int N(int col, int row) => col * 3 + 3 - row;
        static Vector2 CentreOf(int n) => n == 0 ? new Vector2(Zero / 2, 1.5f * Row) : new Vector2(Zero + (n - 1) / 3 * Cell + Cell / 2, (2 - (n - 1) % 3) * Row + Row / 2);

        /// <summary>The bet under a point of the layout (from its top left, right and down), or "".</summary>
        public static string KeyAt(Vector2 p)
        {
            float x = p.x, y = p.y;
            if (x < 0 || y < 0 || x >= GridW || y >= GridH) return "";
            if (y >= 3 * Row + Band)
            {
                if (x < Zero || x >= Zero + 12 * Cell) return "";
                return new[] { "low", "even", "red", "black", "odd", "high" }[Mathf.Clamp((int)((x - Zero) / (2 * Cell)), 0, 5)];
            }
            if (y >= 3 * Row)
            {
                if (x < Zero || x >= Zero + 12 * Cell) return "";
                return "dozen:" + (Mathf.Clamp((int)((x - Zero) / (4 * Cell)), 0, 2) + 1);
            }
            int row = Mathf.Clamp((int)(y / Row), 0, 2);
            float fy = y / Row - row;
            bool nearT = fy < .2f && row > 0, nearB = fy > .8f && row < 2, bottom = row == 2 && fy > .82f;
            if (x >= Zero + 12 * Cell) return "column:" + (3 - row);
            if (x < Zero)
            {
                if (x < Zero - 7) return "straight:0";
                if (nearT) return Roulette.Normal($"street:0-{3 - row}-{4 - row}");
                if (nearB) return Roulette.Normal($"street:0-{2 - row}-{3 - row}");
                return $"split:0-{3 - row}";
            }
            int col = Mathf.Clamp((int)((x - Zero) / Cell), 0, 11);
            float fx = (x - Zero) / Cell - col;
            bool nearL = fx < .22f, nearR = fx > .78f && col < 11;
            int n = N(col, row);
            if (bottom)
            {
                if (nearR) return Roulette.Normal($"line:{string.Join("-", Enumerable.Range(col * 3 + 1, 6))}");
                if (nearL && col > 0) return Roulette.Normal($"line:{string.Join("-", Enumerable.Range((col - 1) * 3 + 1, 6))}");
                return Roulette.Normal($"street:{col * 3 + 1}-{col * 3 + 2}-{col * 3 + 3}");
            }
            if ((nearL || nearR) && (nearT || nearB))
            {
                int c0 = nearR ? col : col - 1, r0 = nearB ? row : row - 1;
                if (c0 < 0) return Roulette.Normal($"street:0-{N(0, r0)}-{N(0, r0 + 1)}");
                return Roulette.Normal($"corner:{N(c0, r0)}-{N(c0 + 1, r0)}-{N(c0, r0 + 1)}-{N(c0 + 1, r0 + 1)}");
            }
            if (nearR) return Roulette.Normal($"split:{n}-{N(col + 1, row)}");
            if (nearL) return col > 0 ? Roulette.Normal($"split:{N(col - 1, row)}-{n}") : $"split:0-{n}";
            if (nearT) return Roulette.Normal($"split:{N(col, row - 1)}-{n}");
            if (nearB) return Roulette.Normal($"split:{n}-{N(col, row + 1)}");
            return $"straight:{n}";
        }

        /// <summary>Where a bet's chips sit on the layout.</summary>
        static Vector2 Centre(string key)
        {
            string kind = Roulette.KindOf(key);
            switch (kind)
            {
                case "column": return new Vector2(Zero + 12 * Cell + Cell / 2, (3 - int.Parse(key.Split(':')[1])) * Row + Row / 2);
                case "dozen": return new Vector2(Zero + (int.Parse(key.Split(':')[1]) - 1) * 4 * Cell + 2 * Cell, 3 * Row + Band / 2);
                case "low": case "even": case "red": case "black": case "odd": case "high":
                    int i = Array.IndexOf(new[] { "low", "even", "red", "black", "odd", "high" }, kind);
                    return new Vector2(Zero + i * 2 * Cell + Cell, 3 * Row + Band + Band / 2);
            }
            var nums = Roulette.Covers(key);
            if (nums.Count == 0) return Vector2.zero;
            if (kind is "street" or "line" && !nums.Contains(0)) return new Vector2(nums.Average(n => CentreOf(n).x), 3 * Row);
            if (nums.Contains(0) && nums.Count > 1)
                return new Vector2(Zero, nums.Where(n => n > 0).Average(n => CentreOf(n).y));
            return new Vector2(nums.Average(n => CentreOf(n).x), nums.Average(n => CentreOf(n).y));
        }

        /// <summary>Where a bet sits on the screen (the smoke run clicks there).</summary>
        public Vector2 ScreenOf(string key) => grid.TransformPoint(new Vector3(Centre(key).x - GridW / 2, GridH / 2 - Centre(key).y, 0));

        // ------------------------------------------------------------------ opening and playing

        public void Show(RouletteTable t)
        {
            table = t;
            danny = t.Danny;
            open = true;
            root.gameObject.SetActive(true);
            staked = 0;
            result.text = "";
            Refresh();
        }

        public void Close()
        {
            if (!open) return;
            int back = danny.WalkAway();
            if (back > 0) Receive(back);
            table.Left();
            open = false;
            root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Clicked(Vector2 p, bool right)
        {
            string key = KeyAt(p);
            if (key == "") return;
            if (right)
            {
                int back = danny.Remove(key, chip);
                if (back > 0) { Receive(back); table.Touch(); Sound?.Invoke("roulette/chips", -10f); }
                Refresh();
                return;
            }
            string why = danny.Refuse(key, chip, Money());
            if (why != "") { Say(why); return; }
            int took = danny.Place(key, chip, Money());
            if (took > 0) { Pay(took); table.Touch(); Sound?.Invoke("roulette/chips", -6f); }
            Refresh();
        }

        public void Update(float dt)
        {
            if (!open) return;
            Keys();
            foreach (var e in table.Advance(dt)) On(e);
            Move(dt);
            Refresh();
        }

        void Keys()
        {
            if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.E)) { Close(); return; }
            var k = Keyboard.current;
            if (k != null)
            {
                var keys = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key };
                for (int i = 0; i < 5; i++) if (keys[i].wasPressedThisFrame) { chip = table.Rules.Chips[i]; Sound?.Invoke("roulette/chips", -16f); }
            }
            if (GameInput.Pressed(Key.Backspace)) { int back = danny.Clear(); if (back > 0) { Receive(back); table.Touch(); Sound?.Invoke("roulette/chips", -10f); } }
            if (GameInput.Pressed(Key.R)) { int took = danny.Repeat(Money()); if (took > 0) { Pay(took); table.Touch(); Sound?.Invoke("roulette/chips", -6f); } else Say("Nothing to put down again."); }
            if (GameInput.Pressed(Key.P))
            {
                int i = Array.FindIndex(RouletteRules.Paces, x => x.id == table.PaceAsked);
                var next = RouletteRules.Paces[(i + 1) % RouletteRules.Paces.Length];
                table.SetPace(next.id);
                Say($"Pace: {next.name} (from the next round).");
            }
        }

        void On(RouletteTable.Event e)
        {
            switch (e.Kind)
            {
                case "open":
                    kickLeft = .9f;
                    ballState = Ball.Track; ballR = Track; ballSpeed = 0;   // Leo lifts the ball onto the track and holds it
                    result.text = "";
                    if (lines.Float() < .35f) Speak?.Invoke("leo_bets");
                    break;
                case "ball":
                    ballState = Ball.Track; ballR = Track; ballSpeed = -11f;
                    Sound?.Invoke("roulette/spin", -4f);
                    break;
                case "last_call": Sound?.Invoke("roulette/cue", -10f); break;
                case "no_more_bets":
                    staked = danny.Phase == Roulette.Phases.Spinning ? danny.Staked : 0;
                    ballState = Ball.Drop; dropT = 0; dropTime = table.Rules.DropSeconds;
                    dropFrom = ballAngle - rotorAngle;
                    dropTo = -Mathf.PI / 2 + Mathf.PI * 2 * Roulette.PocketIndex(e.Number) / 37f;
                    while (dropTo > dropFrom - Mathf.PI * 4) dropTo -= Mathf.PI * 2;
                    Speak?.Invoke("leo_nomore");
                    Sound?.Invoke("roulette/ball_drop", -6f);
                    break;
                case "rest":
                    Sound?.Invoke("roulette/ball_rest", -6f);
                    string colour = Roulette.Colour(e.Number);
                    string num = $"{e.Number} {char.ToUpperInvariant(colour[0])}{colour.Substring(1)}";
                    if (e.Played)
                    {
                        if (e.Paid > 0) { Receive(e.Paid); Sound?.Invoke("roulette/win", -4f); result.text = $"{num}.  You collect {Rackets.Dollars(e.Paid)}."; result.color = Felt.Gold; }
                        else { Sound?.Invoke("roulette/lose", -8f); result.text = $"{num}.  The rake takes {Rackets.Dollars(staked)}."; result.color = Felt.Lose; }
                        Settled?.Invoke(staked, e.Paid);
                    }
                    else { result.text = num + "."; result.color = UiKit.Cream; }
                    resultUntil = Time.unscaledTime + 6f;
                    Rail(e);
                    break;
            }
        }

        /// <summary>One of the regulars at the rail says how he took it (now and then).</summary>
        void Rail(RouletteTable.Event e)
        {
            if (e.Others == null || e.Others.Count == 0 || lines.Float() > .55f) return;
            var (id, staked, paid) = e.Others[lines.Range(0, e.Others.Count - 1)];
            var r = Patrons.Roster[id];
            var pool = paid >= staked * 8 ? r.BigWin : paid > 0 ? r.Win : r.Lose;
            Say($"{r.Name}:  \"{lines.Pick(pool)}\"");
        }

        void Say(string words) { said = words; remarkUntil = Time.unscaledTime + 4.5f; }

        void Move(float dt)
        {
            if (kickLeft > 0) { kickLeft -= dt; rotorSpeed = Mathf.Lerp(rotorSpeed, 2.2f, dt * 3f); }
            else rotorSpeed = Mathf.Max(.22f, rotorSpeed - rotorSpeed * dt / 12f);
            rotorAngle += rotorSpeed * dt;
            switch (ballState)
            {
                case Ball.Pocket:
                    ballAngle = rotorAngle + ballRel; ballR = Pocket;
                    break;
                case Ball.Track:
                    if (ballSpeed < 0) ballSpeed = Mathf.Min(-5.5f, ballSpeed + (-ballSpeed) * dt / 4.5f);
                    ballAngle += ballSpeed * dt;
                    if (ballSpeed == 0) ballAngle = Mathf.PI * .75f;   // held in Leo's fingers on his side of the bowl
                    ballR = Track;
                    break;
                case Ball.Drop:
                    dropT += dt;
                    float k = Mathf.Clamp01(dropT / dropTime), ease = 1f - Mathf.Pow(1f - k, 3);
                    ballRel = Mathf.Lerp(dropFrom, dropTo, ease);
                    ballAngle = rotorAngle + ballRel;
                    ballR = Mathf.Lerp(Track, Pocket, Mathf.Clamp01(k * 1.6f)) + (k < .85f ? .03f * Mathf.Abs(Mathf.Sin(k * 22f)) * (1 - k) : 0);
                    if (k >= 1) { ballState = Ball.Pocket; ballRel = dropTo; }
                    break;
            }
            rotor.localEulerAngles = new Vector3(0, 0, -rotorAngle * Mathf.Rad2Deg);
            ball.anchoredPosition = new Vector2(Mathf.Cos(ballAngle), -Mathf.Sin(ballAngle)) * BowlR * ballR;
        }

        void Refresh()
        {
            foreach (var g in chipPool) g.SetActive(false);
            int used = 0;
            foreach (var (key, cents) in danny.Bets) Chip(ref used, key, cents, Color.white, Vector2.zero, 26);
            foreach (var (id, mine) in table.TheirBets)
                foreach (var (key, cents) in mine) Chip(ref used, key, cents, UiKit.Hex(Patrons.Roster[id].Colour), new Vector2(9, -7), 20);
            for (int n = 0; n <= 36; n++)
            {
                if (numberCells[n] == null) continue;
                var baseC = n == 0 ? Green : Roulette.Reds.Contains(n) ? RedCell : BlackCell;
                bool hit = table.Phase is RouletteTable.Phases.Result && table.Number == n;
                numberCells[n].color = hit ? Color.Lerp(baseC, Felt.Gold, .5f + .4f * Mathf.Sin(Time.unscaledTime * 8f)) : baseC;
            }
            status.text = table.Phase switch
            {
                RouletteTable.Phases.Open or RouletteTable.Phases.Ball => table.SecondsToClose <= table.Rules.LastCallSeconds ? "Last bets..." : $"Place your bets   ({Mathf.CeilToInt(table.SecondsToClose)})",
                RouletteTable.Phases.Drop => "No more bets.",
                RouletteTable.Phases.Result => "",
                _ => "The wheel is covered for the night."
            };
            if (Time.unscaledTime > resultUntil) result.text = "";
            last.text = "Last numbers:   " + string.Join("   ", danny.History.Take(12).Select(n => $"<color=#{(n == 0 ? "6fcf8f" : Roulette.Reds.Contains(n) ? "e0665a" : "d8d0c0")}>{n}</color>"));
            last.supportRichText = true;
            int down = danny.TotalStaked();
            money.text = $"In your pocket {Rackets.Dollars(Money())}      On the table {Rackets.Dollars(down)}      {RouletteRules.Paces.First(p => p.id == table.PaceAsked).name} pace";
            tray.text = string.Join("     ", table.Rules.Chips.Select((c, i) => c == chip ? $"[{i + 1}  {Felt.Short(c)}]" : $"{i + 1}  {Felt.Short(c)}"));
            remark.text = Time.unscaledTime < remarkUntil ? said : "";
        }

        void Chip(ref int used, string key, int cents, Color tint, Vector2 offset, float size)
        {
            GameObject g;
            if (used < chipPool.Count) g = chipPool[used];
            else
            {
                var c = Felt.Chip(chipsLayer, cents, size);
                g = c.chip.gameObject;
                chipPool.Add(g);
            }
            used++;
            g.SetActive(true);
            var img = g.GetComponent<Image>();
            var label = g.GetComponentInChildren<Text>();
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0, 1);   // from the layout's top-left, as the hover box and the clicks
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = Vector2.one * size;
            r.anchoredPosition = Flip(Centre(key)) + offset;
            img.color = tint == Color.white ? Felt.ChipColour(cents) : tint;
            label.text = tint == Color.white ? Felt.Short(cents) : "";
        }
    }
}
