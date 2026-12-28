using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Deadlock.Core; using Deadlock.Game; using Unity.Profiling; using UnityEditor; using UnityEditor.Rendering; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using PlayMode = Deadlock.UI.PlayMode; using Random = UnityEngine.Random;
/// <summary>Compara o jogo com e sem GPU Resident Drawer, na mesma cena parada e nas mesmas vistas. Ex.: ed.sh script run --file ../tools/unity/game/Drawer.cs --entry Drawer.Compare --args '["C:/tmp/grd","warehouse","High",5]'.</summary>
public static class Drawer
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string F(double v) => v.ToString("0.00", C);

    /// <summary>O drawer só liga com todas as variantes de BatchRendererGroup guardadas. Fora do Play Mode.</summary>
    public static string Keep(bool all)
    {
        var o = new SerializedObject(GraphicsSettings.GetGraphicsSettings()); var p = o.FindProperty("m_BrgStripping"); int old = p.intValue; p.intValue = (int)(all ? BatchRendererGroupStrippingMode.KeepAll : BatchRendererGroupStrippingMode.KeepIfEntitiesGraphics); o.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        return $"{old} para {p.intValue}: {EditorGraphicsSettings.batchRendererGroupShaderStrippingMode}";
    }

    /// <summary>Grava o modo nos quatro níveis, com o mesmo valor de GraphicsSetup. Fora do Play Mode.</summary>
    public static string Save(bool on)
    {
        foreach (var t in new[] { "Low", "Medium", "High", "Ultra" }) { var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/Deadlock_{t}_RPAsset.asset"); var o = new SerializedObject(a); o.FindProperty("m_GPUResidentDrawerMode").intValue = (int)(on ? GPUResidentDrawerMode.InstancedDrawing : GPUResidentDrawerMode.Disabled); o.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssetIfDirty(a); }
        return on ? "ligado nos quatro níveis" : "desligado nos quatro níveis";
    }

    /// <summary>Pelo caminho do jogo: troca de nível com a partida aberta, robôs jogando, objetos quebrando. Conta erros e confere se o drawer segue ligado.</summary>
    public static string Live(string folder, string level, float seconds, bool on) { Directory.CreateDirectory(folder); File.WriteAllText(folder + "/vivo.txt", ""); Alive(folder, level, seconds, on); return "jogando"; }
    static async void Alive(string folder, string level, float seconds, bool on)
    {
        void Say(string s) => File.AppendAllText(folder + "/vivo.txt", s + "\n"); var seen = new Dictionary<string, int>(); void Hear(string m, string st, LogType t) { if (t == LogType.Log) return; string k = t + ": " + m.Split('\n')[0]; seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; }
        Application.logMessageReceived += Hear;
        try
        {
            GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = 8; s.Weather = Deadlock.UI.MatchWeather.Clear; H.StartMatch(s); await Awaitable.NextFrameAsync(); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume();
            foreach (QualityTier q in Enum.GetValues(typeof(QualityTier))) { var g = H.Settings.Clone(); g.Quality = q; H.S.Graphics.Apply(g); if (!on) Set(false, false); for (int i = 0, idle = 0; i < 2000 && idle < 40; i++) { await Awaitable.NextFrameAsync(); idle = ShaderUtil.anythingCompiling ? 0 : idle + 1; } float end = Time.unscaledTime + seconds / 4; while (Time.unscaledTime < end) await Awaitable.NextFrameAsync(); Say($"{q}: drawer ligado {On()}, desenhos {UnityStats.drawCalls}, malhas {R.Stage.GetComponentsInChildren<MeshRenderer>().Length}"); ScreenCapture.CaptureScreenshot($"{folder}/vivo_{q}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            H.S.Graphics.Apply(H.Settings);
        }
        catch (Exception e) { Say("ERRO " + e); }
        Application.logMessageReceived -= Hear; foreach (var k in seen) Say($"[{k.Value}x] {k.Key}"); Say("FIM");
    }

    static bool On() { var t = typeof(GPUResidentDrawer); return t.GetProperty("instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null) != null; }
    static void Set(bool on, bool hide) { var a = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; a.gpuResidentDrawerEnableOcclusionCullingInCameras = hide; a.gpuResidentDrawerMode = on ? GPUResidentDrawerMode.InstancedDrawing : GPUResidentDrawerMode.Disabled; }

    sealed class Sum
    {
        readonly ProfilerRecorder loop = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop"), wait = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GfxDeviceD3D12.WaitForLastPresentation"), pass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        readonly List<double> main = new List<double>(), render = new List<double>(), gpu = new List<double>(), draws = new List<double>(), sets = new List<double>(); readonly FrameTiming[] t = new FrameTiming[1];
        public void Take() { FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, t) > 0 && t[0].gpuFrameTime > 0) { gpu.Add(t[0].gpuFrameTime); render.Add(t[0].cpuRenderThreadFrameTime); } main.Add((loop.LastValue - wait.LastValue) * 1e-6); draws.Add(UnityStats.drawCalls); sets.Add(pass.LastValue); }
        static double Mid(List<double> l) => l.Count == 0 ? -1 : l.OrderBy(x => x).ElementAt(l.Count / 2);
        public double[] End() { loop.Dispose(); wait.Dispose(); pass.Dispose(); return new[] { Mid(main), Mid(render), Mid(gpu), Mid(draws), Mid(sets) }; }
    }

    /// <summary>Vistas: pontos de chão sorteados com semente fixa, cada um virado para o lado mais aberto, e uma vista alta do mapa.</summary>
    static List<(Vector3 At, float Yaw, float Pitch)> Views(int many)
    {
        Random.InitState(11); var b = R.Stage.Bounds; var l = new List<(Vector3, float, float)>(); float home = -R.Sim.Player.Pos.X, floor = R.Sim.Player.Pos.Y;
        for (int i = 0; i < 20000 && l.Count < many - 1; i++)
        {
            var top = new Vector3(Random.Range(b.min.x, b.max.x), floor + 2.4f, Random.Range(b.min.z, b.max.z)); if (Physics.CheckSphere(top, 0.4f, Stage.Solid) || !Physics.Raycast(top, Vector3.down, out var h, 4, Stage.Solid)) continue; var at = h.point + Vector3.up * 1.65f; if (Physics.CheckSphere(at, 0.6f, Stage.Solid) || l.Any(v => Vector3.Distance(v.Item1, at) < 14)) continue;
            float best = 0, most = -1; for (int k = 0; k < 24; k++) { float f = Physics.Raycast(at, Quaternion.Euler(0, k * 15, 0) * Vector3.forward, out var q, 90, Stage.Solid) ? q.distance : 90; if (f > most) { most = f; best = k * 15; } } if (most < 12) continue; l.Add((at, best, 0));
        }
        var high = new Vector3(b.min.x + 4, floor + 16, b.min.z + 4); var to = b.center - high; l.Add((high, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 14)); return l;
    }

    public static string Compare(string folder, string level, string tier, int views) { Directory.CreateDirectory(folder); string file = $"{folder}/{level}.txt"; File.WriteAllText(file, ""); Go(folder, file, level, tier, views); return "medindo"; }
    static async void Go(string folder, string file, string level, string tier, int views)
    {
        void Say(string s) => File.AppendAllText(file, s + "\n"); var seen = new Dictionary<string, int>(); void Hear(string m, string st, LogType t) { if (t == LogType.Log) return; string k = t + ": " + m.Split('\n')[0]; seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; }
        Application.logMessageReceived += Hear;
        try
        {
            var g = H.Settings.Clone(); g.Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier); g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; H.S.Graphics.Apply(g);
            GameHost.Seed = 7; GameHost.Speed = 1; var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = 4; s.Weather = Deadlock.UI.MatchWeather.Clear; H.StartMatch(s); await Awaitable.NextFrameAsync(); while (!H.Ready) await Awaitable.NextFrameAsync();
            H.S.Ui.ShowGame(); H.Resume(); await Awaitable.WaitForSecondsAsync(1); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var spots = Views(views); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; Time.timeScale = 0.001f; // Em zero a câmera livre não anda.
            // Aquecimento: o Editor compila as variantes na primeira vez que cada uma aparece.
            foreach (bool on in new[] { true, false }) { Set(on, false); foreach (var v in spots) { R.Free = (v.At, v.Yaw, v.Pitch, 75); for (int i = 0; i < 12; i++) await Awaitable.NextFrameAsync(); for (int i = 0; i < 900 && ShaderUtil.anythingCompiling; i++) await Awaitable.NextFrameAsync(); } }
            var kinds = new[] { ("sem", false, false), ("com", true, false), ("com+oclusao", true, true) }; var all = kinds.ToDictionary(k => k.Item1, k => new List<double[]>()); int bodies = R.Stage.GetComponentsInChildren<MeshRenderer>().Length;
            for (int round = 0; round < 2; round++) foreach (var (name, on, hide) in round == 0 ? kinds : kinds.Reverse())
            {
                Set(on, hide); for (int i = 0; i < 30; i++) await Awaitable.NextFrameAsync(); if (On() != on) Say($"ATENÇÃO: pedi {name}, ligado={On()}");
                for (int n = 0; n < spots.Count; n++)
                {
                    var v = spots[n]; R.Free = (v.At, v.Yaw, v.Pitch, 75); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); var t = new Sum(); for (int i = 0; i < 50; i++) { await Awaitable.NextFrameAsync(); t.Take(); } all[name].Add(t.End());
                    if (round == 0) { ScreenCapture.CaptureScreenshot($"{folder}/{level}_{n}_{name}.png"); for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync(); }
                }
            }
            Say($"{level} {tier} {Screen.width}x{Screen.height}, malhas {bodies}, vistas {spots.Count} x 2"); foreach (var k in kinds) { var l = all[k.Item1]; string M(int i) => F(l.Average(a => a[i])); Say($"{k.Item1,-12} linha principal {M(0)} ms | linha de render {M(1)} ms | placa {M(2)} ms | desenhos {M(3)} | setpass {M(4)}"); }
            for (int n = 0; n < spots.Count; n++) Say($"vista {n}: " + string.Join("  ", kinds.Select(k => { var a = all[k.Item1]; int m = spots.Count; return $"{k.Item1} principal {F((a[n][0] + a[m + n][0]) / 2)} render {F((a[n][1] + a[m + n][1]) / 2)} placa {F((a[n][2] + a[m + n][2]) / 2)} des {(a[n][3] + a[m + n][3]) / 2:0}"; })));
        }
        catch (Exception e) { Say("ERRO " + e); }
        Application.logMessageReceived -= Hear; foreach (var k in seen) Say($"[{k.Value}x] {k.Key}"); if (R != null) R.Free = null; Time.timeScale = 1; if (H != null) { Set(false, false); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; } Say("FIM");
    }
}
