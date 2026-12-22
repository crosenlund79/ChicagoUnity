using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chicago.Characters.Room;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Chicago.Characters.Designer.Widgets;

namespace Chicago.Characters.Designer
{
    /// <summary>Left: who, what there is, what is worn. Right: the garment picked, its colour and cloth. Below: the preview and the files.</summary>
    public class DesignerUi : MonoBehaviour
    {
        public const float Left = 290, Right = 316, Under = 106;
        /// <summary>U012: room taken beside the left panel (the Character Studio's).</summary>
        public float Beside;
        public Transform Canvas => left.parent;

        static readonly (string title, Predicate<ClothingItem> has)[] Categories =
        {
            ("Ready-made", null),
            ("Outerwear", i => i.slot == Slot.Coat),
            ("Main", i => i.slot is Slot.Dress or Slot.Skirt or Slot.Trousers or Slot.Waistcoat || i.slot == Slot.Jacket),
            ("Upper", i => i.slot == Slot.Shirt || i.cut == Cut.Camisole),
            ("Foundation", i => i.slot is Slot.Foundation or Slot.Bust),
            ("Underlayers", i => i.slot is Slot.Underlayers or Slot.BaseLayer),
            ("Lower underl.", i => i.slot == Slot.Drawers),
            ("Legwear", i => i.slot is Slot.Legwear or Slot.Garters),
            ("Footwear", i => i.slot == Slot.Shoes),
            ("Hats", i => i.slot == Slot.Hat),
            ("Accessories", i => i.slot is Slot.Neckwear or Slot.Gloves or Slot.Eyewear or Slot.Accessories),
            ("Hair & face", i => i.slot is Slot.Head or Slot.Hair or Slot.FacialHair)
        };

        static readonly string[] Palette =
        {
            "17161a", "3d3e46", "6c7078", "a6a7b2", "e8e4d8", "f2efe6", "c9c0a6", "a8875c", "7a5a33", "4a3527", "2a1a10", "c89b28",
            "1f2a52", "3f4d66", "4a6a8a", "2c6062", "1f5a3c", "565c3c", "b5622a", "9e1f19", "6a2433", "d9a0a0", "e6cdbd", "5c3a62"
        };

        CharacterDesigner room;
        RectTransform left, right, below, available, equipped, dialog;
        readonly List<Press> presses = new(), availableRows = new(), equippedRows = new(), fabricButtons = new(), channelButtons = new();
        readonly List<(string item, Image swatch, Press eye, Text name)> wornRows = new();
        Text title, about, message, what, availableHead;
        RawImage field, hues;
        RectTransform fieldMark, hueMark;
        Texture2D fieldPicture, huePicture;
        readonly InputField[] rgba = new InputField[4];
        Slider opacity, smoothness, sheen, turn, height, zoom;
        Text opacityText, smoothnessText, sheenText;
        GameObject properties;
        Press visible, style, earlier, later;
        List<ClothingItem> styles = new();
        int category = 1;
        float hue, full, bright;   // what the picker shows: kept, since grey has no hue and black no colour at all
        bool quiet, dirty = true, lists = true;
        ModularCharacter listened;

        public string Item { get; private set; } = "";
        public string Channel { get; private set; } = "";
        public bool DialogOpen => dialog != null;

        // ------------------------------------------------------------------ putting it together

        public void Make(CharacterDesigner of)
        {
            room = of;
            UiKit.Events(transform);
            var canvas = UiKit.Canvas(transform, "Designer", 10, true).transform;
            left = Panel(canvas, "Left", Vector2.zero, Vector2.up, Vector2.zero, new Vector2(Left, 0));
            right = Panel(canvas, "Right", Vector2.right, Vector2.one, new Vector2(-Right, 0), Vector2.zero);
            below = Panel(canvas, "Below", Vector2.zero, Vector2.right, new Vector2(Left + 2, 0), new Vector2(-Right - 2, Under));
            MakeLeft();
            MakeRight();
            MakeBelow();
            room.Switched += Everything;
        }

