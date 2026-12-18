using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
    /// <summary>
    /// Gathers thousands of flat pieces into one mesh per look and draw order, so a street costs tens of draw calls.
    /// Height above the street goes to the shader, which leans it away from the camera: nothing static is rebuilt as
    /// the view moves. Gathering may happen on any thread; Upload makes the meshes, on the main one.
    /// </summary>
    public class MeshBatch
    {
        class Part
        {
            public Look Look;
            public int Order;
            public readonly List<Vector3> V = new(), H = new();
            public readonly List<Color> C = new();
            public readonly List<Vector2> Uv = new();
            public readonly List<int> I = new();
            public void Clear() { V.Clear(); H.Clear(); C.Clear(); Uv.Clear(); I.Clear(); }
        }

        // parts lent to a street and given back once it is on the graphics card: their room is used again
        static readonly Stack<Part> spare = new();
        static readonly object gate = new();

        readonly Dictionary<(Look, int), Part> parts = new();
        readonly List<Part> waiting = new();
        /// <summary>The building the next pieces belong to (counted from 1): the shader takes its roof off when Danny is in it.</summary>
        public int Host;

        Part For(Look m, int order)
        {
            if (parts.TryGetValue((m, order), out var p)) return p;
            lock (gate) p = spare.Count > 0 ? spare.Pop() : new Part();
            p.Look = m;
            p.Order = order;
            parts[(m, order)] = p;
            waiting.Add(p);
            return p;
        }

        /// <summary>A four-cornered piece in map space; uv has v down, as the pictures are painted.</summary>
        public void Quad(Look m, int order, Vector2[] p, float[] h, Vector2[] uv, Color[] c, float moment = 0)
        {
            var part = For(m, order);
            int n = part.V.Count;
            for (int k = 0; k < 4; k++)
            {
                part.V.Add(Map.ToUnity(p[k], 0));
                part.H.Add(new Vector3(h[k] * Map.Unit, moment, Host));
                part.Uv.Add(uv == null ? Vector2.zero : new Vector2(uv[k].x, 1f - uv[k].y));
                part.C.Add(c.Length == 1 ? c[0] : c[k]);
            }
            part.I.Add(n); part.I.Add(n + 1); part.I.Add(n + 2); part.I.Add(n); part.I.Add(n + 2); part.I.Add(n + 3);
        }

        static readonly Vector2[] Corners = { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) };
        static readonly Vector2[] Full = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };

        /// <summary>A picture lying flat at a height.</summary>
        public void Sprite(Look m, int order, Vector2 pos, Vector2 size, float rot, float height, Color color, float moment = 0, Rect? uv = null)
        {
            if (uv == null) size = Art.Drawn(m.Texture, size);   // U008.5: pixel art at its own size, outline just outside
            var part = For(m, order);
            int n = part.V.Count;
            for (int k = 0; k < 4; k++)
            {
                Vector2 t = uv == null ? Full[k] : uv.Value.position + Vector2.Scale(Full[k], uv.Value.size);
                part.V.Add(Map.ToUnity(pos + Simulation.MapMath.Rotate(Vector2.Scale(Corners[k], size), rot), 0));
                part.H.Add(new Vector3(height * Map.Unit, moment, Host));
                part.Uv.Add(new Vector2(t.x, 1f - t.y));
                part.C.Add(color);
            }
            part.I.Add(n); part.I.Add(n + 1); part.I.Add(n + 2); part.I.Add(n); part.I.Add(n + 2); part.I.Add(n + 3);
        }

        /// <summary>One triangle of a ground or shadow mesh, its corners given by their place in the mesh.</summary>
        public void Triangle(Look m, int order, float[] v, float[] uv, int a, int b, int c, Color color, float[] alpha = null)
        {
            var part = For(m, order);
            Corner(a); Corner(b); Corner(c);
            void Corner(int s)
            {
                part.I.Add(part.V.Count);
                part.V.Add(new Vector3(v[s * 2] * Map.Unit, -v[s * 2 + 1] * Map.Unit, 0));
                part.H.Add(Vector3.zero);
                part.Uv.Add(uv == null ? Vector2.zero : new Vector2(uv[s * 2], 1f - uv[s * 2 + 1]));
                Color k = color;
                if (alpha != null) k.a *= alpha[s];
                part.C.Add(k);
            }
        }

        public bool Done => waiting.Count == 0;

        /// <summary>Makes the next mesh and puts it on the street.</summary>
        public MeshRenderer UploadOne(Transform parent)
        {
            var p = waiting[^1];
            waiting.RemoveAt(waiting.Count - 1);
            var material = Art.World(p.Look);
            var mesh = new Mesh { name = material.name, indexFormat = p.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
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
            var go = new GameObject(material.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = p.Order;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            p.Clear();
            lock (gate) if (spare.Count < 400) spare.Push(p);
            if (waiting.Count == 0) parts.Clear();
            return r;
        }

        public List<MeshRenderer> Build(Transform parent)
        {
            var made = new List<MeshRenderer>(waiting.Count);
            while (!Done) made.Add(UploadOne(parent));
            return made;
        }

        /// <summary>Frees what Build made: the meshes are nobody else's.</summary>
        public static void Destroy(Transform root)
        {
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Object.Destroy(f.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
