using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U005: the way to where Danny is going - the place he picked on the map, or else the case he follows. The way runs
    /// along the streets (the same crossings the cars use), is looked up again as he goes and when he turns off it, and
    /// ends at the door.
    /// </summary>
    public class Guide
    {
        public class Target { public string Id = "", Name = ""; public float X, Y; }

        const float Every = .5f, Moved = 110f, OnFoot = 58f, ByCar = 190f;
        readonly RoadGraph roads;
        readonly List<Vector2> way = new();
        Target followed;
        Vector2 from, to;
        float due;

        public Target Chosen { get; private set; }
        public Target Now => Chosen ?? followed;
        /// <summary>The corners still to come, and the door at the end (empty when he goes nowhere).</summary>
        public IReadOnlyList<Vector2> Way => way;
        /// <summary>
        /// U010.5: where the arrow points: the place itself, as the crow flies. (It used to point at the next corner of the way
        /// and swung to another whenever the way was looked up again; the way itself is on the map.)
        /// </summary>
        public Vector2 Goal => Now is { } t ? new Vector2(t.X, t.Y) : Vector2.zero;
        /// <summary>How far it is along the streets (map px).</summary>
        public float Distance { get; private set; }
        public event Action<Target> Arrived;

        public Guide(RoadGraph roads) => this.roads = roads;

        public void Choose(string id, string name, Vector2 at) { Chosen = new Target { Id = id, Name = name, X = at.x, Y = at.y }; way.Clear(); }
        public void Clear() { Chosen = null; way.Clear(); }
        public void Restore(Target t) { Chosen = t; followed = null; way.Clear(); }

        public void Follow(string id, string name, Vector2? at)
        {
            if (at == null) { if (followed != null && Chosen == null) way.Clear(); followed = null; return; }
            if (followed != null && followed.Id == id && followed.X == at.Value.x && followed.Y == at.Value.y) return;
            followed = new Target { Id = id, Name = name ?? "", X = at.Value.x, Y = at.Value.y };
        }

        /// <summary>Looks the way up now (the map is open and time stands still).</summary>
        public void Plan(Vector2 danny)
        {
            way.Clear();
            if (Now is { } t) { from = danny; to = new Vector2(t.X, t.Y); Find(danny, to); Measure(danny); }
        }

        public void Tick(Vector2 danny, bool driving, float dt)
        {
            var t = Now;
            if (t == null) { Distance = 0; return; }
            Vector2 at = new(t.X, t.Y);
            float straight = (at - danny).magnitude;
            if (Chosen != null && straight < (driving ? ByCar : OnFoot))
            {
                Clear();
                Arrived?.Invoke(t);
                return;
            }
            due -= dt;
            if (way.Count == 0 || at != to || due <= 0 && (danny - from).sqrMagnitude > Moved * Moved)
            {
                due = Every;
                from = danny;
                to = at;
                Find(danny, at);
            }
            // a corner reached is behind him
            float reached = driving ? 230f : 130f;
            while (way.Count > 1 && (way[0] - danny).sqrMagnitude < reached * reached) way.RemoveAt(0);
            Measure(danny);
        }

        void Measure(Vector2 danny)
        {
            float d = (way[0] - danny).magnitude;
            for (int i = 1; i < way.Count; i++) d += (way[i] - way[i - 1]).magnitude;
            Distance = d;
        }

        /// <summary>The shortest way over the crossings near both ends. Going to a crossing costs its way along the streets, not the crow's.</summary>
        void Find(Vector2 a, Vector2 b)
        {
            way.Clear();
            float best = Beside(a, b) ? Blocks(a, b) : float.MaxValue;
            List<int> found = null;
            int[] starts = Near(a), ends = Near(b);
            foreach (int s in starts)
                foreach (int e in ends)
                {
                    float reach = Reach(a, roads.Nodes[s]) + Reach(b, roads.Nodes[e]);
                    if (reach >= best) continue;
                    var path = roads.Path(s, e);
                    if (path == null) continue;
                    float cost = reach;
                    for (int i = 1; i < path.Count; i++) cost += (roads.Nodes[path[i]] - roads.Nodes[path[i - 1]]).magnitude;
                    if (cost < best) { best = cost; found = path; }
                }
            if (found != null)
                for (int i = 0; i < found.Count; i++)
                {
                    Vector2 n = roads.Nodes[found[i]];
                    // only where the way turns: straight over a crossing there is nothing to point at
                    if (i > 0 && i + 1 < found.Count && Vector2.Dot((n - roads.Nodes[found[i - 1]]).normalized, (roads.Nodes[found[i + 1]] - n).normalized) > .95f) continue;
                    way.Add(n);
                }
            way.Add(b);
        }

        static float Blocks(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        /// <summary>On the same street, with nothing to go round.</summary>
        static bool Beside(Vector2 a, Vector2 b) => Mathf.Min(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) < 330f && Blocks(a, b) < 1500f;
        static float Reach(Vector2 p, Vector2 node) => Blocks(p, node) + (Mathf.Min(Mathf.Abs(p.x - node.x), Mathf.Abs(p.y - node.y)) > 330f ? 900f : 0);

        int[] Near(Vector2 p)
        {
            var into = new int[4];
            for (int k = 0; k < into.Length; k++)
            {
                int best = 0;
                float bestD = float.MaxValue;
                for (int i = 0; i < roads.Nodes.Length; i++)
                {
                    if (roads.Links(i) == 0 || Array.IndexOf(into, i, 0, k) >= 0) continue;
                    float d = Reach(p, roads.Nodes[i]);
                    if (d < bestD) { bestD = d; best = i; }
                }
                into[k] = best;
            }
            return into;
        }

        static readonly string[] Points = { "east", "south-east", "south", "south-west", "west", "north-west", "north", "north-east" };
        /// <summary>U010.5: which way that is, by the compass.</summary>
        public static string Compass(Vector2 d) => Points[((Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) / (Mathf.PI / 4f)) % 8) + 8) % 8];

        /// <summary>A quarter of a foot to the pixel, in yards as a man would say it.</summary>
        public static string Words(float px)
        {
            float yards = px / 12f;
            return yards < 15f ? "right here" : yards < 880f ? $"{Mathf.RoundToInt(yards / 10f) * 10} yards" : $"{yards / 1760f:0.0} miles";
        }
    }
}
