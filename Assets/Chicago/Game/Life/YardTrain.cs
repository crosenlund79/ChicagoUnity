using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010: the freight train the harbor's rail cargo leaves by. Late in the afternoon the yard engine pushes four boxcars in
    /// on the third track; they stand there through the night, and a little after five in the morning, when the books say the
    /// railroad has taken its freight, it draws them away west. It only shows that traffic: Harbor does the counting.
    /// </summary>
    public class YardTrain
    {
        public const float Track = 6804f, Buffers = 2364f, End = -889f;
        const int Cars = 4;
        const float Pitch = 158f, Engine = 250f, Fast = 110f, Arrives = 16.5f, Leaves = 5.1f;
        static readonly Vector2 EngineSize = new(250, 46), CarSize = new(150, 46);
        const float Length = Cars * Pitch + Engine + 6f;

        readonly Sounds sounds;
        readonly DynamicQuads engine, cars;
        readonly BoxCollider2D[] boxes = new BoxCollider2D[Cars + 1];
        float at, was, speed, held, said;

        /// <summary>The east end of it; with all of it past the end of the rails it is away.</summary>
        public float At => at;
        public bool Away => at <= End + 1f;
        public bool Moving => Mathf.Abs(speed) > 1f;

        public YardTrain(Transform parent, Sounds sounds)
        {
            this.sounds = sounds;
            engine = new DynamicQuads(parent, "The yard engine", Art.World(new Look("props/yard_engine", Lit.Street)), Z.Order(Z.Prop, 6));
            cars = new DynamicQuads(parent, "The freight train", Art.World(new Look("props/boxcar", Lit.Street)), Z.Order(Z.Prop, 5));
            for (int i = 0; i <= Cars; i++)
            {
                boxes[i] = CityView.Box(parent, new Vector2(End, Track), i < Cars ? new Vector2(150, 44) : new Vector2(246, 42));
                boxes[i].enabled = false;
            }
            at = was = End;
        }

        static bool Due(float hour) => hour >= Arrives || hour < Leaves;

        /// <summary>A new game, a load, a night slept: where the hour has it, with nobody having seen it come.</summary>
        public void Settle(float hour) { at = was = Due(hour) ? Buffers : End; speed = held = 0; Place(); }

        /// <summary>Middle of the i-th vehicle from the east; the engine is the last, at the west end.</summary>
        float Middle(int i, float east) => i < Cars ? east - Pitch * i - CarSize.x / 2 : east - Pitch * Cars - Engine / 2;

        void Place()
        {
            for (int i = 0; i <= Cars; i++)
            {
                float x = Middle(i, at);
                bool on = x > End;
                if (boxes[i].enabled != on) boxes[i].enabled = on;
                if (on) boxes[i].transform.position = Map.ToUnity(new Vector2(x, Track), 0);
            }
        }

        public void Tick(float dt, float hour, Rect view, Vector2 ear, bool street)
        {
            was = at;
            float goal = Due(hour) ? Buffers : End - Length;
            if (Away && goal < End || Mathf.Abs(goal - at) < .5f) { speed = 0; if (goal < End) at = was = End; return; }
            int way = goal > at ? 1 : -1;
            bool near = street && (new Vector2(Mathf.Clamp(ear.x, End, Buffers), Track) - ear).magnitude < 1800f;   // anywhere along the line
            if (!near) { Settle(hour); return; }   // nobody there to see it move
            // it comes out of, and goes into, the end of the rails: not before somebody's eyes
            bool seen = view.Overlaps(new Rect(End - 300, Track - 60, 420, 120));
            if (speed == 0 && seen) return;
            if (speed == 0 && said <= 0) { said = 12; sounds.PlayAt("zone/railway_whistle", new Vector2(Middle(Cars, at), Track), -4f, 1f, 2600f, Bus.Street); }
            said -= dt;
            // a man or a car on the line: it stops for them
            float lead = way > 0 ? at : at - Length;
            var size = new Vector2(150, 40);
            bool blocked = Physics2D.OverlapBox(Map.ToUnity(new Vector2(lead + way * (size.x / 2 + 4), Track)), size * Map.Unit, 0, PhysicsLayers.CarsMask | PhysicsLayers.PeopleMask) != null;
            held = blocked ? held + dt : 0;
            float want = blocked ? 0 : way * Mathf.Min(Fast, Mathf.Sqrt(2f * 22f * Mathf.Abs(goal - at)) + 4f);
            speed = Mathf.MoveTowards(speed, want, (blocked ? 160f : 26f) * dt);
            if (blocked && held > 5f && said <= 0) { said = 9; sounds.PlayAt("zone/railway_whistle", new Vector2(Middle(Cars, at), Track), -2f, 1.05f, 2600f, Bus.Street); }
            float before = at;
            at = way > 0 ? Mathf.Min(goal, at + speed * dt) : Mathf.Max(goal, at + speed * dt);
            if (way > 0 && at >= goal - .5f) { at = goal; speed = 0; sounds.PlayAt("zone/railway_couplings", new Vector2(at, Track), -2f, 1f, 1800f, Bus.Street); }
            else if (Mathf.FloorToInt(before / 420f) != Mathf.FloorToInt(at / 420f)) sounds.PlayAt("zone/railway_couplings", new Vector2(Middle(1, at), Track), -10f, .95f, 1400f, Bus.Street);
            Place();
        }

        public void Draw(Rect view, LightField light, float lamps)
        {
            float east = Mathf.Lerp(was, at, Game.Between);
            if (!Away && Map.Grow(view, 200).Overlaps(new Rect(east - Length, Track - 30, Length, 60)))
            {
                for (int i = 0; i < Cars; i++)
                    if (Middle(i, east) > End) cars.Add(new Vector2(Middle(i, east), Track), CarSize, 0, i % 2 == 0 ? Color.white : new Color(.82f, .86f, .8f), 10);
                float x = Middle(Cars, east);
                if (x > End)
                {
                    engine.Add(new Vector2(x, Track), Art.Drawn("props/yard_engine", EngineSize), Mathf.PI, Color.white, 12);
                    if (lamps > .02f)
                    {
                        light.Add(new Vector2(x - 150, Track), 150, new Color(1f, .92f, .72f), .9f * lamps);
                        light.Add(new Vector2(x + 16, Track), 70, new Color(1f, .55f, .25f), .8f * lamps);   // the firebox, through the cab
                    }
                }
            }
            cars.Flush();
            engine.Flush();
        }
    }
}
