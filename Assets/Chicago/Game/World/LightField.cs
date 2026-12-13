using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago
{
    /// <summary>
    /// The street's light for the current view: the night's tint plus every lamp, beam and flash, added up in one
    /// half-size picture that all street materials multiply by. One draw call however many lights shine.
    /// A second small picture tells the noir grade where colour may live: in light, on people and cars, in blood.
    /// </summary>
    public class LightField
    {
        class Batch
        {
            public readonly Mesh Mesh = new();
            readonly List<Vector3> v = new(), uv = new();
            readonly List<Color> c = new();
            readonly List<int> i = new();

            public Batch() => Mesh.MarkDynamic();

            public void Add(Vector2 centre, Vector2 ax, Vector2 ay, Color color, float beam)
            {
                int n = v.Count;
                v.Add(centre - ax - ay); v.Add(centre + ax - ay); v.Add(centre + ax + ay); v.Add(centre - ax + ay);
                uv.Add(new Vector3(-1, -1, beam)); uv.Add(new Vector3(1, -1, beam)); uv.Add(new Vector3(1, 1, beam)); uv.Add(new Vector3(-1, 1, beam));
                for (int k = 0; k < 4; k++) c.Add(color);
                i.Add(n); i.Add(n + 1); i.Add(n + 2); i.Add(n); i.Add(n + 2); i.Add(n + 3);
            }

            public bool Upload()
            {
                Mesh.Clear();
                bool any = v.Count > 0;
                if (any)
                {
                    Mesh.SetVertices(v);
                    Mesh.SetColors(c);
                    Mesh.SetUVs(0, uv);
                    Mesh.SetTriangles(i, 0, false);
                }
                v.Clear(); uv.Clear(); c.Clear(); i.Clear();
                return any;
            }
        }

        static readonly int LightId = Shader.PropertyToID("_ChLight"), MaskId = Shader.PropertyToID("_ChMask");

        readonly Batch light = new(), mask = new();
        readonly Material material;
        readonly CommandBuffer commands = new() { name = "Chicago lights" };
        RenderTexture lightMap, maskMap;
        Rect view;

        public LightField()
        {
            material = new Material(Shader.Find("Hidden/Chicago/Light"));
            material.SetTexture("_Beam", Art.Beam);
        }

        /// <summary>Starts a frame for this part of the map.</summary>
        public void Begin(Rect mapView) => view = mapView;

        Vector2 Place(Vector2 p) => new((p.x - view.xMin) / view.width, 1f - (p.y - view.yMin) / view.height);
        Vector2 Span(Vector2 d) => new(d.x / view.width, -d.y / view.height);

        bool InView(Vector2 p, float reach) => p.x > view.xMin - reach && p.x < view.xMax + reach && p.y > view.yMin - reach && p.y < view.yMax + reach;

        public void Add(Vector2 pos, float radius, Color color, float energy)
        {
            if (energy <= .003f || !InView(pos, radius)) return;
            Vector2 c = Place(pos), x = Span(new Vector2(radius, 0)), y = Span(new Vector2(0, radius));
            light.Add(c, x, y, color * energy, 0);
            mask.Add(c, x, y, new Color(energy * .85f, 0, 0, 0), 0);
        }

        /// <summary>Twin headlamp beams, 320 px ahead of the lamps.</summary>
        public void AddBeam(Vector2 lamps, float heading, Color color, float energy)
        {
            Vector2 f = Simulation.MapMath.FromAngle(heading) * 160f, s = new Vector2(-f.y, f.x), centre = lamps + f;
            if (energy <= .003f || !InView(centre, 240f)) return;
            light.Add(Place(centre), Span(f), Span(s), color * energy, 1);
            mask.Add(Place(centre), Span(f), Span(s), new Color(energy * .85f, 0, 0, 0), 1);
        }

        /// <summary>Somebody or something that keeps part of its colour in the dark.</summary>
        public void Keep(Vector2 pos, Vector2 size, float rot, float amount = .38f)
        {
            if (!InView(pos, size.magnitude)) return;
            Vector2 x = Simulation.MapMath.Rotate(new Vector2(size.x * .7f, 0), rot), y = Simulation.MapMath.Rotate(new Vector2(0, size.y * .7f), rot);
            mask.Add(Place(pos), Span(x), Span(y), new Color(0, 0, amount, 0), 0);
        }

        public void KeepRed(Vector2 pos, float radius, float amount)
        {
            if (!InView(pos, radius)) return;
            mask.Add(Place(pos), Span(new Vector2(radius, 0)), Span(new Vector2(0, radius)), new Color(0, amount * 1.2f, 0, 0), 0);
        }

        static void Fit(ref RenderTexture rt, int w, int h, RenderTextureFormat format, string name)
        {
            if (rt != null && rt.width == w && rt.height == h && rt.IsCreated()) return;
            if (rt != null) rt.Release();
            rt = new RenderTexture(w, h, 0, format, RenderTextureReadWrite.Linear) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            rt.Create();
        }

        public void Render(Color tint, int width, int height)
        {
            Fit(ref lightMap, Mathf.Max(16, width / 2), Mathf.Max(16, height / 2), RenderTextureFormat.ARGBHalf, "Street light");
            Fit(ref maskMap, Mathf.Max(16, width / 4), Mathf.Max(16, height / 4), RenderTextureFormat.ARGB32, "Noir mask");
            commands.Clear();
            commands.SetRenderTarget(lightMap);
            commands.ClearRenderTarget(false, true, tint);
            if (light.Upload()) commands.DrawMesh(light.Mesh, Matrix4x4.identity, material, 0, 0);
            commands.SetRenderTarget(maskMap);
            commands.ClearRenderTarget(false, true, Color.clear);
            if (mask.Upload()) commands.DrawMesh(mask.Mesh, Matrix4x4.identity, material, 0, 0);
            Graphics.ExecuteCommandBuffer(commands);
            Shader.SetGlobalTexture(LightId, lightMap);
            Shader.SetGlobalTexture(MaskId, maskMap);
        }

        public void Dispose()
        {
            if (lightMap != null) lightMap.Release();
            if (maskMap != null) maskMap.Release();
            commands.Release();
        }
    }
}
