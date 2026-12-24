using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal; using Deadlock.Render;
/// <summary>Liga o DeadlockFeature em um renderer do URP. Pode rodar de novo.</summary>
public static class EnableFeature
{
    public static string Run(string path)
    {
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path); if (!rd) return "renderer ausente: " + path;
        var f = rd.rendererFeatures.OfType<DeadlockFeature>().FirstOrDefault();
        if (!f)
        {
            f = ScriptableObject.CreateInstance<DeadlockFeature>(); f.name = "Deadlock Volumetrics";
            AssetDatabase.AddObjectToAsset(f, rd); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            var so = new SerializedObject(rd); var list = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = f;
            map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; so.ApplyModifiedPropertiesWithoutUndo();
        }
        f.Shader = Shader.Find("Hidden/Deadlock/Volumetrics"); f.Cloud = AssetDatabase.LoadAssetAtPath<Texture3D>("Assets/Deadlock/Render/Textures/Fx/cloud3d.png");
        EditorUtility.SetDirty(f); EditorUtility.SetDirty(rd); AssetDatabase.SaveAssetIfDirty(rd);
        return $"{path}: {string.Join(", ", rd.rendererFeatures.Select(x => x.name))}; Cloud {(f.Cloud ? f.Cloud.name : "vazio")}, Shader {(f.Shader ? f.Shader.name : "vazio")}";
    }
}
