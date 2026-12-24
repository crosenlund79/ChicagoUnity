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
            /// <summary>U012: back to the street with the keys card up.</summary>
            void ControlsCard();
            /// <summary>U012: the Character Studio, over the title.</summary>
            void CharacterStudio();
            /// <summary>U014: the developer tools (F10), from the options. False where there is no game running to use them on.</summary>
            bool DeveloperTools();
        }

        readonly IHost host;
        readonly Canvas canvas;
        readonly RectTransform title, pause, page;
        readonly Button titleContinue, titleLoad;
        readonly Text said;
        RectTransform behind;
        /// <summary>U008.5: the action and slot a key is being chosen for, while the player is asked to press it.</summary>
        (Act act, int slot)? listening;
        RectTransform listenCard;

        /// <summary>U008.5: a key is being chosen: nothing else may take it (Esc cancels the choosing, not the menu).</summary>
        public bool Listening => listening != null;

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
            Entry(column, "Character Studio", host.CharacterStudio);   // U012
            Entry(column, "Options", OptionsPage);
            Entry(column, "Credits", CreditsPage);
            Entry(column, "Quit", host.Quit);
            UiKit.Label(title, "Unity U014 playtest build", 13, UiKit.Fade(UiKit.Gilt, .5f), UiKit.Serif, TextAnchor.MiddleRight).At(new Vector2(1, 0), new Vector2(-24, -16));

            pause = UiKit.Node(canvas.transform, "Pause").Fill();
            UiKit.Box(pause, new Color(.02f, .015f, .01f, .62f)).Fill().raycastTarget = true;
            var card = Card(pause, "Menu", 340);
            UiKit.Label(card, "CHICAGO, 1932", 30, UiKit.Gilt, UiKit.SerifBold);
            UiKit.Label(card, "Danny \"Dimes\" Mercer", 16, UiKit.GiltDim, UiKit.Serif);
            Rule(card);
            Entry(card, "Resume", host.Resume, 21);
            Entry(card, "Save Game", () => SlotPage(true), 21);
            Entry(card, "Load Game", () => SlotPage(false), 21);
            Entry(card, "Controls card", host.ControlsCard, 21);   // U012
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
            if (listening != null) return;
            if (page.gameObject.activeSelf) { ClosePage(); UiKit.Tap("back"); }
            else if (pause.gameObject.activeSelf) { UiKit.Tap("close"); host.Resume(); }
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
            UiKit.Tap(done ? "success" : "denied", -8f);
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
            var top = UiKit.Row(card, 26);
            UiKit.Button(top, "Controls", 21, ControlsPage);
            // A permanent part of the options (CLAUDE.md): not to be removed or hidden behind a start switch.
            UiKit.Button(top, "Cheats & developer tools   F10", 21, () => { if (!host.DeveloperTools()) { said.text = "Start or load a game first: the tools work on the night being played."; UiKit.Tap("denied"); } });
            Rule(card);
            Level(card, "Master volume", () => o.Master, v => o.Master = v);
            Level(card, "Music", () => o.Music, v => o.Music = v);
            Level(card, "Voices", () => o.Voices, v => o.Voices = v);
            Level(card, "Effects", () => o.Effects, v => o.Effects = v);
            Level(card, "Vehicles", () => o.Vehicles, v => o.Vehicles = v);
            Level(card, "The street", () => o.Street, v => o.Street = v);
            Level(card, "Weather", () => o.Weather, v => o.Weather = v);
            Level(card, "Menus and papers", () => o.Interface, v => o.Interface = v);
            var phones = UiKit.Row(card);
            UiKit.Width(UiKit.Label(phones, "3D for headphones", 18, UiKit.Cream, UiKit.Serif), 170);
            Text worn = null;
            var wear = UiKit.Button(phones, "", 18, () => { o.Headphones = !o.Headphones; worn.text = o.Headphones ? "On" : "Off"; host.OptionsChanged(); });
            worn = wear.GetComponentInChildren<Text>();
            worn.text = o.Headphones ? "On" : "Off";
            Rule(card);
            Level(card, "Brightness", () => (o.Brightness - .5f), v => o.Brightness = v + .5f);
            Level(card, "Noir", () => o.Noir, v => o.Noir = v);
            var row = UiKit.Row(card);
            UiKit.Width(UiKit.Label(row, "Full screen", 18, UiKit.Cream, UiKit.Serif), 170);
            Text state = null;
            var toggle = UiKit.Button(row, "", 18, () => { o.Fullscreen = !o.Fullscreen; state.text = o.Fullscreen ? "On" : "Off"; host.OptionsChanged(); });
            state = toggle.GetComponentInChildren<Text>();
            state.text = o.Fullscreen ? "On" : "Off";
            if (Visuals.Pixel)
            {
                // U008.5: how large the cars are drawn (only the picture: they drive and collide as before)
                var cars = UiKit.Row(card);
                UiKit.Width(UiKit.Label(cars, "Car size", 18, UiKit.Cream, UiKit.Serif), 170);
                Text size = null;
                void By(int d) { o.CarSize = Visuals.CarSize = Visuals.NextCarSize(d); size.text = o.CarSize + " %" + (o.CarSize == 150 ? "  (the game's)" : ""); host.OptionsChanged(); }
                UiKit.Button(cars, "–", 20, () => By(-1));
                size = UiKit.Label(cars, "", 18, UiKit.Gilt, UiKit.SerifBold, TextAnchor.MiddleCenter);
                UiKit.Width(size, 150);
                UiKit.Button(cars, "+", 20, () => By(1));
                size.text = Visuals.CarSize + " %" + (Visuals.CarSize == 150 ? "  (the game's)" : "");
            }
            Rule(card);
            Back(card);
        }

        // ------------------------------------------------------------------ U008.5: the keys

        static readonly Color Missing = UiKit.Hex("e0604a");

        void ControlsPage()
        {
            var card = NewPage("Controls", 920);
            UiKit.Label(card, "Click a key to change it, then press the new key or mouse button.   Esc cancels, Delete leaves it empty.   Esc always opens the menu.", 14, UiKit.GiltDim, UiKit.Serif);
            var columns = UiKit.Row(card, 26);
            int half = (Bindings.All.Length + 1) / 2;
            for (int c = 0; c < 2; c++)
            {
                var column = UiKit.Node(columns, "Column");
                UiKit.Stack(column, 0, 0);
                UnityEngine.Object.Destroy(column.GetComponent<ContentSizeFitter>());
                for (int i = c * half; i < Mathf.Min(Bindings.All.Length, (c + 1) * half); i++) BindingRow(column, Bindings.All[i]);
            }
            UiKit.Label(card, "Two actions can share a key only where they are never wanted together (run on foot, handbrake at the wheel).", 13, UiKit.GiltDim, UiKit.Serif);
            Rule(card);
            var row = UiKit.Row(card, 30);
            UiKit.Button(row, "Reset to defaults", 18, () => Ask("Put every key back as it was?", "Reset", () =>
            {
                Bindings.Reset();
                ControlsPage();
                said.text = "Every key is back as it was.";
            }));
            UiKit.Button(row, "Back", 18, OptionsPage);
        }

        void BindingRow(Transform parent, Bindings.Info info)
        {
            var row = UiKit.Row(parent, 2);
            bool none = Bindings.Get(info.Act, 0) == "" && Bindings.Get(info.Act, 1) == "";
            UiKit.Width(UiKit.Label(row, info.Name, 15, none ? Missing : UiKit.Cream, UiKit.Serif), 200);
            for (int s = 0; s < 2; s++)
            {
                int slot = s;
                string input = Bindings.Get(info.Act, slot);
                var b = UiKit.Button(row, Bindings.Name(input), 15, () => Listen(info.Act, slot), UiKit.Serif, input == "" ? UiKit.Fade(UiKit.Gilt, .45f) : null, TextAnchor.MiddleCenter);
                UiKit.Width(b, 118);
                if (info.Act == Act.Pause && slot == 0) UiKit.Enable(b, false);
            }
        }

        void Listen(Act act, int slot)
        {
            listening = (act, slot);
            said.text = "";
            listenCard = UiKit.Node(canvas.transform, "Listening").Fill();
            UiKit.Box(listenCard, new Color(.02f, .015f, .01f, .72f)).Fill().raycastTarget = true;   // nothing behind it is clicked
            var card = Card(listenCard, "Press", 520);
            UiKit.Label(card, Bindings.Of(act).Name.ToUpperInvariant(), 22, UiKit.Gilt, UiKit.SerifBold);
            UiKit.Label(card, "Press the key or mouse button for it.\nEsc: leave it as it was.   Delete: no key here.", 17, UiKit.Cream, UiKit.Serif);
        }

        // the smoke run's way in
        internal void ShowControls() => ControlsPage();
        internal void ListenFor(Act act, int slot) => Listen(act, slot);
        internal void StopListening() { if (listening == null) return; listening = null; UnityEngine.Object.Destroy(listenCard.gameObject); }

        /// <summary>U008.5: each frame while the menus are up. True while a key is being chosen (and the frame it is).</summary>
        public bool Tick()
        {
            if (listening is not { } l) return false;
            string input = Bindings.Listen();
            if (input == "") return true;
            listening = null;
            UnityEngine.Object.Destroy(listenCard.gameObject);
            string note = input switch
            {
                Bindings.Escape => "",
                "Delete" => Clear(l.act, l.slot),
                _ when input.StartsWith("Digit") || input.StartsWith("Numpad") && input.Length == 7 => "The number keys are Danny's pockets and the answers in a talk: choose another.",
                _ => Bindings.Set(l.act, l.slot, input)
            };
            ControlsPage();
            said.text = note;
            return true;
        }

        static string Clear(Act act, int slot)
        {
            if (act == Act.Pause && slot == 0) return "Esc always opens the menu.";
            Bindings.Clear(act, slot);
            return Bindings.Get(act, 0) == "" && Bindings.Get(act, 1) == "" ? $"\"{Bindings.Of(act).Name}\" has no key now." : "";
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
                         ("Sound effects", "made with ElevenLabs"), ("Space and echo", "Steam Audio, Copyright Valve Corporation"),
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
