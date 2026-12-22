using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U012: what Danny carries (I key): money, his guns and cartridges, every stolen or taken thing with what it is worth and
    /// whether the police are looking for it, each of which can be thrown away, and what he is carrying for a story. The
    /// pockets hold twelve things. The game waits while it is open.
    /// </summary>
    public class InventoryScreen
    {
        public sealed class Row
        {
            public string Name, Detail;
            public bool Hot;
            public Action Drop;
        }

        public sealed class Contents
        {
            public string Money = "", Pockets = "";
            public List<string> Weapons = new(), Story = new();
            public List<Row> Goods = new();
        }

        readonly RectTransform root, list;
        readonly Text money, room;
        Func<Contents> source;

        public bool Open => root.gameObject.activeSelf;

        public InventoryScreen(Transform parent)
        {
            var canvas = UiKit.Canvas(parent, "Inventory", 41, true);
            root = UiKit.Node(canvas.transform, "Inventory").Fill();
            var shade = UiKit.Box(root, UiKit.Fade(UiKit.Hex("1b1611"), .95f)).Fill();
            shade.raycastTarget = true;
            UiKit.Label(root, "IN DANNY'S POCKETS", 26, UiKit.Copper, UiKit.SerifBold, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1f), new Vector2(0, 60), new Vector2(700, 34));
            money = UiKit.Label(root, "", 18, UiKit.Gilt, UiKit.Serif, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1f), new Vector2(0, 96), new Vector2(900, 26));
            room = UiKit.Label(root, "", 14, UiKit.Dim, UiKit.Plain, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1f), new Vector2(0, 122), new Vector2(900, 22));
            list = UiKit.Node(root, "List");
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f, 1f);
            list.anchoredPosition = new Vector2(0, -146);
            list.sizeDelta = new Vector2(860, 600);
            UiKit.Label(root, "I or Esc   close        click Throw away to get rid of a thing", 14, UiKit.Dim, UiKit.Plain, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -30), new Vector2(700, 24));
            root.gameObject.SetActive(false);
        }

        public void Show(Func<Contents> what)
        {
            source = what;
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Refresh()
        {
            if (!Open || source == null) return;
            var c = source();
            money.text = c.Money;
            room.text = c.Pockets;
            for (int i = list.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(list.GetChild(i).gameObject);
            float y = 0;
            void Head(string text)
            {
                UiKit.Label(list, text, 17, UiKit.Copper, UiKit.SerifBold).At(Vector2.up, new Vector2(10, y), new Vector2(840, 24));
                y += 28;
            }
            void Line(string text, Color colour)
            {
                UiKit.Label(list, text, 16, colour, UiKit.Serif).At(Vector2.up, new Vector2(24, y), new Vector2(800, 22));
                y += 24;
            }
            Head("Guns");
            foreach (var w in c.Weapons) Line(w, UiKit.Cream);
            y += 8;
            Head($"Things ({c.Goods.Count} of {Simulation.Goods.Most})");
            if (c.Goods.Count == 0) Line("Nothing. Burglaries, the dead and the docks fill these pockets.", UiKit.Dim);
            foreach (var g in c.Goods)
            {
                var name = UiKit.Label(list, g.Name, 16, g.Hot ? UiKit.Hex("e0663a") : UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(24, y), new Vector2(300, 22));
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.Label(list, g.Detail + (g.Hot ? "  -  on the police list" : ""), 14, UiKit.Dim, UiKit.Plain).At(Vector2.up, new Vector2(330, y), new Vector2(390, 22));
                var drop = g.Drop;
                var b = UiKit.Button(list, "Throw away", 13, () => { drop(); Refresh(); }, UiKit.Plain, UiKit.Gilt, TextAnchor.MiddleCenter);
                ((RectTransform)b.transform).At(Vector2.up, new Vector2(730, y - 2), new Vector2(110, 24));
                y += 26;
            }
            y += 8;
            Head("Carried for others");
            if (c.Story.Count == 0) Line("Nothing.", UiKit.Dim);
            foreach (var s in c.Story) Line(s, UiKit.Cream);
        }
    }
}
