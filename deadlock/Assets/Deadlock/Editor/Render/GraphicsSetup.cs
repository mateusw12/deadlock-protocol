using System.IO;
using System.Linq;
using System.Text;
using Deadlock.Render;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Editor
{
    /// <summary>Monta, a partir de TierDef, os assets do URP por nível, o pós-processamento, os materiais de efeito e a GraphicsLibrary. Pode rodar de novo: atualiza no lugar.</summary>
    public static class GraphicsSetup
    {
        private const string Settings = "Assets/Settings/", Root = "Assets/Deadlock/Render/", Tex = Root + "Textures/Fx/", Mats = Root + "Materials/", LibPath = Root + "Resources/Render/GraphicsLibrary.asset";

        [MenuItem("Deadlock/Render/Montar recursos")]
        private static void Menu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new StringBuilder(); log.AppendLine($"{RenderImporter.Refresh("Assets/Deadlock/Render")} texturas reimportadas"); Folder(Mats); Folder(Root + "Resources/Render/");
            var lib = AssetDatabase.LoadAssetAtPath<GraphicsLibrary>(LibPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<GraphicsLibrary>(); AssetDatabase.CreateAsset(lib, LibPath); }
            lib.Pipelines = TierDef.All.Select(Pipeline).ToArray(); lib.Profile = Profile(); lib.Noise = T("noise"); lib.Detail = T("detail");
            lib.Puff = Smoke("FxPuff", "puff", 0, 1, 0.35f, 0.9f, 0.35f); lib.Jet = Smoke("FxJet", "jet", 0, 1, 0.12f, 1, 0.3f); lib.Boom = Smoke("FxBoom", "boom", 1.9f, 0.55f, 0.6f, 1.25f, 0.12f);
            lib.Spark = Glow("FxSpark", null, "_SPARK", 1, false); lib.Halo = Glow("FxHalo", "glow", null, 1, false); lib.MuzzleSide = Glow("FxMuzzleSide", "muzzle", "_HEAT", 1, false); lib.MuzzleFront = Glow("FxMuzzleFront", "muzzle", "_HEAT", 1, true);
            lib.Spark.EnableKeyword("_HEAT"); Set(lib.Spark, "_HeatOn", 1);
            lib.Mark = Decal("FxMark", 0); lib.Blood = Decal("FxBlood", 1);
            lib.Chip = Solid("FxChip", 0, 0.18f, 0.6f, 0); lib.Metal = Solid("FxShell", 0.9f, 0.62f, 0.1f, 0); lib.Shard = Solid("FxShard", 0, 0.92f, 0, 1);
            lib.Rain = Drops("FxRain", "RAIN", new Color(0.8f, 0.86f, 0.92f, 0.6f), new Vector4(24, 12, 24, 0), 10.5f, new Vector4(0.005f, 0.5f, 0, 0));
            lib.Splash = Drops("FxSplash", "SPLASH", new Color(0.85f, 0.9f, 0.95f, 0.8f), new Vector4(26, 1, 26, 0), 0, new Vector4(0.11f, 0.06f, 0, 0));
            lib.Mote = Drops("FxMote", "MOTE", new Color(1, 0.95f, 0.86f, 0.5f), new Vector4(14, 6, 14, 0), 0.02f, new Vector4(0.007f, 0.007f, 0, 0));
            lib.Ash = Drops("FxAsh", "ASH", new Color(0.16f, 0.16f, 0.16f, 0.9f), new Vector4(20, 9, 20, 0), 0.35f, new Vector4(0.018f, 0.018f, 0, 0));
            lib.Snow = Drops("FxSnow", "ASH", new Color(0.95f, 0.97f, 1, 0.9f), new Vector4(16, 9, 16, 0), 1.3f, new Vector4(0.02f, 0.02f, 1, 0));
            lib.Sky = M("Sky", "Deadlock/Sky"); Save(lib.Sky); Save(lib);
            foreach (var p in lib.Pipelines) log.AppendLine(Describe(p));
            return log.ToString();
        }

        // ---------------------------------------------------------------- URP

        private static UniversalRenderPipelineAsset Pipeline(TierDef t)
        {
            string rp = Settings + $"Deadlock_{t.Id}_RPAsset.asset", rr = Settings + $"Deadlock_{t.Id}_Renderer.asset";
            if (!File.Exists(rp)) AssetDatabase.CopyAsset(Settings + "PC_RPAsset.asset", rp);
            if (!File.Exists(rr)) AssetDatabase.CopyAsset(Settings + "PC_Renderer.asset", rr);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rp); var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rr);
            foreach (var f in data.rendererFeatures)
            {
                var so = new SerializedObject(f);
                if (f is DeadlockFeature) { so.FindProperty("Divisor").intValue = t.VolumeDivisor; so.FindProperty("Air").boolValue = t.Air; }
                else if (f is ScreenSpaceAmbientOcclusion)
                {
                    so.FindProperty("m_Active").boolValue = t.Ao; var s = so.FindProperty("m_Settings");
                    s.FindPropertyRelative("Downsample").boolValue = t.AoHalf; s.FindPropertyRelative("Samples").intValue = t.AoSamples >= 12 ? 0 : t.AoSamples >= 8 ? 1 : 2; s.FindPropertyRelative("Source").intValue = 1;
                    s.FindPropertyRelative("AfterOpaque").boolValue = false; s.FindPropertyRelative("Intensity").floatValue = 2; s.FindPropertyRelative("Radius").floatValue = 0.5f; s.FindPropertyRelative("DirectLightingStrength").floatValue = 0.35f; s.FindPropertyRelative("Falloff").floatValue = 60;
                    s.FindPropertyRelative("BlurQuality").intValue = 0; s.FindPropertyRelative("AOMethod").intValue = 1; // Ruído em grade: o desfoque apaga. O azul deixava a sombra granulada.
                }
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f);
            }
            // Onde já existe passe de profundidade e normais (SSAO), a cor só pinta o ponto que aparece.
            var rend = new SerializedObject(data); rend.FindProperty("m_DepthPrimingMode").intValue = (int)DepthPrimingMode.Auto; rend.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
            var o = new SerializedObject(asset); void I(string n, int v) => o.FindProperty(n).intValue = v; void F(string n, float v) => o.FindProperty(n).floatValue = v; void B(string n, bool v) => o.FindProperty(n).boolValue = v;
            o.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = data;
            I("m_MainLightShadowmapResolution", t.ShadowMap); I("m_ShadowCascadeCount", t.Cascades); F("m_ShadowDistance", t.ShadowDistance); F("m_CascadeBorder", 0.12f);
            F("m_Cascade2Split", 0.28f); o.FindProperty("m_Cascade3Split").vector2Value = new Vector2(0.13f, 0.4f); o.FindProperty("m_Cascade4Split").vector3Value = new Vector3(0.08f, 0.22f, 0.5f);
            // A primeira cascata precisa segurar o pé do personagem no chão: pouco desvio.
            F("m_ShadowDepthBias", 0.6f); F("m_ShadowNormalBias", 0.6f);
            B("m_SoftShadowsSupported", t.SoftShadows > 0); I("m_SoftShadowQuality", Mathf.Max(1, t.SoftShadows));
            B("m_AdditionalLightShadowsSupported", t.LampShadowMap > 0); I("m_AdditionalLightsShadowmapResolution", t.LampShadowMap > 0 ? t.LampShadowMap : 512); int lamp = Mathf.Max(256, t.LampShadowMap / 4);
            I("m_AdditionalLightsShadowResolutionTierLow", lamp / 4); I("m_AdditionalLightsShadowResolutionTierMedium", lamp / 2); I("m_AdditionalLightsShadowResolutionTierHigh", lamp);
            I("m_UpscalingFilter", (int)(t.Stp ? UpscalingFilterSelection.STP : UpscalingFilterSelection.FSR)); F("m_RenderScale", 1); I("m_MSAA", 1); B("m_SupportsHDR", true); I("m_HDRColorBufferPrecision", 0);
            // GPU Resident Drawer: a placa guarda a lista de objetos e junta os iguais. Exige BatchRendererGroup Variants em Keep All (Project Settings, Graphics). 1 é Instanced Drawing.
            I("m_GPUResidentDrawerMode", 1); B("m_GPUResidentDrawerEnableOcclusionCullingInCameras", false);
            // Nenhum shader da casa lê a cópia da cor; a de profundidade, quase todos.
            B("m_RequireOpaqueTexture", false); B("m_RequireDepthTexture", true); I("m_ColorGradingLutSize", 32); I("m_ColorGradingMode", 1); B("m_EnableLODCrossFade", true); o.FindProperty("m_VolumeProfile").objectReferenceValue = Profile();
            o.ApplyModifiedPropertiesWithoutUndo(); Save(data); Save(asset); return asset;
        }

        private static string Describe(UniversalRenderPipelineAsset a) => $"{a.name}: sombra {a.mainLightShadowmapResolution} x{a.shadowCascadeCount} até {a.shadowDistance} m, lâmpadas {(a.supportsAdditionalLightShadows ? a.additionalLightsShadowmapResolution : 0)}, {a.upscalingFilter}, " +
            string.Join(" + ", a.rendererDataList[0].rendererFeatures.Select(f => f.name + (f.isActive ? "" : " (desligado)")));

        private static VolumeProfile profile;
        private static VolumeProfile Profile()
        {
            if (profile != null) return profile; string path = Settings + "Deadlock_Volume.asset"; profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            C<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var b = C<Bloom>(); b.threshold.Override(1.1f); b.intensity.Override(0.32f); b.scatter.Override(0.62f); b.clamp.Override(40); b.highQualityFiltering.Override(false); b.downscale.Override(BloomDownscaleMode.Half);
            var v = C<Vignette>(); v.intensity.Override(0.22f); v.smoothness.Override(0.42f); v.color.Override(Color.black);
            var c = C<ColorAdjustments>(); c.postExposure.Override(0); c.saturation.Override(6); c.colorFilter.Override(Color.white); c.contrast.Override(4);
            var g = C<FilmGrain>(); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.14f); g.response.Override(0.75f);
            var d = C<DepthOfField>(); d.active = false; d.mode.Override(DepthOfFieldMode.Gaussian); d.gaussianStart.Override(0); d.gaussianEnd.Override(30); d.gaussianMaxRadius.Override(1);
            foreach (var x in profile.components) EditorUtility.SetDirty(x); Save(profile); return profile;
        }
        private static T C<T>() where T : VolumeComponent
        {
            if (profile.TryGet(out T c)) return c; c = profile.Add<T>(); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c;
        }

        // ---------------------------------------------------------------- materiais

        private static Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".png"); if (t == null) Debug.LogError("Textura ausente: " + n); return t; }
        private static Material M(string name, string shader)
        {
            string path = Mats + name + ".mat"; var s = Shader.Find(shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s) { name = name }; AssetDatabase.CreateAsset(m, path); } else m.shader = s;
            m.enableInstancing = true; return m;
        }
        private static void Set(Material m, string p, float v) => m.SetFloat(p, v);
        private static Material Smoke(string name, string sheet, float heat, float fade, float soft, float density, float erode)
        {
            var m = M(name, "Deadlock/FxSmoke"); m.enableInstancing = false; m.SetTexture("_MapA", T(sheet + "_a")); m.SetTexture("_MapB", T(sheet + "_b"));
            Set(m, "_Heat", heat); Set(m, "_HeatFade", fade); Set(m, "_Soft", soft); Set(m, "_Density", density); Set(m, "_Erode", erode); Set(m, "_Near", 0.35f); Save(m); return m;
        }
        private static Material Glow(string name, string tex, string key, float gain, bool green)
        {
            var m = M(name, "Deadlock/FxGlow"); m.shaderKeywords = key == null ? new string[0] : new[] { key }; if (tex != null) m.SetTexture("_MainTex", T(tex));
            Set(m, "_Spark", key == "_SPARK" ? 1 : 0); Set(m, "_HeatOn", key == "_HEAT" ? 1 : 0); Set(m, "_Gain", gain); Set(m, "_Green", green ? 1 : 0); Set(m, "_Soft", tex == "glow" ? 0.12f : 0.02f); Save(m); return m;
        }
        private static Material Decal(string name, float blood) { var m = M(name, "Deadlock/Decal"); m.SetTexture("_MapA", T("marks_a")); m.SetTexture("_MapB", T("marks_b")); Set(m, "_Blood", blood); Save(m); return m; }
        private static Material Solid(string name, float metal, float smooth, float grain, float clear) { var m = M(name, "Deadlock/FxSolid"); Set(m, "_Metal", metal); Set(m, "_Smooth", smooth); Set(m, "_Grain", grain); Set(m, "_Clear", clear); Save(m); return m; }
        private static Material Drops(string name, string kind, Color tint, Vector4 box, float fall, Vector4 size)
        {
            var m = M(name, "Deadlock/FxWeather"); m.enableInstancing = false; m.shaderKeywords = new[] { "_KIND_" + kind }; Set(m, "_Kind", System.Array.IndexOf(new[] { "RAIN", "SPLASH", "MOTE", "ASH" }, kind));
            m.SetColor("_Tint", tint); m.SetVector("_Box", box); Set(m, "_Fall", fall); m.SetVector("_Size", size); Save(m); return m;
        }

        private static void Save(Object o) { EditorUtility.SetDirty(o); AssetDatabase.SaveAssetIfDirty(o); }
        private static void Folder(string path)
        {
            path = path.TrimEnd('/'); if (AssetDatabase.IsValidFolder(path)) return; string up = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(up); AssetDatabase.CreateFolder(up, Path.GetFileName(path));
        }
    }
}
