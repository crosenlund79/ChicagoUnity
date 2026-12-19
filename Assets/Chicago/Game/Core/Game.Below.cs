using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U007: under the streets. Manholes in the street with a ladder under each, iron doors from three cellars, the subway's
    /// stairs from its three halls: every way down is walked or climbed, and every way down is a way back up. Below, the
    /// street is not drawn at all - only the tunnels' own lamps light them, the city is a muffled rumble through the roof,
    /// and the map still knows where under the city Danny is.
    /// </summary>
    public partial class Game
    {
        static readonly Color Earth = new(.03f, .026f, .023f), UnderAmbient = new(.13f, .125f, .12f);
        const float HatchReach = 26f, HatchReady = 320f;

        public Subway Subway { get; private set; }
        DynamicQuads covers;
        Color skyColour;
        CameraClearFlags skyClear;
        bool deepShown, skyKept;
        readonly HashSet<string> belowSeen = new();

        /// <summary>Danny is under the street.</summary>
        public bool Deep => Below.Deep(Player.Pos);
        /// <summary>Where under the city (or in it) Danny is: for the map, the police, the street's life.</summary>
        public Vector2 Where => Below.Up(Player.Pos);

        void MakeBelow(Transform actors)
        {
            covers = new DynamicQuads(actors, "Manholes", Art.World(new Look("decals/manhole", Lit.Street)), Z.Order(Z.Decal, 15));
            Rooms.Wanted = WantedBelow;
            Subway = new Subway(actors, sounds);
            Subway.Struck = p =>
            {
                if (p == Player.Danny) hud.Notice("The train comes out of the dark all at once - and then you are on the ballast, and it is gone.");
            };
            Subway.Dodged = at => FareDodged(at);
            Subway.Rumble = s => View.Shake(s);
        }

        /// <summary>Whether a network stands: Danny is in it, at a door or stairs into it, or on the street by one of its manholes.</summary>
        bool WantedBelow(int building)
        {
            var room = Rooms.Current;
            if (room != null)
            {
                if (room.Data.building == building) return true;
                foreach (var f in room.Data.flights) if (Below.OfRoom(f.lower)?.Index == building || Below.OfRoom(f.upper)?.Index == building) return true;
                foreach (var l in room.Data.links) if (Below.OfRoom(l.to)?.Index == building) return true;
                return false;
            }
            if (Below.Of(building) is { } n)
                foreach (var h in n.hatches) if ((h.pos - Player.Pos).sqrMagnitude < HatchReady * HatchReady) return true;
            return false;
        }

        void TickBelow(float dt)
        {
            if (Mode != Modes.Playing) return;
            bool started = false;   // one network a step is got ready, by the manhole he is near
            if (Rooms.Current == null && Player.OnFoot)
                foreach (var n in Below.Networks)
                    foreach (var h in n.hatches)
                        if (!started && (h.pos - Player.Pos).sqrMagnitude < HatchReady * HatchReady && Rooms.Prepare(h.room)) started = true;
            var others = new List<Person>();
            foreach (var o in Police.Officers) if (o.Body.Active && Below.Deep(o.Body.Pos)) others.Add(o.Body);
            Subway.Tick(dt, Player.Danny, others, Rooms.Current);
            Turnstiles();
            Keep(Player.Pos);
        }

        /// <summary>The view keeps to the network he is in, under the street; to the city, up in it.</summary>
        void Keep(Vector2 at)
        {
            Rect? limits = null;
            if (Below.Deep(at)) foreach (var n in Below.Networks) if (n.rect.Contains(at)) limits = n.rect;
            View.Within(limits);
        }

        // ------------------------------------------------------------------ the ways down and up

        void Down(Below.Hatch h)
        {
            if (Rooms.PlaceOf(h.room) == null) return;
            Passed(Player.Pos, h.@out, null, h.room);
            sounds.Play("zone/industrial_clank", -9f, .85f);
            Rooms.Floor(h.room);
            Keep(h.@out);
            Put(h.@out, h.face);
            hud.Arrived();
            if (belowSeen.Add(h.id)) hud.Notice("You drag the cover aside and go down the rungs into the dark. The cover rings back into place over your head.");
        }

        void ClimbOut(LinkData l)
        {
            if (l.@out == null) return;
            Vector2 to = l.@out.Value;
            Passed(Player.Pos, to, Rooms.Current, null);
            sounds.Play("zone/industrial_clank", -9f, 1.05f);
            Keep(to);
            Put(to, l.face);
            hud.Arrived();
            if (l.text != "") hud.Notice(l.text);
        }

        /// <summary>Through an iron door or an old arch, to the link on the other side of the wall.</summary>
        void Through(LinkData l)
        {
            var place = Rooms.PlaceOf(l.to);
            if (place == null) return;
            string other = Below.Partner(l.id);
            LinkData m = null;
            foreach (var x in place.Plan.links) if (x.id == other) m = x;
            if (m == null && Rooms.Current is { } from) foreach (var x in place.Plan.links) if (x.to == from.Data.id) m = x;   // U010.5: a door between two rooms of one house
            Vector2 at = m != null ? m.pos - m.side * 22f : place.Plan.room.center;
            float face = m != null ? MapMath.Angle(-m.side) : Player.Danny.Facing;
            Passed(Player.Pos, at, Rooms.Current, l.to);
            sounds.Play(l.kind == "smuggling" ? "house/footsteps" : "places/door", -10f, l.kind == "speakeasy" ? 1f : .75f);
            Rooms.Floor(l.to);
            Keep(at);
            Put(at, face);
            hud.Arrived();
            if (l.text != "" && belowSeen.Add(l.id)) hud.Notice(l.text);
        }

        /// <summary>The nearest way out of a tunnel: a ladder, a door, or the stairs up.</summary>
        Vector2? BelowWayOut(Room room)
        {
            Vector2? best = null;
            float bestD = float.MaxValue;
            void Try(Vector2 p) { float d = (p - Player.Pos).sqrMagnitude; if (d < bestD) { bestD = d; best = p; } }
            foreach (var l in room.Data.links) if (l.to != null) Try(l.pos);
            foreach (var f in room.Data.flights) if (f.lower == room.Data.id) Try(f.Foot);
            if (best == null) foreach (var d in room.Data.doors) Try(room.DoorCentre(d));
            return best;
        }

        void Hatches(Vector2 me)
        {
            foreach (var n in Below.Networks)
                foreach (var h in n.hatches)
                    if ((h.pos - me).sqrMagnitude < 160f * 160f) Add(TargetKind.Hatch, h, h.pos, (h.pos - me).magnitude, HatchReach, .15f, h.prompt);
        }

        // ------------------------------------------------------------------ the subway's gates and trains

        float lastLine;
        string lastHall;

        /// <summary>Through a hall's turnstiles toward the trains: a token, or the agent sees.</summary>
        void Turnstiles()
        {
            var room = Rooms.Current;
            if (room == null || !room.Data.id.StartsWith("station_") || !Player.OnFoot) { lastHall = null; return; }
            float line = float.NaN;
            foreach (var p in room.Data.partitions) if (Mathf.Abs(p.a.y - p.b.y) < .1f) { line = p.a.y; break; }
            if (float.IsNaN(line)) return;
            float y = Player.Pos.y;
            if (lastHall == room.Data.id && lastLine <= line && y > line)
            {
                if (Subway.Token) { Subway.Token = false; sounds.Play("cues/light_switch", -8f, .6f); }
                else Subway.Dodged(room.Data.id);
            }
            lastHall = room.Data.id;
            lastLine = y;
        }

        void FareDodged(string hall)
        {
            hud.Notice("Over the turnstile. Behind you the ticket agent bangs on the glass: \"Hey! A nickel, like everybody else!\"");
            sounds.Play("places/door", -18f, 1.3f);
            Observed(hall, "fare", .4f, true);
        }

        void Trains(Vector2 me)
        {
            if (Subway.Riding is { } riding)
            {
                if (!riding.Moving && Subway.StationAt(riding) is { } s)
                    targets.Add(new Target { Kind = TargetKind.Train, What = riding, At = me, InReach = true, Score = -.4f, Prompt = Rooms.Say("Get off at ", s.name) });
                return;
            }
            if (Subway.Boardable(me, Rooms.Current) is { } t && Subway.NextStop(t) is { } next)
                targets.Add(new Target { Kind = TargetKind.Train, What = t, At = t.Closest(me), InReach = true, Score = .05f, Prompt = Rooms.Say("Board the train - next stop ", next.name) });
        }

        bool UseTrain(Subway.Train t)
        {
            if (Subway.Riding == null) { Subway.Board(t, Player.Danny); Passed(Player.Pos, Player.Pos, Rooms.Current, "train"); return true; }
            var platform = Subway.StationAt(t) is { } s ? Rooms.Get(s.platform) : null;
            if (Subway.Alight(Player.Danny, platform) is not { } at) return false;
            Put(at, Player.Danny.Facing);
            hud.Arrived();
            return true;
        }

        // ------------------------------------------------------------------ looks

        void DrawBelow(float dt)
        {
            bool deep = Deep;
            if (!skyKept) { skyKept = true; skyColour = View.Camera.backgroundColor; skyClear = View.Camera.clearFlags; }
            if (deep != deepShown)
            {
                deepShown = deep;
                View.Camera.clearFlags = deep ? CameraClearFlags.SolidColor : skyClear;
                View.Camera.backgroundColor = deep ? Earth : skyColour;
            }
            if (!deep)
            {
                Rect view = Map.Grow(View.View, 40f);
                Vector2 size = Art.Size("decals/manhole");
                foreach (var n in Below.Networks) foreach (var h in n.hatches) if (view.Contains(h.pos)) covers.Add(h.pos, size, 0, Color.white);
            }
            covers.Flush();
            if (deep && Player.OnFoot && Subway.Riding == null) light.Add(Player.DrawnPos, 105f, new Color(1f, .86f, .66f), .28f);
            // the trains and their rails only from the platforms' level (the mezzanines lie over them) or aboard
            var r = Rooms.Current;
            bool platforms = Subway.Riding != null || r != null && r.Network && Below.Of(r.Data.building)?.kind == "subway" && r.Data.level == -2;
            Subway.Draw(city, View, light, deep && platforms);
        }
    }
}
