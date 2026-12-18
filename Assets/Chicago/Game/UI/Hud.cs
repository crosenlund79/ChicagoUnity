using System;
using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>What the player reads while playing: place, purse, clock, prompts, talk, gun, car, and what people say.</summary>
    public class Hud
    {
        class Bubble { public RectTransform Panel; public Text Text; public Person Who; public int Worn; public float Left; }

        const float MphPerPx = .168f;
        const string HelpText = "ON FOOT\nW A S D   walk      Shift   run\nMouse   aim\n1   draw the .45, or put it away      0   put it away\n2   Eddie's Thompson (on loan)      Tab   the other gun\nLeft click   shoot (hold: the Thompson)      R   reload\n" +
                                "E   talk / go in, out / use / get in a car      Q   the next thing in reach\nLeft click (gun away)   on a ringed person or thing: use it\n1 - 4   answer (in a talk)\n\nDRIVING\nW   accelerate\nS   brake / reverse\nA  D   steer\nSpace   handbrake\nE   get out\n1   the .45 out of the window      Mouse   aim      Left click   shoot\n\nM   the city map (click a place to be shown the way)\nJ   the journal\nF1   this card      Esc   the menu";

        public readonly Canvas Canvas;
        readonly RectTransform play;
        readonly Minimap minimap;
        DistrictData quarter;
        readonly Text district, place, storey, purse, clock, tired, wanted, objective, prompt, car, gun, notice, speaker, line, card, subtitle, skip;
        readonly UnityEngine.UI.Image crosshairImage;
        readonly RectTransform top, promptPanel, carPanel, gunPanel, helpPanel, talkPanel, crosshair, bars;
        readonly Image cardBack, upperBar, lowerBar, dark;
        readonly Button[] answers = new Button[4];
        readonly Text[] answerTexts = new Text[4];
        readonly List<Bubble> bubbles = new();
        readonly RectTransform bubbleLayer;
        float noticeLeft, helpLeft, cardLeft, cardTime;
        readonly RectTransform wayPanel, wayArrow, wayHand;
        readonly Image wayHandImage;
        readonly Text wayName, wayFar;
        float wayShown;
        public event Action<int> Answered;
        public bool Talking => talkPanel.gameObject.activeSelf;
        public bool Covered => cardLeft > .6f;

        public Hud(Transform parent, City city)
        {
            Canvas = UiKit.Canvas(parent, "HUD", 10, true);
            var root = play = UiKit.Node(Canvas.transform, "Play").Fill();
            bubbleLayer = UiKit.Node(root, "Overheard").Fill();
            minimap = new Minimap(root, city);

            // U005: the way to go - a hand over the little map, and a faint one that goes round Danny
            wayHandImage = UiKit.Picture(root, MapPlaces.Icon("arrow"), Vector2.one * 34f);
            wayHand = wayHandImage.rectTransform;
            wayHand.anchorMin = wayHand.anchorMax = Vector2.zero;
            wayHand.gameObject.SetActive(false);
            wayPanel = UiKit.Box(root, UiKit.Fade(UiKit.Hex("17130f"), .82f)).At(Vector2.zero, new Vector2(18, -224), new Vector2(200, 46)).rectTransform;
            wayArrow = UiKit.Picture(wayPanel, MapPlaces.Icon("arrow"), Vector2.one * 38f).rectTransform;
            wayArrow.anchorMin = wayArrow.anchorMax = new Vector2(0, .5f);
            wayArrow.anchoredPosition = new Vector2(24, 0);
            wayName = UiKit.Label(wayPanel, "", 15, UiKit.Cream).At(new Vector2(0, 1), new Vector2(48, 4), new Vector2(148, 20));
            wayName.horizontalOverflow = HorizontalWrapMode.Wrap;
            wayName.verticalOverflow = VerticalWrapMode.Truncate;
            wayFar = UiKit.Label(wayPanel, "", 14, UiKit.Copper).At(new Vector2(0, 1), new Vector2(48, 23), new Vector2(148, 18));
            wayPanel.gameObject.SetActive(false);

            top = UiKit.Panel(root, "Place", -2).At(new Vector2(0, 1), new Vector2(18, 16));
            district = UiKit.Label(top, "", 13, UiKit.Copper);
            place = UiKit.Label(top, "", 21, UiKit.Cream);
            storey = UiKit.Label(top, "", 16, UiKit.Dim);   // U006: the floors of the building he is in, his own lit up
            storey.gameObject.SetActive(false);
            purse = UiKit.Label(top, "", 16, UiKit.Dim);
            objective = UiKit.Label(top, "", 15, UiKit.Gilt);
            objective.gameObject.SetActive(false);

            var clockPanel = UiKit.Panel(root, "Clock", -2, TextAnchor.UpperCenter).At(new Vector2(.5f, 1), new Vector2(0, 12));
            clock = UiKit.Label(clockPanel, "", 19, UiKit.Cream, null, TextAnchor.MiddleCenter);
            tired = UiKit.Label(clockPanel, "TIRED - GET SOME SLEEP", 14, UiKit.Tired, null, TextAnchor.MiddleCenter);
            wanted = UiKit.Label(clockPanel, "", 15, UiKit.Hex("ff8a70"), null, TextAnchor.MiddleCenter);
            wanted.gameObject.SetActive(false);

            promptPanel = UiKit.Panel(root, "Prompt").At(new Vector2(.5f, 0), new Vector2(0, -26));
            prompt = UiKit.Label(promptPanel, "", 19, UiKit.Cream);
            carPanel = UiKit.Panel(root, "Car").At(new Vector2(1, 0), new Vector2(-18, -18));
            car = UiKit.Label(carPanel, "", 18, UiKit.Cream);
            gunPanel = UiKit.Panel(root, "Gun").At(new Vector2(1, 0), new Vector2(-18, -18));
            gun = UiKit.Label(gunPanel, "", 18, UiKit.Cream);

            notice = UiKit.Label(root, "", 20, UiKit.Warm, null, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -96), new Vector2(900, 60));
            notice.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Outline(notice);
            helpPanel = UiKit.Panel(root, "Help").At(new Vector2(1, 1), new Vector2(-18, 16));
            UiKit.Label(helpPanel, HelpText, 15, UiKit.Cream);
            helpPanel.gameObject.SetActive(false);

            talkPanel = UiKit.Panel(root, "Talk", 6).At(new Vector2(.5f, 0), new Vector2(0, -24));
            speaker = UiKit.Label(talkPanel, "", 17, UiKit.Copper);
            line = UiKit.Label(talkPanel, "", 20, UiKit.Cream);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Width(line, 640);
            for (int i = 0; i < answers.Length; i++)
            {
                int n = i;
                answers[i] = UiKit.Button(talkPanel, "", 18, () => Answered?.Invoke(n), UiKit.Plain, UiKit.Cream);
                answerTexts[i] = answers[i].GetComponentInChildren<Text>();
                UiKit.Width(answers[i], 640);
            }
            talkPanel.gameObject.SetActive(false);

            crosshairImage = UiKit.Picture(root, "ui/crosshair");
            crosshair = crosshairImage.rectTransform;
            crosshair.anchorMin = crosshair.anchorMax = Vector2.zero;

            bars = UiKit.Node(Canvas.transform, "Film").Fill();
            dark = UiKit.Box(bars, Color.black).Fill();
            upperBar = UiKit.Box(bars, Color.black).At(new Vector2(.5f, 1), Vector2.zero, new Vector2(5000, 79));
            lowerBar = UiKit.Box(bars, Color.black).At(new Vector2(.5f, 0), Vector2.zero, new Vector2(5000, 79));
            subtitle = UiKit.Label(bars, "", 24, UiKit.Cream, null, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -24));
            skip = UiKit.Label(bars, "E   skip", 14, UiKit.Fade(UiKit.Cream, .55f), null, TextAnchor.MiddleRight).At(new Vector2(1, 1), new Vector2(-24, 30));
            bars.gameObject.SetActive(false);

            cardBack = UiKit.Box(Canvas.transform, new Color(.02f, .02f, .04f)).Fill();
            card = UiKit.Label(cardBack.transform, "", 30, UiKit.Cream, null, TextAnchor.MiddleCenter).Fill();
            cardBack.gameObject.SetActive(false);
        }

        public bool Visible { set => Canvas.gameObject.SetActive(value); }

        // ------------------------------------------------------------------ state

        static string Purse(Rackets r)
        {
            string bottles = r.Bottles == 0 ? "no bottles" : r.Bottles == 1 ? "1 bottle of rye" : r.Bottles + " bottles of rye";
            string text = $"{Rackets.Dollars(r.Money)}   ·   {bottles}";
            return r.Held > 0 ? text + $"\n{Rackets.Dollars(r.Held)} of it is Rourke's" : text;
        }

        static void Set(Text t, string s) { if (t.text != s) t.text = s; }
        readonly int?[] shown = new int?[5];
        bool Changed(int what, int now) { if (shown[what] == now) return false; shown[what] = now; return true; }
        static void Show(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        public void Refresh(DistrictData here, Player player, Rackets rackets, GameClock time, string where, string promptText, Vector2 mouse, CityCamera camera, Guide guide, Vector2? door, List<int> floors, int level, float dt)
        {
            Floors(floors, level, dt);
            if (here != quarter) { quarter = here; district.text = here.name.ToUpperInvariant(); }
            Set(place, where);
            // words are put together only when what they say has changed
            if (Changed(0, HashCode.Combine(rackets.Money, rackets.Bottles, rackets.Held))) Set(purse, Purse(rackets));
            if (Changed(1, HashCode.Combine((int)time.Minute, rackets.Night))) Set(clock, $"{time.Weekday(rackets.Night)} {time.Period.ToUpperInvariant()}   ·   {time.Text}");
            Show(tired, time.IsLate);
            Show(promptPanel, promptText != "" && !Talking);
            Set(prompt, promptText);
            Show(carPanel, player.Car != null);
            if (player.Car != null)
            {
                string name = player.Car.Type.id;
                int mph = Mathf.RoundToInt(Mathf.Abs(player.Car.Model.ForwardSpeed) * MphPerPx);
                if (Changed(2, HashCode.Combine(name, mph))) Set(car, $"{char.ToUpperInvariant(name[0]) + name[1..].Replace('_', ' ')}   {mph} mph");
            }
            var g = player.Danny.Gun;
            Show(gunPanel, player.GunOut);
            if (player.GunOut && Changed(3, HashCode.Combine(g.State == Gun.States.Reloading, g.Ammo, g.Spare, g.Rules.display_name)))
                Set(gun, g.State == Gun.States.Reloading ? g.Rules.display_name + "   reloading..."
                    : $"{g.Rules.display_name}   {g.Ammo} / {g.Rules.magazine}" + (g.Spare > 0 ? "   +" + g.Spare : "   no spare rounds"));
            noticeLeft -= dt;
            Show(notice, noticeLeft > 0);
            notice.color = UiKit.Fade(UiKit.Warm, Mathf.Clamp01(noticeLeft / .5f));
            if (helpLeft > 0 && (helpLeft -= dt) <= 0) Show(helpPanel, false);
            bool aiming = (player.OnFoot || player.GunOut) && !Talking;
            Show(crosshair, aiming);
            if (aiming) crosshairImage.color = !player.OnFoot && player.AimBlocked ? new Color(1f, .35f, .3f, .55f) : Color.white;
            crosshair.anchoredPosition = mouse / Canvas.scaleFactor;
            float ratio = player.Car != null ? player.Car.Speed / player.Car.Type.@params.max_speed : 0;
            minimap.Update(Below.Up(player.DrawnPos), player.Car?.DrawnHeading ?? player.Danny.Facing, ratio, guide.Chosen, dt);
            Way(guide, door, level, player, camera, dt);
            Overheard(camera, dt);
            Card(dt);
        }

        float arrived;
        int floorsShown = -1;

        /// <summary>U006: he has come to another floor: its name lights up for a moment.</summary>
        public void Arrived() => arrived = 2.4f;

        /// <summary>"Second floor" and where that is among the others, from the basement up.</summary>
        void Floors(List<int> floors, int level, float dt)
        {
            bool on = floors.Count > 1;
            Show(storey, on);
            if (!on) { floorsShown = -1; return; }
            arrived = Mathf.Max(0, arrived - dt);
            storey.color = Color.Lerp(UiKit.Dim, UiKit.Gilt, Mathf.Clamp01(arrived));
            int key = HashCode.Combine(floors.Count, floors[0], level);
            if (key == floorsShown) return;
            floorsShown = key;
            var b = new System.Text.StringBuilder(Rooms.NameOf(level)).Append("    ");
            foreach (int f in floors)
            {
                string sign = f < 0 ? (f == -1 ? "B" : "B" + -f) : f == 0 ? "G" : (f + 1).ToString();
                b.Append(f == level ? $"  <b><color=#ffd98a>[{sign}]</color></b>" : $"  <color=#8d8069>{sign}</color>");
            }
            Set(storey, b.ToString());
        }

        /// <summary>Which way, and how far. Indoors both hands point to the door (<paramref name="door"/>).</summary>
        void Way(Guide guide, Vector2? door, int level, Player player, CityCamera camera, float dt)
        {
            var t = guide.Now;
            bool on = t != null && guide.Way.Count > 0;
            Show(wayPanel, on);
            Vector2 at = player.DrawnPos, d = on ? (door ?? guide.Next) - at : Vector2.zero;
            // near the place itself, in a talk or a fight the faint hand stays out of the way
            bool needed = on && !Talking && !player.GunOut && !player.Danny.Down && d.sqrMagnitude > 110f * 110f;
            wayShown = Mathf.MoveTowards(wayShown, needed ? 1f : 0f, dt * 4f);
            Show(wayHand, wayShown > .01f);
            if (!on) return;
            var turn = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg - 90f);
            wayArrow.localRotation = turn;
            int yards = Mathf.RoundToInt(guide.Distance / 120f);
            if (Changed(4, HashCode.Combine(t, yards, door != null, level != 0)))
            {
                Set(wayName, t.Name == "" ? "Your case" : t.Name);
                Set(wayFar, door != null ? level != 0 ? "out by the stairs" : "out by the door" : Guide.Words(guide.Distance));
            }
            if (wayShown <= .01f) return;
            Vector2 from = camera.Camera.WorldToScreenPoint(Map.ToUnity(at, 0));
            wayHand.anchoredPosition = from / Canvas.scaleFactor + new Vector2(d.x, -d.y).normalized * (player.OnFoot ? 74f : 118f);
            wayHand.localRotation = turn;
            wayHandImage.color = new Color(1, 1, 1, .72f * wayShown);
        }

        /// <summary>U003: how the police stand (nothing, looking, after him, armed), and the objective Danny follows.</summary>
        public void Track(Vector2? at) => minimap.Track(at);

        public void Law(string police, string followed)
        {
            Show(wanted, police != "");
            Set(wanted, police);
            Show(objective, followed != "");
            Set(objective, followed);
        }

        public void Notice(string text) { notice.text = text; noticeLeft = 2.6f + text.Length * .015f; }
        public void ToggleHelp() { helpLeft = -1; Show(helpPanel, !helpPanel.gameObject.activeSelf); }
        public void ShowHelp(float seconds) { helpLeft = seconds; Show(helpPanel, true); }

        // ------------------------------------------------------------------ talk

        public void Talk(Page page)
        {
            Show(talkPanel, page != null);
            if (page == null) return;
            speaker.text = page.Tone == null ? page.Speaker.ToUpperInvariant() : $"{page.Speaker.ToUpperInvariant()}   <i><color=#a89a80>{page.Tone}</color></i>";
            line.text = page.Told ? page.Text : "“" + page.Text + "”";
            for (int i = 0; i < answers.Length; i++)
            {
                Show(answers[i], i < page.Choices.Count);
                if (i >= page.Choices.Count) continue;
                answerTexts[i].text = $"{i + 1}   {page.Choices[i].Text}";
                answerTexts[i].color = page.Choices[i].Id == "bye" ? UiKit.Dim : UiKit.Cream;
            }
        }

        // ------------------------------------------------------------------ overheard

        public void Say(Person who, string text)
        {
            var b = bubbles.Find(x => x.Who == who) ?? bubbles.Find(x => x.Who == null);
            if (b == null)
            {
                b = new Bubble { Panel = UiKit.Node(bubbleLayer, "Said") };
                var back = b.Panel.gameObject.AddComponent<Image>();
                back.color = new Color(.05f, .04f, .035f, .78f);
                back.raycastTarget = false;
                UiKit.Stack(b.Panel, 0, 6);
                b.Panel.anchorMin = b.Panel.anchorMax = Vector2.zero;
                b.Panel.pivot = new Vector2(.5f, 0);
                b.Text = UiKit.Label(b.Panel, "", 14, UiKit.Cream, null, TextAnchor.MiddleCenter);
                b.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
                bubbles.Add(b);
            }
            b.Who = who;
            b.Worn = who.Worn;
            b.Text.text = text;
            UiKit.Width(b.Text, Mathf.Min(230f, b.Text.cachedTextGeneratorForLayout.GetPreferredWidth(text, b.Text.GetGenerationSettings(Vector2.zero)) / Mathf.Max(b.Text.pixelsPerUnit, .01f) + 2f));
            b.Left = 2.2f + text.Length * .05f;
        }

        void Overheard(CityCamera camera, float dt)
        {
            foreach (var b in bubbles)
            {
                b.Left -= dt;
                if (b.Who != null && (b.Left <= 0 || !b.Who.Active || b.Who.Down || b.Who.Worn != b.Worn)) b.Who = null;
                Show(b.Panel, b.Who != null);
                if (b.Who == null) continue;
                Vector2 at = camera.Camera.WorldToScreenPoint(Map.ToUnity(b.Who.DrawnPos + new Vector2(0, -46), 0));
                b.Panel.anchoredPosition = at / Canvas.scaleFactor;
            }
        }

        // ------------------------------------------------------------------ black card and the opening's bars

        public void BlackCard(string text, float seconds) { card.text = text; cardLeft = cardTime = seconds; Show(cardBack, true); Card(0); }

        void Card(float dt)
        {
            if (cardLeft <= 0) return;
            cardLeft -= dt;
            float a = Mathf.Clamp01(cardLeft / .6f);
            cardBack.color = new Color(.02f, .02f, .04f, a);
            card.color = UiKit.Fade(UiKit.Cream, a * Mathf.Clamp01((cardTime - cardLeft) / .4f));
            if (cardLeft <= 0) Show(cardBack, false);
        }

        /// <summary>The opening: only the bars and the words. <paramref name="away"/> 0..1 slides them off.</summary>
        public void Film(bool on, string words = "", float away = 0, float black = 0)
        {
            Show(bars, on);
            Show(play, !on);
            if (!on) return;
            float slide = 79f * away * away;
            upperBar.rectTransform.anchoredPosition = new Vector2(0, slide);
            lowerBar.rectTransform.anchoredPosition = new Vector2(0, -slide);
            subtitle.text = words;
            skip.color = UiKit.Fade(UiKit.Cream, .55f * (1f - away));
            dark.color = new Color(0, 0, 0, black);
        }
    }
}
