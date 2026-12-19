using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Chicago.Simulation;

namespace Chicago
{
    /// <summary>
    /// U009: whose streets they are, laid over the atlas (T). Only what Danny has heard or seen: a quarter he knows nothing of
    /// is left grey, and one he only has talk of shows what the talk says. Everything else on the sheet stays as it was.
    /// </summary>
    public partial class CityMap
    {
        static readonly (string id, string name, Color color)[] Hues =
        {
            ("danny", "Yours", UiKit.Hex("b8860b")), ("rourke", "Rourke", UiKit.Hex("2f6b3c")), ("wrobel", "Wrobel, Market Street", UiKit.Hex("a5301f")),
            ("solberg", "Solberg", UiKit.Hex("2c5d8a")), ("hegarty", "Hegarty's dockers", UiKit.Hex("7a4a8c"))
        };
        Organizations turf;
        int turfNight;
        RectTransform legend;
        readonly List<Text> turfNames = new();
        public bool TurfOn { get; private set; }

        static Color HueOf(string id) { foreach (var h in Hues) if (h.id == id) return h.color; return UiKit.Hex("5b5b5b"); }

        void MakeTurf()
        {
            var back = UiKit.Box(frame, Paper);
            back.gameObject.AddComponent<Outline>().effectColor = InkBrown;
            legend = back.rectTransform.At(new Vector2(0, 1), new Vector2(16, 16), new Vector2(224, 236));
            UiKit.Label(legend, "WHOSE STREETS", 16, Red, UiKit.SerifBold).At(new Vector2(0, 1), new Vector2(12, 8), new Vector2(200, 22));
            float y = 34;
            foreach (var h in Hues) { Row(h.name, UiKit.Fade(h.color, .6f)); }
            Row("Nobody's", UiKit.Fade(UiKit.Hex("5b5b5b"), .25f)); Row("You don't know", UiKit.Fade(UiKit.Hex("5b5b5b"), .55f));
            UiKit.Label(legend, "Striped: somebody else is pushing.\nDots: businesses with a hand on them.", 12, Faded, UiKit.Serif).At(new Vector2(0, 1), new Vector2(12, y + 2), new Vector2(206, 34));
            legend.gameObject.SetActive(false);

            void Row(string words, Color c)
            {
                UiKit.Box(legend, InkBrown).At(new Vector2(0, 1), new Vector2(12, y + 3), new Vector2(20, 14));
                UiKit.Box(legend, Paper).At(new Vector2(0, 1), new Vector2(13, y + 4), new Vector2(18, 12));
                UiKit.Box(legend, c).At(new Vector2(0, 1), new Vector2(13, y + 4), new Vector2(18, 12));
                UiKit.Label(legend, words, 14, InkBrown, UiKit.Serif).At(new Vector2(0, 1), new Vector2(40, y), new Vector2(176, 20));
                y += 22;
            }
        }

        public void ToggleTurf() { TurfOn = !TurfOn && turf != null; legend.gameObject.SetActive(TurfOn); Refresh(); }

        void PaintTurf(MapInk s)
        {
            if (turf == null) return;
            foreach (var z in turf.Zones)
            {
                Vector2 a = Pin(new Vector2(z.X, z.Y)), b = Pin(new Vector2(z.X + z.W, z.Y + z.H));
                var c = z.Known == 0 ? UiKit.Hex("5b5b5b") : HueOf(z.Believed);
                s.Patch(a, b, UiKit.Fade(c, z.Known == 0 ? .38f : z.Believed == "" ? .12f : z.Known == 1 ? .22f : .34f));
                // the rival's stripes, where it is known
                if (z.Known == 2 && z.Rival != "" && z.Push >= .3f)
                {
                    var r = UiKit.Fade(HueOf(z.Rival), .6f);
                    float w = b.x - a.x, h = a.y - b.y, step = 18f;
                    for (float t = step; t < w + h; t += step)
                        s.Line(new Vector2(a.x + Mathf.Min(t, w), a.y - Mathf.Max(0, t - w)), new Vector2(a.x + Mathf.Max(0, t - h), a.y - Mathf.Min(t, h)), 3f, r);
                }
                var line = UiKit.Fade(c, .85f);
                s.Line(a, new Vector2(b.x, a.y), 2.5f, line); s.Line(new Vector2(b.x, a.y), b, 2.5f, line); s.Line(b, new Vector2(a.x, b.y), 2.5f, line); s.Line(new Vector2(a.x, b.y), a, 2.5f, line);
            }
            foreach (var f in turf.Fronts)
            {
                bool his = f.Boss == Organizations.Danny || f.Pays == Organizations.Danny;
                if (!his && (f.Boss == "" && f.Pays == "" || (turf.Area(f.Zone)?.Known ?? 0) < 2)) continue;
                var at = Pin(new Vector2(f.X, f.Y));
                s.Dot(at, his ? 9 : 7, InkBrown); s.Dot(at, his ? 7.5f : 5.5f, HueOf(f.Boss != "" ? f.Boss : f.Pays));
                if (f.Boss == Organizations.Danny) s.Dot(at, 3, Paper);
            }
        }

        void TurfNames()
        {
            int n = 0;
            if (TurfOn && turf != null)
                foreach (var z in turf.Zones)
                {
                    var at = Pin(z.Middle());
                    if (!Seen(at) || z.W / scale < 60) continue;
                    if (n == turfNames.Count) { var t = UiKit.Label(names, "", 14, InkBrown, UiKit.SerifBold, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Wrap; Halo(t); turfNames.Add(t); }
                    var label = turfNames[n++];
                    label.gameObject.SetActive(true);
                    label.rectTransform.sizeDelta = new Vector2(Mathf.Max(90, z.W / scale), 60);
                    label.rectTransform.anchoredPosition = at;
                    string who = z.Known == 0 ? "?" : z.Believed == "" ? "nobody's" : z.Believed == "danny" ? "yours" : turf.NameOf(z.Believed);
                    label.text = scale < 9f ? $"{Organizations.Capital(z.Name)}\n{who}{(z.Known == 2 && z.State(turfNight) is "contested" or "changing hands" ? ", " + z.State(turfNight) : z.Known == 1 ? ", they say" : "")}" : who;
                }
            for (int i = n; i < turfNames.Count; i++) turfNames[i].gameObject.SetActive(false);
        }
    }
}
