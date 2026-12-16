using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U004: how Danny is (the original's StatusScreen, C key): his figure from the front in six pieces, each tinted by how
    /// badly it is hurt, the word for it beside, and what the wounds do to him - a limp, an unsteady gun hand, a wound going
    /// bad - and what the Doc would charge. Not an inventory. The game waits while it is open.
    /// </summary>
    public class ConditionScreen
    {
        static readonly Color[] Tint = { UiKit.Hex("d9d2c2"), UiKit.Hex("e8b450"), UiKit.Hex("e0663a"), UiKit.Hex("b8241c") };
        readonly RectTransform root;
        readonly Dictionary<string, Image> pieces = new();
        readonly Dictionary<string, (Image swatch, Text state)> rows = new();
        readonly Text effects, price;
        BodyCondition condition;

        public bool Open => root.gameObject.activeSelf;

        public ConditionScreen(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Condition", 41, false);
            root = UiKit.Node(canvas.transform, "Condition").Fill();
            UiKit.Box(root, UiKit.Fade(UiKit.Hex("1b1611"), .94f)).Fill();
            var fig = UiKit.Node(root, "Figure");
            fig.anchorMin = fig.anchorMax = fig.pivot = new Vector2(.5f, .5f);
            fig.anchoredPosition = new Vector2(-260, 0);
            foreach (var r in BodyCondition.Order)
                pieces[r] = UiKit.Picture(fig, "ui/status_" + r, new Vector2(240, 480));
            var x = 40f;
            UiKit.Label(root, "DANNY \"DIMES\" MERCER", 24, UiKit.Copper, UiKit.SerifBold).At(new Vector2(.5f, .5f), new Vector2(x + 170, -190), new Vector2(420, 30));
            float y = -140;
            foreach (var r in BodyCondition.Order)
            {
                var sw = UiKit.Box(root, Tint[0]).At(new Vector2(.5f, .5f), new Vector2(x + 7, y), new Vector2(14, 14));
                UiKit.Label(root, BodyCondition.Names[r], 18, UiKit.Cream, UiKit.Serif).At(new Vector2(.5f, .5f), new Vector2(x + 100, y), new Vector2(160, 26));
                var st = UiKit.Label(root, "", 18, UiKit.Dim, UiKit.SerifBold).At(new Vector2(.5f, .5f), new Vector2(x + 260, y), new Vector2(160, 26));
                rows[r] = (sw, st);
                y += 32;
            }
            effects = UiKit.Label(root, "", 16, UiKit.Cream, UiKit.Plain, TextAnchor.UpperLeft).At(new Vector2(.5f, .5f), new Vector2(x + 210, y + 80), new Vector2(420, 150));
            effects.lineSpacing = 1.15f;
            price = UiKit.Label(root, "", 16, UiKit.Gilt, UiKit.Serif, TextAnchor.UpperLeft).At(new Vector2(.5f, .5f), new Vector2(x + 210, y + 170), new Vector2(420, 26));
            UiKit.Label(root, "C or Esc   close", 14, UiKit.Dim, UiKit.Plain, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -30), new Vector2(400, 24));
            root.gameObject.SetActive(false);
        }

        public void Show(BodyCondition c)
        {
            condition = c;
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Refresh()
        {
            if (condition == null || !Open) return;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var r in BodyCondition.Order)
            {
                int lvl = condition.Level(r);
                var c = Tint[lvl];
                if (lvl == BodyCondition.Critical) c = Color.Lerp(c, UiKit.Hex("ff5a40"), pulse);
                pieces[r].color = c;
                rows[r].swatch.color = Tint[lvl];
                rows[r].state.text = BodyCondition.Label(lvl);
                rows[r].state.color = lvl > 0 ? Tint[lvl] : UiKit.Dim;
            }
            effects.text = string.Join("\n", condition.Effects());
            int p = condition.TreatmentPrice();
            price.text = p > 0 ? $"Doc Pettibone would charge {Rackets.Dollars(p)}." : "";
        }
    }
}
