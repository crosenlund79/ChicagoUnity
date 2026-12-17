using System.Collections;
using System.IO;
using System.Linq;
using Chicago.Simulation;
using Newtonsoft.Json;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U005's pictures (Chicago1932.exe -smoke folder u005views): the same places in every build, to lay a change beside what was
    /// there before - pavement corners, the El and the railroad bridge, tables and people, a car over somebody, the map.
    /// </summary>
    public partial class Smoke
    {
        IEnumerator UsabilityViews()
        {
            Layout();
            // a corner in each district
            yield return Spot("corner_riverside", 1500, 440, 2160);
            yield return Spot("corner_halloran", -3650, 440, 2160);
            yield return Spot("corner_yards", 1500, 3880, 2160);
            yield return Spot("corner_market", -2800, 3880, 2160);
            yield return Spot("corner_terrace", 1500, -2650, 2160);
            // the railways
            yield return Spot("el_halloran_ave", -3500, 3520, 2160);
            yield return Spot("el_garrity", -2650, 3520, 2160);
            yield return Spot("el_west_end", -4450, 3520, 2160);
            yield return Spot("el_east_end", -1860, 3520, 2160);
            yield return Spot("el_under_night", -3300, 3400, 1260);
            yield return Spot("rail_bridge", 3300, -1200, 2160);
            yield return Spot("rail_bridge_south", 3300, -900, 2160);
            yield return Spot("rails_marlowe", 600, 600, 2160);
            // rooms
            foreach (var id in new[] { "back_room", "copper_owl", "gaming_room", "bohemia", "golden_lantern", "belvedere", "paradise" })
            {
                var room = game.Rooms.Get(id);
                game.Stage(room.InsideOf(room.Data.doors[0], 24f), 1380, "clear");
                yield return Wait(1.6f);
                yield return Shot("room_" + id);
            }
            game.Stage(DoorOf("bohemia", 30f), 1380, "clear");
            var up = game.Rooms.Get("bohemia").Data.spots.First(s => s.id == "bohemia_up").pos;
            Danny.Danny.Place(up, 0);
            yield return Wait(.5f);
            yield return Press();
            yield return Wait(1.2f);
            yield return Shot("room_bohemia_upstairs");
            // somebody down under a car
            game.Stage(Widening.Point(900, 560), 2160, "clear");
            yield return Wait(1f);
            var who = game.Life.Everyone().Where(p => p.Body.Active).OrderBy(p => (p.Body.Pos - Danny.Pos).sqrMagnitude).First().Body;
            who.Place(Danny.Pos + new Vector2(0, 90), .6f);
            who.HitByCar(new Vector2(400, 0), 400, who.Pos);
            var car = game.Parked.Find(c => c.Owner == "danny");
            car.Place(who.Pos + new Vector2(34, 4), 0);
            yield return Wait(.6f);
            yield return Shot("downed_under_car");
            // the map
            game.Stage(Widening.Point(2291, 470), 1260, "clear");
            yield return Wait(.6f);
            game.OpenMap();
            yield return Wait(.6f);
            yield return Shot("map_open");
            game.Sheet.Zoom(100f, Vector2.zero);
            yield return Wait(.4f);
            yield return Shot("map_city");
            game.Sheet.Zoom(.001f, Vector2.zero);
            yield return Wait(.4f);
            yield return Shot("map_close");
            game.CloseMap();
        }

        IEnumerator Spot(string name, float x, float y, float minute)
        {
            game.Stage(Widening.Point(x, y), minute, "clear");
            yield return Wait(1.1f);
            yield return Shot(name);
        }

        /// <summary>The city's layout as it stands (widened), for drawing the printed map from it (Tools/atlas.py).</summary>
        void Layout()
        {
            var d = game.Streets.Data;
            static float[] R(Rect r) => new[] { r.x, r.y, r.width, r.height };
            static float[] V(Vector2 p) => new[] { p.x, p.y };
            var o = new
            {
                bounds = R(d.bounds),
                districts = game.Streets.City.Districts.Select(x => new { x.id, x.name, play = R(x.play_area), bounds = R(x.bounds) }),
                streets = d.streets.Select(s => new { s.name, s.avenue, rect = R(s.rect) }),
                alleys = d.alleys.Select(a => new { a.name, rect = R(a.rect) }),
                water = d.water.Select(R), blocks = d.blocks.Select(R), junctions = d.junctions.Select(R),
                lots = d.lots.Select(l => new { l.kind, rect = R(l.rect) }),
                buildings = d.buildings.Select(b => new { rect = R(b.rect), b.storeys, b.facade, b.name, b.label, b.roof }),
                rails = d.rails.Select(l => l.Select(V)), quays = d.quays.Select(l => l.Select(V)), el = d.el_line?.Select(V),
                landmarks = d.landmarks.Select(l => new { l.label, pos = V(l.pos) }),
                props = d.props.Select(p => new { p.kind, pos = V(p.pos) }),
                interiors = d.interiors.Select(i => new { i.id, i.name, i.marker, i.building, i.level, door = i.doors.Length > 0 ? V(Room.Outside(i, i.doors[0], 0)) : null }),
                rooms = d.rooms.Select(r => new { r.id, r.name, r.kind, r.template, at = V(r.entrance) })
            };
            File.WriteAllText(Path.Combine(folder, "layout.json"), JsonConvert.SerializeObject(o));
        }
    }
}
