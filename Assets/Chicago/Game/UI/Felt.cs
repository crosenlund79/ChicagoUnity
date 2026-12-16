using Chicago.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>U004: the pieces the gaming screens share - playing cards, chips, a slide from one place to another.</summary>
    public static class Felt
    {
        public static readonly Color Ink = UiKit.Hex("1c1a1e"), RedInk = UiKit.Hex("a3201e"), Gold = UiKit.Hex("ffd86a"), Win = UiKit.Hex("ffd86a"), Lose = UiKit.Hex("c4423a");
        static readonly int[] Denominations = { 5, 10, 25, 100, 500 };
        static readonly Color[] ChipColours = { UiKit.Hex("e8e0cf"), UiKit.Hex("c0392b"), UiKit.Hex("2f5fa8"), UiKit.Hex("2f7a46"), UiKit.Hex("1c1a1e") };
        static readonly string[] SuitArt = { "ui/suit_spades", "ui/suit_hearts", "ui/suit_diamonds", "ui/suit_clubs" };

        public class Card
        {
            public RectTransform Root;
            public Image Face, Suit, Mark;
            public Text Rank, Corner;
            public int Value = -1;
            public bool Up;
        }

        public static Card MakeCard(Transform parent, float scale = 1f)
        {
            var c = new Card();
            c.Face = UiKit.Picture(parent, "ui/card_face", new Vector2(72, 100) * scale);
            c.Root = c.Face.rectTransform;
            c.Mark = UiKit.Box(c.Root, UiKit.Fade(Win, 0));
            c.Mark.rectTransform.anchorMin = Vector2.zero; c.Mark.rectTransform.anchorMax = Vector2.one;
            c.Mark.rectTransform.offsetMin = -Vector2.one * 4; c.Mark.rectTransform.offsetMax = Vector2.one * 4;
            c.Mark.transform.SetAsFirstSibling();
            c.Rank = UiKit.Label(c.Root, "", Mathf.RoundToInt(26 * scale), Ink, UiKit.SerifBold, TextAnchor.UpperLeft).At(new Vector2(0, 1), new Vector2(7 * scale, 4 * scale), new Vector2(60, 30) * scale);
            c.Corner = UiKit.Label(c.Root, "", Mathf.RoundToInt(26 * scale), Ink, UiKit.SerifBold, TextAnchor.LowerRight).At(new Vector2(1, 0), new Vector2(-7 * scale, 4 * scale), new Vector2(60, 30) * scale);
            c.Suit = UiKit.Picture(c.Root, "ui/suit_spades", new Vector2(36, 36) * scale);
            c.Suit.rectTransform.anchoredPosition = new Vector2(0, -4 * scale);
            return c;
        }

        public static void Show(Card c, int value, bool up, string mark = "")
        {
            c.Value = value;
            c.Up = up && value >= 0;
            c.Root.gameObject.SetActive(value >= 0 || !up);
            c.Face.sprite = Art.Whole(c.Up ? "ui/card_face" : "ui/card_back");
            c.Rank.gameObject.SetActive(c.Up);
            c.Corner.gameObject.SetActive(c.Up);
            c.Suit.gameObject.SetActive(c.Up);
            c.Mark.color = UiKit.Fade(mark == "win" ? Win : UiKit.Cream, mark == "win" ? .95f : mark == "best" ? .35f : 0);
            if (!c.Up) return;
            var ink = Cards.Red(value) ? RedInk : Ink;
            c.Rank.text = c.Corner.text = Cards.Faces[Cards.Rank(value)];
            c.Rank.color = c.Corner.color = ink;
            c.Suit.sprite = Art.Whole(SuitArt[Cards.Suit(value)]);
        }

        public static Color ChipColour(int cents)
        {
            int k = 0;
            for (int i = 0; i < Denominations.Length; i++) if (cents >= Denominations[i]) k = i;
            return ChipColours[k];
        }

        /// <summary>A chip with the amount on it (a stack's worth, in its biggest colour).</summary>
        public static (Image chip, Text label) Chip(Transform parent, int cents, float size = 30f)
        {
            var i = UiKit.Picture(parent, "ui/poker_chip", new Vector2(size, size));
            i.color = ChipColour(cents);
            var t = UiKit.Label(i.transform, Short(cents), Mathf.RoundToInt(size * .38f), UiKit.Cream, UiKit.SerifBold, TextAnchor.MiddleCenter);
            t.rectTransform.anchoredPosition = new Vector2(0, -size * .78f);
            UiKit.Outline(t);
            return (i, t);
        }

        public static void SetChip((Image chip, Text label) c, int cents)
        {
            c.chip.gameObject.SetActive(cents > 0);
            c.chip.color = ChipColour(cents);
            c.label.text = Short(cents);
        }

        public static string Short(int cents) => cents % 100 == 0 ? $"${cents / 100}" : cents < 100 ? $"{cents}¢" : $"${cents / 100}.{cents % 100:00}";
    }

    /// <summary>A slide from one place to another over a short time (cards dealt, chips pushed to the winner).</summary>
    public class Slide : MonoBehaviour
    {
        Vector2 from, to;
        float t, time;
        bool hideAtEnd;

        public static void Go(RectTransform r, Vector2 from, Vector2 to, float time, bool hideAtEnd = false)
        {
            if (!r.TryGetComponent(out Slide s)) s = r.gameObject.AddComponent<Slide>();
            s.from = from; s.to = to; s.time = Mathf.Max(.01f, time); s.t = 0; s.hideAtEnd = hideAtEnd; s.enabled = true;
            r.anchoredPosition = from;
            r.gameObject.SetActive(true);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k);
            ((RectTransform)transform).anchoredPosition = Vector2.LerpUnclamped(from, to, k);
            if (t < time) return;
            enabled = false;
            if (hideAtEnd) gameObject.SetActive(false);
        }
    }

    /// <summary>Clicks on a picture, with where on it (the roulette layout), the right button too.</summary>
    public class Clicks : MonoBehaviour, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler
    {
        public System.Action<Vector2, bool> Clicked;
        public System.Action<Vector2?> Hover;

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            var r = ((RectTransform)transform).rect;
            return new Vector2(p.x - r.xMin, r.yMax - p.y);   // from the top left, right and down
        }

        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke(Local(e), e.button == PointerEventData.InputButton.Right);
        public void OnPointerMove(PointerEventData e) => Hover?.Invoke(Local(e));
        public void OnPointerExit(PointerEventData e) => Hover?.Invoke(null);
    }
}
