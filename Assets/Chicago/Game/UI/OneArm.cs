using System;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U004: one of the gaming room's three machines on screen (the original's SlotView and SlotReels): its cast front, the
    /// three reels running behind their windows and stopping left to right with a clunk on exactly the stops the machine drew,
    /// the paytable on its front, the lever, the coin cup and the HOLD latches. Space or a click on the lever pulls; 1 2 3 hold
    /// a reel while the lamps are lit; Up / Down the stake; Esc or E steps away (a pull under way is paid at once).
    /// </summary>
    public class OneArm
    {
        public Func<int> Money;
        public Action<int> Pay, Receive;
        public Action<string, float> Sound;
        public Action<int, int> Settled;
        public Action Closed;

        const float StopH = 78f, Speed = 14f, Clunk = .22f, ClunkTime = .22f;
        static readonly Rect[] Windows = { new(75, 150, 90, 120), new(175, 150, 90, 120), new(275, 150, 90, 120) };

        readonly RectTransform root, front, lever;
        readonly Image frontImage;
        readonly Image[,] symbols = new Image[3, 3];
        readonly Image[] latches = new Image[3];
        readonly Text pays, status, money, help, title;
        SlotMachine m;
        int index;
        bool open;
        float t = -1f, leverT = -1f;
        readonly float[] start = new float[3], final = new float[3], speed = new float[3], stopAt = new float[3];
        readonly float[] shown = new float[3];
        readonly bool[] stopped = new bool[3];
        int win;
        string said = "";
        float saidUntil;

        public bool Open => open;
        public int Index => index;

        public OneArm(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Slot machine", 45, true);
            root = UiKit.Node(canvas.transform, "Slot machine").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("050404"), .66f)).Fill();
            frontImage = UiKit.Picture(root, "ui/slot_front_owl", new Vector2(440, 600));
            front = frontImage.rectTransform;
            front.anchoredPosition = new Vector2(-120, 0);
            for (int r = 0; r < 3; r++)
            {
                var win = UiKit.Node(front, "Reel " + r);
                win.anchorMin = win.anchorMax = win.pivot = new Vector2(0, 1);
                win.anchoredPosition = new Vector2(Windows[r].x, -Windows[r].y);
                win.sizeDelta = Windows[r].size;
                win.gameObject.AddComponent<RectMask2D>();
                UiKit.Box(win, UiKit.Hex("f3ead2")).Fill();
                for (int k = 0; k < 3; k++)
                {
                    symbols[r, k] = UiKit.Picture(win, "ui/slot_cherry", new Vector2(70, 70));
                    symbols[r, k].rectTransform.anchorMin = symbols[r, k].rectTransform.anchorMax = new Vector2(.5f, .5f);
                }
                var shade = UiKit.Box(win, new Color(0, 0, 0, 0));
                shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one;
                var top = UiKit.Box(win, new Color(0, 0, 0, .22f)); top.rectTransform.anchorMin = new Vector2(0, 1); top.rectTransform.anchorMax = Vector2.one; top.rectTransform.pivot = new Vector2(.5f, 1); top.rectTransform.sizeDelta = new Vector2(0, 18);
                var bottom = UiKit.Box(win, new Color(0, 0, 0, .22f)); bottom.rectTransform.anchorMin = Vector2.zero; bottom.rectTransform.anchorMax = new Vector2(1, 0); bottom.rectTransform.pivot = new Vector2(.5f, 0); bottom.rectTransform.sizeDelta = new Vector2(0, 18);
                latches[r] = UiKit.Box(front, UiKit.Fade(UiKit.Copper, .2f));
                var lr = latches[r].rectTransform;
                lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0, 1);
                lr.anchoredPosition = new Vector2(Windows[r].x + 10, -(Windows[r].yMax + 4));
                lr.sizeDelta = new Vector2(Windows[r].width - 20, 22);
                UiKit.Label(lr, $"{r + 1}  HOLD", 13, Felt.Ink, UiKit.SerifBold, TextAnchor.MiddleCenter).Fill();
            }
            var line = UiKit.Box(front, UiKit.Fade(Felt.Lose, .55f));
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = line.rectTransform.pivot = new Vector2(0, 1);
            line.rectTransform.anchoredPosition = new Vector2(70, -209);
            line.rectTransform.sizeDelta = new Vector2(300, 2);
            title = UiKit.Label(front, "", 12, Felt.Ink, UiKit.SerifBold, TextAnchor.UpperCenter).At(new Vector2(0, 1), new Vector2(60, 310), new Vector2(320, 18));
            pays = UiKit.Label(front, "", 14, Felt.Ink, UiKit.Serif, TextAnchor.UpperLeft).At(new Vector2(0, 1), new Vector2(84, 330), new Vector2(290, 140));
            pays.lineSpacing = .95f;
            lever = UiKit.Picture(front, "ui/slot_lever", new Vector2(40, 200)).rectTransform;
            lever.anchorMin = lever.anchorMax = new Vector2(0, 1);
            lever.pivot = new Vector2(.5f, .08f);
            lever.anchoredPosition = new Vector2(452, -300);
            var b = lever.gameObject.AddComponent<Button>();
            b.targetGraphic = lever.GetComponent<Image>();
            lever.GetComponent<Image>().raycastTarget = true;
            b.onClick.AddListener(Pull);
            status = Label(new Vector2(330, 120), 24, UiKit.Cream, UiKit.SerifBold);
            money = Label(new Vector2(330, 70), 18, UiKit.Cream, UiKit.Serif);
            help = Label(new Vector2(330, -220), 15, UiKit.Dim, UiKit.Plain);
            help.text = "Space or the lever   pull\n1 2 3   hold a reel (lamps lit)\nUp / Down   the stake\nEsc   step away";
            help.rectTransform.sizeDelta = new Vector2(420, 110);
            root.gameObject.SetActive(false);
        }

        Text Label(Vector2 at, int size, Color c, Font f)
        {
            var l = UiKit.Label(root, "", size, c, f, TextAnchor.MiddleCenter);
            l.rectTransform.anchorMin = l.rectTransform.anchorMax = l.rectTransform.pivot = new Vector2(.5f, .5f);
            l.rectTransform.anchoredPosition = at;
            l.rectTransform.sizeDelta = new Vector2(440, 40);
            UiKit.Outline(l);
            return l;
        }

        public void Show(SlotMachine machine, int i)
        {
            m = machine;
            index = i;
            open = true;
            root.gameObject.SetActive(true);
            frontImage.sprite = Art.Whole("ui/slot_front_" + new[] { "owl", "bell", "star" }[i]);
            title.text = $"{m.Rules.Title.ToUpperInvariant()}  -  PAYS FOR EACH COIN";
            pays.text = string.Join("\n", Array.ConvertAll(m.Rules.Pays, p => $"{string.Join("  ", Array.ConvertAll(p.line, s => s == "*" ? "any" : SlotWord(s)))}  ......  {p.coins}"));
            for (int r = 0; r < 3; r++) { shown[r] = m.Stops[r]; stopped[r] = true; }
            t = -1;
            Say(m.HoldOffered ? "The HOLD lamps are lit." : "");
        }

        static string SlotWord(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        public void Close()
        {
            if (!open) return;
            if (m.Pending) { int paid = m.WalkAway(); if (paid > 0) Receive(paid); Settled?.Invoke(m.Stake, paid); }
            open = false;
            root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Pull()
        {
            if (!open) return;
            string why = m.CannotPull(Money());
            if (why != "") { Say(why); return; }
            var held = (bool[])m.Held.Clone();
            bool holding = m.HoldOffered && m.HeldCount is >= 1 and <= 2;
            for (int r = 0; r < 3; r++) start[r] = shown[r];
            int took = m.Pull(Money(), Environment.TickCount ^ (m.Pulls * 7919));
            if (took <= 0) return;
            Pay(took);
            win = m.Win;
            Sound?.Invoke("slots/coin", -6f);
            Sound?.Invoke("slots/lever", -4f);
            leverT = 0;
            t = 0;
            for (int r = 0; r < 3; r++)
            {
                bool keep = holding && held[r];
                stopped[r] = keep;
                stopAt[r] = keep ? 0 : Mathf.Max(m.Rules.StopTimes[r], .55f);
                if (keep) { final[r] = m.Stops[r]; speed[r] = 0; continue; }
                float run = stopAt[r] - .25f, fin = m.Stops[r], len = m.Rules.Strips[r].Length;
                while (fin < start[r] + Speed * run) fin += len;
                final[r] = fin;
                speed[r] = (fin - start[r]) / run;
            }
            Sound?.Invoke("slots/reels", -8f);
            Say("");
        }

        public void Update(float dt)
        {
            if (!open) return;
            if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.E)) { Close(); return; }
            if (GameInput.Pressed(Key.Space)) Pull();
            var k = Keyboard.current;
            if (k != null && !m.Pending)
            {
                if (k.digit1Key.wasPressedThisFrame) Hold(0);
                if (k.digit2Key.wasPressedThisFrame) Hold(1);
                if (k.digit3Key.wasPressedThisFrame) Hold(2);
            }
            if (!m.Pending && (GameInput.Pressed(Key.UpArrow) || GameInput.Pressed(Key.DownArrow)))
            {
                var choices = m.StakeChoices();
                int i = Mathf.Clamp(choices.IndexOf(m.Stake) + (GameInput.Pressed(Key.UpArrow) ? 1 : -1), 0, choices.Count - 1);
                if (choices[i] != m.Stake) { m.SetStake(choices[i]); Sound?.Invoke("slots/coin", -14f); }
            }
            Run(dt);
            Draw();
        }

        void Hold(int r)
        {
            string why = m.ToggleHold(r);
            if (why != "") Say(why); else Sound?.Invoke("slots/hold", -6f);
        }

        void Run(float dt)
        {
            if (leverT >= 0) { leverT += dt; if (leverT > .6f) leverT = -1; }
            lever.localEulerAngles = new Vector3(leverT >= 0 ? -Mathf.Sin(Mathf.Clamp01(leverT / .6f) * Mathf.PI) * 70f : 0, 0, 0);
            lever.localScale = new Vector3(1, leverT >= 0 ? 1f - .45f * Mathf.Sin(Mathf.Clamp01(leverT / .6f) * Mathf.PI) : 1f, 1);
            if (t < 0) return;
            t += dt;
            bool all = true;
            for (int r = 0; r < 3; r++)
            {
                if (stopAt[r] <= 0) { shown[r] = final[r]; continue; }
                if (t <= .25f) shown[r] = start[r];
                else if (t < stopAt[r]) shown[r] = start[r] + speed[r] * (t - .25f);
                else
                {
                    float x = (t - stopAt[r]) / ClunkTime;
                    shown[r] = x < 1 ? final[r] + Clunk * Mathf.Sin(x * Mathf.PI) * (1 - x) : final[r];
                    if (!stopped[r]) { stopped[r] = true; Sound?.Invoke("slots/stop", -6f); }
                }
                if (t < stopAt[r] + ClunkTime) all = false;
            }
            if (!all) return;
            t = -1;
            int paid = m.Collect();
            if (paid > 0)
            {
                Receive(paid);
                Sound?.Invoke(paid >= m.Stake * 9 ? "slots/bell" : "slots/release", -4f);
                Say($"{string.Join(" - ", Array.ConvertAll(m.Line(), SlotWord))}!  It pays {Rackets.Dollars(paid)}.");
            }
            else if (m.HoldOffered) { Sound?.Invoke("slots/lamp", -8f); Say("Nothing. The HOLD lamps light."); }
            else Say("Nothing.");
            Settled?.Invoke(m.Stake, paid);
            for (int r = 0; r < 3; r++) shown[r] = m.Stops[r];
        }

        void Say(string s) { said = s; saidUntil = Time.unscaledTime + 5f; }

        void Draw()
        {
            for (int r = 0; r < 3; r++)
            {
                float pos = shown[r];
                int baseStop = Mathf.FloorToInt(pos);
                float frac = pos - baseStop;
                bool running = t >= 0 && !stopped[r] && stopAt[r] > 0;
                for (int k = 0; k < 3; k++)
                {
                    int stop = baseStop + k - 1;
                    var img = symbols[r, k];
                    img.sprite = Art.Whole("ui/slot_" + m.Symbol(r, stop));
                    // stops run downward past the window: the next stop is above the line
                    img.rectTransform.anchoredPosition = new Vector2(0, (k - 1 - frac) * StopH);
                    img.color = new Color(1, 1, 1, running ? .6f : 1f);
                }
                latches[r].color = UiKit.Fade(m.Held[r] ? Felt.Gold : UiKit.Copper, m.Held[r] ? .95f : m.HoldOffered ? .55f + .3f * Mathf.Sin(Time.unscaledTime * 6f) : .15f);
            }
            status.text = Time.unscaledTime < saidUntil ? said : m.Pending ? "" : m.HoldOffered ? "HOLD lamps lit: hold one or two reels." : "";
            money.text = $"Stake {Felt.Short(m.Stake)} a pull      In your pocket {Rackets.Dollars(Money())}";
        }
    }
}
