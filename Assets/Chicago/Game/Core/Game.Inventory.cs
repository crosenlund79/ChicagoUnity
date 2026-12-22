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
                if (GameInput.Pressed(Act.Inventory) || GameInput.Pressed(Key.Escape)) { inventoryScreen.Hide(); Resume(); }
                return true;
            }
            if (Mode == Modes.Playing && !Talk.Going && !hud.Covered && !fightDial.Going && !AtTable && GameInput.Pressed(Act.Inventory))
            {
                Mode = Modes.Paused;
                Pause(true);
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

        public void CharacterStudio() { }

        /// <summary>The inventory, for the smoke checks.</summary>
        public bool InventoryOpen => inventoryScreen != null && inventoryScreen.Open;
        public InventoryScreen.Contents InventoryNow() => Pockets();
    }
}
