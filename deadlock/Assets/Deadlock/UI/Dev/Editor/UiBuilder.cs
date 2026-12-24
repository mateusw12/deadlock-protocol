using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Cria o PanelSettings e o Assets.asset que UiRoot.Create carrega.</summary>
    public static class UiBuilder
    {
        const string Folder = "Assets/Deadlock/UI/Resources/DeadlockUi/";

        [MenuItem("Deadlock/Interface/Montar recursos")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Folder + "Panel.asset");
            if (panel == null) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Folder + "Panel.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Folder + "Theme.tss");
            // Expand: a escala aumenta a área e nunca corta (docs/unity/INTERFACE.md).
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.screenMatchMode = PanelScreenMatchMode.Expand; panel.sortingOrder = 100;
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>(Folder + "Assets.asset");
            if (assets == null) { assets = ScriptableObject.CreateInstance<UiAssets>(); AssetDatabase.CreateAsset(assets, Folder + "Assets.asset"); }
            assets.Panel = panel; assets.Input = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Deadlock/UI/Input/Deadlock.inputactions");
            assets.Styles = new[] { AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "Theme.uss") };
            EditorUtility.SetDirty(panel); EditorUtility.SetDirty(assets); AssetDatabase.SaveAssets();
            if (panel.themeStyleSheet == null || assets.Input == null || assets.Styles[0] == null) Debug.LogError("Interface: faltou tema, entrada ou estilo.");
        }
    }

    /// <summary>Arte dos menus: proporção original, sem streaming (a tela aparece já nítida) e com mipmaps nos cartões, que são desenhados pequenos.</summary>
    sealed class UiArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/UI/Resources/DeadlockUi/Art/") && !assetPath.Contains("/DeadlockUiDemo/")) return;
            var t = (TextureImporter)assetImporter; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.mipmapEnabled = true; t.streamingMipmaps = false; t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ; t.filterMode = FilterMode.Trilinear;
        }
    }
}
