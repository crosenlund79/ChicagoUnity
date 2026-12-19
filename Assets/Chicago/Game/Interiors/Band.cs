using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: the people on a bandstand, seen playing: the pianist at the keys, the bass leaning into it, the drummer never
    /// still, the horns swinging up for their turn. They play as long as the room's music does and rest when it stops; who
    /// has the solo steps out half a pace and the others drop back. Horns and the bass are held, so they go with the player.
    /// </summary>
    public class Band
    {
        enum Part { Piano, Drums, Bass, Trumpet, Sax, Clarinet, Sing }
        class Player { public Person Body; public Part Part; public Vector2 Home; public float Facing, Phase, Out; public SpriteRenderer Held; }

        static readonly Dictionary<string, (string id, Part part)[]> Bands = new()
        {
            ["copper_owl"] = new[] { ("band/owl_piano", Part.Piano), ("band/owl_bass", Part.Bass), ("band/owl_trumpet", Part.Trumpet), ("bird", Part.Sing) },
            ["paradise"] = new[] { ("band/par_piano", Part.Piano), ("band/par_bass", Part.Bass), ("band/par_sax", Part.Sax), ("band/par_trumpet", Part.Trumpet), ("band/par_drums", Part.Drums) },
            ["backnumber"] = new[] { ("band/bn_piano", Part.Piano), ("band/bn_bass", Part.Bass), ("bn_band", Part.Clarinet) },
            ["starchroom"] = new[] { ("band/sr_piano", Part.Piano), ("band/sr_drums", Part.Drums), ("band/sr_bass", Part.Bass), ("sr_band", Part.Trumpet), ("band/sr_sax", Part.Sax) },
            ["topcushion"] = new[] { ("band/tc_piano", Part.Piano), ("band/tc_drums", Part.Drums), ("band/tc_bass", Part.Bass), ("tc_band", Part.Clarinet), ("band/tc_trumpet", Part.Trumpet), ("band/tc_sax", Part.Sax) },
            ["hothouse"] = new[] { ("band/hh_piano", Part.Piano), ("band/hh_bass", Part.Bass), ("band/hh_sax", Part.Sax), ("hh_band", Part.Sing) },
        };

        public static bool Has(string room) => Bands.ContainsKey(room);

        /// <summary>Is there music in this room now (set by the game: the hour, the Bird's number, a brawl).</summary>
        public static System.Func<string, bool> Playing = _ => true;

        readonly Room room;
        readonly List<Player> players = new();
        float time;
        bool on;

        public bool Going => on;
        public int Count => players.Count;

        public Band(Room room)
        {
            this.room = room;
            foreach (var (id, part) in Bands[room.Data.id])
            {
                if (!room.People.TryGetValue(id, out var body)) continue;
                var p = new Player { Body = body, Part = part, Home = body.Pos, Facing = body.Facing, Phase = players.Count * 1.7f };
                string held = part switch { Part.Bass => "interiors/upright_bass", Part.Trumpet => "interiors/trumpet", Part.Sax => "interiors/saxophone", Part.Clarinet => "interiors/clarinet", _ => null };
                if (held != null) p.Held = Art.MakeSprite(body.Root.transform, "Held", Art.Whole(held), Art.Size(held), Z.Order(Z.Actor + 1, part == Part.Bass ? 4 : 5));
                players.Add(p);
            }
        }

        public void Tick(float dt)
        {
            time += dt;
            on = Playing(room.Data.id) && !room.Dark;
            // a chorus each, in turn, for those who take one
            int turn = (int)(time / 14f), solo = -1, horns = 0;
            foreach (var p in players) if (p.Part >= Part.Trumpet) horns++;
            if (on && horns > 0) solo = turn % (horns + 1);   // and one chorus all together
            int k = 0;
            foreach (var p in players)
            {
                var b = p.Body;
                bool mine = p.Part >= Part.Trumpet && k++ == solo;
                if (b.Down || !b.Active) continue;
                p.Out = Mathf.MoveTowards(p.Out, on && mine ? 1f : 0, dt * .8f);
                if (!on) { if (b.Gesture is "keys" or "drum" or "pluck" or "blow" or "solo" or "sing") b.Act("", 0); continue; }
                string act = p.Part switch { Part.Piano => "keys", Part.Drums => "drum", Part.Bass => "pluck", Part.Sing => "sing", _ => mine ? "solo" : "blow" };
                if (p.Part == Part.Sing && b.Gesture is "talk") continue;
                if (b.Gesture != act) b.Act(act, -1);
                b.GestureFor = -1;
            }
        }

        public void Draw()
        {
            foreach (var p in players)
            {
                if (p.Held == null) continue;
                bool shown = p.Body.Active && !p.Body.Down && room.Alpha > .01f;
                p.Held.enabled = shown;
                if (!shown) continue;
                float t = time + p.Phase, facing = p.Body.Facing, swing = 0, reach = p.Part == Part.Bass ? 17f : 15f;
                if (on) swing = p.Part == Part.Bass ? Mathf.Sin(t * 4.4f) * .06f : Mathf.Sin(t * (2.2f + p.Out)) * (.12f + .22f * p.Out);
                else if (p.Part != Part.Bass) { swing = 1.1f; reach = 10f; }   // lowered
                Vector2 at = p.Body.DrawnPos + Simulation.MapMath.FromAngle(facing + swing * .5f) * (reach + 2f * p.Out);
                p.Held.transform.SetPositionAndRotation(Map.ToUnity(at, 0), Map.Rotation(facing + swing));
                p.Held.color = new Color(1, 1, 1, room.Alpha);
            }
        }
    }
}
