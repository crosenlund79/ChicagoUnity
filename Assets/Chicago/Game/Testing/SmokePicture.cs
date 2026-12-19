using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// U010.5: pictures of a run without a display (-batchmode, as on a locked machine): the game's camera draws into a
    /// texture, a second camera draws the panels over it, and that is written out. Nothing of it exists in an ordinary run.
    /// </summary>
    public partial class Smoke
    {
        static Vector2Int size = new(1600, 900);
        RenderTexture world, whole;
        Camera pane;
        RawImage under;

        void Easel()
        {
            var main = game.View.Camera;
            if (world == null || world.width != size.x || world.height != size.y)
            {
                main.targetTexture = null;
                if (pane != null) pane.targetTexture = null;
                if (world != null) { world.Release(); whole.Release(); }
                world = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                whole = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                if (pane == null)
                {
                    pane = new GameObject("Smoke pane").AddComponent<Camera>();
                    pane.transform.position = new Vector3(900000, 900000, 0);
                    pane.orthographic = true;
                    pane.orthographicSize = 5;
                    pane.clearFlags = CameraClearFlags.SolidColor;
                    pane.backgroundColor = Color.black;
                    pane.depth = main.depth + 10;
                    NoirFeature.Without = pane;
                    var back = new GameObject("Smoke picture").AddComponent<Canvas>();
                    back.sortingOrder = -30000;
                    under = new GameObject("World", typeof(RectTransform)).AddComponent<RawImage>();
                    under.transform.SetParent(back.transform, false);
                    under.rectTransform.anchorMin = Vector2.zero; under.rectTransform.anchorMax = Vector2.one; under.rectTransform.sizeDelta = Vector2.zero;
                }
                main.targetTexture = world;
                pane.targetTexture = whole;
                under.texture = world;
            }
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace || c.worldCamera == pane) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = pane;
                c.planeDistance = 10;
            }
        }

        IEnumerator Picture(string name)
        {
            Easel();
            for (int i = 0; i < 4; i++) yield return null;
            // the letters as they are in the font's picture now: it is made anew when a page asks for more of them
            for (int i = 0; i < 2; i++)
            {
                foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Exclude)) text.SetAllDirty();
                Canvas.ForceUpdateCanvases();
            }
            game.View.Camera.Render();   // no frame is drawn by itself without a display
            pane.Render();
            var was = RenderTexture.active;
            RenderTexture.active = whole;
            var t = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            t.Apply();
            RenderTexture.active = was;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
