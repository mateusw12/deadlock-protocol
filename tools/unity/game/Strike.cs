using System; using System.IO; using System.Linq; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Conferência da coronhada em Play Mode, em primeira pessoa e num rival de verdade.</summary>
public static class Strike
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null;

    /// <summary>Coronhada: tecla V com pistola, fuzil, escopeta e metralhadora, fotografada no preparo, no contato e na volta; depois um rival colado na pessoa, até ele bater por conta própria.</summary>
    public static string Run(string folder) { File.Delete(folder + "/coronhada.txt"); GameHost.Player = null; Smash(folder); return "indo"; }
    static async void Smash(string folder)
    {
        var log = new System.Text.StringBuilder(); UnityEngine.InputSystem.Keyboard kb = null; UnityEngine.InputSystem.InputSettings.BackgroundBehavior? oldBack = null; UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode? oldEdit = null;
        try
        {
            var s = H.LastOf(PlayMode.Bomb).Clone(); s.Level = 0; s.PerTeam = s.Rivals = 5; H.StartMatch(s); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); GameHost.Speed = Time.timeScale = 4; while (R.Sim.Bomb.Rules.Phase != Phase.Live) await Awaitable.NextFrameAsync(); GameHost.Speed = Time.timeScale = 1;
            foreach (var e in R.Sim.Enemies) e.Frozen = true; var p = R.Sim.Player; kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("Teclado de teste"); int swings = 0; EnemySwing bot = null; float hurt = 0; R.Happened += e => { if (e is SwingStart w && w.Kind == MeleeKind.Butt) swings++; if (e is EnemySwing b) bot = b; if (e is PlayerHit h) hurt += h.Amount; };
            void Pace(float v) { GameHost.Speed = Time.timeScale = v; }
            async Awaitable Until(float t) { while (R.Sim.Time < t) await Awaitable.NextFrameAsync(); }
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            // Sem foco na janela o Input System descarta teclado, mesmo virtual: o teste não pode depender de quem está na frente.
            async Awaitable<bool> Hits() { int had = swings; UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.V)); for (int i = 0; i < 40 && swings == had; i++) await Awaitable.NextFrameAsync(); UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); await Until(R.Sim.Time + 1.5f); return swings > had; }
            var inp = UnityEngine.InputSystem.InputSystem.settings; string State() => $"foco {Application.isFocused}, teclado ligado {kb.enabled}, mapa ligado {H.S.Ui.Keys.Player.enabled}, tela bloqueia {H.S.Ui.Blocking}, fundo {inp.backgroundBehavior}, editor {inp.editorInputBehaviorInPlayMode}";
            log.AppendLine($"tecla V como está: golpe {await Hits()}; {State()}"); (oldBack, oldEdit) = (inp.backgroundBehavior, inp.editorInputBehaviorInPlayMode); inp.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; inp.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; if (!kb.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(kb);
            log.AppendLine($"tecla V sem depender do foco: golpe {await Hits()}; {State()}");
            foreach (var id in new[] { WeaponId.Pistol, WeaponId.Carbine, WeaponId.Shotgun, WeaponId.Lmg })
            {
                bool side = Weapons.Get(id).Slot == WeaponSlot.Sidearm; p.Equip(new Outfit { Primary = side ? WeaponId.None : id }, _ => { }); R.Gun.SetWeapon(id); await Until(R.Sim.Time + 1.6f); await Snap($"{id}_0_repouso");
                var a = MeleeRules.Butt(Weapons.Get(id)); int had = swings; Pace(0.08f); UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.V)); for (int i = 0; i < 200 && swings == had; i++) await Awaitable.NextFrameAsync(); UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                float t = R.Sim.Time; await Until(t + a.Windup * 0.45f); await Snap($"{id}_1_preparo"); await Until(t + a.Windup); await Snap($"{id}_2_golpe"); await Until(t + a.Windup + 0.09f); await Snap($"{id}_3_contato"); await Until(t + a.Interval * 0.8f); await Snap($"{id}_4_volta"); Pace(1); log.AppendLine($"{id} {p.Weapon.Def.Id}: golpes {swings - had}, preparo {a.Windup}, total {a.Interval}"); await Until(R.Sim.Time + 1);
            }
            var foe = R.Sim.Enemies.First(e => e.Alive && e.Team != Teams.Player); foe.Frozen = false; float y = p.Yaw; var front = new Vec3(p.Pos.X - Mathf.Sin(y) * 1.15f, p.Pos.Y, p.Pos.Z - Mathf.Cos(y) * 1.15f); float from = R.Sim.Time; hurt = 0;
            while (bot == null && R.Sim.Time < from + 25 && p.Alive) { if (Vec3.Distance(foe.Pos, p.Pos) > 1.3f) { foe.Pos = front; foe.Yaw = y + Mathf.PI; } p.Health = 100; await Awaitable.NextFrameAsync(); }
            log.AppendLine($"rival {foe.Def.Kind} {foe.Gun}: {(bot == null ? "NÃO bateu, estado " + foe.State : "bateu depois de " + (R.Sim.Time - from).ToString("0.0") + " s")}");
            if (bot != null)
            {
                float t = R.Sim.Time; Pace(0.08f); var eye = new Vector3(-(p.Pos.X + foe.Pos.X) / 2, p.Pos.Y + 1.5f, (p.Pos.Z + foe.Pos.Z) / 2); var ahead = new Vector3(-(foe.Pos.X - p.Pos.X), 0, foe.Pos.Z - p.Pos.Z).normalized; var right = Vector3.Cross(Vector3.up, ahead); if (Physics.Raycast(eye, right, 2.4f, Deadlock.Game.Stage.Solid)) right = -right; var cam = eye + right * 2.1f; float yaw = Mathf.Atan2(-right.x, -right.z) * Mathf.Rad2Deg; float wind = MeleeRules.Butt(Weapons.Get(foe.Def.Weapon)).Windup * 2;
                await Snap("rival_0_pessoa"); R.Free = (cam, yaw, 6, 60); await Until(t + wind * 0.6f); await Snap("rival_1_preparo"); await Until(t + wind); await Snap("rival_2_golpe"); R.Free = null; await Until(t + wind + 0.08f); await Snap("rival_3_pessoa"); R.Free = (cam, yaw, 6, 60); await Until(t + wind + 0.15f); await Snap("rival_4_contato"); await Until(t + bot.Seconds); R.Free = null; log.AppendLine($"dano recebido no golpe e em volta dele: {hurt:0.0}"); Pace(1);
                // O mesmo corpo, parado, com cada empunhadura: só a pose, vista de lado.
                foe.Frozen = true; foe.Crouched = false; await Until(R.Sim.Time + 0.5f); var rig = UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>().OrderBy(r => (r.transform.position - new Vector3(-foe.Pos.X, foe.Pos.Y, foe.Pos.Z)).sqrMagnitude).First();
                foreach (var id in new[] { WeaponId.Pistol, WeaponId.Carbine, WeaponId.Lmg })
                {
                    rig.Equip(id); await Until(R.Sim.Time + 0.8f); var mid = rig.transform.position + Vector3.up * 1.2f; var off = rig.transform.right; if (Physics.Raycast(mid, off, 2.4f, Deadlock.Game.Stage.Solid)) off = -off; var turn = Quaternion.LookRotation(-off).eulerAngles; R.Free = (mid + off * 2.1f, turn.y, 0, 55); float len = MeleeRules.Butt(Weapons.Get(id)).Interval; await Snap($"pose_{id}_0"); float at = R.Sim.Time; Pace(0.08f); rig.Swing(MeleeKind.Butt, len);
                    await Until(at + len * 0.18f); await Snap($"pose_{id}_1"); await Until(at + len * 0.38f); await Snap($"pose_{id}_2"); Pace(1); await Until(R.Sim.Time + 1);
                }
                R.Free = null;
            }
        }
        catch (Exception e) { log.AppendLine("ERRO " + e); }
        GameHost.Speed = Time.timeScale = 1; if (oldBack.HasValue) { UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = oldBack.Value; UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = oldEdit.Value; } if (kb != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(kb); File.WriteAllText(folder + "/coronhada.txt", log + "FIM");
    }

    /// <summary>Experimenta poses da coronhada longa sem recompilar: cada variante tem 12 números, contato e fim, no lugar dos de GunView.Stock.</summary>
    public static string Try(string folder, string weapons, float[][] variants) { File.Delete(folder + "/variantes.txt"); Vary(folder, weapons.Split(','), variants); return "indo"; }
    static async void Vary(string folder, string[] weapons, float[][] variants)
    {
        try
        {
            GameHost.Player = null; var s = H.LastOf(PlayMode.Bomb).Clone(); s.Level = 0; s.PerTeam = s.Rivals = 5; H.StartMatch(s); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); GameHost.Speed = Time.timeScale = 4; while (R.Sim.Bomb.Rules.Phase != Phase.Live) await Awaitable.NextFrameAsync(); GameHost.Speed = Time.timeScale = 1; foreach (var e in R.Sim.Enemies) e.Frozen = true;
            var stock = (float[][])typeof(GunView).GetField("Stock", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null); var keep = stock.Select(x => (float[])x.Clone()).ToArray(); async Awaitable Until(float t) { while (R.Sim.Time < t) await Awaitable.NextFrameAsync(); }
            foreach (var w in weapons)
            {
                var id = (WeaponId)Enum.Parse(typeof(WeaponId), w); R.Sim.Player.Equip(new Outfit { Primary = id }, _ => { }); R.Gun.SetWeapon(id); await Until(R.Sim.Time + 1.5f); var a = MeleeRules.Butt(Weapons.Get(id));
                for (int v = 0; v < variants.Length; v++)
                {
                    for (int i = 0; i < 6; i++) { stock[1][i] = variants[v][i]; stock[2][i] = variants[v][6 + i]; } R.Gun.Swing(MeleeKind.Butt, 1, a.Interval, a.Windup); float t = R.Sim.Time; GameHost.Speed = Time.timeScale = 0.08f;
                    foreach (var (n, at) in new[] { ("a", a.Windup * 0.75f), ("b", a.Windup), ("c", a.Windup + 0.1f) }) { await Until(t + at); ScreenCapture.CaptureScreenshot($"{folder}/{w}_{v}{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); } GameHost.Speed = Time.timeScale = 1; await Until(R.Sim.Time + 1.2f);
                }
            }
            for (int k = 0; k < keep.Length; k++) keep[k].CopyTo(stock[k], 0); File.WriteAllText(folder + "/variantes.txt", "FIM");
        }
        catch (Exception e) { File.WriteAllText(folder + "/variantes.txt", "ERRO " + e); } GameHost.Speed = Time.timeScale = 1;
    }
}
