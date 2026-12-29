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
        /// <summary>U008.5: the keys card says what the keys are now, wherever the player put them.</summary>
        static string HelpText()
        {
            string K(Act a) => Bindings.Name(a);
            string walk = $"{K(Act.Up)} {K(Act.Left)} {K(Act.Down)} {K(Act.Right)}";
            string inOut = Bindings.Get(Act.EnterExit, 0) == Bindings.Get(Act.Interact, 0) ? "" : $"      {K(Act.EnterExit)}   get in a car";
            return $"<color=#e8b450>{K(Act.Help)}, Esc or a click on this card closes it.   {K(Act.Help)} brings it back; so does Controls card in the menu.</color>\n\nON FOOT\n{walk}   walk      {K(Act.Sprint)}   run\nMouse   aim      {K(Act.LookAhead)} (hold)   look ahead\n1   draw the .45, or put it away      0   put it away\n" +
                $"2   Eddie's Thompson (on loan)      {K(Act.Switch)}   the other gun\n{K(Act.Fire)}   shoot (hold: the Thompson)      {K(Act.Reload)}   reload\n" +
                $"{K(Act.Interact)}   talk / go in, out / use / get in a car      {K(Act.Next)}   the next thing in reach (or {K(Act.Pick)} + wheel){inOut}\n{K(Act.Fire)} (gun away)   on a ringed person or thing: use it\n1 - 4   answer (in a talk)\n\n" +
                $"DRIVING\n{K(Act.Up)}   accelerate\n{K(Act.Down)}   brake / reverse\n{K(Act.Left)}  {K(Act.Right)}   steer\n{K(Act.Handbrake)}   handbrake\n{K(Act.EnterExit)}   get out\n1   the .45 out of the window      Mouse   aim      {K(Act.Fire)}   shoot\n\n" +
                $"{K(Act.ZoomIn)} / {K(Act.ZoomOut)}   zoom      {K(Act.MapIn)} / {K(Act.MapOut)}   the little map's zoom\n{K(Act.Map)}   the city map (click a place to be shown the way)\n{K(Act.Journal)}   the journal      {K(Act.Status)}   Danny's condition      {K(Act.Inventory)}   what he carries\n{K(Act.Help)}   this card      Esc   the menu (Options: Controls to change the keys)";
        }

        public readonly Canvas Canvas;
        readonly RectTransform play;
        readonly Minimap minimap;
        DistrictData quarter;
        readonly Text district, place, storey, purse, clock, tired, wanted, objective, prompt, car, gun, notice, speaker, line, card, subtitle, skip;
        readonly UnityEngine.UI.Image crosshairImage;
        readonly RectTransform top, promptPanel, carPanel, gunPanel, helpPanel, talkPanel, crosshair, bars;
        readonly Image cardBack, upperBar, lowerBar, dark;
        readonly Button[] answers = new Button[6];   // U015: Rourke can have six things to talk about, and the sixth was the goodbye
        readonly Text[] answerTexts = new Text[6];
        readonly List<Bubble> bubbles = new();
        readonly RectTransform bubbleLayer;
        float noticeLeft, helpLeft, cardLeft, cardTime;
        readonly RectTransform wayPanel, wayArrow, wayHand;
        readonly Image wayHandImage;
        readonly Text wayName, wayFar;
        float wayShown, wayAngle;
        bool wayKnown;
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
            objective.horizontalOverflow = HorizontalWrapMode.Wrap;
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
            helpText = UiKit.Label(helpPanel, HelpText(), 15, UiKit.Cream);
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
            skip = UiKit.Label(bars, Bindings.Name(Act.Interact) + "   skip", 14, UiKit.Fade(UiKit.Cream, .55f), null, TextAnchor.MiddleRight).At(new Vector2(1, 1), new Vector2(-24, 30));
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
            Cards(dt);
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

        /// <summary>U010.5: the arrow's direction as drawn (degrees), for the smoke run.</summary>
        internal float WayAngle => wayAngle;
        internal float ZoomMap(float from, int notches) => minimap.Zoom(from, notches);

        /// <summary>Which way, and how far. Indoors both hands point to the door (<paramref name="door"/>).</summary>
        void Way(Guide guide, Vector2? door, int level, Player player, CityCamera camera, float dt)
        {
            var t = guide.Now;
            bool on = t != null && guide.Way.Count > 0;
            Show(wayPanel, on);
            // U010.5: straight toward it, and down there to the stairs or the ladder; it turns smoothly and at once, and near the
            // thing itself, where a step would swing it half round, it stays as it is
            Vector2 at = player.DrawnPos, d = on ? (door ?? guide.Goal) - at : Vector2.zero;
            // near the place itself, in a talk or a fight the faint hand stays out of the way
            bool needed = on && !Talking && !player.GunOut && !player.Danny.Down && d.sqrMagnitude > 110f * 110f;
            wayShown = Mathf.MoveTowards(wayShown, needed ? 1f : 0f, dt * 4f);
            Show(wayHand, wayShown > .01f);
            if (!on) { wayKnown = false; return; }
            float angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg - 90f;
            if (!wayKnown) wayAngle = angle;
            else if (d.sqrMagnitude > 24f * 24f) wayAngle = Mathf.LerpAngle(wayAngle, angle, 1f - Mathf.Exp(-14f * dt));
            wayKnown = true;
            var turn = Quaternion.Euler(0, 0, wayAngle);
            wayArrow.localRotation = turn;
            float straight = d.magnitude;
            string way = Guide.Compass(d);
            if (Changed(4, HashCode.Combine(t, Mathf.RoundToInt(straight / 60f), way, door != null, level)))
            {
                Set(wayName, t.Name == "" ? "Your case" : t.Name);
                Set(wayFar, door != null ? level > 0 ? "first, down the stairs" : level < 0 ? "first, up to the street" : "first, out by the door"
                    : straight < 180f ? "right here" : $"{Guide.Words(straight)} {way}");
            }
            if (wayShown <= .01f) return;
            Vector2 from = camera.Camera.WorldToScreenPoint(Map.ToUnity(at, 0));
            wayHand.anchoredPosition = from / Canvas.scaleFactor + (Vector2)(turn * Vector3.up) * (player.OnFoot ? 74f : 118f);
            wayHand.localRotation = turn;
            wayHandImage.color = new Color(1, 1, 1, .72f * wayShown);
        }

        // ------------------------------------------------------------------ U008: where the police are that he knows of

        readonly List<RectTransform> threatArrows = new();
        readonly List<Image> threatImages = new();
        readonly List<float> threatAlpha = new(), threatAngle = new(), threatSize = new();
        readonly List<(float angle, int n, float near)> threatGroups = new();
        internal int ThreatsShown { get { int n = 0; foreach (var a in threatAlpha) if (a > .05f) n++; return n; } }

        /// <summary>
        /// Small red arrows round Danny, further out than the way hand, toward the police he knows are after him and cannot
        /// see: one for each way they lie (coppers within a few degrees of each other go under one arrow, a little larger),
        /// fainter the further off, fading in and out. Whom he knows of is the game's business; the HUD only points.
        /// </summary>
        public void Threats(List<Vector2> at, Vector2 from, bool inCar, CityCamera camera, float dt)
        {
            threatGroups.Clear();
            foreach (var p in at)
            {
                Vector2 d = p - from;
                float a = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, near = d.magnitude;
                int g = threatGroups.FindIndex(x => Mathf.Abs(Mathf.DeltaAngle(x.angle, a)) < 24f);
                if (g < 0) threatGroups.Add((a, 1, near));
                else threatGroups[g] = (threatGroups[g].angle, threatGroups[g].n + 1, Mathf.Min(threatGroups[g].near, near));
            }
            if (threatGroups.Count > 5) threatGroups.RemoveRange(5, threatGroups.Count - 5);
            while (threatArrows.Count < 5)
            {
                var img = UiKit.Picture(play, MapPlaces.Icon("arrow"), Vector2.one * 22f);
                img.raycastTarget = false;
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.gameObject.SetActive(false);
                threatArrows.Add(r); threatImages.Add(img); threatAlpha.Add(0); threatAngle.Add(0); threatSize.Add(22f);
            }
            // each group keeps the arrow that pointed its way last time, so none of them jumps
            var used = new bool[threatArrows.Count];
            var wanted = new float[threatArrows.Count];
            foreach (var (angle, n, near) in threatGroups)
            {
                int best = -1;
                float bestD = 40f;
                for (int i = 0; i < threatArrows.Count; i++)
                    if (!used[i] && threatAlpha[i] > .01f && Mathf.Abs(Mathf.DeltaAngle(threatAngle[i], angle)) < bestD) { best = i; bestD = Mathf.Abs(Mathf.DeltaAngle(threatAngle[i], angle)); }
                if (best < 0) for (int i = 0; i < threatArrows.Count; i++) if (!used[i] && threatAlpha[i] <= .01f) { best = i; break; }
                if (best < 0) continue;
                used[best] = true;
                threatAngle[best] = Mathf.MoveTowardsAngle(threatAlpha[best] > .01f ? threatAngle[best] : angle, angle, 360f * dt);
                threatSize[best] = 20f + 4f * Mathf.Min(n - 1, 3);
                wanted[best] = Mathf.Lerp(1f, .55f, Mathf.InverseLerp(500f, 1600f, near));
            }
            Vector2 centre = camera.Camera.WorldToScreenPoint(Map.ToUnity(from, 0)) / Canvas.scaleFactor;
            for (int i = 0; i < threatArrows.Count; i++)
            {
                threatAlpha[i] = Mathf.MoveTowards(threatAlpha[i], wanted[i], dt * 3f);
                Show(threatArrows[i], threatAlpha[i] > .01f);
                if (threatAlpha[i] <= .01f) continue;
                float rad = threatAngle[i] * Mathf.Deg2Rad;
                threatArrows[i].anchoredPosition = centre + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (inCar ? 152f : 102f);
                threatArrows[i].localRotation = Quaternion.Euler(0, 0, threatAngle[i] - 90f);
                threatArrows[i].sizeDelta = Vector2.one * threatSize[i];
                threatImages[i].color = new Color(.92f, .16f, .12f, .88f * threatAlpha[i]);
            }
        }

        public void NoThreats() { for (int i = 0; i < threatArrows.Count; i++) { threatAlpha[i] = 0; Show(threatArrows[i], false); } }

        /// <summary>U003: how the police stand (nothing, looking, after him, armed), and the objective Danny follows.</summary>
        public void Track(Vector2? at) => minimap.Track(at);

        public void Law(string police, string followed)
        {
            Show(wanted, police != "");
            Set(wanted, police);
            Show(objective, followed != "");
            Set(objective, followed);
            if (followed != "") UiKit.Width(objective, Mathf.Min(330f, Mathf.Ceil(objective.preferredWidth) + 1f));   // U013: a quest's step is a sentence
        }

        // ------------------------------------------------------------------ U013: what the journal has new

        class NewsCard { public string Kind, Title, Text, Sound; }
        readonly Queue<NewsCard> cards = new();
        RectTransform slip;
        CanvasGroup slipFade;
        Text slipKind, slipTitle, slipText;
        float slipLeft;
        const float SlipIn = .25f, SlipOut = .5f;
        /// <summary>A card that comes up makes this sound.</summary>
        public event Action<string> CardShown;
        public string CardUp => slipLeft > 0 ? $"{slipKind.text}: {slipTitle.text}" : "";

        /// <summary>A slip of the journal's paper, shown when nobody is talking; the next waits for it.</summary>
        public void Card(string kind, string title, string text, string sound) => cards.Enqueue(new NewsCard { Kind = kind, Title = title, Text = text, Sound = sound });
        public void NoCards() { cards.Clear(); slipLeft = 0; if (slip != null) Show(slip, false); }

        void Cards(float dt)
        {
            if (Talking || Covered) { if (slip != null) Show(slip, false); return; }
            if (slipLeft <= 0)
            {
                if (cards.Count == 0) return;
                if (slip == null) MakeSlip();
                var c = cards.Dequeue();
                slipKind.text = c.Kind; slipTitle.text = c.Title; slipText.text = c.Text;
                slipKind.color = c.Kind is "IT WENT WRONG" or "TOO LATE" ? UiKit.Hex("a5301f") : UiKit.Hex("8a5a22");
                slipLeft = 4.5f + c.Text.Length * .03f;
                slipFade.alpha = 0;
                if (c.Sound != "") CardShown?.Invoke(c.Sound);
            }
            Show(slip, true);
            slipLeft -= dt;
            slipFade.alpha = slipLeft < SlipOut ? Mathf.Clamp01(slipLeft / SlipOut) : Mathf.Min(1f, slipFade.alpha + dt / SlipIn);
            if (slipLeft <= 0) Show(slip, false);
        }

        void MakeSlip()
        {
            var back = UiKit.Box(play, UiKit.Hex("efe5cb"));
            slip = back.rectTransform;
            slip.At(new Vector2(.5f, 1), new Vector2(0, 84));
            slipFade = slip.gameObject.AddComponent<CanvasGroup>();
            var edge = slip.gameObject.AddComponent<Outline>();
            edge.effectColor = UiKit.Hex("3b2a19"); edge.effectDistance = new Vector2(2, 2);
            UiKit.Stack(slip, 2, 14, TextAnchor.UpperCenter);
            slipKind = UiKit.Label(slip, "", 13, UiKit.Hex("8a5a22"), UiKit.SerifBold, TextAnchor.MiddleCenter);
            slipTitle = UiKit.Label(slip, "", 21, UiKit.Hex("2e2013"), UiKit.SerifBold, TextAnchor.MiddleCenter);
            slipText = UiKit.Label(slip, "", 16, UiKit.Hex("3b2a19"), UiKit.Serif, TextAnchor.UpperCenter);
            slipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Width(slipText, 430);
            UiKit.Label(slip, Bindings.Name(Act.Journal) + "   journal", 12, UiKit.Hex("6b5638"), null, TextAnchor.MiddleCenter);
        }

        public void Notice(string text) { notice.text = text; noticeLeft = 2.6f + text.Length * .015f; }
        /// <summary>U012: the keys card is up.</summary>
        public bool HelpShown => helpPanel.gameObject.activeSelf;
        public void HideHelp() { helpLeft = -1; Show(helpPanel, false); }
        /// <summary>U012: a click at this screen point falls on the keys card.</summary>
        public bool OnHelp(Vector2 screen) => HelpShown && RectTransformUtility.RectangleContainsScreenPoint(helpPanel, screen, null);
        public void ToggleHelp() { helpLeft = -1; helpText.text = HelpText(); Show(helpPanel, !helpPanel.gameObject.activeSelf); }
        public void ShowHelp(float seconds) { helpLeft = seconds; helpText.text = HelpText(); Show(helpPanel, true); }
        Text helpText;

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
