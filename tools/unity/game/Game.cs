using UnityEditor; using UnityEngine;
/// <summary>Porta de entrada da integração para u.sh script run. Ex.: --entry Game.Import --args '["Assets/Deadlock/Game"]'.</summary>
public static class Game
{
    /// <summary>Importa só um caminho, sem varrer o projeto.</summary>
    public static string Import(string path) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ImportRecursive); return "importado: " + path + (EditorApplication.isCompiling ? ", compilando" : ""); }

    /// <summary>Hierarquia de um recurso de arte: nome, posição local, giro e materiais.</summary>
    public static string Tree(string path)
    {
        var go = Resources.Load<GameObject>(path); if (go == null) return "ausente " + path; var b = new System.Text.StringBuilder();
        void Walk(Transform t, int d)
        {
            var r = t.GetComponent<Renderer>(); var e = t.localEulerAngles;
            b.Append(' ', d * 2).Append(t.name).Append(' ').Append(t.localPosition.ToString("0.000")).Append(e.sqrMagnitude > 0.01f ? " r" + e.ToString("0") : "").Append(t.localScale != Vector3.one ? " s" + t.localScale : "");
            if (r != null) { b.Append(" [").Append(r.GetType().Name); foreach (var m in r.sharedMaterials) b.Append(' ').Append(m == null ? "nulo" : m.name + ":" + m.shader.name); b.Append(' ').Append(r.bounds.size.ToString("0.00")).Append(']'); }
            b.Append('\n'); foreach (Transform c in t) Walk(c, d + 1);
        }
        Walk(go.transform, 0); return b.ToString();
    }

    /// <summary>Cena Main, lista do build e Quality Settings.</summary>
    public static string Setup() { var t = System.Type.GetType("Deadlock.Game.Editing.GameSetup, Deadlock.Game.Editor"); return t == null ? "Deadlock.Game.Editor não compilou" : (string)t.GetMethod("Build").Invoke(null, null); }
}
