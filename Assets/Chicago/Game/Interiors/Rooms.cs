using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Every room in the city one can walk into, and which of them Danny is in. A room is put together when he comes
    /// within a street's width of its door, a piece a frame, and cleared away when he is gone. What has happened in it
    /// (who fell, whose light is off) is kept here by name, not in the room.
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
            public List<Rect> Shared;      // every room on this floor of the building, for the first of them
            public bool Open = true;
            public bool Upstairs => Plan.level > 0;
            public bool Opens(float minute) => Record == null || Record.Opens(minute);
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
        readonly Dictionary<int, Room> open = new();   // by building: the room of it that is furthest open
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
        }

        void Add(InteriorData plan, RoomRecord record)
        {
            var p = new Place { Plan = plan, Record = record, Middle = plan.room.center, Footprint = city.Footprints[plan.building] };
            if (!byBuilding.TryGetValue(plan.building, out var list)) byBuilding[plan.building] = list = new List<Place>();
            if (plan.level == 0)
            {
                if (list.Count == 0) p.Shared = new List<Rect>();
                (p.Shared ?? list[0].Shared).Add(plan.room);
            }
            else p.Shared = new List<Rect> { plan.room };
            list.Add(p);
            Places.Add(p);
            byId[plan.id] = p;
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
            // whoever shares the building stands too: between them they make up its walls
            foreach (var o in byBuilding[p.Plan.building])
            {
                if (o.Room != null) continue;
                o.Room = new Room(o.Plan, o.Record, city.Data.buildings[o.Plan.building], o.Shared, parent) { Dark = Dark.Contains(o.Plan.id) };
                o.Room.SetHere(!o.Upstairs);
                All.Add(o.Room);
            }
            Doors(p, true);
            Physics2D.SyncTransforms();
        }

        void Whole(Place p)
        {
            Start(p);
            foreach (var o in byBuilding[p.Plan.building])
                while (!o.Room.Built) BuildOn(o.Room);
        }

        void BuildOn(Room r)
        {
            r.BuildOn();
            if (!r.Built) return;
            foreach (var p in r.People) p.Value.Active = !Away.Contains(p.Key);
            Made(r);
        }

        void Doors(Place p, bool force = false)
        {
            bool on = p.Opens(minute) || (p.Room != null && p.Room == Current);
            if (p.Open == on && !force) return;
            p.Open = on;
            // a closed house is one solid block; an open one has walls of its own
            p.Footprint.enabled = !on || p.Room == null;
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
            p.Footprint.enabled = true;
        }

        /// <summary>Once a step: the rooms round Danny are got ready, a piece at a time.</summary>
        public void Attend(Vector2 danny, float minute)
        {
            this.minute = minute;
            foreach (var r in All) if (!r.Built) { BuildOn(r); return; }
            for (int n = 0; n < 12; n++)
            {
                var p = Places[look = (look + 1) % Places.Count];
                float far = MapFar(p.Plan.building_rect, danny);
                if (p.Room == null)
                {
                    if (p.Open != p.Opens(minute)) p.Open = p.Opens(minute);
                    if (far < Near && p.Open && !p.Upstairs) { Start(p); return; }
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
            foreach (var r in All)
            {
                if (!r.Here || !r.Contains(p, Room.Wall + 10f)) continue;
                if (r.Contains(p)) return r;
                foreach (var d in r.Data.doors) if ((p - r.DoorCentre(d)).sqrMagnitude <= (Room.Wall + 10f) * (Room.Wall + 10f)) return r;
            }
            return null;
        }

        /// <summary>Follows Danny in and out; true when he changed rooms.</summary>
        public bool Follow(Vector2 p, bool onFoot, bool instantly = false)
        {
            if (instantly && onFoot)
                foreach (var place in Places) if (!place.Upstairs && place.Plan.building_rect.Contains(p)) Whole(place);
            var now = onFoot ? At(p) : null;
            atOnce |= instantly;
            if (now == Current) return false;
            Current = now;
            foreach (var r in All) r.Inside = r == now;
            if (now == null) foreach (var place in Places) if (place.Upstairs && place.Room != null && place.Room.Here) Floor(place.Plan.id, false);
            return true;
        }

        /// <summary>Up or down the stairs of a building with two floors.</summary>
        public void Floor(string upstairs, bool up)
        {
            var p = PlaceOf(upstairs);
            if (p == null) return;
            Whole(p);
            foreach (var o in byBuilding[p.Plan.building]) o.Room.SetHere(o.Upstairs == up);
        }

        /// <summary>A door within reach. Room is null when it is shut, and Closed says what Danny finds.</summary>
        public struct Door { public Room Room; public DoorData Data; public bool Outside; public string Prompt, Closed; }

        public Door? DoorAt(Vector2 p, float reach = 24f)
        {
            foreach (var place in Places)
            {
                var plan = place.Plan;
                if (place.Upstairs || !Map.Grow(plan.building_rect, Trigger).Contains(p)) continue;
                var r = place.Room;
                foreach (var d in plan.doors)
                {
                    if ((p - Room.Outside(plan, d, 10f)).magnitude <= reach && !plan.room.Contains(p))
                    {
                        if (!place.Open) return new Door { Data = d, Outside = true, Prompt = "Try the door", Closed = place.Record.closed is { Length: > 0 } c ? c : "The door's locked." };
                        Whole(place);
                        return new Door { Room = place.Room, Data = d, Outside = true, Prompt = Say(d.inner ? "Through to " : "Enter ", plan.name) };
                    }
                    if (r == null || r != Current || (p - r.InsideOf(d, 10f)).magnitude > reach) continue;
                    var beyond = d.inner ? At(r.Outside(d, 18f)) : null;
                    return new Door { Room = r, Data = d, Prompt = beyond != null ? Say("Through to ", beyond.Data.name) : "Go out" };
                }
            }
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
                r.Draw(city, camera, light, danny, dt, atOnce);
                if (r.Alpha > 0 && (!open.TryGetValue(r.Data.building, out var o) || r.Alpha > o.Alpha)) open[r.Data.building] = r;
            }
            atOnce = false;
            int k = 0;
            foreach (var r in open) if (k < roofs.Length) roofs[k++] = new Vector4(r.Key + 1, r.Value.Alpha);
            while (k < roofs.Length) roofs[k++] = new Vector4(-1, 0);
            Shader.SetGlobalVectorArray(RoofsId, roofs);
        }
    }
}
