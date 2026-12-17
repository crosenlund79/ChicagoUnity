using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>The two who do business on the pavement before their own door: Dutch of the night lunch and Mr. Feeney of the Bijou.</summary>
    public class Contacts
    {
        const float Reach = 44f, Facing = Mathf.PI * .5f, Seen = 1400f;
        static readonly (string id, string look, Vector2 at)[] Who =
        {
            ("dutch", "characters/dutch", Widening.Point(1315, 3889)), ("feeney", "characters/feeney", Widening.Point(-1985, 455))
        };

        public static Vector2 PlaceOf(string id) { foreach (var w in Who) if (w.id == id) return w.at; return Vector2.zero; }

        public readonly List<Person> People = new();

        public Contacts(Transform parent)
        {
            foreach (var (id, look, at) in Who)
            {
                var p = new Person(parent, id, look, Appearances.Pick(look, id, 1932), 1932);
                p.Place(at, Facing);
                People.Add(p);
            }
        }

        public void Reset(ICollection<string> away)
        {
            for (int i = 0; i < People.Count; i++)
            {
                var p = People[i];
                p.Active = !away.Contains(p.Id);
                if (!p.Active) continue;
                p.Revive();
                p.Place(Who[i].at, Facing);
            }
        }

        public Person Near(Vector2 p)
        {
            foreach (var w in People) if (w.Active && !w.Down && (w.Pos - p).sqrMagnitude < Reach * Reach) return w;
            return null;
        }

        public void Tick(float dt, Vector2 danny, string talking)
        {
            foreach (var p in People)
            {
                if ((p.Pos - danny).sqrMagnitude > Seen * Seen) continue;
                p.AimPoint = p.Id == talking ? danny : p.Pos + new Vector2(0, 50);
                p.Tick(dt);
            }
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            Rect near = Map.Grow(camera.View, 80f);
            foreach (var p in People)
            {
                bool seen = p.Active && near.Contains(p.Pos);
                p.Show(seen);
                if (seen) p.Draw(city, camera, light);
            }
        }
    }
}
