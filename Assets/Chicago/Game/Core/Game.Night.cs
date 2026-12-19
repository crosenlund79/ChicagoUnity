using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: the places without signs, as the game runs them: when their doors open, who is let past the man on the chair,
    /// and what the bands play to. The rooms are Speakeasies', the words NightTalk's, the players Band's.
    /// </summary>
    public partial class Game
    {
        float nightDue;

        void MakeNight()
        {
            Talk.Context += x => { x.Friends.Clear(); x.Friends.AddRange(Talk.Met); };
            Talk.Did += (who, page) => { if (page.Effects.ContainsKey("door")) hud.Notice($"They know your face at {Speakeasies.ByDoorman(who)?.Name ?? "the door"} now."); };
            Band.Playing = room => room switch
            {
                "copper_owl" => scape.SongPlaying && Rooms.Get("copper_owl") is { } owl && owl.People.TryGetValue("bird", out var bird) && bird.Active && !bird.Down,
                "paradise" => Clock.Hour is < 4f or >= 19f,
                _ => Speakeasies.Plays(Clock.Hour)
            };
        }

        /// <summary>Every couple of seconds: the side doors by the clock. One with Danny in the house stays as it is.</summary>
        void TickNight(float dt)
        {
            if ((nightDue -= dt) > 0) return;
            nightDue = 2f;
            foreach (var h in Speakeasies.All)
                if (Rooms.PlaceOf(h.Door) is { } p) { Rooms.Lock(p, !Speakeasies.OpenAt(Clock.Hour) && Rooms.Current?.Data.building != p.Plan.building); if (Rooms.PlaceOf(h.Stair) is { } s) Rooms.Lock(s, p.Locked); }
        }

        /// <summary>The burning car nearest the ear, if one is near enough to be heard.</summary>
        Car NearestFire(Vector2 ear)
        {
            Car found = null;
            float best = 750f * 750f;
            foreach (var c in Parked) Try(c);
            foreach (var c in Life.Wrecks) Try(c);
            return found;
            void Try(Car c) { if (!c.Burning) return; float d = (c.Pos - ear).sqrMagnitude; if (d < best) { best = d; found = c; } }
        }

        // for the smoke run: a bed's loudness, the words at the ring, the arrow's way on the map (radians)
        internal float SongOf(string key) => scape.Loud(key);
        internal string PromptNow => Prompt(out _, out _);
        internal float? ArrowTurn => Guide.Now == null ? null : -(hud.WayAngle + 90f) * Mathf.Deg2Rad;

        bool MayPass(LinkData l)
        {
            var room = Rooms.Current;
            var h = Speakeasies.Of(l.to) ?? Speakeasies.Of(room?.Data.id);
            if (h == null || l.to == h.Door || l.to == h.Front || room?.Data.id == h.Stair) return true;   // the way out is always open
            if (!Speakeasies.OpenAt(Clock.Hour))
            {
                hud.Notice(room?.Data.id == h.Front ? "Bolted on the other side. Nobody down there at this hour." : "Bolted. Whoever's down there starts at six.");
                sounds.Play("places/door", -14f, .8f);
                return false;
            }
            if (Rackets.Doors.Contains(h.Id)) return true;
            if (room?.Data.id == h.Front) { hud.Notice("The shopkeeper clears his throat. \"Private, mister. Use the other door, and talk to the man.\""); return false; }
            Talk.With(h.Doorman, room);
            return false;
        }
    }
}
