#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Deadlock.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;
using PlayMode = Deadlock.UI.PlayMode;

namespace Deadlock.Game
{
    /// <summary>
    /// Medição dentro da build, só com o argumento: -bench &lt;pasta&gt; [-benchmaps warehouse,city] [-benchtier High] [-benchlive warehouse] [-benchseconds 40].
    /// Também: -benchprofile (grava prof.raw das partidas), -benchpace (de onde vem o teto de quadros), -benchvariants (combinações de sombra e SSAO),
    /// -benchtrace &lt;pasta&gt; (grava os estados de desenho usados, um arquivo por nível; rodar de novo soma), -benchwarm &lt;pasta|no&gt; (outra pasta, ou nenhum preparo; sem o argumento vale o do jogo),
    /// -benchtour warehouse,city (passeio que mostra de tudo, para a gravação), -benchrounds 2 (partidas só com o drawer, sem aquecimento: a primeira vale). Todo quadro acima de 33 ms da partida vai para lentos.txt.
    /// Compara o GPU Resident Drawer desligado, ligado e com oclusão nas mesmas vistas, e roda partidas com robôs. Não grava nas opções do jogador.
    /// </summary>
    public static class Bench
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        private const int Settle = 40, Frames = 240;
        private static GameHost H => GameHost.I; private static MatchRun R => H != null ? H.Run : null;
        private static string F(double v) => v.ToString("0.00", C);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Auto() { var a = Environment.GetCommandLineArgs(); if (Arg(a, "-bench", null) != null) Run(a); }
        private static string Arg(string[] a, string name, string other) { int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : other; }

        /// <summary>Nada do dono é lido nem gravado daqui em diante: a medição tem opções próprias, na memória.</summary>
        private sealed class Memory : ISaveStore { private readonly Dictionary<string, string> _d = new Dictionary<string, string>(); public string Read(string key) => _d.TryGetValue(key, out var s) ? s : null; public void Write(string key, string json) => _d[key] = json; }

        public static async void Run(string[] args)
        {
            string folder = Arg(args, "-bench", "bench"), live = Arg(args, "-benchlive", "warehouse"), tier = Arg(args, "-benchtier", "High"); Directory.CreateDirectory(folder); string log = folder + "/bench.txt"; File.WriteAllText(log, "");
            void Say(string s) => File.AppendAllText(log, s + "\n");
            var seen = new Dictionary<string, int>(); void Hear(string m, string st, LogType t) { if (t == LogType.Log) return; lock (seen) { string k = t + ": " + m.Split('\n')[0]; seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; } }
            Application.logMessageReceivedThreaded += Hear;
            try
            {
                while (H == null || H.S == null || !H.S.Common.Done) await Awaitable.NextFrameAsync();
                typeof(GameHost).GetField("_store", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(H, new Memory());
                Application.runInBackground = true; AudioListener.volume = 0;
                string warm = Arg(args, "-benchwarm", null), trace = Arg(args, "-benchtrace", null); GraphicsStateCollection record = null; if (warm == "no") Deadlock.Render.StateWarmer.Off = true; else if (warm != null) Deadlock.Render.StateWarmer.Folder = warm;
                H.ApplySettings(new GameSettings { Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier), Mode = PerfMode.Performance, FpsLimit = 0, VSync = false, AutoResolution = false, Resolution = 1, Width = 1920, Height = 1080, Fullscreen = true, DynamicWeather = false });
                for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync();
                Say($"{SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.processorType}, {Screen.width}x{Screen.height}, nível {tier}, build {(Application.isEditor ? "não (Editor)" : "de desenvolvimento")}, teto {Application.targetFrameRate}, sincronia {QualitySettings.vSyncCount}");
                if (trace != null) { Directory.CreateDirectory(trace); trace = Deadlock.Render.StateWarmer.PathOf(trace, H.Settings.Quality); record = new GraphicsStateCollection(); if (File.Exists(trace)) record.LoadFromFile(trace); Say($"gravação: começou={record.BeginTrace()}, já tinha {record.variantCount} variantes e {record.totalGraphicsStateCount} estados"); }
                _profile = Array.IndexOf(args, "-benchprofile") >= 0;
                if (Array.IndexOf(args, "-benchpace") >= 0) await Pacing(Say);
                if (Array.IndexOf(args, "-benchvariants") >= 0) await Variants(folder, Say, seen);
                string tour = Arg(args, "-benchtour", null); if (tour != null) await Tour(tour.Split(','), Say);
                var frames = new StreamWriter(folder + "/vistas.csv", false); frames.WriteLine("mapa,vista,modo,passada,quadro,pior1,principal,render,placa,main_thread,render_thread,desenhos,setpass,mil_tri,memoria_mb,placa_mb");
                foreach (var map in Arg(args, "-benchmaps", "warehouse,city,village,ruins").Split(',').Where(m => m.Length > 0)) await Compare(folder, map, Say, frames);
                frames.Dispose();
                if (live.Length > 0 && live != "none") await Live(folder, live, float.Parse(Arg(args, "-benchseconds", "40"), C), int.Parse(Arg(args, "-benchrounds", "0"), C), Say);
                if (record != null) { record.EndTrace(); Say($"coleção: variantes {record.variantCount}, estados {record.totalGraphicsStateCount}, gravou={record.SaveToFile(trace)}"); }
            }
            catch (Exception e) { Say("ERRO " + e); }
            Application.logMessageReceivedThreaded -= Hear; lock (seen) foreach (var k in seen) Say($"[{k.Value}x] {k.Key}"); Say("FIM");
            Time.timeScale = 1; if (!Application.isEditor) Application.Quit();
        }

