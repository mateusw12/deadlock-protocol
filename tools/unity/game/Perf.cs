using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using Deadlock.Core; using Deadlock.Game; using Unity.Profiling; using UnityEditor; using UnityEditor.Profiling; using UnityEditorInternal; using UnityEngine; using UnityEngine.Experimental.Rendering; using UnityEngine.Profiling; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Mede o jogo em Play Mode, no Editor. Ex.: play.sh nada; ed.sh script run --file ../tools/unity/game/Perf.cs --entry Perf.Run --args '["C:/tmp/x.txt","Low,High",40]'.</summary>
public static class Perf
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static void Say(string file, string s) => File.AppendAllText(file, s + "\n");

    static GameSettings Fixed(string tier) { var s = H.Settings.Clone(); s.Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier); s.Mode = PerfMode.Performance; s.FpsLimit = 0; s.VSync = false; s.AutoResolution = false; s.Resolution = 1; return s; }

    /// <summary>Oito vistas fixas: os dois pontos e as duas bases, cada um na direção mais aberta; o meio do mapa; e uma vista alta de todo o mapa.</summary>
    static List<(string, Vector3, float, float)> Views()
    {
        var a = R.Sim.Bomb.Arena; var l = new List<(string, Vector3, float, float)>(); void Put(string n, Vector3 p) { float best = 0, most = -1; for (int i = 0; i < 24; i++) { var d = Quaternion.Euler(0, i * 15, 0) * Vector3.forward; float f = Physics.Raycast(p, d, out var h, 120, Stage.Solid) ? h.distance : 120; if (f > most) { most = f; best = i * 15; } } l.Add((n, p, best, 0)); }
        Vector3 Eye(Vec3 p) => new Vector3(-p.X, p.Y + 1.65f, p.Z); Vector3 A = Eye(a.Sites.A.Center), B = Eye(a.Sites.B.Center); Put("ponto A", A); Put("ponto B", B); Put("base ataque", Eye(a.Bases[Side.Attack].Center)); Put("base defesa", Eye(a.Bases[Side.Defense].Center));
        var to = B - A; l.Add(("A para B", A, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0)); var b = R.Stage.Bounds; var high = new Vector3(b.min.x + 4, 16, b.min.z + 4); to = b.center - high; l.Add(("alto", high, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 14)); return l;
    }

    sealed class Tally
    {
        static readonly (string Key, ProfilerCategory Cat, string Name)[] Asked =
        {
            ("jogo ms", ProfilerCategory.Internal, "PlayerLoop"), ("espera ms", ProfilerCategory.Render, "GfxDeviceD3D12.WaitForLastPresentation"), ("linha principal ms", ProfilerCategory.Internal, "Main Thread"),
            ("GC KB", ProfilerCategory.Memory, "GC Allocated In Frame"), ("setpass", ProfilerCategory.Render, "SetPass Calls Count"), ("mil tri", ProfilerCategory.Render, "Triangles Count"), ("sombras", ProfilerCategory.Render, "Shadow Casters Count"),
        };
        readonly ProfilerRecorder[] rec = Asked.Select(a => ProfilerRecorder.StartNew(a.Cat, a.Name, 1)).ToArray(); readonly List<float>[] v = Asked.Select(_ => new List<float>(4096)).ToArray();
        /// <summary>Passes folha: a soma é o trabalho de verdade da placa; "GPU ms" do quadro inclui a placa parada esperando a linha de render.</summary>
        static readonly string[] Leaves = { "DrawOpaqueObjects", "DrawTransparentObjects", "DrawSkybox", "DrawMotionVectors", "DrawDepthNormalPrepass", "DrawDepthPrepass", "Draw Main Light Shadowmap", "Draw Additional Lights Shadowmap", "SSAO", "StpTaa", "StpSetup", "StpPreTaa", "Deadlock Volume", "Deadlock Volume Composite", "Blit Post Processing", "Bloom", "DrawScreenSpaceUI", "CopyDepth", "CopyColor", "Blit FSR Upscaling", "Setup Final Post Processing", "Blit Final Post Processing" };
        readonly Recorder[] pass = Leaves.Select(n => Sampler.Get(n).GetRecorder()).Where(r => r.isValid).Select(r => { r.enabled = true; return r; }).ToArray(); readonly List<float> passes = new List<float>(4096);
        readonly List<float> frame = new List<float>(4096), draws = new List<float>(4096), gpu = new List<float>(4096), work = new List<float>(4096), thread = new List<float>(4096); readonly FrameTiming[] ft = new FrameTiming[1];
        static float Unit(string k) => k.EndsWith("ms") ? 1e-6f : k == "GC KB" ? 1 / 1024f : k == "mil tri" ? 1e-3f : 1;
        public void Take()
        {
            frame.Add(Time.unscaledDeltaTime * 1000); draws.Add(UnityStats.drawCalls); long sum = 0; foreach (var r in pass) sum += r.gpuElapsedNanoseconds; if (sum > 0) passes.Add(sum * 1e-6f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu.Add((float)ft[0].gpuFrameTime); thread.Add((float)ft[0].cpuRenderThreadFrameTime); } work.Add((rec[0].LastValue - rec[1].LastValue) * 1e-6f); for (int i = 0; i < rec.Length; i++) if (rec[i].Valid) v[i].Add(rec[i].LastValue * Unit(Asked[i].Key));
        }
        static string Stat(List<float> l) { if (l.Count == 0) return "sem dado"; var s = l.OrderByDescending(x => x).ToList(); int n = Mathf.Max(1, s.Count / 100); return $"{l.Average().ToString("0.00", C)} / {s.Take(n).Average().ToString("0.00", C)}"; }
        public string Line(string name) { var b = new StringBuilder($"{name} | quadros {frame.Count} | quadro ms {Stat(frame)} | GPU ms {Stat(gpu)} | passes da placa ms {Stat(passes)} | CPU do jogo ms {Stat(work)} | CPU render ms {Stat(thread)} | draws {Stat(draws)}"); for (int i = 0; i < rec.Length; i++) b.Append($" | {Asked[i].Key} {Stat(v[i])}"); return b.ToString(); }
        public string Brief() => $"GPU {Mid(gpu)} ms, passes {Mid(passes)} ms, CPU do jogo {Mid(work)} ms, draws {Mid(draws)}, mil tri {Mid(v[Array.FindIndex(Asked, a => a.Key == "mil tri")])}";
        static string Mid(List<float> l) { if (l.Count == 0) return "?"; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2].ToString("0.00", C); }
        public void Merge(Tally o) { frame.AddRange(o.frame); draws.AddRange(o.draws); passes.AddRange(o.passes); gpu.AddRange(o.gpu); work.AddRange(o.work); thread.AddRange(o.thread); for (int i = 0; i < v.Length; i++) v[i].AddRange(o.v[i]); }
        public void End() { foreach (var r in rec) r.Dispose(); }
    }

    /// <summary>Cada nível: a mesma partida, os corpos parados nas vistas fixas e depois `play` segundos de robô. Valores "média / 1% pior".</summary>
    public static string Run(string file, string tiers, float play) { File.WriteAllText(file, ""); Go(file, tiers.Split(','), play); return "medindo"; }
    static async void Go(string file, string[] tiers, float play)
    {
        try
        {
            foreach (string tier in tiers)
            {
                await Start(tier); Say(file, $"== {tier} tela {Screen.width}x{Screen.height} escala {H.S.Graphics.RenderScale} placa {SystemInfo.graphicsDeviceName}"); foreach (var e in R.Sim.Enemies) e.Frozen = true; var bot = R.Driver; R.Driver = null; Still();
                var all = new Tally(); foreach (var (name, at, yaw, pitch) in Views()) { R.Free = (at, yaw, pitch, 75); for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync(); var t = new Tally(); for (int i = 0; i < 300; i++) { await Awaitable.NextFrameAsync(); t.Take(); } Say(file, t.Line(name)); all.Merge(t); t.End(); }
                Say(file, all.Line("TODAS")); all.End(); Say(file, Memory(12)); R.Free = null; foreach (var e in R.Sim.Enemies) e.Frozen = false; R.Driver = bot; var g = new Tally(); float end = Time.unscaledTime + play; while (Time.unscaledTime < end && R != null && !R.Over) { await Awaitable.NextFrameAsync(); g.Take(); } Say(file, g.Line("JOGO")); g.End();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }
    /// <summary>Cada clima forçado só no visual (WeatherKind): foto em dois pontos, medida em três vistas e `play` segundos de robô, com os erros do Console.</summary>
    public static string Skies(string folder, string tier, string kinds, float play) { File.WriteAllText(folder + "/climas.txt", ""); Sky(folder, folder + "/climas.txt", tier, kinds.Split(','), play); return "medindo"; }
    static async void Sky(string folder, string file, string tier, string[] kinds, float play)
    {
        int bad = 0; string first = ""; void Hear(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) { if (bad++ == 0) first = m.Split('\n')[0]; } } Application.logMessageReceived += Hear;
        try
        {
            foreach (var kind in kinds)
            {
                bad = 0; first = ""; GameHost.Climate = (Deadlock.Render.WeatherKind)Enum.Parse(typeof(Deadlock.Render.WeatherKind), kind); await Start(tier); foreach (var e in R.Sim.Enemies) e.Frozen = true; var bot = R.Driver; R.Driver = null; Still(); var all = new Tally();
                foreach (int k in new[] { 0, 3, 5 }) { var (name, at, yaw, pitch) = Views()[k]; R.Free = (at, yaw, pitch, 75); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync(); var t = new Tally(); for (int i = 0; i < 200; i++) { await Awaitable.NextFrameAsync(); t.Take(); } all.Merge(t); t.End(); if (k != 0) { ScreenCapture.CaptureScreenshot($"{folder}/{kind}_{k}.png"); for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync(); } }
                Say(file, all.Line($"{tier} {kind} vistas")); all.End(); R.Free = null; foreach (var e in R.Sim.Enemies) e.Frozen = false; R.Driver = bot; var g = new Tally(); float end = Time.unscaledTime + play; while (Time.unscaledTime < end && R != null && !R.Over) { await Awaitable.NextFrameAsync(); g.Take(); } Say(file, g.Line($"{tier} {kind} JOGO")); g.End(); Say(file, $"{kind}: erros no Console {bad} {first}");
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } finally { GameHost.Climate = null; Application.logMessageReceived -= Hear; }
    }
    static void Still() { var s = R.Input; s.Forward = s.Right = 0; s.Fire = s.Aim = s.Jump = s.Sprint = s.Crouch = s.Interact = false; }

    /// <summary>Galpão 12, Bomba, 8 contra 8, semente 7, tempo limpo, até 6 s depois do início da rodada.</summary>
    static async Awaitable Start(string tier)
    {
        GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); H.S.Graphics.Apply(Fixed(tier)); var s = H.LastOf(PlayMode.Bomb).Clone(); s.Mode = PlayMode.Bomb; s.Level = Setups.Level("warehouse").Index; s.PerTeam = s.Rivals = 8; s.Players = 16; s.Weather = Deadlock.UI.MatchWeather.Clear; H.StartMatch(s);
        while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); Time.timeScale = 3; while (R.Sim.Bomb.Rules.Phase == Phase.Buy) await Awaitable.NextFrameAsync(); float at = R.Sim.Time + 6; while (R.Sim.Time < at) await Awaitable.NextFrameAsync(); Time.timeScale = 1;
    }
    /// <summary>Abertura (a cena é recarregada dentro do Play Mode, sem nada na memória), memória do menu e da partida por nível, e três partidas em modos diferentes com o tempo de carregar cada uma.</summary>
    public static string Boot(string folder) { File.WriteAllText(folder + "/abertura.txt", ""); Open(folder, folder + "/abertura.txt"); return "abrindo"; }
    static async void Open(string folder, string file)
    {
        int bad = 0; string first = ""; void Hear(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) { if (bad++ == 0) first = m.Split('\n')[0]; } } Application.logMessageReceived += Hear;
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew(); while (!H.S.Common.Done) await Awaitable.NextFrameAsync(); Say(file, $"abertura do Play Mode pronta em até {Time.realtimeSinceStartup:0.0} s (script chegou {watch.Elapsed.TotalSeconds:0.0} s antes do fim)");
            for (int turn = 0; turn < 2; turn++)
            {
                await UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Mathf.Max(0, UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex)); watch.Restart(); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); bool shot = false; float worst = 0; int n = 0;
                while (H == null || !H.S.Common.Done) { if (n++ > 0) worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (!shot && watch.Elapsed.TotalSeconds > 0.5) { shot = true; ScreenCapture.CaptureScreenshot(folder + "/abertura_carregando.png"); } await Awaitable.NextFrameAsync(); }
                Say(file, $"abertura {turn + 1} (cena recarregada): {watch.Elapsed.TotalSeconds:0.0} s, {n} quadros, pior quadro {worst * 1000:0} ms"); await Awaitable.WaitForSecondsAsync(1.5f); ScreenCapture.CaptureScreenshot(folder + "/abertura_pronta.png"); await Awaitable.WaitForSecondsAsync(0.5f);
            }
            H.S.Ui.ShowMenu(); foreach (var q in new[] { "Low", "Medium", "High", "Ultra" }) { H.S.Graphics.Apply(Fixed(q)); await Awaitable.WaitForSecondsAsync(3); Say(file, $"menu {q}: {Short()}"); }
            string[] modes = { "Bomb", "Teams", "FreeForAll", "Elimination" }, tiers = { "Low", "Medium", "High", "Ultra" };
            for (int i = 0; i < modes.Length; i++)
            {
                H.S.Graphics.Apply(Fixed(tiers[i])); GameHost.Seed = 7; GameHost.Player = () => new Robot(); var m = (PlayMode)Enum.Parse(typeof(PlayMode), modes[i]); var s = H.LastOf(m).Clone(); s.Mode = m; s.Level = Setups.Level("warehouse").Index; s.PerTeam = s.Rivals = 8; s.Players = 16; s.Weather = Deadlock.UI.MatchWeather.Clear; watch.Restart(); H.StartMatch(s); await Awaitable.NextFrameAsync(); while (!H.Ready) await Awaitable.NextFrameAsync(); double load = watch.Elapsed.TotalSeconds;
                H.S.Ui.ShowGame(); H.Resume(); await Awaitable.WaitForSecondsAsync(15); string mem = Short(); int inUse = Bodies(true); H.LeaveGame(); H.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(1); Say(file, $"partida {i + 1} {modes[i]} {tiers[i]}: carregou em {load:0.0} s; {mem}; corpos em uso {inUse}, depois de sair {Bodies(true)} em uso e {Bodies(false)} ao todo; erros {bad} {first}");
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } finally { Application.logMessageReceived -= Hear; }
    }
    static int Bodies(bool live) => UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>(live ? FindObjectsInactive.Exclude : FindObjectsInactive.Include).Length;
    static string Short() { var l = Memory(0).Split('\n').Where(x => x.StartsWith("texturas") || x.StartsWith("malhas") || x.StartsWith("alvos") || x.StartsWith("driver")); return string.Join("; ", l); }

    /// <summary>Nuvens baixas, clarão do sol, sombras, reflexos, detalhe e pedaços: fotos e custo de cada um no nível Baixo e no Ultra.</summary>
    public static string Air(string folder, bool cost) { _cost = cost; File.WriteAllText(folder + "/ceu.txt", ""); Look(folder, folder + "/ceu.txt"); return "olhando"; }
    static bool _noClouds, _cost; static void Hide(UnityEngine.Rendering.ScriptableRenderContext c, List<Camera> l) { if (_noClouds) { var v = Shader.GetGlobalVector("_DL_Clouds"); v.z = 0; Shader.SetGlobalVector("_DL_Clouds", v); } }
    static async void Look(string folder, string file)
    {
        int bad = 0; string first = ""; void Hear(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) { if (bad++ == 0) first = m.Split('\n')[0]; } } Application.logMessageReceived += Hear; UnityEngine.Rendering.RenderPipelineManager.beginContextRendering += Hide;
        try
        {
            async Awaitable Wait(int n) { for (int i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
            async Awaitable Snap(string n, int wait = 90) { await Wait(wait); ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Wait(3); }
            foreach (var sh in new[] { "Surface", "Foliage", "Glass", "Water", "Decal", "FxSolid", "Sky", "Emissive" }) { var f = Shader.Find("Deadlock/" + sh); if (f != null) Say(file, $"shader {sh}: {(ShaderUtil.ShaderHasError(f) ? "ERRO " + string.Join(" | ", ShaderUtil.GetShaderMessages(f).Take(3).Select(m => m.message)) : "sem erro")}"); }
            await Start("Ultra"); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; Still(); var sun = H.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional); var to = -sun.transform.forward; float az = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, up = Mathf.Asin(to.y) * Mathf.Rad2Deg; var v = Views(); var open = v[3].Item2; var high = v[5].Item2; float yaw = v[5].Item3;
            for (int i = 0; i < 400; i++) { var q = new Vector3(UnityEngine.Random.Range(-40f, 40f), 1.65f, UnityEngine.Random.Range(-30f, 30f)); if (!Physics.CheckSphere(q, 0.6f, Stage.Solid) && Physics.Raycast(q, Vector3.down, 2, Stage.Solid) && !Physics.Raycast(q, to, 200, Stage.Solid)) { open = q; break; } }
            Say(file, $"sol a {up:0} graus de altura, rumo {az:0}; nuvem _DL_Clouds {Shader.GetGlobalVector("_DL_Clouds")}; ponto aberto {open}");
            R.Free = (open, az + 150, -22, 75); await Snap("ceu"); R.Free = (high + Vector3.up * 14, yaw, 32, 75); await Snap("sombra_nuvem_1"); await Awaitable.WaitForSecondsAsync(14); await Snap("sombra_nuvem_2"); _noClouds = true; await Snap("sombra_nuvem_sem"); _noClouds = false;
            R.Free = (open, az, -up + 8, 75); await Snap("sol"); var hid = open; for (int i = 0; i < 4000; i++) { var q = new Vector3(UnityEngine.Random.Range(-40f, 40f), 1.65f, UnityEngine.Random.Range(-30f, 30f)); if (!Physics.CheckSphere(q, 0.6f, Stage.Solid) && Physics.Raycast(q, to, out var hit, 200, Stage.Solid) && hit.distance > 3 && hit.distance < 14 && !Physics.Raycast(q, Vector3.up, 30, Stage.Solid)) { hid = q; break; } }
            R.Free = (hid, az, -up + 8, 75); await Snap("sol_tapado"); GameSettings Opt(string tier, Action<GameSettings> set) { var s = Fixed(tier); set(s); return s; }
            R.Free = (open, az + 60, 8, 75); await Snap("opcoes_tudo"); H.S.Graphics.Apply(Opt("Ultra", s => s.Shadows = ShadowLevel.Off)); await Snap("sem_sombras"); H.S.Graphics.Apply(Opt("Ultra", s => s.Reflections = false)); await Snap("sem_reflexos"); H.S.Graphics.Apply(Fixed("Ultra"));
            var tries = new (string, Action<GameSettings>, bool)[] { ("tudo", s => { }, false), ("sem nuvem", s => { }, true), ("sem sombras", s => s.Shadows = ShadowLevel.Off, false), ("sem reflexos", s => s.Reflections = false, false), ("detalhe baixo", s => s.Detail = DetailLevel.Low, false), ("detalhe alto", s => s.Detail = DetailLevel.High, false), ("tudo de novo", s => { }, false) };
            if (_cost) foreach (var tier in new[] { "Low", "Ultra" }) foreach (int k in new[] { 3, 5 }) { R.Free = (v[k].Item2, v[k].Item3, v[k].Item4, 75); foreach (var (name, set, off) in tries) { _noClouds = off; H.S.Graphics.Apply(Opt(tier, set)); await Wait(60); var t = new Tally(); for (int i = 0; i < 150; i++) { await Awaitable.NextFrameAsync(); t.Take(); } Say(file, $"{tier}, {v[k].Item1}, {name} | {t.Brief()}"); t.End(); } _noClouds = false; }
            if (!_cost) { Say(file, "FIM"); R.Free = null; return; } H.S.Graphics.Apply(Fixed("Ultra")); var fix = R.Sim.Fixtures; Vec3 dir = new Vec3(1, 0, 0); (Vector3, float, float, float) From(Vector3 at) { for (int i = 0; i < 24; i++) { var d = Quaternion.Euler(0, i * 15, 0) * Vector3.forward; var eye = at + d * 2.2f + Vector3.up * 0.9f; if (!Physics.CheckSphere(eye, 0.25f, Stage.Solid) && !Physics.Raycast(eye, (at - eye).normalized, (at - eye).magnitude - 0.6f, Stage.Solid)) { var a2 = Quaternion.LookRotation(at - eye).eulerAngles; return (eye, a2.y, a2.x > 180 ? a2.x - 360 : a2.x, 65); } } return (at + new Vector3(0, 1.2f, 2), 180, 20, 65); }
            var box = fix.Loose.Where(o => !float.IsPositiveInfinity(o.Left)).OrderBy(o => o.Left).FirstOrDefault(); Say(file, $"objetos que quebram {fix.Loose.Count(o => !float.IsPositiveInfinity(o.Left))}, vidros {fix.Panes.Count}");
            if (box != null) { var p = R.Sim.Phys.GetPose(box.Body).Pos; var at = new Vector3(-p.X, p.Y, p.Z); R.Free = From(at); await Snap("caixa_0"); int prop = box.Prop; bool gone = false; R.Happened += e => { if (e is PropBreak b && b.Prop == prop) gone = true; }; for (int i = 0; i < 40 && !gone; i++) { fix.Stab(p, dir, new ColliderTag { Pane = -1, Prop = prop }, default); await Awaitable.NextFrameAsync(); } Say(file, $"caixa {prop}: quebrou {gone}"); await Snap("caixa_1", 6); await Snap("caixa_2", 90); }
            if (fix.Panes.Count > 0) { int n = 0; for (int i = 0; i < fix.Panes.Count; i++) if (!fix.Panes[i].Broken && fix.Panes[i].Def.P.Y < 2.5f) { n = i; break; } var d = fix.Panes[n].Def; R.Free = From(new Vector3(-d.P.X, d.P.Y, d.P.Z)); await Snap("vidro_0"); fix.Stab(d.P, dir, new ColliderTag { Pane = n, Prop = -1 }, default); await Snap("vidro_1", 6); await Snap("vidro_2", 90); Say(file, $"vidro {n}: quebrado {fix.Panes[n].Broken}"); }
            R.Free = null; Say(file, $"erros no Console {bad} {first}"); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } finally { _noClouds = false; UnityEngine.Rendering.RenderPipelineManager.beginContextRendering -= Hide; Application.logMessageReceived -= Hear; }
    }

    /// <summary>Interiores de um mapa. `list`: linhas "nome x y z alvoX alvoY alvoZ", nas coordenadas das regras. Fotos no primeiro nível, custo em cada um; `play` segundos de robô e, com `smash`, o que quebra perto da primeira vista.</summary>
    public static string Rooms(string level, string list, string folder, string tiers, float play, bool smash) { File.WriteAllText(folder + "/salas.txt", ""); Tour(level, File.ReadAllLines(list), folder, folder + "/salas.txt", tiers.Split(','), play, smash); return "medindo"; }
    static async void Tour(string level, string[] lines, string folder, string file, string[] tiers, float play, bool smash)
    {
        int bad = 0; string first = ""; void Hear(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) { if (bad++ == 0) first = m.Split('\n')[0]; } } Application.logMessageReceived += Hear;
        try
        {
            var poses = lines.Where(l => l.Trim() != "").Select(l => l.Split(' ')).Select(p => { float V(int i) => float.Parse(p[i], C); var at = new Vector3(-V(1), V(2), V(3)); var r = Quaternion.LookRotation(new Vector3(-V(4), V(5), V(6)) - at).eulerAngles; return (Name: p[0], At: at, Yaw: r.y, Pitch: r.x > 180 ? r.x - 360 : r.x); }).ToArray();
            GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); H.S.Graphics.Apply(Fixed(tiers[0])); var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = 8; s.Weather = Deadlock.UI.MatchWeather.Clear; var watch = System.Diagnostics.Stopwatch.StartNew(); H.StartMatch(s); await Awaitable.NextFrameAsync();
            while (!H.Ready) await Awaitable.NextFrameAsync(); Say(file, $"carregou em {watch.Elapsed.TotalSeconds:0.0} s; objetos sem modelo {R.Stage.Missing}; luzes {R.Stage.Lamps.Length}; objetos {R.Stage.Level.Props.Count}"); H.S.Ui.ShowGame(); H.Resume(); await Awaitable.WaitForSecondsAsync(2); foreach (var e in R.Sim.Enemies) e.Frozen = true; var bot = R.Driver;
            for (int q = 0; q < tiers.Length; q++)
            {
                R.Driver = null; Still(); H.S.Graphics.Apply(Fixed(tiers[q])); await Awaitable.WaitForSecondsAsync(2);
                foreach (var p in poses) { R.Free = (p.At, p.Yaw, p.Pitch, 75); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync(); var t = new Tally(); for (int i = 0; i < 100; i++) { await Awaitable.NextFrameAsync(); t.Take(); } Say(file, $"{tiers[q]} {p.Name} | {t.Brief()}"); t.End(); if (q == 0) { H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); ScreenCapture.CaptureScreenshot($"{folder}/{p.Name}.png"); for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync(); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; } }
                R.Free = null; if (play > 0) { foreach (var e in R.Sim.Enemies) e.Frozen = false; R.Driver = bot; var g = new Tally(); float end = Time.unscaledTime + play; while (Time.unscaledTime < end && R != null && !R.Over) { await Awaitable.NextFrameAsync(); g.Take(); } Say(file, g.Line($"{tiers[q]} JOGO")); g.End(); foreach (var e in R.Sim.Enemies) e.Frozen = true; } Say(file, $"{tiers[q]} memória: {Short()}");
            }
            if (smash)
            {
                R.Driver = null; Still(); var p = poses[0]; R.Free = (p.At, p.Yaw, p.Pitch, 75); H.S.Graphics.Apply(Fixed(tiers[0])); var fix = R.Sim.Fixtures; int gone = 0; R.Happened += e => { if (e is PropBreak) gone++; }; var near = fix.Loose.Where(o => !float.IsPositiveInfinity(o.Left)).Select(o => (o.Prop, P: R.Sim.Phys.GetPose(o.Body).Pos)).Select(o => (o.Prop, o.P, D: Vector3.Distance(new Vector3(-o.P.X, o.P.Y, o.P.Z), p.At))).Where(o => o.D < 14 && Mathf.Abs(o.P.Y - p.At.y) < 2).OrderBy(o => o.D).Take(14).ToList(); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync();
                foreach (var o in near) for (int k = 0; k < 8; k++) fix.Stab(o.P, new Vec3(1, 0, 0), new ColliderTag { Pane = -1, Prop = o.Prop }, default); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; for (int i = 0; i < 9; i++) await Awaitable.NextFrameAsync(); ScreenCapture.CaptureScreenshot($"{folder}/quebra_1.png"); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync(); ScreenCapture.CaptureScreenshot($"{folder}/quebra_2.png"); for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync(); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; Say(file, $"alvos {near.Count}, quebraram {gone}"); R.Free = null;
            }
            Say(file, $"erros no Console {bad} {first}"); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } finally { Application.logMessageReceived -= Hear; }
    }

    /// <summary>Contadores do Profiler cujo nome contém o texto.</summary>
    public static string Counters(string part) { var l = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(l); return string.Join("\n", l.Select(Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription).Where(d => part.Split(',').Any(x => d.Name.Contains(x))).Select(d => $"{d.Category} / {d.Name}").Distinct().Take(70)); }

    /// <summary>Tempo de placa por passe, na vista `view` (0 a 5), média de 200 quadros.</summary>
    public static string Gpu(string file, string tier, int view) { Passes(file, tier, view); return "medindo"; }
    static async void Passes(string file, string tier, int view)
    {
        try
        {
            await Start(tier); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; Still(); var (name, at, yaw, pitch) = Views()[view]; R.Free = (at, yaw, pitch, 75); for (int i = 0; i < 40; i++) await Awaitable.NextFrameAsync();
            var names = new List<string>(); Sampler.GetNames(names); var on = names.Distinct().Select(n => (N: n, R: Sampler.Get(n).GetRecorder(), T: new double[2])).Where(x => x.R.isValid).ToList(); foreach (var x in on) x.R.enabled = true; for (int i = 0; i < 10; i++) await Awaitable.NextFrameAsync();
            for (int i = 0; i < 200; i++) { await Awaitable.NextFrameAsync(); foreach (var x in on) { x.T[0] += x.R.gpuElapsedNanoseconds; x.T[1] += x.R.gpuSampleBlockCount; } } foreach (var x in on) x.R.enabled = false;
            Say(file, $"== {tier}, {name}"); foreach (var x in on.Where(x => x.T[0] > 200 * 2e4).OrderByDescending(x => x.T[0]).Take(45)) Say(file, $"{x.N} | {(x.T[0] / 200 * 1e-6).ToString("0.000", C)} ms | {(x.T[1] / 200).ToString("0.0", C)}x"); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }

    /// <summary>Desliga uma coisa por vez na mesma vista, com os corpos parados, e mede a placa: a diferença para "tudo" é o custo de cada uma.</summary>
    public static string Ablate(string file, string tier, string views) { Cut(file, tier, views.Split(',').Select(int.Parse).ToArray()); return "medindo"; }
    static async void Cut(string file, string tier, int[] views)
    {
        try
        {
            await Start(tier); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; Still(); var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var cam = Camera.main; var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); var sun = H.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional); var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray();
            var feats = urp.rendererDataList.ToArray().SelectMany(d => d.rendererFeatures).Where(f => f != null && f.isActive).ToArray(); var lamps = R.Stage.Lamps.Where(l => l.enabled).ToArray(); var leaf = all.Where(r => r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Foliage")).ToArray(); var glass = all.Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("Glass"))).ToArray(); var men = R.Actors.GetComponentsInChildren<Renderer>(); var solid = all.Where(r => r.transform.parent != null && r.transform.parent.name == "Sólidos").ToArray(); var things = all.Except(solid).Except(men).ToArray(); float scale = urp.renderScale, far = urp.shadowDistance;
            void Show(Renderer[] l, bool on) { foreach (var r in l) r.forceRenderingOff = !on; }
            var tries = new List<(string, Action, Action)> { ("tudo", () => { }, () => { }), ("sem sombra do sol", () => sun.shadows = LightShadows.None, () => sun.shadows = LightShadows.Soft), ("sem sol", () => sun.enabled = false, () => sun.enabled = true), ("sem lâmpadas (" + lamps.Length + ")", () => { foreach (var l in lamps) l.enabled = false; }, () => { foreach (var l in lamps) l.enabled = true; }),
                ("sem pós e suavização", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true), ("sem suavização", () => data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None, () => H.S.Graphics.Apply(Fixed(tier))), ("escala 0,7", () => urp.renderScale = 0.7f, () => urp.renderScale = scale), ("escala 0,5", () => urp.renderScale = 0.5f, () => urp.renderScale = scale), ("sem folhagem (" + leaf.Length + ")", () => Show(leaf, false), () => Show(leaf, true)), ("sem vidro (" + glass.Length + ")", () => Show(glass, false), () => Show(glass, true)),
                ("sem corpos", () => Show(men, false), () => Show(men, true)), ("sem objetos", () => Show(things, false), () => Show(things, true)), ("sem sólidos", () => Show(solid, false), () => Show(solid, true)), ("sem nada", () => Show(all, false), () => Show(all, true)), };
            var still = solid.Concat(things.Where(r => r.sharedMaterial != null && !r.sharedMaterial.shader.name.Contains("Foliage"))).ToArray(); tries.Add(("cenário sem vetor de movimento", () => { foreach (var r in still) r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }, () => { foreach (var r in still) r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }));
            var rd = (UnityEngine.Rendering.Universal.UniversalRendererData)urp.rendererDataList[0]; tries.Add(("sem prioridade de profundidade", () => rd.depthPrimingMode = UnityEngine.Rendering.Universal.DepthPrimingMode.Disabled, () => rd.depthPrimingMode = UnityEngine.Rendering.Universal.DepthPrimingMode.Auto));
            foreach (var f in feats) tries.Add(("sem " + f.name, () => f.SetActive(false), () => f.SetActive(true))); tries.Add(("tudo de novo", () => { }, () => { }));
            foreach (int k in views) { var (name, at, yaw, pitch) = Views()[k]; R.Free = (at, yaw, pitch, 75); for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync(); Say(file, $"== {tier}, {name}"); foreach (var (what, off, on) in tries) { off(); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); var t = new Tally(); for (int i = 0; i < 70; i++) { await Awaitable.NextFrameAsync(); t.Take(); } on(); Say(file, $"{what} | {t.Brief()}"); t.End(); } }
            R.Free = null; Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }

    /// <summary>Fotografa as vistas fixas, para comparar antes e depois; mais duas de perto da pintura do piso.</summary>
    public static string Photos(string folder, string tier) { File.Delete(folder + "/fotos.txt"); Album(folder, tier); return "fotografando"; }
    static async void Album(string folder, string tier)
    {
        try
        {
            await Start(tier); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; Still(); var l = Views(); var a = R.Sim.Bomb.Arena.Sites.A; l.Add(("pintura", new Vector3(-a.X0 - 1.2f, 1.1f, a.Z0 + 0.2f), 25, 32)); l.Add(("pintura rasante", new Vector3(-a.X1, 0.35f, a.Z0 - 1), 0, 6));
            var rd = (UnityEngine.Rendering.Universal.UniversalRendererData)((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).rendererDataList[0];
            foreach (var (name, at, yaw, pitch) in l) foreach (var on in new[] { false, true })
            {
                rd.depthPrimingMode = on ? UnityEngine.Rendering.Universal.DepthPrimingMode.Auto : UnityEngine.Rendering.Universal.DepthPrimingMode.Disabled; R.Free = (at, yaw, pitch, 75); for (int i = 0; i < 90; i++) await Awaitable.NextFrameAsync();
                ScreenCapture.CaptureScreenshot($"{folder}/{name.Replace(' ', '_')}_{(on ? "com" : "sem")}.png"); for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync();
            }
            R.Free = null; File.WriteAllText(folder + "/fotos.txt", "FIM");
        }
        catch (Exception e) { File.WriteAllText(folder + "/fotos.txt", "ERRO " + e); }
    }

    /// <summary>Robô joga `seconds` e cada quadro acima de `over` ms sai com o que aconteceu nele e no anterior.</summary>
    public static string Hitches(string file, string tier, float seconds, float over) { Follow(file, tier, seconds, over); return "olhando"; }
    static async void Follow(string file, string tier, float seconds, float over)
    {
        try
        {
            await Start(tier); var now = new List<string>(); var before = new List<string>(); R.Happened += e => now.Add(e.GetType().Name + (e is EnemyShot s && s.Id < R.Sim.Enemies.Count ? ":" + R.Sim.Enemies[s.Id].Gun : "")); float end = Time.unscaledTime + seconds; int gc = GC.CollectionCount(0); var wait = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GfxDeviceD3D12.WaitForLastPresentation", 1); var loop = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop", 1); var older = new List<string>();
            while (Time.unscaledTime < end && R != null && !R.Over) { await Awaitable.NextFrameAsync(); float ms = Time.unscaledDeltaTime * 1000; if (ms > over) Say(file, $"t {R.Sim.Time:0.0} {ms.ToString("0", C)} ms, jogo {loop.LastValue / 1000000} ms, espera da placa {wait.LastValue / 1000000} ms, GC {GC.CollectionCount(0) - gc} | {string.Join(" ", older.Concat(before).Concat(now).GroupBy(x => x).Select(g => g.Count() > 1 ? g.Key + "x" + g.Count() : g.Key))}"); gc = GC.CollectionCount(0); (older, before, now) = (before, now, older); now.Clear(); }
            wait.Dispose(); loop.Dispose(); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }

    /// <summary>Robô joga com o Profiler ligado; cada quadro acima de `over` ms sai com os marcadores mais caros. No máximo `most` quadros.</summary>
    public static string Worst(string file, string tier, float seconds, float over, int most) { Slow(file, tier, seconds, over, most); return "olhando"; }
    static async void Slow(string file, string tier, float seconds, float over, int most)
    {
        try
        {
            await Start(tier); ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; Profiler.enabled = true; float end = Time.time + seconds; int seen = ProfilerDriver.lastFrameIndex, n = 0;
            while (Time.time < end && R != null && !R.Over && n < most)
            {
                await Awaitable.NextFrameAsync(); int last = ProfilerDriver.lastFrameIndex; bool stop = false; for (int f = Math.Max(seen + 1, ProfilerDriver.firstFrameIndex); f <= last; f++) if (Ms(f) > over) { var tops = string.Join("; ", Tops(f)); if (tops.Substring(0, Math.Min(12, tops.Length)).Contains("EditorLoop")) continue; Say(file, $"t {R.Sim.Time:0.0} {Ms(f).ToString("0", C)} ms: {tops}"); n++; stop = true; }
                seen = last; if (stop) { for (int i = 0; i < 4; i++) await Awaitable.NextFrameAsync(); seen = ProfilerDriver.lastFrameIndex; }
            }
            ProfilerDriver.enabled = false; Profiler.enabled = false; ProfilerDriver.ClearAllFrames(); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }

    /// <summary>De onde vêm os desenhos: por filho do cenário, quantos desenhistas, submalhas, materiais e lâmpadas; e as texturas sem arquivo.</summary>
    public static string Census(string file)
    {
        var b = new StringBuilder(); var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToList();
        string Kind(Renderer r) { var t = r.transform; while (t.parent != null && t.parent != R.Stage.transform && t.parent != R.transform && t.parent != H.transform) t = t.parent; string root = t.parent == R.Stage.transform ? "cenário" : t.parent == R.transform ? "partida" : "fixo"; return root + "/" + (t.name.StartsWith("Sólidos") || root != "cenário" ? t.name : "objetos"); }
        Mesh Of(Renderer r) => r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
        long Tri(Renderer r) { var m = Of(r); if (m == null) return 0; long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; return n; }
        foreach (var g in all.GroupBy(Kind).OrderByDescending(g => g.Count())) b.AppendLine($"{g.Key}: {g.Count()} desenhistas, visíveis {g.Count(r => r.isVisible)}, submalhas {g.Sum(r => r.sharedMaterials.Length)}, materiais {g.SelectMany(r => r.sharedMaterials).Distinct().Count()}, malhas {g.Select(Of).Distinct().Count()}, mil tri {g.Sum(Tri) / 1000}, sombra {g.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)}, estático {g.Count(r => r.isPartOfStaticBatch)}");
        var props = all.Where(r => Kind(r) == "cenário/objetos").ToList(); foreach (var g in props.GroupBy(r => { var t = r.transform; while (t.parent != R.Stage.transform) t = t.parent; return t.name; }).OrderByDescending(g => g.Count(r => r.isVisible)).Take(18)) b.AppendLine($"  {g.Key}: {g.Count()} ({g.Count(r => r.isVisible)} visíveis), {g.Sum(Tri) / 1000} mil tri, LOD {(g.First().GetComponentInParent<LODGroup>() is LODGroup lod && lod != null ? lod.lodCount : 0)}");
        var solid = all.Where(r => Kind(r) == "cenário/Sólidos").ToList(); foreach (var g in solid.GroupBy(r => r.name.Split(' ')[0]).OrderByDescending(g => g.Count()).Take(14)) b.AppendLine($"  sólido {g.Key}: {g.Count()}, tintas {g.Select(r => r.sharedMaterial).Distinct().Count()}");
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture>().Where(t => !(t is RenderTexture) && AssetDatabase.GetAssetPath(t) == "").Select(t => (T: t, S: Size(t))).OrderByDescending(x => x.S).Take(16)) b.AppendLine($"  textura sem arquivo {t.T.name} {t.T.width}x{t.T.height} {t.T.graphicsFormat} {Mb(t.S)} {t.T.hideFlags}");
        b.AppendLine($"shaders: " + string.Join(", ", all.SelectMany(r => r.sharedMaterials).Where(m => m != null).GroupBy(m => m.shader.name).Select(g => g.Key + " " + g.Count()))); b.AppendLine("FIM"); File.WriteAllText(file, b.ToString()); return "ok";
    }

    // ---------------------------------------------------------------- memória

    /// <summary>Tamanho em memória de vídeo do que está carregado: só os mipmaps presentes.</summary>
    static long Size(Texture t)
    {
        if (t is RenderTexture r) return Profiler.GetRuntimeMemorySizeLong(r); int w = t.width, h = t.height, top = t is Texture2D d && d.streamingMipmaps ? d.loadedMipmapLevel : Mathf.Min(QualitySettings.globalTextureMipmapLimit, t is Texture2D e && !e.ignoreMipmapLimit ? t.mipmapCount - 1 : 0); long n = 0; for (int m = top; m < t.mipmapCount; m++) n += GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, w >> m), Mathf.Max(1, h >> m), t.graphicsFormat); int k = t is Cubemap ? 6 : t is Texture2DArray a ? a.depth : t is Texture3D v ? v.depth : 1; return n * k;
    }
    static string Mb(long b) => (b / 1048576f).ToString("0.0", C);
    static bool Ours(string p) => p.StartsWith("Assets/Deadlock") || p.StartsWith("Assets/Settings");
    static string Folder(string p) { var d = Path.GetDirectoryName(p).Replace('\\', '/').Replace("Assets/Deadlock/", ""); var s = d.Split('/'); return string.Join("/", s.Take(3)); }

    public static string Memory(int top)
    {
        var b = new StringBuilder("-- memória, MB\n"); var tex = Resources.FindObjectsOfTypeAll<Texture>().Where(t => !(t is RenderTexture)).Select(t => (T: t, P: AssetDatabase.GetAssetPath(t), S: Size(t))).ToList(); var mine = tex.Where(x => Ours(x.P)).ToList();
        b.Append($"texturas do jogo {Mb(mine.Sum(x => x.S))} em {mine.Count}; sem arquivo {Mb(tex.Where(x => x.P == "").Sum(x => x.S))}; do Editor e pacotes {Mb(tex.Where(x => x.P != "" && !Ours(x.P)).Sum(x => x.S))}\n");
        b.Append($"streaming: agora {Mb((long)Texture.currentTextureMemory)} total {Mb((long)Texture.totalTextureMemory)} desejado {Mb((long)Texture.desiredTextureMemory)} fora do streaming {Mb((long)Texture.nonStreamingTextureMemory)} orçamento {QualitySettings.streamingMipmapsMemoryBudget}\n");
        foreach (var g in mine.GroupBy(x => Folder(x.P)).OrderByDescending(g => g.Sum(x => x.S)).Take(top)) b.Append($"  {g.Key}: {Mb(g.Sum(x => x.S))} em {g.Count()}\n");
        foreach (var x in mine.OrderByDescending(x => x.S).Take(top)) b.Append($"  . {x.P.Substring(x.P.LastIndexOf('/') + 1)} {x.T.width}x{x.T.height} {x.T.graphicsFormat} {Mb(x.S)} fluxo {(x.T as Texture2D)?.streamingMipmaps}\n");
        var ms = Resources.FindObjectsOfTypeAll<Mesh>().Select(m => (M: m, P: AssetDatabase.GetAssetPath(m), S: Bytes(m))).ToList(); var mm = ms.Where(x => Ours(x.P) || x.P == "").ToList(); b.Append($"malhas do jogo {Mb(mm.Sum(x => x.S))} em {mm.Count}\n"); foreach (var g in mm.GroupBy(x => x.P == "" ? "criadas em jogo" : Folder(x.P)).OrderByDescending(g => g.Sum(x => x.S)).Take(6)) b.Append($"  {g.Key}: {Mb(g.Sum(x => x.S))} em {g.Count()}\n");
        var rt = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(r => r.IsCreated()).Select(r => (R: r, S: Size(r))).ToList(); b.Append($"alvos {Mb(rt.Sum(x => x.S))} em {rt.Count}\n"); foreach (var x in rt.OrderByDescending(x => x.S).Take(top + 6)) b.Append($"  . {x.R.name} {x.R.width}x{x.R.height} {(x.R.depthStencilFormat != GraphicsFormat.None ? x.R.depthStencilFormat : x.R.graphicsFormat)} {Mb(x.S)}\n");
        b.Append($"driver (Editor inteiro) {Mb(Profiler.GetAllocatedMemoryForGraphicsDriver())}; Mono {Mb(Profiler.GetMonoUsedSizeLong())}; Unity {Mb(Profiler.GetTotalAllocatedMemoryLong())}"); return b.ToString();
    }
    static long Bytes(Mesh m) { long n = 0; for (int i = 0; i < m.vertexBufferCount; i++) n += (long)m.GetVertexBufferStride(i) * m.vertexCount; for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4); return n; }

    // ---------------------------------------------------------------- perfil

    /// <summary>Grava `frames` quadros no Profiler e soma tempo e alocação por marcador da linha principal.</summary>
    public static string Deep(string file, string tier, int frames, int top) { File.WriteAllText(file, ""); Dig(file, tier, frames, top); return "perfilando"; }
    static float Ms(int f) { using var v = ProfilerDriver.GetRawFrameDataView(f, 0); return v.valid ? v.frameTimeMs : 0; }
    static IEnumerable<string> Tops(int f)
    {
        using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnDontSort, false); var l = new List<(string, double, double)>(); var kids = new List<int>();
        void Walk(int id, string from) { var c = new List<int>(); v.GetItemChildren(id, c); foreach (int k in c) { string n = v.GetItemName(k); l.Add((from + ">" + n.Substring(Math.Max(0, n.Length - 60)), v.GetItemColumnDataAsDouble(k, HierarchyFrameDataView.columnSelfTime), v.GetItemColumnDataAsDouble(k, HierarchyFrameDataView.columnGcMemory))); Walk(k, n.Substring(Math.Max(0, n.Length - 40))); } }
        Walk(v.GetRootItemID(), ""); return l.OrderByDescending(x => x.Item2).Take(9).Select(x => $"{x.Item1} {x.Item2.ToString("0.0", C)} ms {(x.Item3 / 1024).ToString("0", C)} KB").ToList();
    }
    static async void Dig(string file, string tier, int frames, int top, int worst = 6)
    {
        try
        {
            if (tier != "") await Start(tier); Say(file, $"teto {Application.targetFrameRate} sincronia {QualitySettings.vSyncCount} nível {QualitySettings.renderPipeline?.name} vivos {R.Sim.Enemies.Count(e => e.Alive)}");
            ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; Profiler.enabled = true; for (int i = 0; i < frames + 5; i++) await Awaitable.NextFrameAsync(); ProfilerDriver.enabled = false; Profiler.enabled = false; await Awaitable.NextFrameAsync();
            int last = ProfilerDriver.lastFrameIndex, first = Mathf.Max(ProfilerDriver.firstFrameIndex, last - frames + 1), n = 0; var self = new Dictionary<string, (double Self, double Total, double Gc, double Calls)>(); var kids = new List<int>();
            for (int f = first; f <= last; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnDontSort, false); if (v == null || !v.valid) continue; n++;
                void Walk(int id, HashSet<string> above) { string name = v.GetItemName(id); if (name != "EditorLoop") { self.TryGetValue(name, out var s); bool inner = above.Contains(name); self[name] = (s.Self + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime), s.Total + (inner ? 0 : v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime)), s.Gc + (inner ? 0 : v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnGcMemory)), s.Calls + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls)); if (!v.HasItemChildren(id)) return; var l = new List<int>(); v.GetItemChildren(id, l); bool put = above.Add(name); foreach (int c in l) Walk(c, above); if (put) above.Remove(name); } }
                Walk(v.GetRootItemID(), new HashSet<string>());
            }
            foreach (int f in Enumerable.Range(first, last - first + 1).OrderByDescending(Ms).Take(worst)) Say(file, $"-- quadro {f}: {Ms(f).ToString("0.0", C)} ms: " + string.Join("; ", Tops(f)));
            string Row(KeyValuePair<string, (double Self, double Total, double Gc, double Calls)> k) => $"{k.Key} | total {(k.Value.Total / n).ToString("0.000", C)} | próprio {(k.Value.Self / n).ToString("0.000", C)} | GC {(k.Value.Gc / n / 1024).ToString("0.00", C)} KB | {(k.Value.Calls / n).ToString("0", C)}x";
            Say(file, $"quadros {n}\n-- por total"); foreach (var k in self.OrderByDescending(k => k.Value.Total).Take(top)) Say(file, Row(k)); Say(file, "-- por próprio"); foreach (var k in self.OrderByDescending(k => k.Value.Self).Take(top)) Say(file, Row(k)); Say(file, "-- por GC"); foreach (var k in self.OrderByDescending(k => k.Value.Gc).Take(top / 2)) Say(file, Row(k)); ProfilerDriver.ClearAllFrames(); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }
}
