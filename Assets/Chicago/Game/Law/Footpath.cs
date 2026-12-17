using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U005: the way on foot round houses, fences and quays to somewhere near, on a grid laid over the ground between the two
    /// places. The street graph (crossing to crossing) has nothing to say when both stand by the same crossing, so a copper
    /// walked to the corner and stayed there. Looked for only when the straight way is shut, and not more than once a second a man.
    /// </summary>
    public static class Footpath
    {
        const int Side = 112;
        const float Cell = 20f;
        /// <summary>Further than this the streets lead.</summary>
        public const float Reach = 900f;

        static readonly byte[] ground = new byte[Side * Side];   // 0 not looked at, 1 free, 2 shut
        static readonly float[] cost = new float[Side * Side];
        static readonly int[] from = new int[Side * Side];
        static readonly bool[] done = new bool[Side * Side];
        static readonly List<(float f, int at)> heap = new();
        static readonly Collider2D[] one = new Collider2D[1];
        static readonly RaycastHit2D[] hit = new RaycastHit2D[1];
        static Vector2 corner;

        /// <summary>The longest search so far in milliseconds, and how many (for the smoke checks).</summary>
        public static float Longest;
        public static int Searches;

        static Vector2 At(int i) => corner + new Vector2(i % Side + .5f, i / Side + .5f) * Cell;

        static bool Free(int i)
        {
            if (ground[i] == 0) ground[i] = (byte)(Physics2D.OverlapCircle(Map.ToUnity(At(i)), (Person.Radius + 1f) * Map.Unit, Motion.Filter(PhysicsLayers.WorldMask), one) > 0 ? 2 : 1);
            return ground[i] == 1;
        }

        static int Near(Vector2 p)
        {
            Vector2 c = (p - corner) / Cell;
            int x = (int)c.x, y = (int)c.y, best = -1;
            float bestD = float.MaxValue;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= Side || ny >= Side) continue;
                    int i = ny * Side + nx;
                    float d = (At(i) - p).sqrMagnitude;
                    // not a place on the other side of a wall
                    if (d < bestD && Free(i) && Police.Sight(p, At(i))) { bestD = d; best = i; }
                }
            return best;
        }

        /// <summary>A body's width is free all the way between the two.</summary>
        public static bool Open(Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            return Physics2D.CircleCast(Map.ToUnity(a), Person.Radius * .9f * Map.Unit, ((Vector2)(Map.ToUnity(b) - Map.ToUnity(a))).normalized, Motion.Filter(PhysicsLayers.WorldMask), hit, way.magnitude * Map.Unit) == 0;
        }

        /// <summary>Fills `path` with the way; false if there is none near by.</summary>
        public static bool Find(Vector2 a, Vector2 b, List<Vector2> path)
        {
            path.Clear();
            if ((a - b).sqrMagnitude > Reach * Reach) return false;
            float began = Time.realtimeSinceStartup;
            System.Array.Clear(ground, 0, ground.Length);
            System.Array.Clear(done, 0, done.Length);
            System.Array.Fill(cost, float.MaxValue);
            heap.Clear();
            corner = (a + b) * .5f - Vector2.one * (Side * Cell * .5f);
            int start = Near(a), goal = Near(b);
            bool found = false;
            if (start >= 0 && goal >= 0)
            {
                cost[start] = 0;
                from[start] = -1;
                Push(0, start);
                Vector2 to = At(goal);
                for (int looked = 0; heap.Count > 0 && looked < 6000; looked++)
                {
                    int i = Pop();
                    if (done[i]) continue;
                    done[i] = true;
                    if (i == goal) { found = true; break; }
                    int x = i % Side, y = i / Side;
                    for (int k = 0; k < 8; k++)
                    {
                        int dx = k is 0 or 4 or 5 ? 1 : k is 1 or 6 or 7 ? -1 : 0, dy = k is 2 or 4 or 6 ? 1 : k is 3 or 5 or 7 ? -1 : 0;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Side || ny >= Side) continue;
                        int n = ny * Side + nx;
                        if (done[n] || !Free(n)) continue;
                        bool slant = dx != 0 && dy != 0;
                        if (slant && !(Free(y * Side + nx) && Free(ny * Side + x))) continue;   // not over a corner
                        float c = cost[i] + (slant ? 1.41421f : 1f);
                        if (c >= cost[n]) continue;
                        cost[n] = c;
                        from[n] = i;
                        Push(c + (At(n) - to).magnitude / Cell, n);
                    }
                }
            }
            if (found)
            {
                for (int i = goal; i >= 0; i = from[i]) path.Add(At(i));
                path.Reverse();
            }
            Searches++;
            Longest = Mathf.Max(Longest, (Time.realtimeSinceStartup - began) * 1000f);
            return found;
        }

        static void Push(float f, int at)
        {
            heap.Add((f, at));
            int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].f > heap[i].f) { (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]); i = (i - 1) / 2; }
        }

        static int Pop()
        {
            int top = heap[0].at, last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int l = i * 2 + 1, s = i;
                if (l < last && heap[l].f < heap[s].f) s = l;
                if (l + 1 < last && heap[l + 1].f < heap[s].f) s = l + 1;
                if (s == i) break;
                (heap[i], heap[s]) = (heap[s], heap[i]);
                i = s;
            }
            return top;
        }
    }
}
