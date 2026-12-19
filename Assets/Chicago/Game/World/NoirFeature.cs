using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Chicago
{
    /// <summary>The finished picture's last pass: selective-colour noir, rain, vignette and lightning in one go.</summary>
    public class NoirFeature : ScriptableRendererFeature
    {
        public Shader shader;
        Material material;
        NoirPass pass;
        /// <summary>U010.5: a camera the effect is not for (the smoke run draws the panels with one of its own).</summary>
        public static Camera Without;

        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/Chicago/Noir");
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new NoirPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (Without != null && data.cameraData.camera == Without) return;
            if (material == null || data.cameraData.cameraType != CameraType.Game || !Application.isPlaying) return;
            pass.Material = material;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        class NoirPass : ScriptableRenderPass
        {
            public Material Material;

            public NoirPass() => requiresIntermediateTexture = true;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                desc.name = "Chicago picture";
                desc.clearBuffer = false;
                desc.depthBufferBits = DepthBits.None;
                var target = graph.CreateTexture(desc);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, target, Material, 0), "Chicago noir");
                resources.cameraColor = target;
            }
        }
    }
}
