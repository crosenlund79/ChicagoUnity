using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago.Characters.Room
{
    /// <summary>The room's controls: who, which outfit, which motion and light on the left; every slot and its colours on the right; the figure's make-up and its pixel picture between.</summary>
    public class RoomUi : MonoBehaviour
    {
        const float Left = 246, Right = 330, Notes = 292, Line = 18;
        static readonly Color Back = new(.055f, .05f, .05f, 1), Raised = new(.13f, .115f, .1f, 1), Lit = new(.36f, .25f, .13f, 1);
        static readonly Slot[] Rows = Slots.All.Where(s => s != Slot.Accessories).ToArray();
        static readonly string[] Palette =
        {
            "17161a", "2c2b31", "3d3e46", "6c7078", "a6a7b2", "e8e4d8", "f2efe6", "c9c0a6", "a8875c", "7a5a33", "4a3527", "2a1a10",
            "1f2a52", "3f4d66", "4a6a8a", "2c6062", "1f5a3c", "2f4a36", "565c3c", "c89b28", "b5622a", "9e1f19", "6a2433", "5c3a62"
        };
        static readonly (Movement m, string title)[] Motions =
        {
            (Movement.Idle, "Idle"), (Movement.Walking, "Walk"), (Movement.Running, "Run"), (Movement.Turning, "Turn"), (Movement.Sitting, "Sit"), (Movement.StandingUp, "Stand up"),
            (Movement.Reaching, "Reach"), (Movement.Drinking, "Hold a glass"), (Movement.Carrying, "Hold a crate"), (Movement.CarryingAndWalking, "Carry a crate"), (Movement.Aiming, "Aim the .45"),
            (Movement.AimingAndWalking, "Aim, walking"), (Movement.Thompson, "Thompson"), (Movement.ThompsonAndWalking, "Thompson, walk"), (Movement.Lying, "Lie (down)")
        };

        sealed class Press
        {
            public Image Back;
            public Text Text;
            public Func<bool> On;
        }

        CharacterRoom room;
        RectTransform left, right, notes, outfits, accessories, colours;
        readonly List<Press> presses = new(), outfitPresses = new(), accessoryPresses = new(), colourPresses = new();
        readonly Dictionary<Slot, (Text item, Image colour, Image back)> slotRows = new();
        Text title, describe;
        ScrollRect scroll;
        RawImage pixel, shipped;
        Texture2D live;
        Sprite shippedSprite;
        Slider turn, zoom, height, red, green, blue;
        string item = "", channel = "";
        ModularCharacter listened;
        bool showNotes = true, quiet, dirty = true;
        float nextPixel;

        public bool ShowNotes
        {
            get => showNotes;
            set { showNotes = value; notes.gameObject.SetActive(value); dirty = true; }
        }

        // ------------------------------------------------------------------ the pieces

        Press Button(RectTransform parent, float x, float y, float w, string text, Action pressed, Func<bool> on = null, List<Press> list = null, int size = 11, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var back = UiKit.Box(parent, Raised).At(Vector2.up, new Vector2(x, y), new Vector2(w, Line - 2));
            back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var c = ColorBlock.defaultColorBlock;
            c.highlightedColor = new Color(1.35f, 1.3f, 1.2f);
            c.colorMultiplier = 1;
            c.fadeDuration = .04f;
            b.colors = c;
            b.onClick.AddListener(() => pressed());
            var t = UiKit.Label(back.transform, text, size, UiKit.Cream, null, align).Fill(4);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.rectTransform.offsetMin = new Vector2(5, -2);
            t.rectTransform.offsetMax = new Vector2(-2, 2);
            var p = new Press { Back = back, Text = t, On = on };
            (list ?? presses).Add(p);
            return p;
        }

        static Text Head(RectTransform parent, float x, float y, string text) =>
            UiKit.Label(parent, text, 13, UiKit.Gilt, UiKit.SerifBold).At(Vector2.up, new Vector2(x, y), new Vector2(200, 18));

        static RectTransform Panel(Transform parent, string name, Vector2 anchor, float w, float offset = 0)
        {
            var i = UiKit.Box(parent, Back);
            i.name = name;
            i.raycastTarget = true;
            var r = i.rectTransform;
            r.anchorMin = new Vector2(anchor.x, 0);
            r.anchorMax = new Vector2(anchor.x, 1);
            r.pivot = new Vector2(anchor.x, 1);
            r.sizeDelta = new Vector2(w, 0);
            r.anchoredPosition = new Vector2(offset, 0);
            return r;
        }

        Slider Slide(Transform parent, float x, float y, float w, string name, float from, float to, Action<float> moved, Color? colour = null)
        {
            UiKit.Label(parent, name, 11, UiKit.Dim).At(Vector2.up, new Vector2(x, y), new Vector2(54, 16));
            var r = UiKit.Node(parent, name).At(Vector2.up, new Vector2(x + 54, y + 1), new Vector2(w - 54, 14));
            var groove = UiKit.Box(r, Raised).Fill();
            groove.rectTransform.offsetMin = new Vector2(0, 4);
            groove.rectTransform.offsetMax = new Vector2(0, -4);
            groove.raycastTarget = true;
            var area = UiKit.Node(r, "Area").Fill();
            area.offsetMin = new Vector2(5, 0);
            area.offsetMax = new Vector2(-5, 0);
            var knob = UiKit.Box(area, colour ?? UiKit.Copper);
            knob.raycastTarget = true;
            knob.rectTransform.sizeDelta = new Vector2(10, 0);
            var s = r.gameObject.AddComponent<Slider>();
            s.handleRect = knob.rectTransform;
            s.targetGraphic = knob;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.minValue = from;
            s.maxValue = to;
            s.onValueChanged.AddListener(v => { if (!quiet) moved(v); });
            return s;
        }

        // ------------------------------------------------------------------ putting it together

        public void Make(CharacterRoom of)
        {
            room = of;
            UiKit.Events(transform);
            var canvas = UiKit.Canvas(transform, "Room controls", 10, true);
            left = Panel(canvas.transform, "Left", Vector2.zero, Left);
            right = Panel(canvas.transform, "Right", Vector2.one, Right);
            notes = Panel(canvas.transform, "Notes", Vector2.one, Notes, -Right - 2);
            MakeLeft();
            MakeRight();
            MakeNotes();
            MakeBottom(canvas.transform);
            room.Switched += () => dirty = true;
        }

        void MakeLeft()
        {
            UiKit.Label(left, "Character testing room", 16, UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(10, 6), new Vector2(230, 20));
            UiKit.Label(left, "MC001  drag: turn and tilt   wheel: zoom", 10, UiKit.Dim).At(Vector2.up, new Vector2(10, 26), new Vector2(230, 14));
            float y = 44;
            for (int i = 0; i < room.People.Count; i++)
            {
                int n = i;
                Button(left, 10 + i % 2 * 114, y + i / 2 * Line, 112, room.People[i].Definition.Title, () => room.Select(n), () => !room.LineUp && room.Selected == n);
            }
            Button(left, 124, y + 2 * Line, 112, "All of them", () => room.ShowAll(true), () => room.LineUp);
            y += 3 * Line + 4;
            Head(left, 10, y, "Outfits");
            outfits = UiKit.Node(left, "Outfits").At(Vector2.up, new Vector2(0, y + 20), new Vector2(Left, 16 * Line));
            y += 20 + 15 * Line + 2;
            Button(left, 10, y, 226, "Reset appearance", () => room.Who.ResetAppearance(), null, null, 12, TextAnchor.MiddleCenter).Back.color = Lit;
            y += Line + 6;
            Head(left, 10, y, "Motion");
            Button(left, 124, y, 112, "Pause", () => room.Paused = !room.Paused, () => room.Paused);
            y += 20;
            for (int i = 0; i < Motions.Length; i++)
            {
                var (m, name) = Motions[i];
                Button(left, 10 + i % 2 * 114, y + i / 2 * Line, 112, name, () => room.Play(m), () => room.Movement == m);
            }
            y += 8 * Line + 4;
            Head(left, 10, y, "Light");
            y += 20;
            string[] names = { "Neutral", "Night street", "Warm room" };
            for (int i = 0; i < 3; i++)
            {
                var l = (RoomLight)i;
                Button(left, 10 + i * 76, y, 74, names[i], () => room.SetLight(l), () => room.Light == l);
            }
        }

        void MakeRight()
        {
            title = UiKit.Label(right, "", 14, UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(10, 6), new Vector2(Right - 20, 18));
            float y = 28;
            foreach (var slot in Rows)
            {
                var s = slot;
                UiKit.Label(right, Slots.Title(s), 11, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(96, 16));
                Button(right, 106, y, 16, "<", () => Cycle(s, -1), null, null, 11, TextAnchor.MiddleCenter);
                var name = Button(right, 123, y, 148, "", () => Pick(room.Who.Worn(s)), () => room.Who.Worn(s)?.Item.id == item);
                Button(right, 272, y, 16, ">", () => Cycle(s, 1), null, null, 11, TextAnchor.MiddleCenter);
                var colour = UiKit.Box(right, Color.clear).At(Vector2.up, new Vector2(290, y), new Vector2(12, 16));
                if (!Slots.IsRequired(s)) Button(right, 304, y, 16, "x", () => room.Who.Unequip(s), null, null, 11, TextAnchor.MiddleCenter);
                slotRows[s] = (name.Text, colour, name.Back);
                y += Line;
            }
            y += 2;
            Head(right, 10, y, "Accessories (any number)");
            accessories = UiKit.Node(right, "Accessories").At(Vector2.up, new Vector2(0, y + 20), new Vector2(Right, 5 * Line));
            y += 20 + 5 * Line + 2;
            colours = UiKit.Node(right, "Colours").At(Vector2.up, new Vector2(0, y), new Vector2(Right, 190));
        }

        void MakeNotes()
        {
            Head(notes, 8, 6, "What the figure is made of");
            var view = UiKit.Box(notes, new Color(0, 0, 0, .25f));
            view.raycastTarget = true;
            view.Fill();
            view.rectTransform.offsetMin = new Vector2(4, 190);
            view.rectTransform.offsetMax = new Vector2(-4, -26);
            view.gameObject.AddComponent<RectMask2D>();
            describe = UiKit.Label(view.transform, "", 10, UiKit.Cream, null, TextAnchor.UpperLeft);
            describe.horizontalOverflow = HorizontalWrapMode.Wrap;
            describe.lineSpacing = .95f;
            var r = describe.rectTransform;
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0, 1);
            r.offsetMin = new Vector2(4, 0);
            r.offsetMax = new Vector2(-4, 0);
            describe.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = r;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 24;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RawImage Picture(float x, string under)
            {
                var box = UiKit.Box(notes, new Color(.2f, .2f, .22f, 1)).At(Vector2.zero, new Vector2(x, -22), new Vector2(138, 138));
                var i = UiKit.Node(box.transform, "Pixels").gameObject.AddComponent<RawImage>().Fill();
                i.raycastTarget = false;
                UiKit.Label(notes, under, 10, UiKit.Dim, null, TextAnchor.MiddleCenter).At(Vector2.zero, new Vector2(x, -4), new Vector2(138, 16));
                return i;
            }
            UiKit.Label(notes, "As the game draws people: straight down", 11, UiKit.Gilt, UiKit.SerifBold).At(Vector2.zero, new Vector2(8, -164), new Vector2(270, 16));
            pixel = Picture(6, "this figure, now");
            shipped = Picture(148, "the shipped sheet, standing");
        }

        void MakeBottom(Transform canvas)
        {
            var bar = UiKit.Node(canvas, "Bottom");
            bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.zero;
            bar.sizeDelta = new Vector2(260, 76);
            bar.anchoredPosition = new Vector2(Left + 8, 6);
            UiKit.Box(bar, new Color(Back.r, Back.g, Back.b, .8f)).Fill().raycastTarget = true;
            turn = Slide(bar, 8, 4, 244, "Turn", -180, 180, v => { room.Turn = v; room.Face(); });
            height = Slide(bar, 8, 20, 244, "Height", -8, 90, v => room.Height = v);
            zoom = Slide(bar, 8, 36, 244, "Distance", .8f, 9, v => room.Zoom = v);
            Button(bar, 8, 55, 118, "Notes and pixels", () => ShowNotes = !ShowNotes, () => ShowNotes);
            Button(bar, 130, 55, 122, "Skirts as baked", () =>
            {
                var to = room.Who.Drapes == DrapeMode.Follow ? DrapeMode.AsBaked : DrapeMode.Follow;
                foreach (var p in room.People) p.Drapes = to;
            }, () => room.Who.Drapes == DrapeMode.AsBaked);
        }

        // ------------------------------------------------------------------ slots and colours

        void Cycle(Slot slot, int by)
        {
            var who = room.Who;
            var all = room.catalog.For(slot, who.Definition.body);
            if (all.Count == 0) return;
            int none = Slots.IsRequired(slot) ? 0 : 1, at = all.IndexOf(who.Worn(slot)?.Item);   // -1: nothing
            int n = all.Count + none, next = ((at + by + none) % n + n) % n - none;
            if (next < 0) who.Unequip(slot);
            else
            {
                who.Equip(all[next]);
                Pick(who.Worn(slot));
            }
        }

        public void Pick(WornItem w)
        {
            item = w?.Item.id ?? "";
            channel = w != null && w.Item.channels.Count > 0 ? w.Item.channels[0].name : "";
            dirty = true;
        }

        static Color Shown(ModularCharacter who, WornItem w, string channel)
        {
            var o = w.Override(channel);
            return o is { changeColour: true } ? o.colour : channel == "skin" ? who.Definition.skin : channel == "hair" ? who.Definition.hairColour : w.Item.Channel(channel)?.colour ?? Color.grey;
        }

        static void Empty(RectTransform r, List<Press> list)
        {
            foreach (Transform t in r) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            list.Clear();
        }

        void Outfits()
        {
            Empty(outfits, outfitPresses);
            var all = room.catalog.OutfitsFor(room.Who.Definition.body);
            for (int i = 0; i < all.Count && i < 15; i++)
            {
                var o = all[i];
                Button(outfits, 10, i * Line, 226, o.Title, () => room.Who.Apply(o), () => room.Who.Outfit == o, outfitPresses);
            }
        }

        void Accessories()
        {
            Empty(accessories, accessoryPresses);
            var all = room.catalog.For(Slot.Accessories, room.Who.Definition.body);
            for (int i = 0; i < all.Count && i < 15; i++)
            {
                var a = all[i];
                Button(accessories, 10 + i % 3 * 104, i / 3 * Line, 102, a.Title, () =>
                {
                    if (room.Who.Wears(a.id)) room.Who.Unequip(a.id);
                    else { room.Who.Equip(a); Pick(room.Who.Worn(a.id)); }
                }, () => room.Who.Wears(a.id), accessoryPresses, 10);
            }
        }

        void Colours()
        {
            Empty(colours, colourPresses);
            red = green = blue = null;
            var who = room.Who;
            var w = who.Worn(item);
            if (w == null)
            {
                Head(colours, 10, 0, "Colours: press an item's name");
                return;
            }
            Head(colours, 10, 0, w.Item.Title);
            Button(colours, 220, 0, 100, "Its own colours", () => who.ClearChanges(item), null, colourPresses, 10, TextAnchor.MiddleCenter);
            float wide = Mathf.Min(102, 310f / Mathf.Max(1, w.Item.channels.Count));
            for (int i = 0; i < w.Item.channels.Count; i++)
            {
                string c = w.Item.channels[i].name;
                Button(colours, 10 + i * wide, 20, wide - 2, c, () => { channel = c; dirty = true; }, () => channel == c, colourPresses);
            }
            for (int i = 0; i < Palette.Length; i++)
            {
                var c = UiKit.Hex(Palette[i]);
                var b = Button(colours, 10 + i % 12 * 25.8f, 40 + i / 12 * Line, 24, "", () => who.SetColour(item, channel, c), null, colourPresses);
                b.Back.color = c;
                b.On = null;
            }
            var now = Shown(who, w, channel);
            void Mix() => who.SetColour(item, channel, new Color(red.value, green.value, blue.value));
            red = Slide(colours, 10, 78, 310, "Red", 0, 1, _ => Mix(), new Color(.8f, .3f, .25f));
            green = Slide(colours, 10, 93, 310, "Green", 0, 1, _ => Mix(), new Color(.35f, .65f, .35f));
            blue = Slide(colours, 10, 108, 310, "Blue", 0, 1, _ => Mix(), new Color(.35f, .5f, .85f));
            quiet = true;
            (red.value, green.value, blue.value) = (now.r, now.g, now.b);
            quiet = false;
            var o = w.Override(channel);
            string pattern = o is { changePattern: true } ? o.pattern : w.Item.Channel(channel)?.pattern ?? "";
            Button(colours, 10, 126, 310, "Weave: " + (pattern == "" ? "plain" : pattern), () =>
                who.SetPattern(item, channel, Weave.Names[(Array.IndexOf(Weave.Names, pattern) + 1) % Weave.Names.Length]), null, colourPresses);
        }

        // ------------------------------------------------------------------ keeping it up to date

        void Changed() => dirty = true;

        void Refresh()
        {
            dirty = false;
            var who = room.Who;
            if (listened != who)
            {
                if (listened != null) listened.Changed -= Changed;
                listened = who;
                who.Changed += Changed;
                // the outermost garment's colours to begin with
                Pick(who.Worn(Slot.Coat) ?? who.Worn(Slot.Jacket) ?? who.Worn(Slot.Dress) ?? who.Worn(Slot.Shirt));
                dirty = false;
                Outfits();
                Accessories();
                string sheet = who.Definition.shippedSheet;
                shippedSprite = !string.IsNullOrEmpty(sheet) && Art.HasFigure(sheet) ? Art.Frame("px/people/" + sheet, 10, 16, 40) : null;   // facing south
                shipped.enabled = shippedSprite != null;
                if (shippedSprite != null)
                {
                    var t = shippedSprite.texture;
                    t.filterMode = FilterMode.Point;
                    shipped.texture = t;
                    // the cell is 48 x 54 of the 60 x 60 the other picture shows
                    var r = shippedSprite.textureRect;
                    shipped.uvRect = new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height);
                    float side = 138 / 60f;
                    shipped.rectTransform.offsetMin = new Vector2(6 * side, 3 * side);
                    shipped.rectTransform.offsetMax = new Vector2(-6 * side, -3 * side);
                }
            }
            title.text = who.Definition.Title;
            foreach (var (slot, row) in slotRows)
            {
                var w = who.Worn(slot);
                row.item.text = w != null ? w.Item.Title : "-";
                row.item.color = w != null ? UiKit.Cream : UiKit.Dim;
                row.colour.color = w != null && w.Item.channels.Count > 0 ? Shown(who, w, w.Item.channels[0].name) : Color.clear;
            }
            // dragging a colour keeps its sliders: they are made anew only when another item or channel is meant
            if (red == null || !Dragging()) Colours();
            describe.text = who.Describe() + "\nJoints and what hangs on them\n" + who.Hierarchy();
        }

        bool Dragging()
        {
            var on = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            return on != null && mouse != null && mouse.leftButton.isPressed && (on == red.gameObject || on == green.gameObject || on == blue.gameObject);
        }

        void LateUpdate() => Bring();

        /// <summary>Everything as it is now (the checks call it before a picture).</summary>
        public void Bring(bool atOnce = false)
        {
            if (dirty || atOnce) Refresh();
            foreach (var list in new[] { presses, outfitPresses, accessoryPresses, colourPresses })
                foreach (var p in list)
                    if (p.On != null) p.Back.color = p.On() ? Lit : Raised;
            quiet = true;
            turn.value = Mathf.Repeat(room.Who.transform.eulerAngles.y + 180, 360) - 180;
            height.value = room.Height;
            zoom.value = room.Zoom;
            quiet = false;
            float wide = ((RectTransform)left.parent).rect.width;
            room.View = new Vector2(Left / wide, 1 - (Right + (showNotes ? Notes + 2 : 0)) / wide);
            if (!showNotes || !atOnce && Time.unscaledTime < nextPixel) return;
            nextPixel = Time.unscaledTime + .06f;
            room.Pixels.Live(room.Who, ref live, 180);   // who looks at the camera looks down the picture
            pixel.texture = live;
        }

        void OnDestroy() => Destroy(live);
    }
}
