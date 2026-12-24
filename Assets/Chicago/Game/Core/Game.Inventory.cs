using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// U012: the inventory (I): what was only a line in the notebook - the radio from a burglary, a watch from a dead man's
    /// pocket - is shown, priced, marked when the police are after it, and can be thrown away; and what he carries for a
    /// story is listed too. U012 also: the keys card is closed by F1, Esc or a click, and comes back from F1 or the menu.
    /// </summary>
    public partial class Game
    {
        InventoryScreen inventoryScreen;

        InventoryScreen.Contents Pockets()
        {
            var c = new InventoryScreen.Contents { Money = $"{Rackets.Dollars(Rackets.Money)} in cash" };
            var g = Rackets.Goods;
            c.Pockets = g.Carried.Count == 0 ? "" : $"Worth {Rackets.Dollars(g.Worth)} to an honest pawnbroker (he pays about half); a fence takes the hot ones too, for less.";
            c.Weapons.Add($"Danny's .45   {Player.Pistol.Ammo} in the clip, {Player.Pistol.Spare} spare");
            if (Player.Thompson != null) c.Weapons.Add($"Eddie's Thompson, on loan   {Player.Thompson.Ammo} in the drum, {Player.Thompson.Spare} spare");
            foreach (var i in g.Carried)
            {
                var item = i;
                string from = i.From.StartsWith("body:") ? $"from {i.FromName}'s pockets" : i.FromName != "" ? $"from {i.FromName}" : "";
                c.Goods.Add(new InventoryScreen.Row
                {
                    Name = i.Name, Hot = i.Hot, Detail = $"{Rackets.Dollars(i.Value)}   {from}   (night {i.Night})",
                    Drop = () => { g.Carried.Remove(item); hud.Notice($"You get rid of {item.Name}."); }
                });
            }
            foreach (var k in Cases())
                if (k.State == CaseEntry.States.Active)
                    foreach (var t in k.Things) c.Story.Add($"{t}   ({k.Title})");
            return c;
        }

        /// <summary>Every frame: the inventory's keys while it is up, or the key that opens it.</summary>
        bool InventoryKeys()
        {
            inventoryScreen ??= new InventoryScreen(transform);
            if (inventoryScreen.Open)
            {
                if (GameInput.Pressed(Act.Inventory) || GameInput.Pressed(Key.Escape)) { inventoryScreen.Hide(); sounds.Tap("ui/bag_close"); Resume(); }
                return true;
            }
            if (Mode == Modes.Playing && !Talk.Going && !hud.Covered && !fightDial.Going && !AtTable && GameInput.Pressed(Act.Inventory))
            {
                Mode = Modes.Paused;
                Pause(true);
                sounds.Tap("ui/bag_open");
                inventoryScreen.Show(Pockets);
                return true;
            }
            return false;
        }

        bool HelpClicked() => !Scripted && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && hud.OnHelp(Mouse.current.position.ReadValue());

        /// <summary>The menu's Controls card: back to the street with the card up until it is closed.</summary>
        public void ControlsCard()
        {
            Resume();
            if (!hud.HelpShown) hud.ToggleHelp();
        }

        // ------------------------------------------------------------------ U012: the Character Studio

        /// <summary>The Character Studio is open over the title (the city stands still and unseen).</summary>
        public bool StudioOpen { get; private set; }
        public const string StudioScene = "CharacterDesigner";
        readonly List<GameObject> hiddenForStudio = new();

        public void CharacterStudio()
        {
            if (StudioOpen || Mode != Modes.Title) return;
            StudioOpen = true;
            menus.Close();
            hud.Visible = false;
            View.Camera.enabled = false;
            // the city's pictures lie in the plane the studio's camera looks across: out of its way while it is open
            hiddenForStudio.Clear();
            foreach (Transform c in transform)
                if (c.gameObject.activeSelf) { c.gameObject.SetActive(false); hiddenForStudio.Add(c.gameObject); }
            AudioListener.pause = true;
            StudioLink.FromGame = true;
            StudioLink.Closed = CloseStudio;
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(StudioScene, UnityEngine.SceneManagement.LoadSceneMode.Additive);
        }

        void CloseStudio()
        {
            if (!StudioOpen) return;
            StudioLink.FromGame = false;
            StudioLink.Closed = null;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(StudioScene);
            if (s.isLoaded) UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            Application.targetFrameRate = -1;
            View.Camera.enabled = true;
            foreach (var g in hiddenForStudio) if (g != null) g.SetActive(true);
            hiddenForStudio.Clear();
            AudioListener.pause = false;
            StudioOpen = false;
            Roster.Reload();   // what was made or changed is drawn now, and named people look as they were given
            menus.ShowTitle();
        }

        /// <summary>The inventory, for the smoke checks.</summary>
        public bool InventoryOpen => inventoryScreen != null && inventoryScreen.Open;
        public InventoryScreen.Contents InventoryNow() => Pockets();
        /// <summary>For the smoke checks: the inventory opened or closed as the I key does.</summary>
        internal void DevInventory(bool open)
        {
            inventoryScreen ??= new InventoryScreen(transform);
            if (open && !inventoryScreen.Open && Mode == Modes.Playing) { Mode = Modes.Paused; Pause(true); inventoryScreen.Show(Pockets); }
            else if (!open && inventoryScreen.Open) { inventoryScreen.Hide(); Resume(); }
        }
        internal void DevPut(Vector2 at, float facing) => Put(at, facing);
        internal List<string> PromptsNow => targets.Select(t => t.Prompt).ToList();
    }
}
