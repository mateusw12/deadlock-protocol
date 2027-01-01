using System.Collections.Generic;
using System.Text.RegularExpressions;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Render
{
    /// <summary>Aplica as configurações gráficas na hora, segura a taxa de quadros e cuida do pós-processamento. Um por jogo.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GraphicsDirector : MonoBehaviour
    {
        /// <summary>Exposição da fase, em pontos de luz (EV).</summary>
        public float Exposure { get => exposure; set { exposure = value; Look(); } }
        /// <summary>Cor da fase: temperatura e tom do branco (-100 a 100), contraste e saturação a mais. Entra na mesma tabela de cor de sempre, sem custo na placa.</summary>
        public Vector4 Mood { get => mood; set { mood = value; Look(); } }
        public Governor Governor { get; } = new Governor();
        /// <summary>Fração da resolução da tela em uso agora.</summary>
        public float RenderScale { get; private set; } = 1;
        public TierDef Tier => RenderQuality.Tier;
        public StateWarmer States { get; } = new StateWarmer();

        private GraphicsLibrary lib;
        private GameSettings settings;
        private UniversalRenderPipelineAsset live;
        private QualityTier liveTier; private TierDef liveShadow;
        private readonly List<Camera> cameras = new List<Camera>();
        private readonly List<ScriptableRendererFeature> aoOff = new List<ScriptableRendererFeature>();
        private readonly List<Cut> offered = new List<Cut>();
        private VolumeProfile profile; private Volume volume;
        private Bloom bloom; private Vignette vignette; private ColorAdjustments color; private FilmGrain grain; private DepthOfField blurry; private WhiteBalance white; private Vector4 mood;
        private float exposure, hurt, low, haze, blur;
        private Saved saved;

        /// <summary>O que o jogo muda no motor e devolve ao sair, para o Editor não ficar com o nível da última partida.</summary>
        private struct Saved
        {
            public RenderPipelineAsset Pipeline; public int Mips, VSync, Fps; public float Lod; public bool Stream; public float Budget; public AnisotropicFiltering Aniso; public SkinWeights Skin; public bool Probes;
            public static Saved Take() => new Saved { Pipeline = QualitySettings.renderPipeline, Mips = QualitySettings.globalTextureMipmapLimit, VSync = QualitySettings.vSyncCount, Fps = Application.targetFrameRate, Lod = QualitySettings.lodBias,
                Stream = QualitySettings.streamingMipmapsActive, Budget = QualitySettings.streamingMipmapsMemoryBudget, Aniso = QualitySettings.anisotropicFiltering, Skin = QualitySettings.skinWeights, Probes = QualitySettings.realtimeReflectionProbes };
            public void Restore()
            {
                QualitySettings.renderPipeline = Pipeline; QualitySettings.globalTextureMipmapLimit = Mips; QualitySettings.vSyncCount = VSync; Application.targetFrameRate = Fps; QualitySettings.lodBias = Lod;
                QualitySettings.streamingMipmapsActive = Stream; QualitySettings.streamingMipmapsMemoryBudget = Budget; QualitySettings.anisotropicFiltering = Aniso; QualitySettings.skinWeights = Skin; QualitySettings.realtimeReflectionProbes = Probes;
            }
        }

        public static GraphicsDirector Create(Transform parent)
        {
            var go = new GameObject("Graphics"); go.transform.SetParent(parent, false);
            return go.AddComponent<GraphicsDirector>();
        }

        private void Awake()
        {
            saved = Saved.Take(); lib = GraphicsLibrary.Load();
            Shader.SetGlobalTexture("_DL_Noise", lib.Noise); Shader.SetGlobalTexture("_DL_Detail", lib.Detail); Shader.SetGlobalFloat("_DL_SpecOcc", 1.6f);
            profile = Instantiate(lib.Profile); profile.name = "Deadlock (em jogo)";
            for (int i = 0; i < profile.components.Count; i++) profile.components[i] = Instantiate(profile.components[i]);
            volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10; volume.sharedProfile = profile;
            profile.TryGet(out bloom); profile.TryGet(out vignette); profile.TryGet(out color); profile.TryGet(out grain); profile.TryGet(out blurry); white = profile.Add<WhiteBalance>(true);
        }

        private void OnDestroy()
        {
            States.Close(); SetAo(true); saved.Restore();
            foreach (var k in new[] { "DL_MED", "DL_HIGH" }) Shader.DisableKeyword(k);
            if (live != null) Destroy(live);
            if (profile != null) { foreach (var c in profile.components) Destroy(c); Destroy(profile); }
        }

        // ---------------------------------------------------------------- nível sugerido

        /// <summary>Nível para a primeira abertura, pela placa de vídeo. Nunca acima do que a memória dela comporta com folga para o sistema.</summary>
        public static QualityTier Suggest() => SuggestFor(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize);

        public static QualityTier SuggestFor(string name, int vramMb)
        {
            // Vídeo integrado divide a RAM: a memória informada não diz nada sobre a velocidade.
            if (Regex.IsMatch(name ?? "", @"swiftshader|llvmpipe|basic render|intel.*(hd|uhd|iris)|\buhd\b|\biris\b|mali|adreno|radeon(\(tm\)|™)?( (rx )?vega \d+)?( \d{3}m)? graphics", RegexOptions.IgnoreCase)) return QualityTier.Low;
            return vramMb < 1900 ? QualityTier.Low : vramMb < 2900 ? QualityTier.Medium : vramMb < 5500 ? QualityTier.High : QualityTier.Ultra;
        }

        // ---------------------------------------------------------------- aplicar

        /// <summary>Câmera do mundo, e outras que entrarem (arma em primeira pessoa).</summary>
        public void Attach(Camera cam) { if (cam == null) return; if (!cameras.Contains(cam)) cameras.Add(cam); Dress(cam); }

        /// <summary>Chame ao abrir o jogo e a cada mudança de opção. Só refaz o que mudou.</summary>
        public void Apply(GameSettings s)
        {
            var old = settings; settings = s.Clone(); var t = TierDef.Of(s.Quality); var tex = TierDef.Of(s.Textures, s.Quality);
            if (live == null || liveTier != t.Id) Swap(t);
            QualitySettings.globalTextureMipmapLimit = tex.MipLimit; QualitySettings.realtimeReflectionProbes = true; // o céu refletido do Weather
            QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = tex.TextureMb;
            QualitySettings.lodBias = t.LodBias * (s.Detail == DetailLevel.Low ? 0.6f : s.Detail == DetailLevel.High ? 1.5f : 1f); QualitySettings.skinWeights = t.BoneWeights == 2 ? SkinWeights.TwoBones : SkinWeights.FourBones;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; Texture.SetGlobalAnisotropicFilteringLimits(tex.Aniso, tex.Aniso);
            Keyword("DL_MED", t.Id == QualityTier.Medium); Keyword("DL_HIGH", t.Id >= QualityTier.High);
            var shadow = TierDef.Of(s.Shadows, s.Quality); if (shadow != null && shadow != liveShadow) Shade(shadow);
            RenderQuality.Set(t, TierDef.Of(s.Weather, s.Quality), shadow, s.ReduceEffects, s.Blood, s.Reflections, s.LensDrops);
            foreach (var c in cameras) if (c != null) Dress(c);
            Pace(); Look();
            // Mexer no volume com o jogo pausado não refaz a busca pela resolução.
            Govern(old != null && old.Quality == s.Quality && old.Resolution == s.Resolution && old.Mode == s.Mode && old.FpsLimit == s.FpsLimit);
            if (!Application.isEditor && s.Width > 0 && s.Height > 0 && (Screen.width != s.Width || Screen.height != s.Height || Screen.fullScreen != s.Fullscreen))
                Screen.SetResolution(s.Width, s.Height, s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        /// <summary>Fase nova: devolve os cortes e mede de novo.</summary>
        public void Restart() => Govern(false);

        private static void Keyword(string k, bool on) { if (on) Shader.EnableKeyword(k); else Shader.DisableKeyword(k); }

        // Cópia do asset do nível: mexer na escala e na sombra em jogo não toca no arquivo.
        private void Swap(TierDef t)
        {
            SetAo(true); var old = live;
            live = Instantiate(lib.Pipelines[(int)t.Id]); live.name = "Deadlock " + t.Id; liveTier = t.Id; liveShadow = t;
            QualitySettings.renderPipeline = live;
            if (old != null) Destroy(old);
        }

        /// <summary>Sombras de outro nível por cima do asset em uso. Metade destes campos só tem escrita interna no URP, daí o JSON com os nomes gravados; os mesmos de GraphicsSetup.</summary>
        private void Shade(TierDef t)
        {
            liveShadow = t; int lamp = Mathf.Max(256, t.LampShadowMap / 4);
            JsonUtility.FromJsonOverwrite($"{{\"m_MainLightShadowmapResolution\":{t.ShadowMap},\"m_ShadowCascadeCount\":{t.Cascades},\"m_SoftShadowsSupported\":{(t.SoftShadows > 0 ? "true" : "false")},\"m_SoftShadowQuality\":{Mathf.Max(1, t.SoftShadows)},"
                + $"\"m_AdditionalLightsShadowmapResolution\":{(t.LampShadowMap > 0 ? t.LampShadowMap : 512)},"
                + $"\"m_AdditionalLightsShadowResolutionTierLow\":{lamp / 4},\"m_AdditionalLightsShadowResolutionTierMedium\":{lamp / 2},\"m_AdditionalLightsShadowResolutionTierHigh\":{lamp}}}", live);
        }

        private void Dress(Camera cam)
        {
            var d = cam.GetUniversalAdditionalCameraData(); if (d == null) return;
            bool stp = settings != null && RenderQuality.Tier.Stp;
            // O STP traz a acumulação temporal junto; sem ele, a suavização barata de bordas.
            d.antialiasing = stp ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.FastApproximateAntialiasing;
            if (d.renderType == CameraRenderType.Base) { d.renderPostProcessing = true; d.dithering = true; }
        }

        // ---------------------------------------------------------------- quadros

        /// <summary>Teto de quadros: o limite do jogador, em qualquer modo. Sem escolha, Performance não tem teto (0) e Quality usa 60, ou 72 com sincronia em monitor de 144 Hz, que não divide por 60.</summary>
        public static int CapOf(GameSettings s, double hz) => s.FpsLimit > 0 ? s.FpsLimit : s.Mode == PerfMode.Quality ? Steady(s, hz) : 0;
        private static int Steady(GameSettings s, double hz) => s.VSync && System.Math.Abs(hz - 144) < 2 ? 72 : 60;

        /// <summary>
        /// Sincronia com o monitor ignora o teto de quadros do motor. Se a taxa do monitor é múltipla do teto, divide; se não, o teto vale e a sincronia sai.
        /// </summary>
        public static void Pacing(bool vsync, int cap, double hz, out int syncEvery, out int target)
        {
            syncEvery = 0; target = cap > 0 ? cap : -1;
            if (!vsync) return;
            if (cap == 0 || hz <= cap * 1.02) { syncEvery = 1; return; }
            int n = (int)System.Math.Round(hz / cap);
            if (n <= 4 && System.Math.Abs(hz / n - cap) <= cap * 0.02) syncEvery = n;
        }

        private void Pace()
        {
            Pacing(settings.VSync, CapOf(settings, Hz), Hz, out int every, out int target);
            QualitySettings.vSyncCount = every; Application.targetFrameRate = target;
        }

        private static double Hz { get { double h = Screen.currentResolution.refreshRateRatio.value; return h > 1 ? h : 60; } }

        /// <summary>Taxa que o ajuste automático persegue. Sem limite, a do monitor, entre 60 e 120. Quality não perde nitidez para passar de 60.</summary>
        public static double GoalOf(GameSettings s, double hz)
        {
            int cap = CapOf(s, hz);
            double goal = cap > 0 ? cap : System.Math.Min(120, System.Math.Max(60, hz));
            if (s.Mode == PerfMode.Quality) goal = System.Math.Min(goal, Steady(s, hz));
            return s.VSync ? System.Math.Min(goal, System.Math.Max(30, hz)) : goal;
        }

        private void Govern(bool keepScale)
        {
            if (settings == null) return;
            offered.Clear();
            if (RenderQuality.Tier.Ao) offered.Add(Cut.Ao);
            if (RenderQuality.Tier.Bloom && !settings.ReduceEffects) offered.Add(Cut.Bloom);
            if (RenderQuality.Shadow != null) offered.Add(Cut.Shadows);
            Governor.Reset(settings.AutoResolution, offered.ToArray(), keepScale, GoalOf(settings, Hz));
            Scale(); Cuts();
        }

        private void Update()
        {
            if (settings == null || !Application.isFocused && !Application.isEditor || Time.timeScale == 0) return;
            switch (Governor.Update(Time.unscaledDeltaTime)) { case GovernorChange.Scale: Scale(); break; case GovernorChange.Cuts: Cuts(); break; }
        }

        private void Scale()
        {
            RenderScale = Mathf.Clamp(settings.Resolution, 0.5f, 1f) * (float)Governor.Scale;
            if (live != null && Mathf.Abs(live.renderScale - RenderScale) > 1e-3f) live.renderScale = RenderScale;
            // Na resolução cheia o FSR só gastaria duas passadas para afiar.
            if (live != null && !RenderQuality.Tier.Stp) { var f = RenderScale > 0.999f ? UpscalingFilterSelection.Linear : UpscalingFilterSelection.FSR; if (live.upscalingFilter != f) live.upscalingFilter = f; }
        }

        private void Cuts()
        {
            bool ao = !Governor.Has(Cut.Ao); SetAo(ao);
            // O URP só põe na build a sombra de lâmpada junto com o SSAO, os dois ou nenhum: a chave segue o SSAO em uso, não a opção de sombra.
            bool lamps = ao && RenderQuality.Tier.Ao;
            if (live != null && live.supportsAdditionalLightShadows != lamps) JsonUtility.FromJsonOverwrite(lamps ? "{\"m_AdditionalLightShadowsSupported\":true}" : "{\"m_AdditionalLightShadowsSupported\":false}", live);
            if (bloom != null) bloom.active = RenderQuality.Tier.Bloom && !Governor.Has(Cut.Bloom);
            // Menos objetos na sombra; o mapa e as cascatas não mudam, para não refazer alvo nem trocar de variante.
            if (live != null) live.shadowDistance = RenderQuality.Shadow == null ? 0 : RenderQuality.Shadow.ShadowDistance * (Governor.Has(Cut.Shadows) ? 0.55f : 1f);
        }

        private void SetAo(bool on)
        {
            if (on) { foreach (var f in aoOff) if (f != null) f.SetActive(true); aoOff.Clear(); return; }
            if (live == null || aoOff.Count > 0) return;
            foreach (var r in live.rendererDataList)
                foreach (var f in r.rendererFeatures)
                    if (f is ScreenSpaceAmbientOcclusion && f.isActive) { f.SetActive(false); aoOff.Add(f); }
        }

        // ---------------------------------------------------------------- imagem

        /// <summary>
        /// Estado do jogador, 0 a 1, a cada quadro: `hurtNow` borda vermelha do golpe, `lowHealth` cor lavada, `hazeNow` atordoamento e `blurNow` vista turva.
        /// </summary>
        public void Grade(float hurtNow, float lowHealth, float hazeNow, float blurNow)
        {
            if (Same(hurt, hurtNow) && Same(low, lowHealth) && Same(haze, hazeNow) && Same(blur, blurNow)) return;
            hurt = hurtNow; low = lowHealth; haze = hazeNow; blur = blurNow; Look();
        }
        private static bool Same(float a, float b) => Mathf.Abs(a - b) < 0.004f && (b > 0) == (a > 0);

        private void Look()
        {
            if (color == null) return;
            bool soft = RenderQuality.Reduce;
            color.postExposure.value = exposure; white.temperature.value = mood.x; white.tint.value = mood.y; color.contrast.value = 4 + mood.z;
            color.saturation.value = Mathf.Lerp(6 + mood.w, -62, Mathf.Max(low, haze * 0.7f));
            color.colorFilter.value = Color.Lerp(Color.white, new Color(1f, 0.62f, 0.55f), hurt * (soft ? 0.12f : 0.3f));
            vignette.intensity.value = Mathf.Clamp01(0.22f + hurt * (soft ? 0.12f : 0.26f) + haze * 0.3f);
            vignette.color.value = Color.Lerp(Color.black, new Color(0.45f, 0.03f, 0.01f), Mathf.Clamp01(hurt * 1.4f));
            grain.active = !soft;
            bool dim = blur > 0.02f; blurry.active = dim;
            if (dim) { blurry.gaussianStart.value = 0; blurry.gaussianEnd.value = Mathf.Lerp(30, 0.5f, Mathf.Sqrt(blur)); blurry.gaussianMaxRadius.value = 0.5f + blur; }
            bloom.intensity.value = soft ? 0.12f : 0.32f;
        }
    }
}