        // ---------------------------------------------------------------- drawer

        private static readonly (string Name, bool On, bool Hide)[] Kinds = { ("sem", false, false), ("com", true, false), ("com+oclusao", true, true) };

        private static void Set(bool on, bool hide)
        {
            var a = QualitySettings.renderPipeline; var t = a.GetType(); var mode = t.GetProperty("gpuResidentDrawerMode");
            t.GetProperty("gpuResidentDrawerEnableOcclusionCullingInCameras").SetValue(a, hide); mode.SetValue(a, Enum.ToObject(mode.PropertyType, on ? 1 : 0));
        }

        /// <summary>O que o drawer está fazendo de fato, não o que foi pedido.</summary>
        private static (bool On, bool Hide) State()
        {
            const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("UnityEngine.Rendering.GPUResidentDrawer")).First(x => x != null); var inst = type.GetProperty("instance", all).GetValue(null); if (inst == null) return (false, false);
            var set = type.GetProperty("settings", all).GetValue(inst); return (true, (bool)set.GetType().GetField("enableOcclusionCulling", all).GetValue(set));
        }

        // ---------------------------------------------------------------- medidas

        /// <summary>
        /// Ocupação da CPU pelos marcadores. O FrameTiming não serve na build em D3D12: a espera informada passa do quadro e a conta dá negativa.
        /// Cada linha é a soma, por quadro, de um marcador; "principal:" conta só a linha principal.
        /// </summary>
        private sealed class Markers
        {
            private readonly List<(string Name, ProfilerRecorder R)> _r = new List<(string, ProfilerRecorder)>();
            public Markers()
            {
                var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
                const ProfilerRecorderOptions every = ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.StartImmediately;
                foreach (var h in all)
                {
                    var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue; string n = d.Name;
                    if (n != "PlayerLoop" && n.IndexOf("WaitFor", StringComparison.Ordinal) < 0 && n.IndexOf("Present", StringComparison.Ordinal) < 0 && n != "Gfx.ProcessCommands") continue;
                    _r.Add(("principal:" + n, new ProfilerRecorder(h, 1, every | ProfilerRecorderOptions.CollectOnlyOnCurrentThread))); _r.Add((n, new ProfilerRecorder(h, 1, every)));
                }
            }
            public void Take(Dictionary<string, double> sum) { foreach (var (n, r) in _r) { sum.TryGetValue(n, out double v); sum[n] = v + r.LastValue * 1e-6; } }
            public void End() { foreach (var x in _r) x.R.Dispose(); }
        }

        private sealed class Tally
        {
            public readonly Dictionary<string, double> Sum = new Dictionary<string, double>();
            private readonly ProfilerRecorder _main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread"), _thread = ProfilerRecorder.StartNew(ProfilerCategory.Render, "CPU Render Thread Frame Time"),
                _sets = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"), _tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            /// <summary>A Unity 6.4 conta os desenhos por caminho; o total é a soma.</summary>
            private readonly ProfilerRecorder[] _draws = new[] { "Standard", "Standard Indirect", "Standard Instanced", "SRP Batcher", "BRG", "BRG Indirect", "Null Geometry", "Null Geometry Indirect" }.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Render, n + " Draw Calls Count")).ToArray();
            private readonly FrameTiming[] _t = new FrameTiming[1];
            public readonly List<double>[] V = Enumerable.Range(0, 9).Select(_ => new List<double>(Frames * 2)).ToArray();
            public void Take()
            {
                V[0].Add(Time.unscaledDeltaTime * 1000);
                FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, _t) > 0) { V[1].Add(_t[0].cpuMainThreadFrameTime - _t[0].cpuMainThreadPresentWaitTime); V[2].Add(_t[0].cpuRenderThreadFrameTime); if (_t[0].gpuFrameTime > 0) V[3].Add(_t[0].gpuFrameTime); }
                _marks?.Take(Sum);
                if (_main.Valid) V[4].Add(_main.LastValue * 1e-6); if (_thread.Valid) V[5].Add(_thread.LastValue * 1e-6); double draws = 0; foreach (var d in _draws) if (d.Valid) draws += d.LastValue; V[6].Add(draws); if (_sets.Valid) V[7].Add(_sets.LastValue); if (_tris.Valid) V[8].Add(_tris.LastValue * 1e-3);
            }
            public void Add(Tally o) { for (int i = 0; i < V.Length; i++) V[i].AddRange(o.V[i]); foreach (var s in o.Sum) { Sum.TryGetValue(s.Key, out double v); Sum[s.Key] = v + s.Value; } }
            public string Marks() => string.Join("; ", Sum.Where(s => s.Value / Math.Max(1, V[0].Count) >= 0.05).OrderByDescending(s => s.Value).Select(s => s.Key + " " + F(s.Value / Math.Max(1, V[0].Count))));
            public void End() { _main.Dispose(); _thread.Dispose(); foreach (var d in _draws) d.Dispose(); _sets.Dispose(); _tris.Dispose(); }
        }

        private static Markers _marks;
        private static double Mid(List<double> l) => l.Count == 0 ? -1 : l.OrderBy(x => x).ElementAt(l.Count / 2);
        private static double Mean(List<double> l) => l.Count == 0 ? -1 : l.Average();
        /// <summary>Média dos quadros mais lentos, um em cada cem.</summary>
        private static double Worst(List<double> l) => l.Count == 0 ? -1 : l.OrderByDescending(x => x).Take(Mathf.Max(1, l.Count / 100)).Average();
        private static double Mb(ProfilerRecorder r) => r.Valid ? r.LastValue / 1048576.0 : -1;

        private static string _opened;
        private static async Awaitable Open(string map, int each, Deadlock.UI.MatchWeather weather = Deadlock.UI.MatchWeather.Clear)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Array.FindIndex(Levels.All().ToArray(), l => l.Id == map); if (s.Level < 0) throw new ArgumentException("mapa " + map);
            s.PerTeam = s.Rivals = each; s.Weather = weather; GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); H.StartMatch(s);
            await Awaitable.NextFrameAsync(); float end = Time.realtimeSinceStartup + 180; while (!H.Ready) { if (Time.realtimeSinceStartup > end) throw new TimeoutException("não carregou " + map); await Awaitable.NextFrameAsync(); }
            _opened = $"{map} abriu em {clock.ElapsedMilliseconds} ms, {FreeMb()} MB livres | preparo {H.S.Graphics.States.Note}"; H.S.Ui.ShowGame(); H.Resume();
        }

        /// <summary>Vistas: pontos de chão sorteados com semente fixa, cada um virado para o lado mais aberto, e uma vista alta do mapa.</summary>
        private static List<(Vector3 At, float Yaw, float Pitch)> Views(int many)
        {
            Random.InitState(11); var b = R.Stage.Bounds; var l = new List<(Vector3, float, float)>(); float floor = R.Sim.Player.Pos.Y;
            for (int i = 0; i < 20000 && l.Count < many - 1; i++)
            {
                var top = new Vector3(Random.Range(b.min.x, b.max.x), floor + 2.4f, Random.Range(b.min.z, b.max.z)); if (Physics.CheckSphere(top, 0.4f, Stage.Solid) || !Physics.Raycast(top, Vector3.down, out var h, 4, Stage.Solid)) continue; var at = h.point + Vector3.up * 1.65f; if (Physics.CheckSphere(at, 0.6f, Stage.Solid) || l.Any(v => Vector3.Distance(v.Item1, at) < 14)) continue;
                float best = 0, most = -1; for (int k = 0; k < 24; k++) { float f = Physics.Raycast(at, Quaternion.Euler(0, k * 15, 0) * Vector3.forward, out var q, 90, Stage.Solid) ? q.distance : 90; if (f > most) { most = f; best = k * 15; } } if (most < 12) continue; l.Add((at, best, 0));
            }
            var high = new Vector3(b.min.x + 4, floor + 16, b.min.z + 4); var to = b.center - high; l.Add((high, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 14)); return l;
        }

        private static async Awaitable Frame(int n) { for (int i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }

        private static async Awaitable Compare(string folder, string map, Action<string> say, StreamWriter csv)
        {
            await Open(map, 4); await Awaitable.WaitForSecondsAsync(1); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var spots = Views(7); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; Time.timeScale = 0.001f; // Em zero a câmera livre não anda.
            // Aquecimento: cada variante e cada textura aparece uma vez antes de qualquer medida.
            foreach (var k in Kinds) { Set(k.On, k.Hide); foreach (var v in spots) { R.Free = (v.At, v.Yaw, v.Pitch, 75); await Frame(30); } }
            _marks?.End(); _marks = new Markers();
            var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory"); var video = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            var all = Kinds.Select(_ => new Tally()).ToArray(); var mids = Kinds.Select(_ => new List<double[]>()).ToArray(); var mem = Kinds.Select(_ => new List<double[]>()).ToArray();
            for (int round = 0; round < 2; round++) foreach (int k in round == 0 ? new[] { 0, 1, 2 } : new[] { 2, 1, 0 })
            {
                var (name, on, hide) = Kinds[k]; Set(on, hide); await Frame(60); var state = State(); if (state.On != on || state.Hide != (on && hide)) say($"ATENÇÃO {map}: pedi {name}, drawer ligado={state.On} oclusão={state.Hide}");
                for (int n = 0; n < spots.Count; n++)
                {
                    var v = spots[n]; R.Free = (v.At, v.Yaw, v.Pitch, 75); await Frame(Settle); var t = new Tally(); for (int i = 0; i < Frames; i++) { await Awaitable.NextFrameAsync(); t.Take(); }
                    var m = t.V.Select(Mid).ToArray(); mids[k].Add(m); mem[k].Add(new[] { Mb(memory), Mb(video) }); all[k].Add(t); t.End();
                    csv.WriteLine(string.Join(",", new[] { map, n.ToString(), name, round.ToString(), F(m[0]), F(Worst(t.V[0])) }.Concat(m.Skip(1).Select(F)).Concat(mem[k].Last().Select(F)))); csv.Flush();
                    if (round == 0) { ScreenCapture.CaptureScreenshot($"{folder}/{map}_{n}_{name}.png"); await Frame(4); }
                }
            }
            say($"\n== {map}: {R.Stage.GetComponentsInChildren<MeshRenderer>().Length} malhas, {spots.Count} vistas x 2 passadas x {Frames} quadros");
            say("modo | quadro média / 1% pior | por vista (média das medianas): quadro, principal, render, placa, Main Thread, Render Thread | desenhos | setpass | mil triângulos | memória MB | placa MB");
            for (int k = 0; k < Kinds.Length; k++)
            {
                double M(int i) => mids[k].Average(a => a[i]);
                say($"{Kinds[k].Name} | {F(Mean(all[k].V[0]))} / {F(Worst(all[k].V[0]))} | {F(M(0))}, {F(M(1))}, {F(M(2))}, {F(M(3))}, {F(M(4))}, {F(M(5))} | {M(6):0} | {M(7):0} | {M(8):0} | {mem[k].Average(a => a[0]):0} | {mem[k].Average(a => a[1]):0}");
                say($"{Kinds[k].Name} | todos os quadros, média / 1% pior: principal {F(Mean(all[k].V[1]))} / {F(Worst(all[k].V[1]))}, render {F(Mean(all[k].V[2]))} / {F(Worst(all[k].V[2]))}, placa {F(Mean(all[k].V[3]))} / {F(Worst(all[k].V[3]))}");
                say($"{Kinds[k].Name} | marcadores, ms por quadro: {all[k].Marks()}");
            }
            memory.Dispose(); video.Dispose(); R.Free = null; Time.timeScale = 1; H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        // ---------------------------------------------------------------- quadros lentos

        private static bool _profile;

        /// <summary>Todos os marcadores de tempo, somados por quadro.</summary>
        private static List<(string, ProfilerRecorder)> Watch()
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all); var l = new List<(string, ProfilerRecorder)>();
            foreach (var h in all)
            {
                var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                l.Add((d.Name, new ProfilerRecorder(h, 1, ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.StartImmediately)));
            }
            return l;
        }

        private static string Top(List<(string Name, ProfilerRecorder R)> watch) => watch == null ? "" : string.Join("; ", watch.Select(x => (x.Name, Ms: x.R.LastValue * 1e-6)).Where(x => x.Ms > 5 && x.Name.IndexOf("Semaphore", StringComparison.Ordinal) < 0 && x.Name != "Idle").OrderByDescending(x => x.Ms).Take(14).Select(x => $"{x.Name} {x.Ms:0}"));

        [StructLayout(LayoutKind.Sequential)]
        private struct Counters { public uint Size, Faults; public UIntPtr PeakSet, Set, PeakPaged, Paged, PeakNonPaged, NonPaged, Pagefile, PeakPagefile; }
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")] private static extern bool GetProcessMemoryInfo(IntPtr process, out Counters c, uint size);
        /// <summary>Falhas de página do processo desde que abriu e o conjunto de trabalho em MB.</summary>
        private static (uint Faults, ulong Set) Memory2() => GetProcessMemoryInfo(GetCurrentProcess(), out var c, (uint)Marshal.SizeOf<Counters>()) ? (c.Faults, c.Set.ToUInt64() >> 20) : (0u, 0ul);

        [StructLayout(LayoutKind.Sequential)]
        private struct Ram { public uint Size, Load; public ulong Total, Free, TotalPage, FreePage, TotalVirtual, FreeVirtual, Extended; }
        [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref Ram r);
        private static ulong FreeMb() { var r = new Ram { Size = (uint)Marshal.SizeOf<Ram>() }; return GlobalMemoryStatusEx(ref r) ? r.Free >> 20 : 0; }

        // ---------------------------------------------------------------- passeio

        /// <summary>Em cada mapa e clima: as vistas fixas, granadas de todo tipo nos objetos e todas as armas na mão. Com -benchtrace, grava o que uma partida pode pedir.</summary>
        private static async Awaitable Tour(string[] maps, Action<string> say)
        {
            var skies = (Deadlock.UI.MatchWeather[])Enum.GetValues(typeof(Deadlock.UI.MatchWeather)); var rng = new System.Random(5);
            for (int m = 0; m < maps.Length; m++)
            {
                await Open(maps[m], 8, skies[m % skies.Length]); say($"passeio: {skies[m % skies.Length]}, {_opened}"); await Frame(30);
                foreach (var v in Views(9)) { R.Free = (v.At, v.Yaw, v.Pitch, 75); await Frame(20); } R.Free = null;
                var bombs = (GrenadeId[])Enum.GetValues(typeof(GrenadeId)); var guns = Weapons.All.ToArray(); float end = Time.unscaledTime + 30, next = 0; int n = 0;
                while (Time.unscaledTime < end && !R.Over)
                {
                    if (Time.unscaledTime >= next)
                    {
                        next = Time.unscaledTime + 1; R.Gun.SetWeapon(guns[n % guns.Length].Id); var props = R.Sim.Fixtures.Loose.Where(o => !o.Held).ToList(); var id = bombs[n++ % bombs.Length]; var me = R.Sim.Player.Pos;
                        // Uma no objeto sorteado e outra perto de quem joga, para aparecer na tela.
                        if (Grenades.All.Any(g => g.Id == id)) { if (props.Count > 0) { var p = R.Sim.Level.Props[props[rng.Next(props.Count)].Prop].P; var at = new Vec3(p.X, p.Y + 1.2f, p.Z); R.Sim.Grenades.Throw(id, at, at, new Vec3(0, 1, 0)); } var by = new Vec3(me.X + 4, me.Y + 1.5f, me.Z); R.Sim.Grenades.Throw(id, by, by, new Vec3(0, 1, 0)); }
                    }
                    await Awaitable.NextFrameAsync();
                }
            }
        }

        // ---------------------------------------------------------------- teto de quadros

        /// <summary>No menu, mexe em tudo que o jogo pode usar para segurar o quadro. Se a mediana não muda, o teto é de fora.</summary>
        private static async Awaitable Pacing(Action<string> say)
        {
            var cam = H.S.Camera; var ui = H.S.Ui.Root;
            async Awaitable Take(string name)
            {
                await Frame(60); var l = new List<double>(); for (int i = 0; i < 200; i++) { await Awaitable.NextFrameAsync(); l.Add(Time.unscaledDeltaTime * 1000); }
                say($"ritmo | {name} | mediana {F(Mid(l))} ms, menor {F(l.Min())} | {Screen.width}x{Screen.height} {Screen.fullScreenMode} | teto {Application.targetFrameRate}, sincronia {QualitySettings.vSyncCount}, fila {QualitySettings.maxQueuedFrames}, intervalo de desenho {OnDemandRendering.renderFrameInterval}");
            }
            say("\n== ritmo"); await Take("menu");
            cam.enabled = false; ui.style.display = UnityEngine.UIElements.DisplayStyle.None; await Take("sem câmera nem interface");
            Application.targetFrameRate = 240; await Take("vazio, teto 240"); Application.targetFrameRate = 30; await Take("vazio, teto 30"); Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1; await Take("vazio, sincronia 1"); QualitySettings.vSyncCount = 0;
            int queued = QualitySettings.maxQueuedFrames; foreach (int q in new[] { 1, 4 }) { QualitySettings.maxQueuedFrames = q; await Take("vazio, fila " + q); } QualitySettings.maxQueuedFrames = queued;
            Screen.SetResolution(640, 360, FullScreenMode.Windowed); await Take("vazio, janela 640x360");
            Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow); await Frame(30); cam.enabled = true; ui.style.display = UnityEngine.UIElements.DisplayStyle.Flex; await Take("menu de novo");
        }

        // ---------------------------------------------------------------- variantes

        /// <summary>Todo nível gráfico com toda opção de sombra, com e sem o corte de SSAO do ajuste automático. Com strict matching, variante que falta vira erro.</summary>
        private static async Awaitable Variants(string folder, Action<string> say, Dictionary<string, int> seen)
        {
            await Open("warehouse", 4); await Awaitable.WaitForSecondsAsync(1); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var spot = Views(3)[0]; H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; Time.timeScale = 0.001f;
            const BindingFlags all = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var dir = H.S.Graphics; var gov = dir.Governor; var type = typeof(Deadlock.Render.GraphicsDirector);
            var order = (Deadlock.Render.Cut[])typeof(Deadlock.Render.Governor).GetField("order", all).GetValue(gov); var count = typeof(Deadlock.Render.Governor).GetProperty("CutCount");
            var total = new HashSet<string>(); say("\n== variantes");
            foreach (var q in new[] { QualityTier.Low, QualityTier.Medium, QualityTier.High, QualityTier.Ultra }) foreach (var sh in (ShadowLevel[])Enum.GetValues(typeof(ShadowLevel))) foreach (bool cut in new[] { false, true })
            {
                var s = H.Settings.Clone(); s.Quality = q; s.Shadows = sh; H.ApplySettings(s); R.Free = (spot.At, spot.Yaw, spot.Pitch, 75);
                if (cut) { order[0] = Deadlock.Render.Cut.Ao; count.SetValue(gov, 1); type.GetMethod("Cuts", all).Invoke(dir, null); }
                HashSet<string> before; lock (seen) before = new HashSet<string>(seen.Keys); int had; lock (seen) had = seen.Values.Sum();
                await Frame(30); var a = QualitySettings.renderPipeline; object Read(string name) => a.GetType().GetProperty(name).GetValue(a);
                List<string> news; int now; lock (seen) { news = seen.Keys.Where(k => !before.Contains(k)).ToList(); now = seen.Values.Sum(); }
                string line = $"{q} sombra {sh}{(cut ? " corte SSAO" : "")} | cascatas {Read("shadowCascadeCount")}, sombra de lâmpada {Read("supportsAdditionalLightShadows")}, SSAO na build {Shader.IsKeywordEnabled("_SCREEN_SPACE_OCCLUSION")} | mensagens {now - had}"; say(line); foreach (var k in news) say("    " + k);
                if (sh == ShadowLevel.Auto || sh == ShadowLevel.High && q == QualityTier.Low) { ScreenCapture.CaptureScreenshot($"{folder}/var_{q}_{sh}{(cut ? "_corte" : "")}.png"); await Frame(4); }
                if (cut) { count.SetValue(gov, 0); type.GetMethod("Cuts", all).Invoke(dir, null); }
            }
            R.Free = null; Time.timeScale = 1; H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        // ---------------------------------------------------------------- partida

        /// <summary>Partida de robôs com granadas nos objetos, para achar engasgo e erro. A primeira, de aquecimento, não conta.</summary>
        private static async Awaitable Live(string folder, string map, float seconds, int plain, Action<string> say)
        {
            say($"\n== partida em {map}, 8 contra 8, {seconds:0} s por rodada, uma granada a cada 1,5 s");
            File.WriteAllText(folder + "/lentos.txt", ""); List<(string, ProfilerRecorder)> watch = null;
            if (_profile) { Profiler.maxUsedMemory = 256 * 1024 * 1024; Profiler.logFile = folder + "/prof.raw"; Profiler.enableBinaryLog = true; Profiler.enabled = true; }
            var rounds = plain > 0 ? Enumerable.Range(1, plain).Select(i => (true, seconds, "partida " + i)).ToArray() : new[] { (true, 15f, "aquecimento"), (false, seconds, "sem 1"), (true, seconds, "com 1"), (true, seconds, "com 2"), (false, seconds, "sem 2") };
            foreach (var (on, span, label) in rounds)
            {
                await Open(map, 8); say($"{label}: {_opened}"); if (plain == 0) { Set(on, false); await Frame(60); } var t = new Tally(); var events = new Dictionary<string, int>(); var fresh = new Dictionary<string, int>();
                R.Happened += e => { string n = e.GetType().Name; events[n] = events.TryGetValue(n, out int c) ? c + 1 : 1; fresh[n] = fresh.TryGetValue(n, out c) ? c + 1 : 1; Profiler.BeginSample("ev:" + n); Profiler.EndSample(); };
                if (label != "aquecimento" && watch == null) watch = Watch(); // depois do aquecimento os marcadores já existem
                var rng = new System.Random(3); float end = Time.unscaledTime + span, next = 0; int thrown = 0; var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); double alloc = 0;
                uint faults = Memory2().Faults; int collections = GC.CollectionCount(0); float start = Time.unscaledTime; int made = 0;
                while (Time.unscaledTime < end && !R.Over)
                {
                    if (Time.unscaledTime >= next)
                    {
                        next = Time.unscaledTime + 1.5f; var props = R.Sim.Fixtures.Loose.Where(o => !o.Held).ToList();
                        if (props.Count > 0) { var p = R.Sim.Level.Props[props[rng.Next(props.Count)].Prop].P; var at = new Vec3(p.X, p.Y + 1.2f, p.Z); R.Sim.Grenades.Throw(++thrown % 4 == 0 ? GrenadeId.Smoke : GrenadeId.Frag, at, at, new Vec3(0, 1, 0)); }
                    }
                    await Awaitable.NextFrameAsync(); t.Take(); alloc += gc.Valid ? gc.LastValue : 0; made++;
                    var (f2, ws) = Memory2(); int c2 = GC.CollectionCount(0); float ms = Time.unscaledDeltaTime * 1000;
                    if (ms > 33) File.AppendAllText(folder + "/lentos.txt", $"{DateTime.Now:HH:mm:ss.fff} {label} q{made} t={Time.unscaledTime - start:0.0}s {ms:0} ms | falhas de página {f2 - faults} | conjunto {ws} MB | coletas {c2 - collections} | eventos {string.Join(",", fresh.Select(e => e.Key + ":" + e.Value))} | {Top(watch)}\n");
                    faults = f2; collections = c2; fresh.Clear();
                }
                var f = t.V[0]; var state = State(); ScreenCapture.CaptureScreenshot($"{folder}/partida_{label.Replace(' ', '_')}.png"); await Frame(4);
                say($"{label} (drawer {state.On}) | quadros {f.Count} | quadro {F(Mean(f))} / 1% {F(Worst(f))} / maior {F(f.Count > 0 ? f.Max() : -1)} | >33 ms {f.Count(x => x > 33)} | principal {F(Mean(t.V[1]))} / {F(Worst(t.V[1]))} | render {F(Mean(t.V[2]))} / {F(Worst(t.V[2]))} | placa {F(Mean(t.V[3]))} | desenhos {Mean(t.V[6]):0} | lixo {alloc / 1024 / Math.Max(1, f.Count):0.0} KB/quadro | granadas {thrown}");
                say($"{label} eventos: " + string.Join(", ", events.OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value}"))); t.End(); gc.Dispose();
            }
            if (_profile) { Profiler.enabled = false; Profiler.enableBinaryLog = false; Profiler.logFile = ""; }
            if (watch != null) foreach (var (_, r) in watch) r.Dispose();
        }
    }
}
#endif
