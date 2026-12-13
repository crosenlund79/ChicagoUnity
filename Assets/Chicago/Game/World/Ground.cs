using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// A coarse map of where anything solid is near, so that somebody on open pavement need not ask the physics.
    /// It only ever errs on the side of asking: a clear answer means nothing is within reach of a step.
    /// </summary>
    public static class Ground
    {
        /// <summary>The furthest anyone may step on a clear answer; most steps are short ones.</summary>
        const float Long = 13f, Short = 4f;
        const float Cell = 8f, CarCell = 64f, Reach = Person.Radius + Long + 1f, ShortReach = Person.Radius + Short + 1f;
        const byte Solid = 1, Front = 2, Close = 4;

        static Rect area;
        static int w, h, cw, ch, now;
        static byte[] marks = new byte[0];
        static int[] cars = new int[0];

        public static void Build(Rect bounds, Transform city, BuildingData[] buildings)
        {
            area = bounds;
            w = Mathf.CeilToInt(bounds.width / Cell);
            h = Mathf.CeilToInt(bounds.height / Cell);
            cw = Mathf.CeilToInt(bounds.width / CarCell);
            ch = Mathf.CeilToInt(bounds.height / CarCell);
            marks = new byte[w * h];
            cars = new int[cw * ch];
            now = 1;
            foreach (var c in city.GetComponentsInChildren<Collider2D>(true))
            {
                if (c.gameObject.layer != PhysicsLayers.World) continue;
                var b = c.bounds;
                Vector2 a = Map.FromUnity(b.min), z = Map.FromUnity(b.max);
                Block(Rect.MinMaxRect(Mathf.Min(a.x, z.x), Mathf.Min(a.y, z.y), Mathf.Max(a.x, z.x), Mathf.Max(a.y, z.y)));
            }
            foreach (var b in buildings) Block(b.rect);   // with their rooms, whose walls are not the city's
            foreach (var b in buildings) Mark(new Rect(b.rect.xMin - 14f, b.rect.yMax - 1f, b.rect.width + 28f, 27f), 0, Front);
        }

        static void Block(Rect r) { Mark(r, Reach, Solid); Mark(r, ShortReach, Close); }

        static void Mark(Rect r, float by, byte what)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - by - area.xMin) / Cell)), x1 = Mathf.Min(w - 1, Mathf.FloorToInt((r.xMax + by - area.xMin) / Cell));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - by - area.yMin) / Cell)), y1 = Mathf.Min(h - 1, Mathf.FloorToInt((r.yMax + by - area.yMin) / Cell));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) marks[y * w + x] |= what;
        }

        /// <summary>A new step: the cars are somewhere else.</summary>
        public static void ForgetCars() => now++;

        public static void MarkCar(Vector2 p, float half)
        {
            float by = half + Reach + 8f;   // it moves on before everybody has stepped
            int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - by - area.xMin) / CarCell)), x1 = Mathf.Min(cw - 1, Mathf.FloorToInt((p.x + by - area.xMin) / CarCell));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((p.y - by - area.yMin) / CarCell)), y1 = Mathf.Min(ch - 1, Mathf.FloorToInt((p.y + by - area.yMin) / CarCell));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) cars[y * cw + x] = now;
        }

        public static bool IsClear(Vector2 p, Vector2 step)
        {
            float far = step.sqrMagnitude;
            if (far > Long * Long) return false;
            float x = p.x - area.xMin, y = p.y - area.yMin;
            if (marks.Length == 0 || x < 0 || y < 0 || x >= area.width || y >= area.height) return false;
            return (marks[(int)(y / Cell) * w + (int)(x / Cell)] & (far > Short * Short ? Solid : Close)) == 0 && cars[(int)(y / CarCell) * cw + (int)(x / CarCell)] != now;
        }

        /// <summary>Might this be the strip of pavement under a wall that faces the viewer?</summary>
        public static bool ByAFront(Vector2 p)
        {
            float x = p.x - area.xMin, y = p.y - area.yMin;
            return marks.Length > 0 && x >= 0 && y >= 0 && x < area.width && y < area.height && (marks[(int)(y / Cell) * w + (int)(x / Cell)] & Front) != 0;
        }
    }
}
