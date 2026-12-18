using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: now and then, late on a dry night, a touring cabriolet with its top down comes through: two young men and two
    /// girls in it (all four in the picture), the radio going, laughing, calling out to the street, singing a bit. It comes
    /// from a crossing out of sight, goes past where Danny is and on, and is gone the same way. Never in the rain, never by
    /// day, never more than one, and not often. If it hits something hard enough to stop it, it is a wreck like any other and
    /// the four of them have run off giggling before anybody sees.
    /// </summary>
    public partial class Game
    {
        internal class Joyride
        {
            public Car Car;
            public TrafficDriver Route;
            public int End, Last;
            public float T, Shout, Laugh, Stuck;
            public Vector2 Was;
            public Person Voice;
            public AudioSource Radio;
            public string Station;
        }

        internal Joyride joyride;
        float joyDue = 120f;
        readonly System.Random joyRng = new(1927);
        readonly List<Obstacle> joyAhead = new();

        static readonly string[] JoyLines =
        {
            "Whoo-hoo!", "Step on it, Freddie!", "Ain't we got fun!", "Hey, handsome! Wanna come along?", "Faster! Faster!", "Toot toot, out of the way!",
            "Yes sir, that's my baby!", "Where's the party?", "Mind the cops, Freddie!", "Bye-bye, blackbird!", "Evening, officer! Ha!", "Down the lakeshore!"
        };

        void EndJoyride()
        {
            if (joyride == null) return;
            if (joyride.Radio != null) { joyride.Radio.Stop(); Object.Destroy(joyride.Radio.gameObject); }
            joyride.Voice?.Destroy();
            var c = joyride.Car;
            if (Life.Extra.Remove(c)) { Life.Flow.Changed = true; c.Destroy(); }
            joyride = null;
        }

        void BeginJoyride() { EndJoyride(); joyDue = 90f + (float)joyRng.NextDouble() * 120f; }

        static bool JoyHour(float hour) => hour >= 21f || hour < 3.5f;

        void TickJoyride(float dt, bool playing)
        {
            if (joyride != null) { Ride(joyride, dt); return; }
            if (!playing || Rackets == null || (Rooms.Current != null && Rooms.Current.Data.level < 0)) return;
            if ((joyDue -= dt) > 0) return;
            joyDue = 70f + (float)joyRng.NextDouble() * 140f;
            if (!JoyHour(Clock.Hour) || Weather.RainStrength > .02f || Weather.Rain > .02f || joyRng.NextDouble() > .4) return;
            StartJoyride();
        }

        internal void StartJoyride()
        {
            var roads = Crews.Roads;
            Rect seen = Map.Grow(View.View, 140f);
            // a crossing about a thousand px off and out of sight, from which the streets lead to him (the nearest few are tried)
            var starts = new List<(float cost, int node)>();
            for (int i = 0; i < roads.Nodes.Length; i++)
            {
                if (roads.Links(i) == 0 || seen.Contains(roads.Nodes[i])) continue;
                starts.Add((Mathf.Abs((roads.Nodes[i] - Player.Pos).magnitude - 1000f) + (float)joyRng.NextDouble() * 300f, i));
            }
            starts.Sort((a, b) => a.cost.CompareTo(b.cost));
            int goal = roads.Nearest(Player.Pos);
            List<int> path = null;
            for (int k = 0; k < starts.Count && k < 10 && (path == null || path.Count < 2); k++) path = roads.Path(starts[k].node, goal);
            if (path == null || path.Count < 2) return;
            for (int k = 0; k < 6; k++) path.Add(roads.Onward(path[path.Count - 2], path[path.Count - 1], joyRng));
            Vector2 d0 = (roads.Nodes[path[1]] - roads.Nodes[path[0]]).normalized;
            Vector2 at = roads.Nodes[path[0]] + d0 * 70f + RoadGraph.Right(d0) * roads.LaneOf(path[0], path[1]);
            if (!vehicles.TryGetValue("cabriolet", out var type)) return;
            var car = new Car(worksParent, type, joyRng.Next(2), at, MapMath.Angle(d0), "joyride");
            Life.Flow.Made(car);
            car.Driven = true;
            car.Model.Velocity = d0 * 120f;
            Life.Extra.Add(car);
            Life.Flow.Changed = true;
            var j = new Joyride { Car = car, Was = at, Shout = 2f, Laugh = 1f };
            j.Route = new TrafficDriver(roads.Lanes(at, path), 0);
            j.End = j.Route.Route.Length - 1;
            j.Last = path[path.Count - 1];
            // somebody to speak for the four of them (not drawn: they are in the car's picture)
            j.Voice = new Person(worksParent, "joyriders", "characters/patron_man", Appearances.Pick("characters/patron_man", null, 1927), 1927) { Solid = false };
            j.Voice.Place(at, 0);
            j.Station = "zone/radio_playing_" + (1 + joyRng.Next(4));
            j.Radio = sounds.Placed(j.Station);
            j.Radio.pitch = 1.04f;
            joyride = j;
        }

        void Ride(Joyride j, float dt)
        {
            var car = j.Car;
            j.T += dt;
            Rect seen = Map.Grow(View.View, 140f);
            bool inSight = seen.Contains(car.Pos);
            // crashed hard: a wreck like any other; the four of them are off down an alley
            if (car.Damage.EngineDead || !car.Active)
            {
                if (inSight && car.Active) hud.Notice("Four kids pile out of the cabriolet, laughing and shrieking, and run for it.");
                car.Driven = false;
                car.Release();
                Life.Extra.Remove(car);
                if (car.Active) Life.Wreck(car);
                if (j.Radio != null) { j.Radio.Stop(); Object.Destroy(j.Radio.gameObject); }
                j.Voice.Destroy();
                joyride = null;
                return;
            }
            Life.Obstacles(car.Pos, car.Heading, car.Model.ForwardSpeed, joyAhead);
            j.Route.Decide(car.Pos, car.Heading, car.Model.ForwardSpeed, joyAhead, car, false, out car.Steer, out car.Throttle, out car.Brake);
            // the end of the road they had in mind: on again while anybody can see them, gone when nobody can
            if (j.Route.Next >= j.End)
            {
                if (!inSight) { EndJoyride(); return; }
                var roads = Crews.Roads;
                int a = roads.Nearest(car.Pos);
                var path = new List<int> { a };
                for (int k = 0; k < 4; k++) path.Add(roads.Onward(path.Count > 1 ? path[path.Count - 2] : j.Last, path[path.Count - 1], joyRng));
                j.Route = new TrafficDriver(roads.Lanes(car.Pos, path), 0);
                j.End = j.Route.Route.Length - 1;
                j.Last = path[path.Count - 1];
            }
            if ((car.Pos - j.Was).sqrMagnitude > 25f * 25f) { j.Was = car.Pos; j.Stuck = 0; }
            else if ((j.Stuck += dt) > 12f && !inSight) { EndJoyride(); return; }
            // the noise of them
            j.Voice.Place(car.Pos, car.Heading);
            j.Voice.Tick(dt);
            if (j.Radio != null)
            {
                j.Radio.transform.position = Map.ToUnity(car.Pos, 0);
                j.Radio.maxDistance = 700f * Map.Unit;
                sounds.Keep(j.Radio, j.Station, (car.Pos - Player.Pos).magnitude < 900f ? -7f : -80f, Bus.Effects);
            }
            if ((j.Laugh -= dt) <= 0)
            {
                j.Laugh = 2.5f + (float)joyRng.NextDouble() * 4f;
                sounds.PlayAt(joyRng.Next(3) == 0 ? "gaming/laugh" : "zone/nightlife_laugh", car.Pos, -3f, .95f + (float)joyRng.NextDouble() * .25f, 900f);
            }
            if ((j.Shout -= dt) <= 0 && inSight)
            {
                j.Shout = 5f + (float)joyRng.NextDouble() * 5f;
                hud.Say(j.Voice, JoyLines[joyRng.Next(JoyLines.Length)]);
                foreach (var w in Life.Everyone())
                    if (w.Body.Active && !w.Body.Down && (w.Body.Pos - car.Pos).magnitude < 260f) w.Body.Glance(car.Pos, 2.5f);
            }
        }
    }
}
