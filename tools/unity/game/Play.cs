using System; using System.IO; using System.Linq; using System.Text; using Deadlock.Core; using Deadlock.Game; using Deadlock.Render; using Deadlock.UI; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Conduz e confere o jogo em Play Mode por u.sh script run. Ex.: --entry Play.Match --args '["Bomb","warehouse",5]'.</summary>
public static class Play
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null;

    public static string Open()
    {
        for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty) return "cena com alteração não salva";
        EditorSceneManager.OpenScene("Assets/Deadlock/Game/Main.unity"); return "aberta " + Size(1920, 1080);
    }

    /// <summary>Tamanho fixo da janela Game, para captura e medida iguais em qualquer monitor.</summary>
    static string Size(int w, int h)
    {
        var asm = typeof(Editor).Assembly; var sizes = asm.GetType("UnityEditor.GameViewSizes"); var single = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null); var group = sizes.GetProperty("currentGroup").GetValue(single); var gt = group.GetType(); int n = (int)gt.GetMethod("GetTotalCount").Invoke(group, null), at = -1;
        for (int i = 0; i < n; i++) { var s = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var t = s.GetType(); if ((int)t.GetProperty("width").GetValue(s) == w && (int)t.GetProperty("height").GetValue(s) == h && t.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") at = i; }
        if (at < 0) return "sem tamanho " + w + "x" + h; var view = asm.GetType("UnityEditor.GameView"); var win = EditorWindow.GetWindow(view, false, null, false); view.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(win, at); return w + "x" + h;
    }

    public static string Match(string mode, string level, int each)
    {
        var m = (PlayMode)Enum.Parse(typeof(PlayMode), mode); GameHost.Seed = 7; var s = H.LastOf(m).Clone(); s.Mode = m; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = each; s.Players = each * 2; s.Weather = MatchWeather.Clear; H.StartMatch(s); return State();
    }
    /// <summary>Clima da próxima partida pela montagem, como na tela.</summary>
    public static string Sky(string kind) { var s = H.LastMatch.Clone(); s.Weather = (MatchWeather)Enum.Parse(typeof(MatchWeather), kind); H.StartMatch(s); return kind; }
    public static string Go() { if (!H.Ready) return "não está pronta"; H.S.Ui.ShowGame(); H.Resume(); return State(); }

    public static string State()
    {
        if (!Application.isPlaying || H == null) return "FORA"; var b = new StringBuilder(); b.Append($"quadro {Time.frameCount} t {Time.time:0.0} tela {Screen.width}x{Screen.height} pronta {H.Ready} clima {H.S.Weather.Kind} bloqueia {H.S.Ui.Blocking}"); if (R == null) return b.ToString();
        var s = R.Sim; var p = s.Player; b.Append($"\nsim {s.Time:0.00} {s.Status} pausa {R.Paused} eu {p.Pos.X:0.0} {p.Pos.Y:0.0} {p.Pos.Z:0.0} vida {p.Health:0} arma {p.Weapon.Def.Id} {p.Weapon.Ammo} peças sem arte {R.Stage.Missing} {(R.Driver as Robot)?.Doing}");
        if (s.Bomb != null) { var r = s.Bomb.Rules; b.Append($"\nrodada {r.Round} {r.Phase} {r.Left:0.0}s placar {r.Score[0]}-{r.Score[1]} vivos {r.Alive(0)}-{r.Alive(1)} bomba {r.Bomb.State} por {r.Bomb.By} em {r.Bomb.At.X:0.0} {r.Bomb.At.Y:0.0} {r.Bomb.At.Z:0.0} lado {r.SideOf(0)}"); }
        else if (s.Match != null) b.Append($"\nplacar {string.Join("-", s.Match.Board.Score)} faltam {s.Match.Board.Left:0}s");
        foreach (var e in s.Enemies) b.Append($"\n  {e.Id} time {e.Team} {(e.Alive ? "vivo" : "caído")} {e.State} {e.Gun} {e.Pos.X:0.0} {e.Pos.Y:0.0} {e.Pos.Z:0.0}"); return b.ToString();
    }

    /// <summary>Câmera livre, em coordenadas do Unity; fov 0 devolve à pessoa.</summary>
    public static string Look(float x, float y, float z, float yaw, float pitch, float fov) { R.Free = fov <= 0 ? ((Vector3, float, float, float)?)null : (new Vector3(x, y, z), yaw, pitch, fov); return "ok"; }
    public static string Shot(string file) { ScreenCapture.CaptureScreenshot(file); return file; }
    static readonly System.Collections.Generic.Dictionary<string, int> Taken = new System.Collections.Generic.Dictionary<string, int>(); 
    // Cada script run é outro assembly: o diário fica no domínio.
    static System.Collections.Generic.List<string> Log { get { var l = AppDomain.CurrentDomain.GetData("play-log") as System.Collections.Generic.List<string>; if (l == null) AppDomain.CurrentDomain.SetData("play-log", l = new System.Collections.Generic.List<string>()); return l; } }
    /// <summary>Fotografa os momentos da partida quando acontecem e anota as rodadas; `each` fotos por tipo.</summary>
    public static string Watch(string folder, int each)
    {
        Taken.Clear(); Log.Clear(); var run = R; void Snap(string name) { Taken.TryGetValue(name, out int n); if (n >= each) return; Taken[name] = n + 1; ScreenCapture.CaptureScreenshot($"{folder}/{name}_{n}.png"); }
        async void Late(string name, float wait) { if (Taken.TryGetValue(name, out int n) && n >= each) return; await Awaitable.WaitForSecondsAsync(wait); if (run != null) Snap(name); }
        run.Happened += e =>
        {
            switch (e)
            {
                case PlayerShot _: Late("tiro", 0); break; case EnemyHit h when h.By == Teams.PlayerId: Late(h.Killed ? "abate" : "acerto", 0.03f); break; case PlayerDeath _: Late("queda", 1); break;
                case BombPlanted b: Late("plantada", 1.2f); Log.Add($"{run.Sim.Time:0} plantada {b.Site}"); break; case BombExploded _: Late("explosao", 0.12f); Late("explosao_depois", 1); Log.Add($"{run.Sim.Time:0} explodiu"); break;
                case BombDefused _: Late("desarmada", 0.5f); Log.Add($"{run.Sim.Time:0} desarmada"); break; case BombPhase f: Log.Add($"{run.Sim.Time:0} rodada {run.Sim.Bomb.Rules.Round} {f.Phase} {string.Join("-", run.Sim.Bomb.Rules.Score)}"); if (f.Phase == Phase.Live) Late("inicio", 2); if (f.Phase == Phase.Ended) Late("fim_rodada", 2.5f); break;
            }
        };
        return "olhando";
    }
    public static string Diary() => string.Join("\n", Log);

    /// <summary>Retrato de cada combatente vivo da lista, com a câmera livre a `far` metros da frente dele.</summary>
    public static string Portraits(string folder, int[] ids, float far) { Shoot(folder, ids, far); return "indo"; }
    static async void Shoot(string folder, int[] ids, float far)
    {
        foreach (int id in ids)
        {
            var e = R.Sim.Enemies.FirstOrDefault(x => x.Id == id && x.Alive); if (e == null) continue; var at = new Vector3(-e.Pos.X, e.Pos.Y + 1.1f, e.Pos.Z); float yaw = (180 - e.Yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad; var eye = at + new Vector3(Mathf.Sin(yaw + 0.5f), 0.15f, Mathf.Cos(yaw + 0.5f)) * far; bool clear = !Physics.Linecast(at, eye);
            var q = Quaternion.LookRotation(at - eye).eulerAngles; float pitch = q.x > 180 ? q.x - 360 : q.x; R.Free = (eye, q.y, pitch, 50); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); ScreenCapture.CaptureScreenshot($"{folder}/retrato_{id}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); Log.Add($"retrato {id} {e.State} {e.Gun} livre {clear}");
        }
        if (R != null) R.Free = null;
    }

    /// <summary>Congela os rivais e fotografa a bomba já plantada: de perto, no estouro e depois.</summary>
    public static string Boom(string folder) { var b = R.Sim.Bomb.Rules.Bomb; if (b.State != BombState.Planted) return "não plantada"; foreach (var e in R.Sim.Enemies) e.Frozen = true; Blast(folder, new Vector3(-b.At.X, b.At.Y, b.At.Z)); return "congelados"; }
    static async void Blast(string folder, Vector3 at)
    {
        Vector3 Eye(float far, float up) { var best = at + new Vector3(0, up, far); float most = 0; for (int i = 0; i < 16; i++) { var d = Quaternion.Euler(0, i * 22.5f, 0) * new Vector3(0, up, far); float free = Physics.Raycast(at + Vector3.up * 0.3f, d.normalized, out var h, d.magnitude) ? h.distance : d.magnitude + 1; if (free > most) { most = free; best = at + d.normalized * Mathf.Min(free - 0.3f, d.magnitude); } } return best; }
        void Aim(Vector3 eye, float fov) { var q = Quaternion.LookRotation(at + Vector3.up * 0.1f - eye).eulerAngles; R.Free = (eye, q.y, q.x > 180 ? q.x - 360 : q.x, fov); }
        async Awaitable Snap(string n) { await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); }
        var run = R; bool gone = false; run.Happened += e => { if (e is BombExploded) gone = true; }; Aim(Eye(1.3f, 0.7f), 45); await Snap("bomba_perto"); Aim(Eye(14, 4), 60); Time.timeScale = 3; while (!gone && run != null && run.Sim.Bomb.Rules.Phase != Phase.Buy) { if (run.Sim.Bomb.Rules.Left < 2) Time.timeScale = 1; await Awaitable.NextFrameAsync(); }
        if (!gone) { Log.Add("não explodiu"); return; } await Snap("bomba_estouro"); await Awaitable.WaitForSecondsAsync(0.25f); await Snap("bomba_fogo"); await Awaitable.WaitForSecondsAsync(1.5f); await Snap("bomba_depois"); Log.Add("explosão fotografada"); if (run != null) run.Free = null;
    }

    /// <summary>Uma pessoa de mentira, por teclado e mouse virtuais no mesmo caminho do Input System: menu, partida, andar, girar, atirar, loja, pausa e saída.</summary>
    public static string Hands(string folder) { Log.Clear(); GameHost.Player = null; Person(folder); return "indo"; }
    static async void Person(string folder)
    {
        try
        {
            var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("Teclado de teste"); var ms = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("Mouse de teste");
            void Keys(params UnityEngine.InputSystem.Key[] k) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(k));
            void Mouse(Vector2 d, bool fire) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(ms, new UnityEngine.InputSystem.LowLevel.MouseState { delta = d, buttons = (ushort)(fire ? 1 : 0) });
            async Awaitable Tap(UnityEngine.InputSystem.Key k) { Keys(k); for (int i = 0; i < 4; i++) await Awaitable.NextFrameAsync(); Keys(); for (int i = 0; i < 20; i++) await Awaitable.NextFrameAsync(); }
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            H.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(1); await Snap("menu"); H.S.Ui.ShowSetup(PlayMode.Bomb); await Awaitable.WaitForSecondsAsync(1); await Snap("montagem");
            var s = H.LastOf(PlayMode.Bomb).Clone(); s.Level = 0; s.PerTeam = s.Rivals = 5; H.StartMatch(s); while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); for (int i = 0; i < 40; i++) await Awaitable.NextFrameAsync();
            var p = R.Sim.Player; Log.Add($"loja aberta {H.S.Ui.Hud.Buying}, dinheiro {R.Sim.Bomb.Rules.Money(0)}"); await Tap(UnityEngine.InputSystem.Key.Digit6); await Tap(UnityEngine.InputSystem.Key.Digit1); Log.Add($"compra 6 e 1: dinheiro {R.Sim.Bomb.Rules.Money(0)}, colete {p.Loadout.Vest}"); await Tap(UnityEngine.InputSystem.Key.B); Log.Add($"B fecha a loja: {!H.S.Ui.Hud.Buying}");
            while (R.Sim.Bomb.Rules.Phase == Phase.Buy) await Awaitable.NextFrameAsync(); var a = p.Pos; float yaw = R.Input.Yaw; Keys(UnityEngine.InputSystem.Key.S); await Awaitable.WaitForSecondsAsync(1); Keys(); Log.Add($"S por 1 s: andou {Vec3.Distance(a, p.Pos):0.00} m");
            Mouse(new Vector2(100, 0), false); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); Mouse(Vector2.zero, false); await Awaitable.NextFrameAsync(); Log.Add($"mouse 100 px à direita: girou {(R.Input.Yaw - yaw) * Mathf.Rad2Deg:0.00} graus (esperado -12.03 com sensibilidade 1)");
            int ammo = p.Weapon.Ammo; Mouse(Vector2.zero, true); await Awaitable.WaitForSecondsAsync(0.15f); Mouse(Vector2.zero, false); await Awaitable.WaitForSecondsAsync(0.1f); Log.Add($"clique: munição {ammo} para {p.Weapon.Ammo}");
            await Tap(UnityEngine.InputSystem.Key.Escape); float t = R.Sim.Time; Log.Add($"Esc: pausa {R.Paused}"); await Awaitable.NextFrameAsync(); for (int i = 0; i < 60; i++) await Awaitable.NextFrameAsync(); await Snap("pausa"); Log.Add($"parada na pausa: {R.Sim.Time == t}"); H.S.Ui.ShowGame(); H.Resume(); await Awaitable.WaitForSecondsAsync(1); Log.Add($"volta: andou {R.Sim.Time - t:0.00} s");
            H.LeaveGame(); H.S.Ui.ShowMenu(); await Awaitable.WaitForSecondsAsync(0.5f); Log.Add($"saiu: partida {(R == null ? "desmontada" : "FICOU")}, cenários {UnityEngine.Object.FindObjectsByType<Deadlock.Game.Stage>().Length}"); UnityEngine.InputSystem.InputSystem.RemoveDevice(kb); UnityEngine.InputSystem.InputSystem.RemoveDevice(ms); Log.Add("pessoa pronta");
        }
        catch (Exception e) { Log.Add("EXCEÇÃO pessoa " + e); }
    }

    /// <summary>Robô no lugar da pessoa, da próxima partida em diante.</summary>
    public static string Bot(float speed) { GameHost.Player = () => new Robot(); GameHost.Speed = speed; Time.timeScale = R != null && !R.Paused ? speed : 1; return "robô, ritmo " + speed; }
    public static string Pace(float speed) { GameHost.Speed = speed; Time.timeScale = speed; return "ritmo " + speed; }
}
