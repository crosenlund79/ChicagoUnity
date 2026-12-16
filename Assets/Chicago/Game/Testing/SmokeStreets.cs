using System.Collections;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U002.5: the same four pictures of the streets, at the camera's own scale, to lay the narrow city (-narrow) beside
    /// the wide one: -smoke folder compare.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator Compare()
        {
            string tag = Widening.On ? "wide" : "narrow";
            Note($"layout: {tag}, cars x{Widening.Cars}");
            // an ordinary street: Calloway between Dorsey and Kessler, by day
            yield return View($"street_{tag}", 800, -250, 720, "clear");
            // a busy crossing: Kessler and Marlowe in the evening rush
            Stress.Cars = 50;
            yield return View($"crossing_{tag}", 1650, 600, 1080, "clear");
            Stress.Clear();
            // cars beside people: Danny at the door of his own car, the Owl's customers' cars along the kerb
            var car = game.Parked.Find(c => c.Owner == "danny");
            game.Stage(car.Pos, 1290, "clear");
            Vector2 side = car.Pos + MapMath.Rotate(new Vector2(0, -(car.Type.size.y * .5f + 14f)), car.Heading);
            Danny.Danny.Place(side, car.Heading);
            game.View.Snap(car.Pos);
            yield return Wait(2f);
            yield return Shot($"car_and_people_{tag}");
            // a crowded pavement: outside the Copper Owl, late evening
            Stress.People = 120;
            yield return View($"pavement_{tag}", 2320, 480, 1320, "clear");
            Stress.Clear();
            Note($"pavement people near: {game.Life.PeopleNear}");
        }
    }
}
