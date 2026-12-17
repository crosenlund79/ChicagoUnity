using System;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>The front page, the menu under Esc, and their pages. Every entry does what it says.</summary>
    public class Menus
    {
        public interface IHost
        {
            void NewGame();
            void Load(SaveGame save);
            bool Save(int slot);
            void Resume();
            void ToTitle();
            void Quit();
            Options Options { get; }
            void OptionsChanged();
        }

        readonly IHost host;
        readonly Canvas canvas;
        readonly RectTransform title, pause, page;
        readonly Button titleContinue, titleLoad;
        readonly Text said;
        RectTransform behind;

        public bool Open => canvas.gameObject.activeSelf;

        public Menus(Transform parent, IHost host)
        {
            this.host = host;
            canvas = UiKit.Canvas(parent, "Menus", 100, true);
            title = UiKit.Node(canvas.transform, "Title").Fill();
            var shade = UiKit.Box(title, new Color(.02f, .015f, .01f, .45f)).Fill();
            shade.raycastTarget = true;
            var column = UiKit.Node(title, "Column").At(new Vector2(0, 1), new Vector2(90, 115));
            UiKit.Stack(column, 2, 0);
            UiKit.Label(column, "CHICAGO, 1932", 62, UiKit.Gilt, UiKit.SerifBold);
            UiKit.Label(column, "Danny \"Dimes\" Mercer has a living to make.", 20, UiKit.GiltDim, UiKit.Serif);
            UiKit.Width(UiKit.Node(column, "Gap"), 10, 28);
            titleContinue = Entry(column, "Continue", () => Load(SaveGame.Latest()));
            Entry(column, "New Game", host.NewGame);
            titleLoad = Entry(column, "Load Game", () => SlotPage(false));
            Entry(column, "Options", OptionsPage);
            Entry(column, "Credits", CreditsPage);
            Entry(column, "Quit", host.Quit);
            UiKit.Label(title, "Unity U002 playtest build", 13, UiKit.Fade(UiKit.Gilt, .5f), UiKit.Serif, TextAnchor.MiddleRight).At(new Vector2(1, 0), new Vector2(-24, -16));

            pause = UiKit.Node(canvas.transform, "Pause").Fill();
            UiKit.Box(pause, new Color(.02f, .015f, .01f, .62f)).Fill().raycastTarget = true;
            var card = Card(pause, "Menu", 340);
            UiKit.Label(card, "CHICAGO, 1932", 30, UiKit.Gilt, UiKit.SerifBold);
            UiKit.Label(card, "Danny \"Dimes\" Mercer", 16, UiKit.GiltDim, UiKit.Serif);
            Rule(card);
            Entry(card, "Resume", host.Resume, 21);
            Entry(card, "Save Game", () => SlotPage(true), 21);
            Entry(card, "Load Game", () => SlotPage(false), 21);
            Entry(card, "Options", OptionsPage, 21);
            Entry(card, "Main Menu", () => Ask("Leave the night for the main menu?\nAnything since your last save is lost.", "Main Menu", host.ToTitle), 21);
            Entry(card, "Quit", () => Ask("Quit to Windows?\nAnything since your last save is lost.", "Quit", host.Quit), 21);

            page = UiKit.Node(canvas.transform, "Page").Fill();
            UiKit.Box(page, new Color(.02f, .015f, .01f, .5f)).Fill().raycastTarget = true;
            said = UiKit.Label(canvas.transform, "", 17, UiKit.Cream, UiKit.Serif, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -40));
            Close();
        }

        // ------------------------------------------------------------------ pieces

        static Button Entry(Transform parent, string text, Action pressed, int size = 28)
        {
            var b = UiKit.Button(parent, text, size, pressed);
            UiKit.Width(b, 300);
            return b;
        }

        static RectTransform Card(Transform parent, string name, float width)
        {
            var edge = UiKit.Box(parent, UiKit.Fade(UiKit.Gilt, .55f)).At(Vector2.one * .5f, Vector2.zero);
            edge.name = name;
            UiKit.Stack(edge.rectTransform, 0, 1);
            var inside = UiKit.Box(edge.transform, new Color(.045f, .035f, .03f, .97f));
            UiKit.Stack(inside.rectTransform, 6, 24);
            UnityEngine.Object.Destroy(inside.GetComponent<ContentSizeFitter>());
            UiKit.Width(UiKit.Node(inside.transform, "Width"), width, 0);
            return inside.rectTransform;
        }

        static void Rule(Transform parent) => UiKit.Width(UiKit.Box(parent, UiKit.Fade(UiKit.Gilt, .4f)), 300, 1);

        RectTransform NewPage(string name, float width)
        {
            for (int i = page.childCount - 1; i > 0; i--) UnityEngine.Object.Destroy(page.GetChild(i).gameObject);
            said.text = "";
            page.gameObject.SetActive(true);
            var card = Card(page, name, width);
            UiKit.Label(card, name.ToUpperInvariant(), 28, UiKit.Gilt, UiKit.SerifBold);
            Rule(card);
            return card;
        }

        void Back(Transform card) => UiKit.Button(card, "Back", 18, ClosePage);

        // ------------------------------------------------------------------ open and shut

        public void ShowTitle()
        {
            canvas.gameObject.SetActive(true);
            title.gameObject.SetActive(true);
            pause.gameObject.SetActive(false);
            ClosePage();
            bool any = SaveGame.Latest() != null;
            UiKit.Enable(titleContinue, any);
            UiKit.Enable(titleLoad, any);
        }

        public void ShowPause()
        {
            canvas.gameObject.SetActive(true);
            title.gameObject.SetActive(false);
            pause.gameObject.SetActive(true);
            ClosePage();
        }

        public void Close()
        {
            ClosePage();
            canvas.gameObject.SetActive(false);
        }

        void ClosePage() { page.gameObject.SetActive(false); said.text = ""; }

        /// <summary>Esc while a menu is up: back one page, else out (the front page stays).</summary>
        public void Escape()
        {
            if (page.gameObject.activeSelf) ClosePage();
            else if (pause.gameObject.activeSelf) host.Resume();
        }

        // ------------------------------------------------------------------ pages

        void Load(SaveGame s)
        {
            if (s == null) said.text = "That save cannot be read.";
            else host.Load(s);
        }

        void SlotPage(bool saving)
        {
            var card = NewPage(saving ? "Save Game" : "Load Game", 520);
            for (int i = saving ? 1 : 0; i <= SaveGame.Slots; i++)
            {
                int slot = i;
                var s = SaveGame.Read(i);
                string name = i == 0 ? "Autosave" : "Slot " + i;
                var b = UiKit.Button(card, $"{name}   ·   {(s == null ? "empty" : s.Title)}", 20, () =>
                {
                    if (!saving) Load(s);
                    else if (s != null) Ask($"Write over slot {slot}?\n{s.Title}", "Save", () => Write(slot));
                    else Write(slot);
                });
                UiKit.Width(b, 520);
                if (!saving) UiKit.Enable(b, s != null);
                if (s != null) UiKit.Label(card, "        " + s.When, 13, UiKit.GiltDim, UiKit.Serif);
            }
            Rule(card);
            Back(card);
        }

        void Write(int slot)
        {
            bool done = host.Save(slot);
            SlotPage(true);
            said.text = done ? $"Saved in slot {slot}." : "The game could not be saved. Is the disk full?";
        }

        void Ask(string question, string yes, Action then)
        {
            var card = NewPage("Are you sure?", 460);
            UiKit.Label(card, question, 18, UiKit.Cream, UiKit.Serif);
            Rule(card);
            UiKit.Button(card, yes, 21, then);
            UiKit.Button(card, "No", 21, ClosePage);
        }

        void OptionsPage()
        {
            var o = host.Options;
            var card = NewPage("Options", 470);
            Level(card, "Master volume", () => o.Master, v => o.Master = v);
            Level(card, "Music", () => o.Music, v => o.Music = v);
            Level(card, "Effects", () => o.Effects, v => o.Effects = v);
            Level(card, "The street", () => o.Street, v => o.Street = v);
            Level(card, "Voices", () => o.Voices, v => o.Voices = v);
            Rule(card);
            Level(card, "Brightness", () => (o.Brightness - .5f), v => o.Brightness = v + .5f);
            Level(card, "Noir", () => o.Noir, v => o.Noir = v);
            var row = UiKit.Row(card);
            UiKit.Width(UiKit.Label(row, "Full screen", 18, UiKit.Cream, UiKit.Serif), 170);
            Text state = null;
            var toggle = UiKit.Button(row, "", 18, () => { o.Fullscreen = !o.Fullscreen; state.text = o.Fullscreen ? "On" : "Off"; host.OptionsChanged(); });
            state = toggle.GetComponentInChildren<Text>();
            state.text = o.Fullscreen ? "On" : "Off";
            Rule(card);
            Back(card);
        }

        void Level(Transform card, string name, Func<float> get, Action<float> set)
        {
            var row = UiKit.Row(card, 6);
            UiKit.Width(UiKit.Label(row, name, 18, UiKit.Cream, UiKit.Serif), 170);
            Text bar = null, number = null;
            void Show()
            {
                int n = Mathf.RoundToInt(get() * 10f);
                bar.text = new string('|', n) + new string('.', 10 - n);
                number.text = n * 10 + " %";
            }
            void By(float d) { set(Mathf.Round(Mathf.Clamp01(get() + d) * 10f) / 10f); Show(); host.OptionsChanged(); }
            UiKit.Button(row, "–", 20, () => By(-.1f));
            bar = UiKit.Label(row, "", 20, UiKit.Gilt, UiKit.SerifBold, TextAnchor.MiddleCenter);
            UiKit.Width(bar, 100);
            UiKit.Button(row, "+", 20, () => By(.1f));
            number = UiKit.Label(row, "", 18, UiKit.GiltDim, UiKit.Serif);
            Show();
        }

        void CreditsPage()
        {
            var card = NewPage("Credits", 560);
            foreach (var (what, who) in new[]
                     {
                         (Simulation.CityIdentity.GameTitle, "a game of the Prohibition years"), ("Engine", "Unity 6"), ("Type", "Caladea and Fredoka (SIL Open Font Licence)"),
                         ("\"Leave the Lights Low\"", "the Copper Owl's song, recorded for the game"), ("Voices", "the city's people, performed with ElevenLabs voices"),
                         ("Art and sound", "made for the game; your own in the custom folder take their place")
                     })
            {
                UiKit.Label(card, what, 18, UiKit.Gilt, UiKit.SerifBold);
                UiKit.Label(card, who, 17, UiKit.Cream, UiKit.Serif);
            }
            Rule(card);
            Back(card);
        }
    }
}
