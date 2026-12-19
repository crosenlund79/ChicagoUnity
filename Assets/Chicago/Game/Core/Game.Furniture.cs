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
        public string PromptHere { get { Gather(); return Words(out _, out _); } }

        static string KindOf(FurnitureData f) => f.kind.Substring(f.kind.LastIndexOf('/') + 1);

        /// <summary>The things of a room he can use, with what each would do.</summary>
        void Furnishings(Room room, Vector2 me)
        {
            if (room.Dark) return;
            foreach (var f in room.Data.furniture)
            {
                float d = (f.pos - me).magnitude;
                if (d > Reach + 22f + Around) continue;
                string k = KindOf(f);
                bool seat = SitOn.Contains(k), counter = k == "bar_counter" || k == "shop_counter" && room.Data.name.Contains("Cigar");
                if (!seat && !counter && k != "radio") continue;
                // a counter is as near as its nearest end; somebody may be sitting there already
                if (counter && f.box is { } box)
                {
                    Vector2 local = MapMath.Rotate(me - f.pos, -f.rot), edge = new(Mathf.Clamp(local.x, -box.x * .5f, box.x * .5f), Mathf.Clamp(local.y, -box.y * .5f, box.y * .5f));
                    d = (local - edge).magnitude;
                }
                if (seat && (d > Reach || room.People.Values.Any(p => p.Active && (p.Pos - f.pos).magnitude < 10f))) continue;
                if (Walled(room, me, f.pos)) continue;
                string words = k switch
                {
                    "radio" => radiosOn.Contains(f.GetHashCode()) ? "Turn the radio off" : "Turn on the radio",
                    "bar_counter" => Drinks >= Plenty ? "" : Drinks > 0 ? Price == 25 ? "Another rye (25 cents)" : "Another rye (15 cents)" : Price == 25 ? "A shot of rye at the bar (25 cents)" : "A shot of rye at the bar (15 cents)",
                    "shop_counter" => smokesNight == Rackets.Night ? "" : "A pack of Luckies (15 cents)",
                    _ => "Sit down"
                };
                Add(TargetKind.Furniture, f, counter ? me + (f.pos - me).normalized * Mathf.Min(d + 6f, 30f) : f.pos, d, Reach, .4f, words);
            }
        }

        int Price => Rooms.Current?.Data.id == "copper_owl" ? 25 : 15;

        bool UseFurniture(FurnitureData f)
        {
            if (sitting && KindOf(f) != "bar_counter") return false;
            switch (KindOf(f))
            {
                case "radio":
                    int id = f.GetHashCode();
                    if (!radiosOn.Add(id)) { radiosOn.Remove(id); sounds.Play("cues/light_switch", -10f); hud.Notice("Click. The radio hums down to nothing."); return true; }
                    sounds.Play("cues/light_switch", -10f);
                    var ed = Paper();
                    hud.Notice($"The radio warms up: \"...and in the city tonight, {Sentence(ed.Headline)}. {ed.Stories.LastOrDefault()}\"");
                    return true;
                case "bar_counter":
                    return Drink(Rooms.Current.Data.furniture.Any(x => KindOf(x) == "bar_counter" && (x.pos - Player.Pos).magnitude < 130f));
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

        // ------------------------------------------------------------------ U010.5: from his seat

        /// <summary>After so many in a night nobody pours him another.</summary>
        const int Plenty = 5;
        int drinksNight = -1, drinksHad;
        /// <summary>What he has drunk tonight (the first is what gives him courage; the rest are for the company).</summary>
        public int Drinks => drinksNight == Rackets.Night ? drinksHad : CourageNight == Rackets.Night ? 1 : 0;

        static readonly string[] More =
        {
            "Another rye. The first one had been lonely.", "Same again. The room has got friendlier, or you have.",
            "The glass comes back full and you don't argue with it.", "One more, and the man pouring gives you a look with it."
        };

        bool Drink(bool atBar)
        {
            if (Drinks >= Plenty) { hud.Notice("\"You've had yours, Mr. Mercer. Let it settle.\""); return true; }
            if (Rackets.Money < Price) { hud.Notice("You haven't got the price of a drink."); return true; }
            Rackets.Money -= Price;
            int had = Drinks;
            bool first = CourageNight != Rackets.Night;
            CourageNight = drinksNight = Rackets.Night;
            drinksHad = had + 1;
            Player.Danny.Act("drink", 2.5f);
            sounds.Play("gaming/glass", -8f);
            hud.Notice((atBar || !sitting ? "" : "You lift a finger and it is brought over. ")
                + (first ? "Rye, neat. It goes down warm. (Dutch courage: your next fight tonight goes a little easier.)" : More[Mathf.Min(had, More.Length) - 1]));
            return true;
        }

        /// <summary>Where a man at a table can order: a room with a bar in it, or one that waits on tables.</summary>
        static bool Serves(Room room) => room.Data.id is "paradise" or "golden_lantern" or "back_room" or "gaming_room" || room.Data.furniture.Any(f => KindOf(f) == "bar_counter");

        static readonly FurnitureData waiter = new() { kind = "interiors/bar_counter" };

        /// <summary>
        /// What can be done without getting up: another drink, a word with whoever keeps the bar or sits close by, the game on the
        /// table. What wants him on his feet (doors, stairs, other seats, taking things) is not offered.
        /// </summary>
        void FromHisSeat(Vector2 me)
        {
            var room = Rooms.Current;
            if (room == null || room.Dark) return;
            foreach (var s in room.Data.spots)
            {
                bool person = room.People.TryGetValue(s.id, out var p), game = s.id is "poker" or "roulette" || s.id.StartsWith("slot_");
                if (!person && !game || person && (p.Down || !p.Active)) continue;
                Vector2 at = person ? p.Pos : s.pos;
                float d = Mathf.Min((s.pos - me).magnitude, (at - me).magnitude);
                if (d < 110f && !Walled(room, me, at)) Add(TargetKind.Spot, s, at, d, person ? 100f : s.radius + 14f, 0, s.prompt);
            }
            foreach (var t in Households.All)
                if (t.Building == room.Data.building && t.Level == room.Data.level && t.Shown > .6f && !t.Body.Down && !Walled(room, me, t.Body.Pos))
                    Add(TargetKind.Tenant, t, t.Body.Pos, (t.Body.Pos - me).magnitude, 80f, .02f, t.Data.prompt);
            if (Serves(room) && Drinks < Plenty)
                targets.Add(new Target { Kind = TargetKind.Furniture, What = waiter, At = me, InReach = true, Score = .2f, Prompt = Price == 25 ? Drinks > 0 ? "Order another drink (25 cents)" : "Order a drink (25 cents)" : Drinks > 0 ? "Order another drink (15 cents)" : "Order a drink (15 cents)" });
            if (room.Life?.Beside(me, 74f) is { } guest && !Walled(room, me, guest.Pos)) Add(TargetKind.Guest, guest, guest.Pos, (guest.Pos - me).magnitude, 74f, 0, "Pass the time of night");
        }

        static readonly string[] Chats =
        {
            "You hear they're letting the Fair go ahead? With what money, I ask you.", "Cubs'll break your heart. Ask me how I know.",
            "My brother-in-law says beer by spring. Legal. My brother-in-law says a lot of things.", "I had eleven hundred dollars in the Bain bank. Had.",
            "This is the only warm room in the ward, and I've tried them all.", "Don't look now. No - I said don't look.",
            "The wife thinks I'm at the lodge. The lodge thinks I'm with the wife.", "They cut us to three days at the yards. Three! And I'm one of the lucky ones.",
            "You're Mercer, aren't you? No, no. I never said a thing.", "Roosevelt, Hoover - one of 'em'll want a drink same as me."
        };

        /// <summary>A word with a stranger at the next table: company, and the talk of the neighbourhood.</summary>
        bool Chat(Person who)
        {
            Player.Danny.Act("talk", 2f);
            who.Act("talk", 3.2f);
            var local = whole.At(Player.Pos).local_talk ?? new string[0];
            int n = chatted++ + Mathf.Abs(who.GetHashCode() % 97) + Rackets.Night;
            Aloud(who, local.Length > 0 && n % 3 == 0 ? local[n % local.Length] : Chats[n % Chats.Length]);
            return true;
        }

        int chatted;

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
