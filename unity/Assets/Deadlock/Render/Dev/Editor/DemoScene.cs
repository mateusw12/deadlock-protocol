using System.IO;
using System.Linq;
using Deadlock.Render.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Render.Dev.Editing
{
    /// <summary>Monta Render/Dev/RenderDemo.unity: pátio aberto, parede de vários materiais, galpão coberto com lâmpadas. Refaz a cena do zero.</summary>
    public static class DemoScene
    {
        public const string Path = "Assets/Deadlock/Render/Dev/RenderDemo.unity"; private const string Dev = "Assets/Deadlock/Render/Dev/";
        private static Mesh box; private static Transform root;

        [MenuItem("Deadlock/Render/Montar cena de demonstração")]
        private static void Menu() => Debug.Log(Build());

        public static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena aberta com alteração não salva: " + SceneManager.GetSceneAt(i).path;
            if (!AssetDatabase.IsValidFolder(Dev + "Materials")) AssetDatabase.CreateFolder(Dev.TrimEnd('/'), "Materials");
            var before = SceneManager.GetActiveScene(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
            box = BoxMesh(); root = new GameObject("Cenario").transform;

            Material asphalt = Surf("asphalt", "asphalt_02", 4, 0.85f, 1, new Vector4(0.6f, 0, 0, 0), true), floor = Surf("concreteFloor", "hangar_concrete_floor", 4, 0, 1, new Vector4(0.5f, 0, 0, 0), true), concrete = Surf("concrete", "concrete_wall_008", 3, 0, 1, new Vector4(0.6f, 0.7f, 0, 0), true),
                metal = Surf("paintedSteel", "blue_metal_plate", 2, 0, 0.5f, new Vector4(0.6f, 0.7f, 0.9f, 1), false), wood = Surf("wood", "wood_planks_grey", 2, 0, 1, new Vector4(0.5f, 0.6f, 0, 0), false), brick = Surf("brick", "red_brick_03", 2, 0, 1, new Vector4(0.6f, 0.7f, 0, 0), true);
            Box("Patio", new Vector3(0, -0.2f, 1), new Vector3(44, 0.2f, 30), asphalt); Box("Piso coberto", new Vector3(12, -0.19f, 2), new Vector3(12, 0.2f, 12), floor);
            Material[] wall = { concrete, metal, wood, brick }; for (int i = 0; i < 4; i++) Box("Painel " + wall[i].name, new Vector3(-9 + i * 4.5f, 0, 8), new Vector3(4.4f, 3.2f, 0.3f), wall[i]);
            for (int i = 0; i < 5; i++) Box("Pilar", new Vector3(-11.25f + i * 4.5f, 0, 7.95f), new Vector3(0.35f, 3.5f, 0.5f), concrete);
            // Galpão aberto para o pátio, com telhado.
            Box("Fundo", new Vector3(12, 0, 8), new Vector3(12.4f, 4, 0.3f), brick); Box("Lado", new Vector3(18.1f, 0, 2), new Vector3(0.3f, 4, 12), concrete); Box("Telhado", new Vector3(12, 4, 2), new Vector3(12.8f, 0.18f, 12.6f), metal);
            foreach (var x in new[] { 6.2f, 12, 17.8f }) Box("Coluna", new Vector3(x, 0, -3.8f), new Vector3(0.3f, 4, 0.3f), metal);
            Box("Caixote A", new Vector3(-3.6f, 0, 4.6f), new Vector3(1.1f, 1.1f, 1.1f), wood, 12); Box("Caixote B", new Vector3(-4.8f, 0, 5), new Vector3(0.8f, 0.8f, 0.8f), wood, -20); Box("Caixote C", new Vector3(-3.7f, 1.1f, 4.6f), new Vector3(0.7f, 0.7f, 0.7f), wood, 38); Box("Mureta", new Vector3(3.6f, 0, 0.4f), new Vector3(2.6f, 1, 0.35f), concrete, 8); Box("Bloco", new Vector3(9, 0, 4), new Vector3(1.4f, 1.3f, 1.4f), metal, 20);

            var glass = Mat("glass", "Deadlock/Glass"); glass.SetFloat("_Dirt", 0.15f); EditorUtility.SetDirty(glass); var pane = Box("Vidro", new Vector3(-1.5f, 0.4f, 4), new Vector3(1.6f, 1.8f, 0.02f), glass); pane.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Object.DestroyImmediate(pane.GetComponent<Collider>());
            var glow = Mat("glowWarm", "Deadlock/Emissive"); glow.SetColor("_BaseColor", new Color(7, 5.4f, 3.4f, 1)); EditorUtility.SetDirty(glow);
            foreach (var p in new[] { new Vector3(9, 3.8f, 2), new Vector3(15, 3.8f, 3) })
            {
                var lamp = Box("Lampada", p, new Vector3(1.3f, 0.08f, 0.2f), glow); lamp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Object.DestroyImmediate(lamp.GetComponent<Collider>());
                var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(root); l.transform.SetPositionAndRotation(p + Vector3.down * 0.05f, Quaternion.Euler(90, 0, 0)); l.type = LightType.Spot; l.spotAngle = 130; l.innerSpotAngle = 70; l.color = new Color(1, 0.82f, 0.6f); l.intensity = 26; l.range = 12; l.shadows = LightShadows.Soft;
            }

            var sun = new GameObject("Sol").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.45f, -0.77f, 0.455f)); RenderSettings.sun = sun;
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400; cam.allowHDR = true; cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var demo = new GameObject("RenderDemo").AddComponent<RenderDemo>(); demo.Cam = cam; demo.Sun = sun; demo.Sky = AssetDatabase.LoadAssetAtPath<Texture>(Dev + "Textures/sky_day.hdr");
            EditorSceneManager.SaveScene(scene, Path); SceneManager.SetActiveScene(before); int n = root.childCount; EditorSceneManager.CloseScene(scene, true); return $"{Path}: {n} objetos, céu {(demo == null ? "" : "ok")}";
        }

        private static GameObject Box(string name, Vector3 foot, Vector3 size, Material m, float yaw = 0)
        {
            var o = new GameObject(name); o.transform.SetParent(root); o.transform.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = size; o.isStatic = true;
            o.AddComponent<MeshFilter>().sharedMesh = box; o.AddComponent<MeshRenderer>().sharedMaterial = m; var c = o.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0.5f, 0); c.size = Vector3.one; return o;
        }

        // Cubo com a origem no pé: o desgaste mede a altura a partir do pivô.
        private static Mesh BoxMesh()
        {
            const string path = Dev + "Box.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m != null) return m;
            var src = GameObject.CreatePrimitive(PrimitiveType.Cube); m = Object.Instantiate(src.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(src); m.name = "Box"; m.vertices = m.vertices.Select(v => v + Vector3.up * 0.5f).ToArray(); m.RecalculateBounds(); m.RecalculateTangents(); AssetDatabase.CreateAsset(m, path); return m;
        }

        private static Material Mat(string name, string shader)
        {
            string path = Dev + $"Materials/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); } else m.shader = Shader.Find(shader); return m;
        }

        private static Material Surf(string id, string slug, float tile, float puddles, float metalScale, Vector4 wear, bool breakup)
        {
            var m = Mat(id, "Deadlock/Surface"); Texture T(string s) { foreach (var e in new[] { ".jpg", ".png" }) { var p = Dev + $"Textures/{slug}_{s}{e}"; if (File.Exists(p)) return AssetDatabase.LoadAssetAtPath<Texture>(p); } Debug.LogError("sem textura " + slug + "_" + s); return null; }
            m.SetTexture("_BaseMap", T("c")); m.SetTexture("_BumpMap", T("n")); m.SetTexture("_MetallicGlossMap", T("m")); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_WORLDUV"); m.SetFloat("_WorldUV", 1); m.SetFloat("_Tile", tile); m.SetFloat("_MetalScale", metalScale);
            if (breakup) { m.EnableKeyword("_BREAKUP"); m.SetFloat("_Breakup", 1); } m.SetVector("_Wear", wear); m.SetFloat("_Puddles", puddles); m.SetFloat("_WetResponse", 1); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m;
        }
    }
}
