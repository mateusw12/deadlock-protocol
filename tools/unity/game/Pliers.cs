using System; using System.IO; using System.Linq; using System.Reflection; using Deadlock.Core; using Deadlock.Game; using Deadlock.UI; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos do desarme com o kit, em primeira pessoa: põe a bomba plantada na frente de quem joga e segura a tecla. Nada é gravado.
/// Em Play Mode: u.sh script run --file ../tools/unity/game/Pliers.cs --entry Pliers.Run --args '["C:/pasta/fim.txt","C:/pasta","warehouse"]'; o arquivo termina em FIM.</summary>
public static class Pliers
{
    sealed class Hold : IDriver { public bool On; public float Yaw, Pitch; public void Drive(MatchRun run, PlayerInput input, float dt) { input.Interact = On; input.Yaw = Yaw; input.Pitch = Pitch; } }
    public static string Run(string file, string folder, string level) { File.WriteAllText(file, ""); Go(file, folder, level); return "indo"; }
    static async void Go(string file, string folder, string level)
    {
        var h = GameHost.I; var hold = new Hold(); string log = "";
        try
        {
            GameHost.Player = () => hold; GameHost.Seed = 7; var s = h.LastOf(PlayMode.Bomb).Clone(); s.Mode = PlayMode.Bomb; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; foreach (var e in r.Sim.Enemies) e.Frozen = true; var rules = r.Sim.Bomb.Rules; var p = r.Sim.Player;
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; void Put(string n, object v) => typeof(BombMatch).GetProperty(n, Any).SetValue(rules, v);
            hold.Yaw = p.Yaw; hold.Pitch = -1.05f; Put("Attacker", 1); typeof(Fighter).GetProperty("Items").SetValue(rules.Members[0], rules.Members[0].Items.Append(BombRules.Kit).ToArray());
            Put("Bomb", Bomb.Planted(Site.A, new Vec3(p.Pos.X - MathF.Sin(p.Yaw) * 0.8f, p.Pos.Y, p.Pos.Z - MathF.Cos(p.Yaw) * 0.8f))); typeof(BombMatch).GetMethod("Enter", Any).Invoke(rules, new object[] { Phase.Planted, 40.0 });
            await Awaitable.WaitForSecondsAsync(0.8f); hold.On = true; int i = 0;
            foreach (float at in new[] { 0.02f, 0.05f, 0.1f, 0.14f, 0.18f, 0.3f, 0.5f, 0.9f })
            {
                float end = Time.time + 9; while (Time.time < end && !(rules.Action is BombAction a && a.Progress >= at)) await Awaitable.NextFrameAsync();
                log += $"{at}: {(rules.Action is BombAction b ? b.Progress.ToString("0.00") : "sem ação")}\n"; ScreenCapture.CaptureScreenshot($"{folder}/alicate_{i++}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
            }
            await Awaitable.WaitForSecondsAsync(1.5f); log += $"fim: bomba {rules.Bomb.State}\n"; ScreenCapture.CaptureScreenshot($"{folder}/alicate_{i}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
            h.LeaveGame(); h.S.Ui.ShowMenu(); File.WriteAllText(file, log + "FIM");
        }
        catch (Exception e) { File.WriteAllText(file, log + "ERRO " + e); }
        finally { GameHost.Player = null; }
    }
}
