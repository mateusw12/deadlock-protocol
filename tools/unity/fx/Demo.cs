using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using Deadlock.Render.Dev;
/// <summary>Controla a cena de demonstração de fora: Build, Open, Run(roteiro, pasta), State, Close. Uso em shoot.sh.</summary>
public static class Demo
{
    public static string Build() => Deadlock.Render.Dev.Editing.DemoScene.Build();
    public static string Open()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "NAO: cena com alteração não salva";
        if (SceneManager.GetActiveScene().path != Deadlock.Render.Dev.Editing.DemoScene.Path) SessionState.SetString("demo.before", SceneManager.GetActiveScene().path); EditorSceneManager.OpenScene(Deadlock.Render.Dev.Editing.DemoScene.Path); return "aberta";
    }
    public static string Run(string plan, string folder) { if (RenderDemo.Instance == null) return "NAO: sem cena em jogo"; RenderDemo.Folder = folder; RenderDemo.Instance.Run(plan); return "rodando"; }
    public static string State() => RenderDemo.Instance == null ? "FORA" : (RenderDemo.Busy ? "OCUPADO" : "PRONTO") + "\n" + RenderDemo.Report;
    public static string Close() { var p = SessionState.GetString("demo.before", ""); if (p.Length > 0) EditorSceneManager.OpenScene(p); return p; }
}
