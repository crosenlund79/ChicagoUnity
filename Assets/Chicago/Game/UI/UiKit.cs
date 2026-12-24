using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The game's typefaces, colours and panels, and the few shapes the screens are made of.</summary>
    public static class UiKit
    {
        public static readonly Color Cream = Hex("f1e4c6"), Copper = Hex("d8a060"), Gilt = Hex("d8a860"), Warm = Hex("ffd9a0"), Tired = Hex("ffb070");
        public static readonly Color Dim = Fade(Cream, .65f), GiltDim = Fade(Gilt, .6f);
        static Font plain, serif, serifBold;
        static Sprite panel, rim;

        public static Font Plain => plain != null ? plain : plain = Resources.Load<Font>("Fonts/Fredoka");
        public static Font Serif => serif != null ? serif : serif = Resources.Load<Font>("Fonts/Caladea-Regular");
        public static Font SerifBold => serifBold != null ? serifBold : serifBold = Resources.Load<Font>("Fonts/Caladea-Bold");

        public static Color Hex(string s) => ColorUtility.TryParseHtmlString("#" + s, out var c) ? c : Color.magenta;
        public static Color Fade(Color c, float a) => new(c.r, c.g, c.b, a);

        public static Canvas Canvas(Transform parent, string name, int order, bool clickable)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280, 720);
            s.matchWidthOrHeight = 1f;   // always 720 high, like the original
            if (clickable) go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static void Events(Transform parent)
        {
            var go = new GameObject("Events");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            return r;
        }

        /// <summary>Pins a shape to a point of its parent: (0,1) is the top left corner. Offsets run right and down.</summary>
        public static T At<T>(this T c, Vector2 anchor, Vector2 offset, Vector2? size = null) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = new Vector2(offset.x, -offset.y);
            if (size != null) r.sizeDelta = size.Value;
            return c;
        }

        public static T Fill<T>(this T c, float margin = 0) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * margin;
            r.offsetMax = -Vector2.one * margin;
            return c;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Font font = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Node(parent, "Label").gameObject.AddComponent<Text>();
            t.font = font != null ? font : Plain;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Image Box(Transform parent, Color color)
        {
            var i = Node(parent, "Box").gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        public static Image Picture(Transform parent, string name, Vector2? size = null)
        {
            var i = Box(parent, Color.white);
            i.sprite = Art.Whole(name);
            i.rectTransform.sizeDelta = size ?? Art.Size(name);
            return i;
        }

        static Sprite Sliced(float border)
        {
            var t = Art.Texture("ui/panel");
            float k = t.width / 96f;
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f, k * 100f, 0, SpriteMeshType.FullRect, Vector4.one * border * k);
        }

        /// <summary>The copper-edged dark panel; it grows with what is in it.</summary>
        public static RectTransform Panel(Transform parent, string name, float spacing = 0, TextAnchor align = TextAnchor.UpperLeft)
        {
            if (panel == null) panel = Sliced(24f);
            var i = Node(parent, name).gameObject.AddComponent<Image>();
            i.sprite = panel;
            i.type = Image.Type.Sliced;
            i.raycastTarget = false;
            Stack(i.rectTransform, spacing, 14, align);
            return i.rectTransform;
        }

        /// <summary>Only the copper rim, laid over a map.</summary>
        public static Image Rim(Transform parent)
        {
            if (rim == null) rim = Sliced(12f);
            var i = Box(parent, Color.white);
            i.sprite = rim;
            i.type = Image.Type.Sliced;
            i.fillCenter = false;
            return i;
        }

        public static VerticalLayoutGroup Stack(RectTransform r, float spacing, int pad, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            var f = r.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return v;
        }

        public static RectTransform Row(Transform parent, float spacing = 12f)
        {
            var r = Node(parent, "Row");
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return r;
        }

        public static void Width(Component c, float width, float height = -1)
        {
            if (!c.TryGetComponent(out LayoutElement e)) e = c.gameObject.AddComponent<LayoutElement>();
            e.preferredWidth = e.minWidth = width;
            if (height >= 0) e.preferredHeight = e.minHeight = height;
        }

        /// <summary>U014: where the menus' and papers' own sounds go (Sounds.Tap).</summary>
        public static Action<string, float> Heard;
        static int heardAt = -1;
        /// <summary>A sound of the screens themselves: quiet, and only one of them for one press.</summary>
        public static void Tap(string name, float db = -9f)
        {
            if (heardAt == Time.frameCount) return;
            heardAt = Time.frameCount;
            Heard?.Invoke("ui/" + name, db);
        }

        /// <summary>The mouse or the arrows have come to a button: a very small sound.</summary>
        class Touched : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            public Button Button;
            void Over() { if (Button != null && Button.interactable) Tap("move", -17f); }
            public void OnPointerEnter(PointerEventData e) => Over();
            public void OnSelect(BaseEventData e) { if (e is AxisEventData) Over(); }
        }

        /// <summary>A line of text one can press: dim gilt, cream under the mouse.</summary>
        public static Button Button(Transform parent, string text, int size, Action pressed, Font font = null, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var back = Node(parent, text).gameObject.AddComponent<Image>();
            back.color = Color.white;
            var layout = back.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 5, 5);
            layout.childAlignment = align;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            var b = back.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            b.colors = new ColorBlock
            {
                normalColor = Fade(Gilt, 0), highlightedColor = Fade(Gilt, .16f), pressedColor = Fade(Gilt, .3f), selectedColor = Fade(Gilt, .12f),
                disabledColor = Fade(Gilt, 0), colorMultiplier = 1f, fadeDuration = .05f
            };
            // what it does may have a sound of its own (a page turned, a map opened); if not, it is a plain click
            b.onClick.AddListener(() => { pressed(); Tap(text is "Back" or "No" or "Resume" or "Close" ? "back" : "confirm"); });
            back.gameObject.AddComponent<Touched>().Button = b;
            Label(back.transform, text, size, color ?? Gilt, font != null ? font : SerifBold, align);
            return b;
        }

        public static void Enable(Button b, bool on)
        {
            b.interactable = on;
            var t = b.GetComponentInChildren<Text>();
            t.color = Fade(t.color, on ? 1f : .3f);
        }

        public static void Outline(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, .85f);
            o.effectDistance = new Vector2(1.5f, 1.5f);
        }
    }
}
