using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Render
{
    /// <summary>Fumaça volumosa, sol na poeira, halo das luzes de efeito e cegueira. Não custa nada quando não há o que desenhar.</summary>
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

        public override void Create()
        {
            if (Shader == null) Shader = Shader.Find("Hidden/Deadlock/Volumetrics");
            CoreUtils.Destroy(mat);
            mat = Shader != null ? CoreUtils.CreateEngineMaterial(Shader) : null;
            march = new MarchPass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents };
            blind?.Dispose();
            // Depois da acumulação temporal: antes dela, o branco que some a cada quadro vira degrau.
            blind = new BlindPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var type = data.cameraData.cameraType;
            if (mat == null || (type != CameraType.Game && type != CameraType.SceneView) || data.cameraData.renderType == CameraRenderType.Overlay) return;
            FxLights.Upload();
            UnityEngine.Shader.SetGlobalFloat(FrameId, Temporal(data.cameraData.antialiasing) ? 1 + (Time.frameCount & 31) : 0);
            if (Cloud != null && Volumetrics.Wanted(Air))
            {
                Volumetrics.Upload(data.cameraData.camera.transform.position);
                UnityEngine.Shader.SetGlobalTexture(CloudId, Cloud);
                march.Setup(mat, Divisor, Air);
                march.ConfigureInput(ScriptableRenderPassInput.Depth);
                renderer.EnqueuePass(march);
            }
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