        void MakeLeft()
        {
            UiKit.Label(left, "Character & Costume Designer", 16, UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(10, 5), new Vector2(Left - 20, 20));
            for (int i = 0; i < room.People.Count; i++)
            {
                int n = i;
                presses.Add(Push(left, 10 + i % 2 * 136, 28 + i / 2 * 20, 134, 18, room.People[i].Definition.Title, () => room.Select(n), () => room.Selected == n));
            }
            Head(left, 10, 90, "Clothing");
            for (int i = 0; i < Categories.Length; i++)
            {
                int n = i;
                presses.Add(Push(left, 10 + i % 3 * 91, 110 + i / 3 * 20, 89, 18, Categories[i].title, () => Open(n), () => category == n));
            }
            availableHead = Head(left, 10, 192, "");
            available = List(left, "Available", out _);
            ((RectTransform)available.parent.parent).At(Vector2.up, new Vector2(10, 212), new Vector2(Left - 20, 212));
            Head(left, 10, 430, "Worn, outermost first");
            presses.Add(Push(left, 158, 431, 60, 17, "Uncover", () => room.Uncover(Item), null, 10));
            presses.Add(Push(left, 220, 431, 60, 17, "Show all", () => room.Uncover(""), null, 10));
            equipped = List(left, "Worn", out _);
            ((RectTransform)equipped.parent.parent).At(Vector2.up, new Vector2(10, 450), new Vector2(Left - 20, 262));
        }

