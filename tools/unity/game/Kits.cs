using System; using System.IO; using System.Collections.Generic; using System.Linq; using Deadlock.Core; using Deadlock.Game; using Deadlock.UI; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos das armas com acessórios nas mãos do jogador, apoiada e mirando. O perfil volta como estava; nada é gravado.</summary>
public static class Kits
{
    sealed class Aim : IDriver { bool _was; public bool On, Fire, Load; public SlotPick Slot; public float Yaw; public void Drive(MatchRun run, PlayerInput input, float dt) { input.Aim = On; input.Fire = Fire; if (Fire && !_was) input.FireTap = true; _was = Fire; input.Reload |= Load; if (Slot != SlotPick.None) input.Slot = Slot; Load = false; Slot = SlotPick.None; input.Yaw = Yaw; input.Pitch = 0; } }
    static readonly (WeaponId Gun, AttachmentId[] Kit)[] Plan =
    {
        (WeaponId.Carbine, new[] { AttachmentId.Silencer, AttachmentId.Holographic, AttachmentId.VerticalGrip }), (WeaponId.Smg, new[] { AttachmentId.Holographic, AttachmentId.AngledGrip, AttachmentId.Laser }),
        (WeaponId.Battle, new[] { AttachmentId.Scope4, AttachmentId.Bipod, AttachmentId.BigMag }), (WeaponId.Pump, new[] { AttachmentId.VerticalGrip, AttachmentId.LongBarrel, AttachmentId.Laser }), (WeaponId.Lever, new[] { AttachmentId.Scope2, AttachmentId.LightStock }),
        (WeaponId.Shotgun, new[] { AttachmentId.FlashHider, AttachmentId.AngledGrip, AttachmentId.HeavyStock }), (WeaponId.Bullpup, new[] { AttachmentId.Holographic, AttachmentId.VerticalGrip, AttachmentId.LightStock }),
        (WeaponId.Lmg, new[] { AttachmentId.HeavyStock, AttachmentId.Compensator, AttachmentId.Bipod }), (WeaponId.Pdw, new[] { AttachmentId.Holographic, AttachmentId.FlashHider, AttachmentId.FastMag }),
    };
    /// <summary>As seis armas de dezembro, sem acessório.</summary>
    static readonly (WeaponId Gun, AttachmentId[] Kit)[] Fresh = new[] { WeaponId.Magnum, WeaponId.Sawnoff, WeaponId.Grease, WeaponId.Support, WeaponId.Silent, WeaponId.Machete }.Select(g => (g, new AttachmentId[0])).ToArray();
    /// <summary>As seis na mão do jogador: apoiada, mirando, atirando e recarregando.</summary>
    public static string New(string file, string folder, string level) { File.WriteAllText(file, ""); Go(file, folder, level, Fresh); return "indo"; }
    /// <summary>As seis na mão dos soldados, a tela Arsenal e a loja.</summary>
    public static string NewWorld(string file, string folder, string level) { File.WriteAllText(file, ""); GoWorld(file, folder, level, Fresh); return "indo"; }
    public static string Run(string file, string folder, string level) { File.WriteAllText(file, ""); Go(file, folder, level, Plan); return "indo"; }
    /// <summary>A arma com acessórios na mão dos soldados e no chão, a tela Arsenal e a loja da partida.</summary>
    public static string World(string file, string folder, string level) { File.WriteAllText(file, ""); GoWorld(file, folder, level, null); return "indo"; }
    static async void GoWorld(string file, string folder, string level, (WeaponId Gun, AttachmentId[] Kit)[] plan)
    {
        var h = GameHost.I; var was = new Dictionary<WeaponId, AttachmentId[]>(h.Profile.Kits); var parts = new HashSet<AttachmentId>(h.Profile.Parts); var aim = new Aim(); var log = new List<string>(); var made = new List<GameObject>();
        plan ??= Plan.Concat(new (WeaponId Gun, AttachmentId[] Kit)[]
        {
            (WeaponId.Precision, new[] { AttachmentId.Silencer, AttachmentId.Bipod, AttachmentId.LightStock }),
            (WeaponId.Smg, new[] { AttachmentId.Holographic, AttachmentId.Silencer, AttachmentId.HeavyStock }),
            (WeaponId.Pistol, new[] { AttachmentId.Silencer, AttachmentId.RedDot, AttachmentId.Laser }), (WeaponId.Carbine, new AttachmentId[0]),
        }).ToArray();
        try
        {
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            void Ui(string m) => typeof(UiRoot).GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(h.S.Ui, null);
            foreach (var p in Plan) h.Profile.Kits[p.Gun] = p.Kit; foreach (var a in Attachments.All) if ((int)a.Id % 3 != 0) h.Profile.Parts.Add(a.Id);
            Ui("OpenArsenal"); await Awaitable.WaitForSecondsAsync(1); await Snap("arsenal"); Ui("Pop");
            GameHost.Player = () => aim; GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; foreach (var e in r.Sim.Enemies) e.Frozen = true; aim.Yaw = r.Sim.Player.Yaw; await Awaitable.WaitForSecondsAsync(1);
            // Lugar aberto: 5 m livres em volta e céu em cima.
            var me = Map.P(r.Sim.Player.Pos); Vector3 at = me; float best = float.MaxValue;
            for (float x = -40; x <= 40; x += 2) for (float z = -40; z <= 40; z += 2) { var c = me + new Vector3(x, 1, z); if (x * x + z * z >= best || Physics.CheckBox(c + Vector3.up, new Vector3(3, 0.9f, 3), Quaternion.identity, Stage.Solid) || !Physics.Raycast(c, Vector3.down, out var hit, 1.6f, Stage.Solid)) continue; if (Physics.Raycast(c + Vector3.up * 0.5f, -RenderSettings.sun.transform.forward, 200, Stage.Solid)) continue; best = x * x + z * z; at = hit.point; }
            log.Add($"lugar {at}"); int i = 0; var light = RenderSettings.sun.transform.forward; light.y = 0; int side = Mathf.RoundToInt(Mathf.Atan2(light.x, light.z) * Mathf.Rad2Deg); var turn = Quaternion.Euler(0, side, 0);
            foreach (var p in plan)
            {
                var rig = Deadlock.Characters.CharacterRig.Create(i % 2 == 0 ? SquadId.Police : SquadId.Rust, EnemyKind.Scout); made.Add(rig.gameObject); rig.transform.position = at; rig.Drive(new Deadlock.Characters.MoveState { Yaw = side + 90, Grounded = true, Aiming = true });
                rig.Equip(p.Gun, AttachmentRules.Clean(p.Gun, p.Kit)); r.Free = (at + turn * new Vector3(0.35f, 1.5f, -1.1f), side, 0, 50); await Awaitable.WaitForSecondsAsync(0.6f); await Snap($"soldado_{i:00}_{p.Gun}");
                r.Free = (at + turn * new Vector3(0.35f, 1.5f, 1.1f), side + 180, 0, 50); await Awaitable.WaitForSecondsAsync(0.2f); await Snap($"soldado_{i:00}_{p.Gun}_b");
                log.Add($"{p.Gun}: desenhos da arma {rig.Weapon.GetComponentsInChildren<MeshRenderer>().Count(o => o.enabled)}, triângulos dos acessórios {rig.Weapon.GetComponentsInChildren<MeshFilter>().Where(o => o.name == "acessórios").Sum(o => (long)o.sharedMesh.GetIndexCount(0) / 3)}, boca a {rig.Weapon.InverseTransformPoint(rig.Muzzle.position)}"); rig.gameObject.SetActive(false); i++;
            }
            r.Free = null; h.S.Ui.Hud.OpenBuy(); await Awaitable.WaitForSecondsAsync(0.6f); await Snap("loja"); h.S.Ui.Hud.CloseBuy();
            h.LeaveGame(); h.S.Ui.ShowMenu(); File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { foreach (var o in made) if (o != null) UnityEngine.Object.Destroy(o); h.Profile.Kits.Clear(); foreach (var k in was) h.Profile.Kits[k.Key] = k.Value; h.Profile.Parts.Clear(); foreach (var a in parts) h.Profile.Parts.Add(a); GameHost.Player = null; }
    }
    static async void Go(string file, string folder, string level, (WeaponId Gun, AttachmentId[] Kit)[] plan)
    {
        var h = GameHost.I; var was = new Dictionary<WeaponId, AttachmentId[]>(h.Profile.Kits); var aim = new Aim(); var log = new List<string>();
        try
        {
            foreach (var p in plan) h.Profile.Kits[p.Gun] = p.Kit; h.Profile.Kits[WeaponId.Pistol] = new[] { AttachmentId.Silencer, AttachmentId.RedDot }; GameHost.Player = () => aim;
            GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; foreach (var e in r.Sim.Enemies) e.Frozen = true; aim.Yaw = r.Sim.Player.Yaw;
            var on = typeof(MatchRun).GetMethod("On", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); Action<SimEvent> emit = e => on.Invoke(r, new object[] { e });
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            await Awaitable.WaitForSecondsAsync(1.5f);
            foreach (var p in plan)
            {
                var kind = Weapons.Get(p.Gun).Slot; bool blade = kind == WeaponSlot.Melee, small = kind == WeaponSlot.Sidearm;
                r.Sim.Player.Arm(new Arms(kind == WeaponSlot.Primary ? p.Gun : WeaponId.None, small ? p.Gun : WeaponId.Pistol, blade ? p.Gun : WeaponId.Knife, GearId.None), emit); aim.On = false; aim.Slot = blade ? SlotPick.Melee : small ? SlotPick.Sidearm : SlotPick.Primary; await Awaitable.WaitForSecondsAsync(1.6f); await Snap(p.Gun + "_mao");
                aim.On = true; await Awaitable.WaitForSecondsAsync(1.2f); await Snap(p.Gun + "_mira"); aim.Fire = true; await Awaitable.WaitForSecondsAsync(0.15f); await Snap(p.Gun + "_tiro"); aim.Fire = false; await Awaitable.WaitForSecondsAsync(0.4f);
                if (plan == Fresh && blade) { aim.On = false; await Awaitable.WaitForSecondsAsync(1); aim.Fire = true; for (int k = 0; k < 4; k++) { await Awaitable.WaitForSecondsAsync(0.07f); await Snap($"{p.Gun}_golpe{k}"); } aim.Fire = false; }
                else if (plan == Fresh) { aim.On = false; await Awaitable.WaitForSecondsAsync(0.4f); aim.Load = true; float t = r.Sim.Player.Weapon.Def.ReloadTime; for (int k = 0; k < 4; k++) { await Awaitable.WaitForSecondsAsync(t * 0.19f); await Snap($"{p.Gun}_recarga{k}"); } await Awaitable.WaitForSecondsAsync(t * 0.4f); }
                var d = r.Sim.Player.Weapon.Def; log.Add($"{p.Gun}: ficha {string.Join("+", (d.Kit ?? new AttachmentId[0]).Select(x => x.ToString()))}, carga {d.Capacity}, tiro ouvido até {d.Quiet}");
            }
            h.LeaveGame(); h.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(1); await Snap("menu");
            File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { h.Profile.Kits.Clear(); foreach (var k in was) h.Profile.Kits[k.Key] = k.Value; GameHost.Player = null; }
    }
}
