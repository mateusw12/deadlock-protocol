using System; using System.IO; using System.Linq; using System.Collections.Generic; using Deadlock.Core; using Deadlock.Game; using Deadlock.Render; using Deadlock.UI; using UnityEngine; using UnityEngine.Profiling; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos do visor noturno (colocar, ligar, escuro, claro, clarão, tirar, loja) e custo dos passes no Médio. As opções voltam como estavam; nada é gravado.
/// Em Play Mode: u.sh script run --file ../tools/unity/game/Visor.cs --entry Visor.Run --args '["C:/pasta/fim.txt","C:/pasta","warehouse"]'; o arquivo termina em FIM.</summary>
public static class Visor
{
    sealed class Look : IDriver { public float Yaw, Pitch; public bool Tap, Fire; public void Drive(MatchRun run, PlayerInput input, float dt) { input.Yaw = Yaw; input.Pitch = Pitch; input.Fire = Fire; if (Tap) input.Visor = true; Tap = false; } }
    public static string Run(string file, string folder, string level) { Directory.CreateDirectory(folder); File.WriteAllText(file, ""); Go(file, folder, level); return "indo"; }
    static async void Go(string file, string folder, string level)
    {
        var h = GameHost.I; var look = new Look(); var log = new List<string>();
        try
        {
            void Set(bool reduce) { var g = h.Settings.Clone(); g.Quality = QualityTier.Medium; g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; g.ReduceEffects = reduce; h.S.Graphics.Apply(g); }
            async Awaitable Wait(float s) => await Awaitable.WaitForSecondsAsync(s);
            async Awaitable Frame() => await Awaitable.NextFrameAsync();
            Player Me() => h.Run.Sim.Player;
            async Awaitable Snap(string n) { var p = Me(); log.Add($"{n}: visor {p.Visor:0.00} {(p.VisorOn ? "baixando/ligado" : "levantando/fora")}, tiros {p.Shots}"); ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Frame(); await Frame(); }
            async Awaitable Until(Func<bool> ok) { for (int i = 0; i < 3000 && !ok(); i++) await Frame(); }
            async Awaitable Start(PlayMode mode)
            {
                GameHost.Climate = WeatherKind.Clear; GameHost.Player = () => look; GameHost.Seed = 7; var s = h.LastOf(mode).Clone(); s.Mode = mode; s.Level = Setups.Level(level).Index; s.Players = 2; h.StartMatch(s);
                while (!h.Ready) await Frame(); h.S.Ui.ShowGame(); h.Resume(); foreach (var e in h.Run.Sim.Enemies) e.Frozen = true; look.Yaw = h.Run.Sim.Player.Yaw; Set(false); await Wait(1);
            }
            // Leva quem joga para o ponto sob teto (ou a céu aberto) mais perto e olha para o lado mais fundo.
            async Awaitable Stand(bool roof)
            {
                var from = h.S.Camera.transform.position; var at = from; float best = float.MaxValue;
                for (float x = -35; x <= 35; x += 1) for (float z = -35; z <= 35; z += 1)
                {
                    var q = from + new Vector3(x, 0, z); if (x * x + z * z >= best || new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }.Any(o => Weather.Exposed(q + o * (roof ? 2 : 3)) == roof)) continue;
                    if (Physics.CheckSphere(q, 0.5f, Stage.Solid) || !Physics.Raycast(q, Vector3.down, 2.2f, Stage.Solid)) continue; best = x * x + z * z; at = q;
                }
                float far = -1, yaw = 0; for (int a = 0; a < 360; a += 15) { var d = Quaternion.Euler(0, a, 0) * Vector3.forward; float f = Physics.Raycast(at, d, out var hit, 60, Stage.Solid) ? hit.distance : 60; if (f > far) { far = f; yaw = a; } }
                var p = Me(); p.Pos = new Vec3(-at.x, at.y - (p.EyeY - p.Pos.Y), at.z); p.Vel = Vec3.Zero;
                // Direção no Unity (seno, 0, cosseno) para a guinada do Core, onde 0 olha para -Z e x é espelhado.
                look.Yaw = Mathf.Atan2(Mathf.Sin(yaw * Mathf.Deg2Rad), -Mathf.Cos(yaw * Mathf.Deg2Rad)); look.Pitch = 0;
                await Wait(1.2f); log.Add($"ponto {(roof ? "coberto" : "aberto")}: {h.S.Camera.transform.position}, fundo {far:0} m");
            }
            async Awaitable Cost(string n)
            {
                var rec = new[] { "Deadlock Night Copy", "Deadlock Night", "Deadlock Night Over" }.Select(x => Sampler.Get(x).GetRecorder()).ToArray(); foreach (var r in rec) if (r.isValid) r.enabled = true;
                var ms = new List<float>(); for (int i = 0; i < 180; i++) { await Frame(); long sum = 0; foreach (var r in rec) if (r.isValid) sum += r.gpuElapsedNanoseconds; if (sum > 0) ms.Add(sum * 1e-6f); }
                ms.Sort(); log.Add(ms.Count == 0 ? $"custo {n}: sem medida" : $"custo {n}: mediana {ms[ms.Count / 2]:0.000} ms, p95 {ms[ms.Count * 95 / 100]:0.000} ms, {UnityEngine.Screen.width}x{UnityEngine.Screen.height}, {SystemInfo.graphicsDeviceName}");
            }

            await Start(PlayMode.FreeForAll);
            var shop = h.Run.Sim.Humans[0].Shop; shop.Money = 5000; log.Add("compra na partida livre: " + shop.Purchase("nvg")); await Wait(0.3f);
            await Stand(true); await Snap("01_escuro_sem_visor");
            // Devagar, para a foto pegar cada ponto do movimento.
            Time.timeScale = 0.12f; look.Tap = true; look.Fire = true;
            foreach (var (k, n) in new[] { (0.12f, "02_colocar_maos"), (0.4f, "03_colocar_testa"), (0.62f, "04_colocar_meio"), (0.82f, "05_colocar_olhos") }) { await Until(() => Me().Visor >= k); await Snap(n); }
            look.Fire = false;
            await Until(() => Me().Visor >= 1); await Wait(0.05f); await Snap("06_apagado"); await Wait(0.12f); await Snap("07_pico");
            Time.timeScale = 1; await Wait(1.2f); await Snap("08_ligado_escuro"); await Wait(0.3f); await Snap("09_ligado_escuro_b"); await Cost("ligado");
            await Stand(false); await Snap("10_ligado_claro");
            look.Pitch = 0.5f; await Wait(0.6f); await Snap("11_ligado_ceu"); look.Pitch = 0;
            await Stand(true);
            var eye = Me().Eye; var fwd = new Vec3(-Mathf.Sin(look.Yaw), 0, -Mathf.Cos(look.Yaw));
            typeof(Simulation).GetMethod("Flash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(h.Run.Sim, new object[] { eye + fwd * 2.5f, h.Run.Sim.Me });
            await Wait(0.25f); await Snap("12_clarao"); await Wait(1.4f); await Snap("13_clarao_passando"); await Wait(4);
            Time.timeScale = 0.12f; look.Tap = true;
            await Wait(0.06f); await Snap("14_tirar_apagando");
            foreach (var (k, n) in new[] { (0.65f, "15_tirar_meio"), (0.3f, "16_tirar_testa") }) { await Until(() => Me().Visor <= k); await Snap(n); }
            await Until(() => Me().Visor <= 0); Time.timeScale = 1; await Wait(0.15f); await Snap("17_readaptando"); await Wait(1.6f); await Snap("18_normal"); await Cost("desligado (não deve ter medida)");
            Set(true); look.Tap = true; await Wait(2); await Snap("19_reduzido_ligado");
            await Start(PlayMode.Bomb); var bomb = h.Run.Sim.Bomb; h.S.Ui.Hud.OpenBuy(); await Wait(0.8f); await Snap("20_loja");
            log.Add("compra na bomba: " + bomb.Purchase("nvg")); await Wait(0.8f); await Snap("21_loja_comprado");
            h.LeaveGame(); h.S.Ui.ShowMenu();
            File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { Time.timeScale = 1; GameHost.Player = null; GameHost.Climate = null; h.S.Graphics.Apply(h.Settings); }
    }
}
