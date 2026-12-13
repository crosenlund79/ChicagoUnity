using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>The rooms of the ward one can walk into, and which of them Danny is in.</summary>
    public class Rooms
    {
        /// <summary>Open in this milestone. The others stay shut until their own stories arrive.</summary>
        static readonly HashSet<string> Open = new() { "copper_owl", "barber_shop", "grocery", "hardware", "home", "eddie", "hardware_back", "eddies_back" };

        public readonly List<Room> All = new();
        public Room Current { get; private set; }
        readonly Dictionary<int, Room> open = new();   // by building: the room of it that is furthest open
        readonly Dictionary<string, Dictionary<string, string>> said = new();
        bool atOnce = true;

        public Rooms(CityView city, Transform parent)
        {
            foreach (var d in city.Data.interiors)
                if (IsOpen(d)) All.Add(new Room(d, city, parent));
                else CityView.Box(parent, d.building_rect.center, d.building_rect.size);
        }

        static bool IsOpen(InteriorData d)
        {
            if (Open.Contains(d.id) || d.is_home) return true;
            foreach (var s in d.spots) if (s.id == "eddie") return true;
            return false;
        }

        public Room Get(string id) => All.Find(r => r.Data.id == id);

        public Room At(Vector2 p)
        {
            foreach (var r in All)
            {
                if (r.Contains(p)) return r;
                foreach (var d in r.Data.doors) if ((p - r.DoorCentre(d)).magnitude <= Room.Wall + 10f) return r;
            }
            return null;
        }

        /// <summary>Follows Danny in and out; true when he changed rooms.</summary>
        public bool Follow(Vector2 p, bool onFoot, bool instantly = false)
        {
            var now = onFoot ? At(p) : null;
            atOnce |= instantly;
            if (now == Current) return false;
            Current = now;
            foreach (var r in All) r.Inside = r == now;
            return true;
        }

        public struct Door { public Room Room; public DoorData Data; public bool Outside; public string Prompt; }

        public Door? DoorAt(Vector2 p, float reach = 24f)
        {
            foreach (var r in All)
                foreach (var d in r.Data.doors)
                {
                    if ((p - r.Outside(d, 10f)).magnitude <= reach && !r.Contains(p))
                        return new Door { Room = r, Data = d, Outside = true, Prompt = Say(d.inner ? "Through to " : "Enter ", r.Data.name) };
                    if (r != Current || (p - r.InsideOf(d, 10f)).magnitude > reach) continue;
                    var beyond = d.inner ? At(r.Outside(d, 18f)) : null;
                    if (d.inner && beyond == null) continue;   // the room behind it is not open yet
                    return new Door { Room = r, Data = d, Prompt = beyond != null ? Say("Through to ", beyond.Data.name) : "Go out" };
                }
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
                r.Draw(city, camera, light, danny, dt, atOnce);
                if (!open.TryGetValue(r.Data.building, out var o) || r.Alpha > o.Alpha) open[r.Data.building] = r;
            }
            atOnce = false;
            foreach (var r in open.Values) r.OpenHost(r.Alpha);
        }

        public void ResetPeople() { foreach (var r in All) r.ResetPeople(); }
    }
}
