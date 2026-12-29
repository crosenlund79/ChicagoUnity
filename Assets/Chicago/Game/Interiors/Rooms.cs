using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Every room in the city one can walk into, and which of them Danny is in. A room is put together when he comes
    /// within a street's width of its door, a piece a frame, and cleared away when he is gone. What has happened in it
    /// (who fell, whose light is off) is kept here by name, not in the room.
    ///
    /// U006: a building may have floors. Each has its rooms; only the floor Danny is on is solid and shown, the ones next to
    /// it are got ready while he is in the building, and the rest are not there at all.
    /// </summary>
    public class Rooms
    {
        /// <summary>A way in from the street or from the room next door, whether or not the room stands.</summary>
        public class Place
        {
            public InteriorData Plan;
            public RoomRecord Record;
            public Room Room;
            public Vector2 Middle;
            public Collider2D Footprint;
            public List<Rect> Floor;       // every room on this floor of the building
            public bool Fills;             // the first of them: the rest of the floor is its business
            public bool Open = true;
            /// <summary>U007: closed by the police tonight (a raid).</summary>
            public bool Shut;
            /// <summary>U008: its door forced tonight (a break-in): it stays open.</summary>
            public bool Forced;
            /// <summary>U009: a warehouse or an office shut for the night (the harbor keeps hours; there is no room record to say so).</summary>
            public bool Locked;
            /// <summary>U011: what its shut door says.</summary>
            public string Says;
            /// <summary>U015: the house has closed, or is gone, or is another now (Properties): what one finds in place of its door.</summary>
            public string Boarded;
            /// <summary>U015: there is nothing solid where the house was.</summary>
            public bool Razed;
            /// <summary>On the street's level, where one can walk in.</summary>
            public bool OnStreet => Plan.level == 0;
            public bool Opens(float minute) => Boarded == null && !Shut && (Forced || !Locked && (Record == null || Record.Opens(minute)));
        }

        const float Near = 560f, Far = 1000f, Trigger = 130f;

        /// <summary>The rooms that stand now.</summary>
        public readonly List<Room> All = new();
        public readonly List<Place> Places = new();
        public Room Current { get; private set; }
        /// <summary>A room was put together: somebody must look after its people.</summary>
        public Action<Room> Made = _ => { };
        public readonly HashSet<string> Dark = new();
        /// <summary>Carried off tonight: they are not in their rooms.</summary>
        public readonly HashSet<string> Away = new();

        readonly CityView city;
        readonly Transform parent;
        readonly Dictionary<string, Place> byId = new();
        readonly Dictionary<int, List<Place>> byBuilding = new();
        readonly Dictionary<int, float> open = new();   // by building: how far it is open, all its rooms together
        readonly Dictionary<int, int> levels = new();   // the buildings where Danny is off the street's level
        readonly List<int> off = new();

        /// <summary>U006: somebody on their rounds, for whom doors open.</summary>
        public struct Walker { public int Building, Level; public Vector2 At; }
        public readonly List<Walker> Walkers = new();
        readonly Vector4[] roofs = new Vector4[4];
        static readonly int RoofsId = Shader.PropertyToID("_ChOpen");
        readonly Dictionary<string, Dictionary<string, string>> said = new();
        bool atOnce = true;
        int look;
        float minute;

        public Rooms(CityView city, Transform parent)
        {
            this.city = city;
            this.parent = new GameObject("Rooms").transform;
            this.parent.SetParent(parent, false);
            foreach (var d in city.Data.interiors) Add(d, null);
            foreach (var r in city.Data.rooms) if (r.plan != null && !string.IsNullOrEmpty(r.template)) Add(r.plan, r);
            // U007: and under the streets
            Below.Load();
            Phones.Underground();   // U010.5
            foreach (var n in Below.Networks) foreach (var d in n.rooms) Add(d, null);
            foreach (var p in Places)
                foreach (var l in p.Plan.links)
                    if (l.to == null && Below.Partner(l.id) is { } other)
                        foreach (var q in Places) foreach (var m in q.Plan.links) if (m.id == other) l.to = q.Plan.id;
        }

        /// <summary>U007: a building in the street, or one of the networks under it.</summary>
        BuildingData BuildingOf(int index) => Below.Of(index)?.Building ?? city.Data.buildings[index];

        /// <summary>U007: whether a network under the street is wanted standing (Game says: Danny is in it, or by a way in).</summary>
        public Func<int, bool> Wanted = _ => false;

        /// <summary>U007: this room's floor is got ready, a piece a frame, if it does not stand yet.</summary>
        public bool Prepare(string id)
        {
            var p = PlaceOf(id);
            if (p == null || p.Room != null) return false;
            Start(p);
            return true;
        }

        void Add(InteriorData plan, RoomRecord record)
        {
            var p = new Place { Plan = plan, Record = record, Middle = plan.room.center, Footprint = Below.Is(plan.building) ? null : city.Footprints[plan.building] };
            if (!byBuilding.TryGetValue(plan.building, out var list)) byBuilding[plan.building] = list = new List<Place>();
            foreach (var o in list) if (o.Plan.level == plan.level) { p.Floor = o.Floor; break; }
            p.Fills = p.Floor == null;
            (p.Floor ??= new List<Rect>()).Add(plan.room);
            list.Add(p);
            Places.Add(p);
            byId[plan.id] = p;
            if (record != null && !string.IsNullOrEmpty(record.id)) byId.TryAdd(record.id, p);   // U008: by its record's id as well
        }

        // ------------------------------------------------------------------ which of them stand

        public Place PlaceOf(string id) => byId.TryGetValue(id, out var p) ? p : null;

        /// <summary>This room, put together now if it does not stand yet.</summary>
        public Room Get(string id)
        {
            var p = PlaceOf(id);
            if (p != null) Whole(p);
            return p?.Room;
        }

        void Start(Place p)
        {
            if (p.Room != null) return;
            // whoever shares the floor stands too: between them they make up its walls
            foreach (var o in byBuilding[p.Plan.building])
            {
                if (o.Room != null || o.Plan.level != p.Plan.level) continue;
                o.Room = new Room(o.Plan, o.Record, BuildingOf(o.Plan.building), o.Floor, o.Fills, parent) { Dark = Dark.Contains(o.Plan.id) };
                o.Room.SetHere(o.Plan.level == LevelOf(o.Plan.building));
                o.Open = o.Opens(minute);   // U010.5: not as it was when somebody last passed
                All.Add(o.Room);
            }
            Doors(p, true);
            Physics2D.SyncTransforms();
        }

        void Whole(Place p)
        {
            Start(p);
            foreach (var o in byBuilding[p.Plan.building])
                if (o.Plan.level == p.Plan.level) while (!o.Room.Built) BuildOn(o.Room);
        }

        void BuildOn(Room r)
        {
            r.BuildOn();
            if (!r.Built) return;
            foreach (var p in r.People) p.Value.Active = !Away.Contains(p.Key);
            Made(r);
        }

        /// <summary>U010.5: locked or unlocked by the game's clock: seen to at once, whatever else is being built.</summary>
        public void Lock(Place p, bool on) { if (p.Locked == on) return; p.Locked = on; if (p.Room != null) Doors(p); }

        void Doors(Place p, bool force = false)
        {
            bool on = p.Opens(minute) || (p.Room != null && p.Room == Current);
            if (p.Open == on && !force) return;
            p.Open = on;
            Block(p.Plan.building);
        }

        /// <summary>A closed house is one solid block; an open one has walls of its own.</summary>
        void Block(int building)
        {
            bool stands = false;
            var list = byBuilding[building];
            foreach (var o in list)
            {
                if (o.Room != null && o.Open && o.Plan.level == LevelOf(building)) stands = true;
                o.Room?.Bar(!o.Open && o.OnStreet);   // U010.5
            }
            if (list[0].Footprint != null) list[0].Footprint.enabled = !stands && !list[0].Razed;
        }

        // ------------------------------------------------------------------ U006: floors

        /// <summary>The floor of a building that counts: the street's, unless Danny is on another.</summary>
        public int LevelOf(int building) => levels.TryGetValue(building, out int l) ? l : 0;
        /// <summary>The floor Danny is on (0 out of doors).</summary>
        public int Level => Current?.Data.level ?? 0;

        /// <summary>The floors of a building one can get to, from the bottom.</summary>
        public List<int> LevelsIn(int building)
        {
            var all = new List<int>();
            if (byBuilding.TryGetValue(building, out var list)) foreach (var o in list) if (!all.Contains(o.Plan.level)) all.Add(o.Plan.level);
            all.Sort();
            return all;
        }

        public static string NameOf(int level) => level switch { < -1 => "Sub-basement", -1 => "Basement", 0 => "Ground floor", 1 => "Second floor", 2 => "Third floor", 3 => "Fourth floor", _ => $"{level + 1}th floor" };

        /// <summary>Danny is on this floor of this building now.</summary>
        void SetLevel(int building, int level)
        {
            if (level == 0) levels.Remove(building);
            else levels[building] = level;
            foreach (var o in byBuilding[building]) o.Room?.SetHere(o.Plan.level == level);
            Block(building);
            Physics2D.SyncTransforms();
        }

        /// <summary>Up or down to the floor this room is on.</summary>
        public void Floor(string id)
        {
            var p = PlaceOf(id);
            if (p == null) return;
            Whole(p);
            SetLevel(p.Plan.building, p.Plan.level);
        }

        /// <summary>The room of a floor that a place is in, if it stands.</summary>
        public Room On(int building, int level, Vector2 at)
        {
            foreach (var o in byBuilding[building])
                if (o.Plan.level == level && o.Room != null && o.Room.Built && o.Room.Contains(at)) return o.Room;
            return null;
        }

        /// <summary>Some floor of this building stands.</summary>
        public bool Stands(int building)
        {
            foreach (var o in byBuilding[building]) if (o.Room != null) return true;
            return false;
        }

        /// <summary>U015: another house stands here from now on, or none: its doors say so. Danny must not be in it.</summary>
        public void Alter(int building, string boarded, bool razed)
        {
            if (!byBuilding.TryGetValue(building, out var list)) return;
            foreach (var o in list) { o.Boarded = boarded; o.Razed = razed; o.Open = o.Opens(minute); }
            if (boarded != null) Clear(list[0]);
            Block(building);
        }

        void Clear(Place p)
        {
            foreach (var o in byBuilding[p.Plan.building])
            {
                if (o.Room == null) continue;
                foreach (var who in o.Room.People) if (who.Value.Down) Away.Add(who.Key);
                All.Remove(o.Room);
                o.Room.Destroy();
                o.Room = null;
            }
            levels.Remove(p.Plan.building);
            if (p.Footprint != null) p.Footprint.enabled = !p.Razed;
        }

        /// <summary>Once a step: the rooms round Danny are got ready, a piece at a time.</summary>
        public void Attend(Vector2 danny, float minute)
        {
            this.minute = minute;
            foreach (var r in All) if (!r.Built) { BuildOn(r); return; }
            // indoors: the floors above and below, for whoever takes the stairs
            if (Current != null)
                foreach (var o in byBuilding[Current.Data.building])
                    if (o.Room == null && Mathf.Abs(o.Plan.level - Current.Data.level) <= 1) { Start(o); return; }
            // U007: and whatever is at the other end of its stairs and doors, in another building or under the street
            if (Current != null)
            {
                foreach (var f in Current.Data.flights) if (Prepare(f.lower) || Prepare(f.upper)) return;
                foreach (var l in Current.Data.links) if (l.to != null && Prepare(l.to)) return;
            }
            // twelve places of the street a step, as before U007: the tunnels' places are passed over without counting
            for (int n = 0, k = 0; n < 12 && k < Places.Count; k++)
            {
                var p = Places[look = (look + 1) % Places.Count];
                if (Below.Is(p.Plan.building))
                {
                    if (p.Room != null && !Wanted(p.Plan.building) && !Occupied(p)) { Clear(p); return; }
                    continue;
                }
                n++;
                float far = MapFar(p.Plan.building_rect, danny);
                if (p.Room == null)
                {
                    if (p.Open != p.Opens(minute)) p.Open = p.Opens(minute);
                    if (far < Near && p.Open && p.OnStreet) { Start(p); return; }
                }
                else
                {
                    Doors(p);
                    bool shut = !p.Open && far > 60f && p.Record != null;
                    if ((far > Far || shut) && !Occupied(p)) { Clear(p); return; }
                }
            }
        }

        bool Occupied(Place p)
        {
            foreach (var o in byBuilding[p.Plan.building]) if (o.Room != null && (o.Room == Current || o.Room.Alpha > 0)) return true;
            return false;
        }

        static float MapFar(Rect r, Vector2 p) => Simulation.MapMath.Distance(r, p);

        /// <summary>A night begins or a game is loaded: what stands is as it was left by nobody.</summary>
        public void Begin(IEnumerable<string> away, IEnumerable<string> dark)
        {
            for (int i = Places.Count - 1; i >= 0; i--) if (Places[i].Room != null) Clear(Places[i]);
            foreach (var p in Places) p.Forced = false;
            Current = null;
            Away.Clear();
            Dark.Clear();
            if (away != null) foreach (var a in away) Away.Add(a);
            if (dark != null) foreach (var d in dark) Dark.Add(d);
        }

        /// <summary>Everybody who was hurt or carried off is replaced by the evening.</summary>
        public void ResetPeople()
        {
            Away.Clear();
            foreach (var r in All) { r.ResetPeople(); foreach (var p in r.People.Values) p.Active = true; }
        }

        public void Switch(Room r)
        {
            r.Dark = !r.Dark;
            if (r.Dark) Dark.Add(r.Data.id);
            else Dark.Remove(r.Data.id);
        }

        // ------------------------------------------------------------------ where Danny is

        public Room At(Vector2 p)
        {
            Room by = null;
            foreach (var r in All)
            {
                if (!r.Here || !r.Contains(p, Room.Wall + 10f)) continue;
                if (r.Contains(p)) return r;
                if (by == null && !r.Barred) foreach (var d in r.Data.doors) if ((p - r.DoorCentre(d)).sqrMagnitude <= (Room.Wall + 10f) * (Room.Wall + 10f)) by = r;
            }
            return by;
        }

        /// <summary>Follows Danny in and out; true when he changed rooms.</summary>
        public bool Follow(Vector2 p, bool onFoot, bool instantly = false)
        {
            if (instantly && onFoot)
                foreach (var place in Places) if (!place.Razed && place.Plan.level == LevelOf(place.Plan.building) && place.Plan.building_rect.Contains(p)) Whole(place);
            var now = onFoot ? At(p) : null;
            // off the street's level there is nowhere else to be: in the thickness of a wall he is still where he was
            if (now == null && onFoot && Level != 0 && Current.Data.building_rect.Contains(p)) now = Current;
            atOnce |= instantly;
            if (now == Current) return false;
            Current = now;
            foreach (var r in All) { r.Inside = r == now; r.Shown = now != null && r.Network && r.Data.building == now.Data.building && r.Data.level == now.Data.level; }
            off.Clear();
            foreach (int b in levels.Keys) if (now == null || now.Data.building != b) off.Add(b);
            foreach (int b in off) SetLevel(b, 0);
            return true;
        }

        /// <summary>A door within reach. Room is null when it is shut, and Closed says what Danny finds.</summary>
        public struct Door { public Room Room; public DoorData Data; public bool Outside; public string Prompt, Closed; }

        public Door? DoorAt(Vector2 p, float reach = 24f)
        {
            foreach (var place in Places)
            {
                var plan = place.Plan;
                if (place.Razed || plan.level != LevelOf(plan.building) || !Map.Grow(plan.building_rect, Trigger).Contains(p)) continue;
                var r = place.Room;
                foreach (var d in plan.doors)
                {
                    if (d.arch) continue;
                    if ((p - Room.Outside(plan, d, 10f)).magnitude <= reach && !plan.room.Contains(p))
                    {
                        if (!place.Open) return new Door { Data = d, Outside = true, Prompt = "Try the door", Closed = place.Boarded != null ? place.Boarded : place.Shut ? "A padlock, and a notice in the window: CLOSED BY ORDER OF THE POLICE." : place.Locked && !string.IsNullOrEmpty(place.Says) ? place.Says : place.Record?.closed is { Length: > 0 } c ? c : "The door's locked." };
                        Whole(place);
                        return new Door { Room = place.Room, Data = d, Outside = true, Prompt = Say(d.inner ? "Through to " : "Enter ", plan.name) };
                    }
                    if (r == null || r != Current || (p - r.InsideOf(d, 10f)).magnitude > reach) continue;
                    var beyond = d.inner ? At(r.Outside(d, 18f)) : null;
                    return new Door { Room = r, Data = d, Prompt = beyond != null ? Say("Through to ", beyond.Data.name) : "Go out" };
                }
            }
            if (Level != 0) return null;   // the street's other doors are not up here
            foreach (var r in city.Data.rooms)
                if (string.IsNullOrEmpty(r.template) && (r.entrance - p).sqrMagnitude <= reach * reach) return new Door { Outside = true, Prompt = "Try the door", Closed = r.closed };
            foreach (var d in city.Data.locked_doors)
                if ((d.pos - p).sqrMagnitude <= reach * reach) return new Door { Outside = true, Prompt = d.prompt, Closed = d.text };
            return null;
        }

        /// <summary>Two words as one, made once.</summary>
        public string Say(string a, string b)
        {
            if (!said.TryGetValue(a, out var list)) said[a] = list = new Dictionary<string, string>();
            return list.TryGetValue(b, out var s) ? s : list[b] = a + b;
        }

        public void Tick(float dt) { foreach (var r in All) if (r.Alpha > 0) r.Tick(dt); }

        public void Draw(CityView city, CityCamera camera, LightField light, Person danny, float dt)
        {
            open.Clear();
            foreach (var r in All)
            {
                if (!r.Built) continue;
                r.Turn(dt, atOnce);
                if (r.Alpha > 0) open[r.Data.building] = Mathf.Min(1f, (open.TryGetValue(r.Data.building, out float o) ? o : 0) + r.Alpha);
            }
            foreach (var r in All) if (r.Built) r.Draw(city, camera, light, danny, dt, open.TryGetValue(r.Data.building, out float o) ? o : 0, Walkers);
            atOnce = false;
            int k = 0;
            foreach (var r in open) if (k < roofs.Length && !Below.Is(r.Key)) roofs[k++] = new Vector4(r.Key + 1, r.Value);
            while (k < roofs.Length) roofs[k++] = new Vector4(-1, 0);
            Shader.SetGlobalVectorArray(RoofsId, roofs);
        }
    }
}