        void MakeRight()
        {
            title = UiKit.Label(right, "", 15, UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(10, 5), new Vector2(Right - 20, 20));
            about = UiKit.Label(right, "", 10, UiKit.Dim).At(Vector2.up, new Vector2(10, 24), new Vector2(Right - 20, 14));
            // which garment: the one before, the list of them all, the next one
            earlier = Push(right, 10, 42, 24, 20, "<", () => Style(-1), null, 13);
            style = Push(right, 36, 42, 244, 20, "", ShowStyles);
            later = Push(right, 282, 42, 24, 20, ">", () => Style(1), null, 13);
            (earlier.Back.name, style.Back.name, later.Back.name) = ("Style before", "Styles", "Style after");
            var p = UiKit.Node(right, "Properties").Fill();
            p.offsetMax = new Vector2(0, -23);
            properties = p.gameObject;
            for (int i = 0; i < 5; i++)
            {
                int n = i;
                var b = Push(p, 10 + i * 74.5f, 42, 72.5f, 18, "", () => Pick(Item, room.Who.Worn(Item).Item.channels[n].name));
                b.On = () => b.Text.text == Channel;
                channelButtons.Add(b);
            }

            // the colour: how full and how bright in the square, which colour beside it
            fieldPicture = new Texture2D(32, 32, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            huePicture = new Texture2D(1, 48, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < 48; i++) huePicture.SetPixel(0, i, Color.HSVToRGB(i / 47f, 1, 1));
            huePicture.Apply();
            RawImage Shows(string name, Texture2D t, float x, float w, Action<Vector2> at, out RectTransform mark, Vector2 size)
            {
                var i = UiKit.Node(p, name).gameObject.AddComponent<RawImage>().At(Vector2.up, new Vector2(x, 66), new Vector2(w, 118));
                i.texture = t;
                i.gameObject.AddComponent<Picked>().At = at;
                var m = UiKit.Box(i.transform, Color.white);
                m.gameObject.AddComponent<Outline>().effectColor = Color.black;
                mark = m.rectTransform;
                mark.sizeDelta = size;
                return i;
            }
            field = Shows("Colour field", fieldPicture, 10, 178, v => { (full, bright) = (v.x, v.y); Mixed(); }, out fieldMark, new Vector2(5, 5));
            hues = Shows("Hue", huePicture, 192, 16, v => { hue = v.y; Mixed(); }, out hueMark, new Vector2(18, 2));
            for (int i = 0; i < Palette.Length; i++)
            {
                var c = UiKit.Hex(Palette[i]);
                var b = Push(p, 214 + i % 4 * 23.5f, 66 + i / 4 * 19.8f, 21.5f, 18, "", () => room.SetColour(Item, Channel, c));
                b.Back.name = "Colour " + Palette[i];
                b.Back.color = c;
            }
            string[] letters = { "R", "G", "B", "A" };
            for (int i = 0; i < 4; i++)
            {
                UiKit.Label(p, letters[i], 11, UiKit.Dim).At(Vector2.up, new Vector2(10 + i * 74.5f, 190), new Vector2(12, 18));
                rgba[i] = Input(p, letters[i], "0-255");
                rgba[i].At(Vector2.up, new Vector2(23 + i * 74.5f, 190), new Vector2(56, 18));
                rgba[i].contentType = InputField.ContentType.IntegerNumber;
                rgba[i].characterLimit = 3;
                rgba[i].onValueChanged.AddListener(_ => Typed());
                rgba[i].onEndEdit.AddListener(_ => dirty = true);
            }
            (Slider, Text) Share(float y, string name, Action<float> set)
            {
                UiKit.Label(p, name, 11, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(66, 16));
                var s = Slide(p, name, 0, 100, v => { if (!quiet) set(v / 100); }, true).At(Vector2.up, new Vector2(78, y), new Vector2(180, 16));
                return (s, UiKit.Label(p, "", 11, UiKit.Cream, null, TextAnchor.MiddleRight).At(Vector2.up, new Vector2(262, y), new Vector2(42, 16)));
            }
            (opacity, opacityText) = Share(214, "Opacity", v => room.SetOpacity(Item, Channel, v));
            (smoothness, smoothnessText) = Share(232, "Smoothness", v => room.SetSmoothness(Item, Channel, v));
            (sheen, sheenText) = Share(250, "Sheen", v => room.SetSheen(Item, Channel, v));

            Head(p, 10, 270, "Material");
            MakeFabrics();
            Head(p, 10, 372, "Texture");
            for (int i = 0; i < Grain.Names.Length; i++)
            {
                string t = Grain.Names[i];
                presses.Add(Push(p, 10 + i % 4 * 74.5f, 391 + i / 4 * 19, 72.5f, 17, t switch { "" => "smooth", "grain" => "leather", "fine" => "fine weave", _ => t }, () => room.SetTexture(Item, Channel, t), () => Look?.Texture == t, 10));
            }
            Head(p, 10, 450, "Pattern");
            for (int i = 0; i < Weave.Names.Length; i++)
            {
                string t = Weave.Names[i];
                presses.Add(Push(p, 10 + i % 4 * 74.5f, 469 + i / 4 * 19, 72.5f, 17, t == "" ? "plain" : t, () => room.SetPattern(Item, Channel, t), () => Look?.Pattern == t, 10));
            }
            visible = Push(p, 10, 534, 97, 20, "", () => room.Who.SetVisible(Item, room.Who.Worn(Item).Hidden), () => room.Who.Worn(Item) is { Hidden: false });
            presses.Add(visible);
            Push(p, 109, 534, 97, 20, "Reset garment", () => room.ResetGarment(Item));
            Push(p, 208, 534, 97, 20, "Take off", () => room.Who.Unequip(Item));
            what = UiKit.Label(p, "", 11, UiKit.Dim, null, TextAnchor.UpperLeft).At(Vector2.up, new Vector2(10, 562), new Vector2(Right - 20, 128));
            what.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        IReadOnlyList<Fabric> shown;

        /// <summary>A button for every preset there is (a file may have added some).</summary>
        void MakeFabrics()
        {
            foreach (var b in fabricButtons) Destroy(b.Back.gameObject);
            fabricButtons.Clear();
            shown = Fabrics.All;
            int columns = shown.Count > 12 ? 5 : 3;
            float wide = 298f / columns;
            for (int i = 0; i < shown.Count && i < 20; i++)
            {
                var f = shown[i];
                fabricButtons.Add(Push(properties.transform, 10 + i % columns * wide, 290 + i / columns * 20, wide - 2, 18, f.Title, () => room.SetFabric(Item, Channel, f.Id), () => Look?.Fabric == f.Id));
            }
        }

        void MakeBelow()
        {
            void Row(float y, float n, params (string text, Action pressed, Func<bool> on)[] all)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    var p = Push(below, all[i].text, all[i].pressed, all[i].on);
                    p.Back.Cell(i, n, y, 20);
                    presses.Add(p);
                }
            }
            Row(4, 7, ("Full body", () => room.See(BodyView.Full), null), ("Upper body", () => room.See(BodyView.Upper), null), ("Lower body", () => room.See(BodyView.Lower), null), ("Reset camera", room.ResetCamera, null),
                ("Idle", () => room.Play(Movement.Idle), () => room.Movement == Movement.Idle), ("Walk", () => room.Play(Movement.Walking), () => room.Movement == Movement.Walking),
                ("Sit", () => room.Play(Movement.Sitting), () => room.Movement == Movement.Sitting));
            Row(44, 6, ("Neutral", () => room.SetLight(RoomLight.Neutral), () => room.Light == RoomLight.Neutral),
                ("Warm interior", () => room.SetLight(RoomLight.WarmRoom), () => room.Light == RoomLight.WarmRoom), ("Night", () => room.SetLight(RoomLight.NightStreet), () => room.Light == RoomLight.NightStreet),
                ("Random outfit", room.Randomize, null), ("Reset", room.ResetCharacter, null), ("Reload files", room.Reload, null));
            Slider Along(int i, string name, float from, float to, Action<float> moved)
            {
                UiKit.Label(below, name, 11, UiKit.Dim, null, TextAnchor.MiddleRight).Cell(i, 3, 26, 16, .24f);
                return Slide(below, name, from, to, v => { if (!quiet) moved(v); }).Cell(i + .26f, 3, 26, 16, .72f);
            }
            turn = Along(0, "Turn", -180, 180, v => { room.Turn = v; room.Face(); });
            height = Along(1, "Elevation", -8, 90, v => room.Height = v);
            zoom = Along(2, "Distance", .8f, 9, v => room.Zoom = v);
            Row(65, 6, ("Save character", AskCharacter, null), ("Load character", () => AskFile("Load a character", room.Files.Characters, p => room.LoadCharacter(p)), null),
                ("Save outfit", AskOutfit, null), ("Load outfit", () => AskFile("Load an outfit", room.Files.Outfits, p => room.LoadOutfit(p)), null),
                ("Export", AskExport, null), ("Import", AskImport, null));
            message = UiKit.Label(below, "", 11, UiKit.Dim);
            message.Cell(0, 1, 87, 17);
            message.resizeTextForBestFit = true;
            (message.resizeTextMinSize, message.resizeTextMaxSize) = (7, 11);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            message.verticalOverflow = VerticalWrapMode.Truncate;
            message.rectTransform.offsetMin += new Vector2(6, 0);
        }

