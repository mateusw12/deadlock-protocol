using System; using System.IO; using System.Collections.Generic; using System.Linq; using Deadlock.Core; using Deadlock.Game; using Deadlock.UI; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos das armas com acessórios nas mãos do jogador, apoiada e mirando. O perfil volta como estava; nada é gravado.</summary>
public static class Kits
{
    sealed class Aim : IDriver { public bool On, Fire; public float Yaw; public void Drive(MatchRun run, PlayerInput input, float dt) { input.Aim = On; input.Fire = Fire; input.Yaw = Yaw; input.Pitch = 0; } }
    static readonly (WeaponId Gun, AttachmentId[] Kit)[] Plan =
    {
        (WeaponId.Carbine, new[] { AttachmentId.Silencer, AttachmentId.Holographic, AttachmentId.VerticalGrip }), (WeaponId.Smg, new[] { AttachmentId.Scope2, AttachmentId.AngledGrip, AttachmentId.Laser }),
        (WeaponId.Battle, new[] { AttachmentId.Scope4, AttachmentId.Bipod, AttachmentId.BigMag }), (WeaponId.Pump, new[] { AttachmentId.RedDot, AttachmentId.LongBarrel, AttachmentId.Laser }),
        (WeaponId.Lmg, new[] { AttachmentId.Scope2, AttachmentId.Compensator, AttachmentId.Bipod }), (WeaponId.Pdw, new[] { AttachmentId.Scope2, AttachmentId.FlashHider, AttachmentId.FastMag }),
    };
    public static string Run(string file, string folder, string level) { File.WriteAllText(file, ""); Go(file, folder, level); return "indo"; }
    static async void Go(string file, string folder, string level)
    {
        var h = GameHost.I; var was = new Dictionary<WeaponId, AttachmentId[]>(h.Profile.Kits); var aim = new Aim(); var log = new List<string>();
        try
        {
            foreach (var p in Plan) h.Profile.Kits[p.Gun] = p.Kit; h.Profile.Kits[WeaponId.Pistol] = new[] { AttachmentId.Silencer, AttachmentId.RedDot }; GameHost.Player = () => aim;
            GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; foreach (var e in r.Sim.Enemies) e.Frozen = true; aim.Yaw = r.Sim.Player.Yaw;
            var on = typeof(MatchRun).GetMethod("On", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); Action<SimEvent> emit = e => on.Invoke(r, new object[] { e });
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            await Awaitable.WaitForSecondsAsync(1.5f);
            foreach (var p in Plan)
            {
                r.Sim.Player.Arm(new Arms(p.Gun, WeaponId.Pistol, GearId.None), emit); aim.On = false; await Awaitable.WaitForSecondsAsync(1.6f); await Snap(p.Gun + "_mao");
                aim.On = true; await Awaitable.WaitForSecondsAsync(1.2f); await Snap(p.Gun + "_mira"); aim.Fire = true; await Awaitable.WaitForSecondsAsync(0.15f); await Snap(p.Gun + "_tiro"); aim.Fire = false; await Awaitable.WaitForSecondsAsync(0.4f);
                var d = r.Sim.Player.Weapon.Def; log.Add($"{p.Gun}: ficha {string.Join("+", (d.Kit ?? new AttachmentId[0]).Select(x => x.ToString()))}, carga {d.Capacity}, tiro ouvido até {d.Quiet}");
            }
            h.LeaveGame(); h.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(1); await Snap("menu");
            File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { h.Profile.Kits.Clear(); foreach (var k in was) h.Profile.Kits[k.Key] = k.Value; GameHost.Player = null; }
    }
}
