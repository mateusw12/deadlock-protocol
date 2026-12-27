using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Render
{
    /// <summary>Fumaça volumosa, sol na poeira, halo das luzes de efeito, água na lente, visor noturno e cegueira. Não custa nada quando não há o que desenhar.</summary>
    [DisallowMultipleRendererFeature("Deadlock Volumetrics")]
    public sealed class DeadlockFeature : ScriptableRendererFeature
    {
        [Tooltip("Divisor da resolução da marcha")] [Range(1, 4)] public int Divisor = 2;
        [Tooltip("Sol na poeira do ar")] public bool Air = true;
        public Shader Shader;
        [Tooltip("Ruído 64³ da fumaça e da poeira: cloud3d")] public Texture3D Cloud;
        private static readonly int CloudId = UnityEngine.Shader.PropertyToID("_DL_Cloud3D"), FrameId = UnityEngine.Shader.PropertyToID("_DL_Frame");
        private Material mat;
        private MarchPass march;
        private BlindPass blind;
        private LensPass lens;
        private NightPass night;
        private NightOverPass nightOver;

        public override void Create()
        {
            if (Shader == null) Shader = Shader.Find("Hidden/Deadlock/Volumetrics");
            CoreUtils.Destroy(mat);
            mat = Shader != null ? CoreUtils.CreateEngineMaterial(Shader) : null;
            march = new MarchPass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents };
            blind?.Dispose();
            night = new NightPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true };
            nightOver = new NightOverPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
            // A lente lê a cor: precisa de textura intermediária, não do backbuffer. Entra antes da cegueira.
            lens = new LensPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };
            // Depois da acumulação temporal: antes dela, o branco que some a cada quadro vira degrau.
            blind = new BlindPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var type = data.cameraData.cameraType;
            if (mat == null || (type != CameraType.Game && type != CameraType.SceneView) || data.cameraData.renderType == CameraRenderType.Overlay) return;
            FxLights.Upload();
            UnityEngine.Shader.SetGlobalFloat(FrameId, Temporal(data.cameraData.antialiasing) ? 1 + (Time.frameCount & 31) : 0);
            bool air = Application.isPlaying ? RenderQuality.Weather.Air : Air;
            if (Cloud != null && Volumetrics.Wanted(air))
            {
                Volumetrics.Upload(data.cameraData.camera.transform.position);
                UnityEngine.Shader.SetGlobalTexture(CloudId, Cloud);
                march.Setup(mat, Divisor, air);
                march.ConfigureInput(ScriptableRenderPassInput.Depth);
                renderer.EnqueuePass(march);
            }
            if (type == CameraType.Game && NightSight.Amplifying) { night.Setup(mat); renderer.EnqueuePass(night); }
            if (type == CameraType.Game && NightSight.Covering) { nightOver.Setup(mat); renderer.EnqueuePass(nightOver); }
            if (type == CameraType.Game && LensWater.Active) { lens.Setup(mat); renderer.EnqueuePass(lens); }
            if (type == CameraType.Game && ScreenBlind.Active) { blind.Setup(mat); renderer.EnqueuePass(blind); }
        }

        private static bool Temporal(AntialiasingMode aa) => aa == AntialiasingMode.TemporalAntiAliasing || (UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.upscalingFilter == UpscalingFilterSelection.STP);

        protected override void Dispose(bool disposing) { blind?.Dispose(); CoreUtils.Destroy(mat); mat = null; }

        private sealed class MarchPass : ScriptableRenderPass
        {
            private static readonly int VolTex = UnityEngine.Shader.PropertyToID("_VolTex"), VolSize = UnityEngine.Shader.PropertyToID("_VolSize"), AirId = UnityEngine.Shader.PropertyToID("_DL_Air");
            private Material mat; private int div; private bool air;
            private sealed class Data { public Material Mat; public TextureHandle Src; public Vector4 Size, Air; }
            public void Setup(Material m, int d, bool a) { mat = m; div = d; air = a; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var cam = frame.Get<UniversalCameraData>();
                var d = cam.cameraTargetDescriptor;
                int w = Mathf.Max(1, d.width / div), h = Mathf.Max(1, d.height / div);
                var desc = new TextureDesc(w, h) { name = "_DeadlockVolume", format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, clearBuffer = false, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var vol = graph.CreateTexture(desc);
                bool moving = Temporal(cam.antialiasing);
                using (var b = graph.AddRasterRenderPass<Data>("Deadlock Volume", out var data))
                {
                    data.Mat = mat; data.Air = Volumetrics.Air(air, moving);
                    b.UseTexture(res.cameraDepthTexture);
                    if (res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture);
                    b.SetRenderAttachment(vol, 0, AccessFlags.WriteAll);
                    b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetVector(AirId, p.Air); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 0, MeshTopology.Triangles, 3); });
                }
                using (var b = graph.AddRasterRenderPass<Data>("Deadlock Volume Composite", out var data))
                {
                    data.Mat = mat; data.Src = vol; data.Size = new Vector4(w, h, 1f / w, 1f / h);
                    b.UseTexture(vol); b.UseTexture(res.cameraDepthTexture);
                    b.SetRenderAttachment(res.activeColorTexture, 0);
                    b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetTexture(VolTex, p.Src); p.Mat.SetVector(VolSize, p.Size); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 1, MeshTopology.Triangles, 3); });
                }
            }
        }

        private sealed class LensPass : ScriptableRenderPass
        {
            private static readonly int LensSrc = UnityEngine.Shader.PropertyToID("_LensSrc"), Lens = UnityEngine.Shader.PropertyToID("_Lens"), Aspect = UnityEngine.Shader.PropertyToID("_LensAspect");
            private Material mat;
            private sealed class Data { public Material Mat; public TextureHandle Src; public Vector4 Lens; public float Aspect; }
            public void Setup(Material m) { mat = m; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer) return;
                var desc = graph.GetTextureDesc(res.activeColorTexture);
                desc.name = "_DeadlockLens"; desc.clearBuffer = false; desc.msaaSamples = MSAASamples.None; desc.filterMode = FilterMode.Bilinear; desc.wrapMode = TextureWrapMode.Clamp;
                var copy = graph.CreateTexture(desc);
                graph.AddBlitPass(res.activeColorTexture, copy, Vector2.one, Vector2.zero, passName: "Deadlock Lens Copy");
                using var b = graph.AddRasterRenderPass<Data>("Deadlock Lens", out var data);
                var cam = frame.Get<UniversalCameraData>().camera;
                data.Mat = mat; data.Src = copy; data.Lens = LensWater.Params; data.Aspect = cam.aspect;
                b.UseTexture(copy); b.SetRenderAttachment(res.activeColorTexture, 0);
                b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetTexture(LensSrc, p.Src); p.Mat.SetVector(Lens, p.Lens); p.Mat.SetFloat(Aspect, p.Aspect); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 3, MeshTopology.Triangles, 3); });
            }
        }

        private sealed class NightPass : ScriptableRenderPass
        {
            private static readonly int Src = UnityEngine.Shader.PropertyToID("_NightSrc"), Night = UnityEngine.Shader.PropertyToID("_Night");
            private Material mat;
            private sealed class Data { public Material Mat; public TextureHandle Src; public Vector4 Night; }
            public void Setup(Material m) { mat = m; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer) return;
                var desc = graph.GetTextureDesc(res.activeColorTexture);
                desc.name = "_DeadlockNight"; desc.clearBuffer = false; desc.msaaSamples = MSAASamples.None; desc.filterMode = FilterMode.Bilinear; desc.wrapMode = TextureWrapMode.Clamp;
                var copy = graph.CreateTexture(desc);
                graph.AddBlitPass(res.activeColorTexture, copy, Vector2.one, Vector2.zero, passName: "Deadlock Night Copy");
                using var b = graph.AddRasterRenderPass<Data>("Deadlock Night", out var data);
                data.Mat = mat; data.Src = copy; data.Night = NightSight.Gain;
                b.UseTexture(copy); b.SetRenderAttachment(res.activeColorTexture, 0);
                b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetTexture(Src, p.Src); p.Mat.SetVector(Night, p.Night); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 4, MeshTopology.Triangles, 3); });
            }
        }

        private sealed class NightOverPass : ScriptableRenderPass
        {
            private static readonly int Over = UnityEngine.Shader.PropertyToID("_NightOver"), Aspect = UnityEngine.Shader.PropertyToID("_LensAspect");
            private Material mat;
            private sealed class Data { public Material Mat; public Vector4 Over; public float Aspect; }
            public void Setup(Material m) { mat = m; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                using var b = graph.AddRasterRenderPass<Data>("Deadlock Night Over", out var data);
                data.Mat = mat; data.Over = NightSight.Over; data.Aspect = frame.Get<UniversalCameraData>().camera.aspect;
                b.SetRenderAttachment(res.activeColorTexture, 0);
                b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetVector(Over, p.Over); p.Mat.SetFloat(Aspect, p.Aspect); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 5, MeshTopology.Triangles, 3); });
            }
        }

        private sealed class BlindPass : ScriptableRenderPass
        {
            private static readonly int Ghost = UnityEngine.Shader.PropertyToID("_Ghost"), Blind = UnityEngine.Shader.PropertyToID("_Blind");
            private Material mat; private RTHandle ghost;
            private sealed class Data { public Material Mat; public TextureHandle Src; public Vector4 Blind; }
            public void Setup(Material m) { mat = m; }
            public void Dispose() { ghost?.Release(); ghost = null; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                ghost ??= RTHandles.Alloc(480, 270, UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, name: "_DeadlockGhost", filterMode: FilterMode.Bilinear);
                var g = graph.ImportTexture(ghost);
                if (ScreenBlind.TakeCapture()) graph.AddBlitPass(res.activeColorTexture, g, Vector2.one, Vector2.zero, filterMode: RenderGraphUtils.BlitFilterMode.ClampBilinear, passName: "Deadlock Ghost");
                using var b = graph.AddRasterRenderPass<Data>("Deadlock Blind", out var data);
                data.Mat = mat; data.Src = g; data.Blind = ScreenBlind.Params;
                b.UseTexture(g); b.SetRenderAttachment(res.activeColorTexture, 0);
                b.SetRenderFunc(static (Data p, RasterGraphContext c) => { p.Mat.SetTexture(Ghost, p.Src); p.Mat.SetVector(Blind, p.Blind); c.cmd.DrawProcedural(Matrix4x4.identity, p.Mat, 2, MeshTopology.Triangles, 3); });
            }
        }
    }
}