        // ------------------------------------------------------------------ dialogs

        public RectTransform Ask(string head, float w, float h)
        {
            Close();
            var shade = UiKit.Box(left.parent, new Color(0, 0, 0, .55f)).Fill();
            shade.name = "Dialog";
            shade.raycastTarget = true;
            dialog = shade.rectTransform;
            var p = Panel(shade.transform, "Window", Vector2.one * .5f, Vector2.one * .5f, new Vector2(-w / 2, -h / 2), new Vector2(w / 2, h / 2));
            p.gameObject.AddComponent<Outline>().effectColor = UiKit.GiltDim;
            UiKit.Label(p, head, 16, UiKit.Cream, UiKit.SerifBold).At(Vector2.up, new Vector2(16, 10), new Vector2(w - 32, 22));
            Push(p, w - 96, h - 34, 80, 22, "Cancel", Close);
            return p;
        }

        public void Close()
        {
            if (dialog == null) return;
            dialog.gameObject.SetActive(false);
            Destroy(dialog.gameObject);
            dialog = null;
        }

        InputField Line(RectTransform p, float y, string name, string value, string hint, float w = 300)
        {
            UiKit.Label(p, name, 12, UiKit.Dim).At(Vector2.up, new Vector2(16, y), new Vector2(110, 22));
            var f = Input(p, name, hint, 13);
            f.At(Vector2.up, new Vector2(130, y), new Vector2(w, 22));
            f.text = value;
            return f;
        }

