using System; using System.IO; using System.Linq; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Confere na Avenida, com teclado e mouse virtuais: pular muro e janela, marcar inimigo e lugar, tiro que atravessa porta e tapume, caixa de papelão quebrando.</summary>
public static class Feats
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null;
    public static string Run(string folder) { File.WriteAllText(folder + "/lances.txt", ""); GameHost.Player = null; Go(folder, folder + "/lances.txt"); return "indo"; }
    static async void Go(string folder, string file)
    {
        void Say(string s) => File.AppendAllText(file, s + "\n"); Keyboard kb = null; Mouse mouse = null; var inp = InputSystem.settings; var oldBack = inp.backgroundBehavior; var oldEdit = inp.editorInputBehaviorInPlayMode; int bad = 0; string first = ""; void Hear(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) { if (bad++ == 0) first = m.Split('\n')[0]; } } Application.logMessageReceived += Hear;
        try
        {
            var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = Setups.Level("city").Index; s.PerTeam = s.Rivals = 5; s.Weather = Deadlock.UI.MatchWeather.Clear; H.StartMatch(s); await Awaitable.NextFrameAsync(); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume();
            inp.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; inp.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>("Teclado de teste"); mouse = InputSystem.AddDevice<Mouse>("Mouse de teste");
            foreach (var e in R.Sim.Enemies) e.Frozen = true; var p = R.Sim.Player; Vault vault = null; Called call = null; int broke = 0, impacts = 0, jumps = 0; float hurt = 0; R.Happened += e => { if (e is Vault v) vault = v; if (e is Called c) call = c; if (e is PropBreak) broke++; if (e is Impact) impacts++; if (e is Jump) jumps++; };
            async Awaitable Until(float t) { while (R.Sim.Time < t) await Awaitable.NextFrameAsync(); } async Awaitable Wait(float t) => await Until(R.Sim.Time + t); void Pace(float v) => GameHost.Speed = Time.timeScale = v;
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            void Keys(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k)); void Click(bool on) => InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, on));
            void Stand(Vec3 at, Vec3 to) { p.Pos = at; var eye = new Vec3(at.X, at.Y + 1.6f, at.Z); var d = to - eye; R.Input.Yaw = MathF.Atan2(-d.X, -d.Z); R.Input.Pitch = MathF.Atan2(d.Y, MathF.Sqrt(d.X * d.X + d.Z * d.Z)); p.Health = 100; }
            await Wait(1);
            async Awaitable Leap(string name, Vec3 at, Vec3 to)
            {
                vault = null; jumps = 0; Stand(at, to); await Wait(0.6f); await Snap(name + "_0"); Keys(Key.W); await Wait(0.12f); Keys(Key.W, Key.Space); for (int i = 0; i < 60 && vault == null; i++) await Awaitable.NextFrameAsync(); float t = R.Sim.Time; Pace(0.1f); if (vault != null) { await Until(t + vault.Seconds * 0.35f); await Snap(name + "_1"); await Until(t + vault.Seconds * 0.7f); await Snap(name + "_2"); } Pace(1); Keys(); await Wait(0.8f); await Snap(name + "_3"); Say($"{name}: pulo de obstáculo {vault != null}, pulos comuns {jumps}, de {at} para {p.Pos}");
            }
            await Leap("muro", new Vec3(29, 0.05f, 34.6f), new Vec3(29, 1.2f, 30));
            var fix = R.Sim.Fixtures; for (int i = 0; i < fix.Panes.Count; i++) { var d = fix.Panes[i].Def; if (d.P.X > 12 && d.P.X < 15 && MathF.Abs(d.P.Z + 9) < 0.3f && d.P.Y < 3) fix.Stab(d.P, new Vec3(0, 0, -1), new ColliderTag { Pane = i, Prop = -1 }, default); }
            await Leap("janela", new Vec3(13.6f, 0.16f, -7.9f), new Vec3(13.6f, 1.5f, -13));

            // Marcação: inimigo à frente e, passada a pausa, um lugar.
            var foe = R.Sim.Enemies.First(e => e.Team != Teams.Player); Stand(new Vec3(18, 0.16f, -11), new Vec3(20, 1.2f, -19)); foe.Pos = new Vec3(20, 0.16f, -18.6f); await Wait(0.8f); Stand(p.Pos, new Vec3(foe.Pos.X, foe.Pos.Y + 1.2f, foe.Pos.Z)); await Wait(0.2f);
            call = null; Keys(Key.Z); await Wait(0.15f); Keys(); await Wait(0.35f); await Snap("marca_inimigo"); Say(call == null ? "tecla Z no inimigo: NADA" : $"tecla Z no inimigo: Foe {call.Foe} (esperado {foe.Id}), aliados {call.Crew}"); foe.Pos = new Vec3(20, 0.16f, -26); await Wait(6);
            Stand(p.Pos, new Vec3(16.5f, 0.2f, -17)); await Wait(0.2f); call = null; Keys(Key.Z); await Wait(0.15f); Keys(); await Wait(0.35f); await Snap("marca_lugar"); Say(call == null ? "tecla Z no lugar: NADA" : $"tecla Z no lugar: Foe {call.Foe}, lugar {call.P}, aliados {call.Crew}");

            // Tiro atravessando: porta de madeira da frente e tapume de chapa do canteiro.
            p.Equip(new Outfit { Primary = WeaponId.Carbine }, _ => { }); R.Gun.SetWeapon(WeaponId.Carbine); await Wait(1.6f);
            async Awaitable Through(string name, Vec3 at, Vec3 target)
            {
                foe.Pos = target; foe.Health = 100; Stand(at, new Vec3(target.X, target.Y + 1.2f, target.Z)); await Wait(0.7f); foe.Pos = target; float had = foe.Health; impacts = 0; bool seen = R.Sim.Phys.Clear(p.Eye, new Vec3(target.X, target.Y + 1.2f, target.Z), G.Sight | G.Door); await Snap(name + "_0"); Click(true); await Wait(0.35f); Click(false); await Snap(name + "_1"); await Wait(0.3f); Say($"{name}: alvo à vista {seen}, vida do alvo {had:0} para {foe.Health:0}, impactos {impacts}"); if (!foe.Alive) foe = R.Sim.Enemies.First(e => e.Team != Teams.Player && e.Alive);
            }
            await Through("porta", new Vec3(18.4f, 0.16f, -12), new Vec3(18.4f, 0.14f, -7)); await Through("tapume", new Vec3(13, 0.05f, 10), new Vec3(8.6f, 0.14f, 10));

            // Papelão embaixo da escada, a tiros.
            var box = fix.Loose.Where(o => R.Stage.Level.Props[o.Prop].Id == "cardboard_box_01").Select(o => (o.Prop, P: R.Sim.Phys.GetPose(o.Body).Pos)).OrderBy(o => Vec3.Distance(o.P, new Vec3(22.95f, 0.3f, -18.6f))).First(); broke = 0; Stand(new Vec3(21, 0.16f, -16.6f), box.P); await Wait(0.7f); await Snap("papelao_0"); Click(true); float end = R.Sim.Time + 2; while (broke == 0 && R.Sim.Time < end) await Awaitable.NextFrameAsync(); Click(false); await Awaitable.NextFrameAsync(); await Snap("papelao_1"); await Wait(1.2f); await Snap("papelao_2"); Say($"papelão: quebraram {broke}");
            Say($"erros no Console {bad} {first}"); Say("FIM");
        }
        catch (Exception e) { Say("ERRO " + e); }
        Application.logMessageReceived -= Hear; GameHost.Speed = Time.timeScale = 1; inp.backgroundBehavior = oldBack; inp.editorInputBehaviorInPlayMode = oldEdit; if (kb != null) InputSystem.RemoveDevice(kb); if (mouse != null) InputSystem.RemoveDevice(mouse);
    }
}
