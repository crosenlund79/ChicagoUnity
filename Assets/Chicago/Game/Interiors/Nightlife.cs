using System;
using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U004: the people who come and go in a room open to the public - the Copper Owl, the Paradise, the Silver Slipper,
    /// the Golden Lantern, Chez Antoine, the lunchrooms. They come in at the door, find a free stool or a chair at a table,
    /// drink, talk, smoke, dance when there is a band, and go home; how many depends on the hour (a club fills at ten and
    /// empties toward four; a lunchroom at noon). Ambient only: nobody here is named, talks to Danny or is saved, and the
    /// room is the same whenever Danny walks in at the same hour.
    /// </summary>
    public class Nightlife
    {
        public const int Most = 9;

        /// <summary>The game's clock (minutes since midnight of the first day; set by the game).</summary>
        public static Func<float> Minute = () => 21 * 60;
        /// <summary>Somebody in the room says something over their head.</summary>
        public static Action<Person, string> Say;

        class Profile
        {
            public string[] Looks;
            public float[] Busy;   // 24 hourly levels, 0-1
            public bool Dancing;
            public string Host;
            /// <summary>U010.5: the most who are in it at once.</summary>
            public int Crowd = Most;
        }

        static readonly float[] Club = { .8f, .6f, .4f, .2f, 0, 0, 0, 0, 0, 0, 0, 0, .1f, .1f, .1f, .1f, .1f, .2f, .3f, .4f, .6f, .8f, 1, 1 };
        static readonly float[] Dining = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, .3f, .9f, .8f, .3f, .1f, .1f, .3f, .7f, .9f, .8f, .5f, .2f, .1f };
        static readonly float[] Lunch = { 0, 0, 0, 0, 0, .2f, .7f, .8f, .5f, .3f, .3f, .7f, 1, .9f, .4f, .2f, .3f, .5f, .4f, .2f, .1f, 0, 0, 0 };

        static readonly Dictionary<string, Profile> Profiles = new()
        {
            ["copper_owl"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/patron_man", "characters/worker", "characters/lady" }, Busy = Club, Dancing = true, Host = "augie" },
            ["back_room"] = new Profile { Looks = new[] { "characters/worker", "characters/patron_man", "characters/clerk" }, Busy = Club },
            // U010.5
            ["backnumber"] = new Profile { Looks = new[] { "characters/worker", "characters/patron_man", "characters/clerk", "characters/patron_woman" }, Busy = Club, Host = "bn_bar" },
            ["starchroom"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/lady", "characters/worker", "characters/patron_woman" }, Busy = Club, Dancing = true, Host = "sr_bar" },
            ["topcushion"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/lady", "characters/clerk", "characters/patron_man" }, Busy = Club, Dancing = true, Host = "tc_bar", Crowd = 14 },
            ["hothouse"] = new Profile { Looks = new[] { "characters/patron_woman", "characters/alderman", "characters/lady", "characters/patron_man" }, Busy = Club, Host = "hh_bar", Crowd = 11 },
            ["paradise"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/patron_woman", "characters/lady" }, Busy = Club, Dancing = true },
            ["bld/terrace/17"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/lady" }, Busy = Club },
            ["golden_lantern"] = new Profile { Looks = new[] { "characters/patron_man", "characters/worker", "characters/clerk", "characters/lady" }, Busy = Dining },
            ["bld/terrace/16"] = new Profile { Looks = new[] { "characters/patron_man", "characters/patron_woman", "characters/lady" }, Busy = Dining },
            ["bld/riverside/92"] = new Profile { Looks = new[] { "characters/worker", "characters/worker", "characters/clerk", "characters/lady" }, Busy = Lunch },
            ["bld/terrace/18"] = new Profile { Looks = new[] { "characters/worker", "characters/clerk", "characters/lady", "characters/patron_man" }, Busy = Lunch },
        };

        static readonly string[] Greetings = { "Evening.", "What'll it be?", "The usual?", "Evening, folks. Table by the band?", "Coats on the rack, gents." };
        static readonly string[] Partings = { "Night, Augie.", "Same time tomorrow.", "Put it on my tab." };

        public int Guests => guests.Count(g => g.Stage <= 2);
        public int Dancing => guests.Count(g => g.Stage == 2 && g.Seat.Floor);

        /// <summary>U010.5: the guest nearest a place who has sat down and is not at something, for a word across the table.</summary>
        public Person Beside(Vector2 p, float reach)
        {
            Person best = null;
            foreach (var g in guests)
                if (g.Stage == 2 && !g.Seat.Floor && !g.Body.Down && (g.Body.Pos - p).magnitude is var d && d < reach && d > 4f) { reach = d; best = g.Body; }
            return best;
        }

        public static bool Has(string roomId) => Profiles.ContainsKey(roomId);

        class Seat { public Vector2 Pos; public float Facing; public bool Taken; public bool Floor; }

        class Guest
        {
            public Person Body;
            public Seat Seat;
            public int Stage;           // 0 coming in, 1 to the seat, 2 there, 3 to the door, 4 gone
            public float Stay, Stuck, Phase;
            public int Seed;
        }

        readonly Room room;
        readonly Profile profile;
        readonly Transform parent;
        readonly List<Seat> seats = new();
        readonly List<Guest> guests = new();
        readonly Stack<Person> spare = new();
        readonly Vector2 door, inside;
        float next, clock, lastCallNight = -1;
        int count;

        public Nightlife(Room room, Transform parent)
        {
            this.room = room;
            this.parent = parent;
            profile = Profiles[room.Data.id];
            if (room.Data.doors.Length > 0)
            {
                var d = room.Data.doors.FirstOrDefault(x => !x.inner) ?? room.Data.doors[0];
                door = room.InsideOf(d, 6f);
                inside = room.InsideOf(d, 42f);
            }
            else
            {
                // U010.5: a room with no street door: they come and go by its stairs
                var f = room.Data.flights[0];
                bool foot = f.lower == room.Data.id;
                door = foot ? f.Foot - f.rise * 12f : f.Head + f.rise * 12f;
                inside = door + (foot ? -f.rise : f.rise) * 10f + (room.Data.room.center - door).normalized * 34f;
            }
            FindSeats();
        }

        /// <summary>Where a guest may sit: free stools facing the counter, chairs at tables, a dance floor before a bandstand.</summary>
        void FindSeats()
        {
            var f = room.Data.furniture;
            Vector2 Nearest(string kind, Vector2 p) => f.Where(x => x.kind.EndsWith(kind)).Select(x => x.pos).DefaultIfEmpty(p + Vector2.up * -40f).OrderBy(x => (x - p).sqrMagnitude).First();
            bool Free(Vector2 p) => room.Data.people.All(o => (o.pos - p).magnitude > 16f) && seats.All(s => (s.Pos - p).magnitude > 14f);
            foreach (var x in f)
            {
                string k = x.kind.Substring(x.kind.LastIndexOf('/') + 1);
                if (k is "stool" or "booth" or "chair" or "bench")
                {
                    if (k == "chair" && f.Any(t => t.kind.EndsWith("poker_table") && (t.pos - x.pos).magnitude < 60f)) continue;   // the game's own
                    Vector2 to = k == "chair" ? Nearest("table_club", x.pos) : Nearest("counter", x.pos);
                    if (Free(x.pos)) seats.Add(new Seat { Pos = x.pos, Facing = MapMath.Angle(to - x.pos) });
                }
                else if (k == "card_table")
                    foreach (var side in new[] { -1, 1 })
                        seats.Add(new Seat { Pos = x.pos + MapMath.Rotate(new Vector2(side * 18f * x.scale, 0), x.rot), Facing = side > 0 ? Mathf.PI : 0 });
                else if (k is "table_club" or "table")
                    foreach (var side in new[] { -1, 1 })
                    {
                        var p = x.pos + new Vector2(side * 21f, 4f);
                        if (Free(p) && room.Data.room.Contains(p)) seats.Add(new Seat { Pos = p, Facing = side > 0 ? Mathf.PI : 0 });
                    }
                else if (k == "bandstand" && profile.Dancing)
                    for (int i = 0; i < 4; i++)
                    {
                        // before the stage, or beside it where it stands against a side wall
                        bool beside = x.pos.x > room.Data.room.xMax - 70f;
                        var p = x.pos + (beside ? new Vector2(-74f - (i % 2) * 30f, -14f + (i / 2) * 34f) : new Vector2(-52f - (i % 2) * 22f, 60f + (i / 2) * 22f));
                        if (room.Data.room.Contains(p) && Free(p)) seats.Add(new Seat { Pos = p, Floor = true });
                    }
            }
        }

        float Level(float minute)
        {
            float h = Mathf.Repeat(minute / 60f, 24f);
            int a = (int)h % 24, b = (a + 1) % 24;
            return Mathf.Lerp(profile.Busy[a], profile.Busy[b], h - (int)h);
        }

        int Wanted(float minute) => Mathf.Min(profile.Crowd, Mathf.RoundToInt(Level(minute) * Mathf.Min(profile.Crowd, seats.Count(s => !s.Floor) * .8f)));

        /// <summary>Danny walks in: the room as it would be at this hour, people already in their seats.</summary>
        public void Fill()
        {
            float minute = Minute();
            int want = Wanted(minute);
            int hour = (int)(minute / 60f);
            while (guests.Count(g => g.Stage < 3) < want)
            {
                var g = Arrive(Simulation.Draw.Hash(room.Data.id, hour, count));
                if (g == null) break;
                g.Body.Place(g.Seat.Pos, g.Seat.Facing);
                Sit(g);
            }
        }

        /// <summary>Everyone gone (Danny left and the room faded): the bodies are kept for next time.</summary>
        public void Empty()
        {
            foreach (var g in guests) Away(g);
            guests.Clear();
        }

        /// <summary>A gunshot, a fight: the guests make for the door.</summary>
        public void Startle()
        {
            foreach (var g in guests)
                if (g.Stage < 3) { Up(g); g.Body.Running = true; g.Stage = 3; }
        }

        Guest Arrive(int seed)
        {
            var free = seats.Where(s => !s.Taken && !s.Floor).ToList();
            if (free.Count == 0) return null;
            var r = new System.Random(seed);
            var seat = free[r.Next(free.Count)];
            seat.Taken = true;
            string look = profile.Looks[r.Next(profile.Looks.Length)];
            string figure = Appearances.Of(look, seed);
            Person p;
            if (spare.Count > 0) { p = spare.Pop(); p.Dress(look, figure, seed, false); }
            else p = new Person(parent, "guest", look, figure, seed);
            p.Alpha = room.Alpha;
            p.Indoors = true;
            p.Solid = room.Here;
            p.Place(door, MapMath.Angle(inside - door));
            var g = new Guest { Body = p, Seat = seat, Seed = seed, Stay = 70f + (float)r.NextDouble() * 140f, Phase = (float)r.NextDouble() * 6f };
            guests.Add(g);
            count++;
            return g;
        }

        void Sit(Guest g)
        {
            g.Stage = 2;
            g.Body.Move = Vector2.zero;
            g.Body.Place(g.Seat.Pos, g.Seat.Facing);
            g.Body.Seated = !g.Seat.Floor;
            g.Body.Smoker = g.Body.MightSmoke;
        }

        void Up(Guest g)
        {
            if (g.Seat != null) { g.Seat.Taken = false; if (g.Body.Gesture == "dance") g.Body.Gesture = ""; }
            g.Body.Seated = false;
            g.Body.Smoker = false;
        }

        void Away(Guest g)
        {
            Up(g);
            g.Body.Active = false;
            g.Stage = 4;
            spare.Push(g.Body);
        }

        public void Tick(float dt)
        {
            clock += dt;
            float minute = Minute();
            int want = Wanted(minute);
            int here = guests.Count(g => g.Stage < 3);
            if (clock >= next)
            {
                next = clock + 6f + (count * 7 % 11);
                if (here < want)
                {
                    var g = Arrive(Simulation.Draw.Hash(room.Data.id, (int)minute, count));
                    if (g != null && profile.Host != null && room.People.TryGetValue(profile.Host, out var host) && host.Active && count % 3 == 0)
                        Say?.Invoke(host, Greetings[count % Greetings.Length]);
                }
                else if (here > want)
                {
                    var g = guests.Where(x => x.Stage == 2).OrderBy(x => x.Stay).FirstOrDefault();
                    if (g != null) g.Stay = 0;
                }
            }
            // last orders at the Owl
            int night = (int)((minute - 12 * 60) / (24 * 60));
            if (profile.Host != null && Mathf.Repeat(minute, 24 * 60) is > 3.5f * 60 and < 3.6f * 60 && lastCallNight != night
                && room.People.TryGetValue(profile.Host, out var bar) && bar.Active)
            {
                lastCallNight = night;
                Say?.Invoke(bar, "Last call, folks. Drink up.");
            }
            bool band = profile.Dancing && Level(minute) > .55f && (room.Data.id != "copper_owl" || room.People.TryGetValue("bird", out var bird) && bird.Active);
            for (int i = guests.Count - 1; i >= 0; i--)
            {
                var g = guests[i];
                var p = g.Body;
                p.Alpha = room.Alpha;
                p.Tick(dt);
                switch (g.Stage)
                {
                    case 0: if (Walk(g, inside, dt)) g.Stage = 1; break;
                    case 1: if (Walk(g, g.Seat.Pos, dt)) Sit(g); break;
                    case 2:
                        g.Stay -= dt;
                        Idle(g, band, dt);
                        if (g.Stay <= 0)
                        {
                            Up(g);
                            g.Stage = 3;
                            if (profile.Host == "augie" && count % 4 == 1) Say?.Invoke(p, Partings[(g.Seed & 0x7fffffff) % Partings.Length]);
                        }
                        break;
                    case 3: if (Walk(g, door, dt)) { Away(g); guests.RemoveAt(i); } break;
                }
            }
        }

        /// <summary>Straight to the point, around what is in the way; a guest stuck for long just gets there.</summary>
        bool Walk(Guest g, Vector2 to, float dt)
        {
            var p = g.Body;
            Vector2 d = to - p.Pos;
            if (d.magnitude < 6f) { p.Move = Vector2.zero; return true; }
            p.Move = d.normalized * (p.Running ? 1f : .55f);
            p.AimPoint = to;
            g.Stuck = p.Speed < 6f ? g.Stuck + dt : 0;
            if (g.Stuck > 4f) { p.Place(to, p.Facing); g.Stuck = 0; return true; }
            return false;
        }

        /// <summary>Seated: drink, talk to the one across the table, sit; on the dance floor while the band plays: dance.</summary>
        void Idle(Guest g, bool band, float dt)
        {
            var p = g.Body;
            g.Phase += dt;
            if (band && !g.Seat.Floor && p.Gesture == "" && (g.Seed & 7) == 3)
            {
                // up to dance
                var floor = seats.FirstOrDefault(s => s.Floor && !s.Taken);
                if (floor != null) { g.Seat.Taken = false; g.Seat = floor; floor.Taken = true; g.Stage = 1; p.Seated = false; return; }
            }
            if (g.Seat.Floor)
            {
                if (!band) { g.Stay = Mathf.Min(g.Stay, 1f); return; }
                p.Gesture = "dance";
                p.GestureFor = -1;
                p.AimPoint = p.Pos + MapMath.FromAngle(g.Phase * 1.3f) * 50f;
                return;
            }
            if (p.Gesture != "") return;
            int roll = Simulation.Draw.Hash(g.Seed, (int)(g.Phase / 6f)) & 0xff;
            if (roll < 60) p.Act("drink", 2.5f);
            else if (roll < 130) p.Act("talk", 3.5f);
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            foreach (var g in guests)
            {
                g.Body.Show(room.Alpha > 0);
                if (room.Alpha > 0) g.Body.Draw(city, camera, light);
            }
        }
    }
}
