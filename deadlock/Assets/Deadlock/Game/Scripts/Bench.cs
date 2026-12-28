#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Deadlock.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Random = UnityEngine.Random;
using PlayMode = Deadlock.UI.PlayMode;

namespace Deadlock.Game
{
    /// <summary>
    /// Medição dentro da build, só com o argumento: -bench &lt;pasta&gt; [-benchmaps warehouse,city] [-benchtier High] [-benchlive warehouse] [-benchseconds 40].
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
                H.ApplySettings(new GameSettings { Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier), Mode = PerfMode.Performance, FpsLimit = 0, VSync = false, AutoResolution = false, Resolution = 1, Width = 1920, Height = 1080, Fullscreen = true, DynamicWeather = false });
                for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync();
                Say($"{SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.processorType}, {Screen.width}x{Screen.height}, nível {tier}, build {(Application.isEditor ? "não (Editor)" : "de desenvolvimento")}, teto {Application.targetFrameRate}, sincronia {QualitySettings.vSyncCount}");
                var frames = new StreamWriter(folder + "/vistas.csv", false); frames.WriteLine("mapa,vista,modo,passada,quadro,pior1,principal,render,placa,main_thread,render_thread,desenhos,setpass,mil_tri,memoria_mb,placa_mb");
                foreach (var map in Arg(args, "-benchmaps", "warehouse,city,village,ruins").Split(',').Where(m => m.Length > 0)) await Compare(folder, map, Say, frames);
                frames.Dispose();
                if (live.Length > 0 && live != "none") await Live(folder, live, float.Parse(Arg(args, "-benchseconds", "40"), C), Say);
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

        private static async Awaitable Open(string map, int each)
        {
            var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Array.FindIndex(Levels.All().ToArray(), l => l.Id == map); if (s.Level < 0) throw new ArgumentException("mapa " + map);
            s.PerTeam = s.Rivals = each; s.Weather = Deadlock.UI.MatchWeather.Clear; GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); H.StartMatch(s);
            await Awaitable.NextFrameAsync(); float end = Time.realtimeSinceStartup + 180; while (!H.Ready) { if (Time.realtimeSinceStartup > end) throw new TimeoutException("não carregou " + map); await Awaitable.NextFrameAsync(); }
            H.S.Ui.ShowGame(); H.Resume();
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

        // ---------------------------------------------------------------- partida

        /// <summary>Partida de robôs com granadas nos objetos, para achar engasgo e erro. A primeira, de aquecimento, não conta.</summary>
        private static async Awaitable Live(string folder, string map, float seconds, Action<string> say)
        {
            say($"\n== partida em {map}, 8 contra 8, {seconds:0} s por rodada, uma granada a cada 1,5 s");
            foreach (var (on, span, label) in new[] { (true, 15f, "aquecimento"), (false, seconds, "sem 1"), (true, seconds, "com 1"), (true, seconds, "com 2"), (false, seconds, "sem 2") })
            {
                await Open(map, 8); Set(on, false); await Frame(60); var t = new Tally(); var events = new Dictionary<string, int>(); R.Happened += e => { string n = e.GetType().Name; events[n] = events.TryGetValue(n, out int c) ? c + 1 : 1; };
                var rng = new System.Random(3); float end = Time.unscaledTime + span, next = 0; int thrown = 0; var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); double alloc = 0;
                while (Time.unscaledTime < end && !R.Over)
                {
                    if (Time.unscaledTime >= next)
                    {
                        next = Time.unscaledTime + 1.5f; var props = R.Sim.Fixtures.Loose.Where(o => !o.Held).ToList();
                        if (props.Count > 0) { var p = R.Sim.Level.Props[props[rng.Next(props.Count)].Prop].P; var at = new Vec3(p.X, p.Y + 1.2f, p.Z); R.Sim.Grenades.Throw(++thrown % 4 == 0 ? GrenadeId.Smoke : GrenadeId.Frag, at, at, new Vec3(0, 1, 0)); }
                    }
                    await Awaitable.NextFrameAsync(); t.Take(); alloc += gc.Valid ? gc.LastValue : 0;
                }
                var f = t.V[0]; var state = State(); ScreenCapture.CaptureScreenshot($"{folder}/partida_{label.Replace(' ', '_')}.png"); await Frame(4);
                say($"{label} (drawer {state.On}) | quadros {f.Count} | quadro {F(Mean(f))} / 1% {F(Worst(f))} / maior {F(f.Count > 0 ? f.Max() : -1)} | >33 ms {f.Count(x => x > 33)} | principal {F(Mean(t.V[1]))} / {F(Worst(t.V[1]))} | render {F(Mean(t.V[2]))} / {F(Worst(t.V[2]))} | placa {F(Mean(t.V[3]))} | desenhos {Mean(t.V[6]):0} | lixo {alloc / 1024 / Math.Max(1, f.Count):0.0} KB/quadro | granadas {thrown}");
                say($"{label} eventos: " + string.Join(", ", events.OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value}"))); t.End(); gc.Dispose();
            }
        }
    }
}
#endif
