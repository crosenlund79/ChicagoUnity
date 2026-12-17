using System;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>U005: what is drawn on the printed map by hand: the way to go, the doors open now, and the threads from a badge moved aside to its door.</summary>
    public class MapInk : MaskableGraphic
    {
        public Action<MapInk> Paint;
        VertexHelper mesh;
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); mesh = vh; Paint?.Invoke(this); }

        public void Line(Vector2 a, Vector2 b, float width, Color32 c, float dash = 0, float gap = 0)
        {
            float length = (b - a).magnitude;
            if (length < .01f) return;
            Vector2 along = (b - a) / length, side = new Vector2(-along.y, along.x) * width * .5f;
            Rect seen = Map.Grow(rectTransform.rect, 30f);
            for (float t = 0; t < length; t += dash > 0 ? dash + gap : length)
            {
                Vector2 p = a + along * t, q = a + along * Mathf.Min(length, t + (dash > 0 ? dash : length));
                if (dash > 0 && !seen.Contains(p) && !seen.Contains(q)) continue;
                int n = mesh.currentVertCount;
                mesh.AddVert(p - side, c, Vector4.zero);
                mesh.AddVert(q - side, c, Vector4.zero);
                mesh.AddVert(q + side, c, Vector4.zero);
                mesh.AddVert(p + side, c, Vector4.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
                mesh.AddTriangle(n, n + 2, n + 3);
            }
        }

        public void Dot(Vector2 p, float radius, Color32 c)
        {
            int n = mesh.currentVertCount;
            for (int k = 0; k < 10; k++) mesh.AddVert(p + radius * new Vector2(Mathf.Cos(k * Mathf.PI / 5), Mathf.Sin(k * Mathf.PI / 5)), c, Vector4.zero);
            for (int k = 1; k < 9; k++) mesh.AddTriangle(n, n + k, n + k + 1);
        }
    }
}
