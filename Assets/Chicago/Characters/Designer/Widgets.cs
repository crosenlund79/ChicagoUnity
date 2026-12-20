using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chicago.Characters.Designer
{
    /// <summary>A picture one presses or drags in; tells where, 0 to 1 from the lower left.</summary>
    public sealed class Picked : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<Vector2> At;
        public void OnPointerDown(PointerEventData e) => Tell(e);
        public void OnDrag(PointerEventData e) => Tell(e);

        void Tell(PointerEventData e)
        {
            var r = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) return;
            At?.Invoke(new Vector2(Mathf.Clamp01((p.x - r.rect.xMin) / r.rect.width), Mathf.Clamp01((p.y - r.rect.yMin) / r.rect.height)));
        }
    }

    /// <summary>The few controls the designer is made of, in the game's typeface and colours.</summary>
    public static class Widgets
    {
        public static readonly Color Back = new(.055f, .05f, .05f, 1), Raised = new(.13f, .115f, .1f, 1), Chosen = new(.36f, .25f, .13f, 1), Field = new(.03f, .028f, .028f, 1);

        public sealed class Press
        {
            public Button Button;
            public Image Back;
            public Text Text;
            public Func<bool> On;

            public void Show()
            {
                if (On != null && Back != null) Back.color = On() ? Chosen : Raised;
            }
        }

        public static Press Push(Transform parent, string text, Action pressed, Func<bool> on = null, int size = 11, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var back = UiKit.Box(parent, Raised);
            back.name = text;
            back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var c = ColorBlock.defaultColorBlock;
            c.highlightedColor = new Color(1.35f, 1.3f, 1.2f);
            c.disabledColor = new Color(1, 1, 1, .45f);
            c.fadeDuration = .04f;
            b.colors = c;
            b.onClick.AddListener(() => pressed());
            var t = UiKit.Label(back.transform, text, size, UiKit.Cream, null, align).Fill();
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.rectTransform.offsetMin = new Vector2(align == TextAnchor.MiddleLeft ? 5 : 1, -3);
            t.rectTransform.offsetMax = new Vector2(-1, 3);
            return new Press { Button = b, Back = back, Text = t, On = on };
        }

        public static Press Push(Transform parent, float x, float y, float w, float h, string text, Action pressed, Func<bool> on = null, int size = 11, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var p = Push(parent, text, pressed, on, size, align);
            p.Back.At(Vector2.up, new Vector2(x, y), new Vector2(w, h));
            return p;
        }

        public static Text Head(Transform parent, float x, float y, string text) =>
            UiKit.Label(parent, text, 13, UiKit.Gilt, UiKit.SerifBold).At(Vector2.up, new Vector2(x, y), new Vector2(200, 18));

        public static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 from, Vector2 to)
        {
            var i = UiKit.Box(parent, Back);
            i.name = name;
            i.raycastTarget = true;
            var r = i.rectTransform;
            (r.anchorMin, r.anchorMax, r.offsetMin, r.offsetMax) = (min, max, from, to);
            return r;
        }

        /// <summary>In a row of n of a strip as wide as it happens to be, the place of the i-th.</summary>
        public static T Cell<T>(this T c, float i, float n, float y, float h, float span = 1) where T : Component
        {
            var r = (RectTransform)c.transform;
            (r.anchorMin, r.anchorMax) = (new Vector2(i / n, 1), new Vector2((i + span) / n, 1));
            (r.offsetMin, r.offsetMax) = (new Vector2(1, -y - h), new Vector2(-1, -y));
            return c;
        }

        public static Slider Slide(Transform parent, string name, float from, float to, Action<float> moved, bool whole = false)
        {
            var r = UiKit.Node(parent, name);
            var groove = UiKit.Box(r, Raised).Fill();
            groove.rectTransform.offsetMin = new Vector2(0, 5);
            groove.rectTransform.offsetMax = new Vector2(0, -5);
            groove.raycastTarget = true;
            var area = UiKit.Node(r, "Area").Fill();
            area.offsetMin = new Vector2(5, 0);
            area.offsetMax = new Vector2(-5, 0);
            var knob = UiKit.Box(area, UiKit.Copper);
            knob.raycastTarget = true;
            knob.rectTransform.sizeDelta = new Vector2(10, 0);
            var s = r.gameObject.AddComponent<Slider>();
            s.handleRect = knob.rectTransform;
            s.targetGraphic = knob;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.minValue = from;
            s.maxValue = to;
            s.wholeNumbers = whole;
            s.onValueChanged.AddListener(v => moved(v));
            return s;
        }

        public static InputField Input(Transform parent, string name, string hint, int size = 12, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var back = UiKit.Box(parent, Field);
            back.name = name;
            back.raycastTarget = true;
            var f = back.gameObject.AddComponent<InputField>();
            Text Line(string text, Color colour)
            {
                var t = UiKit.Label(back.transform, text, size, colour, null, align).Fill();
                t.supportRichText = false;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.rectTransform.offsetMin = new Vector2(5, 0);
                t.rectTransform.offsetMax = new Vector2(-3, 0);
                return t;
            }
            f.textComponent = Line("", UiKit.Cream);
            f.placeholder = Line(hint, UiKit.Fade(UiKit.Cream, .4f));
            f.targetGraphic = back;
            f.navigation = new Navigation { mode = Navigation.Mode.None };
            f.caretColor = UiKit.Gilt;
            f.customCaretColor = true;
            f.selectionColor = UiKit.Fade(UiKit.Gilt, .35f);
            return f;
        }

        /// <summary>A list that scrolls, with a narrow bar; rows are put in its content, from the top.</summary>
        public static RectTransform List(Transform parent, string name, out ScrollRect scroll)
        {
            var view = UiKit.Box(parent, new Color(0, 0, 0, .25f));
            view.name = name;
            view.raycastTarget = true;
            var window = UiKit.Node(view.transform, "Window").Fill();
            window.offsetMax = new Vector2(-8, 0);
            window.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Node(window, "Rows");
            (content.anchorMin, content.anchorMax, content.pivot) = (new Vector2(0, 1), Vector2.one, new Vector2(0, 1));
            content.sizeDelta = Vector2.zero;
            var track = UiKit.Box(view.transform, Raised);
            track.raycastTarget = true;
            var t = track.rectTransform;
            (t.anchorMin, t.anchorMax, t.offsetMin, t.offsetMax) = (new Vector2(1, 0), Vector2.one, new Vector2(-6, 0), Vector2.zero);
            var handle = UiKit.Box(track.transform, UiKit.Fade(UiKit.Gilt, .5f));
            handle.raycastTarget = true;
            handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll = view.gameObject.AddComponent<ScrollRect>();
            (scroll.content, scroll.viewport, scroll.verticalScrollbar) = (content, window, bar);
            scroll.horizontal = false;
            scroll.scrollSensitivity = 20;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        public static void Empty(RectTransform r)
        {
            for (int i = r.childCount - 1; i >= 0; i--)
            {
                var g = r.GetChild(i).gameObject;
                g.SetActive(false);
                g.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(g);
            }
        }

        public static void Show(IEnumerable<Press> all)
        {
            foreach (var p in all) p.Show();
        }
    }
}
