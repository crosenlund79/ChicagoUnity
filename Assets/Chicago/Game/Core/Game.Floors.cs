using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U006: buildings with floors. A flight of stairs stands in the same place on the two floors it joins, so going up or
    /// down is walking: half way along, the floor he comes from fades into the one he is going to, and nothing moves - not
    /// Danny, not the view. Turning round half way brings the other floor back. Round a floor above the street the street
    /// lies dim below; round a basement there is only earth.
    /// </summary>
    public partial class Game
    {
        /// <summary>Where on a flight the floors change: a little apart, so that standing on the spot does not flicker.</summary>
        const float GoesUp = .56f, GoesDown = .44f;

        public Households Households { get; private set; }
        FlightData on;
        DynamicQuads around;
        Rect house;
        float aloft, earth, rise;
        readonly List<int> floors = new();
        int floorsOf = -1;

        void MakeFloors(Transform actors)
        {
            around = new DynamicQuads(transform, "Round a floor", Art.World(new Look(null, Lit.Unlit)), Z.Order(Z.Mist + 2));
            Households = new Households(Rooms, Storeys.People, actors)
            {
                Say = (who, line) => hud.Say(who, line),
                Heard = (what, at, db) => sounds.PlayAt(what, at, db, 1f, 600f),
                Made = p => p.Fell += CarryOff
            };
            Room.Opened = at => sounds.PlayAt("places/door", at, -17f, .95f, 500f);
            gunfire.Shot += (at, reach) => Households.Startle(at);
        }

        /// <summary>On a flight: which floor counts, by how far along he is.</summary>
        void TickFloors(float dt)
        {
            var room = Rooms.Current;
            FlightData flight = null;
            if (room != null && Player.OnFoot)
                foreach (var f in room.Data.flights) if (Map.Grow(f.rect, 1f).Contains(Player.Pos)) flight = f;
            float lift = 0;
            if (flight != null)
            {
                float t = flight.Along(Player.Pos);
                bool below = room.Data.id == flight.lower;
                if (on == null && Player.Danny.Speed > 20f) sounds.Play("house/footsteps", -11f);
                if (below && t > GoesUp) Change(flight.upper, flight, true);
                else if (!below && t < GoesDown) Change(flight.lower, flight, false);
                // a little nearer the viewer as he climbs, a little further as he goes down
                lift = Rooms.Current.Data.id == flight.lower ? .055f * Mathf.Clamp01(t / GoesUp) : -.055f * Mathf.Clamp01((1f - t) / (1f - GoesDown));
            }
            on = flight;
            rise = Mathf.MoveTowards(rise, lift, dt * .35f);
            Player.Danny.Rise = rise;
            Behind(room, dt);
        }

        void Change(string to, FlightData by, bool up)
        {
            // U007: a flight from a building down under the street: the same step, where the game keeps the tunnels
            var from = Rooms.Current;
            Vector2 shift = Below.Shift(Rooms.PlaceOf(to)?.Plan) - Below.Shift(from?.Data);
            if (shift != Vector2.zero)
            {
                Passed(Player.Pos, Player.Pos + shift, from, to);
                Player.Danny.Place(Player.Pos + shift, Player.Danny.Facing);
                Keep(Player.Pos);
                View.Move(shift);
            }
            Rooms.Floor(to);
            Rooms.Follow(Player.Pos, true, shift != Vector2.zero);
            hud.Arrived();
            if (up && to == "bohemia_upstairs" && warned != Rackets.Night)
            {
                hud.Notice("Gus watches you go up. He doesn't stop you - but Madame will hear of it.");
                warned = Rackets.Night;
            }
        }

        float behind = 5f;
        int heard;

        /// <summary>Now and then something is heard behind a door that stays shut.</summary>
        void Behind(Room room, float dt)
        {
            if (room == null || room.Data.quiet.Length == 0 || (behind -= dt) > 0) return;
            behind = 6f + Random.value * 8f;
            var q = room.Data.quiet[heard++ % room.Data.quiet.Length];
            if (q.sounds == null || q.sounds.Length == 0 || (q.pos - Player.Pos).magnitude > 260f) return;
            sounds.PlayAt(q.sounds[heard % q.sounds.Length], q.pos + q.side * 24f, -13f, 1f, 420f);
        }

        readonly Dictionary<string, int> knocked = new();

        void Knock(QuietData q)
        {
            knocked.TryGetValue(q.id, out int n);
            knocked[q.id] = n + 1;
            sounds.Play("places/door", -15f, 1.25f);
            hud.Notice(q.lines[(n + Rackets.Night) % q.lines.Length]);
        }

        /// <summary>A way on: U007 gives links a room beyond (LinkData.to), or a ladder up to the street; a shut one only rattles.</summary>
        void Try(LinkData l)
        {
            if (l.to == null) { sounds.Play("zone/industrial_clank", -16f); hud.Notice(l.text); return; }
            if (l.to == "street") { ClimbOut(l); return; }
            if (l.kind == "speakeasy" && !MayPass(l)) return;   // U010.5
            Through(l);
        }

        /// <summary>The street under an upper floor, or the earth round a basement: drawn over everything outside the building.</summary>
        void DrawFloors(Room room, float dt)
        {
            int level = room != null && !room.Network ? room.Data.level : 0;   // U007: round a tunnel nothing is drawn at all
            if (level != 0) house = room.Data.building_rect;
            aloft = Mathf.MoveTowards(aloft, level <= 0 ? 0 : level == 1 ? .46f : .6f, dt * 1.8f);
            earth = Mathf.MoveTowards(earth, level < 0 ? .985f : 0, dt * 3.3f);
            float a = Mathf.Max(aloft, earth);
            if (a > 0)
            {
                Color c = earth > aloft ? new Color(.03f, .025f, .022f, a) : new Color(.02f, .024f, .035f, a);
                const float far = 2600f;
                void Side(float x0, float y0, float x1, float y1) => around.Add(new Vector2((x0 + x1) * .5f, (y0 + y1) * .5f), new Vector2(x1 - x0, y1 - y0), 0, c);
                Side(house.xMin - far, house.yMin - far, house.xMax + far, house.yMin);
                Side(house.xMin - far, house.yMax, house.xMax + far, house.yMax + far);
                Side(house.xMin - far, house.yMin, house.xMin, house.yMax);
                Side(house.xMax, house.yMin, house.xMax + far, house.yMax);
            }
            around.Flush();
        }

        /// <summary>The floors of the building he is in, for the strip under its name.</summary>
        List<int> FloorsHere(Room room)
        {
            int b = room?.Data.building ?? -1;
            if (b != floorsOf) { floorsOf = b; floors.Clear(); if (b >= 0 && !Below.Is(b)) floors.AddRange(Rooms.LevelsIn(b)); }
            return floors;
        }

        /// <summary>Where no rain or fog falls: the room, or the whole building if it has floors; nowhere at all under the street.</summary>
        Rect? Dry(Room room)
        {
            if (room == null) return null;
            if (room.Data.level < 0) return Map.Grow(room.Data.building_rect, 3000f);
            return FloorsHere(room).Count > 1 ? room.Data.building_rect : room.Data.room;
        }

        /// <summary>The way out of a room: the street door; off the street's level, the stairs toward it.</summary>
        Vector2? WayOut(Room room)
        {
            if (room == null) return null;
            var r = room.Data;
            if (room.Network) return BelowWayOut(room);
            foreach (var d in r.doors) if (!d.inner) return Room.Outside(r, d, 0);
            foreach (var f in r.flights)
                if (r.level > 0 && f.upper == r.id) return f.Head;
                else if (r.level < 0 && f.lower == r.id) return f.Foot;
            foreach (var d in r.doors) return Room.Outside(r, d, 0);
            return null;
        }

        /// <summary>Just inside a room: by its door, or at its stairs.</summary>
        static Vector2 Within(Room room)
        {
            var r = room.Data;
            foreach (var d in r.doors) return room.InsideOf(d, 18f);
            foreach (var f in r.flights) return f.lower == r.id ? f.Foot - f.rise * 15f : f.Head + f.rise * 15f;
            return r.room.center;
        }

        /// <summary>
        /// U005: a save from before a room was set out again may have Danny inside a table or a wall: he stands by its door, or
        /// its stairs. U006: and one from before a room moved, in the room it names, wherever that is now.
        /// </summary>
        void Standable(string named)
        {
            var room = Rooms.Current;
            bool elsewhere = named != null && room?.Data.id != named && Rooms.PlaceOf(named) != null;
            if (elsewhere)
            {
                Rooms.Floor(named);
                room = Rooms.Get(named);
            }
            else if (room == null || Physics2D.OverlapCircle(Map.ToUnity(Player.Pos), Person.Radius * .8f * Map.Unit, PhysicsLayers.WorldMask) == null) return;
            Put(Within(room), Player.Danny.Facing);
        }
    }
}
