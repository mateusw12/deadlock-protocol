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
        var m = (PlayMode)Enum.Parse(typeof(PlayMode), mode); GameHost.Seed = 7; GameHost.Climate = WeatherKind.Clear; var s = H.LastOf(m).Clone(); s.Mode = m; s.Level = Setups.Level(level).Index; s.PerTeam = s.Rivals = each; s.Players = each * 2; H.StartMatch(s); return State();
    }
    public static string Go() { if (!H.Ready) return "não está pronta"; H.S.Ui.ShowGame(); H.Resume(); return State(); }

    public static string State()
    {
        if (!Application.isPlaying || H == null) return "FORA"; var b = new StringBuilder(); b.Append($"quadro {Time.frameCount} t {Time.time:0.0} tela {Screen.width}x{Screen.height} pronta {H.Ready} bloqueia {H.S.Ui.Blocking}"); if (R == null) return b.ToString();
        var s = R.Sim; var p = s.Player; b.Append($"\nsim {s.Time:0.00} {s.Status} pausa {R.Paused} eu {p.Pos.X:0.0} {p.Pos.Y:0.0} {p.Pos.Z:0.0} vida {p.Health:0} arma {p.Weapon.Def.Id} {p.Weapon.Ammo} peças sem arte {R.Stage.Missing} {(R.Driver as Robot)?.Doing}");
        if (s.Bomb != null) { var r = s.Bomb.Rules; b.Append($"\nrodada {r.Round} {r.Phase} {r.Left:0.0}s placar {r.Score[0]}-{r.Score[1]} vivos {r.Alive(0)}-{r.Alive(1)} bomba {r.Bomb.State} por {r.Bomb.By} em {r.Bomb.At.X:0.0} {r.Bomb.At.Y:0.0} {r.Bomb.At.Z:0.0} lado {r.SideOf(0)}"); }
        else if (s.Match != null) b.Append($"\nplacar {string.Join("-", s.Match.Board.Score)} faltam {s.Match.Board.Left:0}s");
        foreach (var e in s.Enemies) b.Append($"\n  {e.Id} time {e.Team} {(e.Alive ? "vivo" : "caído")} {e.State} {e.Gun} {e.Pos.X:0.0} {e.Pos.Y:0.0} {e.Pos.Z:0.0}"); return b.ToString();
    }

    /// <summary>Câmera livre, em coordenadas do Unity; fov 0 devolve à pessoa.</summary>
    public static string Look(float x, float y, float z, float yaw, float pitch, float fov) { R.Free = fov <= 0 ? ((Vector3, float, float, float)?)null : (new Vector3(x, y, z), yaw, pitch, fov); return "ok"; }
    public static string Shot(string file) { ScreenCapture.CaptureScreenshot(file); return file; }
    /// <summary>Robô no lugar da pessoa, da próxima partida em diante.</summary>
    public static string Bot(float speed) { GameHost.Player = () => new Robot(); GameHost.Speed = speed; Time.timeScale = R != null && !R.Paused ? speed : 1; return "robô, ritmo " + speed; }
    public static string Pace(float speed) { GameHost.Speed = speed; Time.timeScale = speed; return "ritmo " + speed; }
}
