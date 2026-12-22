using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>U008.5: the player's actions, each of which can be put on keys or mouse buttons of the player's choice.</summary>
    public enum Act { Up, Down, Left, Right, Sprint, Handbrake, Fire, Interact, EnterExit, Next, Reload, Switch, Map, Journal, Status, Help, Pause, ZoomIn, ZoomOut, LookAhead, Pick, MapIn, MapOut, Inventory }

    /// <summary>
    /// U008.5: what each action is on: two keys or buttons each, the player's own, kept with the options (not in the saves,
    /// which they never touch). Esc always opens the menu, whatever else Pause is put on.
    /// </summary>
    public static class Bindings
    {
        /// <summary>When an action is wanted: two actions may share a key if they are never wanted at the same time.</summary>
        public enum Where { Everywhere, OnFoot, Driving }

        public class Info
        {
            public Act Act;
            public string Name;
            public Where Where;
            public string[] Defaults;
        }

        public const string Escape = "Escape";

        public static readonly Info[] All =
        {
            new() { Act = Act.Up, Name = "Walk up / accelerate", Defaults = new[] { "W", "UpArrow" } },
            new() { Act = Act.Down, Name = "Walk down / brake, reverse", Defaults = new[] { "S", "DownArrow" } },
            new() { Act = Act.Left, Name = "Walk left / steer left", Defaults = new[] { "A", "LeftArrow" } },
            new() { Act = Act.Right, Name = "Walk right / steer right", Defaults = new[] { "D", "RightArrow" } },
            new() { Act = Act.Sprint, Name = "Run", Where = Where.OnFoot, Defaults = new[] { "LeftShift", "RightShift" } },
            new() { Act = Act.Handbrake, Name = "Handbrake", Where = Where.Driving, Defaults = new[] { "Space", "" } },
            new() { Act = Act.Fire, Name = "Shoot / use what's ringed", Defaults = new[] { "Mouse Left", "" } },
            new() { Act = Act.Interact, Name = "Talk, use, go in or out", Defaults = new[] { "E", "" } },
            new() { Act = Act.EnterExit, Name = "Get in or out of a car", Defaults = new[] { "E", "" } },
            new() { Act = Act.Next, Name = "The next thing in reach", Where = Where.OnFoot, Defaults = new[] { "Q", "" } },
            new() { Act = Act.Reload, Name = "Reload", Defaults = new[] { "R", "" } },
            new() { Act = Act.Switch, Name = "The other gun", Defaults = new[] { "Tab", "" } },
            new() { Act = Act.Map, Name = "City map", Defaults = new[] { "M", "" } },
            new() { Act = Act.Journal, Name = "Journal", Defaults = new[] { "J", "" } },
            new() { Act = Act.Status, Name = "Danny's condition", Defaults = new[] { "C", "" } },
            new() { Act = Act.Help, Name = "The keys card", Defaults = new[] { "F1", "" } },
            new() { Act = Act.Pause, Name = "Menu (Esc always)", Defaults = new[] { Escape, "" } },
            new() { Act = Act.ZoomIn, Name = "Zoom in", Defaults = new[] { "Wheel Up", "Equals" } },
            new() { Act = Act.ZoomOut, Name = "Zoom out", Defaults = new[] { "Wheel Down", "Minus" } },
            new() { Act = Act.LookAhead, Name = "Look ahead (hold)", Defaults = new[] { "Mouse Middle", "" } },
            // U010.5
            new() { Act = Act.Pick, Name = "Choose with the wheel (hold)", Where = Where.OnFoot, Defaults = new[] { "LeftCtrl", "" } },
            new() { Act = Act.MapIn, Name = "Little map: closer", Defaults = new[] { "PageUp", "RightBracket" } },
            new() { Act = Act.MapOut, Name = "Little map: wider", Defaults = new[] { "PageDown", "LeftBracket" } },
            // U012
            new() { Act = Act.Inventory, Name = "What Danny carries", Defaults = new[] { "I", "" } },
        };

        /// <summary>Actions that are one press anyway: E talks to somebody or gets Danny into the car beside him.</summary>
        static readonly (Act, Act)[] Together = { (Act.Interact, Act.EnterExit) };

        static readonly string[,] bound = new string[All.Length, 2];
        static bool loaded;

        static string[,] Bound
        {
            get
            {
                if (!loaded) Load();
                return bound;
            }
        }

        public static Info Of(Act a) => All[(int)a];
        public static string Get(Act a, int slot) => Bound[(int)a, slot] ?? "";

        // ------------------------------------------------------------------ reading them

        public static bool Held(Act a)
        {
            for (int s = 0; s < 2; s++) if (Held(Get(a, s))) return true;
            return false;
        }

        public static bool Pressed(Act a)
        {
            for (int s = 0; s < 2; s++) if (Pressed(Get(a, s))) return true;
            return false;
        }

        static bool Held(string input)
        {
            if (input == "") return false;
            var m = Mouse.current;
            if (input.StartsWith("Mouse ")) return Button(m, input) is { } b && b.isPressed;
            if (input.StartsWith("Wheel ")) return Wheel(m, input);
            var k = Keyboard.current;
            return k != null && Enum.TryParse(input, out Key key) && key != Key.None && k[key].isPressed;
        }

        static bool Pressed(string input)
        {
            if (input == "") return false;
            var m = Mouse.current;
            if (input.StartsWith("Mouse ")) return Button(m, input) is { } b && b.wasPressedThisFrame;
            if (input.StartsWith("Wheel ")) return Wheel(m, input);
            var k = Keyboard.current;
            return k != null && Enum.TryParse(input, out Key key) && key != Key.None && k[key].wasPressedThisFrame;
        }

        static UnityEngine.InputSystem.Controls.ButtonControl Button(Mouse m, string input) => m == null ? null : input switch
        {
            "Mouse Left" => m.leftButton, "Mouse Right" => m.rightButton, "Mouse Middle" => m.middleButton,
            "Mouse Back" => m.backButton, "Mouse Forward" => m.forwardButton, _ => null
        };

        /// <summary>The wheel turned this frame: a notch is a press.</summary>
        static bool Wheel(Mouse m, string input)
        {
            if (m == null) return false;
            float y = m.scroll.ReadValue().y;
            return input == "Wheel Up" ? y > 0.01f : y < -0.01f;
        }

        // ------------------------------------------------------------------ changing them

        /// <summary>
        /// Whatever was pressed this frame, as a binding: "" for nothing, Escape for Esc (which cancels and is never
        /// bound). Every key and the five mouse buttons and the wheel.
        /// </summary>
        public static string Listen()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) return Escape;
                foreach (var key in k.allKeys)
                    if (key != null && key.wasPressedThisFrame && key.keyCode != Key.None) return key.keyCode.ToString();
            }
            var m = Mouse.current;
            if (m == null) return "";
            foreach (var name in new[] { "Mouse Left", "Mouse Right", "Mouse Middle", "Mouse Back", "Mouse Forward" })
                if (Button(m, name) is { } b && b.wasPressedThisFrame) return name;
            float y = m.scroll.ReadValue().y;
            return y > 0.01f ? "Wheel Up" : y < -0.01f ? "Wheel Down" : "";
        }

        /// <summary>Two actions can't share an input if both can be wanted at the same moment.</summary>
        public static bool Clash(Act a, Act b)
        {
            if (a == b) return false;
            foreach (var (x, y) in Together) if ((a == x && b == y) || (a == y && b == x)) return false;
            Where p = Of(a).Where, q = Of(b).Where;
            return p == Where.Everywhere || q == Where.Everywhere || p == q;
        }

        /// <summary>Every other action and slot that the same input would clash with.</summary>
        public static List<(Act act, int slot)> Clashes(Act a, string input)
        {
            var found = new List<(Act, int)>();
            if (input == "") return found;
            foreach (var i in All)
                for (int s = 0; s < 2; s++)
                    if (Get(i.Act, s) == input && Clash(a, i.Act)) found.Add((i.Act, s));
            return found;
        }

        /// <summary>
        /// Puts the input on the action. Where it clashed with another action, that one takes what this slot had before (a
        /// swap), so no input does two things at once. Returns what was said about it, or "".
        /// </summary>
        public static string Set(Act a, int slot, string input)
        {
            if (input == Escape) return "";
            if (a == Act.Pause && slot == 0) return "Esc always opens the menu.";
            string before = Get(a, slot), note = "";
            foreach (var (other, s) in Clashes(a, input))
            {
                bound[(int)other, s] = before;
                note = before == "" ? $"{Name(input)} was on \"{Of(other).Name}\", which now has no key there." : $"{Name(input)} was on \"{Of(other).Name}\": it has {Name(before)} now.";
            }
            // the same input twice on one action is once
            if (Get(a, 1 - slot) == input) bound[(int)a, 1 - slot] = "";
            bound[(int)a, slot] = input;
            Save();
            return note;
        }

        public static void Clear(Act a, int slot)
        {
            if (a == Act.Pause && slot == 0) return;
            bound[(int)a, slot] = "";
            Save();
        }

        /// <summary>Read again from what was kept (the smoke run, after changing them, as a restart would).</summary>
        internal static void Reread() => loaded = false;

        public static void Reset()
        {
            for (int i = 0; i < All.Length; i++) for (int s = 0; s < 2; s++) bound[i, s] = All[i].Defaults[s];
            loaded = true;
            Save();
        }

        // ------------------------------------------------------------------ names

        /// <summary>The input as the player reads it: "E", "Left Shift", "Mouse Middle", "Wheel Up".</summary>
        public static string Name(string input)
        {
            if (string.IsNullOrEmpty(input)) return "—";
            if (input.StartsWith("Mouse ") || input.StartsWith("Wheel ")) return input;
            return input switch
            {
                "UpArrow" => "Up", "DownArrow" => "Down", "LeftArrow" => "Left", "RightArrow" => "Right", "Escape" => "Esc",
                "LeftShift" => "Left Shift", "RightShift" => "Right Shift", "LeftCtrl" => "Left Ctrl", "RightCtrl" => "Right Ctrl",
                "LeftAlt" => "Left Alt", "RightAlt" => "Right Alt", "Equals" => "=", "Minus" => "-", "Backquote" => "`",
                "LeftBracket" => "[", "RightBracket" => "]", "Semicolon" => ";", "Quote" => "'", "Comma" => ",", "Period" => ".",
                "Slash" => "/", "Backslash" => "\\", "Enter" => "Enter", "NumpadEnter" => "Num Enter", "Backspace" => "Backspace",
                _ => input.StartsWith("Digit") ? input.Substring(5) : input.StartsWith("Numpad") ? "Num " + input.Substring(6) : input
            };
        }

        /// <summary>What the action is on, as the cards and prompts say it: "E", "Left Shift", or "W / Up".</summary>
        public static string Name(Act a, bool both = false)
        {
            string one = Get(a, 0), two = Get(a, 1);
            if (one == "") return Name(two);
            return both && two != "" ? Name(one) + " / " + Name(two) : Name(one);
        }

        // ------------------------------------------------------------------ kept

        [Serializable]
        class Kept
        {
            public int version = 1;
            public List<string> acts = new(), first = new(), second = new();
        }

        const string Pref = "bindings";

        static void Load()
        {
            loaded = true;
            for (int i = 0; i < All.Length; i++) for (int s = 0; s < 2; s++) bound[i, s] = All[i].Defaults[s];
            string json = PlayerPrefs.GetString(Pref, "");
            if (json == "") return;
            try
            {
                var k = JsonUtility.FromJson<Kept>(json);
                for (int n = 0; k != null && n < k.acts.Count && n < k.first.Count && n < k.second.Count; n++)
                {
                    // a name the game no longer has is left out; an action the save didn't know keeps its defaults
                    if (!Enum.TryParse(k.acts[n], out Act a)) continue;
                    bound[(int)a, 0] = Valid(k.first[n]) ? k.first[n] : All[(int)a].Defaults[0];
                    bound[(int)a, 1] = Valid(k.second[n]) ? k.second[n] : All[(int)a].Defaults[1];
                }
                bound[(int)Act.Pause, 0] = Escape;
            }
            catch (Exception e) { Debug.LogWarning("The key bindings could not be read; the defaults are used: " + e.Message); }
        }

        static bool Valid(string input) => input == "" || input.StartsWith("Mouse ") || input.StartsWith("Wheel ") || Enum.TryParse(input, out Key _);

        static void Save()
        {
            var k = new Kept();
            foreach (var i in All)
            {
                k.acts.Add(i.Act.ToString());
                k.first.Add(Get(i.Act, 0));
                k.second.Add(Get(i.Act, 1));
            }
            PlayerPrefs.SetString(Pref, JsonUtility.ToJson(k));
            PlayerPrefs.Save();
        }
    }
}
