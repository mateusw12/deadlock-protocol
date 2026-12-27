using System; using System.IO; using System.Linq; using System.Collections.Generic; using Deadlock.Core; using Deadlock.Game; using Deadlock.Render; using Deadlock.UI; using UnityEngine; using UnityEngine.Profiling; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos da água e da neve na lente e custo dos passes no Médio. As opções voltam como estavam; nada é gravado.
/// Em Play Mode: u.sh script run --file ../tools/unity/game/Lens.cs --entry Lens.Run --args '["C:/pasta/fim.txt","C:/pasta","warehouse"]'; o arquivo termina em FIM.</summary>
public static class Lens
{
    sealed class Look : IDriver { public float Yaw, Pitch; public void Drive(MatchRun run, PlayerInput input, float dt) { input.Yaw = Yaw; input.Pitch = Pitch; } }
    public static string Run(string file, string folder, string level) { Directory.CreateDirectory(folder); File.WriteAllText(file, ""); Go(file, folder, level); return "indo"; }
    static async void Go(string file, string folder, string level)
    {
        var h = GameHost.I; var look = new Look(); var log = new List<string>();
        try
        {
            void Set(bool lens, bool reduce) { var g = h.Settings.Clone(); g.Quality = QualityTier.Medium; g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; g.LensDrops = lens; g.ReduceEffects = reduce; h.S.Graphics.Apply(g); }
            async Awaitable Wait(float s) => await Awaitable.WaitForSecondsAsync(s);
            async Awaitable Snap(string n)
            {
                var eye = h.S.Camera.transform;
                var sound = h.S.Audio.GetComponentsInChildren<AudioSource>().Where(a => a.isPlaying && (a.name.StartsWith("rain_") || a.name == "Wind")).Select(a => $"{a.name} {a.volume:0.000}");
                log.Add($"{n}: céu aberto {Weather.Exposed(eye.position)}, olhar y {eye.forward.y:0.00}, molhado {Weather.Wet:0.00}, som [{string.Join("; ", sound)}]");
                ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
            }
            // Quem joga pode nascer dentro de casa: a câmera vai para o céu aberto mais perto.
            bool open = false; Vector3 stand = default; float yaw = 0;
            void Aim(float pitch) { look.Pitch = pitch; h.Run.Free = open ? (stand, yaw, -pitch * Mathf.Rad2Deg, h.Settings.Fov) : null; }
            async Awaitable Start(WeatherKind kind)
            {
                GameHost.Climate = kind; GameHost.Player = () => look; GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; h.StartMatch(s);
                while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); foreach (var e in h.Run.Sim.Enemies) e.Frozen = true; look.Yaw = h.Run.Sim.Player.Yaw; Set(true, false);
                await Wait(0.3f); open = Spot(false, out stand); yaw = h.S.Camera.transform.eulerAngles.y; Aim(0);
            }
            // Ponto sob teto (ou a céu aberto) mais perto de quem joga, na altura dos olhos.
            bool Spot(bool roof, out Vector3 at)
            {
                var from = h.S.Camera.transform.position; at = default; float best = float.MaxValue;
                for (float x = -30; x <= 30; x += 1) for (float z = -30; z <= 30; z += 1)
                {
                    var p = from + new Vector3(x, 0, z); if (x * x + z * z >= best || new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }.Any(o => Weather.Exposed(p + o * (roof ? 1 : 2)) == roof)) continue;
                    if (Physics.CheckSphere(p, 0.3f, Stage.Solid) || !Physics.Raycast(p, Vector3.down, 2.2f, Stage.Solid)) continue; best = x * x + z * z; at = p;
                }
                return best < float.MaxValue;
            }
            async Awaitable Cost(string n)
            {
                var rec = new[] { "Deadlock Lens Copy", "Deadlock Lens" }.Select(x => Sampler.Get(x).GetRecorder()).ToArray(); foreach (var r in rec) if (r.isValid) r.enabled = true;
                var ms = new List<float>(); for (int i = 0; i < 180; i++) { await Awaitable.NextFrameAsync(); long sum = 0; foreach (var r in rec) if (r.isValid) sum += r.gpuElapsedNanoseconds; if (sum > 0) ms.Add(sum * 1e-6f); }
                ms.Sort(); log.Add(ms.Count == 0 ? $"custo {n}: sem medida" : $"custo {n}: mediana {ms[ms.Count / 2]:0.000} ms, p95 {ms[ms.Count * 95 / 100]:0.000} ms, {UnityEngine.Screen.width}x{UnityEngine.Screen.height}, {SystemInfo.graphicsDeviceName}");
            }

            await Start(WeatherKind.Storm); await Wait(3.5f); await Snap("tempestade_ceu"); await Cost("tempestade"); await Wait(1.3f); await Snap("tempestade_ceu_2");
            Aim(0.9f); await Wait(3); await Snap("tempestade_cima"); Aim(-0.9f); await Wait(6); await Snap("tempestade_baixo"); Aim(0); await Wait(3);
            Set(false, false); await Wait(0.5f); await Snap("tempestade_sem_opcao"); Set(true, true); await Wait(3); await Snap("tempestade_reduzido"); Set(true, false); await Wait(3);
            if (Spot(true, out var roof))
            {
                h.Run.Free = (roof, yaw, 0, h.Settings.Fov);
                await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); await Snap("teto_0s"); await Wait(1); await Snap("teto_1s"); await Wait(6); await Snap("teto_7s"); h.Run.Free = null;
            }
            else log.Add("sem ponto sob teto em " + level);
            await Start(WeatherKind.Drizzle); await Wait(4); await Snap("garoa"); Aim(0.6f); await Wait(3); await Snap("garoa_cima");
            await Start(WeatherKind.Snow); await Wait(4); await Snap("neve"); await Cost("neve"); await Wait(1.3f); await Snap("neve_2"); Aim(0.9f); await Wait(3); await Snap("neve_cima");
            await Start(WeatherKind.Clear); await Wait(2); await Snap("seco"); await Cost("seco (não deve ter medida)");
            h.LeaveGame(); h.S.Ui.ShowMenu();
            File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { GameHost.Player = null; GameHost.Climate = null; h.S.Graphics.Apply(h.Settings); }
    }
}
