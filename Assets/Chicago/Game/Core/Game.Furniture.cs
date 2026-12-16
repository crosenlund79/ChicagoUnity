using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U004: things in a room Danny can use, each for something: sit down to catch his breath (a graze eases while he
    /// sits), a drink at a bar (Dutch courage: the next fistfight tonight goes a little easier), a pack of smokes at a
    /// counter that sells them, the radio for the evening's news. Light switches, doors and stairs were there already.
    /// </summary>
    public partial class Game
    {
        const float Reach = 26f;
        static readonly string[] SitOn = { "chair", "stool", "armchair", "bench", "couch", "pew", "booth" };
        bool sitting;
        float satFor;
        public int CourageNight = -1;
        int smokesNight = -1;
        readonly System.Collections.Generic.HashSet<int> radiosOn = new();

        public bool Sitting => sitting;
        /// <summary>What E would do where Danny stands (for the smoke checks).</summary>
        public string PromptHere => Prompt(out _, out _);

        FurnitureData NearFurniture(out string kind)
        {
            kind = "";
            var room = Rooms.Current;
            if (room == null || room.Dark) return null;
            FurnitureData best = null;
            float bestD = Reach;
            foreach (var f in room.Data.furniture)
            {
                string k = f.kind.Substring(f.kind.LastIndexOf('/') + 1);
                bool useful = SitOn.Contains(k) || k is "radio" or "bar_counter" || k == "shop_counter" && room.Data.name.Contains("Cigar");
                if (!useful) continue;
                float reach = k is "bar_counter" or "shop_counter" ? Reach + 22f : Reach;
                float d = (f.pos - Player.Pos).magnitude;
                if (d < reach && d < bestD + (reach - Reach)) { best = f; bestD = d; kind = k; }
            }
            // somebody already sitting there
            if (best != null && SitOn.Contains(kind) && room.People.Values.Any(p => p.Active && (p.Pos - best.pos).magnitude < 10f)) return null;
            return best;
        }

        string FurniturePrompt(out Vector2? ring)
        {
            ring = null;
            if (sitting) return "Move   Get up";
            var f = NearFurniture(out var k);
            if (f == null) return "";
            ring = f.pos;
            return k switch
            {
                "radio" => radiosOn.Contains(f.GetHashCode()) ? "E   Turn the radio off" : "E   Turn on the radio",
                "bar_counter" => CourageNight == Rackets.Night ? "" : $"E   A shot of rye at the bar ({Rackets.Dollars(Price)})",
                "shop_counter" => smokesNight == Rackets.Night ? "" : $"E   A pack of Luckies ({Rackets.Dollars(15)})",
                _ => "E   Sit down"
            };
        }

        int Price => Rooms.Current?.Data.id == "copper_owl" ? 25 : 15;

        bool FurnitureInteract()
        {
            var f = NearFurniture(out var k);
            if (f == null || sitting) return false;
            switch (k)
            {
                case "radio":
                    int id = f.GetHashCode();
                    if (!radiosOn.Add(id)) { radiosOn.Remove(id); sounds.Play("cues/light_switch", -10f); hud.Notice("Click. The radio hums down to nothing."); return true; }
                    sounds.Play("cues/light_switch", -10f);
                    var ed = Paper();
                    hud.Notice($"The radio warms up: \"...and in the city tonight, {Sentence(ed.Headline)}. {ed.Stories.LastOrDefault()}\"");
                    return true;
                case "bar_counter":
                    if (CourageNight == Rackets.Night) return false;
                    if (Rackets.Money < Price) { hud.Notice("You haven't got the price of a drink."); return true; }
                    Rackets.Money -= Price;
                    CourageNight = Rackets.Night;
                    Player.Danny.Act("drink", 2.5f);
                    sounds.Play("gaming/glass", -8f);
                    hud.Notice("Rye, neat. It goes down warm. (Dutch courage: your next fight tonight goes a little easier.)");
                    return true;
                case "shop_counter":
                    if (smokesNight == Rackets.Night) return false;
                    if (Rackets.Money < 15) { hud.Notice("Fifteen cents a pack. You're short."); return true; }
                    Rackets.Money -= 15;
                    smokesNight = Rackets.Night;
                    Player.Danny.Smoker = true;
                    hud.Notice("A pack of Luckies. You light one on the way out. (You smoke when you stand about.)");
                    return true;
                default:
                    sitting = true;
                    satFor = 0;
                    Player.Danny.Place(f.pos, Player.Danny.Facing);
                    Player.Danny.Seated = true;
                    sounds.Play("gaming/chair", -10f);
                    return true;
            }
        }

        static string Sentence(string caps) { var t = caps.ToLowerInvariant(); return char.ToUpperInvariant(t[0]) + t.Substring(1); }

        /// <summary>While sitting: a graze eases now and then; any move gets him up.</summary>
        void TickFurniture(float dt)
        {
            if (smokesNight != Rackets.Night) Player.Danny.Smoker = false;
            if (!sitting) return;
            if (Controls.Move != Vector2.zero || !Player.OnFoot || Rooms.Current == null || Player.Danny.Down || Player.GunOut)
            {
                sitting = false;
                Player.Danny.Seated = false;
                return;
            }
            satFor += dt;
            if (satFor < 6f) return;
            satFor = 0;
            var c = Player.Danny.Condition;
            foreach (var r in BodyCondition.Order)
                if (c.Damage[r] > 0 && c.Damage[r] < 40) { c.Damage[r] = Mathf.Max(0, c.Damage[r] - 3); break; }
        }

        /// <summary>The fight bonus a drink buys (the dial's lit arc, in degrees).</summary>
        float Courage => CourageNight == Rackets.Night ? 10f : 0f;
    }
}
