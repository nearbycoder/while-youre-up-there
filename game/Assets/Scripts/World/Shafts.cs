using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace WYUT
{
    /// <summary>Sunlight you can see: walks from the eye through the evening air at half size, asks the shadow map at every step whether the sun gets there, and lays the answer over the picture.</summary>
    public class Shafts : ScriptableRendererFeature
    {
        public Shader Shade; Material m; Walk pass;
        public override void Create() { pass = new Walk { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; }
        protected override void Dispose(bool d) => CoreUtils.Destroy(m);
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d) { if (d.cameraData.cameraType != CameraType.Game || !Shade) return; if (!m) m = CoreUtils.CreateEngineMaterial(Shade); pass.M = m; pass.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(pass); }
        class Walk : ScriptableRenderPass
        {
            public Material M; class Data { public Material M; public TextureHandle Src; public int Pass; } static readonly int Tex = Shader.PropertyToID("_ShaftTex"); static readonly Vector4 whole = new(1, 1, 0, 0);
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.mainShadowsTexture.IsValid() || !res.cameraDepthTexture.IsValid()) return; var d = new TextureDesc(cam.cameraTargetDescriptor.width / 2, cam.cameraTargetDescriptor.height / 2) { format = GraphicsFormat.R16G16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Shafts" }; var a = g.CreateTexture(d); d.name = "Shafts soft"; var b = g.CreateTexture(d);
                Step(g, "Shafts walk", TextureHandle.nullHandle, a, 0, res, true); Step(g, "Shafts soften", a, b, 1, res, false); Step(g, "Shafts lay", b, res.activeColorTexture, 2, res, false);
            }
            void Step(RenderGraph g, string n, TextureHandle src, TextureHandle to, int p, UniversalResourceData res, bool shadow)
            {
                using var b = g.AddRasterRenderPass<Data>(n, out var d, "Shafts.cs", 0); d.M = M; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (shadow) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, p == 2 ? AccessFlags.ReadWrite : AccessFlags.Write);
                b.SetRenderFunc((Data q, RasterGraphContext x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.M, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.M, q.Pass); });
            }
        }
    }
}
