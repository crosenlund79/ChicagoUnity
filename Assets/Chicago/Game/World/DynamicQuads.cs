using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>One mesh of soft pictures refilled every frame: steam, smoke, sparks, lamp streaks, car lamps.</summary>
    public class DynamicQuads
    {
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly List<Vector3> v = new();
        readonly List<Color> c = new();
        readonly List<Vector2> uv = new();
        readonly List<Vector3> h = new();
        readonly List<int> index = new();

        public DynamicQuads(Transform parent, string name, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        /// <summary>A picture centred on pos (map space), size in map pixels.</summary>
        public void Add(Vector2 pos, Vector2 size, float rot, Color color, float height = 0, int host = 0)
        {
            if (color.a <= .002f) return;
            float cos = Mathf.Cos(rot), sin = Mathf.Sin(rot);
            Vector2 x = new Vector2(cos, sin) * (size.x * .5f), y = new Vector2(-sin, cos) * (size.y * .5f);
            int n = v.Count;
            Corner(pos - x - y, 0, 1);
            Corner(pos + x - y, 1, 1);
            Corner(pos + x + y, 1, 0);
            Corner(pos - x + y, 0, 0);
            for (int k = 0; k < 4; k++) { c.Add(color); h.Add(new Vector3(height * Map.Unit, 0, host)); }
            index.Add(n); index.Add(n + 1); index.Add(n + 2); index.Add(n); index.Add(n + 2); index.Add(n + 3);
        }

        void Corner(Vector2 p, float u, float t) { v.Add(Map.ToUnity(p, 0)); uv.Add(new Vector2(u, t)); }

        /// <summary>Hands this frame's pieces to the renderer and starts an empty list.</summary>
        public void Flush()
        {
            renderer.enabled = v.Count > 0;
            if (v.Count > 0)
            {
                mesh.Clear();
                mesh.SetVertices(v);
                mesh.SetColors(c);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, h);
                mesh.SetTriangles(index, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            }
            v.Clear(); c.Clear(); uv.Clear(); h.Clear(); index.Clear();
        }
    }
}
