using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>
    /// Pinta los ObjectOutline visibles (Render Graph de URP). Lo añade ObjectOutline a cada cámara desde
    /// RenderPipelineManager.beginCameraRendering, así que no hace falta tocar el URP Renderer.
    ///  1. Máscara: cada objeto, entero, en una textura aparte con su color, su grosor y su profundidad.
    ///  2. Composición: un triángulo a pantalla completa que, fuera de las siluetas, busca la más cercana dentro de
    ///     su grosor y la mezcla sobre la imagen, salvo donde algo está delante del objeto. Va antes del postprocesado.
    /// </summary>
    internal sealed class ObjectOutlinePass : ScriptableRenderPass, IDisposable
    {
        private const float ReferenceHeight = 1080f;

        private static readonly int MaskValueId = Shader.PropertyToID("_OutlineMaskValue");
        private static readonly int MaxWidthId = Shader.PropertyToID("_OutlineMaxWidth");
        private static readonly int PixelScaleId = Shader.PropertyToID("_OutlinePixelScale");
        private static readonly int MaskDepthId = Shader.PropertyToID("_OutlineMaskDepth");
        private static readonly int OcclusionId = Shader.PropertyToID("_OutlineOcclusion");

        private readonly Material material;
        private readonly List<ObjectOutline> shown = new List<ObjectOutline>();

        private sealed class MaskData
        {
            public readonly List<ObjectOutline> Outlines = new List<ObjectOutline>();
            public readonly List<Vector4> Values = new List<Vector4>();
            public Material Material;
        }

        private sealed class CompositeData
        {
            public TextureHandle Mask;
            public TextureHandle MaskDepth;
            public bool Occlusion;
            public Material Material;
            public float MaxWidth;
            public float PixelScale;
        }

        public ObjectOutlinePass(Shader shader)
        {
            material = CoreUtils.CreateEngineMaterial(shader);
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            profilingSampler = new ProfilingSampler("Object Outline");
            ConfigureInput(ScriptableRenderPassInput.Depth); // para no pintar el contorno encima de lo que tapa al objeto
        }

        public void Dispose() => CoreUtils.Destroy(material);

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null) return;
            float maxWidth = ObjectOutline.CollectShown(shown);
            if (shown.Count == 0) return;

            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            var desc = cameraData.cameraTargetDescriptor;
            desc.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat; // color HDR + grosor
            desc.depthStencilFormat = GraphicsFormat.None;
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;
            // Se limpia a mano en el pase: el borrado de Render Graph es a negro opaco y el alfa 0 marca "vacío".
            TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, desc, "_ObjectOutlineMask", false);
            desc.graphicsFormat = GraphicsFormat.None;
            desc.depthStencilFormat = GraphicsFormat.D32_SFloat;
            TextureHandle maskDepth = UniversalRenderer.CreateRenderGraphTexture(renderGraph, desc, "_ObjectOutlineMaskDepth", false);

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Object Outline Mask", out var data, profilingSampler))
            {
                data.Material = material;
                data.Outlines.Clear();
                data.Values.Clear();
                foreach (var outline in shown)
                {
                    Color c = outline.CurrentColor;
                    if (linear) c = c.linear;
                    data.Outlines.Add(outline);
                    data.Values.Add(new Vector4(c.r, c.g, c.b, outline.CurrentWidth / ObjectOutline.WidthScale));
                }

                builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(maskDepth, AccessFlags.Write);
                builder.AllowGlobalStateModification(true); // _OutlineMaskValue cambia por objeto
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.ClearRenderTarget(true, true, Color.clear);
                    for (int i = 0; i < d.Outlines.Count; i++)
                    {
                        if (d.Outlines[i] == null) continue;
                        ctx.cmd.SetGlobalVector(MaskValueId, d.Values[i]);
                        d.Outlines[i].DrawMask(ctx.cmd, d.Material);
                    }
                });
            }

            using (var builder = renderGraph.AddRasterRenderPass<CompositeData>("Object Outline Composite", out var data, profilingSampler))
            {
                float pixelScale = Mathf.Max(cameraData.cameraTargetDescriptor.height / ReferenceHeight, 0.25f);
                data.Mask = mask;
                data.MaskDepth = maskDepth;
                data.Occlusion = resources.cameraDepthTexture.IsValid();
                data.Material = material;
                data.PixelScale = pixelScale;
                data.MaxWidth = maxWidth * pixelScale;

                builder.UseTexture(mask, AccessFlags.Read);
                builder.UseTexture(maskDepth, AccessFlags.Read);
                if (data.Occlusion) builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (CompositeData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalFloat(MaxWidthId, d.MaxWidth);
                    ctx.cmd.SetGlobalFloat(PixelScaleId, d.PixelScale);
                    ctx.cmd.SetGlobalFloat(OcclusionId, d.Occlusion ? 1f : 0f);
                    ctx.cmd.SetGlobalTexture(MaskDepthId, d.MaskDepth);
                    Blitter.BlitTexture(ctx.cmd, d.Mask, new Vector4(1f, 1f, 0f, 0f), d.Material, 1);
                });
            }
        }
    }
}
