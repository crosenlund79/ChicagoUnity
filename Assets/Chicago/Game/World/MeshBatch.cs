using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
    /// <summary>
    /// Gathers the city's thousands of flat pieces into one mesh per material, draw order and 1024 px chunk,
    /// so a street costs tens of draw calls. Height above the street goes to the shader, which leans it away
    /// from the camera: nothing static is rebuilt as the view moves.
    /// </summary>
    public class MeshBatch
    {
        const float Chunk = 1024f;

        class Part
        {
            public Material Material;
            public int Order;
            public Transform Parent;
            public readonly List<Vector3> V = new();
            public readonly List<Color> C = new();
            public readonly List<Vector2> Uv = new(), H = new();
            public readonly List<int> I = new();
        }

        readonly Dictionary<(Material, int, Transform, Vector2Int), Part> parts = new();

        Part For(Material m, int order, Transform parent, Vector2 at)
        {
            var key = (m, order, parent, new Vector2Int(Mathf.FloorToInt(at.x / Chunk), Mathf.FloorToInt(at.y / Chunk)));
            if (!parts.TryGetValue(key, out var p)) parts[key] = p = new Part { Material = m, Order = order, Parent = parent };
            return p;
        }

        /// <summary>A four-cornered piece in map space; uv has v down, as the pictures are painted.</summary>
        public void Quad(Material m, int order, Transform parent, Vector2[] p, float[] h, Vector2[] uv, Color[] c, float moment = 0)
        {
            var part = For(m, order, parent, (p[0] + p[2]) * .5f);
            int n = part.V.Count;
            for (int k = 0; k < 4; k++)
            {
                part.V.Add(Map.ToUnity(p[k], 0));
                part.H.Add(new Vector2(h[k] * Map.Unit, moment));
                part.Uv.Add(uv == null ? Vector2.zero : new Vector2(uv[k].x, 1f - uv[k].y));
                part.C.Add(c.Length == 1 ? c[0] : c[k]);
            }
            part.I.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        static readonly Vector2[] Corners = { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) };
        static readonly Vector2[] Full = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };

        /// <summary>A picture lying flat at a height.</summary>
        public void Sprite(Material m, int order, Transform parent, Vector2 pos, Vector2 size, float rot, float height, Color color,
            float moment = 0, Rect? uv = null)
        {
            var p = new Vector2[4];
            var t = new Vector2[4];
            for (int k = 0; k < 4; k++)
            {
                p[k] = pos + Simulation.MapMath.Rotate(Vector2.Scale(Corners[k], size), rot);
                t[k] = uv == null ? Full[k] : uv.Value.position + Vector2.Scale(Full[k], uv.Value.size);
            }
            Quad(m, order, parent, p, new[] { height, height, height, height }, t, new[] { color }, moment);
        }

        public void Triangles(Material m, int order, Transform parent, float[] v, float[] uv, int[] index, Color color, float[] alpha = null)
        {
            int count = index?.Length ?? v.Length / 2;
            for (int t = 0; t < count; t += 3)
            {
                Part part = null;
                for (int k = 0; k < 3; k++)
                {
                    int s = index?[t + k] ?? t + k;
                    var p = new Vector2(v[s * 2], v[s * 2 + 1]);
                    part ??= For(m, order, parent, p);
                    part.I.Add(part.V.Count);
                    part.V.Add(Map.ToUnity(p, 0));
                    part.H.Add(Vector2.zero);
                    part.Uv.Add(uv == null ? Vector2.zero : new Vector2(uv[s * 2], 1f - uv[s * 2 + 1]));
                    Color c = color;
                    if (alpha != null) c.a *= alpha[s];
                    part.C.Add(c);
                }
            }
        }

        public List<MeshRenderer> Build()
        {
            var made = new List<MeshRenderer>();
            foreach (var p in parts.Values)
            {
                var mesh = new Mesh { name = p.Material.name, indexFormat = p.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(p.V);
                mesh.SetColors(p.C);
                mesh.SetUVs(0, p.Uv);
                mesh.SetUVs(1, p.H);
                mesh.SetTriangles(p.I, 0);
                // a raised piece leans out of its footprint by up to its height
                var b = mesh.bounds;
                b.Expand(6f);
                mesh.bounds = b;
                mesh.UploadMeshData(true);
                var go = new GameObject(p.Material.name);
                go.transform.SetParent(p.Parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = p.Material;
                r.sortingOrder = p.Order;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                made.Add(r);
            }
            parts.Clear();
            return made;
        }
    }
}
