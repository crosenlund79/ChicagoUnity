using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010: the people in a car, as much of them as one sees from above. In an open car they sit in their seats, the driver on
    /// the left; under a roof only an arm on the sill of a side window shows that somebody is there, and whose sleeve it is. They are their own pixel
    /// figures (the sheet's seated column), turned with the car and drawn between its paint and its windscreen.
    /// </summary>
    public class CarRiders
    {
        class Place { public Vector2 Seat; public bool Open; }

        /// <summary>Where the front seats are, in the car's own frame as the data has it (the streets' widening makes both larger): ahead of its middle, and out to the right (the left is the same the other way).</summary>
        static Place Of(string type) => type switch
        {
            "coupe" => new Place { Seat = new(-9.5f, 5.6f), Open = true },
            "sedan" or "taxi" or "police" => new Place { Seat = new(1f, 11.2f) },
            "lefty" => new Place { Seat = new(-8f, 8.4f) },
            "bakery_van" => new Place { Seat = new(12f, 14.5f) },
            "dump_truck" or "freight_truck" => new Place { Seat = new(20f, 14.8f) },
            "tow_truck" or "works_truck" => new Place { Seat = new(11f, 14.8f) },
            _ => null   // the cabriolet's four are in its picture; nobody is seen in the bus and the engines
        };
        /// <summary>A sleeve in the seated figure's cell, turned to the right: left, top, width, height.</summary>
        static readonly RectInt LeftArm = new(21, 16, 17, 5), RightArm = new(21, 33, 17, 5);
        static readonly Dictionary<(string, bool), Sprite> arms = new();

        readonly Place place;
        readonly SpriteRenderer[] seats = new SpriteRenderer[2];
        readonly string[] shown = new string[2];
        readonly string someone;

        /// <summary>How many are drawn now (the smoke run asks).</summary>
        public int Count => (shown[0] != null ? 1 : 0) + (shown[1] != null ? 1 : 0);

        public CarRiders(Transform view, VehicleData type, int seed, int order)
        {
            place = Of(type.id);
            if (place == null) return;
            someone = Appearances.Of(type.id is "coupe" && seed % 3 == 0 ? "characters/lady" : type.id is "coupe" or "sedan" ? "characters/patron_man" : "characters/worker", seed);
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Rider");
                go.transform.SetParent(view, false);
                seats[i] = go.AddComponent<SpriteRenderer>();
                seats[i].sortingOrder = order;
                seats[i].enabled = false;
            }
        }

        public void Draw(Car car, float drawn)
        {
            if (place == null) return;
            bool on = car.Driven && Visuals.Pixel && car.Damage.Stage != CarDamage.Totalled;
            // a street's car has a driver nobody has met: seen in an open one
            Show(0, !on ? null : car.Occupant != null ? car.Occupant.Appearance : place.Open ? someone : null, drawn);
            Show(1, !on ? null : car.Companion?.Appearance, drawn);
        }

        void Show(int side, string who, float drawn)
        {
            if (who != null && !Art.HasFigure(who)) who = null;
            var s = seats[side];
            if (who != shown[side])
            {
                shown[side] = who;
                s.enabled = who != null;
                if (who != null)
                {
                    s.sprite = place.Open ? Art.Frame("px/people/" + who, Visuals.People("main").cols, Visuals.People("main").rows, 9) : Arm(who, side == 0);
                    s.sharedMaterial = Art.SpriteMaterial(s.sprite);
                }
            }
            if (who == null) return;
            // a person's size stays a person's, whatever size the cars are drawn in; a little smaller, sitting low
            float k = Visuals.ArtPixel * (place.Open ? .8f : .9f) / Mathf.Max(drawn, .01f) * Map.Unit;
            s.transform.localScale = new Vector3(k, k, 1);
            s.transform.localPosition = Map.ToUnity(new Vector2(place.Seat.x, side == 0 ? -place.Seat.y : place.Seat.y) * Widening.Cars, 0);
        }

        static Sprite Arm(string who, bool left)
        {
            if (arms.TryGetValue((who, left), out var s) && s != null) return s;
            var t = Art.Texture("px/people/" + who);
            var cell = Visuals.People("main");
            var r = left ? LeftArm : RightArm;
            return arms[(who, left)] = Sprite.Create(t, new Rect(9 * cell.w + r.x, t.height - r.y - r.height, r.width, r.height), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
        }
    }
}
