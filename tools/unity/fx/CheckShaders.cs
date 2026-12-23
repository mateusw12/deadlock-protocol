using UnityEditor; using UnityEngine; using System.Text;
public static class CheckShaders
{
    /// <summary>Um arquivo por vez: a primeira compilação de todos passa de um minuto.</summary>
    public static string Run(string name)
    {
        var sb = new StringBuilder(); int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Deadlock/Render/Shaders" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileNameWithoutExtension(p) != name) continue; var s = AssetDatabase.LoadAssetAtPath<Shader>(p); n++;
            var m = new Material(s);
            for (int i = 0; i < m.passCount; i++) ShaderUtil.CompilePass(m, i, true);
            foreach (var x in ShaderUtil.GetShaderMessages(s)) sb.AppendLine($"{x.severity} {System.IO.Path.GetFileName(p)} {System.IO.Path.GetFileName(x.file)}:{x.line} {x.message}");
            Object.DestroyImmediate(m);
        }
        var c = AssetDatabase.LoadAssetAtPath<Texture3D>("Assets/Deadlock/Render/Textures/Fx/cloud3d.png");
        return $"{n} shaders\ncloud3d: {(c ? $"{c.width}x{c.height}x{c.depth} {c.format}" : "nao e 3D")}\n{sb}";
    }
}
