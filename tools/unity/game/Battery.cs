using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode; using MatchSetup = Deadlock.UI.MatchSetup; using MatchWeather = Deadlock.UI.MatchWeather;
/// <summary>Bateria de testes em Play Mode: partidas inteiras com o robô, troca de nível e de opções no meio do jogo e memória depois de várias partidas. O arquivo termina com FIM ou ERRO.</summary>
public static class Battery
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null;
    static void Say(string file, string s) => File.AppendAllText(file, s + "\n");
    sealed class Ear : IDisposable
    {
        public int Errors, Warnings; public readonly HashSet<string> First = new HashSet<string>();
        public Ear() => Application.logMessageReceived += Hear;
        void Hear(string m, string stack, LogType t) { if (t == LogType.Log) return; if (t == LogType.Warning) Warnings++; else Errors++; if (First.Count < 6) First.Add($"{t}: {m.Split('\n')[0]}"); }
        public void Dispose() => Application.logMessageReceived -= Hear;
        public override string ToString() => $"erros {Errors}, avisos {Warnings}" + (First.Count > 0 ? "\n    " + string.Join("\n    ", First) : "");
    }

    static async Awaitable Start(MatchSetup s, float speed)
    {
        GameHost.Seed = 7; GameHost.Player = () => new Robot(); H.StartMatch(s); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); GameHost.Speed = Time.timeScale = speed;
    }
    static MatchSetup Setup(string mode, string level, int each)
    {
        var m = (PlayMode)Enum.Parse(typeof(PlayMode), mode); var s = H.LastOf(m).Clone(); s.Mode = m; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = each; s.Players = each * 2; s.Weather = MatchWeather.Clear; return s;
    }
    static string Score() => R.Sim.Bomb != null ? string.Join(" a ", R.Sim.Bomb.Rules.Score) + $", rodada {R.Sim.Bomb.Rules.Round}, vencedor {R.Sim.Bomb.Rules.Winner}" : $"vencedor {R.Sim.Match.Board.Winner}";

    /// <summary>Uma partida por modo, no ritmo `speed`, até o jogo dar o resultado ou passar `limit` segundos de relógio.</summary>
    public static string Modes(string file, string modes, string level, int each, float speed, float limit) { File.WriteAllText(file, ""); Play(file, modes.Split(','), level, each, speed, limit); return "jogando"; }
    static async void Play(string file, string[] modes, string level, int each, float speed, float limit)
    {
        try
        {
            foreach (var mode in modes)
            {
                using var ear = new Ear(); await Start(Setup(mode, level, each), speed); var run = R; bool ended = false; run.Finished += () => ended = true; int butts = 0, deaths = 0, odd = 0; var still = new Dictionary<int, (Vec3 At, float Since)>(); var stuck = new HashSet<int>(); var box = run.Stage.Bounds; box.Expand(2);
                run.Happened += e => { if (e is EnemySwing) butts++; if (e is EnemyHit h && h.Killed || e is PlayerDeath) deaths++; }; float from = Time.realtimeSinceStartup, look = 0;
                while (!ended && run != null && Time.realtimeSinceStartup - from < limit)
                {
                    await Awaitable.NextFrameAsync(); if (run == null || run.Sim.Time < look) continue; look = run.Sim.Time + 1; bool live = run.Sim.Bomb == null || run.Sim.Bomb.Rules.Phase == Phase.Live;
                    foreach (var e in run.Sim.Enemies)
                    {
                        if (!e.Alive || !live) { still.Remove(e.Id); continue; } if (!box.Contains(new Vector3(-e.Pos.X, e.Pos.Y + 1, e.Pos.Z))) odd++;
                        if (!still.TryGetValue(e.Id, out var s) || Vec3.Distance(s.At, e.Pos) > 1) still[e.Id] = (e.Pos, run.Sim.Time); else if (run.Sim.Time - s.Since > 60) stuck.Add(e.Id);
                    }
                }
                Say(file, $"{mode} {level} {each}x{each}: {(ended ? "terminou" : "NÃO terminou")} em {(run != null ? run.Sim.Time : 0):0} s de jogo ({Time.realtimeSinceStartup - from:0} s de relógio, ritmo {speed}); {Score()}; quedas {deaths}, coronhadas de bots {butts}, fora do mapa {odd}, parados mais de 60 s {stuck.Count}; {ear}"); GameHost.Speed = Time.timeScale = 1; await Awaitable.WaitForSecondsAsync(2);
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } GameHost.Speed = Time.timeScale = 1;
    }

    /// <summary>No meio de uma partida: os quatro níveis, cada opção ligada e desligada e cada clima. Nada é gravado nas opções do dono.</summary>
    public static string Swap(string file) { File.WriteAllText(file, ""); Change(file); return "trocando"; }
    static async void Change(string file)
    {
        var own = H.Settings.Clone();
        try
        {
            using var ear = new Ear(); await Start(Setup("Bomb", "warehouse", 8), 1); while (R.Sim.Bomb.Rules.Phase != Phase.Live) await Awaitable.NextFrameAsync(); int last = 0;
            async Awaitable Try(string name, Action<GameSettings> set) { var s = own.Clone(); set(s); H.S.Graphics.Apply(s); H.S.Audio.Apply(s); float at = R.Sim.Time, worst = 0; for (int i = 0; i < 90; i++) { await Awaitable.NextFrameAsync(); worst = Mathf.Max(worst, Time.unscaledDeltaTime); } var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; Say(file, $"{name}: {urp.name}, escala {urp.renderScale:0.00}, alvo {Application.targetFrameRate}, vsync {QualitySettings.vSyncCount}, andou {R.Sim.Time - at:0.0} s, pior quadro {worst * 1000:0} ms, erros novos {ear.Errors - last}"); last = ear.Errors; }
            for (int turn = 0; turn < 2; turn++) foreach (QualityTier q in Enum.GetValues(typeof(QualityTier))) await Try("nível " + q, s => s.Quality = q);
            await Try("Qualidade sem limite", s => { s.Mode = PerfMode.Quality; s.FpsLimit = 0; }); await Try("Qualidade limite 30", s => { s.Mode = PerfMode.Quality; s.FpsLimit = 30; }); await Try("Desempenho limite 120", s => { s.Mode = PerfMode.Performance; s.FpsLimit = 120; }); await Try("Desempenho sem limite", s => { s.Mode = PerfMode.Performance; s.FpsLimit = 0; });
            await Try("sincronia", s => s.VSync = true); await Try("resolução 0,5", s => { s.Resolution = 0.5f; s.AutoResolution = false; }); await Try("resolução automática", s => s.AutoResolution = true); await Try("reduzir efeitos", s => s.ReduceEffects = true); await Try("sem sangue", s => s.Blood = false); await Try("volume zero", s => s.VolMaster = 0);
            Say(file, "total: " + ear);
            foreach (var sky in new[] { MatchWeather.Cloudy, MatchWeather.LightRain, MatchWeather.HeavyRain, MatchWeather.Fog }) { using var ear2 = new Ear(); var s = Setup("Bomb", "warehouse", 8); s.Weather = sky; await Start(s, 1); while (R.Sim.Bomb.Rules.Phase != Phase.Live) await Awaitable.NextFrameAsync(); await Awaitable.WaitForSecondsAsync(3); Say(file, $"clima {sky}: {ear2}"); }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); } finally { if (H != null) { H.S.Graphics.Apply(own); H.S.Audio.Apply(own); } }
    }

    /// <summary>`times` partidas montadas e desmontadas em seguida: objetos, malhas, texturas e memória têm de voltar ao mesmo patamar.</summary>
    public static string Leak(string file, int times) { File.WriteAllText(file, ""); Again(file, times); return "repetindo"; }
    static async void Again(string file, int times)
    {
        try
        {
            using var ear = new Ear();
            for (int i = 0; i < times; i++)
            {
                await Start(Setup("Bomb", "warehouse", 8), 1); await Awaitable.WaitForSecondsAsync(2); H.LeaveGame(); H.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(1); await Resources.UnloadUnusedAssets(); GC.Collect(); await Awaitable.NextFrameAsync();
                Say(file, $"{i + 1}: objetos {UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length}, malhas {Resources.FindObjectsOfTypeAll<Mesh>().Length}, texturas {Resources.FindObjectsOfTypeAll<Texture>().Length}, materiais {Resources.FindObjectsOfTypeAll<Material>().Length}, Unity {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB, Mono {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576} MB, placa {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB");
            }
            Say(file, "" + ear); Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); }
    }
}
