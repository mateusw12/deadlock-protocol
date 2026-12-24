using System; using System.Collections.Generic; using System.IO; using System.Linq; using Deadlock.Editor.Art; using UnityEditor; using UnityEngine;
/// <summary>Monta os objetos do catálogo que têm modelo e textura no projeto mas nunca viraram prefab (no jogo saem como caixa branca) e o material dos fachos de luz. Fora do Play Mode.</summary>
public static class Fill
{
    static List<string> Lost(string skip) => Deadlock.Core.Props.All.Select(p => p.Id).Where(id => !skip.Split(',').Contains(id) && !File.Exists($"{ArtManifest.Root}/Resources/Art/Props/{id}.prefab") && File.Exists($"{ArtManifest.Root}/Manifest/props/{id}.json")).ToList();

    /// <summary>Texturas primeiro, em lotes de até 100 s: repetir até "faltam 0".</summary>
    public static string Textures(string skip)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); int done = 0, left = 0;
        foreach (var id in Lost(skip))
        {
            var p = ArtManifest.ReadProp(id); int max = ArtTextures.IsBig(p) ? 2048 : 1024;
            foreach (var m in p.materials) foreach (var (f, kind, size) in new[] { (m.c, m.kind == "opaque" ? ArtTextures.Kind.Color : ArtTextures.Kind.Cutout, max), (m.n, ArtTextures.Kind.Normal, max), (m.m, ArtTextures.Kind.Mask, max / 2), (m.e, ArtTextures.Kind.Color, max / 2) })
            {
                if (string.IsNullOrEmpty(f)) continue; var path = $"{ArtManifest.Root}/Textures/Props/{f}"; var t = AssetImporter.GetAtPath(path) as TextureImporter; if (t != null && t.userData.StartsWith("art1")) continue;
                if (clock.Elapsed.TotalSeconds > 90) { left++; continue; } if (ArtTextures.Apply(new ArtTextures.Use { Path = path, Kind = kind, Max = size, Cutoff = m.cutoff > 0 ? m.cutoff : 0.5f })) done++;
            }
        }
        return $"texturas {done}, faltam {left}";
    }
    public static string Prefabs(string skip) { var ids = Lost(skip).ToArray(); var r = ArtBuilder.Props(ids); AssetDatabase.SaveAssets(); return $"{r}: {string.Join(" ", ids)}"; }
    public static string Shaft()
    {
        const string path = "Assets/Deadlock/Render/Resources/Render/LightShaft.mat"; if (File.Exists(path)) return "já existe"; var s = Shader.Find("Deadlock/LightShaft"); if (s == null || ShaderUtil.ShaderHasError(s)) return "shader com erro"; AssetDatabase.CreateAsset(new Material(s), path); AssetDatabase.SaveAssets(); return "criado";
    }
}
