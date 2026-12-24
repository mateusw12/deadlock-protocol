using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Rendering; using UnityEngine; using UnityEngine.Rendering;
/// <summary>Compila para D3D11 as combinações que o jogo usa de verdade: sem nada, nível médio e nível alto com tudo ligado.</summary>
public static class CheckVariants
{
    private static readonly string[][] Sets =
    {
        new[] { "_MAIN_LIGHT_SHADOWS" },
        new[] { "DL_MED", "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_CLUSTER_LIGHT_LOOP", "FOG_LINEAR" },
        new[] { "DL_HIGH", "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_CLUSTER_LIGHT_LOOP", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT", "_SCREEN_SPACE_OCCLUSION", "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_ATLAS",
            "FOG_EXP2", "PROBE_VOLUMES_L1", "INSTANCING_ON", "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_WEAR_COLOR", "_BREAKUP", "_EMISSION", "_ALPHATEST_ON", "_KIND_RAIN", "_HEAT" },
        new[] { "DL_HIGH", "_MAIN_LIGHT_SHADOWS_CASCADE", "INSTANCING_ON", "_WEAR_FACE", "_WORLDUV", "_KIND_SPLASH", "_SPARK" },
        new[] { "DL_MED", "_KIND_ASH" }, new[] { "_KIND_MOTE" },
    };

    public static string Run(string name)
    {
        var sb = new StringBuilder(); int n = 0;
        var s = AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Deadlock/Render/Shaders" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == name).Select(AssetDatabase.LoadAssetAtPath<Shader>).First();
        var sub = ShaderUtil.GetShaderData(s).GetSubshader(0);
        for (int i = 0; i < sub.PassCount; i++)
        {
            var pass = sub.GetPass(i); var id = new PassIdentifier(0, (uint)i);
            var known = ShaderUtil.GetPassKeywords(s, id).Select(k => k.name).ToHashSet();
            foreach (var key in Sets.Select(k => string.Join(" ", k.Where(known.Contains))).Distinct())
                foreach (var t in new[] { ShaderType.Vertex, ShaderType.Fragment })
                {
                    var r = pass.CompileVariant(t, key.Length == 0 ? new string[0] : key.Split(' '), ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64); n++;
                    if (r.Success && r.Messages.Length == 0) continue;
                    sb.AppendLine($"{(r.Success ? "aviso" : "ERRO")} {pass.Name} {t} [{key}]");
                    foreach (var m in r.Messages.Take(3)) sb.AppendLine($"   {System.IO.Path.GetFileName(m.file)}:{m.line} {m.message}");
                }
        }
        return $"{name}: {n} variantes\n{sb}";
    }
}