        void AskCharacter()
        {
            var n = room.Notes;
            var p = Ask("Save this character", 450, 262);
            var name = Line(p, 42, "Name", n.Name, "needed");
            var text = Line(p, 70, "Description", n.Description, "optional");
            UiKit.Label(p, "Notes for later; nothing in the game reads them yet", 11, UiKit.Dim).At(Vector2.up, new Vector2(16, 100), new Vector2(420, 18));
            var jobs = Line(p, 122, "Occupations", string.Join(", ", n.Occupations), "identifiers, with commas between");
            var weight = Line(p, 150, "Spawn weight", n.SpawnWeight.ToString("0.###", CultureInfo.InvariantCulture), "1", 80);
            weight.contentType = InputField.ContentType.DecimalNumber;
            bool may = n.MaySpawn;
            Press spawn = null;
            spawn = Push(p, 220, 150, 210, 22, "", () => { may = !may; spawn.Text.text = May(); spawn.Show(); }, () => may);
            string May() => may ? "May appear in the city: yes" : "May appear in the city: no";
            spawn.Text.text = May();
            spawn.Show();
            Push(p, 270, 228, 80, 22, "Save", () =>
            {
                if (room.SaveCharacter(name.text, text.text, jobs.text, may, float.TryParse(weight.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float w) ? w : 1)) Close();
            }).Back.color = Chosen;
            name.Select();
        }

        void AskOutfit()
        {
            var p = Ask("Save what is worn as an outfit", 450, 150);
            var name = Line(p, 42, "Name", "", "needed");
            var text = Line(p, 70, "Description", "", "optional");
            Push(p, 270, 116, 80, 22, "Save", () => { if (room.SaveOutfit(name.text, text.text)) Close(); }).Back.color = Chosen;
            name.Select();
        }

