using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Deadlock.Core; using Deadlock.Game; using Deadlock.Render; using UnityEngine; using UnityEngine.Profiling; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using PlayMode = Deadlock.UI.PlayMode; using Random = UnityEngine.Random;
/// <summary>Luz e reflexo: vistas dentro das salas de Mirrors, fotos e custo ligado e desligado na mesma vista. Em Play Mode, por `ed.sh script run --file ../tools/unity/game/Luz.cs`. Fase com clima: "city@Storm".</summary>
public static class Luz
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static void Say(string file, string s) => File.AppendAllText(file, s + "\n");
    static string F(float v) => v.ToString("0.00", C);

    static void Tier(string tier) { var g = H.Settings.Clone(); g.Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier); g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; g.DynamicWeather = false; H.S.Graphics.Apply(g); }
    static async Awaitable Open(string id, string tier, int each = 1)
    {
        var p = id.Split('@'); Tier(tier); GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); GameHost.Climate = p.Length > 1 ? (WeatherKind?)Enum.Parse(typeof(WeatherKind), p[1]) : null; int at = Setups.Level(p[0]).Index; var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = at; s.PerTeam = s.Rivals = each; s.Weather = H.Setup.Levels[at].Weathers[0]; var w = System.Diagnostics.Stopwatch.StartNew(); H.StartMatch(s); await Awaitable.NextFrameAsync();
        while (!H.Ready) await Awaitable.NextFrameAsync(); load = w.Elapsed.TotalSeconds; H.S.Ui.ShowGame(); H.Resume(); await Awaitable.NextFrameAsync(); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var i = R.Input; i.Forward = i.Right = 0; i.Fire = i.Aim = i.Jump = i.Sprint = i.Crouch = false;
        H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; foreach (var r in R.Actors.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; if (each == 1) foreach (var c in UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>()) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        Time.timeScale = 0.02f; Own(); for (int k = 0; k < 60; k++) await Awaitable.NextFrameAsync(); await Ready(); await Again(); for (int k = 0; k < 40; k++) await Awaitable.NextFrameAsync();
    }
    /// <summary>O Editor pinta de ciano o que ainda compila: foto ou medida tirada nessa hora não vale.</summary>
    static async Awaitable Ready() { for (int calm = 0, i = 0; calm < 8 && i < 9000; i++) { calm = UnityEditor.ShaderUtil.anythingCompiling ? 0 : calm + 1; await Awaitable.NextFrameAsync(); } }
    static void Close() { Time.timeScale = 1; GameHost.Climate = null; if (H == null) return; if (R != null) Set("rcas"); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; H.S.Graphics.Apply(H.Settings); }

    static Behaviour mirrors; static ReflectionProbe[] rooms; static Vector4 mood; static float[] reach, power; static int size; static double load; static readonly Dictionary<Renderer, ShadowCastingMode> cast = new Dictionary<Renderer, ShadowCastingMode>(); static Texture2D ring;
    /// <summary>As salas fotografadas enquanto o Editor compilava saem de ciano: refaz.</summary>
    static async Awaitable Again() { foreach (var p in rooms) if (p.enabled) { p.RenderProbe(); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); } }
    static void Own()
    {
        mirrors = R.Stage.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(m => m.GetType().Name == "Mirrors"); rooms = mirrors != null ? mirrors.GetComponentsInChildren<ReflectionProbe>(true) : new ReflectionProbe[0]; size = rooms.Length > 0 ? rooms[0].resolution : 0; mood = H.S.Graphics.Mood; reach = R.Stage.Lamps.Select(l => l.range).ToArray(); power = R.Stage.Lamps.Select(l => l.intensity).ToArray(); cast.Clear(); foreach (var r in R.Stage.GetComponentsInChildren<MeshRenderer>(true)) cast[r] = r.shadowCastingMode;
    }
    /// <summary>Alcance em que a lâmpada ainda soma `least` de luz de frente.</summary>
    static float Useful(int i, float least) => Mathf.Min(reach[i], Mathf.Sqrt(R.Stage.Lamps[i].intensity / least));
    /// <summary>`mode`: r reflexo por sala (6 foto de 64 px, 8 de 128), c cor da fase, a alcance de fábrica das lâmpadas, s sombra de fábrica; de ensaio: b e B lâmpada curta, k recorte de luz nos refletores, m e M sombra só do primeiro nível de objeto pequeno. "-" desliga o que entrou.</summary>
    static void Set(string mode)
    {
        if (mirrors != null) { int side = mode.Contains('6') ? 64 : mode.Contains('8') ? 128 : size; if (rooms.Length > 0 && rooms[0].resolution != side) { mirrors.enabled = false; foreach (var p in rooms) p.resolution = side; } mirrors.enabled = mode.Contains('r'); for (int i = 0; i < rooms.Length; i++) rooms[i].enabled = mode.Contains('r') && i < RenderQuality.Tier.Rooms; }
        H.S.Graphics.Mood = mode.Contains('c') ? mood : Vector4.zero;
        for (int i = 0; i < reach.Length; i++) { var l = R.Stage.Lamps[i]; var d = R.Stage.Level.Lights[i]; bool old = mode.Contains('a'); l.intensity = old ? d.Intensity / Mathf.PI : power[i]; l.range = old ? d.Range : mode.Contains('b') ? Useful(i, 0.04f) : mode.Contains('B') ? Useful(i, 0.08f) : reach[i]; l.cookie = mode.Contains('k') && l.type == LightType.Spot ? Ring() : null; }
        foreach (var kv in cast) if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value;
        if (mode.Contains('m') || mode.Contains('M')) foreach (var g in R.Stage.GetComponentsInChildren<LODGroup>(true)) { float size = g.size * g.transform.lossyScale.y; if (size > (mode.Contains('M') ? 2.6f : 1.3f)) continue; var lods = g.GetLODs(); for (int k = 1; k < lods.Length; k++) foreach (var r in lods[k].renderers) if (r != null) r.shadowCastingMode = ShadowCastingMode.Off; }
    }
    static Texture2D Ring()
    {
        if (ring != null) return ring; const int n = 256; ring = new Texture2D(n, n, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, d = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u); float k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.75f, 0.97f, d)) * (0.82f + 0.12f * Mathf.Cos(d * 40) * Mathf.InverseLerp(0.2f, 0.7f, d)); foreach (float q in new[] { 0.34f, 0.62f }) k *= 1 - 0.35f * Mathf.Exp(-Mathf.Pow((d - q) / 0.018f, 2)); float s = Mathf.Abs(Mathf.Sin(a * 3)) * d; k *= 1 - 0.35f * Mathf.Exp(-Mathf.Pow(s / 0.03f, 2)) * Mathf.InverseLerp(0.05f, 0.2f, d); byte b = (byte)(255 * Mathf.Clamp01(k)); c[y * n + x] = new Color32(b, b, b, 255); }
        ring.SetPixels32(c); ring.Apply(); return ring;
    }

    /// <summary>Salas achadas em cada fase, uma pose por sala no canto oposto, olhando ao longo dela, e a miniatura de cada uma.</summary>
    public static string Rooms(string folder, string levels, string tier, int each) { File.WriteAllText(folder + "/salas.txt", ""); Walk(folder, folder + "/salas.txt", levels.Split(','), tier, each); return "procurando"; }
    static async void Walk(string folder, string file, string[] levels, string tier, int each)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, tier); Physics.SyncTransforms(); Say(file, $"# {id}: {rooms.Length} salas, {rooms.Count(p => p.enabled)} em uso"); int n = 0;
                foreach (var p in rooms) { var b = p.bounds; Say(file, $"#   {F(b.size.x)} x {F(b.size.y)} x {F(b.size.z)} em {F(p.transform.position.x)} {F(p.transform.position.y)} {F(p.transform.position.z)}"); }
                foreach (var p in rooms)
                {
                    if (n >= each) break; var b = p.bounds; bool x = b.size.x > b.size.z; var d = x ? Vector3.right : Vector3.forward; var eye = p.transform.position; float back = Mathf.Min((x ? b.size.x : b.size.z) / 2 - 1, 7); if (Physics.Raycast(eye, -d, out var h, back + 0.4f, Stage.Solid)) back = Mathf.Max(0, h.distance - 0.4f); eye -= d * back;
                    await Pose(folder, file, id, n++, "sala", eye, Quaternion.LookRotation(d).eulerAngles.y + 8, 14);
                }
                R.Free = null; Close();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Close(); }
    }
    /// <summary>Vistas a céu aberto, longas e afastadas entre si, `each` por fase, para conferir a cor.</summary>
    public static string Yards(string folder, string levels, string tier, int each) { File.WriteAllText(folder + "/patios.txt", ""); Roam(folder, folder + "/patios.txt", levels.Split(','), tier, each); return "procurando"; }
    static async void Roam(string folder, string file, string[] levels, string tier, int each)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, tier); Physics.SyncTransforms(); var b = R.Stage.Bounds; var all = new List<(float worth, Vector3 eye, float yaw)>();
                for (float x = b.min.x + 4; x < b.max.x - 3; x += 5) for (float z = b.min.z + 4; z < b.max.z - 3; z += 5)
                {
                    if (!Physics.Raycast(new Vector3(x, b.max.y + 1, z), Vector3.down, out var h, 200, Stage.Solid) || h.normal.y < 0.99f || h.point.y > 1.5f || h.point.y < -1.5f) continue; var eye = h.point + Vector3.up * 1.6f; if (Physics.CheckSphere(eye, 0.6f, Stage.Solid)) continue;
                    for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45 + 10, 0) * Vector3.forward; float far = 60, near = 60; foreach (float t in new[] { -14f, 0, 14 }) { float r = Physics.Raycast(eye, Quaternion.Euler(0, t, 0) * d, out var w, 60, Stage.Solid) ? w.distance : 60; if (t == 0) far = r; near = Mathf.Min(near, r); } if (near > 5 && far > 16) all.Add((Mathf.Min(far, 42) + near * 0.5f, eye, k * 45 + 10)); }
                }
                var took = new List<Vector3>(); foreach (var (worth, eye, yaw) in all.OrderByDescending(v => v.worth)) { if (took.Count >= each) break; if (took.Any(q => (q - eye).magnitude < 25)) continue; await Pose(folder, file, id, took.Count, "patio", eye, yaw, 3); took.Add(eye); }
                R.Free = null; Close();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Close(); }
    }
    /// <summary>Tempo que as salas somam ao carregamento (procura e fotos) e a memória delas, por fase e nível.</summary>
    public static string Clock(string levels, string tiers, string done) { File.WriteAllText(done, ""); Watch(levels.Split(','), tiers.Split(','), done); return "medindo"; }
    static async void Watch(string[] levels, string[] tiers, string done)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, tiers[0]); Physics.SyncTransforms(); var type = mirrors.GetType(); const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
                var w = System.Diagnostics.Stopwatch.StartNew(); var all = type.GetMethod("Search", Any).Invoke(null, new object[] { R.Stage }); double seek = w.Elapsed.TotalMilliseconds; w.Restart(); type.GetMethod("Pick", Any).Invoke(null, new[] { all, 16 }); double pick = w.Elapsed.TotalMilliseconds;
                foreach (var tier in tiers)
                {
                    Tier(tier); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync(); await Ready(); var use = rooms.Where(p => p.enabled).ToArray(); w.Restart(); for (int i = 0; i < use.Length; i++) await Awaitable.NextFrameAsync(); double calm = w.Elapsed.TotalMilliseconds;
                    w.Restart(); foreach (var p in use) { int n = p.RenderProbe(); do await Awaitable.NextFrameAsync(); while (!p.IsFinishedRendering(n)); } double shot = w.Elapsed.TotalMilliseconds; long mem = use.Sum(p => p.texture != null ? Profiler.GetRuntimeMemorySizeLong(p.texture) : 0); var atlas = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.name == "URP Reflection Probe Atlas").ToArray();
                    Say(done, $"{id} {tier}: fase aberta em {load:0.0} s, procura {seek:0} ms, escolha {pick:0} ms, {use.Length} fotos em {shot:0} ms ({calm:0} ms sem foto), {mem / 1048576f:0.0} MB em sondas, atlas {string.Join(" e ", atlas.Select(t => t.width + "x" + t.height + " " + (t.IsCreated() ? Profiler.GetRuntimeMemorySizeLong(t) / 1048576f : 0).ToString("0.0", C) + " MB"))}");
                }
                Close();
            }
            Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Close(); }
    }
    static bool Done(Behaviour m) => m == null || (bool)m.GetType().GetProperty("Done").GetValue(m);
    static Behaviour Mirror() { var s = UnityEngine.Object.FindAnyObjectByType<Stage>(); return s == null ? null : s.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(m => m.GetType().Name == "Mirrors"); }
    /// <summary>Religar as salas refaz as fotos: medir ou fotografar antes disso não vale.</summary>
    static async Awaitable Settle() { if (mirrors == null || !mirrors.enabled) return; for (int i = 0; i < 240 && (i < 14 || !Done(mirrors)); i++) await Awaitable.NextFrameAsync(); for (int i = 0; i < 6; i++) await Awaitable.NextFrameAsync(); }
    static string Held() { var t = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(x => x.IsCreated()).ToArray(); return $"{t.Length} texturas de desenho, {t.Sum(x => Profiler.GetRuntimeMemorySizeLong(x)) / 1048576f:0} MB, {t.Count(x => x.dimension == TextureDimension.Cube)} cubos"; }
    /// <summary>Prova de queda. a: troca de nível com a partida aberta; b: troca no meio das fotos; c: troca de fase no meio das fotos; d: volta ao Play com fotos pendentes (o roteiro sai do Play logo depois do FIM).</summary>
    public static string Churn(string levels, string cases, int times, string done) { File.WriteAllText(done, ""); Shake(levels.Split(','), cases, times, done); return "trocando"; }
    static async void Shake(string[] levels, string cases, int times, string done)
    {
        try
        {
            var tiers = new[] { "Low", "Medium", "High", "Ultra" }; await Open(levels[0], "Low"); Say(done, "aberta: " + Held());
            if (cases.Contains('a')) { for (int k = 1; k <= times; k++) { Tier(tiers[k % 4]); for (int i = 0; i < 45; i++) await Awaitable.NextFrameAsync(); Say(done, $"a {k} {tiers[k % 4]}: {rooms.Count(p => p.enabled)} salas, prontas {Done(mirrors)}, {Held()}"); } }
            if (cases.Contains('b')) { Tier("High"); for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync(); for (int k = 0; k < times; k++) { mirrors.enabled = false; mirrors.enabled = true; for (int i = 0; i < 1 + k % 6; i++) await Awaitable.NextFrameAsync(); bool half = !Done(mirrors); Tier(tiers[k % 4]); for (int i = 0; i < 50; i++) await Awaitable.NextFrameAsync(); Say(done, $"b {k} {tiers[k % 4]}: no meio {half}, prontas {Done(mirrors)}, {Held()}"); } }
            // Troca de nível e de fase no mesmo quadro, com fotos pendentes: a ordem em que a placa caiu em 29/12.
            if (cases.Contains('e')) for (int k = 0; k < times; k++)
            {
                while (!H.Ready) await Awaitable.NextFrameAsync(); var m = Mirror(); m.enabled = false; m.enabled = true; for (int i = 0; i < 4; i++) await Awaitable.NextFrameAsync(); bool half = !Done(m); Tier(tiers[(k + 2) % 4]);
                var s = H.LastOf(PlayMode.Teams).Clone(); s.Level = Setups.Level(levels[k % levels.Length]).Index; s.Weather = H.Setup.Levels[s.Level].Weathers[0]; H.StartMatch(s); await Awaitable.NextFrameAsync(); while (!H.Ready) await Awaitable.NextFrameAsync(); for (int i = 0; i < 20; i++) await Awaitable.NextFrameAsync(); Say(done, $"e {k} {tiers[(k + 2) % 4]} {levels[k % levels.Length]}: no meio {half}, prontas {Done(Mirror())}, {Held()}");
            }
            if (cases.Contains('c')) for (int k = 0; k < levels.Length * 2; k++)
            {
                var s = H.LastOf(PlayMode.Teams).Clone(); s.Level = Setups.Level(levels[k % levels.Length]).Index; s.Weather = H.Setup.Levels[s.Level].Weathers[0]; H.StartMatch(s); await Awaitable.NextFrameAsync(); int n = 0; Behaviour m;
                while (((m = Mirror()) == null || Done(m)) && !H.Ready && n++ < 9000) await Awaitable.NextFrameAsync(); for (int i = 0; i < k % 4; i++) await Awaitable.NextFrameAsync(); Say(done, $"c {k} {levels[k % levels.Length]}: no meio {m != null && !Done(m)}, {Held()}");
            }
            if (cases.Contains('d')) { while (!H.Ready) await Awaitable.NextFrameAsync(); var m = Mirror(); m.enabled = false; m.enabled = true; for (int i = 0; i < 2; i++) await Awaitable.NextFrameAsync(); Say(done, $"d: pendente {!Done(m)}\nFIM"); return; }
            Close(); Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Close(); }
    }
    static async Awaitable Pose(string folder, string file, string id, int n, string kind, Vector3 at, float yaw, float pitch)
    {
        R.Free = (at, yaw, pitch, 70); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); await Ready(); await Save($"{folder}/{id}_{n:00}_{kind}.jpg", 640); Say(file, $"{id} {kind} {n} v {F(at.x)} {F(at.y)} {F(at.z)} {F(yaw)} {F(pitch)} 70");
    }
    static async Awaitable Save(string file, int w)
    {
        await Awaitable.EndOfFrameAsync(); var t = ScreenCapture.CaptureScreenshotAsTexture(); if (w >= t.width) { File.WriteAllBytes(file, file.EndsWith(".png") ? t.EncodeToPNG() : t.EncodeToJPG(94)); UnityEngine.Object.Destroy(t); return; }
        var rt = RenderTexture.GetTemporary(w, w * 9 / 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt; var o = new Texture2D(w, w * 9 / 16, TextureFormat.RGB24, false); o.ReadPixels(new UnityEngine.Rect(0, 0, o.width, o.height), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(file, o.EncodeToJPG(85)); UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(o);
    }

    /// <summary>`list`: linhas de Rooms (ou de Relief.Scout) escolhidas. Uma foto por nível e modo; modos separados por vírgula.</summary>
    public static string Shoot(string list, string folder, string tiers, string modes, string done) { File.WriteAllText(done, ""); Snap(File.ReadAllLines(list), folder, tiers.Split(','), modes.Split(','), done, 0); return "fotografando"; }
    /// <summary>Placa e linha principal (sem a espera do limitador) por vista e modo, em `rounds` voltas alternadas de 60 quadros, mediana.</summary>
    public static string Cost(string list, string tiers, string modes, int rounds, string done) { File.WriteAllText(done, ""); Snap(File.ReadAllLines(list), null, tiers.Split(','), modes.Split(','), done, rounds); return "medindo"; }
    /// <summary>Um soldado de cada time a 10, 22 e 40 m em cada vista, na sombra e no sol que houver: a mesma foto por modo, para comparar a leitura dos times.</summary>
    public static string Foes(string list, string folder, string tier, string modes, string done) { File.WriteAllText(done, ""); Line(File.ReadAllLines(list), folder, tier, modes.Split(','), done); return "fotografando"; }
    static async void Line(string[] lines, string folder, string tier, string[] modes, string done)
    {
        try
        {
            foreach (var g in lines.Where(l => l.Trim() != "" && l[0] != '#').Select(l => l.Split(' ')).GroupBy(p => p[0]))
            {
                await Open(g.Key, tier, 4); Physics.SyncTransforms();
                foreach (var p in g)
                {
                    float V(int i) => float.Parse(p[i], C); var eye = new Vector3(V(4), V(5), V(6)); R.Free = (eye, V(7), V(8), 45); var d = Quaternion.Euler(0, V(7), 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, d); int blue = 0, rust = 0;
                    foreach (var e in R.Sim.Enemies)
                    {
                        int k = e.Team == 0 ? blue++ : rust++; if (k > 2) { e.Pos = new Vec3(0, -50, 0); continue; } float far = new[] { 10f, 22, 40 }[k]; if (Physics.Raycast(eye, d, out var wall, far + 1, Stage.Solid)) far = wall.distance * (0.45f + 0.2f * k); var at = eye + d * far + side * ((e.Team == 0 ? -1 : 1) * (0.9f + far * 0.05f) + (k - 1) * far * 0.09f);
                        if (Physics.Raycast(at + Vector3.up * 0.8f, Vector3.down, out var h, 8, Stage.Solid)) at.y = h.point.y; e.Pos = Map.Back(at); e.Yaw = -(V(7) + 180 - 180) * Mathf.Deg2Rad; e.Frozen = true;
                    }
                    Time.timeScale = 1; for (int i = 0; i < 50; i++) await Awaitable.NextFrameAsync(); Time.timeScale = 0.02f; await Ready(); foreach (var m in modes) { Set(m); await Settle(); await Ready(); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); await Save($"{folder}/{p[0]}_{p[1]}_{p[2]}_times_{tier}_{(m == "-" ? "antes" : m)}.png", 9999); }
                }
                R.Free = null; Close(); Say(done, "ok " + g.Key);
            }
            Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Close(); }
    }
    // Linha principal só no desenho (URP inteiro). O tempo do quadro no Editor carrega a espera do limitador e não serve.
    static readonly System.Diagnostics.Stopwatch draw = new System.Diagnostics.Stopwatch(); static void Begin(ScriptableRenderContext c, List<Camera> l) => draw.Start(); static void End(ScriptableRenderContext c, List<Camera> l) => draw.Stop();
    static async void Snap(string[] lines, string folder, string[] tiers, string[] modes, string done, int rounds)
    {
        try
        {
            var pass = Sampler.Get("DrawOpaqueObjects").GetRecorder(); pass.enabled = true; RenderPipelineManager.beginContextRendering -= Begin; RenderPipelineManager.endContextRendering -= End; RenderPipelineManager.beginContextRendering += Begin; RenderPipelineManager.endContextRendering += End; var dark = Sampler.Get("MainLightShadow").GetRecorder(); dark.enabled = true; var ft = new FrameTiming[1];
            foreach (var g in lines.Where(l => l.Trim() != "" && l[0] != '#').Select(l => l.Split(' ')).GroupBy(p => p[0]))
            {
                await Open(g.Key, tiers[0]);
                foreach (var tier in tiers)
                {
                    Tier(tier); for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync();
                    foreach (var p in g)
                    {
                        float V(int i) => float.Parse(p[i], C); R.Free = (new Vector3(V(4), V(5), V(6)), V(7), V(8), V(9)); for (int i = 0; i < 40; i++) await Awaitable.NextFrameAsync(); await Ready(); string name = $"{p[0]}_{p[1]}_{p[2]}_{p[3]}";
                        if (rounds == 0) { foreach (var m in modes) { Set(m); await Settle(); await Ready(); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); await Save($"{folder}/{name}_{tier}_{(m == "-" ? "antes" : m)}.png", 9999); } continue; }
                        List<float>[] L() => modes.Select(_ => new List<float>()).ToArray(); var opaque = L(); var shade = L(); var whole = L(); var main = L(); var slow = new int[modes.Length];
                        for (int r = 0; r < rounds; r++) for (int k = 0; k < modes.Length; k++) { int m = r % 2 == 0 ? k : modes.Length - 1 - k; Set(modes[m]); await Settle(); if (r == 0) await Ready(); for (int i = 0; i < 14; i++) await Awaitable.NextFrameAsync(); draw.Reset(); for (int i = 0; i < 60; i++) { await Awaitable.NextFrameAsync(); if (draw.Elapsed.TotalMilliseconds > 0) { main[m].Add((float)draw.Elapsed.TotalMilliseconds); draw.Reset(); } if (Time.unscaledDeltaTime > 0.033f) slow[m]++; if (pass.gpuElapsedNanoseconds > 0) opaque[m].Add(pass.gpuElapsedNanoseconds * 1e-6f); if (dark.gpuElapsedNanoseconds > 0) shade[m].Add(dark.gpuElapsedNanoseconds * 1e-6f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { whole[m].Add((float)ft[0].gpuFrameTime); } } }
                        float Mid(List<float> l) { if (l.Count == 0) return -1; l.Sort(); return l[l.Count / 2]; } Say(done, $"{tier} {name} | " + string.Join(" | ", modes.Select((m, k) => $"{m}: opacos {F(Mid(opaque[k]))} sombra {F(Mid(shade[k]))} placa {F(Mid(whole[k]))} cpu {Mid(main[k]).ToString("0.00", C)} >33 {slow[k]}")));
                    }
                }
                R.Free = null; Close(); Say(done, "ok " + g.Key);
            }
            RenderPipelineManager.beginContextRendering -= Begin; RenderPipelineManager.endContextRendering -= End; Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Close(); }
    }
}
