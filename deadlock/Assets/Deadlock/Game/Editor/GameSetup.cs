using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Deadlock.Game.Editing
{
    /// <summary>Refaz a cena do jogo, a lista de cenas do build e os níveis de Quality Settings.</summary>
    public static class GameSetup
    {
        public const string ScenePath = "Assets/Deadlock/Game/Main.unity"; private const string KeepPath = "Assets/Deadlock/Game/Keep/WearFace.mat", SkyPath = "Assets/Deadlock/Render/Dev/Textures/sky_day.hdr";
        private static readonly string[] Tiers = { "Low", "Medium", "High", "Ultra" };

        [MenuItem("Deadlock/Jogo/Montar cena, build e níveis")]
        private static void Menu() => Debug.Log(Build());

        [MenuItem("Deadlock/Jogo/Abrir cena do jogo")]
        private static void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

        public static string Build() => Scene() + "\n" + Quality();

        private static string Scene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena aberta com alteração não salva: " + SceneManager.GetSceneAt(i).path;
            if (!AssetDatabase.IsValidFolder("Assets/Deadlock/Game/Keep")) AssetDatabase.CreateFolder("Assets/Deadlock/Game", "Keep");
            var keep = AssetDatabase.LoadAssetAtPath<Material>(KeepPath); if (keep == null) { keep = new Material(Shader.Find("Deadlock/Surface")); AssetDatabase.CreateAsset(keep, KeepPath); }
            keep.SetFloat("_WearMode", 1); keep.EnableKeyword("_WEAR_FACE"); EditorUtility.SetDirty(keep); AssetDatabase.SaveAssetIfDirty(keep);

            var before = SceneManager.GetActiveScene(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
            var host = new GameObject("Jogo").AddComponent<GameHost>(); host.Sky = AssetDatabase.LoadAssetAtPath<Texture>(SkyPath); host.Keep = new[] { keep }; bool sky = host.Sky != null;
            EditorSceneManager.SaveScene(scene, ScenePath); SceneManager.SetActiveScene(before); EditorSceneManager.CloseScene(scene, true);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }; return $"{ScenePath}: céu {(sky ? "ok" : "FALTA")}";
        }

        // Os quatro assets em Quality Settings fazem o build compilar as variantes de todos; em jogo, quem escolhe é o GraphicsDirector.
        private static string Quality()
        {
            var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var list = o.FindProperty("m_QualitySettings");
            while (list.arraySize > Tiers.Length) list.DeleteArrayElementAtIndex(0);
            while (list.arraySize < Tiers.Length) list.InsertArrayElementAtIndex(list.arraySize - 1);
            for (int i = 0; i < Tiers.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>($"Assets/Settings/Deadlock_{Tiers[i]}_RPAsset.asset"); if (asset == null) return "falta o asset do nível " + Tiers[i];
                var e = list.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = Tiers[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = asset; var ex = e.FindPropertyRelative("excludedTargetPlatforms"); if (ex != null) ex.ClearArray();
            }
            o.FindProperty("m_CurrentQuality").intValue = 1; var map = o.FindProperty("m_PerPlatformDefaultQuality"); for (int i = 0; i < map.arraySize; i++) map.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
            o.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(o.targetObject); return "níveis: " + string.Join(", ", QualitySettings.names) + "; pipelines: " + string.Join(", ", Enumerable.Range(0, QualitySettings.count).Select(i => QualitySettings.GetRenderPipelineAssetAt(i)?.name));
        }
    }
}