        void AskFile(string head, string folder, Action<string> then, float above = 0, RectTransform p = null)
        {
            p ??= Ask(head, 450, 420);
            var files = DesignFiles.List(folder);
            var rows = List(p, "Files", out _);
            ((RectTransform)rows.parent.parent).At(Vector2.up, new Vector2(16, 40 + above), new Vector2(418, 332 - above));
            rows.sizeDelta = new Vector2(0, Mathf.Max(1, files.Count) * 22);
            if (files.Count == 0) UiKit.Label(rows, "There is nothing here yet.", 12, UiKit.Dim).At(Vector2.up, new Vector2(8, 4), new Vector2(380, 18));
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i].path;
                Push(rows, 2, i * 22 + 1, 404, 20, files[i].name, () => { Close(); then(path); }, null, 12, TextAnchor.MiddleLeft);
            }
            Push(p, 16, 386, 120, 22, "Show the folder", () => Application.OpenURL("file:///" + folder.Replace('\\', '/').Replace(" ", "%20")));
        }

        void AskExport()
        {
            var p = Ask("Export", 450, 176);
            UiKit.Label(p, "Goes into the Export folder, and onto the clipboard.", 12, UiKit.Dim).At(Vector2.up, new Vector2(16, 36), new Vector2(418, 18));
            void Choice(int i, string text, Func<bool> how) => Push(p, 16, 60 + i * 26, 418, 22, text, () => { how(); Close(); });
            Choice(0, "This character, with what is worn", room.ExportCharacter);
            Choice(1, "Only what is worn, as an outfit", room.ExportOutfit);
            Choice(2, "Everything that was saved, in one file", room.ExportEverything);
        }

        void AskImport()
        {
            var p = Ask("Import", 450, 420);
            UiKit.Label(p, "Files in the Import folder; characters, outfits or everything in one.", 12, UiKit.Dim).At(Vector2.up, new Vector2(16, 36), new Vector2(418, 18));
            Push(p, 16, 58, 418, 22, "From the clipboard", () => { Close(); room.ImportClipboard(); });
            AskFile("", room.Files.Import, f => room.ImportFile(f), 48, p);
        }

        // ------------------------------------------------------------------ what is picked

        ClothLook? Look => room.Who.Worn(Item) is { } w && Channel != "" ? room.Who.LookOf(w, Channel) : null;

        public void Open(int which)
        {
            category = which;
            lists = dirty = true;
        }

        public void Pick(string item, string channel = null)
        {
            var w = room.Who.Worn(item);
            var all = w?.Item.channels.Select(c => c.name).ToList() ?? new List<string>();
            Item = w != null ? item : "";
            Channel = channel != null && all.Contains(channel) ? channel : all.Count > 0 ? all[0] : "";
            dirty = true;
        }

        /// <summary>The next garment of the same kind, or the one before, in place of the one picked.</summary>
        void Style(int by)
        {
            int at = styles.FindIndex(i => i.id == Item);
            if (at < 0 || styles.Count < 2) return;
            var to = styles[(at + by + styles.Count) % styles.Count];
            if (room.Restyle(Item, to)) Pick(to.id);
        }

        /// <summary>Opens the list at the left where the garment picked is.</summary>
        void ShowStyles()
        {
            var item = room.Who.Worn(Item)?.Item;
            int at = item == null ? -1 : Array.FindIndex(Categories, c => c.has != null && c.has(item));
            if (at >= 0) Open(at);
        }

        void Mixed()
        {
            if (Channel != "") room.SetColour(Item, Channel, Color.HSVToRGB(hue, full, bright));
        }

        void Typed()
        {
            if (quiet || Channel == "") return;
            var v = new int[4];
            for (int i = 0; i < 4; i++)
                if (!int.TryParse(rgba[i].text, out v[i]) || v[i] is < 0 or > 255) return;   // not finished yet
            Color32 now = Look.Value.Colour;
            room.Who.Batch(() =>
            {
                if ((now.r, now.g, now.b) != (v[0], v[1], v[2])) room.SetColour(Item, Channel, new Color32((byte)v[0], (byte)v[1], (byte)v[2], 255));
                if (now.a != v[3]) room.SetOpacity(Item, Channel, v[3] / 255f);
            });
        }

        // ------------------------------------------------------------------ keeping it up to date

        void Changed() => dirty = true;
        void Everything() => lists = dirty = true;

        void Available()
        {
            Empty(available);
            availableRows.Clear();
            var (name, has) = Categories[category];
            availableHead.text = has == null ? "Ready-made outfits" : "Available: " + name.Replace("underl.", "underlayers");
            var body = room.Who.Definition.body;
            int n = 0;
            if (has == null)
                foreach (var o in room.catalog.OutfitsFor(body))
                    availableRows.Add(Push(available, 2, n++ * 20 + 1, Left - 36, 18, o.Title, () => room.Who.Apply(o), () => room.Who.Outfit == o, 11, TextAnchor.MiddleLeft));
            else
                foreach (var i in room.catalog.items.Where(i => i.Fits(body) && has(i)).OrderBy(i => Slots.Layer(i.slot)).ThenBy(i => i.slot).ThenBy(i => i.Title))
                    availableRows.Add(Push(available, 2, n++ * 20 + 1, Left - 36, 18, i.Title, () =>
                    {
                        if (!room.Who.Wears(i.id)) room.PutOn(i);
                        Pick(i.id);
                    }, () => room.Who.Wears(i.id), 11, TextAnchor.MiddleLeft));
            available.sizeDelta = new Vector2(0, Mathf.Max(1, n) * 20);
            available.anchoredPosition = Vector2.zero;
        }

        void Worn()
        {
            var who = room.Who;
            var all = who.WornItems.Where(w => w.Slot != Slot.Base || w.Item.channels.Count > 0).OrderByDescending(w => w.Layer).ThenBy(w => w.Item.Title).ToList();
            // the same garments in the same order: only what they look like has changed
            if (!all.Select(w => w.Item.id).SequenceEqual(wornRows.Select(r => r.item)))
            {
                Empty(equipped);
                equippedRows.Clear();
                wornRows.Clear();
                for (int i = 0; i < all.Count; i++)
                {
                    string id = all[i].Item.id;
                    float y = i * 20 + 1;
                    bool clothing = CharacterDesigner.IsClothing(all[i].Slot);
                    var swatch = UiKit.Box(equipped, Color.white).At(Vector2.up, new Vector2(2, y), new Vector2(14, 18));
                    var row = Push(equipped, 18, y, clothing ? 168 : 236, 18, all[i].Item.Title, () => Pick(id), () => Item == id, 11, TextAnchor.MiddleLeft);
                    equippedRows.Add(row);
                    Press eye = null;
                    if (clothing)
                    {
                        eye = Push(equipped, 188, y, 42, 18, "", () => who.SetVisible(id, who.Worn(id).Hidden), () => who.Worn(id) is { Hidden: false }, 10);
                        eye.Back.name = "Show " + id;
                        equippedRows.Add(eye);
                        equippedRows.Add(Push(equipped, 232, y, 22, 18, "x", () => who.Unequip(id)));
                    }
                    wornRows.Add((id, swatch, eye, row.Text));
                }
                equipped.sizeDelta = new Vector2(0, all.Count * 20);
            }
            for (int i = 0; i < all.Count; i++)
            {
                var (_, swatch, eye, name) = wornRows[i];
                string channel = all[i].Item.channels.Count > 0 ? all[i].Item.channels[0].name : "";
                var c = channel != "" ? who.LookOf(all[i], channel).Colour : Color.clear;
                swatch.color = UiKit.Fade(c, Mathf.Max(.12f, c.a));
                name.color = all[i].Hidden ? UiKit.Dim : UiKit.Cream;
                if (eye != null) eye.Text.text = all[i].Hidden ? "hidden" : "shown";
            }
        }

        void Refresh()
        {
            dirty = false;
            var who = room.Who;
            if (listened != who)
            {
                if (listened != null) listened.Changed -= Changed;
                listened = who;
                who.Changed += Changed;
                lists = true;
                Item = "";
            }
            if (shown != Fabrics.All) MakeFabrics();
            if (who.Worn(Item) == null) Pick(who.WornItems.Where(w => CharacterDesigner.IsClothing(w.Slot) && w.Slot != Slot.Accessories).OrderByDescending(w => w.Layer).Where(w => w.Layer < 60).Concat(who.WornItems).First().Item.id);
            dirty = false;
            if (lists) Available();
            lists = false;
            Worn();
            var garment = who.Worn(Item);
            title.text = garment.Item.Title;
            bool clothing = CharacterDesigner.IsClothing(garment.Slot);
            about.text = $"{Slots.Title(garment.Slot)}   id: {garment.Item.id}";
            styles = room.Styles(garment.Item);
            earlier.Button.interactable = later.Button.interactable = styles.Count > 1;
            style.Text.text = styles.Count > 1 ? $"Style {styles.IndexOf(garment.Item) + 1} of {styles.Count}: show them all" : "There is one style of this";
            properties.SetActive(Channel != "");
            if (Channel == "") return;
            var names = garment.Item.channels.Select(c => c.name).ToList();
            float tab = names.Count > 4 ? 59.6f : 74.5f;
            for (int i = 0; i < channelButtons.Count; i++)
            {
                channelButtons[i].Back.gameObject.SetActive(i < names.Count);
                channelButtons[i].Back.At(Vector2.up, new Vector2(10 + i * tab, 42), new Vector2(tab - 2, 18));
                if (i < names.Count) channelButtons[i].Back.name = channelButtons[i].Text.text = names[i];
            }
            var l = Look.Value;
            quiet = true;
            Color32 c32 = l.Colour;
            // the picker's own idea of it, unless the colour came from elsewhere
            if ((Color32)Color.HSVToRGB(hue, full, bright) is var mine && (Mathf.Abs(mine.r - c32.r) > 1 || Mathf.Abs(mine.g - c32.g) > 1 || Mathf.Abs(mine.b - c32.b) > 1))
            {
                Color.RGBToHSV(l.Colour, out float h, out full, out bright);
                if (full > .01f && bright > .01f) hue = h;
            }
            Field();
            fieldMark.anchorMin = fieldMark.anchorMax = new Vector2(full, bright);
            hueMark.anchorMin = hueMark.anchorMax = new Vector2(.5f, hue);
            var typed = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            byte[] now = { c32.r, c32.g, c32.b, c32.a };
            for (int i = 0; i < 4; i++)
                if (rgba[i].gameObject != typed || !rgba[i].isFocused) rgba[i].text = now[i].ToString();
            void Set(Slider s, Text t, float v)
            {
                s.value = v * 100;
                t.text = $"{DesignFiles.Percent(v)} %";
            }
            Set(opacity, opacityText, l.Colour.a);
            Set(smoothness, smoothnessText, l.Smoothness);
            Set(sheen, sheenText, l.Sheen);
            opacity.interactable = rgba[3].interactable = clothing;   // the person is always solid
            visible.Button.interactable = clothing;
            visible.Back.name = visible.Text.text = garment.Hidden ? "Hidden" : "Shown";
            quiet = false;
            float lets = clothing && l.Colour.a > .004f ? 1 - l.Cover / l.Colour.a : 0;
            what.text = !clothing ? "Part of the person: any colour and material, always solid, and kept when the clothes change." + (Channel == "form" ? " This is the dressmaker's form under the base layer." : "")
                : garment.Hidden ? "Hidden: what is under it shows."
                : garment.Parts.Any(p => p.Visible) ? lets > .01f ? $"This material lets {DesignFiles.Percent(lets)} % through by itself; the opacity comes on top of that." : ""
                : "It is covered by what lies over it. \"Uncover\" hides the layers above; \"Show all\" brings them back.";
        }

        float drawn = -1;

        void Field()
        {
            if (Mathf.Abs(drawn - hue) < .0005f) return;
            drawn = hue;
            var px = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++) px[y * 32 + x] = Color.HSVToRGB(hue, x / 31f, y / 31f);
            fieldPicture.SetPixels32(px);
            fieldPicture.Apply();
        }

        void Update() => Bring();

        public void Bring(bool atOnce = false)
        {
            if (dirty || atOnce) Refresh();
            foreach (var list in new[] { presses, availableRows, equippedRows, fabricButtons, channelButtons }) Show(list);
            quiet = true;
            turn.value = room.Turn;
            height.value = room.Height;
            zoom.value = room.Zoom;
            quiet = false;
            if (message.text != room.Said) message.text = room.Said;
            message.color = room.Trouble ? UiKit.Tired : UiKit.Dim;
            var all = ((RectTransform)left.parent).rect;
            room.View = new Vector2((Left + Beside) / all.width, 1 - Right / all.width);
            room.Below = Under / all.height;
        }

        void OnDestroy()
        {
            Destroy(fieldPicture);
            Destroy(huePicture);
        }
    }
}
